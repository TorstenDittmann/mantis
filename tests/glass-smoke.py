"""Check refraction, layered glass, depth, sorting and shadow cutouts on SDL and WebGL."""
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

WINDOW, MOVE_A, MOVE_B, CROSS, SHADOW, PLAIN = range(6)
FRAMES = (WINDOW, MOVE_A, MOVE_B, CROSS, SHADOW, PLAIN, WINDOW)
WIDTH, HEIGHT = 192, 96
STRIPES = [(200, 60, 40), (40, 90, 210)]
STAGES = ['Shadow', 'Opaque', 'Transparent', 'PostProcess']


def linear(byte):
    x = byte/255
    return x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4


def srgb(x):
    x = max(0, min(1, x))
    return 255 * (12.92*x if x <= .0031308 else 1.055*x**(1/2.4)-.055)


def unit(*v):
    length = sqrt(sum(c*c for c in v))
    return tuple(c/length for c in v)


def dot(a, b):
    return sum(i*j for i, j in zip(a, b))


def world(px, py, behind=False):
    x = (px+.5)/32 - 3
    return (-x if behind else x), 1.5 - (py+.5)/32


def wall(px, behind=False):
    """The opaque stripe at a pixel column. Seen from behind, the mirrored wall swaps parity."""
    k = floor((px+.5)/16) % 2
    return STRIPES[1-k if behind else k]


def transmitted(tint, background, n, v):
    """Transmission only: the sun grazes the pane and the diffuse term is fully replaced."""
    loss = .04 + .96*(1-max(0, min(1, dot(n, v))))**5
    return tuple(srgb(t*(1-loss)*linear(b)) for t, b in zip(tint, background))


def blend(source, alpha, destination):
    return tuple(s*alpha + d*(1-alpha) for s, d in zip(source, destination))


def refract(incident, normal, eta):
    cosine = dot(normal, incident)
    k = 1 - eta*eta*(1 - cosine*cosine)
    return tuple(eta*i - (eta*cosine + sqrt(k))*n for i, n in zip(incident, normal))


def opaque(px, py, mode):
    """The copy of the opaque world seen from +Z: the occluder, the moving card or the wall."""
    if 16 <= px < 32 and 64 <= py < 80:
        return (srgb(.9),)*3
    mover = {MOVE_A: 32, MOVE_B: 48}.get(mode)
    if mover is not None and mover <= px < mover+16 and 72 <= py < 88:
        return tuple(map(srgb, (.95, .85, .1)))
    return wall(px)


def slab(px, py):
    """The slab turns 30 degrees about Y through x = 0. Its 1.5-unit refracted ray moves the sample."""
    x, y = world(px, py)
    n = (.5, 0, sqrt(3)/2)
    v = unit(-x, -y, 8 + x/sqrt(3))
    ray = refract(tuple(-c for c in v), n, 1/1.5)
    return n, v, px + .5 + 32*1.5*ray[0], py + .5 - 32*1.5*ray[1]


def front(px, py, mode):
    """Expected color seen from +Z, or None for pixels where nearest sampling is ambiguous."""
    x, y = world(px, py)
    if py < 32:
        return wall(px)
    if px < 64:
        # The occluder is in front of the thin pane, which then fails the depth test.
        if 16 <= px < 32 and 64 <= py < 80:
            return (srgb(.9),)*3
        return transmitted((1, .8, .6), opaque(px, py, mode), (0, 0, 1), unit(-x, -y, 8))
    if 64 <= px < 68 or 124 <= px < 128:
        return wall(px)
    if px < 128:
        if not 72 <= px < 120:
            return None
        n, v, column, row = slab(px, py)
        if min(abs(column/16 - round(column/16)), abs(row/8 - round(row/8))) < .01:
            return None
        return transmitted((.9, .9, .9), opaque(floor(column), floor(row), mode), n, v)
    behind = wall(px)
    color = blend(transmitted((1, 1, 1), behind, (0, 0, 1), unit(-x, -y, 9)), .4, behind)
    if px < 176:
        color = blend((srgb(.8), 0, 0), .5, color)
    if px >= 144:
        color = blend((0, 0, srgb(.8)), .5, color)
    return color


def back(px, py):
    """Seen from -Z, the tinted glass is nearest and draws last, over both layers."""
    if py < 32 or px >= 64:
        return wall(px, True)
    x, y = world(px, py, True)
    behind = wall(px, True)
    color = behind
    if px < 48:
        color = blend((0, 0, srgb(.8)), .5, color)
    if px >= 16:
        color = blend((srgb(.8), 0, 0), .5, color)
    return blend(transmitted((1, 1, 1), behind, (0, 0, -1), unit(-x, -y, -7)), .4, color)


def receiver(px, py, lit):
    """GGX on the grey receiver one unit behind the casters, lit from +X+Z or shadowed."""
    if not lit:
        return (srgb(.12*.4),)*3
    x, y = world(px, py)
    n, light = (0, 0, 1), unit(1, 0, 1)
    v = unit(-x, -y, 9)
    h = unit(*(a+b for a, b in zip(light, v)))
    nl, nv, nh, vh = dot(n, light), dot(n, v), dot(n, h), dot(v, h)
    alpha2 = 1

    def masking(c):
        return (sqrt(1+alpha2*(1/c**2-1))-1)/2

    specular = alpha2/(1-(1-alpha2)*nh**2)**2/(1+masking(nv)+masking(nl))/(4*nv*nl)
    fresnel = .04 + .96*(1-vh)**5
    direct = nl*((1-fresnel)*.4 + fresnel*specular)
    return (srgb(direct + .12*.4),)*3


def shadows(px, py):
    """Interior pixels of each shadow region. The glass casts none, the leaf only where opaque."""
    if 84 <= px < 108 and 8 <= py < 88:
        return receiver(px, py, True)
    if 148 <= px < 156 and 8 <= py < 88:
        return receiver(px, py, False)
    for left, top, solid in ((20, 52, True), (36, 52, False), (20, 68, False), (36, 68, True)):
        if left <= px < left+8 and top <= py < top+8:
            return receiver(px, py, not solid)
    if 168 <= px < 188 and 8 <= py < 88:
        return receiver(px, py, True)
    return None


def expected(mode, px, py):
    if mode == PLAIN:
        return wall(px)
    if mode == CROSS:
        return back(px, py)
    if mode == SHADOW:
        return shadows(px, py)
    return front(px, py, mode)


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
        # Transmissive panes copy the opaque world. Blended layers alone need no copy.
        assert stages == (STAGES if mode != PLAIN else STAGES[:2]), (host, i, stages)
        targets.setdefault(mode, data['targets'])
        assert data['targets'] == targets[mode], (host, i, data['targets'], targets)
        if mode in shots:
            assert shots[mode].tobytes() == rgb.tobytes(), (host, i, 'repeat changed')
            continue
        checked, worst = verify(rgb, mode, host)
        print(f'{host} frame {i}: {checked} pixels within {worst:.1f}/255', flush=True)
        shots[mode] = rgb
    # The copy and the post target leave with the last transmissive pane and return with it.
    assert targets[PLAIN] < targets[WINDOW], (host, targets)
    return shots


def run(root, out):
    # Guard the reference itself: without the shift, many slab pixels would show the other stripe.
    moved = sum(wall(floor(slab(px, py)[2])) != wall(px) for py in range(32, HEIGHT) for px in range(72, 120))
    assert moved > 400, moved
    native, browser = root / 'native', root / 'browser'
    build(native, 'glass', web=False)
    build(browser, 'glass', web=True)
    samples = {}
    for quality in ('review', 'cinematic'):
        lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality, *map(str, FRAMES)], cwd=native,
                                        env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
        results = [json.loads(line) for line in lines.splitlines()]
        samples[quality] = results[0]['samples']
        first = check(native, results, out, False, quality)
        pages = webgl(browser, 'glass', {quality: dict(frames=FRAMES, quality=quality)})
        second = check(browser, pages[quality], out, True, quality)
        for mode in first:
            diff = ImageChops.difference(first[mode], second[mode]).convert('L')
            # Antialiased slab edges may differ. Every analytic pixel already matched on both hosts.
            edges = sum(diff.histogram()[3:])
            assert edges <= 2 * HEIGHT, (quality, mode, edges, diff.getbbox())
    # The resolve path is the one a multisampled world takes into the copy.
    assert samples['review'] == 1 and samples['cinematic'] > 1, samples
    print(f'SDL and WebGL passed {len(FRAMES)} glass frames with 1 and {samples["cinematic"]} samples')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and WebGL captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-glass-') as temp:
        run(Path(temp), args.out)
