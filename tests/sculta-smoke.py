"""Exercise Sculta-Pipe through the CLI, project MCP server and CPU-only game host."""
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'
CLOCK = '''dial = cyl(0.45,0.04) | group("Clock/Works", pivot="base") | mat("Bronze", metallic=0.8, roughness=0.45)
hand = box(0.04,0.4,0.02, at=(0,0.17,0.04)) | group("Clock/Works") | mat("Gold", metallic=0.95)
ball = icosphere(0.08, subdiv=2) | move(0,0,0.12) | group("Clock/Works") | mat("Ivory", color=(0.9,0.8,0.7))
'''


def exercise(work):
    project = work / 'Clock Study'
    art, assets = project / 'Art', project / 'Assets'
    env = dict(os.environ, MANTIS_ROOT=str(ROOT), MSBUILDDISABLENODEREUSE='1')
    for key in ('DISPLAY', 'WAYLAND_DISPLAY'):
        env.pop(key, None)
    env.setdefault('MANTIS_SCULTA', str(ROOT / 'tools/sculta/node_modules/sculta-3d/bin/sculta.mjs'))
    offline = {k: v for k, v in env.items() if k != 'MANTIS_SCULTA'}
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')

    def cli(command, *args, code=0, environment=env, stdin=None):
        target = [] if command == 'new' else ['--project', project]
        result = subprocess.run(['dotnet', CLI, command, *args, *target], cwd=work, env=environment,
                                input=stdin, encoding='utf-8', capture_output=True, timeout=600)
        assert result.returncode == code, (command, result.returncode, result.stderr, result.stdout[:2000])
        if code == 2:
            return result.stderr
        return result.stdout if stdin else json.loads(result.stdout)

    def mcp(name='prepare', error=False, **arguments):
        packets = [
            dict(id=1, method='initialize', params=dict(protocolVersion='2025-06-18', capabilities={},
                                                       clientInfo=dict(name='sculta-smoke', version='1'))),
            dict(method='notifications/initialized', params={}),
            dict(id=2, method='tools/call', params=dict(name=name, arguments=arguments)),
        ]
        stdin = ''.join(json.dumps(dict(jsonrpc='2.0', **p)) + '\n' for p in packets)
        hello, reply = map(json.loads, cli('mcp', stdin=stdin).splitlines())
        assert hello['id'] == 1 and reply['id'] == 2
        result = reply['result']
        assert result['isError'] == error, result
        text = result['content'][0]['text']
        if error:
            return text
        assert result['structuredContent'] == json.loads(text)
        return result['structuredContent']

    def snapshot():
        return {p.name: (p.stat().st_mtime_ns, p.read_bytes()) for p in assets.rglob('*') if p.is_file()}

    def inspect():
        manifest = json.loads((assets / 'manifest.json').read_bytes())
        scenes, meshes = manifest['scenes'], manifest['meshes']
        assert scenes['bell'] == scenes['copy']
        assert scenes['clock'] == meshes['raw'] and scenes['clock'].endswith('.glb')
        assert meshes['detail'] == meshes['second'] and meshes['detail'].endswith('.mlod')
        data = (assets / scenes['clock']).read_bytes()
        doc = json.loads(data[20:20 + struct.unpack_from('<I', data, 12)[0]])
        nodes = doc['nodes']
        children = {n['name']: {nodes[i]['name'] for i in n.get('children', [])} for n in nodes}
        assert children['Clock'] == {'Works'} and children['Works'] == {'dial', 'hand', 'ball'}
        pbr = next(m for m in doc['materials'] if m['name'] == 'Bronze')['pbrMetallicRoughness']
        assert abs(pbr['metallicFactor'] - .8) < 1e-5 and abs(pbr['roughnessFactor'] - .45) < 1e-5
        return scenes, meshes

    cli('new', project)
    art.mkdir()
    clock = art / 'clock.sculta'
    clock.write_text(CLOCK)
    for name in ('bell', 'copy'):
        (art / (name + '.sculta')).write_text('bell = cone(0.5, 0.2, 0.4)\n')
    detail = dict(source=clock.name, lod=[.5], collision=True)
    compact = dict(source=clock.name)
    recipe = dict(scenes={k: k + '.sculta' for k in ('bell', 'clock', 'copy')},
                  meshes=dict(detail=detail, second=detail, raw=clock.name),
                  targets=dict(web=dict(meshes=dict(detail=compact, second=compact))), license='Original fixture')
    (art / 'prepare.json').write_text(json.dumps(recipe))
    initial = snapshot()
    assert 'MANTIS_SCULTA' in cli('prepare', environment=offline, code=2)
    stale = cli('prepare', '--check', code=1)
    assert stale['status'] == 'stale' and snapshot() == initial
    first = mcp()
    assert first['fingerprint'] == stale['fingerprint'] and first['scultaVersion'] == '0.4.7'
    assert first['scultaCompiled'] == ['bell.sculta', clock.name] and first['meshesBaked'] == ['detail'], first
    scenes, meshes = inspect()
    current = cli('prepare', '--check', environment=offline)
    assert current['cached'] and not current['scultaCompiled'] and current == mcp(check=True)
    checked = mcp('check')
    assert checked == cli('check', '--no-build', environment=offline)
    info = {a['Id']: a for a in checked['assets']}
    assert set(info['clock']['NodeNames']) == {'Clock', 'Works', 'dial', 'hand', 'ball'}
    assert set(info['clock']['MaterialNames']) == {'Bronze', 'Gold', 'Ivory'}
    full, reduced = info['detail']['Levels']
    assert reduced['Triangles'] < full['Triangles'] == info['raw']['Triangles'] == info['detail']['CollisionTriangles']

    # One model changes. The dry run and a failed rebuild without the tool preserve the working pair.
    good = snapshot()
    clock.write_text(CLOCK.replace('0.45,0.04', '0.55,0.04'))
    assert 'MANTIS_SCULTA' in cli('prepare', environment=offline, code=2)
    dry = json.loads(mcp(check=True, error=True))
    assert dry['status'] == 'stale' and dry['changed'] == [clock.name] and snapshot() == good
    applied = cli('prepare')
    assert applied['fingerprint'] == dry['fingerprint'] and applied['scultaCompiled'] == [clock.name]
    edited, baked = inspect()
    assert edited['clock'] != scenes['clock'] and baked['detail'] != meshes['detail']
    assert edited['bell'] == scenes['bell'] and edited['bell'] in applied['outputs']['reused']

    good = snapshot()
    clock.write_text('dial = cyl(')
    assert 'line 1' in mcp(error=True) and snapshot() == good
    clock.write_text('dial = load("bell.glb")')
    assert 'self-contained' in cli('prepare', code=2) and snapshot() == good
    clock.write_text(CLOCK)
    assert mcp()['fingerprint'] == first['fingerprint'] and inspect() == (scenes, meshes)

    # A mesh-only settings change can reuse the verified scene GLB without Sculta.
    web = cli('prepare', '--target', 'web', environment=offline)
    assert not web['scultaCompiled'] and web['meshesBaked'] == ['detail']
    targets, compact_meshes = inspect()
    assert targets == scenes and compact_meshes['detail'] != meshes['detail']
    print('Verified Sculta scenes, mesh detail, cache reuse, target overrides and publication safety on CLI and MCP.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis-sculta-smoke-') as directory:
        exercise(Path(directory))
