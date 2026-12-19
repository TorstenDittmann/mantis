"""Check the First Light replay on the CPU and the same tick in its web export."""
import argparse
import io
import json
from pathlib import Path
import subprocess

from PIL import Image, ImageChops, ImageStat
from playwright.sync_api import sync_playwright
from web_page import frame, frame_after, launch

from cinematic_smoke import site

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
# No temporal anti-aliasing, so no motion stage: it would draw the forest a third time.
# Screen-space occlusion adds its own stage after the depth prepass. The falls splat into the
# accumulation layer, and their resolve function turns it into water before the fog.
STAGES = ['shadow', 'depth', 'occlusion', 'opaque', 'transparent', 'accumulate', 'resolve', 'atmosphere', 'postProcess']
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
        browser = launch(p)
        page = browser.new_page(viewport={'width': 640, 'height': 360}, device_scale_factor=1)
        page.set_default_timeout(300000)
        page.on('pageerror', lambda e: errors.append(str(e)))
        page.on('console', lambda m: m.type == 'error' and m.text.startswith('WebGPU:') and errors.append(m.text))
        # capture=1 keeps the frame readable, as headless browsers cannot read a WebGPU canvas.
        page.goto(f'{url}?quality=review&profile=1&capture=1&tick={TICK}')
        page.wait_for_selector('body[data-ready], #notice.error')
        assert not page.locator('#notice.error').count(), page.locator('#notice').inner_text()
        snapshot, profile = page.evaluate("""async () => {
            const runtime = getDotnetRuntime(0)
            const { Mantis } = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)
            return [JSON.parse(Mantis.Web.Program.Snapshot()), window.mantisProfile]
        }""")
        assert profile['stages'] == STAGES and profile['tick'] == TICK, profile
        assert snapshot == frames[TICK], (snapshot, frames[TICK])
        image = frame(page)
        assert image.size == (640, 360), image.size
        # Viewers may drag to orbit a film's camera. The pinned frame redraws for each gesture,
        # the tick stays put, and a double-click returns to the film's camera.
        box = page.locator('canvas').bounding_box()
        x, y = box['x'] + box['width'] / 2, box['y'] + box['height'] / 2

        def drag():
            page.mouse.move(x, y)
            page.mouse.down()
            page.mouse.move(x + 120, y + 20, steps=6)
            page.mouse.up()
        turned = Image.open(io.BytesIO(frame_after(page, drag))).convert('RGB')
        back = Image.open(io.BytesIO(frame_after(page, lambda: page.mouse.dblclick(x, y)))).convert('RGB')
        assert page.evaluate("document.body.dataset.tick") == str(TICK)
        browser.close()
    def change(a, b):
        return sum(ImageStat.Stat(ImageChops.difference(a, b)).mean) / 3
    assert change(image, turned) > 8, f'Dragging should turn the camera, changed {change(image, turned):.1f}'
    assert change(image, back) < 1, f'Double-click should restore the camera, changed {change(image, back):.1f}'

    assert not errors, errors
    # Forest, sky, mist and pollen: a lit frame has far more than a few hundred colours.
    assert image.getcolors(4096) is None, 'Expected a detailed forest frame'
    sky = image.crop((260, 40, 380, 120)).resize((1, 1), Image.Resampling.BOX).getpixel((0, 0))
    assert sky[2] > sky[0] and sum(sky) > 150, f'Expected a pale blue dawn sky, got {sky}'
    print(f'Passed First Light CPU replay and browser tick {TICK} with {len(surfaces)} surface functions.')


if __name__ == '__main__':
    main()
