"""Check Pelagic's animated mesh against a recording on both persistent GPU hosts."""
import base64
import functools
import hashlib
import http.server
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile
import threading

from PIL import Image, ImageChops, ImageStat
from playwright.sync_api import sync_playwright
from web_page import capture, errors as page_errors, launch

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'
SIZE = (640, 360)
TICKS = (0, 60, 120)


class QuietHandler(http.server.SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass


def difference(a, b):
    # Average 4x4 tiles to tolerate different sample coverage near silhouettes.
    # RMS keeps a missing wing significant even when most of the reef agrees.
    assert a.size == b.size == SIZE
    a, b = (image.resize((160, 90), Image.Resampling.BOX) for image in (a, b))
    return max(ImageStat.Stat(ImageChops.difference(a, b)).rms)


def browser_frames(url, frames):
    with sync_playwright() as pw:
        browser = launch(pw)
        page = browser.new_page(viewport=dict(width=SIZE[0], height=SIZE[1]))
        page.set_default_timeout(90000)
        errors = page_errors(page)
        page.goto(capture(url))
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        assert not page.locator('button:visible, header:visible, footer:visible').count()
        # The browser draws with the desktop's C# renderer, which streams the skinned vertices. Draw each tick
        # directly and read the frame back, independent of animation-frame scheduling.
        page.evaluate("""async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            const canvas = document.querySelector('canvas')
            window.sample = async delta => {
                if (delta < 0) game.Seek(0)
                else if (delta) game.Animate(delta)
                game.Draw(true, canvas.width / canvas.height, 0)
                return {image: await mantisRenderer.png(), frame: JSON.parse(game.Snapshot())}
            }
        }""")

        pictures = []
        previous = 0
        for tick in (*TICKS, 0):
            result = page.evaluate('delta => sample(delta)', tick - previous)
            assert result['frame'] == frames[tick], (tick, result['frame'])
            pictures.append(Image.open(io.BytesIO(base64.b64decode(result['image']))).convert('RGB'))
            previous = tick
        assert not errors, errors
        browser.close()

    assert difference(pictures[0], pictures[-1]) < .25, 'Rewind changed the pose'
    return pictures[:-1]


def check(folder):
    def cli(*args):
        return json.loads(subprocess.check_output(
            ['dotnet', CLI, *args, '--project', ROOT / 'samples/Pelagic'], cwd=ROOT, timeout=300,
            env=dict(os.environ, XDG_RUNTIME_DIR=str(folder))))

    cli('export', 'web', '--out', folder / 'web')
    rig = next(a for a in cli('check', '--no-build')['assets'] if a['Id'] == 'manta' and a['Kind'] == 'rig')
    assert all(rig['Clips'][clip] == 4 for clip in ('glide', 'stroke')) and rig['Bones'] > 1, rig
    recording = folder / 'run.json'
    run = cli('run', '--no-build', '--verify', '--expect-complete', '--save', recording)
    assert run['verified'] and run['succeeded'] and run['tick'] == 1440
    data = recording.read_bytes()
    trace = recording.rename(folder / (hashlib.sha256(data).hexdigest() + '.json'))
    frames = json.loads(data)['frames']
    assert frames[0]['state'] == frames[-1]['state'], 'Camera and pose must loop seamlessly'
    assert [frames[t]['state']['manta']['phase'] for t in TICKS] == [0, 1, 2]
    beats = [f['tick'] for f in frames if any(e['kind'] == 'wingbeat' for e in f['events'])]
    assert beats == list(range(240, 1441, 240)), beats
    print('Verified Pelagic rig, clips and 1440 headless ticks.', flush=True)

    settings = ['--from', trace, '--width', str(SIZE[0]), '--height', str(SIZE[1])]
    sequence = cli('sequence', *settings, '--tick', '0', '--until', '120', '--stride', '60', '--out', folder / 'frames')
    assert sequence['runId'] == run['runId'] and sequence['frames'] == len(TICKS)
    native = [Image.open(folder / 'frames' / f'{n:06d}.png').convert('RGB') for n in range(len(TICKS))]
    # A cold capture at the same tick must match the host that reused the mesh.
    cold = cli('capture', '--no-build', *settings, '--tick', '120', '--out', folder / 'cold.png')
    assert cold['state'] == frames[120]['state']
    assert difference(native[-1], Image.open(folder / 'cold.png').convert('RGB')) < .25, 'Stale SDL vertices'

    handler = functools.partial(QuietHandler, directory=str(folder))
    with http.server.ThreadingHTTPServer(('127.0.0.1', 0), handler) as server:
        threading.Thread(target=server.serve_forever, daemon=True).start()
        try:
            web = browser_frames(f'http://127.0.0.1:{server.server_port}/web/?tick=0&trace=../{trace.name}', frames)
        finally:
            server.shutdown()
    for tick, a, b in zip(TICKS, native, web):
        assert a.getcolors(256) is None and b.getcolors(256) is None, f'Blank frame at {tick}'
        error = difference(a, b)
        assert error < 7, f'Native/web RMS channel error {error:.2f} at tick {tick}'
        print(f'Tick {tick}: native/web RMS channel error {error:.2f} of 255')
    assert difference(native[0], native[-1]) > 10, 'No visible motion'
    print('Passed Pelagic pose, rewind and native/web render checks.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis-pelagic-') as directory:
        check(Path(directory))
