"""Compare SDL and web courtyard lighting to point and spot radiometry at known floor positions."""
import argparse
import base64
import io
import json
from math import cos, hypot, pi, radians, sqrt
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl


# Odd dimensions put the world origin exactly at the middle pixel center.
WIDTH, HEIGHT = 193, 129
RED, GREEN, BLUE, ALL = 1, 2, 4, 7
# Enabled mask, shadow mask, position of the moving block (0 removes it).
FRAMES = [
    (0, 0, 0), (RED, 0, 0), (GREEN, 0, 0), (BLUE, 0, 0), (ALL, 0, 0),
    (ALL, ALL, 0), (ALL, ALL, RED), (ALL, ALL, GREEN), (ALL, ALL, BLUE),
    (ALL, RED, BLUE), (BLUE, ALL, BLUE), (GREEN, GREEN, GREEN),
    (0, ALL, 0), (RED, RED, RED), (ALL, 0, RED), (0, 0, 0)
]
# Each source has its own channel. The three shadow probes lie on rays through
# the block centers on the -Y and +Z point-light faces and the spotlight axis.
SHADOWS = [(-3, .5), (3, 1.75), (0, 0)]
PROBES = SHADOWS + [
    (-3, -1), (3, -1),                 # Under each point light
    (-3, -3.5), (-3, 2.75), (-3, 3.875),  # Near, approaching range, outside range
    (1.5, 0), (2.5, 0), (0, 3), (0, -2)  # Cone transition, outside, below lamp, far side
]
SOURCES = [((-3, 2, -1), 46, 5), ((3, 2, -1), 40, 5), ((0, 3, 3), 165, 7)]


def encode(radiance):
    v = min(1, .65 * radiance)
    return round(255 * (12.92*v if v <= .0031308 else 1.055*v**(1/2.4) - .055))


def reference(point, enabled, shadows, caster):
    x, z = point
    camera = hypot(x, 10, z)

    def reflected(lx, ly, lz):
        # The stone is a .25 dielectric with roughness 1. GGX distribution
        # reduces to 1/pi and its correlated visibility to 1/(2*(N.V + N.L)).
        nv = 10 / camera
        vl = (-x*lx + 10*ly - z*lz) / camera
        vh = sqrt((1 + vl) / 2)
        fresnel = .04 + .96 * (1 - vh)**5
        return ly * ((1 - fresnel)*.25 + fresnel/(2*(nv + ly))) / pi

    # Ambient plus overhead sunlight of radiance pi. The block never covers
    # any camera probe or its vertical ray to the sun.
    daylight = .12*.25 + pi*reflected(0, 1, 0)
    pixel = []
    for channel, ((px, py, pz), power, radius) in enumerate(SOURCES):
        bit = 1 << channel
        blocked = caster == bit and shadows & bit and point == SHADOWS[channel]
        dx, dz = px - x, pz - z
        d = hypot(dx, py, dz)
        incoming = 0
        if enabled & bit and not blocked and d < radius:
            incoming = power / d**2 * (1 - (d/radius)**4)**2
            if bit == BLUE:
                # The spot axis points down and toward -Z at 45 degrees.
                alignment = (py + dz) / (sqrt(2)*d)
                outer, inner = cos(radians(26)), cos(radians(10))
                t = min(1, max(0, (alignment - outer)/(inner - outer)))
                incoming *= t*t*(3 - 2*t)
        pixel.append(encode(daylight + incoming * reflected(dx/d, py/d, dz/d)))
    return pixel


def check(native_dir, results, out, native):
    name = 'sdl' if native else 'web'
    live = False
    releases = worst = parity = 0
    for i, (frame, result) in enumerate(zip(FRAMES, results, strict=True)):
        enabled, shadows, caster = frame
        active = enabled & shadows
        faces = sum(n for flag, n in [(RED, 6), (GREEN, 6), (BLUE, 1)] if active & flag)
        releases += live and not faces
        live = faces > 0
        # Sun depth, offscreen color and depth always exist, on the desktop and in the browser alike.
        base = 4*1024**2 + 8*WIDTH*HEIGHT
        expected = dict(faces=faces, targets=3 + live,
                        bytes=base + live*6*4*128**2*4, releases=releases)
        native_file = native_dir / f'{i}.png'
        file = native_file if native else io.BytesIO(base64.b64decode(result.pop('png')))
        assert result == expected, (name, i, frame, result, expected)
        with Image.open(file) as image:
            assert image.size == (WIDTH, HEIGHT)
            if out:
                image.save(out / f'{name}-{i:02d}.png')
            for point in PROBES:
                x, z = point
                actual = image.getpixel((WIDTH//2 + round(16*x), HEIGHT//2 + round(16*z)))[:3]
                target = reference(point, enabled, shadows, caster)
                error = max(abs(a-b) for a, b in zip(actual, target))
                assert error <= 3, (name, i, frame, point, actual, target)
                worst = max(worst, error)
            if not native:
                with Image.open(native_file) as sdl:
                    diff = ImageChops.difference(image.convert('RGB'), sdl.convert('RGB'))
                # Lavapipe and SwiftShader may round a shadow edge differently: allow one short row of
                # edge pixels, never a shifted shadow.
                r, g, b = diff.split()
                strays = sum(ImageChops.lighter(ImageChops.lighter(r, g), b).histogram()[3:])
                parity = max(parity, strays)
                assert strays <= 32, ('SDL vs web', i, frame, strays, diff.getbbox())
    print(f'{name} passed {len(FRAMES)} frames, {len(PROBES)} floor probes per frame, '
          f'{releases} atlas releases, max channel error {worst}/255', flush=True)
    if not native:
        print(f'Full-frame SDL and web comparison passed, at most {parity} pixels differ by more than 2/255')


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'local-lights', web=False)
    args = [','.join(map(str, frame)) for frame in FRAMES]
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), *args],
                                    cwd=native, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
    check(native, [json.loads(line) for line in lines.splitlines()], out, native=True)
    build(browser, 'local-lights', web=True)
    case = dict(width=WIDTH, height=HEIGHT, frames=FRAMES)
    results = webgl(browser, 'local-lights', {'courtyard': case})
    check(native, results['courtyard'], out, native=False)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and web captures in a new directory.')
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-local-lights-') as temp:
        run(Path(temp), options.out)
