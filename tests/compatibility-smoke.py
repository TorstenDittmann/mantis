"""DEV-10. Read original recordings and rebuild historical games with the current SDK."""
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
FIXTURES = ROOT / 'tests/fixtures/compatibility'
CLI = ['dotnet', ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll']
ENV = {k: v for k, v in os.environ.items()
       if k.upper() not in {'DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_ROOT', 'MANTISROOT'}}


def invoke(*args, stdin=None, error=None):
    result = subprocess.run([*CLI, *args], cwd=ROOT, env=ENV, capture_output=True,
                            input=stdin, text=True, timeout=180)
    assert result.returncode == (2 if error else 0), (args, result.stdout, result.stderr)
    if error:
        assert not result.stdout and all(word in result.stderr for word in error), result
    elif stdin:
        return [json.loads(line) for line in result.stdout.splitlines()]
    else:
        return json.loads(result.stdout)


def reproduce(work, name, *options):
    old = FIXTURES / (name + '.trace.json')
    fresh = work / (name + '.json')
    run = invoke('run', *options, '--replay', FIXTURES / (name + '.inputs.json'),
                 '--verify', '--json', '--save', fresh)
    assert run['verified'] and run['runId'], run
    assert invoke('compare', old, fresh) == dict(equal=True, difference=None)
    # Compare only checks behavior. Also pin the recording dialect and replay parameters.
    prior = json.loads(old.read_bytes())
    for key in ('format', 'seed', 'scenario', 'delay', 'ticksPerSecond', 'tick', 'succeeded'):
        assert run.get(key) == prior.get(key), (key, run)
    assert run['runId'] != prior.get('runId')
    return fresh


def check_projects(work):
    gate = FIXTURES / 'gate.trace.json'
    opened = invoke('step', '--from', gate, '--tick', '5')
    assert opened['runId'] is None and opened['state']['gate'] == 'open', opened
    assert [e['event']['kind'] for e in opened['events']] == ['gate-opened', 'moved']
    reproduce(work, 'gate', 'locked-gate', '--delay', '1', '--expect-complete')

    # Build copies without any historical obj/, SDK, local props or host executables.
    rescue, endurance = work / 'Rescue', work / 'Endurance'
    for project, version in [(rescue, 1), (endurance, 2)]:
        shutil.copytree(FIXTURES / project.name, project, ignore=shutil.ignore_patterns('bin', 'obj', 'artifacts'))
        check = invoke('check', '--project', project)
        assert check['scenario'] == project.name and check['format'] == f'mantis.game/{version}', check

    reproduce(work, 'rescue', '--project', rescue, '--no-build', '--seed', '17', '--expect-complete')
    full = invoke('run', '--project', rescue, '--no-build', '--verify', '--expect-complete')
    assert full['verified'] and full['succeeded'] and full['tick'] == 210, full
    fresh = reproduce(work, 'commands', '--project', endurance, '--no-build', '--seed', '-7')
    archive = FIXTURES / 'segments'
    assert invoke('compare', archive, fresh)['equal']
    frame = invoke('inspect', archive, 'agent', '--tick', '1')
    assert frame['input']['pressed'] == ['fire', 'interact'] and frame['input']['released'] == ['interact']
    assert frame['input']['lookX'] == .00012 and frame['fields']['pulses'] == 1
    assert invoke('step', '--from', archive, '--tick', '1')['input'] == {}
    return rescue


def check_diagnostics(work):
    # Reject future headers even if the writer has replaced today's frame structure.
    future = work / 'future.json'
    future.write_text('{"format":"mantis.game/99"}', encoding='utf-8')
    formats = ['Unsupported trace format', 'mantis.game/99', 'mantis.game/1', 'mantis.game/2']
    invoke('inspect', future, 'agent', '--tick', '0', error=formats)
    unsupported = work / 'unsupported'
    unsupported.mkdir()
    manifest = unsupported / 'manifest.json'
    manifest.write_text('{"layout":"mantis.segments/5"}', encoding='utf-8')
    invoke('step', '--from', unsupported, '--tick', '0',
           error=['Unsupported archive layout', 'mantis.segments/5', 'mantis.segments/1'])
    data = json.loads((FIXTURES / 'segments/manifest.json').read_bytes())
    data['summary']['format'] = 'mantis.game/99'
    manifest.write_text(json.dumps(data), encoding='utf-8')
    invoke('step', '--from', unsupported, '--tick', '0', error=formats)
    data = json.loads((FIXTURES / 'rescue.trace.json').read_bytes())
    data['ticksPerSecond'] = 120
    future.write_text(json.dumps(data), encoding='utf-8')
    invoke('compare', FIXTURES / 'rescue.trace.json', future, error=['Unsupported trace tick rate', '120', '60'])


def check_mcp(project):
    # Import a prior run into a disposable workspace without rebuilding the game.
    old = FIXTURES / 'rescue.trace.json'
    rid = json.loads(old.read_bytes())['runId']
    runs = project / 'artifacts/agent/runs'
    runs.mkdir(parents=True)
    shutil.copyfile(old, runs / (rid + '.json'))
    current = '2025-11-25'
    for version in ('2024-11-05', '2025-03-26', '2025-06-18', current, '2099-01-01'):
        requests = [dict(id=1, method='initialize', params=dict(protocolVersion=version, capabilities={},
                         clientInfo=dict(name='compatibility-test', version='1')))]
        if version != '2099-01-01':
            requests.extend([dict(method='notifications/initialized'),
                             dict(id=2, method='tools/call', params=dict(name='inspect',
                                  arguments=dict(runId=rid, objectId='duck-1', tick=3)))])
        lines = ''.join(json.dumps(dict(jsonrpc='2.0', **request)) + '\n' for request in requests)
        replies = invoke('mcp', '--project', project, stdin=lines)
        negotiated = replies[0]['result']['protocolVersion']
        if version == '2099-01-01':
            assert negotiated == current and len(replies) == 1, replies
            continue
        assert negotiated == version and [r['id'] for r in replies] == [1, 2], replies
        result = replies[1]['result']
        info = json.loads(result['content'][0]['text'])
        assert not result['isError'] and info['runId'] == rid and info['fields']['rescued']
        if version in ('2024-11-05', '2025-03-26'):
            assert 'structuredContent' not in result
        else:
            assert result['structuredContent'] == info


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='Mantis compatibility ') as folder:
        directory = Path(folder)
        game = check_projects(directory)
        check_diagnostics(directory)
        check_mcp(game)
    print('DEV-10 passed. Historical games, traces, archive, unsupported versions and MCP negotiation verified.')
