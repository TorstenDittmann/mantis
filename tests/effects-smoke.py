"""Check automatic exposure, color grading, depth of field and motion blur on the desktop and in the browser.

The fixture draws emissive quads facing the camera at known view depths, so the HDR world, its
depth and its coverage are known for every pixel. The test recomputes each effect in NumPy:

- an indoor transition with automatic exposure: a bright exterior, then a dim room that the
  exposure adapts to over four seconds, a compensation, the way back out and a camera cut;
- two grades with white balance, contrast, saturation, lift, gamma and gain;
- a focus pull from a near card to a box to the far wall, and a focus band;
- motion blur of a moving card and of a camera pan, recomputed from the host's motion vectors.

It also runs every effect together with TAA and bloom, then turns them off again, and with
--timings records per-effect frame times at 640 x 360.
"""
import argparse
import base64
import io
import json
import math
import os
from pathlib import Path
import subprocess
import tempfile

import numpy as np
from PIL import Image

from render_probe import build, webgl

WIDTH, HEIGHT, FOV = 200, 120, 1.0
LUMA = np.array([.2126, .7152, .0722])
QUADS = [
    # The wall reaches past the frame, so a pan never uncovers its edge.
    dict(Bounds=(-40, -20, 240, 140), Depth=48, Radiance=(.30, .28, .25), Mover=False),
    dict(Bounds=(130, 10, 185, 60), Depth=40, Radiance=(6, 5.5, 4.5), Mover=False),
    dict(Bounds=(60, 50, 110, 100), Depth=8, Radiance=(.8, .2, .1), Mover=False),
    dict(Bounds=(10, 70, 50, 115), Depth=2.5, Radiance=(.1, .5, .9), Mover=False),
    dict(Bounds=(90, 20, 110, 40), Depth=6, Radiance=(1.5, 1.4, .3), Mover=True),
]
AUTO = dict(MinStops=-6, MaxStops=6, LightAdaptation=3, DarkAdaptation=1)
WARM = dict(Temperature=.6, Tint=0, Contrast=1.3, Saturation=1.4, Lift=(0, 0, 0), Gamma=(1, 1, 1), Gain=(1, 1, 1))
FADED = dict(Temperature=-.4, Tint=-.3, Contrast=.8, Saturation=.3, Lift=(.05, 0, -.02), Gamma=(1.2, 1, .9),
             Gain=(1.1, .95, 1))


def shot(name, stops=0., light=1., time=0., cut=0, camera=0., mover=0., auto=None, grade=None, focus=None,
         shutter=None, temporal=False, bloom=False, motion=False, repeat=1, size=(WIDTH, HEIGHT)):
    return dict(Name=name, Width=size[0], Height=size[1], Stops=stops, Light=light, Time=time, CameraShot=cut,
                CameraX=camera, MoverX=mover, Auto=auto, Grade=grade, Focus=focus, Shutter=shutter,
                Temporal=temporal, Bloom=bloom, Motion=motion, Repeat=repeat)


def focus(distance, band=0., radius=.08):
    return dict(FocusDistance=distance, FocusRange=band, Radius=radius)


SHOTS = [
    shot('base'),
    shot('grade-warm', grade=WARM),
    shot('grade-faded', grade=FADED),
    # Walk from a bright exterior into a dim room, adapt, compensate, step out and cut.
    shot('outside', light=8, time=10, auto=AUTO),
    shot('inside-0', light=.25, time=10.25, auto=AUTO),
    shot('inside-1', light=.25, time=10.75, auto=AUTO),
    shot('inside-2', light=.25, time=11.75, auto=AUTO),
    shot('inside-3', light=.25, time=13.75, auto=AUTO),
    shot('compensated', stops=1, light=.25, time=14, auto=AUTO),
    shot('outside-again', light=8, time=14.25, auto=AUTO),
    shot('cut', light=8, time=14.5, cut=1, auto=AUTO),
    # Pull focus from the near card to the box to the far wall, then widen the sharp band.
    shot('focus-near', focus=focus(2.5)),
    shot('focus-box', focus=focus(8)),
    shot('focus-far', focus=focus(40)),
    shot('focus-band', focus=focus(8, 3)),
    # The card moves right, then the camera pans.
    shot('blur-start', shutter=1, motion=True),
    shot('blur-move', mover=24, shutter=1, motion=True),
    shot('blur-slow', mover=40, shutter=.5, motion=True),
    # Every visible edge moves by whole pixels, so multisampled edges stay on pixel boundaries. A shutter
    # of .7 keeps the gather taps away from rounding ties, where the hosts' last-bit motion differences
    # would move whole texels.
    shot('blur-pan', mover=40, camera=120, shutter=.7, motion=True),
    shot('combined', stops=.5, light=2, time=20, auto=AUTO, grade=WARM, focus=focus(8), shutter=.5, temporal=True,
         bloom=True, motion=True),
    shot('off'),
]
EXPECTED_EFFECTS = {
    'grade': ['grading'], 'outside': ['autoExposure'], 'compensated': ['autoExposure'], 'focus': ['depthOfField'],
    'blur': ['motionBlur'], 'combined': ['temporal', 'depthOfField', 'motionBlur', 'autoExposure', 'bloom', 'grading'],
}


def expected_effects(name):
    for prefix, effects in EXPECTED_EFFECTS.items():
        if name.startswith(prefix):
            return effects
    if name.startswith(('inside', 'cut')):
        return ['autoExposure']
    return []


def study(shots=SHOTS):
    return dict(FieldOfView=FOV, Quads=QUADS, Shots=shots)


def world(s):
    """Radiance and view depth of every pixel, top row first."""
    w, h = s['Width'], s['Height']
    px = np.arange(w) + .5
    py = np.arange(h) + .5
    radiance = np.zeros((h, w, 3))
    depth = np.full((h, w), np.inf)
    for q in sorted(QUADS, key=lambda q: -q['Depth']):
        x0, y0, x1, y1 = q['Bounds']
        shift = (s['MoverX'] if q['Mover'] else 0) - s['CameraX'] / q['Depth']
        inside = ((px >= x0 + shift) & (px < x1 + shift))[None, :] & ((py >= y0) & (py < y1))[:, None]
        nearer = inside & (q['Depth'] < depth)
        radiance[nearer] = np.array(q['Radiance']) * s['Light']
        depth[nearer] = q['Depth']
    return radiance, depth


def half(x):
    return np.asarray(x, dtype=np.float16).astype(np.float64)


def meter(radiance):
    """Mean log2 luminance as the two metering steps compute it, with half-float block means."""
    h, w = radiance.shape[:2]
    lum = np.maximum(radiance, 0) @ LUMA
    logs = np.clip(np.log2(np.maximum(lum, 1e-30)), -10, 14)
    total = weight = 0.
    for by in range(0, h, 16):
        for bx in range(0, w, 16):
            block = logs[by:by + 16, bx:bx + 16]
            share = block.size / 256
            total += half(block.mean()) * share
            weight += share
    return total / weight


def balance(temperature, tint):
    if temperature == 0 and tint == 0:
        return np.ones(3)

    def illuminant(t, n):
        t1, t2 = t * 10 / 6, n * 10 / 6
        x = .31271 - t1 * (.1 if t1 < 0 else .05)
        y = 2.87 * x - 3 * x * x - .27509507 + t2 * .05
        X, Z = x / y, (1 - x - y) / y
        return np.array([3.2404542 * X - 1.5371385 - .4985314 * Z, -.9692660 * X + 1.8760108 + .0415560 * Z,
                         .0556434 * X - .2040259 + 1.0572252 * Z])
    gains = illuminant(0, 0) / illuminant(temperature, tint)
    return np.float32(gains / gains.dot(LUMA)).astype(np.float64)


def encode(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= .0031308, 12.92 * x, 1.055 * np.power(x, 1 / 2.4) - .055)


def grade_image(x, grade):
    """Exposed linear light to display values, with the optional grade."""
    if grade:
        x = x * balance(grade['Temperature'], grade['Tint'])
        x = .18 * np.power(np.maximum(x, 1e-10) / .18, grade['Contrast'])
        lum = (x @ LUMA)[..., None]
        x = np.maximum(lum + (x - lum) * grade['Saturation'], 0)
    mapped = np.clip(x * (2.51 * x + .03) / (x * (2.43 * x + .59) + .14), 0, 1)
    if grade:
        mapped = np.clip(mapped * np.array(grade['Gain']) + np.array(grade['Lift']) * (1 - mapped), 0, 1)
        mapped = np.power(mapped, 1 / np.array(grade['Gamma']))
    return np.round(255 * encode(mapped))


def taps(radius):
    """DepthOfField.FillTaps."""
    result = []
    for i in range(48):
        r = radius * math.sqrt((i + .5) / 48)
        angle = i * 2.399963229728653
        result.append((math.floor(math.cos(angle) * r + .5), math.floor(math.sin(angle) * r + .5), r))
    return result


def shifted(image, dx, dy):
    """image[clamp(y + dy), clamp(x + dx)] for every pixel."""
    h, w = image.shape[:2]
    ys = np.clip(np.arange(h) + dy, 0, h - 1)
    xs = np.clip(np.arange(w) + dx, 0, w - 1)
    return image[ys][:, xs]


def depth_of_field(radiance, depth, f, height):
    radius = min(f['Radius'] * height, 32)

    def confusion(d):
        with np.errstate(invalid='ignore'):
            blur = radius * np.minimum(np.maximum(np.abs(d - f['FocusDistance']) - f['FocusRange'], 0)
                                       / np.maximum(d, 1e-4), 1)
        return np.where(np.isinf(d), radius, blur)
    blur = confusion(depth)
    color, total = radiance.copy(), 1.
    soft = max(.5, radius / 16)
    for dx, dy, r in taps(radius):
        d = shifted(depth, dx, dy)
        b = confusion(d)
        b = np.where(d > depth, np.minimum(b, 2 * blur), b)
        t = np.clip((b - (r - soft)) / (2 * soft), 0, 1)
        m = (t * t * (3 - 2 * t))[..., None]
        color = color + (color / total) * (1 - m) + shifted(radiance, dx, dy) * m
        total += 1
    return color / total


def streaks(motion, shutter):
    """Half streaks in single precision, as the shader rounds them, so taps land on the same texels."""
    h, w = motion.shape[:2]
    f32 = np.float32
    v = motion[..., :2].astype(f32) * np.array([.5 * w, -.5 * h], dtype=f32) * f32(.5 * shutter)
    length = np.sqrt((v * v).sum(-1, keepdims=True, dtype=f32))
    v = np.where(length > 32, v * (f32(32) / np.maximum(length, f32(1e-30))), v)
    return np.where(motion[..., 3:4] < .75, f32(0), v).astype(f32)


def motion_blur(radiance, motion, shutter):
    h, w = radiance.shape[:2]
    v = streaks(motion, shutter)
    tiles_y, tiles_x = -(-h // 32), -(-w // 32)
    tiles = np.zeros((tiles_y, tiles_x, 2), dtype=np.float32)
    for ty in range(tiles_y):
        for tx in range(tiles_x):
            block = v[ty * 32:ty * 32 + 32, tx * 32:tx * 32 + 32].reshape(-1, 2)
            lengths = (block ** 2).sum(-1)
            if lengths.max() > 0:
                tiles[ty, tx] = block[lengths.argmax()]
    dominant = np.zeros((h, w, 2), dtype=np.float32)
    ty, tx = np.arange(h) // 32, np.arange(w) // 32
    for oy in (-1, 0, 1):
        for ox in (-1, 0, 1):
            y, x = ty + oy, tx + ox
            valid = ((y >= 0) & (y < tiles_y))[:, None] & ((x >= 0) & (x < tiles_x))[None, :]
            candidate = tiles[np.clip(y, 0, tiles_y - 1)][:, np.clip(x, 0, tiles_x - 1)]
            longer = valid & ((candidate ** 2).sum(-1) > (dominant ** 2).sum(-1))
            dominant[longer] = candidate[longer]
    reach = np.linalg.norm(dominant, axis=-1)
    speed = np.maximum(np.linalg.norm(v, axis=-1), .5)
    depth = np.where(motion[..., 3] > 0, motion[..., 2], 1.)
    total = 1 / speed
    color = radiance * total[..., None]
    rows, cols = np.mgrid[0:h, 0:w]

    def cone(gap, s):
        return np.clip(1 - gap / s, 0, 1)

    def cylinder(gap, s):
        t = np.clip((gap - .95 * s) / (.1 * s), 0, 1)
        return 1 - t * t * (3 - 2 * t)
    for i in range(16):
        t = -1 + (2 * i + 1) / 16
        offset = np.floor(dominant * np.float32(t) + np.float32(.5)).astype(int)
        qx = np.clip(cols + offset[..., 0], 0, w - 1)
        qy = np.clip(rows + offset[..., 1], 0, h - 1)
        s = np.maximum(np.linalg.norm(v[qy, qx], axis=-1), .5)
        d = np.where(motion[qy, qx, 3] > 0, motion[qy, qx, 2], 1.)
        gap = abs(t) * reach
        weight = ((d < depth) * cone(gap, s) + (d > depth) * cone(gap, speed)
                  + cylinder(gap, s) * cylinder(gap, speed) * 2)
        color += radiance[qy, qx] * weight[..., None]
        total = total + weight
    blurred = color / total[..., None]
    return np.where((reach < .5)[..., None], radiance, blurred)


class Exposure:
    """The adapted exposure across shots, as the hosts carry it."""

    def __init__(self):
        self.value, self.time, self.shot, self.valid = 0., 0., 0, False

    def step(self, s, metered):
        auto = s['Auto']
        if not auto:
            self.valid = False
            return 0.
        reset = not self.valid or s['CameraShot'] != self.shot
        dt = 0 if reset else min(max(s['Time'] - self.time, 0), 1)
        target = min(max(math.log2(.18) - metered, auto['MinStops']), auto['MaxStops'])
        if reset:
            adapted = target
        else:
            rate = auto['DarkAdaptation'] if target > self.value else auto['LightAdaptation']
            adapted = self.value + (target - self.value) * (1 - math.exp(-dt * rate))
        self.value = float(half(adapted))
        self.time, self.shot, self.valid = s['Time'], s['CameraShot'], True
        return self.value


def reference(s, exposure, motion):
    radiance, depth = world(s)
    if s['Focus']:
        radiance = depth_of_field(radiance, depth, s['Focus'], s['Height'])
    if s['Shutter'] is not None and motion is not None:
        radiance = motion_blur(radiance, motion, s['Shutter'])
    auto = exposure.step(s, meter(radiance) if s['Auto'] else 0)
    stops = s['Stops'] + auto
    return grade_image(radiance * 2. ** stops, s['Grade']), auto


def check(frames, name, out, native=None):
    exposure = Exposure()
    images, worst = {}, {}
    adapted = {}
    for i, (data, s) in enumerate(zip(frames, SHOTS, strict=True)):
        label = f"{name}-{s['Name']}"
        assert data['Effects'] == expected_effects(s['Name']), (label, data['Effects'])
        source = native / f'{i}.png' if native else io.BytesIO(base64.b64decode(data.pop('png')))
        with Image.open(source) as image:
            actual = np.asarray(image.convert('RGB'), dtype=float)
            if out:
                image.save(out / f'{label}.png')
        images[s['Name']] = actual
        motion = None
        if s['Motion']:
            raw = (native / f'{i}.motion').read_bytes() if native else base64.b64decode(data.pop('motion'))
            motion = np.frombuffer(raw, dtype=np.float32).reshape(s['Height'], s['Width'], 4).astype(np.float64)
            if out:
                np.save(out / f'{label}-motion.npy', motion)
        expected, auto = reference(s, exposure, motion)
        if s['Auto']:
            adapted[s['Name']] = round(auto, 2)
        if s['Name'] == 'combined':
            continue
        error = np.abs(actual - expected).max(axis=2)
        if out:
            Image.fromarray(expected.astype(np.uint8)).save(out / f"{label}-reference.png")
            Image.fromarray(np.minimum(error * 8, 255).astype(np.uint8)).save(out / f"{label}-error.png")
        # Gathers round each tap to a texel. A tap that lands on the other side of an edge in
        # single precision moves a few pixels, so the blurs allow a small share of larger errors.
        gathered = bool(s['Focus'] or s['Shutter'])
        share = (error > 3).mean()
        if error.max() > (24 if gathered else 3) or share > (.01 if gathered else 0):
            y, x = np.unravel_index(error.argmax(), error.shape)
            raise AssertionError((label, (int(x), int(y)), expected[y, x].tolist(), actual[y, x].tolist(),
                                  f'{share:.2%} over 3'))
        worst[s['Name']] = (error.max(), share)
    # The room brightens as the exposure rises, and the cut jumps straight to the target.
    room = [images[f'inside-{i}'][80, 30].mean() for i in range(4)]
    assert room == sorted(room) and room[-1] - room[0] > 40, (name, room)
    assert images['inside-3'][30, 30].mean() > images['inside-0'][30, 30].mean() + 30, name
    assert adapted['cut'] == adapted['outside'] < adapted['outside-again'] < adapted['compensated'], (name, adapted)
    # A focus pull moves the sharp region: the card's edge is crisp only when it is in focus.
    def edge(image):
        return np.abs(np.diff(image[95, 44:58, 2])).max()
    assert edge(images['focus-near']) > 2 * edge(images['focus-far']), name
    # The in-focus box interior is untouched, the card in front of it is not.
    assert np.array_equal(images['focus-box'][70:90, 80:105], images['base'][70:90, 80:105]), name
    # Motion blur smears the card beyond its edges but leaves the still wall alone.
    assert not np.array_equal(images['blur-move'][25:35, 105:125], images['blur-start'][25:35, 105:125]), name
    assert np.array_equal(images['blur-move'][110:118, 150:190], images['blur-start'][110:118, 150:190]), name
    assert np.isfinite(images['combined']).all() and images['combined'].mean() > 10, name
    assert np.array_equal(images['off'], images['base']), name
    summary = ', '.join(f'{k} {v[0]:.0f}' + (f' ({v[1]:.2%} >3)' if v[1] else '') for k, v in worst.items())
    stops = ', '.join(f'{k} {v:+.2f}' for k, v in adapted.items())
    print(f'{name}: exposure {stops}; max error per shot: {summary}', flush=True)


EFFECT_SETS = {
    'base': {}, 'autoExposure': dict(auto=AUTO, time=1), 'grading': dict(grade=WARM),
    'depthOfField': dict(focus=focus(8)), 'motionBlur': dict(shutter=.5, motion=False),
    'all': dict(auto=AUTO, time=1, grade=WARM, focus=focus(8), shutter=.5, temporal=True, bloom=True),
}


def timing_shots():
    return [shot(f'time-{name}', repeat=12, size=(640, 360), **options) for name, options in EFFECT_SETS.items()]


def report_timings(name, frames):
    times = {f['Name'][5:]: f['Ms'] for f in frames}
    base = times['base']
    parts = ', '.join(f'{k} +{v - base:.2f}' for k, v in times.items() if k != 'base')
    print(f'{name} timings at 640 x 360: base {base:.2f} ms; {parts} ms', flush=True)


def run(root, out, timings):
    native, browser = root / 'native', root / 'browser'
    build(native, 'effects', web=False)
    requests = {}
    for quality in ('review', 'cinematic'):
        output = subprocess.check_output(['dotnet', 'dist/Probe.dll', quality], cwd=native,
                                         input=json.dumps(study()).encode(), timeout=300,
                                         env=dict(os.environ, XDG_RUNTIME_DIR=str(root)))
        check([json.loads(line) for line in output.splitlines()], 'sdl-' + quality, out, native)
        requests['web-' + quality] = dict(quality=quality, study=study())
    if timings:
        output = subprocess.check_output(['dotnet', 'dist/Probe.dll', 'review'], cwd=native,
                                         input=json.dumps(study(timing_shots())).encode(), timeout=600,
                                         env=dict(os.environ, XDG_RUNTIME_DIR=str(root)))
        report_timings('sdl', [json.loads(line) for line in output.splitlines()])
        requests['timings'] = dict(quality='review', study=study(timing_shots()))
    build(browser, 'effects', web=True)
    for name, frames in webgl(browser, 'effects', requests).items():
        if name == 'timings':
            report_timings('web', frames)
        else:
            check(frames, name, out)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument('--out', type=Path, help='Keep reference and host PNGs in a new directory.')
    parser.add_argument('--timings', action='store_true', help='Also time each effect alone at 640 x 360.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-effects-') as temp:
        run(Path(temp), args.out, args.timings)
