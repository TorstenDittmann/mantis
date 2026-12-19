"""Check cascaded sun shadows on SDL and the web: thin casters at noon and sunset, blended cascade
transitions, contact shadows, local shadow budgets, per-cascade counts and shimmer under motion."""
import argparse
import base64
import io
import json
from math import cos, pi, sin, sqrt, tan
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl


WIDTH, HEIGHT = 241, 161
YARD, PAN, CONTACT, BUDGET = 0, 1, 2, 3
NOON, SUNSET = 0, 1
# scene, sun, cascades, stable texels, contact shadows, camera step or local shadow budget
FRAMES = [
    (YARD, NOON, 4, 1, 0, 0), (YARD, SUNSET, 4, 1, 0, 0), (YARD, SUNSET, 2, 1, 0, 0), (YARD, NOON, 3, 1, 0, 0),
    *[(PAN, SUNSET, 4, 1, 0, step) for step in range(6)],
    *[(PAN, SUNSET, 4, 0, 0, step) for step in range(6)],
    (CONTACT, SUNSET, 4, 1, 1, 0), (CONTACT, SUNSET, 4, 1, 0, 0),
    (BUDGET, NOON, 4, 1, 0, 7), (BUDGET, NOON, 4, 1, 0, 24), (BUDGET, NOON, 1, 1, 0, 1),
]
CASTERS = [((-1.2, 1.5, 7), (.06, 3, .06)), ((1, 1.5, 3), (.06, 3, .06)), ((-2, 1.5, -8), (.06, 3, .06)),
           ((2, 1.5, -16), (.06, 3, .06)), ((-.5, 1.2, 5.5), (1.6, .8, .03)), ((-4, 2, -28), (.4, 4, .4))]
SOFTNESS, TRANSITION, EXPOSURE = .04, .15, .65


def normalize(v):
    n = sqrt(sum(c * c for c in v))
    return tuple(c / n for c in v)


def cross(a, b):
    return (a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0])


def dot(a, b):
    return sum(x * y for x, y in zip(a, b))


def sun(kind):
    return normalize((.25, 1, .15) if kind == NOON else (-.8, .2, .3))


def camera(scene, step):
    if scene == PAN:
        pixel = 2 * 8 * tan(pi / 6) / HEIGHT
        return (step * pixel, 8, 0), (step * pixel, 7, 0), (0, 0, -1)
    return (0, 3, 10), (0, 0, 5), (0, 1, 0)


def floor_point(scene, step, i, j):
    """World point on the floor under the center of pixel (i, j), or None."""
    eye, target, up = camera(scene, step)
    z = normalize(tuple(e - t for e, t in zip(eye, target)))
    x = normalize(cross(up, z))
    y = cross(z, x)
    ys = 1 / tan(pi / 6)
    xs = ys / (WIDTH / HEIGHT)
    nx, ny = (i + .5) / WIDTH * 2 - 1, 1 - (j + .5) / HEIGHT * 2
    view = (nx / xs, ny / ys, -1)
    ray = tuple(x[k]*view[0] + y[k]*view[1] + z[k]*view[2] for k in range(3))
    if ray[1] >= -1e-6:
        return None
    t = -eye[1] / ray[1]
    p = tuple(e + t * r for e, r in zip(eye, ray))
    return p if -29 < p[0] < 29 and -60 < p[2] < 24 else None


def blocked(p, l):
    for center, size in CASTERS:
        near, far = 0, 1e9
        for k in range(3):
            lo, hi = center[k] - size[k] / 2, center[k] + size[k] / 2
            if abs(l[k]) < 1e-9:
                if not lo <= p[k] <= hi:
                    break
                continue
            a, b = (lo - p[k]) / l[k], (hi - p[k]) / l[k]
            near, far = max(near, min(a, b)), min(far, max(a, b))
        else:
            if near <= far:
                return True
    return False


def encode(radiance):
    v = min(1, EXPOSURE * radiance)
    return round(255 * (12.92*v if v <= .0031308 else 1.055*v**(1/2.4) - .055))


def floor_value(p, eye, l, lit):
    """The .25 stone dielectric at roughness 1 under the sun, matching directBrdf."""
    v = normalize(tuple(e - c for e, c in zip(eye, p)))
    h = normalize(tuple(a + b for a, b in zip(v, l)))
    nl, nv, vh = max(0, l[1]), max(0, v[1]), max(0, dot(v, h))
    fresnel = .04 + .96 * (1 - vh)**5
    direct = pi * nl * ((1 - fresnel) * .25 / pi + fresnel / pi * .5 / (nl + nv)) if lit else 0
    return encode(.12 * .25 + direct)


def depth_of(p, scene, step):
    eye, target, _ = camera(scene, step)
    forward = normalize(tuple(t - e for e, t in zip(eye, target)))
    return dot(tuple(a - b for a, b in zip(p, eye)), forward)


def cascade_at(depth, splits):
    for i, split in enumerate(splits):
        if depth <= split['far']:
            return i
    return None


DISK = [(r / 3 * cos(2 * pi * k / 16), r / 3 * sin(2 * pi * k / 16)) for r in (1, 2, 3) for k in range(16)]


def check_yard(image, frame, splits):
    """Compare floor pixels with certain lit or shadowed classifications. Return per-cascade counts."""
    scene, kind, step = frame[0], frame[1], frame[5]
    l, eye = sun(kind), camera(scene, step)[0]
    checked, worst = [0] * len(splits), 0
    last = splits[-1]['far']
    fade = last - (last - (splits[-2]['far'] if len(splits) > 1 else 1)) * TRANSITION
    for j in range(0, HEIGHT, 2):
        for i in range(0, WIDTH, 2):
            p = floor_point(scene, step, i, j)
            q = floor_point(scene, step, i + 1, j)
            if p is None or q is None:
                continue
            depth = depth_of(p, scene, step)
            if depth >= fade:
                continue
            c = cascade_at(depth, splits)
            footprint = sqrt(sum((a - b) ** 2 for a, b in zip(p, q)))
            # Cover penumbra, normal offset, two texels of the coarser blended cascade and the pixel.
            texel = splits[min(c + 1, len(splits) - 1)]['texel']
            margin = SOFTNESS + 3 * texel + 1.5 * footprint
            shadowed = blocked(p, l)
            # Thin shadows are narrower than the margin, so search the whole disk.
            if any(blocked((p[0] + dx * margin, p[1], p[2] + dz * margin), l) != shadowed for dx, dz in DISK):
                continue
            actual = image.getpixel((i, j))[:3]
            target = floor_value(p, eye, l, not shadowed)
            error = max(abs(a - target) for a in actual)
            assert error <= 3, ('pixel', frame, (i, j), p, shadowed, actual, target)
            worst = max(worst, error)
            checked[c] += 1
    return checked, worst


def shimmer(images):
    """Pixels that change after shifting the previous frame by the camera's one-pixel step."""
    changed = []
    for a, b in zip(images, images[1:]):
        count = 0
        for j in range(HEIGHT):
            for i in range(WIDTH - 1):
                pa, pb = a.getpixel((i + 1, j)), b.getpixel((i, j))
                count += max(abs(x - y) for x, y in zip(pa[:3], pb[:3])) > 2
        changed.append(count)
    return changed


def check(native_dir, results, out, native):
    name = 'sdl' if native else 'web'
    images, reports = [], []
    parity = 0
    for n, (frame, result) in enumerate(zip(FRAMES, results, strict=True)):
        scene, kind, count, stable, contact, parameter = frame
        native_file = native_dir / f'{n}.png'
        file = native_file if native else io.BytesIO(base64.b64decode(result.pop('png')))
        image = Image.open(file).convert('RGB')
        assert image.size == (WIDTH, HEIGHT)
        images.append(image)
        if out:
            image.save(out / f'{name}-{n:02d}.png')
        splits = result['splits']
        assert len(splits) == count and all(a['far'] < b['far'] for a, b in zip(splits, splits[1:])), result
        # Every cascade draws the same casters. The counts appear in the profile.
        casters = 2 if scene == CONTACT else 1
        assert result['cascades'] == [dict(drawCalls=casters, triangles=12 * (2 if scene == CONTACT else 6))] * count, \
            (name, n, result['cascades'])
        assert result['depth'] == bool(contact), (name, n, result)
        if scene == BUDGET:
            # Point lights cost six faces, the spot one. The nearest casters keep their shadows first.
            expected = {7: (7, 1), 24: (13, 0), 1: (1, 2)}[parameter]
            assert (result['faces'], result['dropped']) == expected, (name, n, result)
        if scene == YARD:
            checked, worst = check_yard(image, frame, splits)
            assert all(c >= 40 for c in checked), ('cascade coverage', name, frame, checked)
            reports.append(f'{"noon" if kind == NOON else "sunset"} x{count}: {sum(checked)} probes '
                           f'{checked} max error {worst}')
        atlas = 4 * 1024 * 1024 * count
        local = 4 * 128 * 128 * 24 if scene == BUDGET and result['faces'] else 0
        extra = 4 * WIDTH * HEIGHT if contact else 0
        assert result['bytes'] == atlas + local + extra + 8 * WIDTH * HEIGHT, (name, n, result)
        if not native:
            with Image.open(native_file) as sdl:
                diff = ImageChops.difference(image, sdl.convert('RGB'))
            peak = max(p for _, p in diff.getextrema())
            hist = diff.convert('L').histogram()
            over = sum(hist[6:])
            # Both run the same WebGPU renderer. Allow isolated texel ties along shadow edges.
            assert over <= WIDTH * HEIGHT // 400, ('SDL vs web', n, frame, peak, over, diff.getbbox())
            parity = max(parity, over)
    stable = shimmer(images[4:10])
    unstable = shimmer(images[10:16])
    assert max(stable) <= 3, ('shimmer', name, stable)
    assert min(unstable) > 3 * max(1, max(stable)), ('unsnapped control', name, unstable)
    on, off = images[16], images[17]
    darker = sum(1 for a, b in zip(on.get_flattened_data(), off.get_flattened_data()) if max(b) - max(a) > 4)
    brighter = sum(1 for a, b in zip(on.get_flattened_data(), off.get_flattened_data()) if max(a) - max(b) > 2)
    assert darker >= 20 and brighter == 0, ('contact shadows', name, darker, brighter)
    print(f'{name}: ' + '; '.join(reports), flush=True)
    print(f'{name}: shimmer pixels per step {stable} snapped, {unstable} unsnapped; '
          f'contact shadows darkened {darker} pixels', flush=True)
    if not native:
        print(f'SDL and web frames agree, at most {parity} pixels differ by more than 5/255')


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'cascades', web=False)
    args = [','.join(map(str, frame)) for frame in FRAMES]
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), *args],
                                    cwd=native, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=300)
    sdl = [json.loads(line) for line in lines.splitlines()]
    check(native, sdl, out, native=True)
    build(browser, 'cascades', web=True)
    case = dict(width=WIDTH, height=HEIGHT, frames=FRAMES)
    web = webgl(browser, 'cascades', {'yard': case})['yard']
    check(native, web, out, native=False)
    # The browser runs the same renderer, so its counters match the desktop's frame by frame.
    for n, (a, b) in enumerate(zip(sdl, web)):
        keys = ('cascades', 'faces', 'dropped', 'targets', 'bytes', 'releases', 'depth')
        assert {k: a[k] for k in keys} == {k: b[k] for k in keys}, ('counters', n, a, b)
        # One depth atlas per cascade set and a depth target with contact shadows stay live.
        assert b['live'] >= 1, ('live depth textures', n, b['live'])
    print(f'web counters match SDL in all {len(web)} frames; target releases {web[-1]["releases"]}')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and web captures in a new directory.')
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-cascades-') as temp:
        run(Path(temp), options.out)
