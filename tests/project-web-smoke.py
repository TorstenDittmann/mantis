"""Take a newly generated project from MCP to a static browser under a subpath."""
import functools
import hashlib
import http.server
import io
import json
from pathlib import Path
import subprocess
import tempfile
import threading

from PIL import Image
from playwright.sync_api import expect, sync_playwright
from web_page import capture, errors as page_errors, frame_after, frame_png, launch

ROOT = Path(__file__).resolve().parents[1]
CLI = ['dotnet', ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll']


def export(project):
    subprocess.run([*CLI, 'new', project], check=True, cwd=ROOT)
    with subprocess.Popen(
        [*CLI, 'mcp', '--project', project], cwd=ROOT, stdin=subprocess.PIPE,
        stdout=subprocess.PIPE, text=True, encoding='utf-8'
    ) as server:
        sequence = 0

        def rpc(method, params, notify=False):
            nonlocal sequence
            packet = dict(jsonrpc='2.0', method=method, params=params)
            if not notify:
                sequence += 1
                packet['id'] = sequence
            print(json.dumps(packet), file=server.stdin, flush=True)
            if not notify:
                reply = json.loads(server.stdout.readline())
                assert reply.get('id') == sequence and 'result' in reply, reply
                return reply['result']

        def call(name, **args):
            result = rpc('tools/call', dict(name=name, arguments=args))
            assert not result.get('isError'), result
            return result['structuredContent']

        rpc('initialize', dict(protocolVersion='2025-11-25', capabilities={},
                               clientInfo=dict(name='project-browser-test', version='1')))
        rpc('notifications/initialized', {}, True)
        before = call('run', seed=4, verify=True, expectComplete=True)
        after = call('run', seed=45, verify=True, expectComplete=True)
        site = call('export_web')
        report = call('review', before=before['runId'], after=after['runId'],
                      tick=195, view='3d', webId=site['webId'])
        server.stdin.close()
        assert server.wait(timeout=30) == 0
        return site, report


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def check(project, site, report, base):
    def url(bundle):
        return base + Path(bundle['directory']).relative_to(project).as_posix() + '/'

    with sync_playwright() as p:
        browser = launch(p)
        page = browser.new_page(viewport={'width': 980, 'height': 680})
        page.set_default_timeout(45000)
        errors = page_errors(page)
        page.on('websocket', lambda ws: errors.append(f'Unexpected game connection {ws.url}'))
        page.add_init_script("""window.played = []
            window.contexts = 0
            window.attempts = 0
            window.AudioContext = class extends AudioContext {
                constructor(...args) { super(...args); contexts++; window.audio = this }
                get state() { return window.blockSound ? 'suspended' : super.state }
                resume() {
                    if (!window.blockSound) return super.resume()
                    attempts++
                    return new Promise((resolve, reject) => {
                        window.denySound = () => reject(new DOMException('Tap to allow', 'NotAllowedError'))
                    })
                }
            }
            const start = AudioBufferSourceNode.prototype.start
            AudioBufferSourceNode.prototype.start = function (...args) {
                const data = this.buffer.getChannelData(0)
                played.push(this.buffer.sampleRate === 24000 && data.some(x => x > 0))
                return start.apply(this, args)
            }""")
        page.goto(url(site) + 'index.html?seed=-11')
        page.wait_for_selector('body[data-ready]')
        expect(page.locator('body')).to_have_attribute('data-seed', '-11')
        expect(page.locator('h1')).to_have_text(project.name)
        expect(page.locator('#action')).to_have_text('Rescue')
        expect(page.locator('#mode')).to_have_text('Live')
        page.keyboard.press('m')
        expect(page.locator('#mute')).to_have_attribute('aria-pressed', 'true')
        page.keyboard.press('Space')
        tick = int(page.locator('#tick').text_content().split()[1])
        page.wait_for_function("t => Number(document.querySelector('#tick').textContent.split(' ')[1]) > t", arg=tick)
        assert page.evaluate('played.length === 0')
        page.locator('#mute').click()
        expect(page.locator('#mute')).to_have_attribute('aria-pressed', 'false')

        # A pending Web Audio request must not queue old sounds. Keep the real
        # Web Audio graph and control when the simulated permission decision arrives.
        page.goto(url(site) + 'index.html?tick=195')
        page.wait_for_selector('body[data-ready]')
        page.evaluate('window.blockSound = true')
        page.locator('#switch').click()
        page.keyboard.press('Space')
        expect(page.locator('#mode')).to_have_text('Cleared', timeout=20000)
        assert page.evaluate('contexts === 1 && attempts === 1 && !played.length')
        page.evaluate('denySound()')
        mute = page.locator('#mute')
        expect(mute).to_have_attribute('aria-pressed', 'true')
        expect(mute).to_have_attribute('aria-label', 'Retry sound')
        page.evaluate('window.blockSound = false')
        mute.click()
        page.wait_for_function('audio.state === "running"')
        expect(mute).to_have_attribute('aria-pressed', 'false')
        assert page.evaluate('!played.length')
        # Reset and miss the first rescue. Only this new effect should start.
        page.locator('#restart').click()
        page.locator('canvas').focus()
        page.keyboard.press('Space')
        page.wait_for_function('played.length > 0')
        assert page.evaluate('contexts === 1 && played.length === 1 && played[0]')

        page.goto(url(site) + 'index.html?tick=195&replay=1')
        expect(page.locator('#mode')).to_have_text('Cleared', timeout=30000)
        assert page.evaluate('contexts === 0 && played.length === 0'), 'Autoplay must be silent'

        page.goto(url(report) + report['pinned'])
        page.locator('#after .play').click()
        page.wait_for_selector('body[data-ready]')
        expect(page.locator('body')).to_have_attribute('data-seed', '45')
        expect(page.locator('#check')).to_contain_text('Matches trace')
        expect(page.locator('#tick')).to_have_text('Tick 195')
        # Reload the pinned play link with readable frames. Headless browsers cannot read a WebGPU canvas.
        page.goto(capture(page.url))
        page.wait_for_selector('body[data-ready]')
        expect(page.locator('#check')).to_contain_text('Matches trace')
        expect(page.locator('#tick')).to_have_text('Tick 195')
        scene = frame_png(page)
        assert Image.open(io.BytesIO(scene)).getcolors(16) is None, 'Missing rendered scene'
        page.locator('canvas').focus()
        flat = frame_after(page, lambda: page.keyboard.press('v'))
        expect(page.locator('#flat')).to_have_attribute('aria-pressed', 'true')
        expect(page.locator('#tick')).to_have_text('Tick 195')
        assert flat != scene, 'The flat view drew the same frame'
        # Take over and finish after the static files have loaded, with no server available.
        page.context.set_offline(True)
        assert page.evaluate('!navigator.onLine')
        page.locator('#switch').click()
        page.keyboard.press('Space')
        expect(page.locator('#mode')).to_have_text('Cleared', timeout=20000)
        assert page.evaluate('contexts === 1 && played.length > 0 && played.every(Boolean)'), 'Missing rescue sound'

        page.context.set_offline(False)
        # Corrupt an idle frame well before the seek. The player must reject it.
        directory = Path(report['directory'])
        recorded = json.loads((directory / report['after']).read_text())
        recorded['frames'][7]['state']['player']['x'] += 1
        data = json.dumps(recorded).encode()
        name = hashlib.sha256(data).hexdigest() + '.json'
        (directory / name).write_bytes(data)
        page.goto(url(report) + report['web'] + 'index.html?tick=195&trace=../' + name)
        expect(page.locator('#notice.error')).to_contain_text('tick 7', timeout=30000)
        expect(page.locator('#switch')).to_be_hidden()
        assert not errors, errors
        browser.close()


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory() as temp:
        project = Path(temp) / 'SeaTrial'
        site, report = export(project)
        handler = functools.partial(QuietHandler, directory=str(project))
        with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as http:
            threading.Thread(target=http.serve_forever, daemon=True).start()
            try:
                check(project, site, report, f'http://127.0.0.1:{http.server_port}/')
            finally:
                http.shutdown()
    print('Passed generated game export, seeded replay, render, offline takeover and desync checks.')
