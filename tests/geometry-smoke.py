"""Check streamed geometry and in-place vertex edits on SDL and in the browser, on the same WebGPU renderer."""
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image

from render_probe import build, webgl


def run(root):
    native, browser = root / 'native', root / 'browser'
    build(native, 'geometry', web=False)
    # The fixture checks buffers, bytes, uploads and staging after every frame and saves the colored ones.
    subprocess.run(['dotnet', 'dist/Probe.dll'], cwd=native, check=True,
                   env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
    images = list(native.glob('*.png'))
    assert len(images) == 7, images
    for path in images:
        _, left, right = path.stem.split('-')
        with Image.open(path) as png:
            actual = [bytes(png.getpixel((x, 40))[:3]).hex() for x in (32, 96)]
            assert actual == [left, right], (path.name, actual)
    print('Passed SDL geometry streaming and vertex updates', flush=True)
    build(browser, 'geometry', web=True)
    checked = webgl(browser, 'geometry', {'stream': {}})['stream']
    assert len(checked) == 7, checked
    print(f'Passed web geometry streaming and vertex updates, {len(checked)} frames checked by pixel')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis-geometry-') as temp:
        run(Path(temp))
