"""Walk the Gaslight route past hundreds of lamps and compare clustered shading with an uncapped sum.

Each frame draws the sample's 888 lamps over a bare floor on the desktop and in the browser. Floor pixels are checked
against a reference that adds every lamp, with no clusters. The report lists visible lights, cluster
work, light data, shadow faces and overflow. A last frame overflows the light texture on purpose.
Pass --hardware on a machine with a GPU to use its Vulkan or Metal device and WebGPU adapter.
"""
import argparse
import base64
import io
import json
from math import floor, pi, sqrt
import os
from pathlib import Path
import subprocess
import sys
import tempfile

import numpy as np
from PIL import Image, ImageChops

from render_probe import SOFTWARE_WEBGL, build, webgl

WIDTH, HEIGHT = 320, 180
# The walk (0–600), the crane (600–900) and the high view (900–1200). -1 is the overflow frame.
TICKS = [0, 150, 300, 450, 600, 750, 900, 1050, 1200, -1]
FLOOR_ALBEDO, AMBIENT, EXPOSURE = .25, .12, .65
STEP = 5  # Probe every fifth pixel in both directions.
TOLERANCE = 3
SOURCES = ['samples/Gaslight/Street.cs']


def encode(radiance):
    v = min(1, EXPOSURE * radiance)
    return round(255 * (12.92*v if v <= .0031308 else 1.055*v**(1/2.4) - .055))


def reflected(v, nv, l):
    """The floor's BRDF times cosine over pi for a .25 dielectric with roughness 1, as in the hall test."""
    ly = l[1]
    if ly <= 0:
        return 0
    vl = v[0]*l[0] + v[1]*l[1] + v[2]*l[2]
    vh = sqrt(max(0, (1 + vl) / 2))
    fresnel = .04 + .96 * (1 - vh)**5
    return ly * ((1 - fresnel)*FLOOR_ALBEDO + fresnel/(2*(nv + ly))) / pi


def transform(point, m):
    return [sum(point[i] * m[4*i + j] for i in range(4)) for j in range(4)]


class Reference:
    """Sum every lamp at a floor point. Lamps are bucketed by floor cell only to make Python fast."""

    def __init__(self, lights, moon):
        self.moon = moon
        self.wide, self.cells = [], {}
        for light in lights:
            x, y, z, r, g, b, reach = light
            if (r, g, b) == (0, 0, 0) or y >= reach:
                continue
            if reach > 3:
                self.wide.append(light)
                continue
            key = (floor(x / 3), floor(z / 3))
            self.cells.setdefault(key, []).append(light)

    def near(self, x, z):
        cx, cz = floor(x / 3), floor(z / 3)
        for dx in (-1, 0, 1):
            for dz in (-1, 0, 1):
                yield from self.cells.get((cx + dx, cz + dz), ())
        yield from self.wide

    def pixel(self, point, eye):
        x, _, z = point
        offset = [eye[0] - x, eye[1], eye[2] - z]
        distance = sqrt(sum(c*c for c in offset))
        v = [c / distance for c in offset]
        nv = v[1]
        sun = pi * reflected(v, nv, self.moon)
        color = [AMBIENT*FLOOR_ALBEDO + sun] * 3
        for lx, ly, lz, r, g, b, reach in self.near(x, z):
            dx, dz = lx - x, lz - z
            d2 = dx*dx + ly*ly + dz*dz
            if d2 >= reach*reach:
                continue
            d = sqrt(d2)
            ratio = d2 / (reach*reach)
            incoming = (1 - ratio*ratio)**2 / d2
            f = incoming * reflected(v, nv, (dx/d, ly/d, dz/d))
            color[0] += r * f
            color[1] += g * f
            color[2] += b * f
        return [encode(c) for c in color]


def floor_points(frame):
    """Pixel centers whose rays reach the tiled floor, with their world points."""
    eye, inverse = frame['eye'], frame['inverse']
    for py in range(STEP // 2, HEIGHT, STEP):
        for px in range(STEP // 2, WIDTH, STEP):
            nx, ny = 2 * (px + .5) / WIDTH - 1, 1 - 2 * (py + .5) / HEIGHT
            far = transform([nx, ny, 1, 1], inverse)
            far = [c / far[3] for c in far[:3]]
            ray = [f - e for f, e in zip(far, eye)]
            if ray[1] >= -1e-6:
                continue
            t = -eye[1] / ray[1]
            point = [e + t*r for e, r in zip(eye, ray)]
            # Inside the fixture's tiled floor and within 120 m of the eye.
            inside = abs(point[0]) <= 56 and -156 <= point[2] <= 38
            # Tile seams at multiples of 4 m can show a sliver of a tile's side.
            inside = inside and all(.2 < c % 4 < 3.8 for c in (point[0], point[2]))
            if inside and sqrt(sum((p - e)**2 for p, e in zip(point, eye))) <= 120:
                yield (px, py), point


def seams(frame):
    """Pixels whose footprint on the floor crosses a tile seam, where a sliver of a tile's side can show."""
    eye, inverse = np.array(frame['eye']), np.array(frame['inverse']).reshape(4, 4)
    # Intersect the rays through pixel corners with the floor.
    xs, ys = np.meshgrid(np.arange(WIDTH + 1), np.arange(HEIGHT + 1))
    ndc = np.stack([2 * xs / WIDTH - 1, 1 - 2 * ys / HEIGHT, np.ones(xs.shape), np.ones(xs.shape)], axis=-1)
    far = ndc @ inverse
    ray = far[..., :3] / far[..., 3:] - eye
    with np.errstate(divide='ignore', invalid='ignore'):
        t = np.where(ray[..., 1] < -1e-6, -eye[1] / ray[..., 1], np.nan)
    # Rays above the horizon share one cell, so the horizon itself counts as a seam.
    cells = np.nan_to_num(np.floor((eye + t[..., None] * ray)[..., [0, 2]] / 4), nan=1e9)
    corner = cells[:-1, :-1]
    return ((cells[1:, :-1] != corner) | (cells[:-1, 1:] != corner) | (cells[1:, 1:] != corner)).any(axis=-1)


def check(images, frame, moon):
    reference = Reference(frame['lights'], moon)
    worst, probes, misses, parity = 0, 0, [], 0
    for xy, point in floor_points(frame):
        target = reference.pixel(point, frame['eye'])
        probes += 1
        parity = max(parity, max(abs(a - b) for a, b in zip(images['sdl'].getpixel(xy), images['web'].getpixel(xy))))
        for name, image in images.items():
            error = max(abs(a - b) for a, b in zip(image.getpixel(xy), target))
            worst = max(worst, error)
            if error > TOLERANCE:
                misses.append((name, xy, image.getpixel(xy), target))
    return worst, probes, misses, parity


def run(root, out, hardware):
    native, browser = root / 'native', root / 'browser'
    env = dict(os.environ, XDG_RUNTIME_DIR=str(root))
    if not hardware and not env.get('VK_DRIVER_FILES'):
        icd = next(Path('/usr/share/vulkan/icd.d').glob('lvp_icd*.json'), None)
        if icd:
            env['VK_DRIVER_FILES'] = str(icd)
    build(native, 'light-route', web=False, sources=SOURCES)
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), *map(str, TICKS)],
                                    cwd=native, env=env, timeout=600)
    stats = [json.loads(line) for line in lines.splitlines()]
    build(browser, 'light-route', web=True, sources=SOURCES)
    result = webgl(browser, 'light-route', {'route': dict(width=WIDTH, height=HEIGHT, ticks=TICKS)},
                   args=['--enable-unsafe-webgpu'] if hardware else SOFTWARE_WEBGL)['route']

    if out:
        (out / 'native.jsonl').write_bytes(lines)
    rows = []
    for i, (native_frame, web_frame) in enumerate(zip(stats, result['frames'], strict=True)):
        tick = native_frame['tick']
        assert web_frame['tick'] == tick
        lights = web_frame['lights']
        for key, native_key in (('count', 'count'), ('visible', 'visible'), ('overflow', 'overflow')):
            assert lights[key] == native_frame[native_key], (tick, key, lights[key], native_frame[native_key])
        # .NET and WebAssembly round logarithms and arc cosines differently, so a few boundary
        # clusters can list a light on one host only. Both lists stay conservative.
        assert abs(lights['assignments'] - native_frame['assignments']) <= native_frame['assignments'] // 100, \
            (tick, lights['assignments'], native_frame['assignments'])
        assert web_frame['faces'] == native_frame['faces'], (tick, web_frame['faces'], native_frame['faces'])
        with Image.open(native / f'{i}.png') as sdl, \
                Image.open(io.BytesIO(base64.b64decode(web_frame['png']))) as page:
            images = {'sdl': sdl.convert('RGB'), 'web': page.convert('RGB')}
        if out:
            for name, image in images.items():
                image.save(out / f'{name}-{tick}.png')
        worst, probes, misses, parity = check(images, native_frame, native_frame['moon'])
        # Near the horizon one pixel spans meters of floor, and the rasterizers interpolate
        # the far end of a tile slightly differently. Allow a few such pixels per frame.
        # Lavapipe and SwiftShader also resolve the depth of a tile's side against its neighbor's top
        # differently at seams, so slivers at seams are left out like the floor probes leave them out.
        diff = np.asarray(ImageChops.difference(images['sdl'], images['web'])).max(axis=2)
        stray = int(((diff > 2) & ~seams(native_frame)).sum())
        assert parity <= TOLERANCE and stray <= WIDTH * HEIGHT // 200, ('desktop vs browser', tick, parity, stray)
        if tick == -1:
            # Truncated cluster lists drop light. The reference must notice.
            assert native_frame['overflow'] > 0 and native_frame['bytes'] <= 2048 * 256 * 16, native_frame
            assert misses, 'Overflow went unnoticed'
        else:
            assert native_frame['count'] == 888 and native_frame['overflow'] == 0, native_frame
            assert native_frame['faces'] == 24, native_frame
            assert probes > 500, (tick, probes)
            assert not misses, (tick, len(misses), misses[:5])
        rows.append(dict(tick=tick, visible=native_frame['visible'], assignments=native_frame['assignments'],
                         peak=native_frame['peak'], overflow=native_frame['overflow'], bytes=native_frame['bytes'],
                         faces=native_frame['faces'], sdlBuildMs=round(native_frame['buildMs'], 3),
                         webBuildMs=round(lights['buildMs'], 3), webSubmissionMs=round(web_frame['submissionMs'], 2),
                         sdlSubmissionMs=round(native_frame['submissionMs'], 2),
                         sdlWaitMs=round(native_frame['waitMs'], 2), probes=probes, worst=worst, parity=parity, stray=stray,
                         gpuStatus=web_frame['gpuStatus'],
                         gpuMs={k: v if v is None else round(v, 3) for k, v in web_frame['gpu'].items()}))
    route = [r for r in rows if r['tick'] >= 0]
    assert max(r['visible'] for r in route) >= 600, route
    assert min(r['visible'] for r in route) >= 200, route
    report = dict(sdl=stats[0]['driver'], web=result['renderer'], width=WIDTH, height=HEIGHT, frames=rows)
    if out:
        (out / 'route.json').write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps(report))
    print(f'{len(route)} route frames with up to {max(r["visible"] for r in route)} visible lamps, '
          f'{sum(r["probes"] for r in route)} floor probes within {max(r["worst"] for r in route)}/255 '
          f'of the uncapped sum, desktop and browser within {max(r["parity"] for r in rows)}/255; the overflow frame '
          f'dropped {rows[-1]["overflow"]} light-cluster pairs and missed {rows[-1]["worst"]}/255. '
          f'GPU timings: {", ".join(sorted({r["gpuStatus"] for r in rows}))}.', file=sys.stderr)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--out', type=Path, help='Keep desktop and browser captures and route.json in a new directory.')
    parser.add_argument('--hardware', action='store_true',
                        help='Use the default Vulkan or Metal device and the GPU WebGPU adapter.')
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-light-route-') as temp:
        run(Path(temp), options.out, options.hardware)
