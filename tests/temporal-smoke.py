"""Check motion vectors and temporal anti-aliasing on the desktop and in the browser.

The fixture draws emissive railings thinner than a pixel, masked foliage, a box moved through
DynamicInstances, a leaf whose instance array the game replaces each frame and a quad whose vertices
move in place. The test compares motion vectors with the fixture's CPU projection, measures edge
error against a 4x supersampled frame and frame-to-frame flicker, looks for trails behind the moving
box, and requires history resets on a camera cut, a requested reset (as after a replay seek) and a
resize to match a frame drawn without TAA exactly.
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

WIDTH, HEIGHT, SCALE = 256, 160, 4
TAA = .9


def shot(name, feedback=TAA, camera=(0., 0.), box=-2., leaf=0., wave=0., cut=0, reset=False,
         size=(WIDTH, HEIGHT), motion=False):
    return dict(Name=name, Feedback=feedback, CameraX=camera[0], CameraY=camera[1], BoxX=box, LeafX=leaf,
                Wave=wave, CameraShot=cut, Reset=reset, Width=size[0], Height=size[1], Motion=motion)


def study():
    shots = [shot('aliased', None), shot('supersampled', None, size=(WIDTH * SCALE, HEIGHT * SCALE)),
             shot('start')]
    shots += [shot(f'still-{i}') for i in range(1, 25)]
    # Feedback zero shows each jittered frame alone: the flicker TAA has to remove.
    shots += [shot(f'jitter-{i}', 0.) for i in range(8)]
    # Pan the camera while the box, the replaced leaf and the vertices move.
    for i in range(12):
        shots.append(shot(f'moving-{i}', camera=(.01 * i, 0.), box=-2 + .08 * i, leaf=.02 * i, wave=.3 * i,
                          motion=i >= 10))
    moving = dict(camera=(.11, 0.), box=-2 + .88, leaf=.22, wave=3.3)
    shots.append(shot('moving-reference', None, **moving))
    shots.append(shot('restart', **moving))
    # A still camera while the box sweeps over the wall: what the box uncovers has no motion of its own.
    for i in range(1, 11):
        shots.append(shot(f'sweep-{i}', **dict(moving, box=moving['box'] + .1 * i)))
    shots.append(shot('sweep-reference', None, **dict(moving, box=moving['box'] + 1)))
    shots += [shot(f'pose-a-{i}') for i in range(5)]
    pose_b = dict(camera=(-.3, .5), cut=1)
    shots.append(shot('cut', **pose_b))
    shots.append(shot('cut-reference', None, **pose_b))
    shots += [shot(f'pose-b-{i}', **pose_b) for i in range(5)]
    # Return to the first pose without a new shot number: the history carries over.
    shots.append(shot('uncut', cut=1))
    shots.append(shot('uncut-reference', None, cut=1))
    shots += [shot(f'settle-{i}', cut=1) for i in range(5)]
    seek = dict(box=1.2, leaf=-.1, wave=1.7, cut=1)
    shots.append(shot('seek', reset=True, **seek))
    shots.append(shot('seek-reference', None, **seek))
    shots += [shot(f'before-resize-{i}', **seek) for i in range(4)]
    small = dict(seek, size=(200, 120))
    shots.append(shot('resized', **small))
    shots.append(shot('resized-reference', None, **small))
    return dict(Shots=shots)


STUDY = study()
INDEX = {s['Name']: i for i, s in enumerate(STUDY['Shots'])}


def image(frames, name):
    return frames[INDEX[name]]['image']


def region(image, x0, y0, x1, y1):
    return image[y0:y1, x0:x1]


def check(frames, label, out):
    for frame, s in zip(frames, STUDY['Shots'], strict=True):
        if out:
            Image.fromarray(frame['image'].astype(np.uint8)).save(out / f'{label}-{s["Name"]}.png')
        expected = 'off' if s['Feedback'] is None else 'active'
        assert frame['Status'] == expected, (label, s['Name'], frame['Status'])

    # Motion vectors match the CPU projection for the camera, a dynamic instance, a replaced instance
    # array, the wall seen through a cutout and vertices updated in place.
    worst = 0
    kinds = set()
    for name in ('moving-10', 'moving-11'):
        frame = frames[INDEX[name]]
        assert frame['Frame'] > 0, (label, name, frame['Frame'])
        measured = np.array(frame['Measured']).reshape(-1, 4)
        for probe, value in zip(frame['Probes'], measured, strict=True):
            expected = np.array(probe['Expected'])
            error = np.abs(value[:2] - expected).max()
            assert value[3] == 1, (label, name, probe, value.tolist())
            assert error <= 2e-4 + .02 * np.abs(expected).max(), (label, name, probe, value.tolist())
            assert np.abs(expected).max() > 1e-3, (label, name, probe)
            worst = max(worst, error)
            kinds.add(probe['Kind'])
    assert kinds == {'camera', 'dynamic', 'replaced', 'cutout', 'vertices'}, kinds

    # A reset frame is the frame without TAA, pixel for pixel.
    for name, reference in (('start', 'aliased'), ('restart', 'moving-reference'), ('cut', 'cut-reference'),
                            ('seek', 'seek-reference'), ('resized', 'resized-reference')):
        frame = frames[INDEX[name]]
        assert frame['Frame'] == 0, (label, name, frame['Frame'])
        assert np.array_equal(frame['image'], image(frames, reference)), (label, name)
    reasons = {name: frames[INDEX[name]]['Reason'] for name in ('start', 'restart', 'cut', 'seek', 'resized')}
    assert reasons == dict(start='start', restart='settings', cut='cut', seek='request', resized='resize'), reasons
    uncut = frames[INDEX['uncut']]
    assert uncut['Frame'] > 0 and uncut['Resets'] == frames[INDEX['cut']]['Resets'] + 1, (label, uncut)
    assert not np.array_equal(uncut['image'], image(frames, 'uncut-reference')), label

    # Railings and foliage: closer to the supersampled frame and steadier than single jittered frames.
    # Multisampled frames are already resolved in linear light, so TAA there mainly removes crawl.
    limit = 1.05 if 'cinematic' in label else .65
    big = image(frames, 'supersampled')
    supersampled = big.reshape(HEIGHT, SCALE, WIDTH, SCALE, 3).mean(axis=(1, 3))
    areas = dict(railing=(8, 64, 104, 128), foliage=(140, 64, 190, 128))
    quality = {}
    for area, bounds in areas.items():
        reference = region(supersampled, *bounds)
        aliased = np.abs(region(image(frames, 'aliased'), *bounds) - reference).mean()
        resolved = np.abs(region(image(frames, 'still-24'), *bounds) - reference).mean()
        def flicker(names):
            return np.mean([np.abs(region(image(frames, a), *bounds) - region(image(frames, b), *bounds)).mean()
                            for a, b in zip(names, names[1:])])
        steady = flicker([f'still-{i}' for i in range(20, 25)])
        jittered = flicker([f'jitter-{i}' for i in range(3, 8)])
        quality[area] = dict(aliased=round(aliased, 2), taa=round(resolved, 2), flicker=round(steady, 2),
                             jitter=round(jittered, 2))
        assert resolved < limit * aliased, (label, area, quality[area])
        assert steady < .3 * jittered, (label, area, quality[area])

    # No trail behind the moving box, from the frame it starts moving, and the wall it uncovers shows
    # at once. Its row must match the same state drawn without TAA away from the box's current edges.
    focal = 1 / np.tan(np.radians(25))
    def column(x, depth):
        return int(round((x / depth * focal / (WIDTH / HEIGHT) * .5 + .5) * WIDTH))
    def row(y, depth):
        return int(round((.5 - y / depth * focal * .5) * HEIGHT))
    # The box is half a unit wide, 3.7 units from the eye at x = 0.11, from y = 0.6 to 1.1.
    band = slice(row(1.1, 3.7) + 3, row(.6, 3.7) - 3)
    reference = image(frames, 'sweep-reference')
    wall = reference[band, 2:40]
    assert np.ptp(wall.reshape(-1, 3), axis=0).max() == 0, (label, wall.reshape(-1, 3).min(axis=0))
    trail = 0
    for i in range(1, 11):
        box = -1.12 + .1 * i
        left, right = column(box - .25 - .11, 3.7), column(box + .25 - .11, 3.7)
        frame = image(frames, f'sweep-{i}')
        behind = np.abs(frame[band, 2:left - 3] - wall[0, 0])
        trail = max(trail, behind.max())
        assert behind.max() <= 6 and behind.mean() <= 1, (label, i, behind.max(), behind.mean())
    left, right = column(-.12 - .25 - .11, 3.7), column(-.12 + .25 - .11, 3.7)
    inside = np.abs(image(frames, 'sweep-10')[band, left + 3:right - 3] - reference[band, left + 3:right - 3])
    assert inside.size and inside.max() <= 6, (label, inside.max())
    print(f'{label}: motion error {worst:.1e}, quality {quality}, trail max {trail:.0f}/255', flush=True)


def decode(frames, native=None):
    for i, frame in enumerate(frames):
        source = native / f'{i}.png' if native else io.BytesIO(base64.b64decode(frame.pop('png')))
        with Image.open(source) as picture:
            frame['image'] = np.asarray(picture.convert('RGB'), dtype=float)
    return frames


def run(root, out):
    native, browser = root / 'native', root / 'browser'
    build(native, 'temporal', web=False)
    requests = {}
    for quality in ('review', 'cinematic'):
        output = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality], cwd=native,
                                         input=json.dumps(STUDY).encode(), timeout=300,
                                         env=dict(os.environ, XDG_RUNTIME_DIR=str(root)))
        check(decode([json.loads(line) for line in output.splitlines()], native), 'sdl-' + quality, out)
        requests['web-' + quality] = dict(quality=quality, study=STUDY)
    build(browser, 'temporal', web=True)
    for name, frames in webgl(browser, 'temporal', requests).items():
        check(decode(frames), name, out)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep host PNGs in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-temporal-') as temp:
        run(Path(temp), args.out)
