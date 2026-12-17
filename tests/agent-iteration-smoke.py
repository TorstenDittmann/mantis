"""DEV-07. Break and repair a temporary game over a single headless MCP connection."""
import itertools
import json
import os
from pathlib import Path
import signal
import subprocess
import tempfile
import threading


ROOT = Path(__file__).resolve().parents[1]
CLI = ['dotnet', ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll']
ENV = {k: v for k, v in os.environ.items() if k not in ('DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_ROOT')}


def stop_server(server):
    # A stuck build can leave a descendant holding stdout open.
    if server.poll() is None:
        if os.name == 'posix':
            try:
                os.killpg(server.pid, signal.SIGKILL)
            except ProcessLookupError:
                pass
        else:
            server.kill()


def exercise(server, project):
    ids = itertools.count(1)

    def request(method, params, *, notify=False):
        packet = dict(jsonrpc='2.0', method=method, params=params)
        if not notify:
            packet['id'] = next(ids)
        print(json.dumps(packet), file=server.stdin, flush=True)
        if notify:
            return
        line = server.stdout.readline()
        assert line, f'MCP closed during {method}'
        reply = json.loads(line)
        assert reply['jsonrpc'] == '2.0' and reply['id'] == packet['id'] and 'result' in reply, reply
        return reply['result']

    def call(name, *, broken=False, **args):
        result = request('tools/call', dict(name=name, arguments=args))
        assert result['isError'] is broken, result
        item = result['content'][0]
        assert item['type'] == 'text', result
        if broken:
            return item['text']
        assert result['structuredContent'] == json.loads(item['text']), result
        return result['structuredContent']

    def inspect(run):
        return call('inspect', runId=run['runId'], objectId='duck-1', tick=15)

    request('initialize', dict(protocolVersion='2025-06-18', capabilities={},
                               clientInfo=dict(name='mantis-iteration-smoke', version='1')))
    request('notifications/initialized', {}, notify=True)

    source = project / 'Game.cs'
    original = source.read_text(encoding='utf-8')
    target = 'RescueRange = 1'
    assert original.count(target) == 1
    options = dict(seed=17, verify=True, expectComplete=True)
    before = call('run', **options)
    assert before['verified'] and before['completed'] and before['succeeded'] and before['tick'] == 210, before
    assert before['seed'] == 17, before
    runs = project / 'artifacts/agent/runs'
    path = runs / (before['runId'] + '.json')
    saved = path.read_bytes()
    first = inspect(before)
    assert first['fields']['rescued'] is False, first

    # Derive the exact one-based compiler location from the generated source.
    missing = 'MissingRescueRange'
    broken = original.replace(target, 'RescueRange = ' + missing)
    offset = broken.index(missing)
    line = broken.count('\n', 0, offset) + 1
    column = offset - broken.rfind('\n', 0, offset)
    source.write_text(broken, encoding='utf-8')
    message = call('run', broken=True, **options)
    location = f'Game.cs({line},{column})'
    assert any(location in row and 'CS0103' in row and missing in row
               for row in message.splitlines()), message

    # A failed build must not publish a trace, leave a partial file or make history unavailable.
    assert set(runs.iterdir()) == {path}, list(runs.iterdir())
    assert path.read_bytes() == saved and inspect(before) == first

    source.write_text(original.replace(target, 'RescueRange = 2'), encoding='utf-8')
    after = call('run', **options)
    assert after['verified'] and after['completed'] and after['succeeded'] and after['seed'] == 17, after
    assert after['runId'] != before['runId'] and after['build'] != before['build'], after
    assert set(runs.iterdir()) == {path, runs / (after['runId'] + '.json')}, list(runs.iterdir())
    change = call('compare', before=before['runId'], after=after['runId'])
    assert change['equal'] is False and change['difference'] == {
        'tick': 15, 'objectId': 'goal', 'field': 'rescued', 'expected': 0, 'actual': 1
    }, change
    assert inspect(after)['fields']['rescued'] is True
    assert inspect(before) == first and path.read_bytes() == saved
    print(f'DEV-07 passed. Reported CS0103 at {location}, preserved the baseline and verified the rescue at tick 15.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='Mantis agent iteration ') as folder:
        (Path(folder) / 'global.json').write_bytes((ROOT / 'global.json').read_bytes())
        project = Path(folder) / 'Duck Patrol'
        created = subprocess.run([*CLI, 'new', project], cwd=folder, env=ENV, capture_output=True,
                                 text=True, timeout=60)
        assert created.returncode == 0 and json.loads(created.stdout)['title'] == project.name, created
        with subprocess.Popen([*CLI, 'mcp', '--project', project], cwd=folder, env=ENV,
                              stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True,
                              start_new_session=os.name == 'posix') as process:
            watchdog = threading.Timer(300, stop_server, [process])
            watchdog.start()
            try:
                exercise(process, project)
                process.stdin.close()
                assert process.wait(timeout=30) == 0
            finally:
                watchdog.cancel()
                stop_server(process)
