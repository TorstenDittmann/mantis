"""WORLD-07. Check fast swept contacts analytically, then replay every tick in WebAssembly."""
import functools
import hashlib
import http.server
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import threading

from playwright.sync_api import sync_playwright


ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'


def check_contacts(frame):
    tick = frame['tick']
    origin = ((tick - 1) // 6 - 5) / 4
    axis = (tick - 1) // 2 % 3
    sign = 1 if tick % 2 else -1

    def vector(along, tangent=0):
        v = [0, 0, 0]
        v[axis] = sign * along
        v[(axis + 1) % 3] = tangent
        return v

    def check(case, normal, speed, **results):
        actual = frame['state'][case]
        assert actual['hit'] and actual['normal'] == normal, (tick, case, actual)
        assert actual['blocked'] == (axis != 1) and actual['grounded'] == (normal[1] > 0), (tick, case, actual)
        assert actual['impact'] == speed, (tick, case, actual)
        for field, expected in results.items():
            assert all(math.isclose(a, b, abs_tol=1e-5, rel_tol=0)
                       for a, b in zip(actual[field], expected, strict=True)), (tick, case, field, expected, actual)

    # The equal masses stop at contact. In the 1:3 elastic case both separate
    # at 240 m/s, moving another two metres each during the remaining half-tick.
    check('crossing', vector(-1), 960, a=vector(origin - .125), b=vector(origin + .125),
          va=vector(0), vb=vector(0))
    check('bounce', vector(-1), 480, a=vector(origin - 2.125), b=vector(origin + 2.125),
          va=vector(-240), vb=vector(240))
    check('push', vector(1), 480, a=vector(origin + 4, 1), va=vector(480, 60))


def replay(url, frames):
    with sync_playwright() as pw:
        browser = pw.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'),
                                     args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page()
        page.set_default_timeout(90000)
        errors = []
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.goto(url)
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        assert 'Matches trace' in page.locator('#check').inner_text()
        # The player verifies the pinned recording on load. Exercise the compiled
        # physics loop again directly, independent of animation-frame scheduling.
        actual = page.evaluate("""async last => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            const frames = [JSON.parse(game.Snapshot())]
            for (let i = 1; i <= last; i++) {
                if (game.Advance(1, -1) !== i) throw Error('Stopped before tick ' + i)
                frames.push(JSON.parse(game.Snapshot()))
            }
            return frames
        }""", len(frames) - 1)
        assert not errors, errors
        browser.close()
    for expected, got in zip(frames, actual, strict=True):
        assert expected == got, (expected['tick'], expected, got)


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def check(folder):
    project = folder / 'FastContacts'
    project.mkdir()
    shutil.copyfile(ROOT / 'templates/game/Game.csproj', project / 'Game.csproj')
    shutil.copytree(ROOT / 'templates/game/Assets', project / 'Assets')
    shutil.copyfile(Path(__file__).with_name('physics-web-fixture.cs'), project / 'Game.cs')

    def cli(*args):
        return json.loads(subprocess.check_output(
            ['dotnet', CLI, *args, '--project', project], cwd=ROOT, timeout=300,
            env=dict(os.environ, MANTIS_ROOT=str(ROOT))))

    site = folder / 'site'
    site.mkdir()
    recording = site / 'run.json'
    run = cli('run', '--verify', '--expect-complete', '--save', recording)
    assert run['verified'] and run['succeeded'] and run['tick'] == 60, run
    data = recording.read_bytes()
    frames = json.loads(data)['frames']
    assert [f['tick'] for f in frames] == list(range(61))
    for frame in frames[1:]:
        check_contacts(frame)
    print('Passed 180 high-speed contacts on the CPU.', flush=True)

    trace = recording.rename(site / (hashlib.sha256(data).hexdigest() + '.json'))
    cli('export', 'web', '--out', site / 'play')
    handler = functools.partial(QuietHandler, directory=str(site))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            replay(f'http://127.0.0.1:{server.server_port}/play/?tick=0&trace=../{trace.name}', frames)
        finally:
            server.shutdown()
    print('Matched ticks 0 through 60 exactly in Chromium WebAssembly.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis-contacts-') as temp:
        check(Path(temp))
