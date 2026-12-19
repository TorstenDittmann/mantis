"""Check 117 clustered lamps against point-light radiometry and compare SDL with the web."""
import argparse
import base64
import io
import json
from math import hypot, pi, sqrt
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl


# Odd dimensions put the world origin exactly at the middle pixel center.
WIDTH, HEIGHT = 225, 161
# 0: all lamps from above, 1: every third lamp dark, 2: perspective, 3: perspective with shadows.
FRAMES = [0, 1, 2, 3, 0]
LAMPS = [(column - 6, row - 4, (column + row) % 3) for row in range(9) for column in range(13)]
HEIGHT_ABOVE_FLOOR, POWER, RANGE = .6, 2, 1.25
# Under lamps, between pairs, at four-lamp centers, and beyond the edge of the grid.
PROBES = [(x, z) for x in (-6, -2, 0, 3, 6) for z in (-4, 0, 4)] + \
    [(-5.5, -4), (.5, 1), (2.5, -2.5), (-1.5, 3.5), (6.75, 0), (0, -4.75)]


def encode(radiance):
    v = min(1, .65 * radiance)
    return round(255 * (12.92*v if v <= .0031308 else 1.055*v**(1/2.4) - .055))


def reference(point, mode):
    x, z = point
    camera = hypot(x, 10, z)

    def reflected(lx, ly, lz):
        # A .25 dielectric with roughness 1, as in the courtyard reference.
        nv = 10 / camera
        vl = (-x*lx + 10*ly - z*lz) / camera
        vh = sqrt((1 + vl) / 2)
        fresnel = .04 + .96 * (1 - vh)**5
        return ly * ((1 - fresnel)*.25 + fresnel/(2*(nv + ly))) / pi

    daylight = .12*.25 + pi*reflected(0, 1, 0)
    pixel = [daylight] * 3
    for index, (lx, lz, channel) in enumerate(LAMPS):
        if mode == 1 and index % 3 == 0:
            continue
        dx, dz = lx - x, lz - z
        d = hypot(dx, HEIGHT_ABOVE_FLOOR, dz)
        if d < RANGE:
            incoming = POWER / d**2 * (1 - (d/RANGE)**4)**2
            pixel[channel] += incoming * reflected(dx/d, HEIGHT_ABOVE_FLOOR/d, dz/d)
    return [encode(c) for c in pixel]


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'many-lights', web=False)
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), *map(str, FRAMES)],
                                    cwd=native, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=120)
    stats = [json.loads(line) for line in lines.splitlines()]
    assert [s['faces'] for s in stats] == [0, 0, 0, 19, 0], stats
    assert stats[0]['lights'] == 117 and stats[1]['lights'] == 78, stats
    build(browser, 'many-lights', web=True)
    results = webgl(browser, 'many-lights', {'hall': dict(width=WIDTH, height=HEIGHT, frames=FRAMES)})['hall']
    worst = parity = 0
    for i, (mode, result) in enumerate(zip(FRAMES, results, strict=True)):
        # The browser runs the same renderer, so its light counters match the desktop's.
        assert {k: result[k] for k in stats[i]} == stats[i], (i, {k: result[k] for k in stats[i]}, stats[i])
        with Image.open(native / f'{i}.png') as sdl, \
                Image.open(io.BytesIO(base64.b64decode(result['png']))) as browser_image:
            images = {'sdl': sdl.convert('RGB'), 'web': browser_image.convert('RGB')}
        for name, image in images.items():
            assert image.size == (WIDTH, HEIGHT)
            if out:
                image.save(out / f'{name}-{i:02d}.png')
            if mode > 1:
                continue
            for point in PROBES:
                x, z = point
                actual = image.getpixel((WIDTH//2 + round(16*x), HEIGHT//2 + round(16*z)))
                target = reference(point, mode)
                error = max(abs(a-b) for a, b in zip(actual, target))
                assert error <= 3, (name, i, mode, point, actual, target)
                worst = max(worst, error)
        diff = ImageChops.difference(images['sdl'], images['web'])
        peak = max(top for _, top in diff.getextrema())
        if mode == 3:
            # Software rasterizers round isolated grazing shadow texels differently.
            stray = sum(max(pixel) > 2 for pixel in diff.get_flattened_data())
            assert peak <= 16 and stray <= WIDTH * HEIGHT // 100, ('SDL vs web', i, mode, peak, stray)
        else:
            parity = max(parity, peak)
            assert peak <= 2, ('SDL vs web', i, mode, peak, diff.getbbox())
        if mode >= 2:
            # Perspective frames must show many separate pools of colored light.
            colors = {pixel for pixel in images['sdl'].get_flattened_data() if max(pixel) - min(pixel) > 40}
            assert len(colors) > 500, (i, len(colors))
    print(f'{len(FRAMES)} frames of {len(LAMPS)} lamps, {len(PROBES)} probes, '
          f'max probe error {worst}/255, max unshadowed SDL and web difference {parity}/255, '
          f'up to {max(s["assignments"] for s in stats)} light-cluster pairs')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and web captures in a new directory.')
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-many-lights-') as temp:
        run(Path(temp), options.out)
