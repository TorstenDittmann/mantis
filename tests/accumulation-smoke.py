"""Prepare a project resolve function, then compare WebGPU frames on the desktop and in the browser with a reference.

The fixture is an orthographic camera at 20 pixels per world unit over a gray wall on the right
half. Four round splats add into the accumulation layer: two overlap in front of the sky, one sits
behind the wall's left edge and one fades softly just in front of the wall. The resolve function
shows the layer, checks its geometry inputs in a probe band at the top and its noise, time and
filtering helpers in a band at the bottom.
"""
import argparse
import base64
import io
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

from PIL import Image

from render_probe import ROOT, build, webgl

CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
DOTNET = shutil.which('dotnet')

SOURCE = '''// Test resolve function.
void resolve(inout vec4 color, ResolveInput i) {
    if (i.pixel.y < 8.) {
        // Probe band: the wall, the distance and the ray agree with the camera depth.
        vec3 p = scenePoint(i.uv);
        float wall = i.sky ? 0. : step(abs(p.z), .01);
        float consistent = step(abs(i.depth - sceneDistance(i.uv)), .001 * i.depth)
            * step(.9999, dot(i.ray, normalize(p - i.eye)));
        color = vec4(wall, consistent, i.sky ? 1. : 0., 1.);
        return;
    }
    if (i.pixel.y > 88.) {
        // Helper band: lattice values, noise ranges, the time and filtered layer reads.
        vec3 q = floor(vec3(i.pixel, i.time * 8.));
        float lattice = step(abs(noise3(q) - hash31(q)), 1e-4);
        vec3 v = noise33(vec3(i.uv * 9., i.time));
        float f = fbm3(vec3(i.uv * 5., 1.));
        float ranged = step(0., min(min(v.x, v.y), min(v.z, f))) * step(max(max(v.x, v.y), max(v.z, f)), 1.);
        vec2 c = (vec2(30., 38.) + .5) / i.size;
        float filtered = step(abs(layerAt(c).x - layerTexel(ivec2(30, 38)).x), 1e-3);
        color = vec4(fract(i.time), lattice * ranged, filtered, 1.);
        return;
    }
    if (i.layer.a < .01) return;
    float alpha = i.pixel.x < 40. ? 1. : gain.w;
    color = vec4(i.layer.rgb * gain.x, alpha);
}
'''
PARAMETERS = {'gain': [1, 0, 0, 1]}
GAIN = [1.5, 0, 0, .5]
TIME = .25
PLAIN, ACCUMULATED, HDR = range(3)
FRAMES = (PLAIN, ACCUMULATED, HDR, ACCUMULATED)
WIDTH, HEIGHT, SCALE = 160, 96, 20
# Center, edge length, value and soft distance, matching the fixture.
SPLATS = [
    ((-2.5, .5, 1), 1.6, (.4, .1, .2, 1), 0),
    ((-1.9, .2, 1), 1.6, (.1, .3, .2, 1), 0),
    ((0, -.6, -1), 2, (.2, .2, .5, 1), 0),
    ((2.5, .6, .25), 1.6, (.5, .5, .1, 1), .5),
]
EYE = 8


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
    (folder / 'Art/falls.glsl').write_text(source)
    recipe = {'resolves': {'falls': {'source': 'falls.glsl', 'parameters': parameters or PARAMETERS}},
              'license': 'Test fixture'}
    (folder / 'Art/prepare.json').write_text(json.dumps(recipe))
    return folder


def prepare(root):
    folder = project(root)
    report = json.loads(mantis('prepare', '--project', str(folder)).stdout)
    assert report['status'] == 'prepared' and report['resolvesCompiled'] == ['falls'], report
    assert report['resolves'] == 1 and report['shaderTools'].startswith('glslang'), report
    manifest = json.loads((folder / 'Assets/manifest.json').read_text())
    resolve = folder / 'Assets' / manifest['resolves']['falls']
    assert resolve.suffix == '.resolve', manifest
    data = json.loads(resolve.read_text())
    assert data['format'] == 'mantis.resolve/1' and [p['name'] for p in data['parameters']] == list(PARAMETERS)

    # A verified unchanged preparation needs no compiler.
    bare = dict(os.environ, PATH='/nonexistent', MANTIS_GLSLANG='', MANTIS_NAGA='')
    report = json.loads(mantis('prepare', '--project', str(folder), env=bare).stdout)
    assert report['status'] == 'current' and report['shaderTools'] is None, report
    print('prepare: compiled once, reused without tools', flush=True)
    return resolve.read_bytes()


def rejected(root, source, parameters, fragment):
    folder = project(root, source, parameters)
    result = mantis('prepare', '--project', str(folder), check=False)
    assert result.returncode != 0 and fragment in result.stderr + result.stdout, (fragment, result.stdout, result.stderr)
    assert not (folder / 'Assets/manifest.json').exists()


def diagnostics(root):
    rejected(root, SOURCE.replace('return;\n    }\n    if (i.layer', 'return\n    }\n    if (i.layer'), None,
             'Art/falls.glsl:')
    rejected(root, 'void screen(inout vec3 color, ScreenInput i) {}\n', None,
             "must define 'void resolve(inout vec4 color, ResolveInput i)'")
    rejected(root, SOURCE, {'eye': [1]}, "Rename 'resolves.falls.parameters.eye'")
    rejected(root, SOURCE.replace('gain.x', 'missing.x'), None, "'missing' : undeclared identifier")
    print('prepare: diagnostics name the source line and leave no outputs', flush=True)


def layer(x, y):
    """Sum of the splats at pixel (x, y) and whether it is too close to the 0.01 cutoff to call."""
    wx, wy = (x + .5) / SCALE - 4, 2.4 - (y + .5) / SCALE
    total = [0.0] * 4
    for (cx, cy, cz), size, value, soft in SPLATS:
        ox, oy = 2 * (wx - cx) / size, -2 * (wy - cy) / size
        if abs(ox) > 1 or abs(oy) > 1 or cz < 0 and wx > 0:
            continue
        weight = max(0, 1 - ox * ox - oy * oy) ** 2
        if soft:
            behind = math.hypot(wx, wy, EYE) - math.hypot(wx, wy, EYE - cz)
            weight *= min(max(behind / soft, 0), 1)
        total = [t + v * weight for t, v in zip(total, value)]
    return total, abs(total[3] - .01) < 2e-3


def expected(x, y, plain):
    """Display color at (x, y), or None where the 0.01 cutoff is too close to call."""
    if y < 8:
        return (255, 255, 0) if x >= 80 else (0, 255, 255)
    if y >= 88:
        return (round(255 * TIME), 255, 255)
    total, near = layer(x, y)
    if near:
        return None
    if total[3] < .01:
        return plain
    alpha = 1 if x < 40 else GAIN[3]
    return tuple(min(255, 255 * t * GAIN[0] + p * (1 - alpha)) for t, p in zip(total[:3], plain))


def check(images, host, out):
    rgb = [image.convert('RGB') for image in images]
    for i, image in enumerate(rgb):
        assert image.size == (WIDTH, HEIGHT), (host, i, image.size)
        if out:
            image.save(out / f'{host}-{i:02}.png')
    plain = rgb[FRAMES.index(PLAIN)]
    shown = rgb[FRAMES.index(ACCUMULATED)]
    worst = compared = 0
    for y in range(HEIGHT):
        for x in range(WIDTH):
            want = expected(x, y, plain.getpixel((x, y)))
            if want is None:
                continue
            got = shown.getpixel((x, y))
            error = max(abs(a - b) for a, b in zip(want, got))
            worst = max(worst, error)
            compared += 1
            assert error <= 3, (host, x, y, want, got, layer(x, y))
    assert compared > .99 * WIDTH * HEIGHT, (host, compared)
    # The splats changed the frame where the reference says they should.
    assert shown.getpixel((30, 38)) != plain.getpixel((30, 38)), host
    assert shown.getpixel((90, 50)) == plain.getpixel((90, 50)), (host, 'the wall hides the splat behind it')
    # HDR blends the same result into the half-float world before tone mapping: 1 maps to 232.
    hdr = rgb[FRAMES.index(HDR)]
    for x, want in ((10, (0, 232, 232)), (150, (232, 232, 0))):
        got = hdr.getpixel((x, 3))
        assert max(abs(a - b) for a, b in zip(want, got)) <= 4, (host, 'hdr', x, want, got)
    assert rgb[3].tobytes() == shown.tobytes(), (host, 'repeat changed')
    print(f'{host}: {len(FRAMES)} frames match the reference, worst error {worst}', flush=True)


def run(root, out):
    prepared = base64.b64encode(prepare(root)).decode('ascii')
    diagnostics(root)
    gain = ','.join(map(str, GAIN))
    native, browser = root / 'native', root / 'browser'
    build(native, 'accumulation', web=False)
    data = json.dumps({'resolve': prepared, 'gain': gain, 'time': TIME})
    result = subprocess.run(['dotnet', 'dist/Probe.dll', *map(str, FRAMES)], cwd=native, input=data.encode(),
                            check=True, capture_output=True, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)),
                            timeout=120)
    # One program per world format, kept across frames, and one draw per splat batch.
    report = json.loads(result.stdout.decode().strip().splitlines()[-1])
    assert report == {'resolvePipelines': 2, 'accumulationDraws': len(SPLATS)}, result.stdout
    check([Image.open(native / f'{i}.png') for i in range(len(FRAMES))], 'desktop', out)
    build(browser, 'accumulation', web=True)
    pngs = webgl(browser, 'accumulation', {'accumulation': dict(frames=FRAMES, resolve=prepared, gain=gain,
                                                                time=TIME)})['accumulation']
    check([Image.open(io.BytesIO(base64.b64decode(png))) for png in pngs], 'browser', out)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep desktop and browser captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-accumulation-') as temp:
        run(Path(temp), args.out)
