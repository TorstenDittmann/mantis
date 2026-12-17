"""Exercise the local agent, native evidence and static web build together under a subpath."""
import base64
import functools
import http.server
import json
import os
from pathlib import Path
import subprocess
import threading
import time
from playwright.sync_api import expect, sync_playwright


ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
ARTIFACTS = ROOT / 'artifacts/agent'


def create_review():
    """Drive the real stdio endpoint, including its file boundaries and JSON envelopes."""
    with subprocess.Popen(
        ['dotnet', str(CLI), 'mcp'], cwd=ROOT, stdin=subprocess.PIPE,
        stdout=subprocess.PIPE, text=True, encoding='utf-8'
    ) as server:
        count = 0

        def rpc(method, params, notification=False):
            nonlocal count
            packet = dict(jsonrpc='2.0', method=method, params=params)
            if not notification:
                count += 1
                packet['id'] = count
            print(json.dumps(packet), file=server.stdin, flush=True)
            if not notification:
                reply = json.loads(server.stdout.readline())
                assert reply['id'] == count and 'result' in reply, reply
                return reply['result']

        def call(name, **args):
            start = time.monotonic()
            result = rpc('tools/call', dict(name=name, arguments=args))
            print(f'{name} took {time.monotonic() - start:.3f}s', flush=True)
            assert not result['isError'], result['content'][0]['text']
            if args.get('includeImage'):
                png = base64.b64decode(result['content'][1]['data'])
                assert png.startswith(b'\x89PNG\r\n\x1a\n')
            return result['structuredContent']

        rpc('initialize', dict(protocolVersion='2025-11-25', capabilities={},
                               clientInfo=dict(name='mantis-test', version='1')))
        rpc('notifications/initialized', {}, True)
        left = call('run', verify=True, expectComplete=True)['runId']
        right = call('run', delay=30, verify=True)['runId']
        pair = dict(before=left, after=right)
        assert call('compare', **pair)['difference']['tick'] == 150
        gate = call('inspect', runId=right, objectId='gate', tick=165)
        assert gate['lastRejection']['event']['reason'] == 'opening'
        offline = call('review', **pair, tick=165)
        assert not offline['web']
        shots = [call('capture', runId=i, tick=165, includeImage=True) for i in (left, right)]
        assert all('llvmpipe' in shot['driver'].lower() for shot in shots), shots
        site = call('export_web')
        report = call('review', **pair, tick=165, webId=site['webId'],
                      beforeCaptureId=shots[0]['captureId'], afterCaptureId=shots[1]['captureId'])
        for directory in [Path(site['directory']), Path(report['directory']) / report['web']]:
            for notice in ('MIT.txt', 'DOTNET.txt', 'THIRD-PARTY-NOTICES.txt'):
                assert (directory / notice).is_file(), notice
        server.stdin.close()
        assert server.wait(timeout=20) == 0
        return report, offline, site


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def check_pages(base, report, offline, site):
    def url(directory, path):
        return base + Path(directory).relative_to(ARTIFACTS).as_posix() + '/' + path

    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(
            executable_path=os.environ.get('CHROMIUM_PATH'),
            args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 1200, 'height': 800})
        page.set_default_timeout(45000)
        errors = []
        page.on('pageerror', lambda err: errors.append(str(err)))
        page.goto(url(offline['directory'], offline['pinned']))
        expect(page.locator('#after .play')).to_be_hidden()
        expect(page.locator('#before canvas')).to_be_visible()
        page.locator('#first').click()
        expect(page.locator('#tick')).to_have_value('150')
        page.goto(url(report['directory'], report['url']))
        expect(page.locator('#tick')).to_have_value('165')
        page.wait_for_function("Array.from(document.images).every(i => i.naturalWidth === 1280)")
        expect(page.locator('#after .gate')).to_contain_text('180')
        page.screenshot(path=str(ARTIFACTS / 'review.png'), full_page=True)

        page.locator('#after .play').click()
        page.wait_for_selector('body[data-ready]')
        expect(page.locator('#check')).to_contain_text('Matches trace')
        expect(page.locator('#tick')).to_have_text('Tick 165')
        timings = page.evaluate("""() => ({
            readyMs: performance.getEntriesByName('mantis-ready')[0].startTime,
            decodedBytes: performance.getEntriesByType('resource').reduce((n, r) => n + r.decodedBodySize, 0)
        })""")
        print(json.dumps(timings))
        page.keyboard.press('v')
        expect(page.locator('#flat')).to_have_attribute('aria-pressed', 'true')
        expect(page.locator('#tick')).to_have_text('Tick 165')
        page.locator('#switch').click()
        page.wait_for_function("Number(document.querySelector('#tick').textContent.split(' ')[1]) >= 180")
        for _ in range(3):
            page.keyboard.press('ArrowRight')
        expect(page.locator('#mode')).to_have_text('Cleared', timeout=30000)

        page.goto(url(site['directory'], 'index.html'))
        page.wait_for_selector('body[data-ready]')
        expect(page.locator('#mode')).to_have_text('Live')
        for key in ['s', 'w', 'Space']:
            page.keyboard.press(key)
        # Wait for the queued use action and enough simulation ticks to clear
        # the gate even when the software renderer presents only a few frames.
        start_tick = int(page.locator('#tick').text_content().split()[1])
        page.wait_for_function("t => Number(document.querySelector('#tick').textContent.split(' ')[1]) >= t",
                               arg=start_tick + 20)
        for _ in range(3):
            page.keyboard.press('d')
        expect(page.locator('#mode')).to_have_text('Cleared', timeout=30000)
        page.keyboard.press('r')
        expect(page.locator('#mode')).to_have_text('Live')
        assert not errors, errors
        browser.close()


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    review, pinned, export = create_review()
    handler = functools.partial(QuietHandler, directory=str(ARTIFACTS))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as http:
        threading.Thread(target=http.serve_forever, daemon=True).start()
        try:
            check_pages(f'http://127.0.0.1:{http.server_port}/', review, pinned, export)
        finally:
            http.shutdown()
    print('Passed replay, inspection, native capture, pinned review, takeover and standalone web checks.')
