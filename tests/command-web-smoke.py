"""Compare Outpost's headless command trace to a real browser, then take control."""
from datetime import datetime, timedelta, timezone
import functools
import hashlib
import http.server
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import threading
from urllib.parse import urljoin

from playwright.sync_api import expect, sync_playwright

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def check_profile(browser, url, frames):
    page = browser.new_page(viewport={'width': 720, 'height': 480})
    page.set_default_timeout(90000)
    errors = []
    page.on('pageerror', lambda error: errors.append(str(error)))
    for preset, edge in (('review', 1024), ('standard', 2048), ('cinematic', 2048)):
        page.goto(url + '&profile=1&quality=' + preset)
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        page.locator('#step').click()
        page.wait_for_function("window.mantisProfile?.tick === 69 && mantisProfile.gpuStatus !== 'pending'")
        data, gpu_frame, samples, state = page.evaluate("""async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const gl = document.querySelector('canvas').getContext('webgl2')
            if (gl.getError() !== gl.NO_ERROR) throw Error('WebGL profiling error')
            return [mantisProfile, window.mantisGpuProfile?.frame, Math.max(1, gl.getParameter(gl.SAMPLES)),
                    JSON.parse(Mantis.Web.Program.Snapshot())]
        }""")
        assert state == frames[69], state
        assert preset == 'cinematic' or samples == 1
        assert data['quality'] == dict(preset=preset, shadowSize=edge, samples=samples), data
        assert data['driver'] and all(data[k] >= 0 for k in ('simulationMs', 'sceneMs', 'submissionMs')), data
        assert data['stages'] == ['shadow', 'opaque', 'hud'] and len(data['viewProjection']) == 16
        assert data['textures']['targetBytes'] == 4 * edge**2 and data['textures']['atlasBytes'] > 0
        assert data['geometryBytes'] > 0 and data['uploadedBytes'] >= 0
        active = [v for v in data['passes'].values() if v]
        assert sum(p['triangles'] for p in active) == data['triangles'] > 0
        assert sum(p['drawCalls'] for p in active) == data['drawCalls'] > 0
        status = data['gpuStatus']
        assert status in ('ready', 'unavailable', 'disjoint'), data
        for name in ('shadow', 'color', 'overlay'):
            timing = data['passes'][name]
            assert 0 <= timing['cpuMs'] <= data['submissionMs'], data
            if status == 'ready':
                assert timing['gpuMs'] >= 0 and gpu_frame == data['frame'], data
            else:
                assert timing['gpuMs'] is None, data
        print(f"Verified WebGL {preset} at tick 69, {samples} sample(s), GPU timer {status}.")
    assert not errors, errors
    page.close()


def inspect(page):
    page.evaluate("""async () => {
        const runtime = getDotnetRuntime(0)
        const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
        window.snapshot = () => JSON.parse(Mantis.Web.Program.Snapshot())
    }""")


def check_restricted_embed(browser, url, frames):
    # Embed the real export with no allow-pointer-lock token and deny controller access.
    # Keep the same origin for loading the runtime, the trace and the game's bindings.
    page = browser.new_page(viewport={'width': 800, 'height': 540})
    page.set_default_timeout(90000)
    errors = []
    page.on('pageerror', lambda error: errors.append(str(error)))
    start = datetime(2026, 1, 1, tzinfo=timezone.utc)
    page.clock.install(time=start)
    page.goto(urljoin(url, '/'))
    page.set_content(f"""<iframe width="640" height="400" sandbox="allow-scripts allow-same-origin"
                                 allow="gamepad 'none'" src="{url}&quality=review"></iframe>""")
    game = page.frames[-1]
    game.wait_for_selector('body[data-ready], #notice.error')
    assert not game.locator('#notice.error').count(), game.locator('#notice').inner_text()
    expect(game.locator('#check')).to_contain_text('Matches trace')
    page.clock.pause_at(start + timedelta(hours=1))
    inspect(game)
    assert game.evaluate("""() => {
        try { navigator.getGamepads() }
        catch (error) { return error.name === 'SecurityError' }
        return false
    }""")

    def snapshot():
        page.clock.fast_forward(17)
        return game.evaluate('snapshot()')

    assert game.evaluate('snapshot()') == frames[68]
    box = game.locator('canvas').bounding_box()
    x, y = int(box['x'] + box['width'] / 2), int(box['y'] + box['height'] / 2)
    page.mouse.move(x, y)
    page.mouse.down()
    expect(game.locator('#look-hint')).to_have_text('Drag to look')
    expect(game.locator('#mode')).to_have_text('Live')
    assert game.evaluate('document.pointerLockElement === null')
    page.clock.fast_forward(17)  # First frame establishes the simulation clock.
    aimed = snapshot()
    assert aimed['tick'] == 69 and aimed['input'] == dict(held=['fire'], pressed=['fire']), aimed
    page.mouse.move(x + 30, y - 12)
    turned = snapshot()
    assert turned['input'] == dict(held=['fire'], lookX=.06, lookY=.024), turned
    for axis, delta in [('yaw', .06), ('pitch', .024)]:
        actual = turned['state']['player'][axis] - aimed['state']['player'][axis]
        assert abs(actual - delta) < .0002, (axis, actual)
    # Release outside the iframe. Hovering back must neither fire nor turn.
    page.mouse.move(760, 500)
    page.mouse.up()
    assert snapshot()['input']['released'] == ['fire']
    page.mouse.move(x, y)
    assert snapshot()['input'] == {}
    game.locator('#switch').press('Enter')
    assert game.evaluate('snapshot()') == frames[0]
    expect(game.locator('#check')).to_contain_text('Matches trace')
    assert not errors, errors
    page.close()


def check(url, frames, report):
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                    args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 800, 'height': 540})
        page.set_default_timeout(90000)
        errors = []
        page.on('pageerror', lambda error: errors.append(str(error)))
        page.goto(report)
        expect(page.locator('#before dd.input')).to_contain_text('pressed jump')
        expect(page.locator('#after dd.input')).to_contain_text('held jump + sprint')
        assert not page.locator('dd.input.changed').count()
        assert not page.evaluate("document.body.scrollWidth > innerWidth")
        page.locator('#back').click()
        expect(page.locator('#before dd.input')).to_have_text('moveY 1 · held sprint')
        start = datetime(2026, 1, 1, tzinfo=timezone.utc)
        page.clock.install(time=start)
        page.goto(url)
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        expect(page.locator('#check')).to_contain_text('Matches trace')
        expect(page.locator('#depth')).to_be_hidden()
        page.clock.pause_at(start + timedelta(hours=1))
        inspect(page)

        def snapshot(ms=0):
            if ms:
                page.clock.fast_forward(ms)
            return page.evaluate('snapshot()')

        # Inspect C# state and command edges, independently of rendering speed.
        assert snapshot() == frames[68]
        assert page.evaluate('window.mantisProfile === undefined')
        page.locator('#step').click()
        assert snapshot() == frames[69]
        page.locator('#seek').fill('60')
        assert snapshot() == frames[60]
        page.locator('#switch').click()
        page.clock.fast_forward(17)  # First frame establishes the simulation clock.
        for key in ('w', 'd', 'Shift', 'q'):
            page.keyboard.down(key)
        page.keyboard.press('f')
        frame = snapshot(17)
        assert frame['tick'] == 61 and frame['state']['door']['open'], frame
        held = dict(moveX=1, moveY=1, lean=-1, held=['sprint'])
        assert frame['input'] == dict(held, pressed=['sprint', 'interact'], released=['interact']), frame
        frame = snapshot(100)
        assert frame['tick'] == 67 and frame['input'] == held, frame
        page.evaluate("window.dispatchEvent(new Event('blur'))")
        assert snapshot(17)['input'] == {'released': ['sprint']}
        for key in ('w', 'd', 'Shift', 'q'):
            page.keyboard.up(key)
        page.evaluate("window.dispatchEvent(new Event('focus'))")
        assert snapshot(17)['input'] == {}

        # A physical button can have several aliases. Its release occurs only once.
        page.keyboard.down('Control')
        page.keyboard.down('c')
        page.keyboard.up('Control')
        assert snapshot(17)['input'] == dict(held=['crouch'], pressed=['crouch'])
        page.keyboard.up('c')
        assert snapshot(17)['input'] == dict(released=['crouch'])

        page.mouse.move(230, 170)
        page.mouse.down()
        page.mouse.down(button='right')
        aimed = snapshot(17)
        assert aimed['input']['held'] == ['aim', 'fire'], aimed
        page.evaluate("""window.dispatchEvent(new MouseEvent('mousemove', {movementX: 30, movementY: -12}))""")
        turned = snapshot(100)
        assert turned['input'] == dict(held=['aim', 'fire']), turned
        for axis, delta in [('yaw', .06), ('pitch', .024)]:
            actual = turned['state']['player'][axis] - aimed['state']['player'][axis]
            assert abs(actual - delta) < .0002, (axis, actual)
        page.mouse.up(button='right')
        page.mouse.up()
        page.keyboard.press('Escape')
        assert snapshot(17)['input'] == dict(released=['aim', 'fire'])
        assert page.evaluate('document.pointerLockElement === null')

        # Standard controller polling works in headless Chromium without hardware.
        page.evaluate("""() => {
            const buttons = Array.from({length: 16}, (_, i) => ({value: [0,5,7].includes(i) ? 1 : 0}))
            window.pads = [{connected: true, mapping: 'standard', axes: [.59, -1, 1, .1], buttons}]
            Object.defineProperty(navigator, 'getGamepads', {value: () => window.pads})
        }""")
        data = snapshot(17)['input']
        assert abs(data.pop('moveX') - .5) < .00001
        assert abs(data.pop('lookX') - .05) < .00001
        assert data == dict(moveY=1, lean=1, held=['jump', 'fire'], pressed=['jump', 'fire']), data
        page.evaluate('window.pads = []')
        assert snapshot(17)['input'] == dict(released=['jump', 'fire'])
        page.locator('#switch').press('Enter')
        assert snapshot() == frames[0]
        # Mirror the native key and controller remaps. Reject a collision until
        # the player explicitly confirms the exchange.
        page.locator('#keys').click()
        page.locator('[data-control=KeyW]').select_option('KeyI')
        page.locator('[data-control=KeyR]').select_option('KeyJ')
        page.locator('[data-control=Space]').select_option('KeyF')
        expect(page.locator('#binding-message')).to_contain_text('controls Interact')
        page.locator('#cancel-swap').click()
        expect(page.locator('[data-control=Space]')).to_have_value('Space')
        page.locator('#controller-tab').click()
        page.locator('[data-control=PadSouth]').select_option('PadWest')
        page.locator('#swap').click()
        expect(page.locator('#binding-message')).to_contain_text('Saved')
        page.locator('#bindings form button').click()

        # Give .NET's startup timers real time again during navigation.
        page.clock.resume()
        page.goto(url)
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        page.clock.pause_at(start + timedelta(hours=2))
        inspect(page)
        assert snapshot() == frames[68]
        assert page.evaluate('window.mantisProfile === undefined')
        page.locator('#step').click()
        assert snapshot() == frames[69]
        page.locator('#switch').click()
        page.clock.fast_forward(17)
        page.keyboard.down('w')
        page.keyboard.press('r')
        assert snapshot(17)['input'] == {}
        page.keyboard.up('w')
        page.keyboard.down('i')
        page.keyboard.down('j')
        assert snapshot(17)['input'] == dict(moveY=1, held=['reload'], pressed=['reload'])
        page.evaluate("""Object.defineProperty(navigator, 'getGamepads', {value: () =>
            [{connected: true, mapping: 'standard', axes: [], buttons: [{value: 1}]}]})""")
        page.keyboard.up('i')
        snapshot(17)
        page.keyboard.up('j')
        assert snapshot(17)['input'] == dict(held=['reload'])
        page.locator('#keys').click()
        page.locator('#reset-bindings').click()
        expect(page.locator('[data-control=KeyW]')).to_be_visible()
        assert not page.evaluate("Object.keys(localStorage).some(k => k.startsWith('mantis.bindings.'))")
        assert not errors, errors
        page.close()
        check_profile(browser, url, frames)
        check_restricted_embed(browser, url, frames)
        browser.close()


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory() as temp:
        root = Path(temp)
        shutil.copytree(sys.argv[1] if len(sys.argv) > 1 else ROOT / 'artifacts/outpost', root / 'play')
        out = root / 'run.json'
        subprocess.run(['dotnet', CLI, 'run', '--project', ROOT / 'samples/Outpost',
                        '--verify', '--expect-complete', '--save', out],
                       cwd=ROOT, stdout=subprocess.DEVNULL, check=True)
        subprocess.run(['dotnet', CLI, 'review', out, out, '--tick', '225', '--out', root / 'review'],
                       cwd=ROOT, stdout=subprocess.DEVNULL, check=True)
        data = out.read_bytes()
        name = hashlib.sha256(data).hexdigest() + '.json'
        out.rename(root / name)
        handler = functools.partial(QuietHandler, directory=temp)
        with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as http:
            threading.Thread(target=http.serve_forever, daemon=True).start()
            try:
                check(f'http://127.0.0.1:{http.server_port}/play/index.html?tick=68&trace=../{name}',
                      json.loads(data)['frames'], f'http://127.0.0.1:{http.server_port}/review/index.html')
            finally:
                http.shutdown()
    print('Passed browser command replay, seeking, takeover, key edges, look, gamepad, persistent bindings and restricted embed checks.')
