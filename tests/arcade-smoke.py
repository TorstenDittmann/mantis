"""Run every example from the gallery using only the exported static files."""
import functools
import http.server
import io
import os
from pathlib import Path
import sys
import threading

from PIL import Image
from playwright.sync_api import expect, sync_playwright


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def test_arcade(url):
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                    args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 960, 'height': 700})
        page.set_default_timeout(45000)
        errors = []
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.on('response', lambda r: errors.append(r.url) if r.status >= 400 else None)
        for slug, title, end in [('breakwater', 'Breakwater', 729), ('starfall', 'Starfall', 1290),
                                 ('locked-gate', 'The Locked Gate', 225)]:
            page.goto(url + '/index.html#' + slug)
            expect(page.locator('#title')).to_have_text(title)
            page.wait_for_function('document.querySelector("#cover").naturalWidth > 0')
            page.locator('#watch').click()
            page.wait_for_selector('body[data-ready]')
            expect(page.locator('h1')).to_have_text(title)
            # The replay must advance without input and reach the same result as the CPU run.
            expect(page.locator('#mode')).to_have_text('Cleared', timeout=90000)
            expect(page.locator('#tick')).to_have_text(f'Tick {end}')
            page.go_back()
            expect(page.locator('#title')).to_have_text(title)
            page.locator('#play').click()
            page.wait_for_selector('body[data-ready]')
            expect(page.locator('#mode')).to_have_text('Live')
            page.keyboard.press('p')
            for key in ('Digit2', 'Digit3'):
                page.keyboard.press(key)
                expect(page.locator('#flat' if key == 'Digit2' else '#depth')).to_have_attribute('aria-pressed', 'true')
                canvas = Image.open(io.BytesIO(page.locator('canvas').screenshot()))
                assert canvas.getcolors(32) is None, f'Blank {title} camera for {key}'
            print(f'{title} playable in both views, replay cleared at {end}.', flush=True)
        assert not errors, errors
        browser.close()


if __name__ == '__main__':
    folder = Path(sys.argv[1] if len(sys.argv) > 1 else 'artifacts/arcade').resolve()
    if not (folder / 'index.html').exists():
        raise SystemExit('Build a gallery with tools/showcase/build.py first.')
    handler = functools.partial(QuietHandler, directory=str(folder))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            test_arcade(f'http://127.0.0.1:{server.server_port}')
        finally:
            server.shutdown()
