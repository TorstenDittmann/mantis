"""Check HDR exposure, tone mapping, grading and attachment formats on SDL and WebGL."""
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


def quad(bounds, rgb, layer='room', alpha=1):
    return dict(Layer=layer, Bounds=bounds, Color=(*rgb, alpha))


# Include both sides of the sRGB decode knee (10,11) and the output transfer
# knee after tone mapping. A white display clips all four panes in legacy mode.
WIDTH, HEIGHT = 320, 192
RAMP = bytes([0, 1, 5, 8, 9, 10, 11, 12, 15, 24, 32, 46, 51, 64, 96, 128, 160, 192, 224, 255])
SUN, TINT = 1.25, (.37, .71, .92)
PANE = (3.1, 2.5, 1.8)
QUADS = [
    quad((0, 0, WIDTH, 24), (1, 1, 1), 'ramp'),
    quad((0, 24, WIDTH, 174), (.031, .019, .013)),
    quad((0, 174, WIDTH, 188), (.014, .009, .008)),
    quad((44, 40, 276, 157), (.008, .006, .004)),
    quad((40, 157, 280, 161), (.071, .045, .022)),
    quad((51, 47, 157, 96), (1.1, 1.3, 1.6)),
    quad((163, 47, 269, 96), (1.9, 2.4, 2.8)),
    quad((51, 102, 157, 150), (6.9, 6.5, 5.6)),
    quad((163, 102, 269, 150), PANE),
    quad((163, 132, 269, 150), (.05, .29, .72), 'glass', .5),
    quad((8, 32, 70, 44), (.03, .12, .14), 'hud'),
    quad((11, 35, 53, 41), (.22, .91, .76), 'hud'),
    quad((55, 35, 67, 41), (1, .66, .17), 'hud'),
    quad((151, 98, 169, 100), (1, .79, .26), 'hud'),
    quad((159, 90, 161, 108), (1, .79, .26), 'hud')
]
SHOTS = [('legacy', None, False), ('low', -2, False), ('high', 1.25, False), ('grade', -2, True),
         ('zero', 0, False), ('legacy-grade', None, True), ('off', None, False), ('restored', -2, False)]
STUDY = dict(Width=WIDTH, Height=HEIGHT, Ramp=base64.b64encode(RAMP).decode(), Sun=SUN, Tint=TINT, Quads=QUADS,
             Shots=[dict(Stops=s, Grade=g) for _, s, g in SHOTS])


def decode(byte):
    x = byte/255
    return x/12.92 if x <= .04045 else ((x+.055)/1.055)**2.4


def encode(x):
    x = min(1, max(0, x))
    return 12.92*x if x <= .0031308 else 1.055*x**(1/2.4) - .055


def reference(stops, grade):
    # RGB arithmetic remains double precision until the final byte conversion.
    def component(index, radiance, alpha):
        tint = TINT[index] if grade else 1
        front, back = SUN*radiance, SUN*PANE[index]
        if stops is None:
            # The original RGBA8 path blends and tints already-encoded RGB.
            return round(255*tint*(alpha*encode(front) + (1-alpha)*encode(back)))
        # The transparent strip overlays the lower right pane. Its source and
        # destination must blend in scene-linear space before exposure.
        x = max(0, alpha*front + (1-alpha)*back) * 2**stops
        curve = (2.51*x*x + .03*x) / (2.43*x*x + .59*x + .14)
        return round(255 * encode(tint * min(1, curve)))

    def pixel(color, alpha=1):
        return tuple(component(i, v, alpha) for i, v in enumerate(color)) + (255,)

    image = Image.new('RGBA', (WIDTH, HEIGHT), (0, 0, 0, 96))
    for q in QUADS:
        rgb, alpha = q['Color'][:3], q['Color'][3]
        if q['Layer'] == 'ramp':
            dx = WIDTH // len(RAMP)
            for i, b in enumerate(RAMP):
                image.paste(pixel([decode(b)]*3), (i*dx, 0, (i+1)*dx, 24))
        else:
            color = tuple(round(v*255) for v in q['Color']) if q['Layer'] == 'hud' else pixel(rgb, alpha)
            image.paste(color, q['Bounds'])
    return image


def check_targets(data, label, quality, native, status, post):
    active, ms = status == 'active', data['samples']
    assert data['status'] == status and data['format'] == ('rgba16f' if active else 'rgba8'), (label, data)
    assert data['post'] == post, (label, data)
    if status == 'fallback':
        assert isinstance(data['reason'], str) and data['reason'].strip(), (label, data)
    else:
        assert data['reason'] is None, (label, data)
    assert ms >= 1 and (ms == 1 or quality == 'cinematic'), (label, data)
    # Color and depth are separate. An MSAA path also retains one single-sample
    # texture for the resolve. WebGL excludes the browser's default framebuffer.
    color = 8 if active else 4
    if native:
        count = 2 + int(post) + (2 if ms > 1 else 0)
        per_pixel = 8 + (color if post else 0) + ((color + 4)*ms if ms > 1 else 0)
    elif post:
        count = 3 if ms > 1 else 2
        per_pixel = (color + 4)*ms + (color if ms > 1 else 0)
    else:
        count = per_pixel = 0
    shadow = 1024 if quality == 'review' else 2048
    total = WIDTH*HEIGHT*per_pixel + 4*shadow**2
    assert data['count'] == count+1 and data['bytes'] == total, (label, data, total)


def check(frames, name, quality, out, native=None, fallback=False):
    errors, samples, previous = [], set(), {}
    for i, (data, (shot, stops, grade)) in enumerate(zip(frames, SHOTS, strict=True)):
        label = f'{name}-{shot}'
        source = native / f'{i}.png' if native else io.BytesIO(base64.b64decode(data.pop('png')))
        status = 'off' if stops is None else 'fallback' if fallback else 'active'
        check_targets(data, label, quality, bool(native), status, stops is not None or grade)
        if status == 'active':
            samples.add(data['samples'])
        expected = reference(None if fallback else stops, grade)
        with Image.open(source) as actual:
            assert actual.size == expected.size, (label, actual.size)
            if out:
                actual.save(out / f'{label}.png')
                if name == 'sdl-review':
                    expected.save(out / f'reference-{shot}.png')
            # The browser canvas is opaque. Native PNGs also probe alpha in
            # the uncovered four-pixel strip at the foot of the room.
            mode = 'RGBA' if native else 'RGB'
            capture = actual.convert(mode)
            # Require bit-for-bit stability across exposure and profile changes.
            hud = capture.crop((8, 32, 70, 44)).tobytes()
            assert hud == previous.setdefault('hud', hud), label
            if shot in ('legacy', 'low'):
                previous[shot] = capture.tobytes()
            elif shot in ('off', 'restored'):
                assert capture.tobytes() == previous['legacy' if shot == 'off' else 'low'], label
            diff = ImageChops.difference(expected.convert(mode), capture)
            worst = max(high for _, high in diff.getextrema())
            if worst > 2:
                p = next((x, y) for y in range(HEIGHT) for x in range(WIDTH)
                         if max(diff.getpixel((x, y))) == worst)
                raise AssertionError((label, p, expected.getpixel(p), actual.getpixel(p)))
            errors.append(worst)
    # This probe targets the Linux software drivers used in CI. Require a real
    # multisample HDR resolve in the cinematic run, alongside single sampling.
    if quality == 'cinematic':
        assert min(samples) > 1, (name, samples)
    print(f'{name}: {len(frames)} frames, HDR samples {sorted(samples)}, max error {max(errors)}/255', flush=True)


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'hdr', web=False)
    requests = {}
    for quality in ('review', 'cinematic'):
        output = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality], cwd=native,
                                         input=json.dumps(STUDY).encode(), timeout=90,
                                         env=dict(os.environ, XDG_RUNTIME_DIR=str(root)))
        check([json.loads(line) for line in output.splitlines()], 'sdl-'+quality, quality, out, native)
        requests['webgl-'+quality] = dict(quality=quality, study=STUDY, fallback=False)
    requests['webgl-fallback'] = dict(quality='review', study=STUDY, fallback=True)
    build(browser, 'hdr', web=True)
    for name, frames in webgl(browser, 'hdr', requests).items():
        check(frames, name, requests[name]['quality'], out, fallback=requests[name]['fallback'])


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep reference and host PNGs in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-hdr-') as temp:
        run(Path(temp), args.out)
