"""Check retained model transforms, immutable copies and GPU residency on SDL and WebGL."""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl


REST, PARENT, CHILD, UNDO, MIRROR, MOVE, HIDE, EMPTY, STATIC, PLACE = range(10)
# (Pose operation, number of distinct instance buffers to send.) A changed
# node always requires exactly 80 bytes, despite two materials and two passes.
STEPS = (
    (REST, 4), (REST, 0), (PARENT, 2), (PARENT, 0), (CHILD, 1), (CHILD, 0),
    (UNDO, 0), (MIRROR, 2), (MOVE, 1), (PLACE, 2), (PLACE, 0), (MOVE, 2),
    (HIDE, 0), (MOVE, 2), (STATIC, 2), (STATIC, 0), (MOVE, 2), (REST, 2),
    (EMPTY, 0), (REST, 4), (EMPTY, 0),
)
FRAMES = [mode for mode, _ in STEPS]
# Each primitive has six vertices, indices and secondary UVs. Every copy of
# the model shares both primitives, even when its transforms are independent.
MESH = [6*48, 6*4, 6*8]*2


def expected(mode):
    image = Image.new('RGB', (192, 96), 'blue')

    def card(x, y, mirrored=False):
        center = 96 + 16*x
        for delta, color in zip((-16, 0), ('lime', 'red') if mirrored else ('red', 'lime')):
            image.paste(color, (center + delta, y-8, center + delta + 16, y+8))

    if mode != EMPTY:
        card(4, 24)
        card(4, 72)
    # Independent world-space positions of the moving parent and child.
    if mode not in (HIDE, EMPTY):
        parent, child = {
            REST: (-4, -4), STATIC: (-4, -4), PARENT: (0, 0), CHILD: (0, -2),
            UNDO: (0, -2), MIRROR: (-1, 1), MOVE: (-1, -3), PLACE: (0, -2),
        }[mode]
        card(parent, 24, mode in (MIRROR, MOVE, PLACE))
        card(child, 72, mode in (MIRROR, MOVE, PLACE))
    return image


def check(folder, results, out, web):
    host = 'webgl' if web else 'sdl'
    resident = False
    shots = {}
    for i, ((mode, changed), data) in enumerate(zip(STEPS, results, strict=True)):
        source = io.BytesIO(base64.b64decode(data.pop('png'))) if web else folder / f'{i}.png'
        with Image.open(source) as image:
            assert image.size == (192, 96)
            rgb = image.convert('RGB')
            if out:
                image.save(out / f'{host}-{i:02}.png')
        diff = ImageChops.difference(rgb, expected(mode))
        assert max(peak for _, peak in diff.getextrema()) <= 2, (host, i, mode, diff.getbbox())
        if mode in shots:
            assert shots[mode].tobytes() == rgb.tobytes(), (host, i, 'repeated pose changed')
        shots[mode] = rgb

        nodes = 0 if mode == EMPTY else 2 if mode == HIDE else 4
        writes = [80]*changed + (MESH if nodes and not resident else [])
        resident = nodes > 0
        buffers = len(MESH) + nodes if resident else 0
        if web:
            assert data.pop('live') == buffers, (host, i, data)
            assert sorted(data.pop('writes')) == sorted(writes), (host, i, writes, data)
        counters = dict(buffers=buffers, bytes=sum(MESH)*resident + nodes*80,
                        upload=sum(writes) + (4 if not i else 0),  # one white atlas texel
                        draws=nodes*4, triangles=nodes*8)
        assert data == counters, (host, i, mode, counters, data)


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'pose', web=False, game=True)
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', *map(str, FRAMES)], cwd=native,
                                    env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
    check(native, [json.loads(line) for line in lines.splitlines()], out, web=False)
    build(browser, 'pose', web=True, game=True)
    results = webgl(browser, 'pose', {'poses': dict(frames=FRAMES)})
    check(browser, results['poses'], out, web=True)
    print(f'SDL and WebGL passed {len(STEPS)} retained pose frames, 80 bytes per moved node, zero for repeats.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and WebGL captures in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-pose-') as temp:
        run(Path(temp), args.out)
