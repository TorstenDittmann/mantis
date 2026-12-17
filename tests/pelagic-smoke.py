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

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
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


def browser_frames(url, rig, frames):
    with sync_playwright() as pw:
        browser = pw.chromium.launch(executable_path=os.environ.get('CHROMIUM_PATH'),
                                     args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport=dict(width=SIZE[0], height=SIZE[1]))
        page.set_default_timeout(90000)
        errors = []
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.goto(url)
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        assert not page.locator('button:visible, header:visible, footer:visible').count()
        # Inspect the vertex buffer actually bound for drawing. Comparing the
        # outermost vertices to the body in rig space removes camera and world
        # motion, so changing only the instance matrix cannot pass this check.
        page.evaluate("""async ({Vertices, Triangles}) => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const game = Mantis.Web.Program
            const canvas = document.querySelector('canvas')
            const gl = canvas.getContext('webgl2')
            const draw = gl.drawElementsInstanced.bind(gl)
            let wings
            gl.drawElementsInstanced = (...args) => {
                draw(...args)
                if (wings || args[1] !== Triangles * 3 || gl.getParameter(gl.FRAMEBUFFER_BINDING)) return
                const previous = gl.getParameter(gl.ARRAY_BUFFER_BINDING)
                const buffer = gl.getVertexAttrib(0, gl.VERTEX_ATTRIB_ARRAY_BUFFER_BINDING)
                const stride = gl.getVertexAttrib(0, gl.VERTEX_ATTRIB_ARRAY_STRIDE) / 4
                const v = new Float32Array(Vertices * stride)
                gl.bindBuffer(gl.ARRAY_BUFFER, buffer)
                gl.getBufferSubData(gl.ARRAY_BUFFER, 0, v)
                gl.bindBuffer(gl.ARRAY_BUFFER, previous)
                let left = 0, right = 0, sum = 0, count = 0
                for (let i = 0; i < v.length; i += stride) {
                    if (v[i] < v[left]) left = i
                    if (v[i] > v[right]) right = i
                    if (Math.abs(v[i]) < .5) { sum += v[i + 1]; count++ }
                }
                wings = [v[left + 1] - sum / count, v[right + 1] - sum / count]
            }
            window.sample = delta => {
                if (delta < 0) game.Seek(0)
                else if (delta) game.Animate(delta)
                wings = null
                game.Draw(true, canvas.width / canvas.height, 0)
                const image = canvas.toDataURL().split(',')[1]
                if (!wings || gl.getError() !== gl.NO_ERROR) throw Error('Missing manta vertex stream')
                return {image, wings, frame: JSON.parse(game.Snapshot())}
            }
        }""", rig)

        pictures, wings = [], []
        previous = 0
        for tick in (*TICKS, 0):
            result = page.evaluate('delta => sample(delta)', tick - previous)
            assert result['frame'] == frames[tick], (tick, result['frame'])
            pictures.append(Image.open(io.BytesIO(base64.b64decode(result['image']))).convert('RGB'))
            wings.append(result['wings'])
            previous = tick
        assert not errors, errors
        browser.close()

    assert wings[0] == wings[-1] and difference(pictures[0], pictures[-1]) < .25, 'Rewind changed the pose'
    assert all(up - down > 1 for up, down in zip(wings[0], wings[-2])), wings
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
            web = browser_frames(f'http://127.0.0.1:{server.server_port}/web/?tick=0&trace=../{trace.name}', rig, frames)
        finally:
            server.shutdown()
    for tick, a, b in zip(TICKS, native, web):
        assert a.getcolors(256) is None and b.getcolors(256) is None, f'Blank frame at {tick}'
        error = difference(a, b)
        assert error < 7, f'Native/web RMS channel error {error:.2f} at tick {tick}'
        print(f'Tick {tick}: native/web RMS channel error {error:.2f} of 255')
    assert difference(native[0], native[-1]) > 10, 'No visible motion'
    print('Passed Pelagic pose, rewind and native/WebGL render checks.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis-pelagic-') as directory:
        check(Path(directory))
