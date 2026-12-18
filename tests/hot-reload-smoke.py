"""Edit a texture, model, material and surface shader while `mantis play --watch` runs on SDL.

Starts a private Xvfb unless DISPLAY is set. Needs software or hardware Vulkan, glslangValidator,
spirv-cross, xdotool and Pillow. Each edit must reload at the running tick with the recorded
selection, a shader error must name its source line and keep the last good frame on screen,
and the final reload must match a fresh capture of the rebuilt project at the same tick.
"""
import argparse
import json
import os
from pathlib import Path
import queue
import shutil
import struct
import subprocess
import sys
import tempfile
import threading
import time
import zlib

from PIL import Image, ImageChops

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
DOTNET = shutil.which('dotnet')
SIZE = ['--width', '640', '--height', '360']
TITLE = 'Hot Reload Fixture'
GLOW = '// Pedestal glow.\nvoid surface(inout Surface s, SurfaceInput i) {\n    s.baseColor = %s;\n    s.emissive += %s * .4;\n}\n'


def png(width, height, color):
    raw = b''.join(b'\0' + b''.join(bytes(color(x, y)) for x in range(width)) for y in range(height))

    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)
    header = struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0)
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', header) + chunk(b'IDAT', zlib.compress(raw)) + chunk(b'IEND', b'')


def checker(a, b):
    return png(16, 16, lambda x, y: a if (x // 4 + y // 4) % 2 else b)


def crate(height):
    corners = [(-.5, -.5, -.5), (.5, -.5, -.5), (.5, height, -.5), (-.5, height, -.5),
               (-.5, -.5, .5), (.5, -.5, .5), (.5, height, .5), (-.5, height, .5)]
    faces = [((4, 5, 6, 7), (0, 0, 1)), ((1, 0, 3, 2), (0, 0, -1)), ((5, 1, 2, 6), (1, 0, 0)),
             ((0, 4, 7, 3), (-1, 0, 0)), ((7, 6, 2, 3), (0, 1, 0)), ((0, 1, 5, 4), (0, -1, 0))]
    lines = [f'v {x} {y} {z}' for x, y, z in corners] + [f'vn {x} {y} {z}' for _, (x, y, z) in faces]
    lines += ['f ' + ' '.join(f'{i + 1}//{n + 1}' for i in face) for n, (face, _) in enumerate(faces)]
    return '\n'.join(lines) + '\n'


def recipe(paint):
    return json.dumps({
        'sprites': {'tile': 'tile.png'}, 'meshes': {'crate': 'crate.obj'}, 'materials': {'paint': paint},
        'surfaces': {'glow': {'source': 'glow.glsl', 'parameters': {'tint': [.2, .6, .9]}}},
        'license': 'Original test fixture'})


def mantis(*args, env, check=True, timeout=600):
    result = subprocess.run([DOTNET, str(CLI), *args], capture_output=True, text=True, env=env, timeout=timeout)
    if check and result.returncode != 0:
        raise AssertionError((args, result.stdout, result.stderr))
    return result


def windows(name):
    result = subprocess.run(['xdotool', 'search', '--name', name], capture_output=True, text=True)
    return result.stdout.split()


class Player:
    """The watched game, with its JSON lines collected as they arrive."""

    def __init__(self, project, trace, captures, env):
        self.lines = queue.Queue()
        self.errors = []
        self.process = subprocess.Popen(
            [DOTNET, str(CLI), 'play', '--project', str(project), '--watch', '--from', str(trace),
             '--reload-captures', str(captures), *SIZE],
            stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, env=env)
        threading.Thread(target=self._read, args=(self.process.stdout, self.lines.put), daemon=True).start()
        threading.Thread(target=self._read, args=(self.process.stderr, self.errors.append), daemon=True).start()

    @staticmethod
    def _read(stream, sink):
        for line in stream:
            sink(line.rstrip('\n'))

    def event(self, revision, timeout=90):
        deadline = time.monotonic() + timeout
        while time.monotonic() < deadline:
            if self.process.poll() is not None and self.lines.empty():
                raise AssertionError(f'Player exited with {self.process.returncode}: {self.errors}')
            try:
                line = self.lines.get(timeout=.5)
            except queue.Empty:
                continue
            data = json.loads(line)
            if data.get('revision') == revision:
                return data
            raise AssertionError(f'Unexpected line before revision {revision}: {line}')
        raise AssertionError(f'No reload event {revision} within {timeout}s. {self.errors}')


def changed(a, b):
    with Image.open(a) as left, Image.open(b) as right:
        return ImageChops.difference(left.convert('RGB'), right.convert('RGB')).getbbox() is not None


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep the project, captures and log here.')
    args = parser.parse_args()
    if not os.environ.get('DISPLAY'):
        # Use a private X server, as the other live-play checks do.
        command = ['xvfb-run', '-a', '-s', '-screen 0 1280x800x24', sys.executable, '-B', __file__, *sys.argv[1:]]
        raise SystemExit(subprocess.run(command).returncode)
    for tool in ('glslangValidator', 'spirv-cross', 'xdotool'):
        if not shutil.which(tool):
            raise SystemExit(f'{tool} is required.')
    env = dict(os.environ, MANTIS_ROOT=str(ROOT), DOTNET_NOLOGO='1', SDL_AUDIO_DRIVER='dummy')
    temp = None
    if args.out:
        shutil.rmtree(args.out, ignore_errors=True)
        work = args.out
    else:
        temp = tempfile.TemporaryDirectory(prefix='mantis-hot-reload-')
        work = Path(temp.name)
    try:
        run(work, env)
    finally:
        if temp:
            temp.cleanup()


def run(work, env):
    project, captures, trace = work / 'project', work / 'captures', work / 'trace.json'
    (project / 'Art').mkdir(parents=True)
    (project / 'Assets').mkdir()
    shutil.copy(ROOT / 'tests/hot-reload-fixture.cs', project / 'Game.cs')
    shutil.copy(ROOT / 'templates/game/Game.csproj', project / 'Game.csproj')
    (project / 'Assets/manifest.json').write_text('{}\n')
    art = project / 'Art'
    (art / 'tile.png').write_bytes(checker((240, 200, 40, 255), (30, 90, 220, 255)))
    (art / 'crate.obj').write_text(crate(.5))
    (art / 'glow.glsl').write_text(GLOW % ('tint.rgb', 'tint.rgb'))
    (art / 'prepare.json').write_text(recipe('#c04020'))
    mantis('prepare', '--project', str(project), env=env)
    mantis('run', '--project', str(project), '--save', str(trace), env=env)

    player = Player(project, trace, captures, env)
    deadline = time.monotonic() + 300
    while not windows(TITLE):
        if player.process.poll() is not None or time.monotonic() > deadline:
            raise AssertionError(f'No game window. {player.errors}')
        time.sleep(.5)
    time.sleep(3)  # Let the recording pass its last selection change at tick 130.

    edits = [
        ('texture', lambda: (art / 'tile.png').write_bytes(checker((20, 200, 60, 255), (220, 30, 160, 255)))),
        ('model', lambda: (art / 'crate.obj').write_text(crate(1.2))),
        ('material', lambda: (art / 'prepare.json').write_text(recipe('#2050e0'))),
        ('shader', lambda: (art / 'glow.glsl').write_text(GLOW % ('tint.bgr', 'tint.bgr'))),
    ]
    results, previous, revision = [], None, 0
    for kind, edit in edits:
        edit()
        revision += 1
        event = player.event(revision)
        assert event['event'] == 'reloaded', (kind, event)
        assert event['tick'] > 130, event  # After every recorded selection change.
        assert event['state'] == {'selection': {'index': 1, 'marked': [False, True, True]}}, event
        if previous:
            assert changed(previous, event['capture']), f'{kind} reload drew the same frame'
        previous = event['capture']
        results.append({'kind': kind, **event})
        time.sleep(.6)

    # A syntax error on line 3 is reported where glslang finds it and keeps the last good frame.
    (art / 'glow.glsl').write_text(GLOW.replace('baseColor = %s;', 'baseColor = %s') % ('tint.rgb', 'tint.rgb'))
    revision += 1
    broken = player.event(revision)
    assert broken['event'] == 'rejected', broken
    assert 'Art/glow.glsl:4:' in broken['error'] and 'syntax error' in broken['error'], broken
    assert not changed(previous, broken['capture']), 'A failed reload changed the frame'
    assert windows('reload failed'), 'The window title does not report the failure'
    assert any('Art/glow.glsl:4:' in line for line in player.errors), player.errors
    results.append({'kind': 'shader error', **broken})
    time.sleep(.6)

    (art / 'glow.glsl').write_text(GLOW % ('vec3(.9, .5, .1)', 'vec3(.9, .5, .1)'))
    revision += 1
    repaired = player.event(revision)
    assert repaired['event'] == 'reloaded', repaired
    assert changed(previous, repaired['capture'])
    deadline = time.monotonic() + 5
    while windows('reload failed') and time.monotonic() < deadline:
        time.sleep(.2)
    assert not windows('reload failed'), 'The window still reports a failure after the repair'
    results.append({'kind': 'repair', **repaired})

    # Quit normally. The receipt follows the reload lines.
    window = windows(TITLE)[0]
    subprocess.run(['xdotool', 'windowfocus', '--sync', window], check=False)
    subprocess.run(['xdotool', 'key', '--window', window, 'Escape'], check=True)
    try:
        player.process.wait(timeout=30)
    except subprocess.TimeoutExpired:
        player.process.kill()
        raise AssertionError('The player did not quit on Escape.')
    assert player.process.returncode == 0, player.errors
    receipt = json.loads(player.lines.get(timeout=5))
    assert receipt['scenario'] == TITLE and receipt['tick'] >= repaired['tick'], receipt

    # The reloaded frame equals a fresh build and capture of the edited project at the same tick.
    tick = repaired['tick']
    reference = work / 'reference.png'
    mantis('capture', '--project', str(project), '--from', str(trace), '--tick', str(tick), '--out', str(reference),
           *SIZE, env=env)
    assert not changed(reference, repaired['capture']), 'The reloaded frame differs from a fresh capture'
    state = json.loads(mantis('run', '--project', str(project), '--until', str(tick), '--json', '--no-build',
                              env=env).stdout)['state']
    assert state == repaired['state'], (state, repaired['state'])
    report = {'reloads': results, 'reference': str(reference), 'receiptTick': receipt['tick']}
    (work / 'hot-reload.json').write_text(json.dumps(report, indent=2) + '\n')
    for item in results:
        print(f"{item['kind']:>12}: {item['event']} at tick {item['tick']}"
              + (f" by {item['method']} in {item['elapsedMs']} ms" if 'method' in item else f" ({item['error'][:60]}...)"))
    print('hot reload smoke passed')


if __name__ == '__main__':
    main()
