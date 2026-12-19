"""Exercise profile persistence through real exported WASM and SDL project hosts."""
import functools
import http.server
import json
import os
from pathlib import Path
import shutil
import subprocess as sp
import sys
import tempfile
import threading
import time

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
DETACHED = dict(count=1, enabled=False, recovered=False, saved=False)


def native_player(work):
    host = work / 'obj/mantis/desktop/bin/Release/net10.0/Desktop.dll'
    primary = Path(os.environ['XDG_DATA_HOME']) / 'Mantis/Profiles/mantis-profile-probe.sav'

    def play(*keys):
        sp.run(['xdotool', 'keyup', 'Escape'], check=True, timeout=5)
        with sp.Popen(['dotnet', host, 'play', '--width', '320', '--height', '180'], stdout=sp.PIPE) as proc:
            try:
                def window():
                    return sp.check_output(['xdotool', 'search', '--sync', '--onlyvisible', '--all',
                                            '--pid', str(proc.pid), '--name', '^Profile Probe$'],
                                           text=True, timeout=30).strip()

                # SDL may replace the initial X11 window as the graphics device attaches.
                window()
                time.sleep(1)
                for key in keys:
                    initial = primary.read_bytes() if primary.exists() else None
                    sp.run(['xdotool', 'key', '--window', window(), '--delay', '80', key], check=True, timeout=5)
                    if key == 'space':
                        deadline = time.monotonic() + 20
                        while proc.poll() is None and time.monotonic() < deadline:
                            if primary.exists() and primary.read_bytes() != initial:
                                break
                            time.sleep(.05)
                        assert primary.exists() and primary.read_bytes() != initial, 'No committed SDL profile'
                time.sleep(1)
                if proc.poll() is not None:
                    raise AssertionError(f'Host exited before Escape, status {proc.returncode}: {proc.stdout.read()}')
                sp.run(['xdotool', 'keydown', '--window', window(), 'Escape'], check=True, timeout=5)
                assert proc.wait(timeout=20) == 0
                return json.load(proc.stdout)['state']['profile']
            finally:
                if proc.poll() is None:
                    proc.kill()

    assert play('space', 'space') == dict(count=2, enabled=True, recovered=False, saved=True)
    assert play() == dict(count=2, enabled=True, recovered=False, saved=False)
    primary.write_bytes(b'damaged')
    assert play('space') == dict(count=2, enabled=True, recovered=True, saved=True)
    pair = [primary, primary.with_suffix('.sav.bak')]
    before = [p.read_bytes() for p in pair]
    assert play('p') == DETACHED
    assert [p.read_bytes() for p in pair] == before
    print('Passed SDL profile restart, recovery and replay isolation.', flush=True)


class Handler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def browser_player(site):
    from playwright.sync_api import sync_playwright

    handler = functools.partial(Handler, directory=str(site))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server, sync_playwright() as pw:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        browser = pw.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                     args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 800, 'height': 540})
        page.set_default_timeout(90000)
        errors = []
        page.on('pageerror', lambda e: errors.append(str(e)))
        url = f'http://127.0.0.1:{server.server_port}/'
        page.add_init_script("""if (location.search.includes('tick=')) {
            for (const op of ['getItem','setItem'])
                Storage.prototype[op] = () => { throw new Error('Replay accessed storage'); };
        }""")

        def start(params=None):
            if params is None:
                page.reload()
            else:
                page.goto(url + params)
            page.wait_for_selector('body[data-ready], #notice.error')
            assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
            return page.evaluate("""async () => {
                const rt = getDotnetRuntime(0);
                const { Mantis } = await rt.getAssemblyExports(rt.getConfig().mainAssemblyName);
                window.profile = () => JSON.parse(Mantis.Web.Program.Snapshot()).state.profile;
                return profile();
            }""")

        def save(count):
            page.keyboard.press('Space')
            page.wait_for_function("n => document.querySelector('#notice.error') || (profile().saved && profile().count === n)", arg=count)
            assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()

        assert start('') == dict(count=0, enabled=True, recovered=False, saved=False)
        save(1)
        save(2)
        assert start() == dict(count=2, enabled=True, recovered=False, saved=False)
        page.evaluate("localStorage.setItem('mantis.profile.profile-probe', 'damaged!')")
        assert start() == dict(count=1, enabled=True, recovered=True, saved=False)
        save(2)
        stored = page.evaluate('JSON.stringify(localStorage)')
        page.locator('#switch').click()
        page.wait_for_function('() => !profile().enabled && profile().count === 1')
        assert page.evaluate('profile()') == DETACHED
        assert page.evaluate('JSON.stringify(localStorage)') == stored
        assert start('?tick=1') == DETACHED
        assert not errors, errors
        browser.close()
        server.shutdown()
    print('Passed browser profile reload, recovery and replay isolation.', flush=True)


def main():
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    if sys.argv[1:2] == ['--native-player']:
        return native_player(Path(sys.argv[2]))
    if sys.argv[1:] not in ([], ['--desktop'], ['--web']):
        raise SystemExit('Usage: profile-smoke.py [--desktop|--web]')
    with tempfile.TemporaryDirectory(prefix='mantis-profile-') as tmp:
        work = Path(tmp)
        data = work / 'local'
        data.mkdir()
        env = dict(os.environ, MANTIS_ROOT=str(ROOT), XDG_DATA_HOME=str(data), XDG_RUNTIME_DIR=tmp)
        (work / 'Assets').mkdir()
        (work / 'Assets/manifest.json').write_text('{}')
        shutil.copyfile(ROOT / 'templates/game/Game.csproj', work / 'Game.csproj')
        shutil.copyfile(ROOT / 'tests/profile-fixture.cs', work / 'Game.cs')

        def run(*args):
            return json.loads(sp.check_output(['dotnet', CLI, *args, '--project', work], env=env,
                                              cwd=ROOT, timeout=360))

        if '--web' not in sys.argv:
            if not env.get('VK_DRIVER_FILES'):
                env['VK_DRIVER_FILES'] = str(next(Path('/usr/share/vulkan/icd.d').glob('lvp_icd*.json')))
            assert run('capture', '--tick', '1', '--out', work / 'shot.png')['state']['profile'] == DETACHED
            assert not (data / 'Mantis').exists()
            sp.run(['xvfb-run', '-a', sys.executable, __file__, '--native-player', work],
                   env=dict(env, MANTIS_VIDEO_DRIVER='x11', MANTIS_AUDIO_DRIVER='dummy'), check=True, timeout=150)
        assert run('run', '--verify')['state']['profile'] == DETACHED
        if '--desktop' not in sys.argv:
            run('export', 'web', '--out', work / 'site')
            browser_player(work / 'site')


if __name__ == '__main__':
    main()
