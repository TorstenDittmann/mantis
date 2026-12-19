"""Prepare a vertex function, then check that it moves vertices in every pass on the desktop and in the browser.

The fixture draws a meadow three ways: bent by the vertex function on the GPU, bent by the same
formula on the CPU, and unbent. The bent frames must match each other, including sun shadows,
ambient occlusion and contact shadows from the camera depth prepass, and the motion vectors, and
must differ from the unbent frames.
"""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import ROOT, build, webgl

CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
DOTNET = shutil.which('dotnet')

SURFACE = '''// The instance color tints each blade.
void surface(inout Surface s, SurfaceInput i) {
    s.baseColor *= i.instance.rgb;
}
'''
VERTEX = '''// Bend each blade from its root with the wind. Matches Bend in vertex-fixture.cs.
void vertex(inout Vertex v, VertexInput i) {
    float h = i.local.y;
    float phase = i.time * wind.y + i.origin.x * .7 + i.origin.z * .3;
    float push = wind.x * i.instance.x * h * h;
    v.position += vec3(push * sin(phase), lift.x * h, push * .5 * cos(phase));
}
'''
PARAMETERS = {'wind': [.35, 2.4], 'lift': [.06]}
TIMES = [.4, .45, .5, .55]
WIDTH, HEIGHT = 384, 256
# Pixels whose channels may differ by more than THRESHOLD between the GPU and CPU bends, out of
# every pixel. Float rounding moves a few edges by one pixel.
THRESHOLD, EDGE_SHARE = 8, .004


def mantis(*args, env=None, check=True):
    result = subprocess.run([DOTNET, str(CLI), *args], capture_output=True, text=True, env=env, timeout=240)
    if check and result.returncode != 0:
        raise AssertionError((args, result.stdout, result.stderr))
    return result


def project(root, vertex=VERTEX, parameters=None, recipe=None):
    folder = root / 'project'
    shutil.rmtree(folder, ignore_errors=True)
    (folder / 'Art').mkdir(parents=True)
    (folder / 'Game.csproj').write_text('<Project />')
    (folder / 'Art/blade.glsl').write_text(SURFACE)
    (folder / 'Art/sway.glsl').write_text(vertex)
    recipe = recipe or {'surfaces': {
        'moved': {'source': 'blade.glsl', 'vertex': 'sway.glsl', 'parameters': parameters or PARAMETERS},
        'still': 'blade.glsl'}}
    (folder / 'Art/prepare.json').write_text(json.dumps(dict(recipe, license='Test fixture')))
    return folder


def prepare(root):
    folder = project(root)
    report = json.loads(mantis('prepare', '--project', str(folder)).stdout)
    assert report['status'] == 'prepared' and sorted(report['surfacesCompiled']) == ['moved', 'still'], report
    manifest = json.loads((folder / 'Assets/manifest.json').read_text())
    files = {name: folder / 'Assets' / manifest['surfaces'][name] for name in ('moved', 'still')}
    moved, still = (json.loads(files[name].read_text()) for name in ('moved', 'still'))
    programs = ['color', 'mapped', 'shadow', 'cutout', 'motion', 'mappedMotion', 'accumulate']
    assert sorted(moved['vertex']) == sorted(programs + ['glsl']), sorted(moved['vertex'])
    for program in programs:
        assert '@vertex' in moved['vertex'][program] and 'fn main(' in moved['vertex'][program], program
    assert '#define wind surfaceParameters[0]' in moved['vertex']['glsl']
    assert 'vertex' not in still, sorted(still)

    # A verified unchanged preparation needs no compiler.
    bare = dict(os.environ, PATH='/nonexistent', MANTIS_GLSLANG='', MANTIS_NAGA='')
    report = json.loads(mantis('prepare', '--project', str(folder), env=bare).stdout)
    assert report['status'] == 'current' and report['shaderTools'] is None, report

    # Editing only the vertex function recompiles the surface that uses it.
    (folder / 'Art/sway.glsl').write_text(VERTEX.replace('lift.x * h', 'lift.x * h * 1.5'))
    report = json.loads(mantis('prepare', '--project', str(folder)).stdout)
    assert report['surfacesCompiled'] == ['moved'], report
    (folder / 'Art/sway.glsl').write_text(VERTEX)
    mantis('prepare', '--project', str(folder))
    print('prepare: six vertex programs, reused without tools, recompiled on edit', flush=True)
    return files['moved'].read_bytes(), files['still'].read_bytes()


def rejected(root, fragment, **kwargs):
    folder = project(root, **kwargs)
    result = mantis('prepare', '--project', str(folder), check=False)
    assert result.returncode != 0 and fragment in result.stderr + result.stdout, (fragment, result.stdout, result.stderr)
    assert not (folder / 'Assets/manifest.json').exists()


def diagnostics(root):
    rejected(root, 'Art/sway.glsl:6:', vertex=VERTEX.replace('lift.x * h', 'lift.x * height'))
    rejected(root, "must define 'void vertex(inout Vertex v, VertexInput i)'", vertex='void main() {}\n')
    rejected(root, "line 1: remove '#version'", vertex='#version 450\n' + VERTEX)
    rejected(root, "Rename 'surfaces.moved.parameters.model'", parameters={'model': [1]})
    rejected(root, "Expected a .glsl vertex function", recipe={'surfaces': {
        'moved': {'source': 'blade.glsl', 'vertex': 'sway.txt'}}})
    rejected(root, "Unknown setting 'screens.grade.vertex'", recipe={'screens': {
        'grade': {'source': 'blade.glsl', 'vertex': 'sway.glsl'}}})
    print('prepare: vertex diagnostics name the source line and leave no outputs', flush=True)


def fixture(moved, still):
    return dict(Moved=base64.b64encode(moved).decode('ascii'), Still=base64.b64encode(still).decode('ascii'),
                Wind=(PARAMETERS['wind'] + [0, 0])[:4], Lift=PARAMETERS['lift'][0], Times=TIMES)


def differing(a, b):
    """Share of pixels whose largest channel difference exceeds THRESHOLD, and the largest difference."""
    image = ImageChops.difference(a.convert('RGB'), b.convert('RGB'))
    delta = [max(p) for p in getattr(image, 'get_flattened_data', image.getdata)()]
    return sum(1 for d in delta if d > THRESHOLD) / len(delta), max(delta)


def agree(gpu, cpu, rest, label, out):
    share, worst = differing(gpu, cpu)
    moved, _ = differing(gpu, rest)
    if out:
        for name, image in (('gpu', gpu), ('cpu', cpu), ('rest', rest)):
            image.save(out / f'{label}-{name}.png')
    assert share <= EDGE_SHARE, (label, share, worst)
    assert moved > .02, (label, 'the vertex function did not move the blades', moved)
    print(f'{label}: {share:.2%} of pixels differ from the CPU bend (max {worst}/255), '
          f'{moved:.1%} from the unbent meadow', flush=True)


def motion(path):
    data = path.read_bytes()
    values = struct.unpack(f'<{len(data) // 4}f', data)
    return [values[i:i + 4] for i in range(0, len(values), 4)]


def compare_motion(native):
    for i in range(1, len(TIMES)):
        gpu, cpu, rest = (motion(native / f'{mode}-{i}.motion') for mode in ('gpu', 'cpu', 'rest'))
        assert len(gpu) == WIDTH * HEIGHT, len(gpu)
        # Motion of a pixel in pixels between the frames; compare the first two channels.
        apart = sum(1 for g, c in zip(gpu, cpu) if abs(g[0] - c[0]) * WIDTH > .25 or abs(g[1] - c[1]) * HEIGHT > .25)
        moving = sum(1 for g in gpu if abs(g[0]) * WIDTH > .25 or abs(g[1]) * HEIGHT > .25)
        still = sum(1 for r in rest if abs(r[0]) * WIDTH > .25 or abs(r[1]) * HEIGHT > .25)
        assert still == 0, ('the unbent meadow should not move', still)
        assert moving > .01 * len(gpu), ('the vertex function did not reach the motion pass', moving)
        assert apart <= EDGE_SHARE * len(gpu), ('motion vectors differ from the CPU bend', i, apart, moving)
        print(f'motion {i}: {moving} moving pixels, {apart} differ from the CPU bend by over 1/4 pixel', flush=True)


def check(root, out):
    moved, still = prepare(root)
    diagnostics(root)
    data = json.dumps(fixture(moved, still)).encode()
    native, browser = root / 'native', root / 'browser'
    build(native, 'vertex', web=False)
    env = dict(os.environ, XDG_RUNTIME_DIR=str(root))
    for mode in ('gpu', 'cpu', 'rest'):
        result = subprocess.run(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), mode], cwd=native,
                                input=data, check=True, capture_output=True, env=env, timeout=180)
        status = json.loads(result.stdout.decode().strip().splitlines()[-1])
        assert status['temporal'] == 'active', status
        # The moved surface needs its color, depth and motion programs; the still one only its color program.
        assert status['surfacePipelines'] == (3 if mode == 'gpu' else 1), (mode, status)
    for i in range(len(TIMES)):
        frames = [Image.open(native / f'{mode}-{i}.png') for mode in ('gpu', 'cpu', 'rest')]
        agree(*frames, f'desktop {i}', out)
    compare_motion(native)
    # Multisampled, the camera depth prepass needs the moved depth program at four samples too.
    result = subprocess.run(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), 'gpu', 'cinematic'], cwd=native,
                            input=data, check=True, capture_output=True, env=env, timeout=180)
    status = json.loads(result.stdout.decode().strip().splitlines()[-1])
    assert status['samples'] == 4 and status['surfacePipelines'] == 4, status
    build(browser, 'vertex', web=True)
    requests = {mode: dict(width=WIDTH, height=HEIGHT, fixture=json.loads(data), mode=mode) for mode in ('gpu', 'cpu', 'rest')}
    pngs = webgl(browser, 'vertex', requests)
    for i in range(len(TIMES)):
        frames = [Image.open(io.BytesIO(base64.b64decode(pngs[mode][i]))) for mode in ('gpu', 'cpu', 'rest')]
        agree(*frames, f'browser {i}', out)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep the frames in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-vertex-') as temp:
        check(Path(temp), args.out)
