"""Check HDR bloom against a CPU reference of the same filter chain on SDL and WebGL."""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile

import numpy as np
from PIL import Image

from render_probe import build, webgl

# A dark room with a red lamp strip and a green LED above the threshold, a dim panel below the
# soft knee and a white panel inside it. Bounds are pixels from the top left.
WIDTH, HEIGHT = 256, 144
QUADS = [
    dict(Bounds=(0, 0, WIDTH, HEIGHT), Radiance=(.02, .018, .025)),
    dict(Bounds=(24, 30, 150, 34), Radiance=(6, 1.2, .4)),
    dict(Bounds=(200, 40, 204, 44), Radiance=(.3, 5, .8)),
    dict(Bounds=(24, 90, 90, 120), Radiance=(.4, .4, .4)),
    dict(Bounds=(150, 90, 230, 120), Radiance=(.9, .9, .9)),
]
DEFAULT = dict(Threshold=1, Intensity=.8, Scatter=.7, Softness=.5)
SHOTS = [
    ('off', 0, None, 1),
    ('default', 0, DEFAULT, 1),
    ('silent', 0, dict(DEFAULT, Intensity=0), 1),
    ('dark', -2, DEFAULT, 1),
    ('wide', 0, dict(Threshold=.5, Intensity=1.5, Scatter=1, Softness=0), 1),
    ('blocks', 0, DEFAULT, 4),
    ('again', 0, None, 1),
]
STUDY = dict(Width=WIDTH, Height=HEIGHT, Quads=QUADS,
             Shots=[dict(Stops=s, Bloom=b, PixelSize=p) for _, s, b, p in SHOTS])


def levels(width, height):
    n = 1
    while n < 7 and min(width >> (n + 1), height >> (n + 1)) >= 2:
        n += 1
    return n


def world():
    image = np.zeros((HEIGHT, WIDTH, 3))
    for q in QUADS:
        x0, y0, x1, y1 = q['Bounds']
        image[y0:y1, x0:x1] = q['Radiance']
    return image


def sample(texture, u, v):
    """Bilinear, clamped to the edge, with texel centers at (i + .5) / size."""
    h, w = texture.shape[:2]
    x, y = u * w - .5, v * h - .5
    x0, y0 = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = (x - x0)[..., None], (y - y0)[..., None]
    def at(i, j):
        return texture[np.clip(j, 0, h - 1), np.clip(i, 0, w - 1)]
    return ((at(x0, y0) * (1 - fx) + at(x0 + 1, y0) * fx) * (1 - fy)
            + (at(x0, y0 + 1) * (1 - fx) + at(x0 + 1, y0 + 1) * fx) * fy)


def grid(w, h):
    return np.meshgrid((np.arange(w) + .5) / w, (np.arange(h) + .5) / h)


def downsample(source, w, h):
    u, v = grid(w, h)
    th, tw = source.shape[:2]
    def tap(dx, dy):
        return sample(source, u + dx / tw, v + dy / th)
    inner = tap(-1, -1) + tap(1, -1) + tap(-1, 1) + tap(1, 1)
    corners = tap(-2, -2) + tap(2, -2) + tap(-2, 2) + tap(2, 2)
    edges = tap(0, -2) + tap(-2, 0) + tap(2, 0) + tap(0, 2)
    return tap(0, 0) * .125 + inner * .125 + corners * .03125 + edges * .0625


def upsample(source, w, h):
    u, v = grid(w, h)
    th, tw = source.shape[:2]
    def tap(dx, dy):
        return sample(source, u + dx / tw, v + dy / th)
    total = tap(0, 0) * 4 + (tap(1, 0) + tap(-1, 0) + tap(0, 1) + tap(0, -1)) * 2
    total += tap(1, 1) + tap(-1, -1) + tap(1, -1) + tap(-1, 1)
    return total / 16


def bloom(radiance, exposure, glow):
    threshold, knee = glow['Threshold'], glow['Threshold'] * glow['Softness']
    sizes = [(max(1, WIDTH >> (i + 1)), max(1, HEIGHT >> (i + 1))) for i in range(levels(WIDTH, HEIGHT))]
    rgb = np.minimum(np.maximum(downsample(radiance, *sizes[0]), 0) * exposure, 256)
    brightness = rgb.max(axis=2, keepdims=True)
    soft = np.clip(brightness - threshold + knee, 0, 2 * knee)
    soft = soft * soft / (4 * knee + 1e-5)
    down = [rgb * np.maximum(soft, brightness - threshold) / np.maximum(brightness, 1e-5)]
    for size in sizes[1:]:
        down.append(downsample(down[-1], *size))
    scatter = .05 + .9 * glow['Scatter']
    result = down[-1]
    for i in range(len(down) - 2, -1, -1):
        result = down[i] * (1 - scatter) + upsample(result, *sizes[i]) * scatter
    return result


def encode(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= .0031308, 12.92 * x, 1.055 * np.power(x, 1 / 2.4) - .055)


def reference(stops, glow, block):
    exposure = 2. ** stops
    radiance = world()
    x = radiance * exposure
    if glow and glow['Intensity'] > 0:
        u, v = grid(WIDTH, HEIGHT)
        x = x + sample(bloom(radiance, exposure, glow), u, v) * glow['Intensity']
    mapped = np.clip(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0, 1)
    image = np.round(255 * encode(mapped))
    if block > 1:
        # Each block repeats the pixel at its center, glow included.
        cols = np.minimum(np.arange(WIDTH) // block * block + block // 2, WIDTH - 1)
        rows = np.minimum(np.arange(HEIGHT) // block * block + block // 2, HEIGHT - 1)
        image = image[rows][:, cols]
    return image


def check(frames, name, out, native=None):
    worst, images = [], {}
    count = None
    for i, (data, (shot, stops, glow, block)) in enumerate(zip(frames, SHOTS, strict=True)):
        label = f'{name}-{shot}'
        source = native / f'{i}.png' if native else io.BytesIO(base64.b64decode(data.pop('png')))
        with Image.open(source) as image:
            actual = np.asarray(image.convert('RGB'), dtype=float)
            if out:
                image.save(out / f'{label}.png')
        expected = reference(stops, glow, block)
        if out and name.startswith('sdl-review'):
            Image.fromarray(expected.astype(np.uint8)).save(out / f'reference-{shot}.png')
        error = np.abs(actual - expected)
        if error.max() > 3:
            y, x, c = np.unravel_index(error.argmax(), error.shape)
            raise AssertionError((label, (int(x), int(y)), expected[y, x].tolist(), actual[y, x].tolist()))
        worst.append(error.max())
        images[shot] = actual
        assert data['status'] == 'active', (label, data)
        expected_levels = levels(WIDTH, HEIGHT) if glow else 0
        assert data['levels'] == expected_levels, (label, data)
        # The chain adds a halving and an upsample target per level, less one upsample.
        if glow is None:
            count = count or data['count']
            assert data['count'] == count, (label, data)
        else:
            assert data['count'] == count + 2 * expected_levels - 1, (label, data, count)
    # Glow must reach past the strip and the LED, fade with distance and not light the dim panel.
    on, off = images['default'], images['off']
    assert on[40, 80, 0] - off[40, 80, 0] >= 20, (name, on[40, 80], off[40, 80])
    assert on[42, 210, 1] - off[42, 210, 1] >= 10, (name, on[42, 210], off[42, 210])
    assert abs(on[105, 50] - off[105, 50]).max() <= 2, (name, on[105, 50], off[105, 50])
    assert 0 <= (on[140, 4] - off[140, 4]).max() <= 12, (name, on[140, 4], off[140, 4])
    assert np.array_equal(images['silent'], off), name
    assert np.array_equal(images['again'], off), name
    print(f'{name}: {len(frames)} frames, max error {max(worst):.0f}/255', flush=True)


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'bloom', web=False)
    requests = {}
    for quality in ('review', 'cinematic'):
        output = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality], cwd=native,
                                         input=json.dumps(STUDY).encode(), timeout=90,
                                         env=dict(os.environ, XDG_RUNTIME_DIR=str(root)))
        check([json.loads(line) for line in output.splitlines()], 'sdl-' + quality, out, native)
        requests['webgl-' + quality] = dict(quality=quality, study=STUDY)
    build(browser, 'bloom', web=True)
    for name, frames in webgl(browser, 'bloom', requests).items():
        check(frames, name, out)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep reference and host PNGs in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-bloom-') as temp:
        run(Path(temp), args.out)
