"""Build the pier, the shore's props and the materials of The Storm: python harbour.py SOURCES ../Assets/harbour.glb"""
import sys
import numpy as np
from PIL import Image
from shapes import Glb, Model, TAU, photo, plain, spin, unit
import scans

SOURCES, OUT = sys.argv[1:3]
pic = lambda name, slot: f'{SOURCES}/t/{name}/{slot}.jpg'
TILES = {'plank': 1.7, 'log': 1.3, 'timber': 1.6, 'red': 2.2, 'tin': 2.2, 'steel': 1.4, 'amber': 1.6, 'stone': 3.2, 'concrete': 3, 'slate': 2.4, 'plaster': 3, 'white': 3, 'scarlet': 3, 'cliff': 9, 'grass': 7, 'lit': 1, 'dark': 2, 'green': 3}
g = Glb()
def paper(name, source, color, size=1024, metal=0., bump=1., rough=1.):
    return g.material(name, photo(pic(source, 'diff'), size, **color), plain(pic(source, 'nor'), size), plain(pic(source, 'arm'), size // 2), rough, metal, bump)
mats = {
    'plank': paper('plank', 'worn_planks', dict(gray=.6, mean=.13, contrast=.9)),
    'log': paper('log', 'wood_trunk_wall', dict(gray=.5, mean=.075), 512),
    'timber': paper('timber', 'rough_wood', dict(gray=.35, mean=.11, tint=(1.15, .97, .8))),
    'red': paper('red', 'rusty_painted_metal', dict(gray=0, mean=.085, contrast=1.1, tint=(1.35, .8, .7))),
    'tin': paper('tin', 'worn_corrugated_iron', dict(gray=.5, mean=.17), 512, metal=.5),
    'stone': paper('stone', 'seaworn_stone_tiles', dict(gray=.6, mean=.13)),
    'concrete': paper('concrete', 'concrete_wall_006', dict(gray=.6, mean=.16), 512),
    'slate': paper('slate', 'grey_roof_01', dict(gray=.7, mean=.05), 512),
    'cliff': paper('cliff', 'rock_face_03', dict(gray=.75, mean=.13, contrast=1.15), bump=1.3),
    'grass': paper('grass', 'aerial_grass_rock', dict(gray=.35, mean=.06, contrast=1.1, tint=(.9, 1.05, .7)), 512),
}
coat = photo(pic('painted_concrete', 'diff'), 512, gray=1, mean=.45, contrast=.35)
cn, ca = plain(pic('painted_concrete', 'nor'), 512), plain(pic('painted_concrete', 'arm'), 256)
for name, c in (('white', (1, .97, .9)), ('scarlet', (.75, .07, .05)), ('plaster', (.8, .74, .64)), ('green', (.04, .45, .16))): mats[name] = g.material(name, coat, cn, ca, 1, 0, 1, (*c, 1))
iron = photo(pic('rusty_metal_02', 'diff'), 512, gray=.15, mean=.3, contrast=.9)
rn, ra = plain(pic('rusty_metal_02', 'nor'), 512), plain(pic('rusty_metal_02', 'arm'), 256)
mats['amber'] = g.material('amber', iron, rn, ra, 1, .1, 1, (1, .52, .08, 1))
mats['steel'] = g.material('steel', iron, rn, ra, .9, .5, 1, (.3, .29, .28, 1))
mats['dark'] = g.material('dark', rough=.4, factor=(.02, .022, .025, 1))
mats['lit'] = g.material('lit', rough=.6, factor=(.3, .2, .1, 1), glow=(1, .56, .2))

# The pier's pieces, named by kind and size in centimeters. They match the boxes in Harbour.cs.
def piece(kind, x, y, z, seed, build, near=None):
    m = Model(TILES, seed)
    build(m, x, y, z)
    m.shade(20, .5, .45)
    g.model(f'{kind}-{round(x * 100)}-{round(y * 100)}-{round(z * 100)}', m, mats)

def pile(wet):
    def build(m, x, y, z):
        h = np.linspace(-y / 2, y / 2, 16)
        r = .275 + .012 * np.sin(h * 3) + .008 * np.sin(h * 11)
        # Weed and shells below the line of high water.
        a = np.linspace(0, TAU, 19)
        line = {'low': 9, 'middle': 1.75, 'top': -1.2}[wet]
        rows = np.stack([np.stack([R * (1 + .03 * np.sin(5 * a + 3 * q)) * np.cos(a), np.full(19, q), R * (1 + .03 * np.sin(5 * a + 3 * q)) * np.sin(a)], -1) for R, q in zip(r, h)])
        rows[:, -1] = rows[:, 0]
        k = np.clip((h - line + .5) / .9, 0, 1)[:, None, None]
        tint = np.broadcast_to(np.array((.4, .52, .3)) * (1 - k) + np.array((1., 1, 1)) * k, rows.shape)
        m.grid('log', rows, np.stack([np.broadcast_to(a * .28 / 1.3, (16, 19)), np.repeat(h[:, None], 19, 1) / 1.3], -1), tint, wrap=True, flip=False)
        for s in (-1, 1):
            ring = np.vstack([(0, s * y / 2, 0), rows[0 if s < 0 else -1][:-1]])
            m.put('timber', ring, [(0, s, 0)] * 19, ring[:, [0, 2]] / 1.6, [(0, 1 + (i + (s > 0)) % 18, 1 + (i + (s < 0)) % 18) for i in range(18)], .7)
        if wet == 'middle':
            for q in range(26):
                b, e = m.rng.random() * TAU, 1.4 * m.rng.random() ** 1.5 - y / 2 + .1
                m.lathe('concrete', np.array((.27 * np.cos(b), e, .27 * np.sin(b))), [(.05, 0), (.02, .035), (0, .03)], 6, 1.2, axis=(np.cos(b), .1, np.sin(b)))
        if wet == 'top':
            m.lathe('steel', np.array((0, y / 2 - .28, 0)), [(.29, 0), (.31, .01), (.31, .09), (.29, .1)], 18)
    return build
piece('Pile', .5, 5.4, .5, 1, pile('low')); piece('Pile', .5, 3.1, .5, 2, pile('middle')); piece('Pile', .5, 1.9, .5, 3, pile('top'))

def bolts(m, points, axis):
    for p in points: m.lathe('steel', np.array(p, float), [(.05, 0), (.05, .012), (.028, .014), (.024, .035), (0, .04)], 8, .9, axis=axis)
def brace(m, x, y, z):
    for s in (-1, 1): m.box('timber', (s * x * .27, 0, 0), (x * .42, y, z), None, .018, .85)
    for q in (-1, 1): bolts(m, [(x / 2 - .005, 0, q * (z / 2 - .22))], (1, 0, 0)); bolts(m, [(-x / 2 + .005, 0, q * (z / 2 - .22))], (-1, 0, 0))
def cap(m, x, y, z):
    m.box('timber', (0, 0, 0), (x, y, z), None, .03, .8)
    for q in (-1, 1): bolts(m, [(x / 2 - .005, s * .09, q * (z / 2 - .35)) for s in (-1, 1)], (1, 0, 0)); bolts(m, [(-x / 2 + .005, s * .09, q * (z / 2 - .35)) for s in (-1, 1)], (-1, 0, 0))
def girder(m, x, y, z):
    m.box('timber', (0, 0, 0), (x, y, z), None, .025, .85)
    for s in (-1, 1): m.box('steel', (s * (x / 2 - .28), 0, 0), (.5, .16, z + .03), None, .004)
def planks(m, x, y, z):
    at = -x / 2
    for w in (.29, .31, .28, .33, .29):
        lie = m.rng.random(3)
        m.box('plank', (at + w / 2, .02 * lie[0] - .01, .16 * lie[1] - .08), (w - .018, y * .72, z - .12 * lie[2]), spin((1, 0, 0), .004 * (lie[0] - .5)), .012, .75 + .4 * lie[2], along=2)
        for q in (-2.05, 2.05): bolts_at = [m.lathe('steel', np.array((at + w / 2 + d, y * .36 + .01, q)), [(.014, 0), (.012, .006), (0, .007)], 6, .8) for d in (-.07, .07)]
        at += w
    m.box('timber', (0, -y * .36 - .02, -z / 2 + .1), (x, .08, .1), None, .01, .8); m.box('timber', (0, -y * .36 - .02, z / 2 - .1), (x, .08, .1), None, .01, .8)
    for s in (-1, 1): m.box('timber', (0, .2, s * (z / 2 - .09)), (x - .02, .17, .17), None, .02, .8)
piece('Beam', .24, .35, 3.6, 4, brace); piece('Beam', .56, .4, 4.8, 5, cap); piece('Beam', 6, .3, .3, 6, girder); piece('Deck', 1.5, .2, 5, 7, planks)

def wall(m, x, y, z):
    long, thin = (0, 2) if x > z else (2, 0)
    size = max(x, z)
    def at(u, v, w): p = [0., v, 0.]; p[long], p[thin] = u, w; return p
    def box(mat, u, v, w, a, b, c, tint=1): m.box(mat, at(u, v, w), at(a, b, c), None, .01, tint, along=1 if b > a else None)
    t = min(x, z)
    # Ribs of corrugated iron on a frame.
    n = int(size / .019)
    u = np.linspace(-size / 2, size / 2, n)
    for s in (-1, 1):
        w = s * (t / 2 - .02) + .014 * np.sin(u / .076 * TAU)
        rows = np.array([[at(a, v, b) for a, b in zip(u, w)] for v in (y / 2, -y / 2)])
        n0 = np.zeros_like(rows); slope = .014 * TAU / .076 * np.cos(u / .076 * TAU)
        n0[..., long], n0[..., thin] = -slope, 1
        n0 = unit(n0) * s
        i = np.arange(n - 1)
        tri = np.concatenate([np.stack([i, i + 1, i + n], 1), np.stack([i + 1, i + n + 1, i + n], 1)])
        q = rows.reshape(-1, 3)
        if np.cross(q[tri[0, 1]] - q[tri[0, 0]], q[tri[0, 2]] - q[tri[0, 0]]) @ n0.reshape(-1, 3)[0] < 0: tri = tri[:, ::-1]
        m.put('red', q, n0.reshape(-1, 3), np.stack([np.tile(u, 2) / 2.2, np.repeat((0, y / 2.2), n)], 1) + m.rng.random(2), tri, np.repeat(((1., 1, 1), (.55, .55, .6)), n, 0))
    for s in (-1, 1): box('timber', s * (size / 2 - .045), 0, 0, .09, y, t + .01, .8)
    for v in (-y / 2 + .05, y / 2 - .05): box('timber', 0, v, 0, size, .1, t + .012, .8)
def roof(m, x, y, z):
    n = 60
    u = np.linspace(-x / 2 - .03, x / 2 + .03, n)
    h = .02 * np.sin(u / .125 * TAU)
    for s in (-1, 1):
        rows = np.array([[(a, .035 + b + s * .006, q) for a, b in zip(u, h)] for q in np.linspace(-z / 2, z / 2, 2)])
        m.grid('tin', rows, np.stack([rows[..., 0], rows[..., 2]], -1) / 2.2 + .3, 1 if s > 0 else .5, flip=s < 0)
    for q in (-z / 2 + .12, 0, z / 2 - .12): m.box('timber', (0, -.02, q), (x, .09, .09), None, .01, .7)
for a, b in ((1.9, .14), (.14, 2.52), (1.3, .14)): piece('Wall', a, 2.3, b, 8, wall)
piece('Roof', 1.43, .13, 3.3, 9, roof)

def lattice(m, x, y, z):
    size = np.array((x, y, z)); L = int(np.argmax(size)); A, B = [i for i in range(3) if i != L]
    def at(s, u, v): p = np.zeros(3); p[L], p[A], p[B] = s * size[L] / 2, u * (size[A] / 2 - .045), v * (size[B] / 2 - .045); return p
    corners = [(-1, -1), (1, -1), (1, 1), (-1, 1)]
    steps = max(2, round(size[L] / .8))
    for c in range(4):
        u, v = corners[c]; s, t = corners[(c + 1) % 4]
        m.bar('amber', at(-1, u, v), at(1, u, v), .09, .09, .01)
        for k in range(steps):
            a, b = -1 + 2 * k / steps, -1 + 2 * (k + 1) / steps
            m.bar('amber', at(a, u, v) if k % 2 else at(a, s, t), at(b, s, t) if k % 2 else at(b, u, v), .045, .045, .006)
            m.bar('amber', at(a, u, v), at(a, s, t), .05, .05, .006)
            m.box('amber', at(a, u, v), (.13, .13, .13), None, .02)
        m.box('amber', at(1, u, v), (.12, .12, .12), None, .02)
piece('Iron', .8, 2.4, .8, 10, lattice)
def back(m, x, y, z):
    lattice(m, x, y, z)
    m.box('concrete', (0, 0, -z / 2 + .5), (x * 1.8, y * 1.5, .9), None, .03)
    m.box('steel', (0, -.1, .3), (.45, .5, .8), None, .02)
piece('Iron', .5, .5, 4.4, 11, back)
def jib(m, x, y, z):
    lattice(m, x, y, z)
    c = np.array((0, -.25, z / 2 - .15))
    m.lathe('steel', c + (0, .1, 0), [(.2, -.05), (.16, 0), (.2, .05)], 18, axis=(1, 0, 0))
    m.tube('steel', [c, c - (0, 2.9, 0)], .02, 6, .4)
    m.box('amber', c - (0, 3.05, 0), (.16, .34, .24), None, .04)
    m.tube('steel', [c - (0, 3.2, 0), c - (0, 3.42, 0), c - (0, 3.52, -.1), c - (0, 3.45, -.2)], .035, 8)
piece('Iron', .4, .45, 4.2, 12, jib)
def post(m, *_):
    m.lathe('steel', np.zeros(3), [(.11, 0), (.11, .05), (.06, .07), (.06, .5), (.045, .54), (.04, 2.7)], 14, .7)
    m.tube('steel', [(0, 2.65, 0), (0, 2.85, .08), (0, 2.88, .3), (0, 2.82, .5)], .025, 10, .7)
    m.lathe('green', np.array((0, 2.62, .5)), [(.24, 0), (.2, .08), (.07, .16), (.05, .22), (0, .22)], 20, .5)
    m.lathe('white', np.array((0, 2.625, .5)), [(.19, .08), (.23, 0)], 20)
piece('Post', 0, 0, 0, 13, post)

# Scans. The rocks lose their desert color, because these are wet and grey.
def scanned(node, name, triangles, size, center=False, pixels=512, **color):
    m = Model({}, 1)
    parts = scans.scan(SOURCES, name, triangles)
    p = np.concatenate([q[0] for q in parts.values()])
    middle = (p.min(0) + p.max(0)) / 2 if center else np.zeros(3)
    scale = size if np.isscalar(size) else np.asarray(size) / (p.max(0) - p.min(0))
    for mat, (p, n, uv, t) in parts.items(): m.put(name, (p - middle) * scale, unit(n / scale), uv, t)
    key = node + '-look'
    mats[name] = g.material(key, photo(scans.image(SOURCES, name, 'color'), pixels, **color), plain(scans.image(SOURCES, name, 'normal'), pixels), plain(scans.image(SOURCES, name, 'arm'), pixels // 2), 1, 0 if color.get('mean') else 1)
    g.model(node, m, mats)
grey = dict(gray=.8, mean=.075, contrast=1.1)
scanned('rock-0', 'boulder_01', 3600, 1 / .8, True, 1024, **grey)
scanned('rock-1', 'rock_09', 2600, 1 / .06, True, **grey)
scanned('rock-2', 'rock_face_01', 5200, 1 / 3.2, True, 1024, **grey)
scanned('cliff-face', 'namaqualand_cliff_01', 7000, 1 / 4, True, 1024, gray=.8, mean=.095, contrast=1.1)
scanned('drum', 'Barrel_01', 1800, (.84, 1.2, .84), True)
scanned('buoy-red', 'ocean_buoy', 7000, 1.5)
im = np.asarray(Image.open(scans.image(SOURCES, 'ocean_buoy', 'color')).convert('RGB').resize((512, 512)), float) / 255
green = Image.fromarray((np.clip(im[..., [1, 0, 2]] * (.45, .8, .8), 0, 1) * 255).astype(np.uint8))
m = Model({}, 1)
for mat, (p, n, uv, t) in scans.scan(SOURCES, 'ocean_buoy', 7000).items(): m.put('go', p * 1.5, n, uv, t)
mats['go'] = g.material('buoy-green-look', green, plain(scans.image(SOURCES, 'ocean_buoy', 'normal'), 512), plain(scans.image(SOURCES, 'ocean_buoy', 'arm'), 256), 1, 1)
g.model('buoy-green', m, mats)

# The harbour mouth: two moles with cap stones, bollards and ladders, the lighthouse and the small light.
MOUTH, NORTH, SOUTH = 178, -9, 17
m = Model(TILES, 20)
for z0, z1, quay in ((NORTH - 14, NORTH, 1), (SOUTH, SOUTH + 46, -1)):
    m.box('stone', (MOUTH - 1, -2.4, (z0 + z1) / 2), (7.8, 9.2, z1 - z0 - .1), None, .1, .85, along=1)
    for z in np.arange(z0, z1 - .1, 2):
        for x, w in ((MOUTH - 4.4, 1.2), (MOUTH + 2.4, 1.2)): m.box('concrete', (x, 2.33, z + 1), (w + m.rng.random() * .05, .56, 1.96), None, .06, .8 + .3 * m.rng.random())
        m.box('concrete', (MOUTH - 1, 2.3, z + 1), (5.55, .5, 1.97), None, .04, .7 + .25 * m.rng.random())
        m.box('stone', (MOUTH + 2.6, 3.2, z + 1), (.8, 1.25, 1.97), None, .06, .9)
    end = z1 if quay > 0 else z0
    for x in (MOUTH - 4.2, MOUTH - .4):
        m.lathe('steel', np.array((x, 2.6, end - quay * .9)), [(.3, 0), (.2, .06), (.18, .42), (.3, .5), (.3, .6), (0, .66)], 18)
        for s in (-.8, .8): m.tube('log', [(x + s, -3, end + quay * .14), (x + s, 2.7, end + quay * .14)], .17, 12, .6)
    for s in (-.25, .25): m.tube('steel', [(MOUTH - 2.4 + s, -1.5, end + quay * .12), (MOUTH - 2.4 + s, 3.3, end + quay * .12)], .03, 8)
    for y in np.arange(-1.2, 2.6, .3): m.tube('steel', [(MOUTH - 2.65, y, end + quay * .12), (MOUTH - 2.15, y, end + quay * .12)], .018, 6)
foot = np.array((MOUTH - 1.4, 2.6, NORTH - 2.6))
m.lathe('stone', foot, [(2.5, -.1), (2.4, .7), (2.1, .75)], 40)
radius = lambda h: 1.72 - .72 * (h / 10) ** .8
for i in range(5):
    h = np.linspace(.7 + i * 1.86, .7 + (i + 1) * 1.86, 6)
    m.lathe('scarlet' if i % 2 else 'white', foot, [(radius(q), q) for q in h], 40)
m.lathe('concrete', foot, [(1.0, 9.85), (1.2, 10.0), (1.62, 10.15), (1.66, 10.2), (1.66, 10.32), (0, 10.32)], 40)
for a in np.arange(24) * TAU / 24:
    d = np.array((np.cos(a), 0, np.sin(a)))
    m.tube('steel', [foot + d * 1.58 + (0, 10.3, 0), foot + d * 1.58 + (0, 11.3, 0)], .018, 6)
for y, r in ((10.8, .016), (11.3, .028)): m.ring('steel', foot + (0, y, 0), (0, 1, 0), 1.58, r, 1, 40, 8)
m.lathe('white', foot, [(1.0, 10.3), (1.0, 10.75), (.95, 10.8)], 32)
for a in np.arange(12) * TAU / 12:
    d = np.array((np.cos(a), 0, np.sin(a)))
    m.tube('steel', [foot + d * .95 + (0, 10.75, 0), foot + d * .95 + (0, 12.1, 0)], .028, 6)
m.lathe('scarlet', foot, [(1.18, 12.05), (1.18, 12.15), (.95, 12.4), (.5, 12.8), (.16, 12.95), (.16, 13.05), (.2, 13.15), (.14, 13.3), (.03, 13.36), (.02, 14.4), (0, 14.4)], 32)
m.lathe('dark', foot, [(1.1, 12.06), (0, 12.1)], 32)
m.box('timber', foot + (0, 1.7, 1.68), (.9, 2, .12), None, .03, .7)
for h, a in ((4.2, 1.4), (7.2, 1.75), (7.2, -2)):
    d = np.array((np.cos(a), 0, np.sin(a)))
    m.box('concrete', foot + d * radius(h) + (0, h, 0), (.2, .95, .62), spin((0, 1, 0), -a), .03); m.box('lit', foot + d * (radius(h) + .1) + (0, h, 0), (.06, .7, .4), spin((0, 1, 0), -a), .01)
small = np.array((MOUTH - 1.4, 2.6, SOUTH + 2))
m.lathe('concrete', small, [(1.05, 0), (1.05, .4), (.8, .45)], 28)
m.lathe('green', small, [(.72, .4), (.55, 3.9), (.8, 4.0), (.8, 4.15), (0, 4.15)], 28)
m.lathe('green', small, [(.55, 4.95), (.35, 5.2), (.05, 5.35), (0, 5.36)], 24)
for a in np.arange(6) * TAU / 6: m.tube('steel', [small + (.5 * np.cos(a), 4.1, .5 * np.sin(a)), small + (.5 * np.cos(a), 5, .5 * np.sin(a))], .02, 6)
m.shade(20, 1.6, .35)
g.model('mouth', m, mats)

# Two houses with stone corners, slate roofs, chimneys and lit windows on the side of the sea.
def house(name, w, d, tall, lit, wallmat, seed):
    m = Model(TILES, seed)
    m.box(wallmat, (0, tall / 2 - .5, 0), (w, tall + 1, d), None, .03, 1, along=1)
    for x in (-1, 1):
        for z in (-1, 1): m.box('stone', (x * w / 2, tall / 2, z * d / 2), (.4, tall, .4), None, .04)
    ridge = tall + d * .42
    for s in (1, -1):
        slope = np.arctan2(ridge - tall, d / 2)
        length = np.hypot(ridge - tall, d / 2) + .4
        m.box('slate', (0, (ridge + tall) / 2 - .06, s * (d / 4 + .12)), (w + .5, .14, length), spin((1, 0, 0), s * slope), .02, along=2)
        gable = [(s * w / 2, tall - .02, -d / 2), (s * w / 2, tall - .02, d / 2), (s * w / 2, ridge - .1, 0)]
        m.put(wallmat, gable, [(s, 0, 0)] * 3, [(p[2] / 3, p[1] / 3) for p in gable], [(0, 2, 1) if s > 0 else (0, 1, 2)])
    for x in (-w * .38, w * .4):
        m.box('stone', (x, ridge + .35, 0), (.7, 1.5, .7), None, .04)
        for q in (-.15, .15): m.lathe('scarlet', np.array((x, ridge + 1.1, q)), [(.12, 0), (.1, .35), (.07, .35)], 10, .6)
    k = 0
    for floor in range(2):
        for x in np.linspace(-w / 2 + 1.1, w / 2 - 1.1, 4):
            y = 1.5 + floor * 2.3
            if floor == 0 and abs(x) < 1 and x > 0:
                m.box('timber', (x, 1.1, d / 2 + .02), (1, 2.1, .12), None, .02, .6); continue
            m.box('white', (x, y, d / 2 + .01), (1.15, 1.4, .14), None, .02, .8)
            m.box('lit' if lit >> k & 1 else 'dark', (x, y, d / 2 + .055), (.9, 1.15, .08), None, .005)
            m.box('white', (x, y, d / 2 + .1), (.06, 1.15, .04), None, .005, .8); m.box('white', (x, y + .1, d / 2 + .1), (.9, .06, .04), None, .005, .8)
            m.box('stone', (x, y - .78, d / 2 + .1), (1.35, .14, .3), None, .02)
            k += 1
    m.shade(16, 1.5, .4)
    g.model(name, m, mats)
house('house-0', 8.6, 5.6, 4.9, 0b0101101, 'plaster', 30)
house('house-1', 7.2, 5.2, 4.7, 0b1010010, 'stone', 31)
for name in ('cliff', 'grass'): g.swatch(name, mats[name])
g.save(OUT)
