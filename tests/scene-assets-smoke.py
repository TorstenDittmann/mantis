"""Exercise scene preparation through CLI, MCP and the generated headless host."""
import argparse
import hashlib
from io import BytesIO
import json
import os
from pathlib import Path
import re
import shutil
import struct
import subprocess
import tempfile
from xml.etree import ElementTree

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'
SAMPLE = ROOT / 'samples/Threshold/Assets/courtyard.glb'
SCENES = {'gate': 'loose/courtyard.gltf', 'second': 'courtyard.glb'}
CREDIT = 'loose/courtyard.bin'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def snapshot(root, times=True):
    return {p.relative_to(root): (p.stat().st_mtime_ns if times else None, sha(p.read_bytes()) if p.is_file() else None)
            for p in root.rglob('*')}


def unpack(path):
    data = path.read_bytes()
    magic, version, length, size, tag = struct.unpack_from('<4sIII4s', data)
    assert (magic, version, length, tag) == (b'glTF', 2, len(data), b'JSON')
    doc = json.loads(data[20:20 + size])
    blob = data[28 + size:]
    assert struct.unpack_from('<I4s', data, 20 + size) == (len(blob), b'BIN\0')
    buffer, = doc['buffers']
    assert 'uri' not in buffer and 0 <= len(blob) - buffer['byteLength'] <= 3
    return doc, blob


def part(blob, view):
    start = view.get('byteOffset', 0)
    assert view['buffer'] == 0 and start % 4 == 0 and start + view['byteLength'] <= len(blob)
    return blob[start:start + view['byteLength']]


def fixture(art):
    """Produce loose glTF without leaving any image bytes in the geometry file."""
    loose = art / 'loose'
    (loose / 'maps').mkdir(parents=True)
    shutil.copyfile(SAMPLE, art / SCENES['second'])
    doc, blob = unpack(SAMPLE)
    images = {}
    for image in doc['images']:
        index = image.pop('bufferView')
        assert image['mimeType'] == 'image/png' and re.fullmatch('[a-z]+', image['name'])
        image['uri'] = 'maps/' + image['name'] + '.png'
        images[index] = image['uri']
        (loose / image['uri']).write_bytes(part(blob, doc['bufferViews'][index]))
    assert len(images) == 5
    geometry, views, remap = bytearray(), [], {}
    for i, view in enumerate(doc['bufferViews']):
        if i in images:
            continue
        remap[i] = len(views)
        views.append(dict(view, byteOffset=len(geometry)))
        geometry.extend(part(blob, view))
        geometry.extend(bytes(-len(geometry) % 4))
    for accessor in doc['accessors']:
        accessor['bufferView'] = remap[accessor['bufferView']]
    doc['bufferViews'] = views
    doc['buffers'] = [dict(uri='courtyard.bin', byteLength=len(geometry))]
    (art / CREDIT).write_bytes(geometry)
    (art / SCENES['gate']).write_text(json.dumps(doc), encoding='utf-8')
    return doc


def inspect(art, assets, prepared, doc, converted=False):
    assert prepared['scenes'] == 2 and not prepared['missingLicenses'], prepared
    paths = json.loads((assets / 'manifest.json').read_bytes())['scenes']
    assert paths.keys() == SCENES.keys()
    meta = json.loads((assets / 'Prepared/metadata.json').read_bytes())
    assert meta['fingerprint'] == prepared['fingerprint'] and meta['license'] == 'Original fixture'
    expected = set(SCENES.values()) | {CREDIT} | {'loose/' + i['uri'] for i in doc['images']}
    assert meta['dependencies'].keys() == expected, meta
    for name, dep in meta['dependencies'].items():
        assert dep['sha256'] == sha((art / name).read_bytes())
    assert meta['dependencies'][CREDIT]['license'] == 'Geometry credit'
    for key, path in paths.items():
        entry = meta['scenes'][SCENES[key]]
        deps = expected - {SCENES['second']} if key == 'gate' else {SCENES['second']}
        assert entry['sources'] == sorted(deps) and entry['output'] == path, entry
        assert path == f"Prepared/{meta['files'][path]}.glb" and meta['files'][path] == sha((assets / path).read_bytes())
        model, blob = unpack(assets / path)
        for field in ('nodes', 'meshes', 'materials', 'samplers', 'textures'):
            assert model[field] == doc[field], field
        for image, source in zip(model['images'], doc['images'], strict=True):
            assert image['name'] == source['name'] and image['mimeType'] == 'image/png' and 'uri' not in image
            encoded = part(blob, model['bufferViews'][image['bufferView']])
            if key != 'gate':
                continue
            original = art / 'loose' / source['uri']
            if converted:
                from PIL import Image
                with Image.open(BytesIO(encoded)) as packed, Image.open(original) as raw:
                    assert packed.format == 'PNG' and packed.mode in ('RGB', 'RGBA') and packed.size == raw.size
                    assert packed.convert('RGBA').tobytes() == raw.convert('RGBA').tobytes()
            else:
                assert encoded == original.read_bytes()
    return paths


def inspect_game(result, paths):
    assert len(result['assets']) == 2 and {item['Id'] for item in result['assets']} == paths.keys(), result
    for item in result['assets']:
        assert item['Kind'] == 'scene' and paths[item['Id']] == item['Source'], item
        assert (item['Nodes'], item['Primitives'], item['Materials']) == (10, 17, 8), item
        assert (item['Vertices'], item['Triangles']) == (28788, 18151) and not item['Diagnostics'], item


def exercise(work, package, pillow):
    project = work / 'Scene Probe'
    env = {k: v for k, v in os.environ.items() if k.upper() not in
           {'MANTIS_ROOT', 'MANTISROOT', 'DISPLAY', 'WAYLAND_DISPLAY', 'PWD', 'OLDPWD'}}
    env.update(DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1', MSBUILDDISABLENODEREUSE='1',
               DOTNET_CLI_USE_MSBUILD_SERVER='0', UseSharedCompilation='false')
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')

    def execute(*args, code=0, stdin=None, environment=env):
        result = subprocess.run(args, cwd=work, env=environment, input=stdin, capture_output=True,
                                encoding='utf-8', timeout=600)
        assert result.returncode == code, (args, result.returncode, result.stdout, result.stderr)
        return result.stderr if code == 2 else result.stdout

    if package:
        match = re.fullmatch(r'Mantis\.Cli\.Local\.(.+)\.nupkg', package.name, re.I)
        assert match and package.is_file(), package
        tools, feed = work / 'tools', work / 'feed'
        feed.mkdir()
        shutil.copyfile(package, feed / package.name)
        execute('dotnet', 'tool', 'install', 'Mantis.Cli.Local', '--tool-path', tools,
                '--version', match[1], '--source', feed,
                environment={**env, 'NUGET_PACKAGES': str(work / 'packages')})
        cli = [tools / ('mantis.exe' if os.name == 'nt' else 'mantis')]
    else:
        cli = ['dotnet', CLI]
        env['MANTIS_ROOT'] = str(ROOT)

    def mantis(*args, code=0):
        raw = execute(*cli, *args, '--project', project, code=code)
        return raw if code == 2 else json.loads(raw)

    def mcp(name, error=False, **arguments):
        packets = [
            dict(id=1, method='initialize', params=dict(protocolVersion='2025-06-18', capabilities={},
                                                       clientInfo=dict(name='scene-smoke', version='1'))),
            dict(method='notifications/initialized', params={}),
            dict(id=2, method='tools/call', params=dict(name=name, arguments=arguments)),
        ]
        stdin = ''.join(json.dumps(dict(jsonrpc='2.0', **packet)) + '\n' for packet in packets)
        stdout = execute(*cli, 'mcp', '--project', project, stdin=stdin)
        hello, reply = map(json.loads, stdout.splitlines())
        assert hello['id'] == 1 and 'result' in hello and reply['id'] == 2 and 'result' in reply, stdout
        result = reply['result']
        assert result['isError'] == error, result
        content = result['content'][0]['text']
        if error:
            return content
        assert result['structuredContent'] == json.loads(content), result
        return result['structuredContent']

    execute(*cli, 'new', project)
    if package:
        sdk = ElementTree.parse(project / 'Mantis.local.props').findtext('.//MantisRoot')
        assert project in Path(sdk).resolve(strict=True).parents, sdk
    art, assets = project / 'Art', project / 'Assets'
    doc = fixture(art)
    recipe = dict(scenes=SCENES, licenses={CREDIT: 'Geometry credit'})
    source = art / 'prepare.json'
    source.write_text(json.dumps(recipe), encoding='utf-8')
    initial = snapshot(project)
    stale = mantis('prepare', '--check', code=1)
    assert stale['status'] == 'stale' and len(stale['missingLicenses']) == 7 and CREDIT not in stale['missingLicenses']
    assert json.loads(mcp('prepare', check=True, error=True)) == stale
    assert snapshot(project) == initial, 'Freshness check wrote into an unprepared project'

    recipe['license'] = 'Original fixture'
    source.write_text(json.dumps(recipe), encoding='utf-8')
    first = mantis('prepare')
    assert first['status'] == 'prepared' and set(first['scenesPacked']) == set(SCENES.values()), first
    original = inspect(art, assets, first, doc)
    last_good = snapshot(assets)
    current = mantis('prepare', '--check')
    assert current['cached'] and not current['scenesPacked'] and not current['changed']
    assert current == mcp('prepare', check=True) == mcp('prepare')
    assert snapshot(assets) == last_good, 'Cache rewrote prepared scenes'
    check = mcp('check')
    inspect_game(check, original)
    assert mantis('check', '--no-build') == check

    target = 'loose/' + doc['images'][0]['uri']
    texture = art / target
    timestamp = texture.stat().st_mtime_ns
    texture.unlink()
    assert target in mantis('prepare', code=2)
    texture.write_bytes(b'corrupt texture')
    assert 'PNG' in mcp('prepare', error=True)
    assert snapshot(assets) == last_good, 'A failed import changed the last valid output'

    # Replace one image with another checked-in PNG, retaining the old timestamp.
    texture.write_bytes((art / 'loose' / doc['images'][1]['uri']).read_bytes())
    os.utime(texture, ns=(timestamp, timestamp))
    stale = json.loads(mcp('prepare', check=True, error=True))
    assert stale['status'] == 'stale' and stale['changed'] == [target], stale
    assert snapshot(assets) == last_good, 'Stale check rewrote prepared assets'
    updated = mcp('prepare')
    assert updated['fingerprint'] == stale['fingerprint'] != first['fingerprint']
    assert updated['scenesPacked'] == [SCENES['gate']] and updated['changed'] == [target], updated
    paths = inspect(art, assets, updated, doc)
    assert paths['gate'] != original['gate'] and paths['second'] == original['second']
    assert sha((assets / paths['second']).read_bytes()) == last_good[Path(paths['second'])][1]

    if pillow:
        from PIL import Image
        jpeg, palette = doc['images'][2:4]
        old = art / 'loose' / jpeg['uri']
        jpeg['uri'], jpeg['mimeType'] = 'maps/photo.jpg', 'image/jpeg'
        with Image.open(old) as image:
            image.convert('RGB').save(art / 'loose' / jpeg['uri'], quality=90)
        old.unlink()
        path = art / 'loose' / palette['uri']
        with Image.open(path) as image:
            quantized = image.convert('RGB').quantize(colors=16)
        quantized.save(path)
        (art / SCENES['gate']).write_text(json.dumps(doc), encoding='utf-8')
        updated = mantis('prepare')
        assert updated['scenesPacked'] == [SCENES['gate']], updated
        paths = inspect(art, assets, updated, doc, converted=True)
        assert paths['second'] == original['second']

    rebuilt = mantis('check')
    inspect_game(rebuilt, paths)
    assert rebuilt['build'] != check['build']
    run = mantis('run', '--no-build', '--json', '--verify', '--expect-complete')
    assert run['verified'] and run['tick'] == 210 and run['build'] == rebuilt['build']
    cold = work / 'Cold Probe'
    execute(*cli, 'new', cold)
    shutil.copytree(art, cold / 'Art')
    fresh = json.loads(execute(*cli, 'prepare', '--project', cold))
    assert not fresh['cached'] and fresh['fingerprint'] == updated['fingerprint']
    baseline, incremental = snapshot(cold / 'Assets', False), snapshot(assets, False)
    changed = [p for p in baseline.keys() | incremental.keys() if baseline.get(p) != incremental.get(p)]
    assert not changed, f'Cold and incremental outputs differ in {changed}'
    print('Verified scene dependency tracking, rollback, cached and cold builds, CLI and MCP.' +
          (' JPEG and palette conversion verified.' if pillow else ''))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--package', type=Path, help='install a local Mantis.Cli.Local package instead of the Release CLI')
    parser.add_argument('--pillow', action='store_true', help='also exercise offline JPEG and palette PNG conversion')
    args = parser.parse_args()
    if not __debug__:
        parser.error('Run without Python optimization to enable assertions')
    with tempfile.TemporaryDirectory(prefix='mantis-scene-') as folder:
        exercise(Path(folder).resolve(), args.package, args.pillow)
