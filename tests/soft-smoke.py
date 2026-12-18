"""Check soft transparent edges against the camera depth on SDL and WebGL."""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl

SOFT, HARD, PERSPECTIVE = range(3)
FRAMES = (SOFT, HARD, PERSPECTIVE, SOFT)
WIDTH, HEIGHT = 192, 96
SHEET, WALL = (1, .9, .7), (.1, .3, .6)
STAGES = ['Shadow', 'Depth', 'Opaque', 'Transparent']


def srgb(x):
    x = max(0, min(1, x))
    return 255 * (12.92*x if x <= .0031308 else 1.055*x**(1/2.4)-.055)


def smoothstep(edge0, edge1, x):
    t = max(0, min(1, (x-edge0)/(edge1-edge0)))
    return t*t*(3-2*t)


def hit(mode, px, py):
    """The sheet point on this pixel's ray and its distance in front of the wall, or None near an edge."""
    nx, ny = (px+.5)/96 - 1, 1 - (py+.5)/48
    if mode == PERSPECTIVE:
        d = (nx*3/8, ny*1.5/8, -1)
        t = 8.4/(1 - .2*d[0])
        x, y = t*d[0], t*d[1]
        gap = (9 - t) * sum(c*c for c in d) ** .5
    else:
        x, y = 3*nx, 1.5*ny
        gap = .2 - (x+3)*.2 + 1
    # Skip pixels whose center lies within a pixel of a sheet edge.
    if abs(y) < 1/32 or abs(abs(y) - 1.5) < 1/16 or abs(abs(x) - 3) < 1/16:
        return None
    return x, y, gap


def expected(mode, px, py):
    found = hit(mode, px, py)
    if found is None:
        return None
    x, y, gap = found
    wall = tuple(map(srgb, WALL))
    if abs(x) > 3 or abs(y) > 1.5:
        return wall
    alpha = .5 * (smoothstep(0, 1, gap) if y > 0 and mode != HARD else 1)
    return tuple(srgb(s)*alpha + w*(1-alpha) for s, w in zip(SHEET, wall))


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


def check(folder, results, out, web, quality):
    host = ('webgl' if web else 'sdl') + '-' + quality
    shots, targets = {}, {}
    for i, (mode, data) in enumerate(zip(FRAMES, results, strict=True)):
        source = io.BytesIO(base64.b64decode(data.pop('png'))) if web else folder / f'{quality}-{i}.png'
        with Image.open(source) as image:
            assert image.size == (WIDTH, HEIGHT)
            rgb = image.convert('RGB')
            if out:
                image.save(out / f'{host}-{i:02}.png')
        stages = [s[0].upper() + s[1:] for s in data['stages']]
        # Only a soft draw schedules the camera depth prepass.
        assert stages == (STAGES if mode != HARD else [s for s in STAGES if s != 'Depth']), (host, i, stages)
        targets.setdefault(mode, data['targets'])
        assert data['targets'] == targets[mode], (host, i, data['targets'], targets)
        if mode in shots:
            assert shots[mode].tobytes() == rgb.tobytes(), (host, i, 'repeat changed')
            continue
        checked, worst = verify(rgb, mode, host)
        print(f'{host} frame {i}: {checked} pixels within {worst:.1f}/255', flush=True)
        shots[mode] = rgb
    # The camera depth target leaves with the last soft draw and returns with it.
    assert targets[HARD] < targets[SOFT], (host, targets)
    return shots


def run(root, out):
    # Guard the reference: the soft half must actually change across the sheet.
    faded = sum(expected(SOFT, px, 20) != expected(HARD, px, 20) for px in range(WIDTH))
    assert faded > 150, faded
    native, browser = root / 'native', root / 'browser'
    build(native, 'soft', web=False)
    build(browser, 'soft', web=True)
    samples = {}
    for quality in ('review', 'cinematic'):
        lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality, *map(str, FRAMES)], cwd=native,
                                        env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
        results = [json.loads(line) for line in lines.splitlines()]
        samples[quality] = results[0]['samples']
        first = check(native, results, out, False, quality)
        pages = webgl(browser, 'soft', {quality: dict(frames=FRAMES, quality=quality)})
        second = check(browser, pages[quality], out, True, quality)
        for mode in first:
            diff = ImageChops.difference(first[mode], second[mode]).convert('L')
            # Sheet edges may antialias differently. Every analytic pixel already matched on both hosts.
            edges = sum(diff.histogram()[4:])
            assert edges <= 2 * WIDTH, (quality, mode, edges, diff.getbbox())
    assert samples['review'] == 1 and samples['cinematic'] > 1, samples
    print(f'SDL and WebGL passed {len(FRAMES)} soft-edge frames with 1 and {samples["cinematic"]} samples')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and WebGL captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-soft-') as temp:
        run(Path(temp), args.out)
