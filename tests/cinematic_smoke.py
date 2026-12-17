"""Verify a cinematic project and compare a local or hosted export against its CPU replay."""
import argparse
from contextlib import contextmanager
import functools
import http.server
import io
import json
import os
from pathlib import Path
import subprocess
import threading
from typing import NamedTuple
from urllib.parse import urlsplit

from PIL import Image
from playwright.sync_api import expect, sync_playwright


ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'


def cpu_reference(title, period, stages):
    def invoke(command, *options):
        args = ['dotnet', CLI, command, '--project', f'samples/{title}', *options]
        return json.loads(subprocess.check_output(args, cwd=ROOT, timeout=240))

    info = invoke('check')
    assert info['scenario'] == title and info['replayTicks'] == period, info
    nodes = info['renderGraph']['3d']
    assert nodes == info['renderGraph']['2d'], info['renderGraph']
    assert [node['stage'] for node in nodes] == stages, nodes
    available = {'geometry', 'atlas'}
    for node in nodes:
        assert set(node['reads']) <= available and node['writes'], node
        available.update(node['writes'])
    replay = invoke('run', '--no-build', '--trace', '--verify', '--expect-complete')
    assert replay['verified'] and replay['completed'] and replay['tick'] == period
    frames = replay['frames']
    assert len(frames) == period + 1
    assert frames[0]['state'] == frames[-1]['state'] != frames[period // 2]['state']
    return info, frames


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


@contextmanager
def site(folder, url):
    if url:
        link = urlsplit(url)
        if link.scheme not in ('http', 'https') or not link.netloc:
            raise SystemExit('Expected an HTTP or HTTPS export URL.')
        yield link._replace(query='', fragment='').geturl()
        return
    if not (folder / 'index.html').is_file():
        raise SystemExit(f'Expected a web export in {folder}')
    handler = functools.partial(QuietHandler, directory=str(folder.resolve()))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            yield f'http://127.0.0.1:{server.server_port}/'
        finally:
            server.shutdown()


class View(NamedTuple):
    image: Image.Image
    profile: dict
    extensions: list[str]


def browser_views(url, title, frames, stages, ticks=None):
    errors, wasm = [], []

    def response(r):
        if r.status >= 400:
            errors.append(f'{r.status} {r.url}')
        elif r.ok and urlsplit(r.url).path.endswith('.wasm'):
            wasm.append(r.url)
            if r.headers.get('content-type', '').split(';')[0].strip().lower() != 'application/wasm':
                errors.append(f'Unexpected WASM MIME for {r.url}')

    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                    args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 640, 'height': 360}, device_scale_factor=1)
        page.set_default_timeout(90000)
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.on('response', response)
        page.on('requestfailed', lambda r: errors.append(f'{r.failure} {r.url}'))

        def visit(tick=None):
            page.goto(url + '?quality=review&profile=1' + (f'&tick={tick}' if tick is not None else ''))
            page.wait_for_selector('body[data-ready], #notice.error')
            assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
            expect(page).to_have_title(title)
            assert not page.locator('header:visible, footer:visible, button:visible, .notice:visible').count()
            assert page.locator('canvas').bounding_box() == dict(x=0, y=0, width=640, height=360)
            assert wasm and not errors, errors
            if tick is None:
                page.wait_for_function('''first => window.mantisProfile.frame > first.frame &&
                    window.mantisProfile.tick !== first.tick''', arg=page.evaluate('window.mantisProfile'))
            snapshot, profile, shown, extensions = page.evaluate("""async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                const gl = document.querySelector('canvas').getContext('webgl2')
                if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('WebGL draw failed')
                return [JSON.parse(Mantis.Web.Program.Snapshot()), window.mantisProfile,
                        +document.body.dataset.tick, gl.getSupportedExtensions()]
            }""")
            assert profile['stages'] == stages and profile['tick'] == shown, profile
            if tick is not None:
                assert shown == tick and snapshot == frames[tick], (shown, snapshot, frames[tick])
                image = Image.open(io.BytesIO(page.screenshot())).convert('RGB')
                assert image.size == (640, 360)
                return View(image, profile, extensions)
            assert snapshot['tick'] == shown

        views = tuple(visit(tick) for tick in ticks or (0, (len(frames) - 1) // 2))
        visit()
        assert not errors, errors
        browser.close()
        return views


def exercise(title, period, stages, ticks=None):
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=f'Compare {title} CPU replay and render graph to a WebGL export.')
    target = parser.add_mutually_exclusive_group()
    target.add_argument('folder', type=Path, nargs='?', default=ROOT / 'artifacts' / title.lower())
    target.add_argument('--url', help=f'Deployed {title} web export')
    args = parser.parse_args()
    with site(args.folder, args.url) as base:
        info, frames = cpu_reference(title, period, stages)
        views = browser_views(base, title, frames, stages, ticks)
    return info, frames, *views
