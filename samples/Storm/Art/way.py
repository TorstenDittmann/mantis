"""Build what the captain meets between the bridge and the bow: python way.py SOURCES ../Assets/way.glb. SOURCES comes from scans.py.

The nodes "set" and "hold" stand in the ship's own meters, like ship.py. Route.cs holds where a person can walk on them.
Everything that a person should follow or hold on to is yellow.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from shapes import Glb, Model, TAU, photo, plain, spin, unit
import scans

SOURCES, OUT = sys.argv[1:3]
rng = np.random.default_rng(5)
pic = lambda name, slot: f'{SOURCES}/t/{name}/{slot}.jpg'
DECK, FORE, HATCH = 10., 13.2, 12.5
bay = lambda b: -49 + 14.2 * b
gap = lambda g: bay(g) - 7.1

TILES = dict(white=3.4, steel=1.6, rust=2.2, tread=1.1, yellow=1.6, dark=.8, red=1, orange=1, black=1, sign=1, lamp=1, beacon=1, primer=2.8, floor=2.2, pipe=1.2, case=1, label=1, glove=.35, coat=.6, band=1,
             skin=3, coral=1, pane=1, wood=1.3, rope=.4)
part = lambda: Model(TILES)


def face(model, mat, p, n, uv=((0, 1), (1, 1), (1, 0), (0, 0)), tint=1):
    p = np.asarray(p, float)
    t = [(0, 1, 2), (0, 2, 3)] if np.cross(p[1] - p[0], p[2] - p[0]) @ np.asarray(n, float) > 0 else [(0, 2, 1), (0, 3, 2)]
    model.put(mat, p, [unit(n)] * 4, uv, t, tint)


SIGNS = ['TO THE BOW', 'WAY THROUGH THE HOLD', 'HOLD ON HERE', 'BRIDGE', 'FIRE POINT', 'WATERTIGHT DOOR']
def sign(model, k, middle, right, high, n, tint=1):
    """One of the painted signs. right is half of its width as a vector."""
    middle, right, up = np.asarray(middle, float), np.asarray(right, float), np.array((0, high / 2, 0))
    a, b = k / len(SIGNS), (k + 1) / len(SIGNS)
    face(model, 'sign', [middle - right - up, middle + right - up, middle + right + up, middle - right + up], n, ((0, b), (1, b), (1, a), (0, a)), tint)
    back = middle - .012 * np.asarray(n, float)
    face(model, 'steel', [back - right - up, back + right - up, back + right + up, back - right + up], -np.asarray(n, float), tint=.8)


def rail(model, path, posts=1.5, mat='yellow', high=1.08):
    """A hand rail with a wire below it."""
    path = np.asarray(path, float)
    for a, b in zip(path, path[1:]):
        for h, r in ((high, .026), (high * .52, .014)): model.tube(mat if h == high else 'steel', [a + (0, h, 0), b + (0, h, 0)], r, 8, .95)
        n = max(1, int(round(np.linalg.norm(b - a) / posts)))
        for i in range(n + 1): model.tube('steel', [a + (b - a) * i / n, a + (b - a) * i / n + (0, high, 0)], .022, 6, .9)


def stairs(model, a, b, wide, across, rails=(1, -1), rise=.24):
    """Steps from one point to a higher one. across points to one side."""
    a, b, across = np.asarray(a, float), np.asarray(b, float), np.asarray(across, float)
    n = int(round((b[1] - a[1]) / rise))
    way = unit((b - a) * (1, 0, 1))
    turn = np.array([way, (0, 1, 0), np.cross(way, (0, 1, 0))])
    deep = np.linalg.norm((b - a) * (1, 0, 1)) / n
    for i in range(n):
        p = a + (b - a) * (i + .5) / n
        model.box('tread', p + (0, (b[1] - a[1]) / n / 2 - .02, 0), (deep + .05, .04, wide), turn, .006, .85, along=2)
        model.box('yellow', p + (0, (b[1] - a[1]) / n / 2 - .018, 0) - way * deep * .5, (.035, .045, wide), turn, .004, .9)
    for s in (1, -1): model.bar('steel', a + across * s * wide / 2 - (0, .02, 0), b + across * s * wide / 2 - (0, .02, 0), .06, .26, .01, .8)
    for s in rails:
        rail(model, [a + across * s * (wide / 2 + .02), b + across * s * (wide / 2 + .02)], 1.2)


m, lit = part(), part()

# 1. The gaps between the first bays are closed with a gate, so that the way along the rail is the only one.
for a, b, z in ((-61.9, -55.6, 9.9), (gap(1) - .55, gap(1) + .55, 12.72)):
    for h in (.35, .75, 1.15): m.tube('yellow', [(a, DECK + h, z), (b, DECK + h, z)], .028, 8)
    for u in np.linspace(a, b, 5 if b - a > 2 else 2): m.tube('yellow', [(u, DECK, z), (u, DECK + 1.2, z)], .034, 8)
    c, e = (a + b) / 2, min((b - a) / 2 - .05, 1.3)
    face(m, 'sign', [(c - e, DECK + .5, z + .04), (c + e, DECK + .5, z + .04), (c + e, DECK + 1.0, z + .04), (c - e, DECK + 1.0, z + .04)], (0, 0, 1), ((0, 1 / 6), (1, 1 / 6), (1, 0), (0, 0)))

# 2. Steps from the walk to the top of the third hatch, and down again to port after the fourth.
stairs(m, (-26.4, DECK, 13.12), (-22.6, HATCH, 13.12), 1.05, (0, 0, 1), rails=(1,))
m.box('tread', (-21.7, HATCH - .05, 13.0), (1.9, .08, 1.4), None, .01, .8)
rail(m, [(-22.6, HATCH, 13.68), (-20.8, HATCH, 13.68), (-20.8, HATCH, 12.4)], 1)
m.box('steel', (-21.7, HATCH - .8, 13.6), (1.7, 1.5, .1), None, .02, .6)
stairs(m, (0, DECK, -13.12), (-3.9, HATCH, -13.12), 1.05, (0, 0, 1), rails=(-1,))
m.box('tread', (-4.7, HATCH - .05, -13.0), (1.7, .08, 1.4), None, .01, .8)
rail(m, [(-3.9, HATCH, -13.68), (-5.5, HATCH, -13.68), (-5.5, HATCH, -12.4)], 1)
# A gangway between the two hatches.
m.box('tread', (gap(3), HATCH + .02, -4), (1.9, .06, 1.6), None, .01, .9)
rail(m, [(gap(3) - .8, HATCH, -3.2), (gap(3) + .8, HATCH, -3.2)], .8)
rail(m, [(gap(3) - .8, HATCH, -4.8), (gap(3) + .8, HATCH, -4.8)], .8)
# Rails at the ends of the hatches, so that nobody has to guess where the way is.
for u, a, b in ((-14.15, -7.2, -4.9), (-14.15, -3.1, -1.9), (-12.95, -12, -4.9), (-12.95, -3.1, 12)): rail(m, [(u, HATCH, a), (u, HATCH, b)], 1.6)
# Rails along the edges of the hatches that are walked on, with a kerb that stops what slides.
for z in (12.3, -12.3):
    for a, b in ((-27, -23) if z > 0 else (-27, -14.2), (-20.7, -14.2) if z > 0 else (-13, -5.6), (-13, .1) if z > 0 else (-3.8, .1)):
        rail(m, [(a, HATCH, z), (b, HATCH, z)], 1.6)
        m.box('steel', ((a + b) / 2, HATCH + .09, z), (b - a, .2, .12), None, .02, .7)
# The refuge between the two sliding containers: posts across the hatch with a chain, and a painted lane.
for z in np.arange(-10.5, 10.6, 3.5):
    for u in (-.62, .62):
        m.box('steel', (-6.42 + u, HATCH + .06, z), (.3, .1, .3), None, .02, .8)
        m.tube('yellow', [(-6.42 + u, HATCH, z), (-6.42 + u, HATCH + 1.15, z)], .055, 10)
    m.box('yellow', (-6.42, HATCH + .022, z), (.9, .02, 1.7), None, .004, .8)
# 4. A deckhouse on the port walk that leads down, and one that comes up on the seventh hatch.
def booth(middle, way, k, deck):
    """A steel hut with a door. way is the side of the door along X."""
    x, z = middle
    m.box('white', (x, deck + 1.2, z), (1.7, 2.4, 1.75), None, .06, .8)
    m.box('white', (x, deck + 2.45, z), (2.0, .1, 2.0), None, .03, .9)
    d = x + way * .87
    m.box('steel', (d, deck + 1.05, z), (.06, 2.0, .95), None, .03, .5)
    m.box('yellow', (d + way * .03, deck + 1.05, z), (.05, 1.86, .80), None, .06, .85)
    m.ring('steel', (d + way * .10, deck + 1.1, z), (way, 0, 0), .17, .018, 1, 20, 8)
    for a in range(3): m.tube('steel', [(d + way * .10, deck + 1.1 - .17 * np.cos(a * TAU / 6), z - .17 * np.sin(a * TAU / 6)), (d + way * .10, deck + 1.1 + .17 * np.cos(a * TAU / 6), z + .17 * np.sin(a * TAU / 6))], .012, 6)
    sign(m, k, (d + way * .05, deck + 2.23, z), (0, 0, -way * .72), .24, (way, 0, 0))
    lit.lathe('lamp', np.array((d + way * .16, deck + 2.52, z)), [(0, -.12), (.10, -.10), (.11, .04), (0, .06)], 12)
    m.box('dark', (d + way * .1, deck + 2.6, z), (.3, .06, .3), None, .02)
booth((27.4, -13.7), -1, 1, DECK)
booth((44.6, 3.0), 1, 0, HATCH)
# 5. The two empty hatches: a plate over the gap, rails to lee, and posts to hold on to.
m.box('tread', (gap(8), HATCH + .02, 0), (1.9, .06, 18.8), None, .01, .85)
POSTS = [(48.5, 3.0), (54.2, -4.2), (60.8, 3.4), (67.0, -2.8)]
def post(x, z, deck, high=1.75):
    m.box('steel', (x, deck + .05, z), (.7, .1, .7), None, .03, .7)
    for a in range(4):
        q = np.array((np.cos(a * TAU / 4 + .78), 0, np.sin(a * TAU / 4 + .78)))
        m.bar('steel', np.array((x, deck, z)) + q * .42, np.array((x, deck + .7, z)) + q * .1, .03, .10, .01, .8)
    m.tube('yellow', [(x, deck, z), (x, deck + high, z)], .11, 16)
    for h in (.35, .75, 1.15, 1.55): m.tube('black', [(x, deck + h - .09, z), (x, deck + h + .09, z)], .114, 16)
    m.ring('steel', (x, deck + 1.22, z), (0, 1, 0), .27, .022, 1, 24, 8)
    for a in range(4): m.tube('steel', [(x, deck + 1.22, z), (x + .27 * np.cos(a * TAU / 4), deck + 1.22, z + .27 * np.sin(a * TAU / 4))], .015, 6)
    lit.lathe('lamp', np.array((x, deck + high + .04, z)), [(0, 0), (.10, 0), (.12, .06), (.12, .18), (.08, .24), (0, .25)], 14)
    m.lathe('dark', np.array((x, deck + high + .26, z)), [(.13, 0), (.13, .03), (0, .06)], 14)
for x, z in POSTS: post(x, z, HATCH)
# A life line from post to post.
for (a, b), (c, d) in zip([(45.6, 3.9)] + POSTS, POSTS + [(71.0, 1.1)]):
    u = np.linspace(0, 1, 14)
    m.tube('rope', np.stack([a + (c - a) * u, HATCH + 1.25 - .55 * (4 * u * (1 - u)), b + (d - b) * u], 1), .016, 6)
for a, b, w in ((43.95, 56.85, 12.2), (58.15, 71.05, 9.8)):
    rail(m, [(a, HATCH, -w), (b, HATCH, -w)], 1.6)
    # To windward only stumps are left of it.
    for u in np.arange(a + .2, b, 1.62):
        h = .15 + .5 * rng.random()
        m.tube('steel', [(u, HATCH, w), (u + (rng.random() - .5) * .3, HATCH + h, w - .25 * rng.random())], .022, 6, .8)
# 6. The way up to the bow.
x0, x1 = 70.9, 77.3
m.box('tread', ((x0 + x1) / 2, (HATCH + FORE) / 2 - .02, 0), (np.hypot(x1 - x0, FORE - HATCH), .07, 2.1), spin((0, 0, 1), np.arctan2(FORE - HATCH, x1 - x0)), .01, .9)
for s in (1, -1):
    rail(m, [(x0 + .1, HATCH, 1.05 * s), (x1, FORE, 1.05 * s)], 1.1)
    m.bar('steel', (x0, HATCH - .1, .95 * s), (x1, FORE - .1, .95 * s), .1, .3, .02, .7)
    m.bar('steel', (74.1, DECK, .95 * s), (74.1, 12.7, .95 * s), .16, .16, .02, .7)
sign(m, 0, (70.98, HATCH + .75, 1.9), (0, 0, .62), .24, (-1, 0, 0))
# Things to hold on to at the foremast.
for h in (1.0, 1.35): m.ring('yellow', (84.2, FORE + h, 0), (0, 1, 0), .62, .028, 1, 32, 8)
for a in range(6):
    q = np.array((np.cos(a * TAU / 6), 0, np.sin(a * TAU / 6)))
    for h in (1.0, 1.35): m.tube('steel', [np.array((84.2, FORE + h, 0)) + q * .4, np.array((84.2, FORE + h, 0)) + q * .62], .016, 6)
# The place where the line of the helicopter comes down: a painted circle with an H.
c = np.array((95., FORE + .012, 0))
a = np.linspace(0, TAU, 41)
m.grid('yellow', np.stack([np.stack([c[0] + r * np.cos(a), np.full(41, c[1]), c[2] + r * np.sin(a)], 1) for r in (1.75, 2.0)]), np.zeros((2, 41, 2)), .9, flip=True)
for z in (-.55, .55): m.box('yellow', c + (0, 0, z), (1.7, .012, .22), None, .002, .9)
m.box('yellow', c, (.22, .012, 1.1), None, .002, .9)
# The box with the extinguisher.
m.box('red', (3.2, DECK + 1.25, -12.66), (.55, .95, .26), None, .03, .8)
sign(m, 4, (3.2, DECK + 1.95, -12.80), (-.42, 0, 0), .2, (0, 0, -1))

# The flooded hold. It lies under the sixth and seventh bay. x 28 to 53, z -9 to 9, floor at 0.
h, hl = part(), part()
X0, X1, W, TOP, MID = 28., 53., 9., 8.6, 42.
def sheet(mat, p, uv, tint, flip): h.grid(mat, p, uv, tint, flip=flip)
def wall(a, b, y0, y1, n, mat='primer', tint=.8):
    a, b = np.array(a, float), np.array(b, float)
    u, v = np.meshgrid(np.linspace(0, 1, max(2, int(np.linalg.norm(b - a) / 1.2) + 1)), np.linspace(y0, y1, max(2, int((y1 - y0) / 1.2) + 1)))
    p = np.stack([a[0] + (b[0] - a[0]) * u, v, a[1] + (b[1] - a[1]) * u], -1)
    uv = np.stack([u * np.linalg.norm(b - a), -v], -1) / TILES[mat]
    q = np.cross(p[1, 0] - p[0, 0], p[0, 1] - p[0, 0]) @ np.array((n[0], 0, n[1]))
    h.grid(mat, p, uv, tint, flip=q < 0)
x, z = np.meshgrid(np.linspace(X0, X1, 21), np.linspace(-W, W, 16), indexing='ij')
p = np.stack([x, np.zeros_like(x), z], -1)
h.grid('floor', p, p[..., [0, 2]] / TILES['floor'], .7, flip=True)
h.grid('primer', p + (0, TOP, 0), p[..., [0, 2]] / TILES['primer'], .45)
for s in (1, -1): wall((X0, W * s), (X1, W * s), 0, TOP, (0, -s))
wall((X0, -W), (X0, W), 0, TOP, (1, 0)); wall((X1, -W), (X1, W), 0, TOP, (-1, 0))
# Frames along the sides and beams under the hatch.
for u in np.arange(X0 + .8, X1, 1.6):
    if abs(u - MID) < .5: continue
    for s in (1, -1):
        h.box('primer', (u, TOP / 2, s * (W - .17)), (.03, TOP, .34), None, .006, .7)
        h.box('primer', (u, TOP / 2, s * (W - .34)), (.16, TOP, .03), None, .006, .8)
    h.box('primer', (u, TOP - .22, 0), (.03, .44, 2 * W), None, .006, .5)
    h.box('primer', (u, TOP - .44, 0), (.2, .03, 2 * W), None, .006, .55)
for y in (2.9, 5.8):
    for s in (1, -1): h.box('primer', ((X0 + X1) / 2, y, s * (W - .25)), (X1 - X0, .03, .5), None, .006, .7)
# The bulkhead with the watertight door, z 2.2 to 3.8.
DOOR = (3.0, .82, 2.25)
for a, b, y0, y1 in ((-W, DOOR[0] - DOOR[1], 0, TOP), (DOOR[0] + DOOR[1], W, 0, TOP), (DOOR[0] - DOOR[1], DOOR[0] + DOOR[1], DOOR[2], TOP), (DOOR[0] - DOOR[1], DOOR[0] + DOOR[1], 0, .16)):
    h.box('primer', (MID, (y0 + y1) / 2, (a + b) / 2), (.12, y1 - y0, b - a), None, .01, .8)
for z in np.arange(-W + .9, W, 1.5):
    if DOOR[0] - 1.1 < z < DOOR[0] + 1.1: continue
    h.box('primer', (MID - .14, TOP / 2, z), (.18, TOP, .05), None, .01, .75)
    h.box('primer', (MID + .14, TOP / 2, z), (.18, TOP, .05), None, .01, .75)
for z in (DOOR[0] - DOOR[1] - .06, DOOR[0] + DOOR[1] + .06): h.box('yellow', (MID, DOOR[2] / 2 + .05, z), (.26, DOOR[2] + .1, .12), None, .02, .9)
for y in (.14, DOOR[2] + .05): h.box('yellow', (MID, y, DOOR[0]), (.26, .12, 2 * DOOR[1] + .24), None, .02, .9)
sign(h, 5, (MID - .16, DOOR[2] + .42, DOOR[0]), (0, 0, .85), .27, (-1, 0, 0))
# Columns with a band at the height of a hand.
COLUMNS = [(33.8, 3.2), (33.8, -3.2), (38.4, 3.2), (38.4, -3.2), (45.8, 0), (45.8, -5.2), (49.6, 2.2), (49.6, -3.2)]
for x, z in COLUMNS:
    h.box('primer', (x, TOP / 2, z), (.10, TOP, .34), None, .01, .9)
    for u in (-.16, .16): h.box('primer', (x, TOP / 2, z + u), (.34, TOP, .04), None, .01, .9)
    h.box('steel', (x, .05, z), (.7, .1, .7), None, .02, .7)
    h.ring('yellow', (x, 1.25, z), (0, 1, 0), .34, .026, 1, 28, 8)
    for y in (1.0, 1.5): h.box('yellow', (x, y, z), (.37, .14, .40), None, .02, .9)
# Landings and stairs at both ends.
def landing(x0, x1, z0, z1, y):
    h.box('tread', ((x0 + x1) / 2, y - .05, (z0 + z1) / 2), (x1 - x0, .08, z1 - z0), None, .01, .8)
    for x in (x0 + .1, x1 - .1):
        for z in (z0 + .1, z1 - .1): h.box('steel', (x, y / 2, z), (.12, y, .12), None, .02, .7)
landing(28.1, 30.6, -8.8, -6.3, 4.2)
stairs(h, (35.4, 0, -8.0), (30.5, 4.2, -8.0), 1.2, (0, 0, 1), rails=(1,))
rail(h, [(30.5, 4.2, -7.3), (30.5, 4.2, -6.35), (28.2, 4.2, -6.35)], 1)
landing(50.3, 52.9, 6.3, 8.8, 4.2)
stairs(h, (45.4, 0, 8.0), (50.4, 4.2, 8.0), 1.2, (0, 0, 1), rails=(-1,))
rail(h, [(50.4, 4.2, 7.3), (50.4, 4.2, 6.35), (52.8, 4.2, 6.35)], 1)
for x, z, way in ((28.12, -7.6, 1), (52.88, 7.6, -1)):
    h.box('yellow', (x, 5.25, z), (.08, 2.0, .95), None, .05, .8)
    h.ring('steel', (x + way * .1, 5.3, z), (way, 0, 0), .17, .018, 1, 20, 8)
sign(h, 0, (52.88, 6.55, 7.6), (0, 0, .72), .24, (-1, 0, 0))
# Pipes, trays with cables, and a pump that has drowned.
# Those to starboard climb before the stairs, so that they pass over the captain's head there.
for s, low, high, bend, r, tint in ((1, 3.4, 7.3, 43.5, .16, .9), (1, 3.85, 7.72, 43.0, .09, .7), (-1, 6.75, 6.75, 0, .22, .9), (-1, 7.25, 7.25, 0, .10, .7)):
    z = s * (W - .75)
    way = [(X0, low, z), (X1, high, z)]
    if bend: way[1:1] = [(bend - .3, low, z), (bend - .09, low + .09, z), (bend, low + .3, z), (bend, high - .3, z), (bend + .09, high - .09, z), (bend + .3, high, z)]
    h.tube('pipe', way, r, 14, tint)
    for u in np.arange(X0 + 1.7, X1, 3.2):
        if abs(u - bend) < 1.2: continue
        y = low if u < bend else high
        h.lathe('pipe', np.array((u, y, z)), [(r, -.06), (r * 1.5, -.06), (r * 1.5, .06), (r, .06)], 16, .8, axis=(1, 0, 0))
        h.box('steel', (u + .8, y, z + s * .3), (.08, .1, .6), None, .01, .7)
for z in (-1.4, 1.6): h.box('steel', ((X0 + X1) / 2, TOP - .62, z), (X1 - X0, .1, .45), None, .01, .6)
for k in range(9):
    # Torn cables hang down.
    x, z = X0 + 3 + 2.6 * k, -1.4 + 3 * (k % 2) + rng.random() * .3
    d = .8 + 2.2 * rng.random()
    u = np.linspace(0, 1, 9)
    h.tube('black', np.stack([x + .25 * np.sin(u * 3 + k), TOP - .6 - d * u, z + .2 * np.sin(u * 2 + 2 * k)], 1), .018, 6)
h.box('steel', (31.2, .35, 5.6), (1.6, .7, 1.1), None, .05, .7)
h.lathe('pipe', np.array((30.6, 1.0, 5.6)), [(0, -.1), (.42, -.1), (.46, .0), (.46, 1.0), (.36, 1.1), (0, 1.1)], 20, .8, axis=(1, 0, 0))
h.tube('pipe', [(31.8, 1.0, 5.6), (32.5, 1.0, 5.6), (32.8, 1.3, 5.9), (32.8, 3.0, 7.6), (32.8, 3.4, 8.2)], .13, 12, .8)
# Beacons on the columns and lamps in cages.
for x, z in COLUMNS[::2]: hl.lathe('beacon', np.array((x - .24, 2.75, z)), [(0, 0), (.09, 0), (.09, .14), (.05, .2), (0, .2)], 12); h.box('dark', (x - .2, 2.7, z), (.2, .06, .2), None, .02)
for x, z in ((28.35, -7.6), (52.7, 7.6), (MID - .2, DOOR[0])):
    y = 6.95 if x != MID - .2 else 3.0
    hl.lathe('lamp', np.array((x, y, z)), [(0, -.06), (.12, -.04), (.12, .08), (0, .1)], 12)

# The door swings about its hinge, which is the origin. It fills z -1.6 to 0.
door, wheel = part(), part()
door.box('primer', (0, 1.15, -.82), (.07, 2.0, 1.56), None, .10, 1.1)
door.box('steel', (-.05, 1.15, -.82), (.04, 1.7, 1.26), None, .08, .9)
for y in (.35, 1.15, 1.95): door.box('steel', (.0, y, -.02), (.16, .14, .2), None, .02, .8)
for y in (.45, 1.85):
    for z in (-.3, -1.35): door.box('yellow', (-.08, y, z), (.05, .08, .3), None, .01, .9)
wheel.ring('red', (0, 0, 0), (1, 0, 0), .27, .024, 1, 36, 10)
wheel.lathe('steel', np.array((0., 0, 0)), [(0, -.05), (.06, -.05), (.06, .12), (0, .12)], 14, 1, axis=(1, 0, 0))
for a in range(5): wheel.tube('red', [(0, 0, 0), (0, .27 * np.cos(a * TAU / 5), .27 * np.sin(a * TAU / 5))], .015, 8)

# The case. It hangs from its handle: the middle of the handle is the origin, the long side runs along X.
case, green = part(), part()
case.box('case', (0, -.20, 0), (.46, .145, .19), None, .035, 1)
case.box('case', (0, -.345, 0), (.46, .135, .19), None, .035, .92)
case.box('black', (0, -.272, 0), (.468, .014, .198), None, .005, 1)
for x in (-.15, -.05, .05, .15):
    for s in (1, -1): case.box('case', (x, -.36, s * .097), (.030, .09, .012), None, .005, .9)
for x in (-.225, .225):
    for z in (-.09, .09):
        for y in (-.155, -.385): case.box('black', (x * .985, y, z * .98), (.036, .036, .032), None, .004, 1)
for x in (-.185, .185): case.box('black', (x, -.268, .101), (.036, .070, .014), None, .005, 1.6)
for x in (-.075, .075): case.tube('black', [(x, -.13, 0), (x, -.06, 0), (x * .82, -.012, 0)], .012, 10)
case.tube('black', [(-.063, 0, 0), (.063, 0, 0)], .017, 12)
face(case, 'label', [(-.15, -.262, .0972), (.15, -.262, .0972), (.15, -.158, .0972), (-.15, -.158, .0972)], (0, 0, 1), ((0, .49), (1, .49), (1, 0), (0, 0)))
face(case, 'label', [(.15, -.262, -.0972), (-.15, -.262, -.0972), (-.15, -.158, -.0972), (.15, -.158, -.0972)], (0, 0, -1), ((0, .49), (1, .49), (1, 0), (0, 0)))
face(case, 'label', [(-.21, -.1262, .078), (-.085, -.1262, .078), (-.085, -.1262, -.078), (-.21, -.1262, -.078)], (0, 1, 0), ((0, 1), (.5, 1), (.5, .5), (0, .5)))
face(case, 'label', [(.085, -.1262, .078), (.21, -.1262, .078), (.21, -.1262, -.078), (.085, -.1262, -.078)], (0, 1, 0), ((.5, 1), (1, 1), (1, .5), (.5, .5)))
green.lathe('lamp', np.array((0, -.128, .06)), [(0, 0), (.011, 0), (.011, .006), (0, .008)], 12)

# A left hand in a glove around a bar along X, with the sleeve of an oilskin coat.
hand = part()
hand.box('glove', (-.004, .036, -.006), (.094, .038, .078), spin((1, 0, 0), -.25), .017, 1)
for k, x in enumerate((-.036, -.012, .013, .037)):
    r = .0135 - (.0015 if k in (0, 3) else 0)
    a = np.linspace(.35, 4.0, 9)
    reach = .0335
    hand.tube('glove', np.stack([np.full(9, x), reach * np.cos(a - .1) + .002, reach * np.sin(a - .1)], 1), np.r_[r * 1.12, np.full(6, r), r * .95, r * .8], 9, .95)
hand.tube('glove', [(-.030, .040, -.040), (-.006, .030, -.046), (.020, .012, -.040), (.040, -.004, -.030)], [.019, .017, .015, .011], 9, 1)
arm = unit((-.80, .30, -.30))
wrist = np.array((-.040, .046, -.012))
hand.tube('glove', [wrist, wrist + arm * .07], [.032, .036], 14, .9)
hand.tube('band', [wrist + arm * .065, wrist + arm * .085], [.041, .042], 16, 1)
fold = np.linspace(0, 2.2, 34)
hand.tube('coat', wrist + arm * (.08 + .50 * fold[:, None]), .047 + .022 * np.minimum(fold, 1.4) + .0035 * np.sin(fold * 31) * (1 - .4 * fold), 18, 1)
hand.tube('band', [wrist + arm * .20, wrist + arm * .25], [.0585, .0600], 18, 1)

# The helicopter of the coast guard. Its middle is the cabin, X points ahead.
heli, glass, rotor, tail, basket, hlamp = (part() for _ in range(6))
xs = np.array([4.6, 4.45, 4.1, 3.5, 2.8, 2.0, 1.0, -.5, -2.0, -3.0, -4.0, -5.5, -7.5, -9.2])
top = np.array([-.55, -.30, .05, .52, .92, 1.12, 1.22, 1.24, 1.22, 1.10, .90, .78, .72, .70])
low = np.array([-.75, -1.0, -1.18, -1.32, -1.38, -1.40, -1.40, -1.40, -1.36, -1.05, -.45, -.05, .20, .34])
wide = np.array([.10, .42, .72, .96, 1.10, 1.16, 1.18, 1.18, 1.12, .86, .56, .36, .26, .20])
a = np.linspace(0, TAU, 33)
def ring(i, grow=0.):
    c, r = (top[i] + low[i]) / 2, (top[i] - low[i]) / 2 + grow
    p = lambda v, n: np.sign(v) * np.abs(v) ** (2 / n)
    return np.stack([np.full(33, xs[i]), c + r * p(np.sin(a), 2.8), (wide[i] + grow) * p(np.cos(a), 2.8)], 1)
body = np.array([ring(i) for i in range(len(xs))])
heli.grid('skin', body, np.stack([body[..., 0], body[..., 1]], -1) / 14 + (.5, .5), 1, wrap=True, flip=True)
# Panes sit a hand's breadth over the skin.
def pane(i0, i1, lo, hi):
    k = np.where((a >= lo) & (a <= hi))[0]
    q = np.array([ring(i, .015)[k] for i in range(i0, i1 + 1)])
    glass.grid('pane', q, q[..., [0, 1]], 1, flip=True)
pane(2, 4, .25, 1.45); pane(2, 4, TAU / 2 - 1.45, TAU / 2 - .25)
pane(5, 6, .22, .75); pane(5, 6, TAU / 2 - .75, TAU / 2 - .22); pane(7, 8, .22, .75); pane(7, 8, TAU / 2 - .75, TAU / 2 - .22)
heli.box('coral', (-.6, 1.55, 0), (4.4, .75, 1.5), None, .28, .9)
for s in (1, -1):
    heli.lathe('dark', np.array((1.6, 1.6, .5 * s)), [(0, -.05), (.24, -.05), (.27, .2), (.27, .5)], 16, 1, axis=(-1, 0, 0))
    heli.tube('dark', [(-2.6, 1.6, .55 * s), (-3.1, 1.62, .8 * s)], [.2, .22], 14)
    heli.box('coral', (-.8, -1.25, 1.35 * s), (2.6, .5, .55), None, .2, .8)
    heli.lathe('black', np.array((-1.3, -1.62, 1.35 * s)), [(0, -.12), (.34, -.12), (.34, .12), (0, .12)], 18, 1, axis=(0, 0, 1))
    heli.box('coral', (-8.6, .60, .75 * s), (.7, .07, 1.3), None, .03, .9)
heli.lathe('black', np.array((3.0, -1.72, 0)), [(0, -.12), (.26, -.12), (.26, .12), (0, .12)], 18, 1, axis=(0, 0, 1))
heli.bar('steel', (3.0, -1.3, 0), (3.0, -1.72, 0), .1, .1)
heli.bar('coral', (-8.6, .6, 0), (-9.9, 2.7, 0), .16, .9, .05, 1)
heli.tube('steel', [(-.6, 1.8, 0), (-.6, 2.35, 0)], .14, 12)
# The winch over the open door.
heli.bar('steel', (.6, 1.12, .8), (.6, 1.12, 1.75), .1, .12)
heli.lathe('dark', np.array((.6, 1.0, 1.7)), [(0, -.18), (.16, -.18), (.16, .18), (0, .18)], 14, 1, axis=(1, 0, 0))
face(heli, 'dark', [(-.4, -1.1, 1.2), (1.5, -1.1, 1.2), (1.5, .8, 1.16), (-.4, .8, 1.16)], (0, 0, 1))
hlamp.lathe('lamp', np.array((2.6, -1.45, .35)), [(0, -.02), (.16, 0), (.18, .1), (0, .12)], 16, 1, axis=(-.6, 1, 0))
for p in ((-9.95, 2.75, 0), (.2, -1.42, 0)): hlamp.lathe('beacon', np.array(p), [(0, 0), (.08, .02), (.06, .12), (0, .14)], 10)
for k in range(5):
    q = spin((0, 1, 0), k * TAU / 5)
    rotor.box('dark', np.array((3.85, .03, 0)) @ q, (6.3, .035, .36), q, .015, 1.6)
    rotor.bar('steel', np.array((.1, 0, 0)) @ q, np.array((.9, .02, 0)) @ q, .16, .08)
rotor.lathe('steel', np.array((0., 0, 0)), [(0, -.12), (.28, -.1), (.22, .12), (0, .2)], 16)
for k in range(4):
    q = spin((0, 0, 1), k * TAU / 4)
    tail.box('dark', np.array((.72, 0, 0)) @ q, (1.2, .18, .03), q, .01, 1.6)
# The basket at the end of the line. The hook is the origin.
W2, D2 = .52, .34
for y in (-1.55, -1.12):
    basket.tube('orange', [(-W2, y, -D2), (W2, y, -D2), (W2, y, D2), (-W2, y, D2)], .028, 10, closed=True)
for x in np.linspace(-W2, W2, 5):
    for z in (-D2, D2): basket.tube('steel', [(x, -1.55, z), (x, -1.12, z)], .010, 6)
for z in np.linspace(-D2, D2, 6): basket.tube('steel', [(-W2, -1.55, z), (W2, -1.55, z)], .010, 6)
for x in (-W2, W2):
    for z in (-D2, D2): basket.tube('steel', [(x, -1.12, z), (0, -.12, 0)], .010, 6)
    basket.lathe('orange', np.array((x * 1.02, -1.13, -.2)), [(0, 0), (.07, 0), (.07, .4), (0, .4)], 12, 1, axis=(0, 0, 1))
basket.ring('steel', (0, -.06, 0), (0, 0, 1), .06, .014)
basket.lathe('steel', np.array((0., .02, 0)), [(0, 0), (.06, .02), (.06, .22), (0, .26)], 12)

# Scanned things.
props = {}
def prop(name, count, move, into, size=512):
    for k, (key, (p, n, uv, t)) in enumerate(scans.scan(SOURCES, name, count).items()):
        mat = f'{name}-{k}'
        q, w = move(p), move(p + n * .01)
        into.tiles[mat] = 1
        into.put(mat, q, unit(w - q), uv, t)
        props.setdefault(mat, (name, size, key))
torch, bottle, drum, carton = (part() for _ in range(4))
SCANS = [('pastic_torch_6v', 3000, torch, 1024), ('korean_fire_extinguisher_01', 3000, bottle, 1024), ('Barrel_01', 1600, drum, 512), ('cardboard_box_01', 700, carton, 512)]
for name, count, into, size in SCANS: prop(name, count, lambda p: p, into, size)
for name, _, into, _ in SCANS:
    q = np.concatenate([np.concatenate(v[0]) for v in into.parts.values()])
    print(name, q.min(0).round(3), q.max(0).round(3))

print('light')
m.shade(rays=30, reach=2.5, dark=.45, blockers={'white', 'steel', 'tread', 'yellow', 'red'})
h.shade(rays=36, reach=3.5, dark=.30, blockers={'primer', 'floor', 'steel', 'tread', 'pipe', 'yellow'})
heli.shade(rays=24, reach=1.5, dark=.5)
case.shade(rays=24, reach=.12, dark=.45)
hand.shade(rays=24, reach=.05, dark=.45)

def signs():
    im = Image.new('RGB', (768, 768)); d = ImageDraw.Draw(im)
    for i, t in enumerate(SIGNS):
        back, fore = ((206, 150, 18), (18, 18, 18)) if i in (0, 2) else ((150, 20, 16), (236, 232, 222)) if i == 4 else ((24, 74, 46), (236, 236, 228))
        d.rectangle([0, 128 * i, 768, 128 * i + 128], back); d.rectangle([7, 128 * i + 7, 761, 128 * i + 121], None, fore, 4)
        f = ImageFont.load_default(74)
        if i == 0:
            d.text((330, 64), t, fore, f, anchor='mm'); d.polygon([(610, 50), (668, 50), (668, 28), (728, 64), (668, 100), (668, 78), (610, 78)], fore)
        else: d.text((384, 128 * i + 64), t, fore, ImageFont.load_default(74 if len(t) < 14 else 56), anchor='mm')
    return im
def label():
    im = Image.new('RGB', (1024, 1024), (232, 232, 226)); d = ImageDraw.Draw(im)
    cross = lambda x, y, r: (d.rectangle([x - r, y - r * .34, x + r, y + r * .34], (16, 120, 66)), d.rectangle([x - r * .34, y - r, x + r * .34, y + r], (16, 120, 66)))
    d.rectangle([10, 10, 1013, 501], None, (16, 120, 66), 10)
    cross(190, 256, 130)
    d.text((370, 160), 'MEDICINE', (20, 24, 26), ImageFont.load_default(128), anchor='lm')
    d.text((372, 280), 'NORTH HAVEN HOSPITAL', (20, 24, 26), ImageFont.load_default(52), anchor='lm')
    d.text((372, 370), '200 DOSES    KEEP COLD', (150, 30, 24), ImageFont.load_default(48), anchor='lm')
    cross(256, 768, 170)
    d.rectangle([512, 512, 1024, 1024], (232, 232, 226))
    d.text((768, 690), '200', (20, 24, 26), ImageFont.load_default(200), anchor='mm'); d.text((768, 850), 'DOSES', (20, 24, 26), ImageFont.load_default(96), anchor='mm')
    return im
def skin():
    """Red below, white above, with a dark line between them, over 14 meters."""
    im = Image.new('RGB', (1024, 1024), (214, 214, 208)); d = ImageDraw.Draw(im)
    y = lambda h: 512 + h / 14 * 1024
    d.rectangle([0, 0, 1024, y(-.25)], (176, 22, 12)); d.rectangle([0, y(-.25), 1024, y(-.17)], (24, 28, 34)); d.rectangle([0, 0, 260, 1024], (176, 22, 12))
    return im

g = Glb()
def paint(name, base, mean, tint=(1, 1, 1), gray=1., rough=1., metal=0., bump=1., size=512, contrast=.8):
    return g.material(name, photo(pic(base, 'diff'), size, gray, mean, contrast, tint), photo(pic(base, 'nor'), size), photo(pic(base, 'arm'), size), rough, metal, bump)
flat = lambda name, c, rough=.5, metal=0., glow=None: g.material(name, rough=rough, metal=metal, factor=(*c, 1), glow=glow)
mats = {
    'white': paint('white', 'blue_metal_plate', .56, (1, 1, .97), .96, .75, contrast=1.0),
    'steel': paint('steel', 'rusty_metal_sheet', .28, gray=.75, rough=.8, metal=.35),
    'rust': paint('rust', 'rusty_metal_05', .16, gray=.25),
    'tread': paint('tread', 'metal_plate', .16, gray=.7, rough=.8, metal=.5, bump=1.6),
    'yellow': paint('yellow', 'rusty_metal_03', .50, (1.05, .98, .55), gray=.0, rough=.9),
    'primer': paint('primer', 'metal_plate_02', .105, (1.25, .80, .66), .55, .85, bump=1.3, contrast=1., size=1024),
    'floor': paint('floor', 'rusty_metal_05', .070, (1.1, .9, .8), gray=.4, rough=.6, size=1024),
    'pipe': paint('pipe', 'rusty_metal_04', .20, (.8, 1, .95), gray=.6, rough=.8),
    'glove': paint('glove', 'fabric_leather_01', .16, (1.25, .80, .42), .6, .95, contrast=1.1, bump=1.4),
    'coat': paint('coat', 'fabric_leather_01', .40, (1.35, .80, .10), 1, .55, contrast=.5, bump=.5),
    'wood': paint('wood', 'worn_planks', .16, (1.1, .92, .75), .5, .7),
    'band': flat('band', (.72, .74, .74), .35),
    'dark': flat('dark', (.035, .035, .037), .5),
    'black': flat('black', (.022, .022, .022), .6),
    'red': flat('red', (.45, .025, .018), .4),
    'orange': flat('orange', (.78, .16, .025), .45),
    'case': flat('case', (.86, .17, .018), .42),
    'rope': flat('rope', (.62, .50, .26), .9),
    'sign': g.material('sign', signs(), rough=.45),
    'label': g.material('label', label(), rough=.4),
    'skin': g.material('skin', skin(), rough=.32),
    'coral': flat('coral', (.46, .012, .006), .32),
    'pane': flat('pane', (.012, .016, .02), .05),
    'lamp': flat('lamp', (1, 1, 1), glow=(1, 1, 1)),
    'beacon': flat('beacon', (1, 1, 1), glow=(1, 1, 1)),
}
for mat, (name, size, key) in props.items():
    picture = lambda slot: plain(scans.image(SOURCES, name, slot, key), size)
    try: mats[mat] = g.material(mat, picture('color'), picture('normal'), picture('arm'), 1, 1)
    except KeyError: mats[mat] = mats['dark']
for name, model in (('set', m), ('lamps', lit), ('hold', h), ('hold-lamps', hl), ('door', door), ('wheel', wheel), ('case', case), ('case-lamp', green), ('hand', hand), ('heli', heli), ('heli-glass', glass),
                    ('heli-lamps', hlamp), ('rotor', rotor), ('tail', tail), ('basket', basket), ('torch', torch), ('bottle', bottle), ('drum', drum), ('carton', carton)): g.model(name, model, mats)
g.save(OUT)
