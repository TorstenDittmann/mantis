"""Drive one menu, line editor and restart through real SDL and browser players."""
from datetime import datetime, timedelta, timezone
import functools
import hashlib
import http.server
import io
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import threading

from PIL import Image
from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
NAME = 'mPw Å🪶'


def project(directory, native=False):
    (directory / 'Assets').mkdir(parents=True)
    (directory / 'Assets/manifest.json').write_text('{}')
    shutil.copy(Path(__file__).with_name('playability-fixture.cs'), directory / 'Game.cs')
    source = (ROOT / 'templates/game/Game.csproj').read_text()
    if native:
        # Only the native fixture needs SDL to inject events into its own window.
        shutil.copy(Path(__file__).with_name('playability-native.cs'), directory / 'Window.cs')
        source = source.replace('</ItemGroup>', '''
            <ProjectReference Include="$(MantisRoot)/src/Mantis.Native/Mantis.Native.csproj" />
        </ItemGroup>''')
    (directory / 'Game.csproj').write_text(source)


def cli(folder, *args):
    return json.loads(subprocess.check_output(
        ['dotnet', CLI, *args], cwd=ROOT, timeout=360,
        env=dict(os.environ, MANTIS_ROOT=str(ROOT), XDG_RUNTIME_DIR=str(folder))))


def record(root):
    entries = [{'pressed': ['pause']}, {'moveY': -1}, {'pressed': ['jump']}]
    entries += [{'text': c} for c in 'mPw Å🍀\b🪶\n']
    inputs = root / 'keys.json'
    inputs.write_text(json.dumps([dict(tick=i, input=entry) for i, entry in enumerate(entries, 1)]))
    path = root / 'trace.json'
    run = cli(root, 'run', '--no-build', '--project', root / 'webgame', '--replay', inputs,
              '--verify', '--until', str(len(entries)), '--save', path)
    assert run['verified'] and run['state']['watch']['name'] == NAME, run
    data = path.read_bytes()
    assert [f['input'] for f in json.loads(data)['frames'][1:]] == entries
    return path.rename(root / (hashlib.sha256(data).hexdigest() + '.json'))


def desktop(root, trace):
    native = root / 'native'
    shot = cli(root, 'capture', '--project', native, '--from', trace, '--out', root / 'frame.png')
    assert shot['state'] == json.loads(trace.read_bytes())['state']
    host = native / 'obj/mantis/desktop/bin/Release/net10.0/Desktop.dll'
    for mode, dpi in [('keyboard', 144), ('controller', 96)]:
        env = dict(os.environ, XDG_RUNTIME_DIR=str(root), XDG_DATA_HOME=str(root / 'data'),
                   MANTIS_WINDOW=mode, MANTIS_VIDEO_DRIVER='x11', MANTIS_AUDIO_DRIVER='dummy')
        # Keep the server alive between xrdb and the player's X connection.
        command = ['xvfb-run', '-a', '-s', '-screen 0 1280x1024x24 -noreset', 'sh', '-ec',
                   f'echo "Xft.dpi: {dpi}" | xrdb -merge; exec "$@"', 'run',
                   'dotnet', host, 'play', '--width', '640', '--height', '360', '--quality', 'cinematic']
        result = json.loads(subprocess.check_output(command, cwd=root, env=env, timeout=90))
        state = result['state']['watch']
        assert not state['paused'] and not state['editing'] and state['restarts'] == 1, result
        assert not result['followingReplay'] and not result['audio']['muted'], result
        if mode == 'keyboard':
            assert (result['width'], result['height']) == (360, 520) and state['name'] == NAME, result
        else:
            assert not state['firing'] and state['releases'] == 1, state
        print(f'SDL {mode} passed', flush=True)


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def web(url, frame):
    with sync_playwright() as pw:
        browser = pw.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                     args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 740, 'height': 600}, device_scale_factor=2)
        page.set_default_timeout(90000)
        errors = []
        page.on('pageerror', lambda error: errors.append(str(error)))
        start = datetime(2026, 1, 1, tzinfo=timezone.utc)
        page.clock.install(time=start)
        page.goto(url)
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        page.clock.pause_at(start + timedelta(hours=1))
        page.evaluate("""async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            window.snapshot = () => JSON.parse(Mantis.Web.Program.Snapshot())
            window.pads = []
            Object.defineProperty(navigator, 'getGamepads', {value: () => window.pads})
        }""")
        assert page.evaluate('snapshot()') == frame
        page.locator('#seek').fill('0')
        page.locator('#switch').click()

        def advance(ms=34):
            page.clock.fast_forward(ms)
            return page.evaluate('snapshot().state.watch')

        def key(code):
            page.keyboard.press(code)
            return advance()

        def pad(button=None, y=0):
            page.evaluate("""([button,y]) => {
                const buttons = Array.from({length:16}, (_,i) => ({value: Number(i === button)}))
                window.pads = [{connected:true, mapping:'standard', axes:[0,y,0,0], buttons}]
            }""", [button, y])
            return advance()

        advance()
        paused = key('Pause')
        assert paused['paused']
        page.keyboard.down('ArrowDown')
        assert advance(100)['focus'] == 2
        page.keyboard.up('ArrowDown')
        assert key('Space')['editing']
        assert page.evaluate("document.activeElement.id === 'text-entry'")
        page.keyboard.type('mPw ')
        page.keyboard.insert_text('Å🍀')
        page.keyboard.press('Backspace')
        page.keyboard.insert_text('🪶')
        page.keyboard.press('Enter')
        assert advance(250) == dict(frame['state']['watch'], elapsed=paused['elapsed'])
        assert page.locator('#mute').get_attribute('aria-pressed') == 'false'
        page.keyboard.down('ArrowUp')
        assert advance()['focus'] == 0
        page.keyboard.up('ArrowUp')
        assert not key('Space')['paused']
        assert advance()['elapsed'] > paused['elapsed']
        key('p')
        tick = page.evaluate('snapshot().tick')
        advance(100)
        assert page.evaluate('snapshot().tick') == tick
        key('p')
        assert not key('Backspace')['name']
        advance()

        # The following menu and device removal need no keyboard or pointer.
        assert pad(9)['paused']
        assert pad(y=1)['focus'] == 2
        pad()
        assert pad(y=1)['focus'] == 3
        assert pad(0)['restarts'] == 1
        assert pad(7)['firing']
        page.evaluate('window.pads = []')
        released = advance(100)
        assert not released['firing'] and released['releases'] == 1, released

        for width, height in [(360, 720), (760, 530)]:
            page.set_viewport_size(dict(width=width, height=height))
            canvas = page.locator('canvas')
            for _ in range(10):
                advance()
                if canvas.evaluate('c => c.width === 2*c.clientWidth && c.height === 2*c.clientHeight'):
                    break
            else:
                raise AssertionError('Canvas resolution did not follow a high-density resize')
            image = Image.open(io.BytesIO(canvas.screenshot())).convert('RGB')
            w, h = image.size
            marker = lambda pixel: pixel[0] < 100 and pixel[1] > 210 and pixel[2] > 160
            across = sum(marker(image.getpixel((x, h//2))) for x in range(w))
            down = sum(marker(image.getpixel((w//2, y))) for y in range(h))
            assert across > 25 and abs(across - down) <= 2, (w, h, across, down)
        assert not errors, errors
        browser.close()
        print('WebGL input, menus, controller loss and 2x resize passed')


def browser_test(root, trace):
    frame = json.loads(trace.read_bytes())['frames'][-1]
    handler = functools.partial(QuietHandler, directory=str(root))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            web(f'http://127.0.0.1:{server.server_port}/testsite/?tick={frame["tick"]}&trace=../{trace.name}', frame)
        finally:
            server.shutdown()


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis-playability-') as directory:
        root = Path(directory)
        project(root / 'webgame')
        project(root / 'native', native=True)
        cli(root, 'export', 'web', '--project', root / 'webgame', '--out', root / 'testsite')
        trace = record(root)
        desktop(root, trace)
        browser_test(root, trace)
