"""Check PBR maps, per-map sampling, alpha and shadow coverage on SDL and the web."""
import argparse
import base64
import io
import json
from math import hypot, sqrt
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl


EMPTY, GRID, MIP, SHADOW, LOCAL = range(5)
FRAMES = (EMPTY, GRID, GRID, MIP, MIP, GRID, SHADOW, SHADOW, LOCAL, LOCAL, EMPTY, GRID, EMPTY)
BLUE, RED, GREEN = (0, 0, 255), (255, 0, 0), (0, 255, 0)
PAINT = [(198, 31, 22), (23, 205, 80), (34, 79, 218), (235, 175, 41)]
BASE = [(180, 96, 61), (142, 110, 219), (40, 178, 203), (224, 157, 99)]
ALPHA = (255, 64, 191, 128)


def linear(byte):
    x = byte/255
    return x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4


def srgb(x):
    return round(255 * (12.92*x if x <= .0031308 else 1.055*min(1, x)**(1/2.4)-.055))


def five_maps(x, y, q):
    """Scalar GGX reference for the card using all five texture slots."""
    def unit(*v):
        return tuple(c/hypot(*v) for c in v)

    def dot(a, b):
        return sum(i*j for i, j in zip(a, b))

    # The normal map has +U along X and +V along -Y. The sun is at +X.
    n = unit(.65*(2*204/255-1), -.65*(2*128/255-1), 2*230/255-1)
    v = unit(3-(x+.5)/32, (y+.5)/32-1.5, 8)
    h = unit(1+v[0], v[1], v[2])
    nl, nv, nh, vh = n[0], dot(n, v), dot(n, h), dot(v, h)
    metal, rough = .7*192/255, .8*153/255
    alpha2 = rough**4

    def masking(c):
        return (sqrt(1+alpha2*(1/c**2-1))-1)/2

    smith = 1/(1+masking(nv)+masking(nl))
    specular = alpha2 / (1-(1-alpha2)*nh**2)**2 * smith/(4*nv*nl)
    grazing = (1-vh)**5
    fresnel = .04 + .96*grazing
    # One image, two sample spaces. AO uses linear red at UV1 and emission uses sRGB at UV0.
    ao = .25 + .75*PAINT[q ^ 2][0]/255
    rgb = []
    for base, glow in zip(BASE[q], PAINT[q]):
        b = linear(base)
        dielectric = (1-fresnel)*b + fresnel*specular
        conductor = (b + (1-b)*grazing)*specular
        direct = nl*((1-metal)*dielectric + metal*conductor)
        rgb.append(srgb(direct + .12*b*(1-metal)*ao + .15*linear(glow)))
    return tuple(rgb)


def pixels(image, mode, host):
    """Sample all four texel centers in each 32x32 card, away from depth edges."""
    if mode == EMPTY:
        assert image.getextrema() == ((0, 0), (0, 0), (255, 255)), host
        return
    if mode == LOCAL:
        # Halfway to the point light, a card's projected shadow doubles in size.
        # The left card blocks all four quadrants and the right blocks only lower left.
        ambient = srgb(.12*.4)
        for y in (32, 64):
            for x in (16, 48, 80, 112, 144, 176):
                blocked = x in (48, 80) or (x == 112 and y == 64)
                red, green, blue = image.getpixel((x, y))
                assert abs(green-ambient) <= 2 and abs(blue-ambient) <= 2, (host, x, y, green, blue)
                assert (abs(red-ambient) <= 2 if blocked else red > 140), (host, x, y, blocked, red)
        return
    average = tuple(srgb(sum(map(linear, channel))/4) for channel in zip(*PAINT))
    for q in range(4):
        u, v = 8 + 16*(q % 2), 8 + 16*(q // 2)

        def row(j, *colors):
            for i, expected in enumerate(colors):
                actual = image.getpixel((32*i + u, 32*j + v))
                assert max(abs(a-b) for a, b in zip(expected, actual)) <= 2, (
                    host, mode, 'card', i, j, 'quadrant', q, expected, actual)

        if mode == SHADOW:
            # UV1 flips V, and the mirrored model also flips U. Only opaque casts a solid shadow.
            blocked = (q == 2, q == 2, False, q == 3, True, False)
            row(0, *((srgb(.048 if shadow else .442),)*3 for shadow in blocked))
            row(1, *[(srgb(.442),)*3]*6)
            row(2, *[(srgb(.442),)*3]*6)
            continue
        # UV0, UV1, repeat, mirror both, clamp, mirror U only.
        row(0, PAINT[q], PAINT[q ^ 2], PAINT[q], PAINT[q ^ 3], PAINT[1], PAINT[q ^ 1])
        row(1, BLUE, PAINT[q], PAINT[q ^ 1], BLUE, RED if q == 2 else BLUE, RED)
        # LDR blending uses three independent opacity factors and sampled alpha.
        red = round(.77**3 * ALPHA[q])
        row(2, (red, 255-red, 0), GREEN, five_maps(64+u, 64+v, q),
            tuple(srgb(.12*linear(c)) for c in BASE[q]), average, average if mode == MIP else PAINT[0])


def check(folder, results, out, web):
    host = 'web' if web else 'sdl'
    shots = {}
    previous = None
    live = 0
    has_mip = False
    for i, (mode, data) in enumerate(zip(FRAMES, results, strict=True)):
        source = io.BytesIO(base64.b64decode(data.pop('png'))) if web else folder / f'{i}.png'
        with Image.open(source) as image:
            assert image.size == (192, 96)
            rgb = image.convert('RGB')
            if out:
                image.save(out / f'{host}-{i:02}.png')
        # Three RGBA 2x2 textures, two 1x1 data maps, and an optional 1x1 mip.
        # The mip stays resident after changing the sampler back to nearest.
        # Both kinds of shadow scene retain only the grid's coverage texture.
        count = 0 if mode == EMPTY else 5 if mode in (GRID, MIP) else 1
        live = count
        has_mip = mode == MIP or (mode == GRID and has_mip)
        expected = {0: 0, 1: 16, 5: 56 + 4*has_mip}[live]
        assert data['bytes'] == expected, (host, i, data)
        assert data['faces'] == (6 if mode == LOCAL else 0), (host, i, data)
        if i and (mode == previous or mode == EMPTY or (previous, mode) == (MIP, GRID)):
            assert data['upload'] == 0, (host, i, data)
        if (previous, mode) == (GRID, MIP):  # The image is recreated with room for its mip.
            assert data['upload'] == 16, (host, i, data)
        previous = mode
        if web:
            # Live WebGPU textures: material images, one of them with a generated mip chain.
            mipped = int(has_mip and live == 5)
            assert (data.pop('live'), data.pop('mipped')) == (live, mipped), (i, data, live, mipped)
        if mode in shots:
            assert shots[mode].tobytes() == rgb.tobytes(), (host, i, 'repeat changed')
        else:
            pixels(rgb, mode, host)
            shots[mode] = rgb
    return shots


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'mapped', web=False)
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', *map(str, FRAMES)], cwd=native,
                                    env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
    stats = [json.loads(line) for line in lines.splitlines()]
    first = check(native, stats, out, web=False)
    build(browser, 'mapped', web=True)
    results = webgl(browser, 'mapped', {'cards': dict(frames=FRAMES)})
    second = check(browser, results['cards'], out, web=True)
    # The browser runs the same renderer, so its counters match the desktop's frame by frame.
    assert results['cards'] == stats, (results['cards'], stats)
    worst = 0
    for mode in first:
        diff = ImageChops.difference(first[mode], second[mode])
        worst = max(worst, *(peak for _, peak in diff.getextrema()))
        assert worst <= 2, (mode, worst, diff.getbbox())
    print(f'SDL and web passed {len(FRAMES)} mapped frames, 60 peak material bytes, max RGB difference {worst}/255')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and web captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-mapped-') as temp:
        run(Path(temp), args.out)
