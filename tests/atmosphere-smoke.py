"""Check volumetric fog on SDL and the web at a sunlit doorway: light shafts against a ray-marched
reference with analytic occlusion, every quality tier, cloud shadows in motion, smoke, a local
light, HDR output, repeatability and the cost of each tier."""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile

import numpy as np
from PIL import Image, ImageChops

from render_probe import build, webgl


WIDTH, HEIGHT = 240, 160
CLEAR, FOG, SMOKE, DARK = 0, 1, 2, 3
# variant, steps (zero for the host tier), cascades, clouds, ticks, HDR
FRAMES = [
    (CLEAR, 48, 1, 0, 0, 0), (FOG, 48, 1, 0, 0, 0), (FOG, 24, 1, 0, 0, 0), (FOG, 12, 1, 0, 0, 0),
    (DARK, 48, 1, 0, 0, 0), (FOG, 48, 0, 0, 0, 0), (CLEAR, 48, 0, 0, 0, 0),
    (FOG, 48, 1, 1, 0, 0), (FOG, 48, 1, 1, 1, 0), (FOG, 48, 1, 1, 120, 0), (FOG, 48, 1, 1, 0, 0),
    (SMOKE, 48, 1, 0, 0, 0), (CLEAR, 48, 1, 0, 0, 1), (FOG, 48, 1, 0, 0, 1), (FOG, 0, 1, 0, 0, 0),
]
TIERS = {12: 3, 24: 2, 48: 1}
# Reference blocks may differ from the GPU by this much per channel, in 8-bit steps, by step count.
TOLERANCE = {48: 2, 24: 3, 12: 4}
EYE, TARGET = np.array([1.2, 1.7, 7]), np.array([0, 1.4, 0])
TO_SUN = np.array([-.35, .45, -1]) / np.linalg.norm([-.35, .45, -1])
WALL = [((-3.5, 3, 0), (5, 6, .4)), ((3.5, 3, 0), (5, 6, .4)), ((0, 4.5, 0), (2, 3, .4))]
DENSITY, ALBEDO, G, AMBIENT, DISTANCE, FAR = .06, .9, .5, np.array([.02, .02, .025]), 40, 60


def rays():
    """Unit view rays through every pixel center, rows from the top."""
    z = (EYE - TARGET) / np.linalg.norm(EYE - TARGET)
    x = np.cross([0, 1, 0], z)
    x /= np.linalg.norm(x)
    y = np.cross(z, x)
    ys = 1 / np.tan(np.pi / 6)
    xs = ys / (WIDTH / HEIGHT)
    i, j = np.meshgrid(np.arange(WIDTH) + .5, np.arange(HEIGHT) + .5)
    nx, ny = i / WIDTH * 2 - 1, 1 - j / HEIGHT * 2
    d = (nx / xs)[..., None] * x + (ny / ys)[..., None] * y - z
    return d / np.linalg.norm(d, axis=-1, keepdims=True), -z


def box_hit(origin, direction, center, size):
    """Entry distance along direction into an axis-aligned box, inf when missed."""
    lo, hi = np.array(center) - np.array(size) / 2, np.array(center) + np.array(size) / 2
    with np.errstate(divide='ignore', invalid='ignore'):
        a, b = (lo - origin) / direction, (hi - origin) / direction
    near, far = np.minimum(a, b).max(axis=-1), np.maximum(a, b).min(axis=-1)
    return np.where((near <= far) & (far > 0), np.maximum(near, 0), np.inf)


def surfaces(ray, forward):
    """Marched length per pixel and whether it ends on geometry in the depth prepass."""
    hit = np.full(ray.shape[:2], np.inf)
    with np.errstate(divide='ignore', invalid='ignore'):
        t = np.where(ray[..., 1] < 0, -EYE[1] / ray[..., 1], np.inf)
    p = EYE + ray * np.where(np.isfinite(t), t, 0)[..., None]
    hit = np.where((abs(p[..., 0]) < 40) & (abs(p[..., 2]) < 40), t, hit)
    for center, size in WALL:
        hit = np.minimum(hit, box_hit(EYE, ray, center, size))
    far = FAR / (ray @ forward)
    return np.minimum(np.where(np.isfinite(hit), hit, far), DISTANCE), np.isfinite(hit)


def lit(points):
    """True where the sun reaches a point, testing the wall boxes."""
    blocked = np.zeros(points.shape[:-1], bool)
    for center, size in WALL:
        blocked |= np.isfinite(box_hit(points, TO_SUN, center, size))
    return ~blocked


def reference(sun_scale, samples=600):
    """Scattered linear light and transmittance with a fine midpoint march of the same medium."""
    ray, forward = rays()
    length, _ = surfaces(ray, forward)
    cosine = ray @ TO_SUN
    phase = (1 - G * G) / (4 * np.pi * (1 + G * G - 2 * G * cosine) ** 1.5)
    scattered = np.zeros(ray.shape)
    dt = length / samples
    for k in range(samples):
        t = (k + .5) * dt
        visible = lit(EYE + ray * t[..., None])
        light = (np.pi * sun_scale * phase * visible)[..., None] + AMBIENT
        scattered += np.exp(-DENSITY * t)[..., None] * ALBEDO * DENSITY * light * dt[..., None]
    return scattered, np.exp(-DENSITY * length), visible_fraction(ray, length)


def visible_fraction(ray, length, samples=64):
    count = np.zeros(ray.shape[:2])
    for k in range(samples):
        count += lit(EYE + ray * ((k + .5) / samples * length)[..., None])
    return count / samples


def srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= .0031308, 12.92 * c, 1.055 * c ** (1 / 2.4) - .055)


def composite(clear, scattered, transmittance):
    """The display-space blend of the LDR world, in 8-bit units."""
    coverage = 1 - transmittance
    fog = srgb(scattered / np.maximum(coverage, 1e-6)[..., None]) * coverage[..., None]
    return 255 * (clear / 255 * transmittance[..., None] + fog)


def blocks(values, size=4):
    h, w = values.shape[0] // size, values.shape[1] // size
    return values[:h * size, :w * size].reshape(h, size, w, size, -1).mean(axis=(1, 3))


def uniform_blocks(size=4):
    """Blocks whose pixels all end on the same kind of surface at a similar length."""
    ray, forward = rays()
    length, solid = surfaces(ray, forward)
    keys = np.stack([length, solid.astype(float)], -1)
    mean = blocks(keys, size)
    spread = blocks(keys ** 2, size) - mean ** 2
    return (spread[..., 0] < .25) & ((mean[..., 1] == 0) | (mean[..., 1] == 1))


def check(native_dir, results, out, native, model):
    name = 'sdl' if native else 'web'
    images = []
    for n, result in enumerate(results):
        file = native_dir / f'{n}.png' if native else io.BytesIO(base64.b64decode(result.pop('png')))
        image = Image.open(file).convert('RGB')
        assert image.size == (WIDTH, HEIGHT)
        images.append(image)
        if out:
            image.save(out / f'{name}-{n:02d}.png')
        frame = FRAMES[n]
        fog = frame[0] != CLEAR
        stages = [s.lower() for s in result['stages']]
        # Fog reads the opaque pass's depth, so it needs no prepass.
        assert ('atmosphere' in stages) == fog and 'depth' not in stages, (name, n, stages)
        if fog:
            assert stages.index('atmosphere') > stages.index('opaque'), (name, stages)
            assert result['steps'] == (frame[1] or 12), (name, n, result['steps'])
    arrays = [np.asarray(i, dtype=float) for i in images]
    scattered, transmittance, visible = model['sun']
    mask = uniform_blocks()
    reports = []
    for steps, index in TIERS.items():
        expected = blocks(composite(arrays[0], scattered, transmittance))
        actual = blocks(arrays[index])
        error = abs(actual - expected).max(axis=-1)[mask]
        assert error.max() <= TOLERANCE[steps], (name, steps, error.max(), np.argwhere(
            (abs(actual - expected).max(axis=-1) > TOLERANCE[steps]) & mask)[:8])
        reports.append(f'{steps} steps max {error.max():.2f}')
    # Without sun scattering the same medium only dims and adds ambient light.
    dark_s, dark_t = model['dark']
    error = abs(blocks(arrays[4]) - blocks(composite(arrays[0], dark_s, dark_t))).max(axis=-1)[mask]
    assert error.max() <= TOLERANCE[48], (name, 'dark', error.max())
    reports.append(f'no sun {error.max():.2f}')
    # Shafts: blocks whose rays cross sunlit fog are brighter than the shadowed fog beside them.
    gain = (blocks(arrays[1]) - blocks(arrays[4])).mean(axis=-1)
    v = blocks(visible[..., None])[..., 0]
    shafts, shade = gain[mask & (v > .2)], gain[mask & (v < .02)]
    assert len(shafts) > 40 and len(shade) > 40 and shafts.min() > shade.max() + 2, \
        (name, len(shafts), len(shade), shafts.min(), shade.max())
    # The single map and its own clear frame give the same shafts.
    error = abs(blocks(arrays[5]) - blocks(composite(arrays[6], scattered, transmittance))).max(axis=-1)[mask]
    assert error.max() <= TOLERANCE[48] + 1, (name, 'single map', error.max())
    reports.append(f'single map {error.max():.2f}')

    # Clouds shadow the sunlit floor and the shafts, move with time and repeat exactly.
    clouded, still, later, repeat = arrays[7], arrays[8], arrays[9], arrays[10]
    assert np.array_equal(clouded, repeat), (name, 'repeat')
    shaded = (arrays[1] - clouded).max(axis=-1)
    assert (shaded > 8).sum() > 500 and (shaded < -2).sum() == 0, (name, 'cloud shadow', (shaded > 8).sum())
    tick = abs(still - clouded).max(axis=-1)
    moved = abs(later - clouded).max(axis=-1)
    assert tick.mean() < .25 and tick.max() <= 24, (name, 'one tick', tick.mean(), tick.max())
    assert (moved > 8).sum() > 10 * max(1, (tick > 8).sum()), (name, 'motion', (moved > 8).sum(), (tick > 8).sum())

    # Smoke darkens the volume and the lantern lights the fog around it.
    smoke = arrays[11]
    center = project((-2, 1.2, 3))
    light = project((2.5, 1, 3))
    assert abs(smoke[center[1], center[0]] - arrays[0][center[1], center[0]]).max() > 12, (name, 'smoke')
    near = smoke[light[1] - 3:light[1] + 4, light[0] - 3:light[0] + 4].mean(axis=(0, 1))
    base = arrays[0][light[1] - 3:light[1] + 4, light[0] - 3:light[0] + 4].mean(axis=(0, 1))
    assert near[0] > base[0] + 10 and near[0] - base[0] > near[2] - base[2], (name, 'lantern', near, base)

    # HDR fogs the linear world before grading.
    hdr = abs(arrays[13] - arrays[12]).max(axis=-1)
    assert (hdr > 20).sum() > 2000, (name, 'hdr', (hdr > 20).sum())
    assert results[13]['format'] == 'rgba16f', (name, results[13]['format'])
    print(f'{name}: reference blocks {mask.sum()}: ' + ', '.join(reports), flush=True)
    print(f'{name}: shafts {len(shafts)} blocks brighter by >= {shafts.min():.1f} than {len(shade)} shaded; '
          f'cloud shadow {(shaded > 8).sum()} px; one tick changed {(tick > 8).sum()} px, two seconds '
          f'{(moved > 8).sum()} px', flush=True)
    clear = results[0]['ms']
    print(f'{name}: median frame ms at {WIDTH}x{HEIGHT}: none {clear:.2f}, ' + ', '.join(
        f'{s} steps {results[i]["ms"]:.2f}' for s, i in sorted(TIERS.items())), flush=True)
    return images


def project(point):
    ray, _ = rays()
    d = np.asarray(point) - EYE
    d /= np.linalg.norm(d)
    j, i = np.unravel_index(np.argmax(ray @ d), ray.shape[:2])
    return int(i), int(j)


def parity(sdl, web):
    worst = 0
    for n, (a, b) in enumerate(zip(sdl, web)):
        diff = np.asarray(ImageChops.difference(a, b)).max(axis=-1)
        over = int((diff > 6).sum())
        # Both run the same WebGPU renderer, but the rasterizers differ (lavapipe and SwiftShader).
        # Shadow edges and the single map's acne on the floor differ by texel ties already without fog.
        assert over <= WIDTH * HEIGHT // 100, ('SDL vs web', n, FRAMES[n], over, diff.max())
        worst = max(worst, over)
    print(f'SDL and web agree: at most {worst} pixels per frame differ by more than 6/255')


def run(root, out, repeats):
    model = {'sun': reference(1), 'dark': reference(0)[:2]}
    native, browser = root / 'native', root / 'browser'
    build(native, 'atmosphere', web=False)
    args = [','.join(map(str, frame)) for frame in FRAMES]
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), 'review', str(repeats), *args],
                                    cwd=native, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=900)
    sdl = check(native, [json.loads(line) for line in lines.splitlines()], out, True, model)
    build(browser, 'atmosphere', web=True)
    case = dict(width=WIDTH, height=HEIGHT, frames=FRAMES, repeats=repeats, quality='review')
    web = check(native, webgl(browser, 'atmosphere', {'doorway': case})['doorway'], out, False, model)
    parity(sdl, web)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and web captures in a new directory.')
    parser.add_argument('--repeats', type=int, default=5, help='Timed draws per frame.')
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-atmosphere-') as temp:
        run(Path(temp), options.out, options.repeats)
