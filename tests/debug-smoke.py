"""Check debug captures on desktop and browser, then trace a faulty asset from a pixel to its file and draw.

The fixture part draws every debug pass of debug-fixture.cs on the desktop with Lavapipe and in Chromium
WebGPU and compares interior pixels with values derived from the same numbers. The project part captures
normals of a new project through the CLI, finds the panel whose normals face away from the camera and
names its OBJ file and draw from one pixel. Needs Pillow, Playwright, Lavapipe and Chromium.
"""
import argparse
import base64
import io
import json
from math import pi, sqrt, tan, radians, log2
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image

from render_probe import build, webgl

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
WIDTH, HEIGHT = 128, 64
VIEWS = dict(frame=0, albedo=1, normals=2, roughness=3, depth=4, ids=5, direct=6, indirect=7, reflections=8,
             shadows=9, motion=10, overdraw=11)
# The normal frame first and last checks that debug passes leave the host as they found it.
REQUESTS = ['frame', *[v for v in VIEWS if v != 'frame'], 'indirect+env', 'reflections+env', 'frame']
EYE = (0, 0, 10)
SUN = (0, .6, .8)
COS30, SIN30 = sqrt(3)/2, .5


def srgb(x):
    x = max(0, min(1, x))
    return 255 * (12.92*x if x <= .0031308 else 1.055*x**(1/2.4)-.055)


def linear(c):
    return c/12.92 if c <= .04045 else ((c+.055)/1.055)**2.4


def unit(v):
    length = sqrt(sum(c*c for c in v))
    return tuple(c/length for c in v)


def dot(a, b):
    return sum(i*j for i, j in zip(a, b))


def brdf(base, metallic, roughness, n, v, l):
    """directBrdf in lit.frag."""
    roughness = max(roughness, .045)
    h = unit(tuple(a+b for a, b in zip(v, l)))
    nl, nv = max(0, min(1, dot(n, l))), max(0, min(1, dot(n, v)))
    nh, vh = max(0, min(1, dot(n, h))), max(0, min(1, dot(v, h)))
    a2 = roughness**4
    f = (1 - nh*nh) + a2*nh*nh
    distribution = a2/(pi*f*f)
    smith = nl*sqrt(nv*nv*(1-a2)+a2) + nv*sqrt(nl*nl*(1-a2)+a2)
    specular = distribution*(.5/smith) if smith > 0 else 0
    schlick = (1-vh)**5
    fresnel = .04 + .96*schlick
    out = []
    for c in base:
        dielectric = c/pi + (specular - c/pi)*fresnel
        metal = (c + (1-c)*schlick)*specular
        out.append(pi*nl*(dielectric + (metal-dielectric)*metallic))
    return out


# Front-most objects of the second frame: name, draw, rectangle, depth, base color, metallic, roughness.
# The panel turns 30 degrees about Y, so its rectangle is the projection and its depth varies with x.
OBJECTS = [
    ('legacy', 8, (3, 4, 1, 2), 0, (.25, .75, .5), 0, 1),
    ('front', 3, (1.5, 2.5, -.5, .5), .5, (.9, .9, .2), 0, .3),
    ('tile', 6, (.25, .75, 1, 1.5), 0, (.9, .9, .9), 0, .6),
    ('pane', 5, (-.5, .5, -1.8, -1.2), 0, (.3, .5, .9), 0, .4),
    ('panel', 1, (-2.5-COS30, -2.5+COS30, -1, 1), None, (.1, .6, .3), .5, .25),
    ('back', 2, (1, 3, -1, 1), -1, (.2, .2, .9), 0, .5),
    ('wall', 0, (-4, 4, -2, 2), -2, (.8, .3, .1), 0, .7),
]
# Fragments that pass the depth test: the wall, then whatever covers it. The hidden card fails.
LAYERS = dict(wall=1, panel=2, back=2, front=3, tile=2, pane=2, legacy=2)
SHADOW = (-1, 0, -.5, .3)  # The shadow-only caster on the wall.
TRAIL = (-.25, .25, 1, 1.5)  # Where the tile was in the first motion frame.


def world(px, py):
    return (px+.5)/16 - 4, 2 - (py+.5)/16


def near(x, y, rect, margin):
    x0, x1, y0, y1 = rect
    return x0 - margin < x < x1 + margin and y0 - margin < y < y1 + margin and not (
        x0 + margin < x < x1 - margin and y0 + margin < y < y1 - margin)


def inside(x, y, rect):
    x0, x1, y0, y1 = rect
    return x0 < x < x1 and y0 < y < y1


def surface(px, py, margin=1.5/16):
    """The front-most object, or None near any edge where rasterization may pick either side."""
    x, y = world(px, py)
    for o in OBJECTS[:-1]:
        if near(x, y, o[2], margin):
            return None
    return next(o for o in OBJECTS if inside(x, y, o[2]))


def expected(view, px, py):
    o = surface(px, py)
    if o is None:
        return None
    name, draw, _, z, base, metallic, roughness = o
    x, y = world(px, py)
    if name == 'panel':
        z = -(x + 2.5) * tan(radians(30))
    n = (SIN30, 0, COS30) if name == 'panel' else (0, 0, 1)
    shadowed = name == 'wall' and inside(x, y, SHADOW)
    if view in ('direct', 'shadows') and name == 'wall' and near(x, y, SHADOW, 4/16):
        return None
    legacy = name == 'legacy'
    if view == 'albedo':
        return tuple(c*255 for c in base) if legacy else tuple(map(srgb, base))
    if view == 'normals':
        return tuple(255*(.5*c+.5) for c in n)
    if view == 'roughness':
        return (255*max(roughness, .045),)*3
    if view == 'depth':
        d = sqrt(sum((a-b)**2 for a, b in zip((x, y, z), EYE)))
        return (255*(1 - log2(1+d)/log2(1025)),)*3
    if view == 'ids':
        c = (draw+1)*0x9E3779 & 0xFFFFFF
        return c >> 16, c >> 8 & 255, c & 255
    if view == 'shadows':
        return (0 if shadowed else 255,)*3
    if view == 'direct':
        if legacy:
            return tuple(255*min(1, c*k*.8) for c, k in zip(base, (1.04, .66, .314)))
        v = unit(tuple(e-p for e, p in zip(EYE, (x, y, z))))
        light = brdf(base, metallic, roughness, n, v, SUN)
        return tuple(srgb(0 if shadowed else c) for c in light)
    if view == 'indirect':
        if legacy:
            sky = (.51, .537, .632)
            return tuple(255*c*s for c, s in zip(base, sky))
        return tuple(srgb(.12*c*(1-metallic)) for c in base)
    if view == 'reflections':
        return (0, 0, 0)
    if view == 'overdraw':
        return (4*LAYERS[name],)*3
    if view == 'motion':
        if near(x, y, TRAIL, 1.5/16) or inside(x, y, TRAIL):
            return None
        return (192 if name == 'tile' else 128, 128, 255)
    raise ValueError(view)


def verify(image, view, label):
    checked = worst = 0
    tolerance = 0 if view in ('ids', 'overdraw') else 1.6 if view != 'direct' else 2.6
    for py in range(HEIGHT):
        for px in range(WIDTH):
            target = expected(view, px, py)
            if target is None:
                continue
            actual = image.getpixel((px, py))
            error = max(abs(a-b) for a, b in zip(actual, target))
            if error > tolerance:
                raise AssertionError((label, view, px, py, tuple(round(c, 1) for c in target), actual))
            worst = max(worst, error)
            checked += 1
    assert checked > 3000, (label, view, checked)
    return checked, worst


def images(results, folder, web, out):
    host = 'web' if web else 'sdl'
    shots = []
    for request, data in zip(REQUESTS, results, strict=True):
        assert data['request'] == request
        source = io.BytesIO(base64.b64decode(data.pop('png'))) if web else folder / f'{request}.png'
        with Image.open(source) as image:
            assert image.size == (WIDTH, HEIGHT)
            rgb = image.convert('RGB')
        if out:
            rgb.save(out / f'{host}-{request}.png')
        stages = [s[0].lower() + s[1:] for s in data['stages']]
        name = request.split('+')[0]
        if name == 'frame':
            assert 'postProcess' in stages, (host, stages)
        else:
            # A debug frame draws no fog or HUD, and only motion keeps the motion stage.
            assert stages[:3] == ['shadow', 'opaque', 'transparent'] and stages[-1] == 'postProcess', (host, request, stages)
            assert ('motion' in stages) == (name == 'motion'), (host, request, stages)
            assert data['worldFormat'] == 'rgba8', (host, request, data)
        shots.append(rgb)
    first, last = shots[0], shots[-1]
    assert first.tobytes() == last.tobytes(), f'{host}: the normal frame changed after debug passes'
    return dict(zip(REQUESTS[:-1], shots))


def fixture(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'debug', web=False)
    build(browser, 'debug', web=True)
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', *REQUESTS], cwd=native,
                                    env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=180)
    sdl = images([json.loads(line) for line in lines.splitlines()], native, False, out)
    requests = [dict(request=r, view=VIEWS[r.split('+')[0]], environment=r.endswith('+env')) for r in REQUESTS]
    page, = webgl(browser, 'debug', {'all': dict(requests=requests)}).values()
    web = images(page, browser, True, out)
    for view in VIEWS:
        if view == 'frame':
            continue
        for host, shots in (('sdl', sdl), ('web', web)):
            checked, worst = verify(shots[view], view, host)
            print(f'{host} {view}: {checked} pixels within {worst:.1f}/255', flush=True)
    for request in REQUESTS[:-1]:
        a, b = sdl[request], web[request]
        diff = [max(abs(p-q) for p, q in zip(a.getpixel((x, y)), b.getpixel((x, y))))
                for y in range(HEIGHT) for x in range(WIDTH) if surface(x, y, 2.5/16)]
        limit = 0 if request in ('ids', 'overdraw') else 3
        assert max(diff) <= limit, (request, max(diff))
    # The uniform sky reflects from every surface and lights the diffuse term.
    for host, shots in (('sdl', sdl), ('web', web)):
        for px, py in ((10, 10), (30, 32)):
            assert sum(shots['reflections+env'].getpixel((px, py))) > 60, (host, px, py)
            assert shots['indirect+env'].getpixel((px, py)) != shots['indirect'].getpixel((px, py)), host
    print(f'desktop and browser matched {len(REQUESTS) - 2} debug captures')


GAME = '''using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

// Two painted panels from OBJ files. The second was exported with its normals reversed.
public sealed class ProjectGame : Game
{
    private readonly Scene _scene = new() { ClearColor = new(.05f, .06f, .08f, 1) };
    public override string Title => "Faulty Panel";
    public override bool Cinematic => true;
    public override bool SupportsViewSwitch => false;
    public override bool IsComplete => Tick == 10;
    public override Replay<GameInput> Replay { get; } = new(Enumerable.Range(1, 10)
        .Select(t => new ScheduledInput<GameInput>(t, GameInput.East)).ToArray());
    public override JsonObject State => new() { ["tick"] = Tick };
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }

    public ProjectGame()
    {
        var assets = Assets.Load(typeof(ProjectGame).Assembly);
        Vector3 eye = new(0, 0, 6), sun = Vector3.Normalize(new(.3f, .5f, 1));
        _scene.Lighting = new(Lighting.DirectionalShadow(Vector3.Zero, sun, 10), new(eye, 0), new(sun, 1), default, default);
        _scene.ViewProjection = Matrix4x4.CreateLookAt(eye, Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(.9f, 16f / 9, .1f, 50);
        void Panel(string id, float x)
        {
            var mesh = assets.Mesh(id);
            var painted = new Mesh(mesh.Vertices, mesh.Indices)
            {
                Material = new PbrMaterial(new(.7f, .55f, .3f, 1), 0, .5f, Vector3.Zero)
            };
            _scene.Batches.Add(new(painted, [new(Matrix4x4.CreateTranslation(x, 0, 0), Vector4.One)]) { Id = id });
        }
        Panel("sound", -1.2f);
        Panel("faulty", 1.2f);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw) => _scene;
}
'''


def panel(normal):
    corners = '\n'.join(f'v {x} {y} 0' for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1)))
    return f'{corners}\nvn 0 0 {normal}\nvt 0 0\nf 1/1/1 2/1/1 3/1/1\nf 1/1/1 3/1/1 4/1/1\n'


def trace(work, out):
    project = work / 'Faulty Panel'
    env = dict(os.environ, MANTIS_ROOT=str(ROOT), MSBUILDDISABLENODEREUSE='1')

    def cli(command, *args, code=0):
        target = [] if command == 'new' else ['--project', project]
        result = subprocess.run(['dotnet', CLI, command, *map(str, args), *target], cwd=work, env=env,
                                capture_output=True, text=True, timeout=600)
        assert result.returncode == code, (command, args, result.stderr, result.stdout[:2000])
        return json.loads(result.stdout) if code == 0 else result.stderr

    cli('new', project)
    (project / 'Harbor.cs').unlink(missing_ok=True)
    (project / 'Game.cs').write_text(GAME)
    models = project / 'Assets/models'
    models.mkdir(parents=True)
    (models / 'sound.obj').write_text(panel(1))
    (models / 'faulty.obj').write_text(panel(-1))
    (project / 'Assets/manifest.json').write_text(json.dumps(
        dict(meshes=dict(sound='models/sound.obj', faulty='models/faulty.obj'))))
    run = cli('run', '--verify', '--expect-complete')
    assert run['verified'], run
    size = ('--width', 480, '--height', 270, '--tick', 5)
    normals = cli('capture', *size, '--pass', 'normals', '--out', work / 'normals.png')
    assert normals['debug']['pass'] == 'normals' and normals['debug']['draws'] is None, normals['debug']
    with Image.open(normals['path']) as image:
        rgb = image.convert('RGB')
    if out:
        rgb.save(out / 'faulty-normals.png')
    # A surface facing the camera has blue above 128. Reversed normals point away from it. The
    # background is black.
    away = [(x, y) for y in range(270) for x in range(480) if rgb.getpixel((x, y))[2] < 100 < rgb.getpixel((x, y))[0]]
    toward = [(x, y) for y in range(270) for x in range(480) if rgb.getpixel((x, y))[2] > 200]
    assert len(away) > 2000 and len(toward) > 2000, (len(away), len(toward))
    x = sorted(p[0] for p in away)[len(away) // 2]
    y = sorted(p[1] for p in away)[len(away) // 2]
    assert (x, y) in away, (x, y)
    traced = cli('capture', '--no-build', *size, '--pass', 'normals', '--x', x, '--y', y,
                 '--out', work / 'normals-pixel.png')
    pixel = traced['debug']['pixel']
    assert (pixel['x'], pixel['y']) == (x, y) and pixel['rgba'][:3] == list(rgb.getpixel((x, y))), pixel
    hit = pixel['hit']
    assert hit['draw'] == 1 and hit['objectId'] == 'faulty', hit
    assert hit['source'] == dict(asset='faulty', file='Assets/models/faulty.obj', part=None, material=None), hit
    # The object ID capture names every draw, and its pixel decodes to the same draw.
    ids = cli('capture', '--no-build', *size, '--pass', 'ids', '--x', x, '--y', y, '--out', work / 'ids.png')
    legend = {d['color']: d for d in ids['debug']['draws']}
    with Image.open(ids['path']) as image:
        color = '#{:02x}{:02x}{:02x}'.format(*image.convert('RGB').getpixel((x, y)))
        if out:
            image.save(out / 'faulty-ids.png')
    assert legend[color] == hit == ids['debug']['pixel']['hit'], (legend.get(color), hit)
    assert [d['source']['file'] for d in ids['debug']['draws']] == ['Assets/models/sound.obj', 'Assets/models/faulty.obj']
    # The CPU picker agrees.
    pick = cli('pick', '--no-build', *size, '--x', x, '--y', y)
    assert pick['hit']['draw'] == 1 and pick['hit']['source']['file'] == 'Assets/models/faulty.obj', pick
    assert 'Unknown debug pass' in cli('capture', '--no-build', '--pass', 'albedos', '--out', work / 'bad.png', code=2)
    print(f'Traced the reversed normals at pixel {x}, {y} to draw 1 in Assets/models/faulty.obj')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep desktop and browser captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-debug-') as temp:
        fixture(Path(temp), args.out)
        trace(Path(temp), args.out)
