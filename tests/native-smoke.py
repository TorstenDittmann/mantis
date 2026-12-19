"""Exercise SDL_GPU with Lavapipe, first without a display and then in private Xvfb."""
import json
import os
from pathlib import Path
import subprocess as sp
import sys
import tempfile
import time
from PIL import Image, ImageChops


ROOT = Path(__file__).resolve().parents[1]
CLI = ['dotnet', ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll']
HOST = ['dotnet', ROOT / 'src/Mantis.Desktop/bin/Release/net11.0/Mantis.Desktop.dll', '--request']
SIZE = (512, 288)


def request(**args):
    return json.dumps(dict(Width=SIZE[0], Height=SIZE[1], **args))


def host(env=None, **args):
    result = json.loads(sp.check_output(HOST, text=True, input=request(**args), timeout=45,
                                        env=dict(os.environ, **(env or {}))))
    driver = result['driver'].lower()
    assert 'vulkan' in driver and ('llvmpipe' in driver or 'lavapipe' in driver), driver
    return result


def pixels(path):
    with Image.open(path) as image:
        assert image.format == 'PNG' and image.size == SIZE, path
        return image.convert('RGB')


def changed(before, after, box=None):
    diff = ImageChops.difference(before, after)
    return sum(diff.crop(box).convert('L').histogram()[24:])


def native_state(state):
    return dict(X=state['x'], Y=state['y'], OpensAt=state['opensAt'], Completed=state['completed'],
                Key=['on-floor', 'held', 'consumed'].index(state['key']),
                Gate=['locked', 'opening', 'open'].index(state['gate']))


def gate(directory):
    trace = directory / 'trace.json'
    trace.write_bytes(sp.check_output(CLI + ['run', '--trace', '--verify', '--expect-complete'], timeout=30))
    run = json.loads(trace.read_bytes())
    frames = run['frames']
    assert run['verified'] and run['state']['completed']
    assert [frame['tick'] for frame in frames] == list(range(226))
    # Capture each input and the initial scene through the desktop protocol.
    ticks = [0] + [f['tick'] for f in frames if f['input'] != 'none']
    shots = {}
    for view in ('2d', '3d'):
        images = shots[view] = {}
        for tick in ticks:
            path = directory / f'{view}-{tick}.png'
            expected = native_state(frames[tick]['state'])
            result = host(Mode='capture', View=view, Tick=tick, Png=str(path), Expected=expected)
            assert result['tick'] == tick and result['state'] == expected and result['view'] == view, result
            if view == '3d' and tick == 165:
                reference = result
            images[tick] = pixels(path)
        # The player has returned to spawn after collecting the key. Compare the gate
        # once the player has stepped clear, so the character cannot mask its opening.
        assert changed(images[0], images[120], (180, 137, 233, 197)) > 80, f'{view} key'
        assert changed(images[120], images[195], (238, 98, 274, 165)) > 80, f'{view} gate'
    assert changed(shots['2d'][0], shots['3d'][0]) > 3000, 'identical cameras'

    # Replay a second time through the public CLI, checking pixels and provenance.
    path = directory / 'replay.png'
    receipt = json.loads(sp.check_output(CLI + [
        'capture', 'locked-gate', '--from', trace, '--out', path, '--tick', '165', '--view', '3d',
        '--width', str(SIZE[0]), '--height', str(SIZE[1])], timeout=120))
    assert receipt == json.loads(path.with_suffix('.png.json').read_bytes())
    for key in ('scenario', 'build', 'runId', 'delay'):
        assert receipt[key] == run[key], key
    for key in ('driver', 'rendererBuild', 'width', 'height', 'view'):
        assert receipt[key] == reference[key], key
    assert receipt['path'] == str(path) and receipt['tick'] == 165 and receipt['state'] == frames[165]['state']
    assert ImageChops.difference(pixels(path), shots['3d'][165]).getbbox() is None, 'repeat capture'
    print(f"Passed gate replay and capture on {receipt['driver']}", flush=True)


def breach():
    # Without instance block culling every visible chunk is one draw, plus one static gatehouse batch.
    whole = host(env=dict(MANTIS_CULL_INSTANCES='0'), Mode='benchmark', Scene='breach', Scale=2, Frames=6)
    assert whole['measurements']['drawCalls'] == whole['breach']['visibleChunks'] + 1, whole
    result = host(Mode='benchmark', Scene='breach', Scale=2, Frames=6)
    scene, stats = result['breach'], result['measurements']
    assert scene == whole['breach'], (scene, whole['breach'])
    assert scene['canCross'] and scene['rebuiltChunks'] == 1, scene
    assert 0 < scene['visibleChunks'] < scene['totalChunks'], scene
    # Block culling can skip a chunk's hidden blocks or split its visible ones into several draws.
    assert 0 < stats['drawCalls'] <= scene['visibleChunks'] + 1 + scene['visibleInstances'] // 64, stats
    assert 0 < scene['visibleInstances'] < scene['totalInstances'], scene
    assert 0 < stats['totalUploadBytes'] == stats['breachUploadBytes'] == scene['changedBytes'], stats
    assert stats['frames'] == 6 and stats['framesPerSecond'] > 0 and stats['breachMs'] > 0, stats
    assert 0 < stats['p95Ms'] <= stats['p99Ms'] <= stats['worstMs'], stats
    print('Passed breach culling and single chunk upload', flush=True)


def keyboard():
    with sp.Popen(HOST, stdin=sp.PIPE, stdout=sp.PIPE, text=True) as proc:
        try:
            proc.stdin.write(request(Mode='play', View='2d'))
            proc.stdin.close()
            window = sp.check_output(['xdotool', 'search', '--sync', '--onlyvisible', '--all',
                                      '--pid', str(proc.pid), '--name', '^Mantis$'], text=True, timeout=25).strip()
            keys = ['xdotool', 'key', '--window', window, '--delay', '65']
            # Repeated steps cover the 15-tick opening delay even when several keys
            # arrive during the same slow software-rendered frame.
            sp.run(keys + ['Down', 'Up', 'Tab', 'space'] + ['Right'] * 18, check=True, timeout=10)
            time.sleep(0.6)
            # SDL destroys the window on key-down. A subsequent key-up can
            # reach X11 after destruction on fast runners and produce BadWindow.
            sp.run(['xdotool', 'keydown', '--window', window, 'Escape'], check=True, timeout=5)
            code = proc.wait(timeout=15)
            assert code == 0, code
            result = json.load(proc.stdout)
            state = result['state']
            assert result['view'] == '3d' and state['Completed'] and (state['X'], state['Y']) == (5, 2), result
            print('Passed live SDL keyboard playthrough and clean shutdown')
        finally:
            if proc.poll() is None:
                proc.kill()


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    if sys.argv[1:] == ['--keyboard']:
        keyboard()
    else:
        for name in ('DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_VIDEO_DRIVER'):
            os.environ.pop(name, None)
        if not os.environ.get('VK_DRIVER_FILES'):
            icd = next(Path('/usr/share/vulkan/icd.d').glob('lvp_icd*.json'), None)
            if not icd:
                raise SystemExit('Install mesa-vulkan-drivers or set VK_DRIVER_FILES to the Lavapipe ICD.')
            os.environ['VK_DRIVER_FILES'] = str(icd)
        with tempfile.TemporaryDirectory() as tmp:
            os.environ['XDG_RUNTIME_DIR'] = tmp
            gate(Path(tmp))
            breach()
            sp.run(['xvfb-run', '-a', sys.executable, __file__, '--keyboard'],
                   env=dict(os.environ, MANTIS_VIDEO_DRIVER='x11'), check=True, timeout=75)
