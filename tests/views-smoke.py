"""Check camera views, render textures and lens effects on SDL and WebGL."""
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


PLAIN, LENSED, KEEP, MAIN_LENS, SELF, EMPTY, HDR, LIT = range(8)
FRAMES = (PLAIN, PLAIN, LENSED, KEEP, MAIN_LENS, SELF, EMPTY, HDR, HDR, LIT, PLAIN)
QUADRANTS = [(200, 40, 30), (30, 180, 60), (40, 70, 210), (230, 170, 40)]
BLUE, MAGENTA = (0, 0, 255), (255, 0, 255)
LEFT, TOP, SIZE = 32, 16, 64


def linear(byte):
    x = byte / 255
    return x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4


def graded(byte):
    """Display byte after the HDR pass: exposure 1, fitted ACES curve, sRGB transfer."""
    x = linear(byte)
    x = min(max(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0), 1)
    return 255 * (12.92 * x if x <= .0031308 else 1.055 * x ** (1 / 2.4) - .055)


def texel(i, j):
    """Checker texel (i, j) in 0..15. Odd cells hold half of the quadrant color."""
    color = QUADRANTS[(i >= 8) + 2 * (j >= 8)]
    return tuple(c * (2 if (i + j) % 2 == 0 else 1) // 2 for c in color)


def feed(x, y, mode):
    """Expected display color of view pixel (x, y), top row first."""
    if mode == SELF:
        return MAGENTA
    if mode in (LENSED, KEEP):
        bx, by = x // 8, y // 8
        color = texel(2 * bx + 1, 2 * by + 1)
        factor = .5 if by % 2 else 1
        ox, oy = (x + .5) / SIZE - .5, (y + .5) / SIZE - .5
        factor *= 1 - .5 * min(2 * (ox * ox + oy * oy), 1)
        return tuple(c * factor for c in color)
    return texel(x // 4, y // 4)


def expected(x, y, mode):
    if mode == HDR:
        # The view grades the card, then the world grades the monitor's emission again.
        inside = LEFT <= x < LEFT + SIZE and TOP <= y < TOP + SIZE
        return tuple(graded(round(graded(c))) if inside else graded(c) for c in expected(x, y, PLAIN))
    if mode == MAIN_LENS:
        sx, sy = x // 16 * 16 + 8, y // 16 * 16 + 8
        color = expected(sx, sy, PLAIN)
        return tuple(c * (.5 if (y // 16) % 2 else 1) for c in color)
    if mode != EMPTY and LEFT <= x < LEFT + SIZE and TOP <= y < TOP + SIZE:
        return feed(x - LEFT, y - TOP, mode)
    return BLUE


def pixels(image, mode, host):
    worst = 0
    for y in range(96):
        for x in range(192):
            want = expected(x, y, mode)
            got = image.getpixel((x, y))
            error = max(abs(a - b) for a, b in zip(want, got))
            worst = max(worst, error)
            assert error <= (4 if mode == HDR else 3), (host, mode, x, y, want, got)
    return worst


def check(folder, results, out, host, quality):
    shots = {}
    for i, (mode, data) in enumerate(zip(FRAMES, results, strict=True)):
        source = io.BytesIO(base64.b64decode(data.pop('png'))) if host == 'webgl' else folder / f'{i}.png'
        with Image.open(source) as image:
            assert image.size == (192, 96)
            rgb = image.convert('RGB')
            if out:
                image.save(out / f'{host}-{quality}-{i:02}.png')
        assert data['textures'] == (0 if mode == EMPTY else 1), (host, i, data)
        if host == 'sdl':
            assert (data['samples'] > 1) == (quality == 'cinematic'), (i, data)
        viewing = mode not in (KEEP, EMPTY)
        stages = [s.lower() for s in data['stages']]
        assert ('views' in stages) == viewing, (host, i, data)
        if viewing:
            assert stages.index('shadow') < stages.index('views') < stages.index('opaque'), (host, i, stages)
            # The checkered card and the lens pass. Each view skips the monitor that samples it.
            assert data['views'] == 2, (host, i, data)
        if mode == LIT:
            # A red point light in front of the card reaches the view through its own clusters.
            # The card has a diffuse base here, so only red rises, most near the center.
            center = rgb.getpixel((LEFT + 29, TOP + 34))  # A dark blue cell next to the light.
            plain = expected(LEFT + 29, TOP + 34, PLAIN)
            assert center[0] - plain[0] > center[1] - plain[1] + 30, (host, center, plain)
        else:
            pixels(rgb, mode, host)
        if mode in shots:
            assert shots[mode].tobytes() == rgb.tobytes(), (host, i, 'repeat changed')
        shots[mode] = rgb
    return shots


def run(root, out, qualities):
    native, browser = root / 'native', root / 'browser'
    build(native, 'views', web=False)
    build(browser, 'views', web=True)
    for quality in qualities:
        lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality, *map(str, FRAMES)], cwd=native,
                                        env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=120)
        first = check(native, [json.loads(line) for line in lines.splitlines()], out, 'sdl', quality)
        results = webgl(browser, 'views', {'views': dict(frames=FRAMES, quality=quality)})
        second = check(browser, results['views'], out, 'webgl', quality)
        worst = 0
        for mode in first:
            diff = ImageChops.difference(first[mode], second[mode])
            worst = max(worst, *(peak for _, peak in diff.getextrema()))
            assert worst <= 3, (quality, mode, worst, diff.getbbox())
        print(f'SDL and WebGL passed {len(FRAMES)} camera view frames at {quality} quality, '
              f'max RGB difference {worst}/255')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and WebGL captures in a new directory.')
    parser.add_argument('--quality', action='append', choices=['review', 'cinematic'],
                        help='Repeat for several presets. Defaults to review and cinematic.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-views-') as temp:
        run(Path(temp), args.out, args.quality or ['review', 'cinematic'])
