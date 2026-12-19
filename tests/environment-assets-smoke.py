"""Bake a tiny RGBE panorama and inspect a generated game through the CLI and project MCP."""
import argparse
import hashlib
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
HEADER = b'#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y 2 +X 4\n'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def snapshot(root):
    return {p.relative_to(root): (p.stat().st_mtime_ns, sha(p.read_bytes()) if p.is_file() else None)
            for p in root.rglob('*')}


def panorama(red):
    # Flat RGBE for short rows. Exponent 130 gives a linear scale of 1/64.
    return HEADER + bytes((red, 64, 32, 130)) * 8


def inspect_map(project, red):
    assets = project / 'Assets'
    manifest = json.loads((assets / 'manifest.json').read_bytes())
    name = manifest['environments']['loft']
    assert re.fullmatch(r'Prepared/[0-9a-f]{64}\.mibl', name), manifest
    data = (assets / name).read_bytes()
    assert struct.unpack_from('<4sHH', data) == (b'MIBL', 1, 8)
    assert len(data) == 40 + 60 * 80 * 8 and data[-32:] == hashlib.sha256(data[8:-32]).digest()
    assert struct.unpack_from('<4e', data, 8) == (red / 64, 1, .5, 1)
    metadata = json.loads((assets / 'Prepared/metadata.json').read_bytes())
    assert metadata['files'][name] == sha(data) and metadata['license'] == 'original', metadata
    assert metadata['dependencies']['loft.hdr']['sha256'] == sha(panorama(red)), metadata
    return name


def inspect_game(check, name, red):
    asset, = check['assets']
    assert (asset['Kind'], asset['Id'], asset['Source']) == ('environment', 'loft', name), asset
    assert (asset['Width'], asset['Height']) == (60, 80), asset
    assert check['environment']['2d'] is None, check
    expected = dict(size=8, width=60, height=80, bytes=38400, rotation=.25, intensity=red / 64)
    assert check['environment']['3d'] == expected, check
    assert check['renderGraph']['3d'][0]['stage'] == 'shadow', check


def exercise(work, package):
    project = work / 'Light Probe'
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
                                                       clientInfo=dict(name='environment-smoke', version='1'))),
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
    # Feed a texel into the reported intensity. A stale embedded map would
    # otherwise have identical dimensions after changing the source panorama.
    harbor = project / 'Harbor.cs'
    code = harbor.read_text(encoding='utf-8')
    anchor = '        _scene.Batches.Clear();'
    assert code.count(anchor) == 1, 'Update the probe for the new starter scene'
    harbor.write_text(code.replace(anchor, '''        var map = Mantis.Game.Assets.Load(typeof(ProjectGame).Assembly).Environment("loft");
        _scene.Lighting = is3D ? new Lighting(Identity, default, new Vector4(0, 1, 0, 1), default, default) : null;
        _scene.Environment = is3D ? new EnvironmentLighting(map, .25f, (float)map.Pixels[0]) : null;
''' + anchor), encoding='utf-8')

    assets, art = project / 'Assets', project / 'Art'
    art.mkdir()
    options = dict(source='loft.hdr', size=8, samples=16)
    recipe = dict(environments=dict(loft=options), license='original')
    (art / 'prepare.json').write_text(json.dumps(recipe), encoding='utf-8')
    source = art / 'loft.hdr'
    source.write_bytes(panorama(128))
    timestamp = source.stat().st_mtime_ns
    untouched = snapshot(project)
    stale = mantis('prepare', '--check', code=1)
    assert stale['status'] == 'stale' and not stale['cached'], stale
    assert json.loads(mcp('prepare', check=True, error=True)) == stale
    assert snapshot(project) == untouched, 'A first freshness check changed the project'

    first = mantis('prepare')
    assert first['status'] == 'prepared' and first['fingerprint'] == stale['fingerprint'], first
    assert first['environments'] == 1 and first['environmentsBaked'] == ['loft'], first
    original = inspect_map(project, 128)
    prepared = snapshot(assets)
    current = mantis('prepare', '--check')
    assert current['status'] == 'current' and current['cached'] and not current['environmentsBaked'], current
    assert current == mcp('prepare', check=True) == mcp('prepare')
    assert snapshot(assets) == prepared, 'A cache hit rewrote prepared assets'

    check = mcp('check')
    inspect_game(check, original, 128)
    assert mantis('check', '--no-build') == check
    source.write_bytes(panorama(192)[:-1])
    for failure in (mantis('prepare', code=2), mcp('prepare', error=True)):
        assert 'loft.hdr' in failure and 'Truncated' in failure, failure
    assert snapshot(assets) == prepared, 'A failed bake replaced the last good map'

    source.write_bytes(panorama(192))
    os.utime(source, ns=(timestamp, timestamp))
    stale = json.loads(mcp('prepare', check=True, error=True))
    assert stale['status'] == 'stale' and stale['changed'] == ['loft.hdr'], stale
    assert snapshot(assets) == prepared, 'Freshness check wrote changed assets'
    updated = mcp('prepare')
    assert updated['fingerprint'] != first['fingerprint'] and updated['fingerprint'] == stale['fingerprint']
    assert updated['environmentsBaked'] == ['loft'] and updated['changed'] == ['loft.hdr'], updated
    corrected = inspect_map(project, 192)
    assert corrected != original and not (assets / original).exists()
    rebuilt = mantis('check')
    inspect_game(rebuilt, corrected, 192)
    assert rebuilt['build'] != check['build'], 'Changing embedded map bytes must invalidate the game build'
    run = mantis('run', '--verify', '--expect-complete', '--no-build', '--json')
    assert run['verified'] and run['tick'] == 210 and run['build'] == rebuilt['build'], run
    print('Verified headless CLI and MCP environment preparation, cache, rollback and fresh embedded lighting.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--package', type=Path, help='install this local Mantis.Cli.Local NuGet tool instead of the Release CLI')
    args = parser.parse_args()
    if not __debug__:
        parser.error('Run without Python optimization to enable assertions')
    with tempfile.TemporaryDirectory(prefix='mantis-environment-') as folder:
        exercise(Path(folder).resolve(), args.package)
