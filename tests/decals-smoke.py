"""Check projected decals across a corner, fading, attachment, eviction and wall removal on SDL and WebGL."""
import argparse
import base64
import io
import json
from math import floor, sqrt
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl

FULL, FADE, MOVED, EVICT, REMOVED, REBUILT = range(6)
FRAMES = (FULL, FADE, MOVED, EVICT, REMOVED, REBUILT, FULL)
WIDTH, HEIGHT = 192, 96
STRIPES = [(220, 40, 40), (40, 200, 60), (40, 60, 220)]
BROWN = (120, 80, 40)
BLACK = (0, 0, 0)


def srgb(x):
    x = max(0, min(1, x))
    return 255 * (12.92*x if x <= .0031308 else 1.055*x**(1/2.4)-.055)


PILLAR, WALL = (srgb(.3),)*3, (srgb(.5),)*3


def blend(source, alpha, destination):
    return tuple(s*alpha + d*(1-alpha) for s, d in zip(source, destination))


def inside(x, y, left, right, bottom, top):
    return left <= x < right and bottom <= y < top


def color(mode, x, y):
    """The expected color at a world point on the z = 0 view plane."""
    shift = .25 if mode == MOVED else 0
    # The pillar is a 2 x 2 square turned 45 degrees, so its silhouette spans the diagonal.
    if abs(x + 1.5) < sqrt(2):
        base = PILLAR
        if inside(x, y, -2.5, -.5, -1, 1):
            # The image keeps its proportions across both faces. The middle stripe covers the corner.
            paint = STRIPES[floor((x + 2.5) / 2 * 3)]
            base = blend(paint, .5, base) if mode >= EVICT else paint
        return base
    if mode == REMOVED or not .25 + shift <= x < 3 + shift:
        return BLACK
    base = WALL
    if mode < REMOVED and inside(x, y, 1 + shift, 2 + shift, -.5, .5):
        base = blend(BROWN, .5, base) if mode == FADE else BROWN
    if mode == EVICT and inside(x, y, 2.25, 2.75, -1, -.5):
        base = STRIPES[floor((x - 2.25) / .5 * 3)]
    return base


def expected(mode, px, py):
    """The color at a pixel center, or None near an edge where rasterization may choose either side."""
    def at(dx, dy):
        return color(mode, (px + .5 + dx)/32 - 3, 1.5 - (py + .5 + dy)/32)
    center = at(0, 0)
    if any(at(dx, dy) != center for dx in (-.75, 0, .75) for dy in (-.75, 0, .75)):
        return None
    return center


def verify(image, mode, label):
    checked = worst = 0
    for py in range(HEIGHT):
        for px in range(WIDTH):
            target = expected(mode, px, py)
            if target is None:
                continue
            actual = image.getpixel((px, py))
            error = max(abs(a-b) for a, b in zip(actual, target))
            if error > 2.6:
                raise AssertionError((label, mode, px, py, tuple(round(c, 1) for c in target), actual))
            worst = max(worst, error)
            checked += 1
    return checked, worst


def seam(image, mode):
    """Both columns that meet at the pillar's corner show the middle stripe, with no gap or wall between."""
    for py in range(20, 76):
        for px in (47, 48):
            target = expected(mode, px, py)
            assert target is not None and target != PILLAR, ('seam', px, py)
            actual = image.getpixel((px, py))
            assert max(abs(a-b) for a, b in zip(actual, target)) <= 2.6, ('seam', px, py, actual)


def check(folder, results, out, web, quality):
    host = ('webgl' if web else 'sdl') + '-' + quality
    shots = {}
    for i, (mode, data) in enumerate(zip(FRAMES, results, strict=True)):
        source = io.BytesIO(base64.b64decode(data.pop('png'))) if web else folder / f'{quality}-{i}.png'
        with Image.open(source) as image:
            assert image.size == (WIDTH, HEIGHT)
            rgb = image.convert('RGB')
            if out:
                image.save(out / f'{host}-{i:02}.png')
        stages = [s[0].upper() + s[1:] for s in data['stages']]
        assert 'Transparent' in stages, (host, i, stages)
        if mode in shots:
            assert shots[mode].tobytes() == rgb.tobytes(), (host, i, 'repeat changed')
            continue
        checked, worst = verify(rgb, mode, host)
        if mode != REMOVED:
            seam(rgb, mode)
        print(f'{host} frame {i}: {checked} pixels within {worst:.1f}/255', flush=True)
        shots[mode] = rgb
    return shots


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'decals', web=False)
    build(browser, 'decals', web=True)
    samples = {}
    for quality in ('review', 'cinematic'):
        lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality, *map(str, FRAMES)], cwd=native,
                                        env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
        results = [json.loads(line) for line in lines.splitlines()]
        samples[quality] = results[0]['samples']
        first = check(native, results, out, False, quality)
        pages = webgl(browser, 'decals', {quality: dict(frames=FRAMES, quality=quality)})
        second = check(browser, pages[quality], out, True, quality)
        for mode in first:
            diff = ImageChops.difference(first[mode], second[mode]).convert('L')
            # Only antialiased silhouettes and image edges may differ between the hosts.
            edges = sum(diff.histogram()[4:])
            assert edges <= 2 * HEIGHT, (quality, mode, edges, diff.getbbox())
    assert samples['review'] == 1 and samples['cinematic'] > 1, samples
    print(f'SDL and WebGL passed {len(FRAMES)} decal frames with 1 and {samples["cinematic"]} samples')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and WebGL captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-decals-') as temp:
        run(Path(temp), args.out)
