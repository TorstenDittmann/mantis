"""Check ambient occlusion, reflection probes and screen-space reflections on the desktop and in the browser.

A red lamp post stands on a mirror or wet stone floor in front of a wall with a glass pane. A gray
block shows contact occlusion, and a metal panel sits where a warm and a cool probe meet. The
shots check contact detail, mirror geometry, the offscreen fallback, disocclusion after an
occluder moves, history resets, a probe transition, HDR and a pan with TAA, then compare hosts.
"""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile

import numpy as np
from PIL import Image

from render_probe import build, webgl

WIDTH, HEIGHT = 320, 180
A = dict(Eye=[0, 1.6, 4], Target=[0, .4, -4])
# Pitched down so the post is above the image while the far end of its reflection is not.
B = dict(Eye=[0, 2.5, 6], Target=[0, 2.5 - .682, 6 - .731])
GREEN = [0, 1.2, -1.2]


def shot(name, camera=A, occlusion=False, reflections=False, probes=False, shift=0., occluder=None,
         mirror=True, hdr=False, seek=False, temporal=False):
    return dict(Name=name, **camera, Occlusion=occlusion, Reflections=reflections, Probes=probes,
                ProbeShift=shift, Occluder=occluder, Mirror=mirror, Hdr=hdr, Seek=seek, Temporal=temporal)


SHIFTS = [-2.5, -2.2, -1.75, -1.5, -1.25, -1, -.75, -.3, 0]
PAN = [dict(Eye=[x, 1.6, 4], Target=[x * .6, .4, -4]) for x in (-2.5, -1.5, -.5, .5, 1.5, 2.5)]
SHOTS = ([
    shot('base'),
    shot('occlusion', occlusion=True),
    shot('trace-reset', reflections=True),
    shot('trace', reflections=True),
    shot('seek', reflections=True, seek=True),
    shot('trace-again', reflections=True),
    shot('offscreen-off', B),
    shot('offscreen-reset', B, reflections=True),
    shot('offscreen', B, reflections=True),
    shot('hidden-a', reflections=True, occluder=GREEN),
    shot('hidden', reflections=True, occluder=GREEN),
    shot('revealed', reflections=True),
    shot('revealed-again', reflections=True),
] + [shot(f'probe{i}', probes=True, shift=s) for i, s in enumerate(SHIFTS)] + [
    shot('hdr-reset', reflections=True, hdr=True),
    shot('hdr', reflections=True, hdr=True),
    shot('hdr-off', hdr=True),
] + [shot(f'pan{i}', camera, occlusion=True, reflections=True, probes=True, mirror=False, hdr=True,
          temporal=True) for i, camera in enumerate(PAN)])
STUDY = dict(Width=WIDTH, Height=HEIGHT, Shots=SHOTS)


def decode(c):
    c = np.asarray(c, dtype=float) / 255
    return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def box(image, bounds, inset=2):
    x0, y0, x1, y1 = (int(round(v)) for v in bounds)
    return image[y0 + inset:y1 - inset, x0 + inset:x1 - inset]


def at(image, point, r=1):
    x, y = (int(round(v)) for v in point)
    return image[y - r:y + r + 1, x - r:x + r + 1].reshape(-1, 3).mean(axis=0)


def below(report):
    """The mirror image's bounds without the rows the post itself reaches."""
    x0, y0, x1, y1 = report['Mirror']
    return [x0, max(y0, report['Pillar'][3]), x1, y1]


def red(region):
    """Pixels where the post's red dominates."""
    return (region[..., 0] > region[..., 1] + 40) & (region[..., 0] > region[..., 2] + 40)


def check(frames, name, out):
    images, reports, status = {}, {}, {}
    for (shot_name, frame) in zip((s['Name'] for s in SHOTS), frames, strict=True):
        with Image.open(frame['source']) as image:
            pixels = np.asarray(image.convert('RGB'), dtype=float)
            if out:
                image.save(out / f'{name}-{shot_name}.png')
        assert np.isfinite(pixels).all()
        images[shot_name], reports[shot_name], status[shot_name] = pixels, frame['report'], frame['status']

    # Status and history resets.
    assert status['base']['occlusion'] == 'off' and status['base']['reflections'] == 'off', status['base']
    assert status['occlusion']['occlusion'] == 'active' and status['occlusion']['samples'] > 0, status['occlusion']
    for reset in ('trace-reset', 'seek', 'offscreen-reset', 'hdr-reset'):
        assert status[reset]['reflections'] == 'reset', (name, reset, status[reset])
    for traced in ('trace', 'trace-again', 'offscreen', 'hidden', 'revealed', 'revealed-again', 'hdr'):
        assert status[traced]['reflections'] == 'active', (name, traced, status[traced])
        assert status[traced]['steps'] > 0, status[traced]
    assert status['seek']['reason'] == 'request', (name, status['seek'])
    assert status['probe0']['probes'] == 2 and status['base']['probes'] == 0, status['probe0']

    # Contact occlusion: the floor beside the block darkens, open floor and the block's top do not.
    base, occluded, report = images['base'], images['occlusion'], reports['base']
    contact = at(base, report['Points']['contact']) - at(occluded, report['Points']['contact'])
    assert contact.mean() >= 4, (name, 'contact', contact)
    for point in ('open', 'top', 'wall'):
        change = np.abs(at(base, report['Points'][point]) - at(occluded, report['Points'][point]))
        assert change.max() <= 2, (name, point, change)

    # A reset frame draws exactly like a frame without reflections.
    for reset, reference in (('trace-reset', 'base'), ('seek', 'base'), ('offscreen-reset', 'offscreen-off'),
                             ('hdr-reset', 'hdr-off')):
        error = np.abs(images[reset] - images[reference]).max()
        assert error <= 1, (name, reset, error)

    # The traced mirror shows the post upside down where geometry puts it, and nowhere above the floor line.
    # Rows that also hold the post's own front edge are left out.
    mirror = below(reports['trace'])
    traced, plain = images['trace'], images['base']
    inside = red(box(traced, mirror))
    assert inside.mean() >= .6, (name, 'mirror coverage', inside.mean())
    assert red(box(plain, mirror)).mean() <= .02, (name, 'reflection without tracing')
    outside = red(traced).sum() - red(box(traced, mirror, inset=-3)).sum() - red(box(traced, reports['trace']['Pillar'], inset=-3)).sum()
    assert outside <= .02 * inside.size, (name, 'stray reflections', outside)
    again = np.abs(images['trace-again'] - traced)
    assert again.max() <= 3, (name, 'repeat', again.max())
    assert red(box(images['hdr'], mirror)).mean() >= .6, (name, 'hdr mirror')

    # Offscreen fallback: with the post above the image its reflection comes from the probes and sky.
    far = box(images['offscreen'], below(reports['offscreen']), inset=0)
    assert far.size and not red(far).any(), (name, 'offscreen red')
    error = np.abs(far - box(images['offscreen-off'], below(reports['offscreen']), inset=0))
    assert np.quantile(error, .98) <= 3, (name, 'offscreen fallback', np.quantile(error, .98))

    # Disocclusion: once the occluder moves, the post it hid was not in the history. Its reflection
    # falls back for one frame instead of showing the occluder, then returns.
    hidden = box(images['hidden'], mirror)
    assert (hidden[..., 1] > hidden[..., 0] + 40).mean() >= .3, (name, 'occluder reflection')
    revealed = box(images['revealed'], mirror)
    assert (revealed[..., 1] > revealed[..., 0] + 30).mean() <= .01, (name, 'disoccluded ghost')
    assert red(revealed).mean() <= .05, (name, 'disoccluded hit used')
    # Where the traced frame showed the post, the revealed frame shows what tracing off shows.
    silhouette = red(box(traced, mirror))
    error = np.abs(revealed - box(plain, mirror))[silhouette]
    assert np.quantile(error, .95) <= 3, (name, 'disoccluded fallback', np.quantile(error, .95))
    assert red(box(images['revealed-again'], mirror)).mean() >= .6, (name, 'reflection returns')

    # Probe transition: the metal panel follows the warm probe's weight linearly and smoothly.
    colors = np.array([decode(at(images[f'probe{i}'], reports[f'probe{i}']['Points']['panel']))
                       for i in range(len(SHIFTS))])
    weights = np.array([reports[f'probe{i}']['ProbeWeight'] for i in range(len(SHIFTS))])
    assert weights[0] == 0 and weights[-1] == 1 and 0 < weights[3] < 1, weights
    cool, warm = colors[0], colors[-1]
    assert warm[0] > cool[0] + .05 and cool[2] > warm[2] + .05, (name, cool, warm)
    expected = cool + weights[:, None] * (warm - cool)
    # Within half a pixel of the projected point the weight moves by about .02.
    assert np.abs(colors - expected).max() <= .02, (name, 'probe blend', np.abs(colors - expected).max())
    assert (np.diff(colors[:, 0]) >= -.002).all() and (np.diff(colors[:, 2]) <= .002).all(), (name, colors)

    # Pan past wet stone and the window with everything on: the post's reflection stays below it.
    for i in range(len(PAN)):
        pan = images[f'pan{i}']
        assert pan.max() > 0 and status[f'pan{i}']['occlusion'] == 'active'
        if i > 0:
            assert status[f'pan{i}']['reflections'] == 'active', status[f'pan{i}']
    print(f'{name}: {len(frames)} frames, contact {contact.mean():.1f}/255 darker, mirror {inside.mean():.2f} '
          f'covered, probe error {np.abs(colors - expected).max():.4f}', flush=True)
    return images


def compare(native, browser, name):
    worst = []
    for s in SHOTS:
        a, b = native[s['Name']], browser[s['Name']]
        error = np.abs(a - b).max(axis=2)
        worst.append((np.quantile(error, .99), s['Name']))
        # Both run the same renderer; Lavapipe and SwiftShader still differ at silhouettes.
        assert np.quantile(error, .99) <= 12 and error.mean() <= 1.5, (name, s['Name'], np.quantile(error, .99), error.mean())
    print(f'{name}: desktop and browser agree, worst 99th percentile {max(worst)[0]:.0f}/255 at {max(worst)[1]}', flush=True)


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'reflections', web=False)
    results, requests = {}, {}
    for quality in ('review', 'cinematic'):
        output = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality], cwd=native,
                                         input=json.dumps(STUDY).encode(), timeout=300,
                                         env=dict(os.environ, XDG_RUNTIME_DIR=str(root)))
        lines = [json.loads(line) for line in output.splitlines()]
        frames = [dict(report=lines[2 * i], status=lines[2 * i + 1], source=native / f'{i}.png')
                  for i in range(len(SHOTS))]
        # Copy the PNGs away before the next quality overwrites them.
        for frame in frames:
            frame['source'] = io.BytesIO(Path(frame['source']).read_bytes())
        results['sdl-' + quality] = check(frames, 'sdl-' + quality, out)
        requests['web-' + quality] = dict(quality=quality, study=STUDY)
    build(browser, 'reflections', web=True)
    for key, frames in webgl(browser, 'reflections', requests).items():
        for frame in frames:
            frame['source'] = io.BytesIO(base64.b64decode(frame.pop('png')))
        results[key] = check(frames, key, out)
    compare(results['sdl-review'], results['web-review'], 'review')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep host PNGs in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-reflections-') as temp:
        run(Path(temp), args.out)
