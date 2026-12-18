"""Play Outpost's replay in the browser and check its looping beds, fan pitch and pause release."""
import functools
import http.server
import os
from pathlib import Path
import subprocess
import tempfile
import threading

from playwright.sync_api import expect, sync_playwright

ROOT = Path(__file__).resolve().parents[1]
CLI = ['dotnet', ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll']
# Clip lengths at 24 kHz identify each loop: wind 1.5 s, hangar 1 s, fan 0.5 s.
WIND, HANGAR, FAN = 36000, 24000, 12000

# Record what reaches the real Web Audio graph. Rate changes are matched to their source.
PROBE = """window.calls = []
    const rates = new WeakMap()
    const start = AudioBufferSourceNode.prototype.start
    AudioBufferSourceNode.prototype.start = function (...args) {
        rates.set(this.playbackRate, this.buffer.length)
        calls.push(['start', this.buffer.length, this.loop, +this.playbackRate.value.toFixed(3)])
        return start.apply(this, args)
    }
    const stop = AudioBufferSourceNode.prototype.stop
    AudioBufferSourceNode.prototype.stop = function (...args) {
        calls.push(['stop', this.buffer.length, this.loop])
        return stop.apply(this, args)
    }
    const target = AudioParam.prototype.setTargetAtTime
    AudioParam.prototype.setTargetAtTime = function (value, ...args) {
        if (rates.has(this)) calls.push(['pitch', rates.get(this), +value.toFixed(3)])
        return target.call(this, value, ...args)
    }"""


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def play(page, url):
    page.goto(url + 'index.html?tick=0')
    page.wait_for_selector('body[data-ready]')
    # Unlock audio before the replay starts, so every tick reaches the graph.
    page.locator('h1').click()
    page.wait_for_function('window.calls !== undefined')
    page.evaluate('new Promise(r => setTimeout(r, 200))')
    page.locator('#play').click()
    expect(page.locator('#mode')).to_have_text('Cleared', timeout=60000)
    page.wait_for_function('calls.some(c => c[0] === "stop" && c[1] === %d)' % FAN)
    return page.evaluate('calls')


def check(url):
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'),
                                    args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader',
                                          '--autoplay-policy=no-user-gesture-required'])
        page = browser.new_page(viewport={'width': 960, 'height': 540})
        page.set_default_timeout(60000)
        errors = []
        page.on('pageerror', lambda error: errors.append(str(error)))
        page.add_init_script(PROBE)

        first = play(page, url)
        starts = [c for c in first if c[0] == 'start' and c[2]]
        assert [c[1] for c in starts[:2]] == [WIND, FAN], starts
        # The fan idles at 0.6 and starts exactly once while the replay plays without interruption.
        assert [c for c in starts if c[1] == FAN] == [['start', FAN, True, .6]], starts
        # The shutter cross-fades wind into the hangar hum, then wind stops.
        assert sum(c[1] == HANGAR for c in starts) == 1, starts
        wind_stop = first.index(['stop', WIND, True])
        assert first.index(['start', HANGAR, True, next(c[3] for c in starts if c[1] == HANGAR)]) < wind_stop
        # After pickup the fan spins up to full pitch without restarting.
        fan = [c[2] for c in first if c[0] == 'pitch' and c[1] == FAN]
        assert fan and fan == sorted(fan) and fan[-1] == 1 and fan[0] > .6, fan
        # Finishing holds the last tick, so loops are released. One-shot effects ring out.
        last_tick = max(i for i, c in enumerate(first) if c[0] != 'stop')
        held = [c for c in first[last_tick + 1:] if c[0] == 'stop']
        assert {c[1] for c in held} >= {HANGAR, FAN} and all(c[2] for c in held), first[last_tick:]

        # The same replay sends the same commands in the same order.
        second = play(page, url)
        assert first == second, 'Loop commands changed between identical replays'
        assert not errors, errors
        browser.close()
        return len(starts), len(fan)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory() as temp:
        out = Path(temp) / 'outpost'
        subprocess.run([*CLI, 'export', 'web', '--project', ROOT / 'samples/Outpost', '--out', out],
                       check=True, cwd=ROOT, stdout=subprocess.DEVNULL)
        handler = functools.partial(QuietHandler, directory=str(out))
        with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
            threading.Thread(target=server.serve_forever, daemon=True).start()
            try:
                loops, bends = check(f'http://127.0.0.1:{server.server_port}/')
            finally:
                server.shutdown()
    print(f'Passed Outpost loops in WebGL: {loops} loop starts, {bends} fan pitch changes, '
          'cross-fade, release on hold and identical commands across two replays.')
