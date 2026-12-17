"""Check a local Crossing export or the same static files served over HTTPS."""
from contextlib import contextmanager
import functools
import http.server
import io
import os
from pathlib import Path
import sys
import threading
from urllib.parse import urlsplit

from PIL import Image
from playwright.sync_api import expect, sync_playwright


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


@contextmanager
def site(target):
    if target.startswith(('https://', 'http://')):
        yield urlsplit(target)._replace(query='', fragment='').geturl()
        return
    folder = Path(target).resolve()
    if not (folder / 'index.html').is_file():
        raise SystemExit(f'Expected a web export in {folder}')
    handler = functools.partial(QuietHandler, directory=str(folder))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            yield f'http://127.0.0.1:{server.server_port}/'
        finally:
            server.shutdown()


def check(url):
    errors, wasm = [], []

    def response(r):
        if r.status >= 400:
            errors.append(f'{r.status} {r.url}')
        elif r.ok and urlsplit(r.url).path.endswith('.wasm'):
            wasm.append(r.url)
            mime = r.headers.get('content-type', '').split(';')[0].strip().lower()
            if mime != 'application/wasm':
                errors.append(f'Unexpected MIME {mime!r} for {r.url}')

    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                    args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 960, 'height': 540})
        page.set_default_timeout(90000)
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.on('response', response)
        page.on('requestfailed', lambda r: errors.append(f'{r.failure} {r.url}'))

        def visit(link):
            page.goto(link)
            page.wait_for_selector('body[data-ready], #notice.error')
            assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
            expect(page).to_have_title('The Crossing')
            assert not page.locator('header:visible, footer:visible, button:visible, .notice:visible').count()
            assert page.locator('canvas').bounding_box() == dict(x=0, y=0, width=960, height=540)
            assert not errors, errors

        visit(url + '?tick=60')
        image = Image.open(io.BytesIO(page.screenshot()))
        assert image.getcolors(256) is None, 'Missing lit scene'
        expect(page.locator('body')).to_have_attribute('data-tick', '60')
        assert page.locator('canvas').evaluate("c => c.getContext('webgl2').getError()") == 0
        assert wasm, 'No WebAssembly responses'
        visit(url)
        tick = page.locator('body').get_attribute('data-tick')
        page.wait_for_function('first => document.body.dataset.tick !== first', arg=tick)
        assert not errors, errors
        browser.close()
    print('Passed Crossing fullscreen, pinned scene, WebGL, WASM and hands-free playback checks.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with site(sys.argv[1] if len(sys.argv) > 1 else 'artifacts/crossing') as target:
        check(target)
