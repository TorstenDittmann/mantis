"""Prepare a game for two targets and run its exports after detaching the project."""
import argparse
import json
import mmap
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import tempfile

from PIL import Image

from cinematic_smoke import CLI, ROOT, browser_views, site


GAME = '''using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed class ProjectGame : Game
{
    private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
    public override string Title => "Target Probe";
    public override bool Cinematic => true;
    public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.Use)]);
    public override bool IsComplete => Tick == 60;
    protected override void OnReset() { }
    protected override void OnTick(GameInput input) { }
    public override JsonObject State => new()
    {
        ["art"] = new JsonObject
        {
            ["door"] = _assets.Scene("door").Nodes[0].Name,
            ["frame"] = _assets.Scene("frame").Nodes[0].Name,
            ["width"] = _assets.Metadata.Single(a => a.Id == "panel").Width
        }
    };

    public override Scene Draw(bool is3D, float aspect, float yaw)
    {
        var scene = new Scene { Texture = _assets.Atlas };
        var scale = Matrix4x4.CreateScale(1, 2, 1);
        scene.Add(_assets.Sprite("panel"), scale * Matrix4x4.CreateTranslation(-.5f, 0, .5f), Vector4.One);
        scene.Add(_assets.Sprite("trim"), scale * Matrix4x4.CreateTranslation(.5f, 0, .5f), Vector4.One);
        return scene;
    }
}
'''
FULL, COMPACT, SHARED = (217, 71, 42), (24, 180, 156), (242, 195, 62)


def marker(name):
    return f'MANTIS_asset_targets_{name}_v1'


def fixture(project):
    (project / 'Harbor.cs').unlink()
    (project / 'Game.cs').write_text(GAME, encoding='utf-8')
    art = project / 'Art'
    art.mkdir()
    (art / 'triangle.bin').write_bytes(struct.pack('<9f', 0, 0, 0, 1, 0, 0, 0, 1, 0))
    for name in ('full', 'compact', 'shared', 'unused'):
        scene = dict(asset=dict(version='2.0'), scene=0, scenes=[dict(nodes=[0])],
                     nodes=[dict(name=marker(name), mesh=0)],
                     meshes=[dict(primitives=[dict(attributes=dict(POSITION=0))])],
                     buffers=[dict(uri='triangle.bin', byteLength=36)],
                     bufferViews=[dict(buffer=0, byteLength=36)],
                     accessors=[dict(bufferView=0, componentType=5126, count=3, type='VEC3',
                                     min=[0, 0, 0], max=[1, 1, 0])])
        (art / f'{name}.gltf').write_text(json.dumps(scene), encoding='utf-8')
    Image.new('RGB', (16, 8), FULL).save(art / 'full.png')
    Image.new('RGB', (2, 2), SHARED).save(art / 'shared.png')
    Image.new('RGB', (3, 3), FULL).save(art / 'compact.png')
    recipe = dict(scenes=dict(door='full.gltf', frame='shared.gltf'), license='Original fixture',
                  sprites=dict(panel='full.png', trim='shared.png'),
                  targets=dict(web=dict(scenes=dict(door='compact.gltf'), sprites=dict(panel='compact.png'))))
    (art / 'prepare.json').write_text(json.dumps(recipe), encoding='utf-8')


def resources(project):
    assets = project / 'Assets'
    return {p.relative_to(assets).as_posix(): p.read_bytes() for p in assets.rglob('*')
            if p.suffix in ('.glb', '.png') or p.name == 'manifest.json'}


def receipt(report, target, before, after, packed):
    assert report['target'] == target and report['toolVersion'], report
    assert sorted(report['scenesPacked']) == sorted(packed), report
    assert report['cached'] == (before == after), report
    assert len(after) == 4, after.keys()
    same = {name for name in after if before.get(name) == after[name]}
    expected = dict(written=sorted(after.keys()-same), reused=sorted(same),
                    removed=sorted(before.keys()-after.keys()))
    assert report['outputs'] == expected, (report, expected)


def package(directory, variant):
    # Node names exist only inside the source glTFs and the prepared GLBs.
    # Inspect the actual single-file desktop host and uncompressed WebCIL assets.
    found = set()
    for file in directory.rglob('*'):
        if file.is_file() and file.stat().st_size:
            with file.open('rb') as stream, mmap.mmap(stream.fileno(), 0, access=mmap.ACCESS_READ) as data:
                found.update(re.findall(rb'MANTIS_asset_targets_([a-z]+)_v1', data))
    assert found == {variant.encode(), b'shared'}, (directory, found)


def swatches(image, color, name, out):
    assert image.size == (640, 360)
    for x, expected in [(160, color), (480, SHARED)]:
        actual = image.getpixel((x, 180))[:3]
        assert actual == expected, (name, x, expected, actual)
    if out:
        image.save(out / f'{name}.png')


def exercise(work, out):
    project = work / 'Target Probe'
    env = dict(os.environ, MANTIS_ROOT=str(ROOT), XDG_RUNTIME_DIR=str(work), DOTNET_NOLOGO='1',
               DOTNET_CLI_TELEMETRY_OPTOUT='1', MSBUILDDISABLENODEREUSE='1')
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')

    def execute(*args, code=0, stdin=None):
        result = subprocess.run(args, cwd=work, env=env, input=stdin, capture_output=True,
                                encoding='utf-8', timeout=600)
        assert result.returncode == code, (args, result.returncode, result.stderr, result.stdout)
        return result.stderr if code == 2 else result.stdout

    def mantis(*args, code=0):
        response = execute('dotnet', CLI, *args, '--project', project, code=code)
        return response if code == 2 else json.loads(response)

    def prepare_web(check):
        packets = [
            dict(id=1, method='initialize', params=dict(protocolVersion='2025-06-18', capabilities={},
                                                       clientInfo=dict(name='targets-smoke', version='1'))),
            dict(method='notifications/initialized', params={}),
            dict(id=2, method='tools/call', params=dict(name='prepare', arguments=dict(target='web', check=check))),
        ]
        request = ''.join(json.dumps(dict(jsonrpc='2.0', **packet)) + '\n' for packet in packets)
        replies = execute('dotnet', CLI, 'mcp', '--project', project, stdin=request)
        hello, reply = map(json.loads, replies.splitlines())
        assert hello['id'] == 1 and reply['id'] == 2, replies
        result = reply['result']
        assert not result['isError'] and result['structuredContent'] == json.loads(result['content'][0]['text']), result
        return result['structuredContent']

    def blocked(target):
        destination = work / 'rejected'
        message = mantis('export', target, '--out', destination, code=2)
        assert 'prepare' in message.lower() and not destination.exists(), message

    def export(target, variant, width):
        trace = mantis('run', '--trace', '--verify', '--expect-complete')
        assert trace['verified'] and trace['tick'] == 60, trace
        expected = dict(door=marker(variant), frame=marker('shared'), width=width)
        assert trace['frames'][1]['state']['art'] == expected, trace['frames'][1]
        bundle = mantis('export', target, '--out', work / target)
        assert Path(bundle['directory']).samefile(work / target) and bundle['bytes'] > 0, bundle
        package(work / target, variant)
        print(f'Exported {target} with {variant} scene and {width}px sprite.', flush=True)
        return trace['frames'], work / target / bundle['entry']

    execute('dotnet', CLI, 'new', project)
    fixture(project)
    first = mantis('prepare')
    full = resources(project)
    receipt(first, 'universal', {}, full, ['full.gltf', 'shared.gltf'])
    receipt(mantis('prepare', '--target', 'universal', '--check'), 'universal', full, full, [])
    web = prepare_web(False)
    compact = resources(project)
    receipt(web, 'web', full, compact, ['compact.gltf'])
    blocked('desktop')

    # Changing the active source must also block a matching-target export.
    Image.new('RGB', (4, 4), COMPACT).save(project / 'Art/compact.png')
    stale = mantis('prepare', '--target', 'web', '--check', code=1)
    assert stale['changed'] == ['compact.png'] and stale['status'] == 'stale', stale
    blocked('web')
    assert resources(project) == compact
    updated = mantis('prepare', '--target', 'web')
    ready = resources(project)
    receipt(updated, 'web', compact, ready, [])
    assert updated['changed'] == ['compact.png'] and updated['fingerprint'] == stale['fingerprint'], updated
    current = mantis('prepare', '--target', 'web', '--check')
    assert current == prepare_web(True)
    receipt(current, 'web', ready, ready, [])
    web_frames, _ = export('web', 'compact', 4)

    desktop = mantis('prepare', '--target', 'desktop')
    receipt(desktop, 'desktop', ready, full, ['full.gltf'])
    assert resources(project) == full and len({r['fingerprint'] for r in (first, updated, desktop)}) == 3
    blocked('web')
    native_frames, entry = export('desktop', 'full', 16)
    # A runtime-specific export carries only its own wgpu-native library, which the capture below loads.
    wgpu = [p.relative_to(entry.parent).as_posix() for p in entry.parent.rglob('*wgpu_native*')]
    assert len(wgpu) == 1 and re.fullmatch(r'runtimes/[a-z]+-(x64|arm64)/native/(lib)?wgpu_native\.\w+', wgpu[0]), wgpu

    # Both hosts now have to resolve all resources from the published bundles.
    project.rename(work / 'detached')
    png = work / 'frame.png'
    capture = json.loads(execute(entry, 'capture', '--out', png, '--tick', '1', '--width', '640', '--height', '360'))
    assert capture['state'] == native_frames[1]['state'], capture
    with Image.open(png) as image:
        swatches(image, FULL, 'desktop', out)
    with site(work / 'web', None) as url:
        view, = browser_views(url, 'Target Probe', web_frames, ['opaque'], ticks=[1])
        swatches(view.image, COMPACT, 'web', out)
    print('Verified packaged desktop and WebGL pixels and replay state with the source project detached.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Save both rendered frames in a new directory.')
    if not __debug__:
        parser.error('Run without Python optimization to enable assertions.')
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-targets-') as folder:
        exercise(Path(folder).resolve(), options.out)
