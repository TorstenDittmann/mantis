"""Prepare a project surface function, then compare desktop and browser pixels with a scalar reference."""
import argparse
import base64
import importlib.util
import io
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import ROOT, build, webgl

CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'
DOTNET = shutil.which('dotnet')
spec = importlib.util.spec_from_file_location('pbr', Path(__file__).with_name('pbr-smoke.py'))
pbr = importlib.util.module_from_spec(spec)
spec.loader.exec_module(pbr)

# Right halves take the coat color and metallic value times the instance color. Lower halves
# take the finish roughness. Every pixel adds glow times instance alpha and uses finish.y as AO.
SOURCE = '''// Test surface. Each statement replaces one channel.
void surface(inout Surface s, SurfaceInput i) {
    if (i.uv.x >= .5) {
        s.baseColor = coat.rgb * i.instance.rgb;
        s.metallic = coat.w;
    }
    if (i.uv.y >= .5) s.roughness = finish.x;
    s.emissive += glow.rgb * i.instance.a;
    s.occlusion = finish.y;
}
'''
PARAMETERS = {'coat': [.9, .62, .41, 1], 'finish': [.3, 1], 'glow': [0, 0, 0]}
INSTANCES = [(1, 1, 1, 0), (.5, .9, 1, 0), (1, .4, .2, .5), (.15, .2, .25, 1)]
ROWS = [
    dict(Base=(.96, .59, .43), Metal=1, Rough=.21, Glow=(0, 0, 0), Parameters={}),
    dict(Base=(.22, .24, .21), Metal=0, Rough=.76, Glow=(0, 0, 0),
         Parameters={'coat': [.2, .5, .32, 0], 'finish': [.9, .6, 0, 0]}),
    dict(Base=(.53, .2, .061), Metal=0, Rough=.31, Glow=(.05, .02, 0),
         Parameters={'glow': [.3, .12, .04, 0], 'finish': [.05, .35, 0, 0]}),
    dict(Base=(.56, .57, .58), Metal=1, Rough=.5, Glow=(0, 0, 0),
         Parameters={'coat': [1, .77, .34, .6], 'glow': [0, .1, .2, 0]}),
    # Surface maps fill the starting values: the top and bottom base texels on the left half and
    # an emissive texel everywhere. Instance colors still reach the function, not the base color.
    dict(Base=(.9, .8, 1), Metal=0, Rough=.6, Glow=(.4, .2, .1),
         Parameters={'glow': [.05, .1, 0, 0]},
         BaseMap=[200, 120, 40, 255, 30, 90, 180, 255], EmissiveMap=[128, 64, 255, 255]),
]
COLUMNS, CELL = len(INSTANCES), 64
WIDTH, HEIGHT = COLUMNS * CELL, len(ROWS) * CELL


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
    (folder / 'Art/test.glsl').write_text(source)
    recipe = {'surfaces': {'test': {'source': 'test.glsl', 'parameters': parameters or PARAMETERS}},
              'license': 'Test fixture'}
    (folder / 'Art/prepare.json').write_text(json.dumps(recipe))
    return folder


def prepare(root):
    folder = project(root)
    report = json.loads(mantis('prepare', '--project', str(folder)).stdout)
    assert report['status'] == 'prepared' and report['surfacesCompiled'] == ['test'], report
    assert report['shaderTools'].startswith('glslang'), report
    manifest = json.loads((folder / 'Assets/manifest.json').read_text())
    surface = folder / 'Assets' / manifest['surfaces']['test']
    data = json.loads(surface.read_text())
    assert data['format'] == 'mantis.surface/2' and [p['name'] for p in data['parameters']] == list(PARAMETERS)
    assert 'fn main(' in data['wgsl'] and 'fn main(' in data['mappedWgsl'], sorted(data)
    assert data['parameters'][1]['default'] == [.3, 1, 0, 0], data['parameters']

    # A verified unchanged preparation needs no compiler, also when a check runs.
    bare = dict(os.environ, PATH='/nonexistent', MANTIS_GLSLANG='', MANTIS_SPIRV_CROSS='')
    for args in (['prepare', '--check'], ['prepare']):
        report = json.loads(mantis(*args, '--project', str(folder), env=bare).stdout)
        assert report['status'] == 'current' and report['shaderTools'] is None, report
    print('prepare: compiled once, reused without tools', flush=True)
    return surface.read_bytes()


def rejected(root, source, parameters, fragment):
    folder = project(root, source, parameters)
    result = mantis('prepare', '--project', str(folder), check=False)
    assert result.returncode != 0 and fragment in result.stderr + result.stdout, (fragment, result.stdout, result.stderr)
    assert not (folder / 'Assets/manifest.json').exists()


def diagnostics(root):
    broken = SOURCE.replace('s.occlusion = finish.y;', 's.occlusion = finish.y\n    s.alpha = 1.;')
    rejected(root, broken, None, 'Art/test.glsl:10:')
    rejected(root, '#version 450\n' + SOURCE, None, "line 1: remove '#version'")
    rejected(root, 'void main() {}\n', None, "must define 'void surface(inout Surface s, SurfaceInput i)'")
    rejected(root, SOURCE, {'camera': [1]}, "Rename 'surfaces.test.parameters.camera'")
    rejected(root, SOURCE, {f'extra{n}': [1] for n in range(5)}, 'more than 4 parameters')
    rejected(root, SOURCE.replace('glow.rgb', 'unknownValue.rgb'), None, "'unknownValue' : undeclared identifier")
    print('prepare: diagnostics name the source line and leave no outputs', flush=True)


def grid(surface):
    return dict(Columns=COLUMNS, Eye=pbr.EYE, Suns=pbr.SUNS, VertexTint=pbr.VERTEX,
                Surface=base64.b64encode(surface).decode('ascii'),
                Rows=[dict(row, Instances=INSTANCES,
                           Parameters={k: (v + [0] * 4)[:4] for k, v in row['Parameters'].items()}) for row in ROWS])


def linear(byte):
    c = byte / 255
    return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4


def channels(row, instance, u, v):
    values = {k: (v + [0] * 4)[:4] for k, v in PARAMETERS.items()}
    values.update({k: (v + [0] * 4)[:4] for k, v in row['Parameters'].items()})
    coat, finish, glow = values['coat'], values['finish'], values['glow']
    base = [b * t for b, t in zip(row['Base'], pbr.VERTEX)]
    emission = list(row['Glow'])
    if 'BaseMap' in row:
        texel = row['BaseMap'][:3] if v < .5 else row['BaseMap'][4:7]
        base = [b * linear(c) for b, c in zip(base, texel)]
        emission = [e * linear(c) for e, c in zip(emission, row['EmissiveMap'][:3])]
    metal, rough = row['Metal'], row['Rough']
    if u >= .5:
        base = [c * i for c, i in zip(coat[:3], instance)]
        metal = coat[3]
    if v >= .5:
        rough = finish[0]
    emission = [g + w * instance[3] for g, w in zip(emission, glow[:3])]
    clamp = lambda x: max(0, min(1, x))
    return [clamp(b) for b in base], emission, clamp(metal), max(.045, clamp(rough)), clamp(finish[1])


def reference(sun):
    light, exposure = pbr.normalize(*sun[:3]), sun[3]
    image = Image.new('RGB', (WIDTH, HEIGHT))
    pixels = image.load()
    n = (0, 0, 1)
    for y in range(HEIGHT):
        for x in range(WIDTH):
            row, instance = ROWS[y // CELL], INSTANCES[x // CELL]
            u, v = (x % CELL + .5) / CELL, (y % CELL + .5) / CELL
            base, glow, metal, rough, ao = channels(row, instance, u, v)
            view = pbr.normalize(pbr.EYE[0] + 1 - (2*x+1)/WIDTH, pbr.EYE[1] - 1 + (2*y+1)/HEIGHT, pbr.EYE[2] - .4)
            half = pbr.normalize(*(l + e for l, e in zip(light, view)))
            nl, nv, nh, vh = pbr.dot(n, light), pbr.dot(n, view), pbr.dot(n, half), pbr.dot(view, half)
            specular = 0
            if nl > 0:
                alpha2 = rough**4
                def masking(cosine):
                    return ((1 + alpha2*(1/cosine**2 - 1))**.5 - 1)/2
                smith = 1/(1 + masking(nv) + masking(nl))
                distribution = alpha2 / (1 - (1-alpha2)*nh**2)**2
                specular = distribution * smith/(4*nv*nl)
            grazing = (1-vh)**5
            f0 = .04 + .96*grazing
            rgb = []
            for b, e in zip(base, glow):
                dielectric = (1-f0)*b + f0*specular
                conductor = (b + (1-b)*grazing)*specular
                direct = nl*((1-metal)*dielectric + metal*conductor)
                ambient = .12*b*(1-metal)*ao
                rgb.append(pbr.srgb((direct + ambient + e)*exposure))
            pixels[x, y] = tuple(rgb)
    return image


def compare(expected, actual, label):
    assert actual.size == expected.size, (label, actual.size)
    delta = ImageChops.difference(expected, actual)
    worst = max(high for _, high in delta.getextrema())
    if worst > 2:
        for y in range(HEIGHT):
            for x in range(WIDTH):
                if max(delta.getpixel((x, y))) == worst:
                    raise AssertionError((label, y // CELL, x // CELL, x, y, expected.getpixel((x, y)), actual.getpixel((x, y))))
    print(f'{label}: maximum channel error {worst}/255', flush=True)


def check(root, out):
    surface = prepare(root)
    diagnostics(root)
    data = grid(surface)
    expected = [reference(sun) for sun in pbr.SUNS]
    native, browser = root / 'native', root / 'browser'
    build(native, 'surface', web=False)
    result = subprocess.run(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), str(len(pbr.SUNS))], cwd=native,
                            input=json.dumps(data).encode(), check=True, capture_output=True,
                            env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
    # Five material instances share one quad. The mapped row needs the second program variant.
    assert json.loads(result.stdout.decode().strip().splitlines()[-1]) == {'surfacePipelines': 2}, result.stdout
    for i, target in enumerate(expected):
        with Image.open(native / f'{i}.png') as capture:
            if out:
                capture.save(out / f'sdl-{i}.png')
                target.save(out / f'reference-{i}.png')
            compare(target, capture.convert('RGB'), f'SDL light {i}')
    build(browser, 'surface', web=True)
    pngs = webgl(browser, 'surface', {'grid': dict(width=WIDTH, height=HEIGHT, grid=data)})['grid']
    for i, (target, png) in enumerate(zip(expected, pngs, strict=True)):
        with Image.open(io.BytesIO(base64.b64decode(png))) as capture:
            if out:
                capture.save(out / f'webgl-{i}.png')
            compare(target, capture.convert('RGB'), f'Web light {i}')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep reference and host PNGs in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-surface-') as temp:
        check(Path(temp), args.out)
