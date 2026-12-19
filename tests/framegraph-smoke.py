"""Exercise every frame graph stage on SDL GPU and WebGL with live attachment accounting."""
import json
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image

from render_probe import build, webgl

LIGHT, ALPHA, POST, HUD = 1, 2, 4, 8
ALL = LIGHT | ALPHA | POST | HUD
# Toggle each attachment independently. Repeat a fully enabled frame, resize
# while everything is live, then shrink back to a single opaque pass.
CASES = [(120, 80, f) for f in (0, POST, ALPHA | HUD, ALPHA | POST | HUD, ALL, ALL)]
CASES += [(192, 112, f) for f in (ALL, ALL ^ POST, ALL, ALL ^ LIGHT, ALPHA | HUD, LIGHT, 0)]
CASES += [(120, 80, 0)]
PRESETS = ('review', 'cinematic')


def points(width, height):
    return [((2*i + 1) * width // 12, height // 4) for i in range(6)] + [(width // 12, 3*height // 4)]


def pixels(actual, flags, native, context):
    blue = (0, 0, 255)
    row = [blue, blue, blue, blue, blue, (204, 102, 51), (255, 0, 255)]
    if flags & ALPHA:
        row[2:4] = [(128, 0, 128), (64, 128, 64)]
    if flags & HUD:
        row[4] = (255, 204, 51)
    for i, (pixel, expected) in enumerate(zip(actual, row, strict=True)):
        hud = i == 4 and flags & HUD
        # Emissive surfaces still receive the lit shader's shoulder and vignette.
        tolerance = 18 if flags & LIGHT and i != 5 and not hud else 2
        scale = (.25, .5, .75) if flags & POST and not hud else (1, 1, 1)
        for v, channel, factor in zip(pixel[:3], expected, scale):
            assert abs(v - channel*factor) <= tolerance*factor + 1, (context, i, pixel, expected, factor)
        # WebGL presents an opaque default framebuffer. SDL captures actual RGBA.
        alpha = 64 if native and i == 5 else 255
        assert abs(pixel[3] - alpha) <= 1, (context, i, pixel, alpha)


def breakdown(result, context, native, flags, index):
    # Each batch draws two instances of a quad, including one clipped offscreen.
    # Shadow draws reuse the opaque buffers. Post uses a generated fullscreen triangle.
    passes = {'shadow': [2, 8] if flags & LIGHT else [0, 0], 'opaque': [2, 8],
              'transparent': [3, 12] if flags & ALPHA else [0, 0],
              'postprocess': [1, 1] if flags & POST else [0, 0], 'hud': [1, 4] if flags & HUD else [0, 0],
              # Views, the atmosphere, motion and occlusion are covered by views-smoke.py,
              # atmosphere-smoke.py, temporal-smoke.py and reflections-smoke.py.
              'depth': [0, 0], 'views': [0, 0], 'atmosphere': [0, 0], 'motion': [0, 0],
              'occlusion': [0, 0]}
    assert result['passes'] == passes, context
    assert [s.lower() for s in result['stages']] == [s for s, (count, _) in passes.items() if count], context
    assert result['draws'] == sum(count for count, _ in passes.values()), context
    assert result['triangles'] == sum(n for _, n in passes.values()), context
    batches = sum(passes[s][0] for s in ('opaque', 'transparent', 'hud'))
    geometry = batches * (4*48 + 6*4 + 2*80)
    # Same flags reuse the same geometry even when the targets resize.
    uploaded = 0 if index and CASES[index-1][2] == flags else geometry
    if index == 0:
        uploaded += 4  # Atlas.White uploaded once.
    assert result['atlas'] == 4 and result['geometry'] == geometry and result['uploaded'] == uploaded, context
    if not native:
        camera = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1]
        if flags & POST:
            camera[12:14] = [.03125, -.0625]
        assert result['matrix'] == camera, context


def check(results, quality, native):
    previous = set()
    released = 0
    for i, ((w, h, flags), result) in enumerate(zip(CASES, results, strict=True)):
        context = ('SDL' if native else 'WebGL', quality, i, (w, h, flags), result)
        breakdown(result, context, native, flags, i)
        pixels(result['pixels'], flags, native, context)
        samples = result['samples']
        assert samples == 1 or (quality == 'cinematic' and samples > 1), context
        # Name each live allocation by role, size and samples. A shadow map survives
        # viewport changes, while all window-sized storage must be replaced.
        active = set()
        if flags & LIGHT:
            side = 1024 if quality == 'review' else 2048
            active.add(('shadow', side, side, 1))
        if native:
            active.update([('color', w, h, 1), ('depth', w, h, 1)])
            if flags & LIGHT and samples > 1:
                active.update([('msColor', w, h, samples), ('msDepth', w, h, samples)])
        else:
            fbos = int(bool(flags & LIGHT))
            if flags & POST:
                fbos += 1 + (samples > 1)
                active.add(('depth', w, h, samples))
                if samples > 1:
                    active.add(('msColor', w, h, samples))
            assert result['fbos'] == fbos, context
        if flags & POST:
            active.add(('world', w, h, 1))
        released += len(previous - active)
        assert result['targets'] == len(active) and result['releases'] == released, (context, active, released)
        assert result['targetBytes'] == sum(4*x*y*n for _, x, y, n in active), (context, active)
        previous = active
    samples = max(r['samples'] for r in results)
    print('SDL' if native else 'WebGL', quality, f'{samples}x, {len(results)} frames, {released} releases', flush=True)


def desktop(folder, quality):
    args = [','.join(map(str, case)) for case in CASES]
    env = dict(os.environ, XDG_RUNTIME_DIR=str(folder.parent), MANTIS_VIDEO_DRIVER='x11')
    lines = subprocess.check_output(['xvfb-run', '-a', 'dotnet', 'dist/Probe.dll', quality, *args],
                                    env=env, cwd=folder, timeout=90).splitlines()
    frames = [json.loads(line) for line in lines]
    for i, ((w, h, _), result) in enumerate(zip(CASES, frames, strict=True)):
        with Image.open(folder / f'{i}.png') as image:
            assert image.size == (w, h), (i, image.size, w, h)
            result['pixels'] = [image.getpixel(p) for p in points(w, h)]
    check(frames, quality, native=True)
    return frames


def browser(folder, captures):
    frames = [(w, h, f, points(w, h)) for w, h, f in CASES]
    requests = {quality: dict(quality=quality, frames=frames) for quality in PRESETS}
    for quality, results in webgl(folder, 'framegraph', requests).items():
        check(results, quality, native=False)
        for i, (sdl, web) in enumerate(zip(captures[quality], results, strict=True)):
            for a, b in zip(sdl['pixels'], web['pixels']):
                assert max(abs(a[c] - b[c]) for c in range(3)) <= 3, (quality, i, a, b)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis-framegraph-') as temp:
        root = Path(temp)
        build(root / 'native', 'framegraph', web=False)
        captures = {quality: desktop(root / 'native', quality) for quality in PRESETS}
        build(root / 'browser', 'framegraph', web=True)
        browser(root / 'browser', captures)
