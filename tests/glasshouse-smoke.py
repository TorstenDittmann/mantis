"""Compare the Glasshouse CPU replay and render graph to a local or hosted WebGL export."""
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
from urllib.parse import urlsplit

from PIL import Image, ImageChops
from playwright.sync_api import expect, sync_playwright


ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
STAGES = ['shadow', 'opaque', 'transparent', 'postProcess', 'hud']


def cpu_reference():
    def invoke(command, *options):
        args = ['dotnet', CLI, command, '--project', 'samples/Glasshouse', *options]
        return json.loads(subprocess.check_output(args, cwd=ROOT, timeout=240))

    info = invoke('check')
    assert info['scenario'] == 'Glasshouse' and info['replayTicks'] == 960, info
    nodes = info['renderGraph']['3d']
    assert nodes == info['renderGraph']['2d'], info['renderGraph']
    assert [node['stage'] for node in nodes] == STAGES, nodes
    available = {'geometry', 'atlas'}
    for node in nodes:
        assert set(node['reads']) <= available and node['writes'], node
        available.update(node['writes'])
    assert {'opaqueColor', 'worldDepth'} <= set(nodes[2]['reads']), nodes
    assert 'transparentColor' in nodes[3]['reads'] and 'gradedColor' in nodes[4]['reads'], nodes
    replay = invoke('run', '--no-build', '--trace', '--verify', '--expect-complete')
    assert replay['verified'] and replay['completed'] and replay['tick'] == 960
    frames = replay['frames']
    assert frames[0]['state'] == frames[-1]['state'] != frames[480]['state']
    return frames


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
        raise SystemExit(f'Expected a Glasshouse web export in {folder}')
    handler = functools.partial(QuietHandler, directory=str(folder.resolve()))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            yield f'http://127.0.0.1:{server.server_port}/'
        finally:
            server.shutdown()


def pixels(page, tick):
    # At 640 x 360 each logical viewfinder unit covers one canvas pixel.
    image = Image.open(io.BytesIO(page.screenshot())).convert('RGB')
    assert image.size == (640, 360)
    interior = image.crop((40, 40, 600, 320))
    assert interior.getcolors(512) is None, f'Missing lit scene at tick {tick}'
    # Ivory at 86% opacity over any background. The world tint changes between
    # these two frames, but must never be applied to the HUD.
    marks = [(320, y) for y in range(18, 24)]
    for x, dx in ((18, 1), (621, -1)):
        for y, dy in ((18, 1), (341, -1)):
            marks.extend((x + dx*i, y) for i in range(1, 13))
            marks.extend((x, y + dy*i) for i in range(1, 13))
    for xy in marks:
        rgb = image.getpixel(xy)
        assert all(.86*c - 3 <= v <= .86*c + .14*255 + 3
                   for c, v in zip((255, 241, 206), rgb)), (tick, xy, rgb)
    return interior


def check(url, frames):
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
            expect(page).to_have_title('Glasshouse')
            assert not page.locator('header:visible, footer:visible, button:visible, .notice:visible').count()
            assert page.locator('canvas').bounding_box() == dict(x=0, y=0, width=640, height=360)
            assert wasm and not errors, errors
            if tick is None:
                page.wait_for_function('''first => window.mantisProfile.frame > first.frame &&
                    window.mantisProfile.tick !== first.tick''', arg=page.evaluate('window.mantisProfile'))
            snapshot, profile, shown = page.evaluate("""async () => {
                const runtime = getDotnetRuntime(0)
                const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
                const gl = document.querySelector('canvas').getContext('webgl2')
                if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('WebGL draw failed')
                return [JSON.parse(Mantis.Web.Program.Snapshot()), window.mantisProfile, +document.body.dataset.tick]
            }""")
            assert profile['stages'] == STAGES and profile['tick'] == shown, profile
            if tick is not None:
                assert shown == tick and snapshot == frames[tick], (shown, snapshot, frames[tick])
                return pixels(page, tick)
            assert snapshot['tick'] == shown

        start, approach = visit(0), visit(480)
        changed = sum(ImageChops.difference(start, approach).convert('L').histogram()[20:])
        assert changed > start.width * start.height // 8, f'Only {changed} scene pixels changed'
        visit()
        assert not errors, errors
        browser.close()
    print('Passed Glasshouse CPU replay, five render stages, WebGL frames, HUD and autoplay.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    target = parser.add_mutually_exclusive_group()
    target.add_argument('folder', type=Path, nargs='?', default=ROOT / 'artifacts/glasshouse')
    target.add_argument('--url', help='Deployed Glasshouse web export')
    args = parser.parse_args()
    with site(args.folder, args.url) as base:
        check(base, cpu_reference())
