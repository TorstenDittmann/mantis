"""Build what lies around the ship: python world.py SOURCES ../Assets/world.glb. SOURCES comes from scans.py.

The burning tanker, the harbour with its light, rocks, cranes and town, the buoys, and the breaker on deck.
"""
import sys
import numpy as np
from shapes import Glb, Model, TAU, photo, plain, spin, unit
import scans

SOURCES, OUT = sys.argv[1:3]
rng = np.random.default_rng(11)
pic = lambda name, slot: f'{SOURCES}/t/{name}/{slot}.jpg'
TILES = {'rust': 4., 'steel': 2.2, 'white': 3.4, 'concrete': 5., 'grass': 26., 'roof': 3., 'plaster': 4., 'window': 1, 'lamp': 1, 'red': 3., 'orange': 3.4, 'rock': 9.}
part = lambda: Model(dict(TILES))


# The tanker Arcturus. She has broken in two: the bow leans up and the stern with the house sinks.
def half_hull(m, x0, x1, bow, tilt, drop, list_, at):
    """Part of a hull between two stations, closed at the break. The bow part ends in a point."""
    HALF, TOP, LOW = 16., 6.5, -12.
    turn = spin((0, 0, 1), tilt) @ spin((1, 0, 0), list_)
    place = lambda p: (np.asarray(p, float) - (at, 0, 0)) @ turn + (at, drop, 0)
    xs = np.linspace(x0, x1, 40)
    def side(x, t):
        nose = np.clip((x - 58) / 30, 0, 1) if bow else np.clip((-62 - x) / 26, 0, 1) * .75
        w = HALF * np.clip(1 - nose ** 2.4, 0, 1) ** .6
        y = TOP + (2.5 * nose ** 2 if bow else 0) + (LOW - TOP) * t
        belly = np.clip(1 - np.clip((t - .75) / .25, 0, 1) ** 3, 0, 1) ** .5
        return np.stack(np.broadcast_arrays(x - (5 * nose ** 3 * t if bow else 0), y, w * belly), -1)
    ts = np.linspace(0, 1, 22)
    broken = x0 if bow else x1
    for s in (1, -1):
        p = side(xs[None], ts[:, None]) * (1, 1, s)
        # Torn plates at the break.
        near = np.exp(-np.abs(p[..., 0] - broken) / 5.)
        p = p + near[..., None] * rng.normal(size=p.shape) * (2.4, .9, 1.6)
        c = np.where(p[..., 1:2] > -1.5, (.20, .22, .25), (.62, .17, .11)) * (1 - .8 * np.exp(-np.abs(p[..., 0:1] - broken) / 22.))
        m.grid('rust', place(p), p[..., :2] / 4, c.reshape(-1, 3), flip=s > 0)
        # The deck of this half, buckled near the break.
    z = np.linspace(-1, 1, 15)
    d = np.array([[(x, TOP + .02, 0) + side(x, 0.)[2] * np.array((0, 0, q)) for q in z] for x in xs])
    near = np.exp(-np.abs(d[..., 0] - broken) / 7.)
    d[..., 1] += near * rng.normal(size=near.shape) * 1.5 + (2.5 * np.clip((d[..., 0] - 58) / 30, 0, 1) ** 2 if bow else 0)
    c = np.array((.42, .16, .11)) * (1 - .85 * np.exp(-np.abs(d[..., 0:1] - broken) / 26.))
    m.grid('rust', place(d), d[..., [0, 2]] / 4, c.reshape(-1, 3), flip=True)
    end = np.array([[side(broken, t) * (1, 1, q) + rng.normal(size=3) * (1.6, .4, .3) for q in z] for t in np.linspace(0, 1, 12)])
    m.grid('rust', place(end), end[..., [2, 1]] / 4, .05, flip=bow)
    def put(kind, *a, **k):
        """Draw with the tools of Model and then move the new points."""
        t = part()
        getattr(t, kind)(*a, **k)
        for mat, p, n, uv, col, tri in t.arrays(): m.put(mat, place(p), n @ turn, uv, tri, col)
    return put, TOP
wreck = part()
put, top = half_hull(wreck, 8, 88, True, .115, -1.0, -.10, 30)
for z in (-3.2, -1.6, 0, 1.6, 3.2): put('tube', 'steel', [(9 + rng.random() * 6, top + 1.2 + rng.random(), z + rng.normal()), (16, top + 1.3, z), (60, top + 1.3, z)], .32, 10, .35)
for x in np.arange(18, 60, 6): put('bar', 'steel', (x, top + .7, -4.6), (x, top + .7, 4.6), .3, .5, .03, .4)
for s in (-1, 1): put('tube', 'steel', [(12, top + 1.1, s * 15.6), (56, top + 1.1, s * 15.6)], .05, 6, .5)
put('tube', 'white', [(70, top + .5, 0), (70, top + 13, 0)], .35, 10, .5)
put('box', 'steel', (66, top + 1.4, 0), (4, 2.2, 7), None, .1, .4)
put, top = half_hull(wreck, -88, -4, False, .13, -3.6, .13, -30)
for z in (-3.2, -1.6, 0, 1.6, 3.2): put('tube', 'steel', [(-44, top + 1.3, z), (-13, top + 1.3, z), (-5 + 4 * rng.random(), top + 1.8 + 2 * rng.random(), z + rng.normal() * 1.5)], .32, 10, .3)
for x in np.arange(-42, -12, 6): put('bar', 'steel', (x, top + .7, -4.6), (x, top + .7, 4.6), .3, .5, .03, .35)
put('box', 'white', (-64, top + 9, 0), (15, 18, 24), None, .2, .42)
put('box', 'white', (-61, top + 19.4, 0), (10, 3, 32), None, .2, .4)
put('box', 'steel', (-55.9, top + 19.7, 0), (.2, 1.2, 30), None, .03, .08)
for k in range(5):
    for z in np.arange(-10.5, 10.6, 2.6): put('box', 'steel', (-56.45, top + 3 + 3 * k, z), (.12, 1.0, .9), None, .03, .06)
put('box', 'orange', (-77, top + 14, 0), (8, 28, 9), None, .5, .35)
for z in (-2, 2): put('lathe', 'steel', np.array((-77., top + 28, z)), [(1.0, 0), (1.0, 3), (.8, 3), (.8, 1), (0, 1)], 14, .2)
put('tube', 'white', [(-62, top + 21, 0), (-62, top + 31, 0)], .3, 8, .4)

# The light at the end of a breakwater, on its round foot.
light = part()
light.lathe('concrete', np.zeros(3), [(11, -9), (11, 4.0), (10.6, 4.4), (0, 4.4)], 40, .8)
light.lathe('white', np.array((0, 4.4, 0.)), [(3.6, 0), (3.3, 1.2), (2.5, 8)], 32, 1)
light.lathe('red', np.array((0, 12.4, 0.)), [(2.5, 0), (2.2, 5)], 32, 1)
light.lathe('white', np.array((0, 17.4, 0.)), [(2.2, 0), (1.95, 4.6), (3.1, 5.0), (3.1, 5.3), (0, 5.3)], 32, 1)
for h in (.55, 1.1): light.ring('steel', (0, 22.7 + h, 0), (0, 1, 0), 3.0, .035, .8, 40, 6)
for a in np.linspace(0, TAU, 20, endpoint=False): light.tube('steel', [(3 * np.cos(a), 22.7, 3 * np.sin(a)), (3 * np.cos(a), 23.8, 3 * np.sin(a))], .03, 5, .8)
light.lathe('white', np.array((0, 22.7, 0.)), [(1.5, 0), (1.5, 1.0)], 24, .9)
light.lathe('lamp', np.array((0, 23.7, 0.)), [(1.15, 0), (1.15, 1.9)], 24, 1)
for a in np.linspace(0, TAU, 10, endpoint=False): light.tube('steel', [(1.45 * np.cos(a), 23.7, 1.45 * np.sin(a)), (1.45 * np.cos(a), 25.7, 1.45 * np.sin(a))], .04, 5, .5)
light.lathe('red', np.array((0, 25.7, 0.)), [(1.75, 0), (1.75, .2), (.9, 1.2), (.15, 1.5), (.1, 2.6), (0, 2.6)], 24, 1)
for h, a in ((8, .4), (13, 2.0), (17.5, .4)): light.box('window', (np.cos(a) * 2.36, h, np.sin(a) * 2.36), (.6, .9, .6), spin((0, 1, 0), a), .02, .4)

# Ten meters of the wall that stands on the rocks.
cap = part()
cap.box('concrete', (0, 2.9, 0), (10.02, 5.2, 7.5), None, .15, .7, along=0)
cap.box('concrete', (0, 6.6, 2.7), (10.02, 2.6, 1.6), None, .2, .8, along=0)
cap.lathe('steel', np.array((0, 5.5, -2.9)), [(.16, 0), (.12, 5), (0, 5)], 8, .6)
cap.box('lamp', (0, 10.4, -2.5), (.25, .12, .7), None, .03, 1)

# The quay: forty meters with fenders and bollards. The ship lies on its side of small Z.
quay = part()
quay.box('concrete', (0, -4, 25), (40.02, 19, 50), None, .2, .75, along=0)
for x in np.arange(-15, 16, 10):
    for y in (-1, 2.6): quay.tube('steel', [(x - 2.2, y, -1), (x + 2.2, y, -1)], .95, 14, .06)
    quay.lathe('steel', np.array((x + 5, 5.5, 1.2)), [(.4, 0), (.35, .7), (.6, .8), (.6, 1.05), (0, 1.1)], 14, .5)

# A gantry crane with its boom out over the water.
crane = part()
Y = 5.5
for z in (4, 32):
    for x in (-9, 9):
        crane.bar('orange', (x, Y + 1.5, z), (x * .82, Y + 44, z), 1.5, 1.9, .06, .9)
        crane.box('steel', (x, Y + .9, z), (7, 1.5, 1.3), None, .08, .5)
    for y in (Y + 13, Y + 43): crane.bar('orange', (-9, y, z), (9, y, z), 1.3, 1.6, .06, .85)
for x in (-8.4, 8.4):
    crane.bar('orange', (x, Y + 14, 4), (x, Y + 14, 32), 1.2, 1.6, .06, .85)
    crane.bar('orange', (x, Y + 14, 4), (x * .86, Y + 42, 32), .8, .8, .04, .8)
    crane.bar('orange', (x * .5, Y + 45, -48), (x * .5, Y + 45, 46), 1.1, 2.2, .06, .9)
    crane.bar('orange', (x * .82, Y + 44, 4), (0, Y + 66, 8), 1.0, 1.0, .05, .85)
    for z in (-44, -22): crane.tube('steel', [(0, Y + 66, 8), (x * .5, Y + 46, z)], .16, 6, .6)
    crane.tube('steel', [(0, Y + 66, 8), (x * .5, Y + 46, 44)], .16, 6, .6)
for z in np.arange(-47, 46, 5.8): crane.bar('orange', (-4.2, Y + 45, z), (4.2, Y + 45, z), .5, .7, .03, .8)
crane.box('white', (0, Y + 49, 30), (8, 5.5, 13), None, .15, .85)
crane.box('white', (2.4, Y + 41.5, -14), (2.6, 2.6, 3.2), None, .1, .9)
crane.box('window', (2.4, Y + 41.2, -15.65), (2.2, 1.6, .1), None, .02, .9)
for x in (-1.6, 1.6): crane.tube('steel', [(x, Y + 43, -20), (x, Y + 22, -20)], .06, 5, .4)
crane.box('orange', (0, Y + 21.6, -20), (12.2, .7, 2.4), None, .06, .9)
for x, y, z in ((0, 67, 8), (-4.2, 46.5, -47.5), (4.2, 46.5, -47.5)): crane.box('lamp', (x, Y + y, z), (.6, .6, .6), None, .1, (1, .05, .02))
for z in (-34, -8, 16): crane.box('lamp', (0, Y + 43.6, z), (2.4, .2, .7), None, .04, 1)

# The island behind the town, with the same shore as Harbour.Land.
def noise(x, z, size, seed):
    r = np.random.default_rng(seed).random((64, 64))
    u, v = x / size + 700, z / size + 700
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    f, g = u - i, v - j
    f, g = f * f * (3 - 2 * f), g * g * (3 - 2 * g)
    at = lambda a, b: r[a % 64, b % 64]
    return (at(i, j) * (1 - f) + at(i + 1, j) * f) * (1 - g) + (at(i, j + 1) * (1 - f) + at(i + 1, j + 1) * f) * g
def shore(z): return 4870 + 120 * np.sin(z * .0031 + .6) + 55 * np.sin(z * .0083 + 2) + 24 * np.sin(z * .021) + .00018 * z * z
def ground(x, z):
    inland = x - shore(z)
    hills = sum(noise(x, z, s, k) * a for k, (s, a) in enumerate(((620, 1.), (270, .5), (120, .24), (48, .10), (19, .05))))
    rise = np.clip(inland / 900, 0, 1) ** .8
    return np.where(inland > 0, 4 + 14 * np.clip(inland / 60, 0, 1) + 330 * rise * np.clip(hills - .45, 0, 9) ** 1.25, 4 + inland * .35)
x, z = np.meshgrid(4700 + 2600 * np.linspace(0, 1, 120) ** 1.35, np.linspace(-2300, 2300, 210), indexing='ij')
y = np.maximum(ground(x, z), -8)
island = part()
slope = np.hypot(np.gradient(y, axis=0) / np.gradient(x, axis=0), np.gradient(y, axis=1) / np.gradient(z, axis=1))
tint = np.clip(1.15 - .55 * noise(x, z, 160, 9) - .25 * slope, .25, 1)[..., None] * (1, 1, 1)
island.grid('grass', np.stack([x, y, z], -1), np.stack([x, z], -1) / 26, tint.reshape(-1, 3), flip=True)

# Houses on the slopes. Many windows are lit, because everybody waits for the ship.
town = part()
count = 0
while count < 170:
    h_z = rng.normal() * 330 + 60
    h_x = shore(h_z) + 40 + 260 * rng.random() ** 1.4
    base = float(ground(h_x, h_z))
    if base > 95: continue
    a = rng.random() * TAU if rng.random() < .4 else rng.normal() * .3
    r, at = spin((0, 1, 0), a), np.array((h_x, base - 1.5, h_z))
    w, d, h = 7 + 5 * rng.random(), 7 + 3 * rng.random(), 5.5 + 3.5 * rng.integers(0, 3)
    town.box('plaster', at + (0, h / 2, 0), (d, h, w), r, .05, .55 + .45 * rng.random())
    for s in (1, -1):
        town.box('roof', np.array((s * d * .27, h + 1.25, 0)) @ r + at, (d * .66, .25, w + .8), spin((0, 0, 1), -s * .68) @ r, .04, .6 + .3 * rng.random())
    p = np.array([(-d / 2, h, 0), (d / 2, h, 0), (0, h + 2.4, 0)])
    for s in (1, -1): town.put('plaster', (p + (0, 0, s * w * .48)) @ r + at, [np.array((0, 0, s)) @ r] * 3, p[:, :2] / 4, [(0, 1, 2)] if s > 0 else [(0, 2, 1)], .6)
    for f in range(int(h // 3)):
        for u in np.linspace(-.32, .32, 3):
            lit = rng.random() < .62
            glow = np.array((1, .62 + .12 * rng.random(), .28 + .12 * rng.random())) * (.5 + .5 * rng.random()) if lit else np.full(3, .012)
            for s in (-1, 1):
                q = np.array([(s * (d / 2 + .06), 2.6 + 3 * f + b * .65, u * w + c * .48) for b, c in ((-1, -1), (-1, 1), (1, 1), (1, -1))])
                town.put('window', q @ r + at, [np.array((s, 0, 0)) @ r] * 4, [(0, 1), (1, 1), (1, 0), (0, 0)], [(0, 2, 1), (0, 3, 2)] if s > 0 else [(0, 1, 2), (0, 2, 3)], tuple(glow))
    count += 1

g = Glb()
def paint(name, base, mean, tint=(1, 1, 1), gray=1., rough=1., metal=0., bump=1., size=1024, contrast=.8):
    return g.material(name, photo(pic(base, 'diff'), size, gray, mean, contrast, tint), photo(pic(base, 'nor'), size), photo(pic(base, 'arm'), size), rough, metal, bump)
mats = {
    'rust': paint('rust', 'rusty_metal_05', .50, gray=.7, bump=1.2),
    'steel': paint('steel', 'rusty_metal_sheet', .28, gray=.75, rough=.8, metal=.35, size=512),
    'white': paint('white', 'blue_metal_plate', .56, (1, 1, .97), .96, .75, size=512),
    'red': paint('red', 'blue_metal_plate', .30, (1.9, .28, .20), .96, .75, size=512),
    'orange': paint('orange', 'rusty_metal_03', .24, (1.8, .62, .20), .8, .85, size=512),
    'concrete': paint('concrete', 'concrete_wall_006', .22, gray=.8),
    'grass': paint('grass', 'aerial_grass_rock', .10, (.9, 1.0, .85), .35),
    'plaster': paint('plaster', 'painted_concrete', .42, (1.05, 1, .92), .8, size=512),
    'roof': paint('roof', 'grey_roof_01', .10, gray=.6, size=512),
    'window': g.material('window', rough=.4, factor=(1, 1, 1, 1), glow=(1, 1, 1)),
    'lamp': g.material('lamp', rough=.4, factor=(1, 1, 1, 1), glow=(1, 1, 1)),
}
for name, model in (('tanker', wreck), ('light', light), ('cap', cap), ('quay', quay), ('crane', crane), ('island', island), ('town', town)): g.model(name, model, mats)

def scan(node, source, triangles, to, size=1024):
    m, known = part(), {}
    for k, (key, (p, n, uv, t)) in enumerate(scans.scan(SOURCES, source, triangles).items()):
        mat = f'{node}-{k}'
        m.tiles[mat] = 1
        q = to(p)
        m.put(mat, q, unit(to(p + n * .01) - q), uv, t)
        known[mat] = g.material(mat, plain(scans.image(SOURCES, source, 'color', key), size), plain(scans.image(SOURCES, source, 'normal', key), size), plain(scans.image(SOURCES, source, 'arm', key), size))
    g.model(node, m, known)
middle = lambda p: p
for name, triangles in ('rock', 260), ('pebble', 56): scan(name, 'namaqualand_boulder_03', triangles, lambda p: p * 1.7)
scan('buoy', 'lateral_sea_marker', 3500, middle, 512)
scan('breaker', 'power_box_01', 6000, lambda p: p * 1.7)
g.save(OUT)
