"""Check rain, snow, wet surfaces, puddles and lightning on SDL and the web in a stone yard with a roof:
open ground darkens and gains gloss while sheltered ground stays dry, wind drives rain under the roof's
edge, puddles mirror the sky and ripple, snow lies on upward faces, falling rain and snow move with
time and stop under cover, and a seeded storm repeats the same frame at the same tick."""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import subprocess
import tempfile

import numpy as np
from PIL import Image, ImageChops

from render_probe import build, webgl


WIDTH, HEIGHT = 240, 160
DRY, WET, PUDDLES, SNOW, FLASH, RAIN, CLEAR, SNOWFALL, DRIVEN, TIMELINE, PORCH, PORCH_CLEAR, RIPPLES = range(13)
# variant, tick, wind along X
FRAMES = [
    (DRY, 0, 0), (WET, 0, 0), (PUDDLES, 0, 0), (SNOW, 0, 0), (FLASH, 0, 0),
    (CLEAR, 0, 3), (RAIN, 0, 3), (RAIN, 3, 3), (RAIN, 0, 3), (SNOWFALL, 0, 0), (SNOWFALL, 30, 0),
    (DRIVEN, 0, 0), (WET, 0, 6), (PUDDLES, 20, 0),
    (TIMELINE, 0, 0), (TIMELINE, 900, 0), (TIMELINE, 900, 0), (TIMELINE, 3600, 0),
    (PORCH, 0, 0), (PORCH_CLEAR, 0, 0), (RIPPLES, 0, 0), (RIPPLES, 20, 0),
]
EYE, TARGET = np.array([0, 1.7, 7]), np.array([0, .6, 0])
ROOF = (np.array([-4, 2.6, -3.3]), np.array([-.5, 2.8, 1]))
WALL = ((0, 2, -3.5), (12, 4, .4))
RAIN_SPEED = 9


def rays():
    """Unit view rays through every pixel center, rows from the top."""
    z = (EYE - TARGET) / np.linalg.norm(EYE - TARGET)
    x = np.cross([0, 1, 0], z)
    x /= np.linalg.norm(x)
    y = np.cross(z, x)
    ys = 1 / np.tan(np.pi / 6)
    xs = ys / (WIDTH / HEIGHT)
    i, j = np.meshgrid(np.arange(WIDTH) + .5, np.arange(HEIGHT) + .5)
    nx, ny = i / WIDTH * 2 - 1, 1 - j / HEIGHT * 2
    d = (nx / xs)[..., None] * x + (ny / ys)[..., None] * y - z
    return d / np.linalg.norm(d, axis=-1, keepdims=True)


def box_hit(origin, direction, lo, hi):
    with np.errstate(divide='ignore', invalid='ignore'):
        a, b = (lo - origin) / direction, (hi - origin) / direction
    near, far = np.minimum(a, b).max(axis=-1), np.maximum(a, b).min(axis=-1)
    return np.where((near <= far) & (far > 0), np.maximum(near, 0), np.inf)


def smoothstep(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def cover(points, wind=0.0):
    """Weather.Cover for the roof: follow a slanted drop up to the roof's underside."""
    lo, hi = ROOF
    h = lo[1] - points[..., 1]
    x = points[..., 0] - wind / RAIN_SPEED * h
    z = points[..., 2]
    inside = np.minimum(np.minimum(x - lo[0], hi[0] - x), np.minimum(z - lo[2], hi[2] - z))
    edge = .08 + .03 * h
    return np.where(h >= 0, smoothstep(-edge, edge, inside), 0)


def classify():
    """Per pixel: the kind of surface first hit (0 sky, 1 ground, 2 wall, 3 roof) and the hit point."""
    ray = rays()
    with np.errstate(divide='ignore', invalid='ignore'):
        ground = np.where(ray[..., 1] < 0, -EYE[1] / ray[..., 1], np.inf)
    center, size = np.array(WALL[0]), np.array(WALL[1])
    wall = box_hit(EYE, ray, center - size / 2, center + size / 2)
    roof = box_hit(EYE, ray, *ROOF)
    hits = np.stack([np.full(ground.shape, 1e9), ground, wall, roof], -1)
    kind = hits.argmin(-1)
    t = np.take_along_axis(hits, kind[..., None], -1)[..., 0]
    return kind, EYE + ray * np.where(kind > 0, t, 0)[..., None]


def regions():
    kind, points = classify()
    # Keep a pixel margin away from edges between surfaces.
    solid = np.zeros_like(kind, bool)
    for dy in (-1, 0, 1):
        for dx in (-1, 0, 1):
            solid |= np.roll(np.roll(kind, dy, 0), dx, 1) != kind
    inner = ~solid
    ground = (kind == 1) & inner
    near = ground & (np.linalg.norm(points - EYE, axis=-1) < 14)
    return dict(kind=kind, points=points, inner=inner,
                open=near & (cover(points) < 1e-3), sheltered=near & (cover(points) > .999),
                open6=near & (cover(points, 6) < 1e-3), sheltered6=near & (cover(points, 6) > .999),
                wall=(kind == 2) & inner & (points[..., 1] > .3) & (points[..., 0] > 0), sky=(kind == 0) & inner)


def fine(d, size=9):
    """Detail finer than a horizontal median of the given width, which removes smooth haze."""
    pad = np.pad(d, ((0, 0), (size // 2, size // 2)), mode='edge')
    windows = np.lib.stride_tricks.sliding_window_view(pad, size, axis=1)
    return d - np.median(windows, axis=-1)


def luminance(a):
    return a @ np.array([.2126, .7152, .0722])


def check(native_dir, results, out, native):
    name = 'sdl' if native else 'web'
    images = []
    for n, result in enumerate(results):
        file = native_dir / f'{n}.png' if native else io.BytesIO(base64.b64decode(result.pop('png')))
        image = Image.open(file).convert('RGB')
        assert image.size == (WIDTH, HEIGHT)
        images.append(image)
        if out:
            image.save(out / f'{name}-{n:02d}.png')
        stages = [s.lower() for s in result['stages']]
        falling = FRAMES[n][0] in (RAIN, CLEAR, SNOWFALL, TIMELINE, PORCH, PORCH_CLEAR)
        assert ('atmosphere' in stages) == falling, (name, n, stages)
    a = [np.asarray(i, dtype=float) for i in images]
    lum = [luminance(x) for x in a]
    r = regions()
    o, s, wall = r['open'], r['sheltered'], r['wall']
    assert o.sum() > 1500 and s.sum() > 400 and wall.sum() > 800, (o.sum(), s.sum(), wall.sum())
    report = []

    # Wet: open ground darkens by a porous factor, sheltered ground keeps its exact color and walls
    # darken less than the ground.
    ratio = lum[WET][o].mean() / lum[DRY][o].mean()
    wall_ratio = lum[WET][wall].mean() / lum[DRY][wall].mean()
    dry_shelter = abs(a[WET] - a[DRY]).max(axis=-1)[s]
    assert .45 < ratio < .85, (name, 'wet ratio', ratio)
    assert ratio < wall_ratio < .97, (name, 'wall ratio', wall_ratio, ratio)
    assert dry_shelter.max() <= 1, (name, 'sheltered wet', dry_shelter.max())
    report.append(f'wet ground {ratio:.2f}x, wall {wall_ratio:.2f}x, sheltered max {dry_shelter.max():.0f}/255')

    # Wind slants the rain: with 6 units/s the dry patch moves to where the slanted path predicts.
    wind_open, wind_shelter = r['open6'], r['sheltered6']
    moved = wind_shelter & o
    assert moved.sum() > 100, (name, 'slant overlap', moved.sum())
    still = abs(a[12] - a[DRY]).max(axis=-1)
    assert still[wind_shelter].max() <= 1, (name, 'slanted shelter', still[wind_shelter].max())
    assert (lum[12][wind_open] / np.maximum(lum[DRY][wind_open], 1)).mean() < .85, (name, 'slanted wet')

    # Wind-driven rain wets sheltered ground less than open ground.
    driven = lum[DRIVEN][s].mean() / lum[DRY][s].mean()
    assert ratio < driven < .95, (name, 'driven', driven, ratio)
    report.append(f'driven under the roof {driven:.2f}x')

    # Puddles: part of the open ground turns to standing water, which mirrors the bright sky.
    change = abs(a[PUDDLES] - a[WET]).max(axis=-1)
    share = (change[o] > 6).mean()
    assert .1 < share < .9, (name, 'puddle share', share)
    assert change[s].max() <= 1, (name, 'sheltered puddles', change[s].max())
    report.append(f'puddles cover {share:.0%} of open ground')

    # Snow lies on the open ground, not under the roof, and only thinly on the wall.
    gain = lum[SNOW][o].mean() - lum[DRY][o].mean()
    wall_gain = abs(lum[SNOW][wall] - lum[DRY][wall]).mean()
    snow_shelter = abs(a[SNOW] - a[DRY]).max(axis=-1)[s]
    assert gain > 40, (name, 'snow gain', gain)
    assert wall_gain < 3, (name, 'snow on wall', wall_gain)
    assert snow_shelter.max() <= 1, (name, 'sheltered snow', snow_shelter.max())
    report.append(f'snow +{gain:.0f} on open ground, {wall_gain:.1f} on the wall')

    # Lightning brightens open ground more than sheltered ground.
    open_flash = lum[FLASH][o].mean() - lum[DRY][o].mean()
    cover_flash = lum[FLASH][s].mean() - lum[DRY][s].mean()
    assert open_flash > 15 and 0 < cover_flash < open_flash / 2, (name, 'flash', open_flash, cover_flash)
    report.append(f'lightning +{open_flash:.0f} open, +{cover_flash:.0f} sheltered')

    # Falling rain: thin streaks over the clear frame, apart from the smooth haze, moving between
    # ticks and repeating exactly at the same tick.
    streaks = fine(lum[6] - lum[5]) > 6
    assert streaks.sum() > 150, (name, 'streaks', streaks.sum())
    assert np.array_equal(a[6], a[8]), (name, 'rain repeat')
    moved = abs(a[7] - a[6]).max(axis=-1) > 6
    assert moved.sum() > 100, (name, 'rain motion', moved.sum())
    flakes = fine(lum[9] - lum[3]) > 6
    flakes_later = abs(a[10] - a[9]).max(axis=-1) > 6
    assert flakes.sum() > 150 and flakes_later.sum() > 100, (name, 'snowfall', flakes.sum(), flakes_later.sum())
    report.append(f'{streaks.sum()} streak px, {moved.sum()} moved after 3 ticks, {flakes.sum()} flake px')

    # Under a canopy over the whole yard nothing falls, nothing hazes and the ground stays dry.
    # Rain still hazes the sky above the canopy.
    solid = (r['kind'] > 0) & (np.linalg.norm(r['points'] - EYE, axis=-1) < 20)
    porch = abs(a[18] - a[19]).max(axis=-1)[solid]
    assert porch.max() <= 1, (name, 'canopy', porch.max())
    assert abs(a[19] - a[DRY]).max() <= 1, (name, 'canopy dry', abs(a[19] - a[DRY]).max())

    # Rain rings move on the puddles only. Still puddles do not change over time.
    assert abs(a[2] - a[13]).max(axis=-1)[solid].max() == 0, (name, 'still puddles')
    rings = (abs(a[21] - a[20]).max(axis=-1) > 3) & solid
    water = abs(a[PUDDLES] - a[WET]).max(axis=-1) > 6
    assert rings.sum() > 100 and (rings & ~water & (r['kind'] == 1)).sum() < rings.sum() // 10, \
        (name, 'ripples', rings.sum(), (rings & ~water).sum())
    report.append(f'canopy keeps the yard dry, {rings.sum()} ripple px move')

    # The storm timeline: dry at tick 0, wet and raining at tick 900, the same twice, dried later.
    assert np.array_equal(a[15], a[16]), (name, 'timeline repeat')
    storm = lum[15][o].mean() / lum[14][o].mean()
    after = lum[17][o].mean() / lum[14][o].mean()
    assert storm < .85 and storm < after, (name, 'timeline', storm, after)
    report.append(f'storm ground {storm:.2f}x at tick 900, {after:.2f}x at tick 3600')
    print(f'{name}: ' + '; '.join(report), flush=True)
    print(f'{name}: median frame ms at {WIDTH}x{HEIGHT}: dry {results[DRY]["ms"]:.2f}, wet {results[WET]["ms"]:.2f}, '
          f'puddles {results[PUDDLES]["ms"]:.2f}, clear atmosphere {results[5]["ms"]:.2f}, '
          f'rain {results[6]["ms"]:.2f}', flush=True)
    return images


def parity(sdl, web):
    worst = 0
    for n, (a, b) in enumerate(zip(sdl, web)):
        diff = np.asarray(ImageChops.difference(a, b)).max(axis=-1)
        over = int((diff > 6).sum())
        # The rasterizers differ (lavapipe and SwiftShader): thin streaks round to different pixels.
        limit = WIDTH * HEIGHT // (25 if FRAMES[n][0] in (RAIN, SNOWFALL, TIMELINE, RIPPLES) else 100)
        assert over <= limit, ('SDL vs web', n, FRAMES[n], over, diff.max())
        worst = max(worst, over)
    print(f'SDL and web agree: at most {worst} pixels per frame differ by more than 6/255')


def run(root, out, repeats):
    native, browser = root / 'native', root / 'browser'
    build(native, 'weather', web=False)
    args = [','.join(map(str, frame)) for frame in FRAMES]
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), 'review', str(repeats), *args],
                                    cwd=native, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=900)
    sdl = check(native, [json.loads(line) for line in lines.splitlines()], out, True)
    build(browser, 'weather', web=True)
    case = dict(width=WIDTH, height=HEIGHT, frames=FRAMES, repeats=repeats, quality='review')
    web = check(native, webgl(browser, 'weather', {'yard': case})['yard'], out, False)
    parity(sdl, web)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep SDL and web captures in a new directory.')
    parser.add_argument('--repeats', type=int, default=3, help='Timed draws per frame.')
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-weather-') as temp:
        run(Path(temp), options.out, options.repeats)
