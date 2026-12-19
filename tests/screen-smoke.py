"""Prepare a project screen function, then compare SDL and WebGL frames with a reference.

The fixture is the camera view probe: a 64x64 monitor shows a view of a checkered card, and
main pixels map 1:1 to view pixels. One frame runs the function on the view, one on the main
screen with a lens sized in rows, and one checks a fractional row count.
"""
import argparse
import base64
import io
import itertools
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

from PIL import Image

from render_probe import ROOT, build, webgl

CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
DOTNET = shutil.which('dotnet')

# Each statement reads a different ScreenInput field or template helper.
SOURCE = '''// Test screen function.
void screen(inout vec3 color, ScreenInput i) {
    if (i.pixel.x < .5 * i.size.x) color = color.bgr * tone.rgb;
    else color = screenColor(i.uv + vec2(i.blockSize / i.size.x, 0.)) * tone.a;
    if (bayer4(i.block) < dither.x) color *= .5;
    if (i.uv.y < lid.x || i.uv.y > 1. - lid.x) color = vec3(0.);
    color.b += i.time;
}
'''
PARAMETERS = {'tone': [1, 1, 1, 1], 'dither': [0], 'lid': [0]}
# Values for the view effect, then the main screen effect.
EFFECTS = [
    {'tone': [1, .5, 1, .75], 'dither': [.3, 0, 0, 0], 'lid': [.125, 0, 0, 0]},
    {'tone': [.5, 1, 1, 1], 'dither': [.6, 0, 0, 0], 'lid': [0, 0, 0, 0]},
]
TIME = .2
PLAIN, VIEW_SCREEN, MAIN_SCREEN, ROWS = range(4)
FRAMES = (PLAIN, VIEW_SCREEN, MAIN_SCREEN, ROWS, VIEW_SCREEN)
QUADRANTS = [(200, 40, 30), (30, 180, 60), (40, 70, 210), (230, 170, 40)]
BLUE = (0, 0, 255)
LEFT, TOP, SIZE, WIDTH, HEIGHT = 32, 16, 64, 192, 96


def mantis(*args, env=None, check=True):
    result = subprocess.run([DOTNET, str(CLI), *args], capture_output=True, text=True, env=env, timeout=240)
    if check and result.returncode != 0:
        raise AssertionError((args, result.stdout, result.stderr))
    return result


def project(root, source=SOURCE, parameters=None):
    folder = root / 'project'
    shutil.rmtree(folder, ignore_errors=True)
    (folder / 'Art').mkdir(parents=True)
    (folder / 'Game.csproj').write_text('<Project />')
    (folder / 'Art/crt.glsl').write_text(source)
    recipe = {'screens': {'crt': {'source': 'crt.glsl', 'parameters': parameters or PARAMETERS}},
              'license': 'Test fixture'}
    (folder / 'Art/prepare.json').write_text(json.dumps(recipe))
    return folder


def prepare(root):
    folder = project(root)
    report = json.loads(mantis('prepare', '--project', str(folder)).stdout)
    assert report['status'] == 'prepared' and report['screensCompiled'] == ['crt'], report
    assert report['screens'] == 1 and report['shaderTools'].startswith('glslang'), report
    manifest = json.loads((folder / 'Assets/manifest.json').read_text())
    screen = folder / 'Assets' / manifest['screens']['crt']
    assert screen.suffix == '.screen', manifest
    data = json.loads(screen.read_text())
    assert data['format'] == 'mantis.screen/2' and [p['name'] for p in data['parameters']] == list(PARAMETERS)
    assert data['parameters'][1]['default'] == [0, 0, 0, 0], data['parameters']

    # A verified unchanged preparation needs no compiler.
    bare = dict(os.environ, PATH='/nonexistent', MANTIS_GLSLANG='', MANTIS_SPIRV_CROSS='')
    report = json.loads(mantis('prepare', '--project', str(folder), env=bare).stdout)
    assert report['status'] == 'current' and report['shaderTools'] is None, report
    print('prepare: compiled once, reused without tools', flush=True)
    return screen.read_bytes()


def rejected(root, source, parameters, fragment):
    folder = project(root, source, parameters)
    result = mantis('prepare', '--project', str(folder), check=False)
    assert result.returncode != 0 and fragment in result.stderr + result.stdout, (fragment, result.stdout, result.stderr)
    assert not (folder / 'Assets/manifest.json').exists()


def diagnostics(root):
    rejected(root, SOURCE.replace('color.b += i.time;', 'color.b += i.time'), None, 'Art/crt.glsl:8:')
    rejected(root, 'void surface(inout Surface s, SurfaceInput i) {}\n', None,
             "must define 'void screen(inout vec3 color, ScreenInput i)'")
    rejected(root, SOURCE, {'lens': [1]}, "Rename 'screens.crt.parameters.lens'")
    rejected(root, SOURCE, {f'extra{n}': [1] for n in range(9)}, 'more than 8 parameters')
    rejected(root, SOURCE.replace('lid.x', 'missing.x'), None, "'missing' : undeclared identifier")
    print('prepare: diagnostics name the source line and leave no outputs', flush=True)


def texel(i, j):
    """Checker texel (i, j) in 0..15. Odd cells hold half of the quadrant color."""
    color = QUADRANTS[(i >= 8) + 2 * (j >= 8)]
    return tuple(c * (2 if (i + j) % 2 == 0 else 1) // 2 for c in color)


def plain(x, y):
    """Main pixel (x, y) with an unfiltered view on the monitor."""
    if LEFT <= x < LEFT + SIZE and TOP <= y < TOP + SIZE:
        return texel((x - LEFT) // 4, (y - TOP) // 4)
    return BLUE


def bayer4(x, y):
    x, y = x % 4, y % 4
    b = ((x ^ y) & 1) * 8 + (y & 1) * 4 + (((x ^ y) >> 1) & 1) * 2 + ((y >> 1) & 1)
    return (b + .5) / 16


def screen(color, pixel, size, block, block_size, uv, sample, effect):
    """The test function in floating point. sample(uv) returns a display color in [0, 1]."""
    tone, dither, lid = effect['tone'], effect['dither'][0], effect['lid'][0]
    if pixel[0] < .5 * size[0]:
        color = [color[2] * tone[0], color[1] * tone[1], color[0] * tone[2]]
    else:
        color = [c * tone[3] for c in sample((uv[0] + block_size / size[0], uv[1]))]
    if bayer4(*block) < dither:
        color = [c * .5 for c in color]
    if uv[1] < lid or uv[1] > 1 - lid:
        color = [0, 0, 0]
    color[2] += TIME
    return tuple(255 * min(max(c, 0), 1) for c in color)


def lensed(width, height, block_size, x, y, source, effect):
    """Apply the integer block lens and the test function at output pixel (x, y)."""
    bx, by = x // block_size, y // block_size
    sx, sy = bx * block_size + block_size // 2, by * block_size + block_size // 2

    def sample(uv):
        px = min(max(int(uv[0] * width), 0), width - 1)
        py = min(max(int(uv[1] * height), 0), height - 1)
        return [c / 255 for c in source(px, py)]
    return screen(sample(((sx + .5) / width, (sy + .5) / height)), (x + .5, y + .5), (width, height), (bx, by),
                  block_size, ((sx + .5) / width, (sy + .5) / height), sample, effect)


def expected(x, y, mode):
    if mode == MAIN_SCREEN:
        return lensed(WIDTH, HEIGHT, 16, x, y, plain, EFFECTS[1])
    if mode == VIEW_SCREEN and LEFT <= x < LEFT + SIZE and TOP <= y < TOP + SIZE:
        return lensed(SIZE, SIZE, 8, x - LEFT, y - TOP, lambda px, py: texel(px // 4, py // 4), EFFECTS[0])
    return plain(x, y)


def rows(image, host):
    # The clear color fills column 2. Scanlines darken every other one of 40 fractional block rows.
    column = [image.getpixel((2, y))[2] for y in range(HEIGHT)]
    assert set(column) <= {127, 128, 255}, (host, sorted(set(column)))
    heights = [len(list(run)) for _, run in itertools.groupby(c == 255 for c in column)]
    assert len(heights) == 40 and column[0] == 255 and set(heights) <= {2, 3}, (host, heights, column)


def check(images, host, out):
    shots = {}
    for i, (mode, image) in enumerate(zip(FRAMES, images, strict=True)):
        assert image.size == (WIDTH, HEIGHT)
        rgb = image.convert('RGB')
        if out:
            rgb.save(out / f'{host}-{i:02}.png')
        if mode == ROWS:
            rows(rgb, host)
        else:
            worst = 0
            for y in range(HEIGHT):
                for x in range(WIDTH):
                    want, got = expected(x, y, mode), rgb.getpixel((x, y))
                    error = max(abs(a - b) for a, b in zip(want, got))
                    worst = max(worst, error)
                    assert error <= 3, (host, mode, x, y, want, got)
        if mode in shots:
            assert shots[mode].tobytes() == rgb.tobytes(), (host, i, 'repeat changed')
        shots[mode] = rgb
    print(f'{host}: {len(FRAMES)} frames match the reference', flush=True)


def flat(effects):
    return ','.join(str(v) for effect in effects for name in PARAMETERS for v in effect[name])


def run(root, out):
    prepared = base64.b64encode(prepare(root)).decode('ascii')
    diagnostics(root)
    native, browser = root / 'native', root / 'browser'
    build(native, 'screen', web=False)
    data = json.dumps({'screen': prepared, 'effects': flat(EFFECTS), 'time': TIME})
    result = subprocess.run(['dotnet', 'dist/Probe.dll', *map(str, FRAMES)], cwd=native, input=data.encode(),
                            check=True, capture_output=True, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)),
                            timeout=120)
    # One program for the view texture and one for the screen, kept across frames.
    assert json.loads(result.stdout.decode().strip().splitlines()[-1]) == {'screenPipelines': 2}, result.stdout
    images = [Image.open(native / f'{i}.png') for i in range(len(FRAMES))]
    check(images, 'sdl', out)
    build(browser, 'screen', web=True)
    pngs = webgl(browser, 'screen', {'screen': dict(frames=FRAMES, screen=prepared, effects=flat(EFFECTS),
                                                    time=TIME)})['screen']
    check([Image.open(io.BytesIO(base64.b64decode(png))) for png in pngs], 'webgl', out)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and WebGL captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-screen-') as temp:
        run(Path(temp), args.out)
