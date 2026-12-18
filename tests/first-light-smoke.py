"""Check the First Light replay on the CPU and the same tick in its WebGL export."""
import argparse
import io
import json
import os
from pathlib import Path
import subprocess

from PIL import Image
from playwright.sync_api import sync_playwright

from cinematic_smoke import site

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
STAGES = ['shadow', 'depth', 'opaque', 'transparent', 'atmosphere', 'motion', 'postProcess']
TICK = 120


def mantis(*args):
    return json.loads(subprocess.check_output(['dotnet', CLI, *args, '--project', ROOT / 'samples/FirstLight'],
                                              cwd=ROOT, timeout=600))


def main():
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path, nargs='?', default=ROOT / 'artifacts/first-light')
    args = parser.parse_args()

    info = mantis('check')
    assert info['scenario'] == 'First Light' and info['replayTicks'] == 2160, info
    assert [node['stage'] for node in info['renderGraph']['3d']] == STAGES, info['renderGraph']
    surfaces = {item['surface'] for item in info['shaderMaterials']['3d']['materials']}
    assert {'sky', 'ground', 'bark', 'steel', 'wool', 'hair', 'rock', 'water'} <= surfaces, surfaces
    replay = mantis('run', '--no-build', '--trace', '--verify')
    frames = replay['frames']
    # The film never completes. The camera holds on the sunrise while the cloth keeps moving.
    assert replay['verified'] and not replay['completed'] and replay['tick'] == 2160, replay
    assert frames[0]['state']['dawn'] == 0 and frames[-1]['state']['dawn'] == 1

    errors = []
    with site(args.folder, None) as url, sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                    args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 640, 'height': 360}, device_scale_factor=1)
        page.set_default_timeout(300000)
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.goto(f'{url}?quality=review&profile=1&tick={TICK}')
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        snapshot, profile = page.evaluate("""async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            const gl = document.querySelector('canvas').getContext('webgl2')
            if (gl.isContextLost() || gl.getError() !== gl.NO_ERROR) throw Error('WebGL draw failed')
            return [JSON.parse(Mantis.Web.Program.Snapshot()), window.mantisProfile]
        }""")
        assert profile['stages'] == STAGES and profile['tick'] == TICK, profile
        assert snapshot == frames[TICK], (snapshot, frames[TICK])
        image = Image.open(io.BytesIO(page.screenshot())).convert('RGB')
        browser.close()
    assert not errors, errors
    # Forest, sky, mist and pollen: a lit frame has far more than a few hundred colours.
    assert image.getcolors(4096) is None, 'Expected a detailed forest frame'
    sky = image.crop((260, 40, 380, 120)).resize((1, 1), Image.Resampling.BOX).getpixel((0, 0))
    assert sky[2] > sky[0] and sum(sky) > 150, f'Expected a pale blue dawn sky, got {sky}'
    print(f'Passed First Light CPU replay and WebGL tick {TICK} with {len(surfaces)} surface functions.')


if __name__ == '__main__':
    main()
