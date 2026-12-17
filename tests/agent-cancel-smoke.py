"""DEV-08. Cancel a real Linux build, then race two MCP clients on the same game."""
from contextlib import contextmanager, suppress
import json
import os
from pathlib import Path
import select
import signal
import subprocess
import sys
import tempfile
import threading
import time


ROOT = Path(__file__).resolve().parents[1]
CLI = ['dotnet', ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll']
ENV = {k: v for k, v in os.environ.items() if k not in ('DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_ROOT')}
ENV.update(PROBE_PYTHON=sys.executable, PROBE_SCRIPT=str(Path(__file__).resolve()))


def build_probe():
    """Invoked by MSBuild in the temporary game's directory."""
    if Path('slow').exists():
        child = subprocess.Popen([sys.executable, '-c', 'import time; time.sleep(90)'])
        marker = Path('starting.json')
        marker.write_text(json.dumps([os.getpid(), child.pid]))
        marker.rename('started.json')
        child.wait()
        raise SystemExit('Slow build was never cancelled')

    # Exclusive creation detects overlapping builds independently of their exit codes.
    lock = Path('active')
    lock.mkdir()
    try:
        Path(os.environ['PROBE_AGENT'] + '.entered').touch()
        time.sleep(2)
    finally:
        lock.rmdir()


def send(server, number, method, **params):
    packet = dict(jsonrpc='2.0', method=method, params=params)
    if number is not None:
        packet['id'] = number
    print(json.dumps(packet), file=server.stdin, flush=True)


def receive(server, number, timeout=180):
    assert select.select([server.stdout], [], [], timeout)[0], f'No reply to request {number}'
    line = server.stdout.readline()
    assert line, f'MCP closed during request {number}'
    reply = json.loads(line)
    assert reply['jsonrpc'] == '2.0' and reply['id'] == number and 'result' in reply, reply
    return reply['result']


def stop_group(pid):
    with suppress(ProcessLookupError):
        os.killpg(pid, signal.SIGKILL)


@contextmanager
def agent(project, name):
    with subprocess.Popen([*CLI, 'mcp', '--project', project], cwd=project.parent,
                          env=dict(ENV, PROBE_AGENT=name), start_new_session=True,
                          stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True) as server:
        watchdog = threading.Timer(300, stop_group, [server.pid])
        watchdog.start()
        try:
            send(server, 1, 'initialize', protocolVersion='2025-06-18', capabilities={},
                 clientInfo=dict(name=name, version='1'))
            receive(server, 1)
            send(server, None, 'notifications/initialized')
            yield server
            server.stdin.close()
            assert server.wait(timeout=20) == 0
            assert not server.stdout.read(), 'Unexpected late MCP response'
        finally:
            watchdog.cancel()
            stop_group(server.pid)


def live_children(server):
    # Include descendants reparented to init. A killed process can remain a zombie until reaped.
    children = set()
    for entry in Path('/proc').glob('[0-9]*/stat'):
        pid = int(entry.parent.name)
        with suppress(FileNotFoundError, ProcessLookupError, PermissionError):
            fields = entry.read_bytes().rsplit(b')', 1)[1].split()
            if int(fields[2]) == server.pid and pid != server.pid and fields[0] not in (b'Z', b'X'):
                children.add(pid)
    return children


def run(server, number, seed):
    send(server, number, 'tools/call', name='run', arguments=dict(seed=seed, verify=True, expectComplete=True))


def recorded(server, number, seed, runs):
    result = receive(server, number)
    assert not result['isError'], result
    summary = result['structuredContent']
    assert summary['verified'] and summary['completed'] and summary['succeeded'], summary
    assert summary['seed'] == seed and summary['tick'] == 210, summary
    path = runs / (summary['runId'] + '.json')
    trace = json.loads(path.read_bytes())
    frames = trace.pop('frames')
    assert trace == summary and len(frames) == 211, summary
    for tick, frame in enumerate(frames):
        assert frame['tick'] == tick and frame['state']['probe']['seed'] == seed, frame
    return path


def exercise(project, first, second):
    runs = project / 'artifacts/agent/runs'
    run(first, 2, 17)
    initial = recorded(first, 2, 17, runs)
    baseline = initial.read_bytes()

    csproj = project / 'Game.csproj'
    target = '''<Target Name="ProbeBuild" BeforeTargets="CoreCompile">
    <Exec WorkingDirectory="$(MSBuildProjectDirectory)"
          Command="&quot;$(PROBE_PYTHON)&quot; &quot;$(PROBE_SCRIPT)&quot; --build-probe" />
  </Target>
</Project>'''
    csproj.write_text(csproj.read_text().replace('</Project>', target))
    slow = project / 'slow'
    slow.touch()
    run(first, 3, 23)
    marker = project / 'started.json'
    deadline = time.monotonic() + 120
    while not marker.exists():
        assert time.monotonic() < deadline, 'MSBuild probe did not start'
        if select.select([first.stdout], [], [], .05)[0]:
            raise AssertionError(f'Unexpected reply before cancellation: {first.stdout.readline()}')
    pids = set(json.loads(marker.read_text()))
    assert len(pids) == 2 and pids <= live_children(first), pids

    send(first, None, 'notifications/cancelled', requestId=3, reason='Test build cancellation')
    send(first, 4, 'ping')
    assert receive(first, 4, timeout=20) == {}
    deadline = time.monotonic() + 10
    while remaining := live_children(first):
        assert time.monotonic() < deadline, f'Build processes survived cancellation: {remaining}'
        time.sleep(.05)
    assert set(runs.iterdir()) == {initial} and initial.read_bytes() == baseline

    # Both requests are outstanding before either response is consumed.
    slow.unlink()
    run(first, 5, 31)
    run(second, 2, 47)
    a = recorded(first, 5, 31, runs)
    b = recorded(second, 2, 47, runs)
    assert (project / 'first.entered').is_file() and (project / 'second.entered').is_file()
    assert len({initial, a, b}) == 3 and set(runs.iterdir()) == {initial, a, b}
    assert initial.read_bytes() == baseline


def main():
    with tempfile.TemporaryDirectory(prefix='Mantis cancel ') as folder:
        (Path(folder) / 'global.json').write_bytes((ROOT / 'global.json').read_bytes())
        project = Path(folder) / 'Duck Patrol'
        subprocess.run([*CLI, 'new', project], cwd=folder, env=ENV, check=True,
                       stdout=subprocess.DEVNULL, timeout=60)
        # Distinguish the seeds in every frame, even when the template's gameplay is identical.
        source = project / 'Game.cs'
        text = source.read_text()
        assert text.count('return state;') == 1
        source.write_text(text.replace('return state;',
                          'state["probe"] = new JsonObject { ["seed"] = Seed }; return state;'))
        with agent(project, 'first') as first, agent(project, 'second') as second:
            exercise(project, first, second)
    print('DEV-08 passed. Cancelled the build tree, preserved the baseline and verified both raced traces.')


if __name__ == '__main__':
    if not __debug__ or not sys.platform.startswith('linux'):
        raise SystemExit('Run on Linux with Python assertions enabled.')
    if sys.argv[1:] == ['--build-probe']:
        build_probe()
    else:
        main()
