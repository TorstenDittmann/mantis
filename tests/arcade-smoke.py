"""Run every example from the gallery using only the exported static files."""
import functools
import http.server
import io
from pathlib import Path
import sys
import threading

from PIL import Image
from playwright.sync_api import expect, sync_playwright
from web_page import capture, errors as page_errors, frame_after, frame_png, launch


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def test_arcade(url):
    with sync_playwright() as p:
        browser = launch(p)
        errors = []
        for slug, title, end in [('breakwater', 'Breakwater', 729), ('starfall', 'Starfall', 1290),
                                 ('locked-gate', 'The Locked Gate', 225)]:
            # A fresh browser context per game, so a software GPU's state never carries over between games.
            context = browser.new_context(viewport={'width': 960, 'height': 700})
            page = context.new_page()
            page.set_default_timeout(45000)
            found = page_errors(page)
            errors.append(found)
            page.on('response', lambda r, found=found: found.append(r.url) if r.status >= 400 else None)
            page.goto(url + '/index.html#' + slug)
            expect(page.locator('#title')).to_have_text(title)
            page.wait_for_function('document.querySelector("#cover").naturalWidth > 0')
            # Follow the gallery links with readable frames: headless browsers cannot read a WebGPU canvas,
            # and on CI's software WebGPU a presenting page can lose its device in long runs. web-smoke and
            # project-web-smoke cover the presenting page.
            watch = page.locator('#watch').get_attribute('href')
            play = page.locator('#play').get_attribute('href')
            assert watch and play, (watch, play)
            page.goto(capture(f'{url}/{watch}'))
            page.wait_for_selector('body[data-ready]')
            expect(page.locator('h1')).to_have_text(title)
            # The replay must advance without input and reach the same result as the CPU run.
            expect(page.locator('#mode')).to_have_text('Cleared', timeout=90000)
            expect(page.locator('#tick')).to_have_text(f'Tick {end}')
            page.goto(capture(f'{url}/{play}'))
            page.wait_for_selector('body[data-ready]')
            expect(page.locator('#mode')).to_have_text('Live')
            page.keyboard.press('p')
            for key in ('Digit2', 'Digit3'):
                button = page.locator('#flat' if key == 'Digit2' else '#depth')
                # Pressing the view that is already shown draws nothing new.
                if button.get_attribute('aria-pressed') == 'true':
                    page.keyboard.press(key)
                    shown = frame_png(page)
                else:
                    shown = frame_after(page, lambda: page.keyboard.press(key))
                expect(button).to_have_attribute('aria-pressed', 'true')
                canvas = Image.open(io.BytesIO(shown))
                assert canvas.getcolors(32) is None, f'Blank {title} camera for {key}'
            print(f'{title} playable in both views, replay cleared at {end}.', flush=True)
            context.close()
        assert not any(errors), errors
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
