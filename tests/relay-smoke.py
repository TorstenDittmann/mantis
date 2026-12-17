"""Run a localhost-only two-player game, replace one process and replay its accepted inputs."""
import base64
import hashlib
import json
from pathlib import Path
import queue
import struct
import subprocess
import tempfile
import threading
import uuid

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / 'samples/Relay'
RELAY = ['dotnet', PROJECT / 'bin/Release/net10.0/Relay.dll']


def reference(path):
    """Independently check every accepted input and calculate the final state from integer rules."""
    header, *lines = path.read_text(encoding='utf-8').splitlines()
    assert json.loads(header) == {'format': 'relay/1'} and len(lines) == 180
    position = speed = 0
    work = [0, 0]
    for tick, line in enumerate(lines, 1):
        row = json.loads(line)
        assert row['tick'] == tick
        force = []
        for slot, name in enumerate(('west', 'east')):
            value = (tick // 5 + slot) % 3
            pulse = tick % (7 + slot) == 0
            if slot == 1 and 48 < tick <= 60:
                value, pulse = 0, False
            expected = {'moveY': value / 2} if value else {}
            if pulse:
                expected['pressed'] = ['use']
            assert row[name] == expected, (tick, name, row[name], expected)
            force.append(value + 5 * pulse)
            work[slot] += force[slot]
        speed = max(-9, min(9, speed + force[1] - force[0]))
        if tick % 4 == 0:
            speed -= (speed > 0) - (speed < 0)
        position = max(-64, min(64, position + speed))
        if abs(position) == 64:
            speed = 0
    return hashlib.sha256(struct.pack('<5i', tick, position, speed, *work)).hexdigest()


def play(path):
    processes = []

    def start(*args):
        process = subprocess.Popen([*RELAY, *args], stdout=subprocess.PIPE, text=True)
        processes.append(process)
        return process

    def read(process):
        # On Windows a subprocess stdout pipe cannot be passed to select().
        output = queue.Queue()
        threading.Thread(target=lambda: output.put(process.stdout.readline()), daemon=True).start()
        line = output.get(timeout=60)
        assert line, f'Relay pid {process.pid} closed stdout unexpectedly'
        return json.loads(line)

    def finish(process):
        result = read(process)
        assert process.wait(timeout=10) == 0, result
        return result

    try:
        host = start('authority', path)
        ready = read(host)
        assert ready['pid'] == host.pid
        port = str(ready['port'])
        west = start('client', port, '0')
        first = start('client', port, '1')
        old = finish(first)  # It must have really exited before another client may take the slot.
        assert old['pid'] == first.pid and old['joined'] == 0 and old['tick'] == 48
        delayed = base64.b64decode(old['inFlight'], validate=True)
        assert len(delayed) == 72 and struct.unpack_from('<i', delayed, 12)[0] == 61
        assert delayed[16:32] == uuid.UUID(old['connection']).bytes
        replacement = start('client', port, '1', old['inFlight'])
        left, right, server = finish(west), finish(replacement), finish(host)
        assert left['pid'] == west.pid and right['pid'] == replacement.pid
        assert left['joined'] == 0 and right['joined'] == 60
        assert right['connection'] != old['connection']
        assert all(c['corrections'] > 0 for c in (old, left, right))
        assert server['idleTicks'] == 12 and server['stale'] == 'WrongPeer', server
        replay = finish(start('replay', path))
        digest = reference(path)
        for result in (left, right, server, replay):
            assert result['tick'] == 180 and result['hash'] == digest, result
        # Replay must consume the log itself, even if the scripted client would send a different command.
        rows = path.read_text(encoding='utf-8').splitlines()
        first_tick = json.loads(rows[1])
        first_tick['west'] = {'pressed': ['use']}
        rows[1] = json.dumps(first_tick)
        changed = path.with_name('changed.jsonl')
        changed.write_text('\n'.join(rows) + '\n', encoding='utf-8')
        assert finish(start('replay', changed))['hash'] != digest
        print(f'Relay passed. 180 ticks, 12 disconnected, stale packet rejected. SHA-256 {digest}')
    finally:
        for process in processes:
            if process.poll() is None:
                process.kill()
            process.wait(timeout=10)
            process.stdout.close()


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    subprocess.run(['dotnet', 'build', PROJECT, '-c', 'Release', '-m:1', '--nologo'], check=True, timeout=300)
    with tempfile.TemporaryDirectory(prefix='Mantis Relay ') as temp:
        play(Path(temp) / 'accepted.jsonl')
