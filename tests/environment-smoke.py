"""Rotate a known light past chrome, satin metal and matte clay in SDL and the browser."""
import argparse
import base64
import io
import json
from math import cos, hypot, sin
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops, ImageStat

from render_probe import build, webgl


WIDTH, HEIGHT = 432, 156
MAP_BYTES = 6 * 8 * (24 + 2)**2 * 8
TURN = .95
# A negative intensity asks the fixture to remove the environment. Zero keeps
# the map bound and removes indirect light, including the fallback ambient.
SHOTS = [('initial', 0, -1), ('west', -TURN, 1), ('front', 0, 1), ('east', TURN, 1),
         ('dim', TURN, .25), ('black', TURN, 0), ('back', -TURN, 1), ('off', 0, -1),
         ('reload', -TURN, 1), ('end', 0, -1)]


def highlight(image, center):
    # Inspect the interior of a ball with a projected radius of 48 pixels.
    # Find the centroid and area of the lobe at half its peak contrast.
    pixels = image.convert('L').load()
    samples = [(x + .5, y + .5, pixels[center + x, 71 - y])
               for y in range(-41, 41) for x in range(-41, 41) if (x + .5)**2 + (y + .5)**2 < 41**2]
    levels = [v for _, _, v in samples]
    low, high = min(levels), max(levels)
    assert high - low > 40, (center, low, high)
    lit = [(x, y) for x, y, v in samples if v >= (low + high) / 2]
    return sum(x for x, y in lit) / len(lit), sum(y for x, y in lit) / len(lit), high, len(lit)


def mirror(angle):
    # For a polished sphere the normal at the highlight bisects the viewing
    # and incoming directions. Predict the screen offset independently of the atlas.
    eye = (3, -.125, 80)
    light = (.96*sin(angle), .28, .96*cos(angle))
    half = [l + v/hypot(*eye) for v, l in zip(eye, light)]
    return 48*half[0]/hypot(*half), 48*half[1]/hypot(*half)


def check_light(views, host):
    centers = []
    for shot, angle in [('west', -TURN), ('front', 0), ('east', TURN)]:
        chrome = highlight(views[shot], 72)
        satin = highlight(views[shot], 216)
        x, y = mirror(angle)
        assert hypot(chrome[0] - x, chrome[1] - y) < 4, (host, shot, chrome, (x, y))
        assert chrome[2] > 200 and chrome[2] > satin[2] + 15, (host, shot, chrome, satin)
        assert satin[3] > 2 * chrome[3], (host, shot, chrome, satin)
        centers.append((chrome[0], satin[0]))
        print(f'{host} {shot} mirror offset ({chrome[0]:.1f}, {chrome[1]:.1f}) px, '
              f'chrome/satin half-peak areas {chrome[3]}/{satin[3]} px', flush=True)
    assert centers[2][1] - centers[0][1] > 16, (host, centers)

    # A fluted dielectric vessel gets a broad diffuse response on each side.
    def clay(shot, x):
        patch = views[shot].crop((x, 63, x + 16, 91)).convert('L')
        return ImageStat.Stat(patch).mean[0]

    for near, far, x in [('west', 'east', 338), ('east', 'west', 366)]:
        gain = clay(near, x) - clay(far, x)
        assert gain > 12, (host, near, 'diffuse response', gain)
    assert clay('east', 366) > clay('dim', 366) + 15, host
    assert clay('initial', 366) > 20 and clay('black', 366) < 1, host
    for original, repeats in [('west', ('back', 'reload')), ('initial', ('off', 'end'))]:
        for repeat in repeats:
            assert views[original].tobytes() == views[repeat].tobytes(), (host, original, repeat)


def check(folder, results, out, web):
    host = 'web' if web else 'sdl'
    live = False
    views = {}
    for i, ((shot, _, intensity), data) in enumerate(zip(SHOTS, results, strict=True)):
        source = io.BytesIO(base64.b64decode(data.pop('png'))) if web else folder / f'{i}.png'
        active = intensity >= 0
        added = active and not live
        live = active
        assert data['hdr'] == 'active' and data['bytes'] == active * MAP_BYTES, (host, shot, data)
        # The first frame also uploads geometry and a white texel, both immutable.
        if i:
            assert data['upload'] == added * MAP_BYTES, (host, shot, data)
        if web:
            assert data.pop('maps') == live, (shot, data)
        with Image.open(source) as image:
            assert image.size == (WIDTH, HEIGHT)
            views[shot] = image.convert('RGB')
            if out:
                image.save(out / f'{host}-{shot}.png')
    check_light(views, host)
    return views


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'environment', web=False)
    args = [f'{r},{power}' for _, r, power in SHOTS]
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), *args],
                                    cwd=native, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
    stats = [json.loads(line) for line in lines.splitlines()]
    first = check(native, stats, out, web=False)
    build(browser, 'environment', web=True)
    request = dict(width=WIDTH, height=HEIGHT, shots=[(r, power) for _, r, power in SHOTS])
    results = webgl(browser, 'environment', {'studio': request})
    second = check(browser, results['studio'], out, web=True)
    # The browser runs the same renderer, so its counters match the desktop's shot by shot.
    assert results['studio'] == stats, (results['studio'], stats)
    worst = 0
    for shot in first:
        diff = ImageChops.difference(first[shot], second[shot])
        # Lavapipe and SwiftShader may cover a silhouette pixel differently. Allow a few such pixels.
        r, g, b = diff.split()
        strays = sum(ImageChops.lighter(ImageChops.lighter(r, g), b).histogram()[4:])
        worst = max(worst, strays)
        assert strays <= 16, (shot, strays, diff.getbbox())
    print(f'SDL and web passed {len(SHOTS)} frames, {MAP_BYTES} environment bytes, '
          f'at most {worst} pixels differ by more than 3/255')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and web captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-environment-') as temp:
        run(Path(temp), args.out)
