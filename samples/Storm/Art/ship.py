"""Build the outside of the ship: python ship.py SOURCES ../Assets/ship.glb. SOURCES comes from scans.py.

X points to the bow, Y up from the waterline and Z to starboard. Units are meters. Ship.cs holds the same sizes.
"""
import sys
import numpy as np
from PIL import Image
from shapes import Glb, Model, TAU, photo, spin, unit

SOURCES, OUT = sys.argv[1:3]
rng = np.random.default_rng(3)
pic = lambda name, slot: f'{SOURCES}/t/{name}/{slot}.jpg'

DECK, FORE, HATCH, BRIDGE = 10., 13.2, 12.5, 28.
STERN, STEM, HALF, KEEL = -104., 104., 16., -10.
BAYS = [-49 + 14.2 * i for i in range(9)]

m = Model({'hull': 1, 'deck': 4, 'white': 3.4, 'steel': 1.6, 'rust': 2.2, 'tread': 1.1, 'yellow': 1.6, 'orange': 2, 'black': 1, 'pane': 1, 'lamp': 1})
part = lambda: Model(m.tiles)


def lines(x, t):
    """The starboard side. t runs from the edge of the deck to the keel."""
    x = np.asarray(x, float)
    bow, aft = np.clip((x - 44) / (STEM - 44), 0, 1), np.clip((-62 - x) / 42, 0, 1)
    top = np.where(x > 77, FORE + 1.25 + .9 * bow ** 3, DECK)
    low = KEEL + 8.6 * aft ** 1.7 + 3.5 * np.clip((x - 96) / 8, 0, 1) ** 2
    y = top + (low - top) * t
    deep = np.clip((DECK - y) / (DECK - KEEL), 0, 1)
    # The bow flares: narrow at the water and wide at the deck.
    wide = HALF * np.clip(1 - bow ** (2.7 - 1.5 * deep), 0, 1) ** (.62 + .5 * deep)
    wide = wide * (1 - .10 * aft ** 2 * (1 - deep) - .55 * aft ** 1.2 * deep ** 1.4)
    belly = np.clip(1 - np.clip((t - .72) / .28, 0, 1) ** 3.4, 0, 1) ** .55
    rake = 9.5 * bow ** 3 * deep
    return np.stack(np.broadcast_arrays(x - rake, y, wide * belly), -1)


# Hull. The picture on it is painted by Art/hull.glsl, which reads meters along the ship and above the water.
xs = np.concatenate([np.linspace(STERN, -60, 30), np.linspace(-58, 40, 26), 42 + (STEM - 42) * (1 - (1 - np.linspace(0, 1, 46)) ** 1.5)])
ts = np.concatenate([np.linspace(0, .7, 20), np.linspace(.73, 1, 12)])
for s in (1, -1):
    p = lines(xs[None], ts[:, None]) * (1, 1, s)
    m.grid('hull', p, p[..., :2], flip=s < 0)
    # Where the side rises to the raised deck, it is also seen from the main deck.
    n = np.searchsorted(xs, 77)
    q = p[:7, n - 1:n + 1] - (0, 0, .03 * s)
    m.grid('hull', q, q[..., :2], flip=s > 0)
z = np.linspace(-1, 1, 17)
row = np.array([[(STERN - .5 * (1 - q * q) * (1 - t), *(lines(STERN, t)[1:] * (1, q))) for q in z] for t in np.linspace(0, 1, 20)])
m.grid('hull', row, np.stack([row[..., 2] + 400, row[..., 1]], -1))
# The bulb under the bow, seen when a wave drops the ship.
a, q = np.meshgrid(np.linspace(0, TAU, 25), np.linspace(0, 1, 12))
r = np.sqrt(np.clip(1 - q ** 2, 0, 1)) * 3.1
b = np.stack([88 + 14 * q, -5.6 + r * np.cos(a) * 1.15, r * np.sin(a) * .8], -1)
m.grid('hull', b, b[..., :2], flip=True)


def breadth(x, y):
    """Half of the width at a place on the side, by search."""
    lo, hi = 0., 1.
    for _ in range(30):
        c = (lo + hi) / 2
        if lines(x, c)[1] > y: lo = c
        else: hi = c
    return float(lines(x, lo)[2])


# Deck plates, the raised deck at the bow and the bulwark around it.
x = np.linspace(STERN, 77.4, 60)
half = np.array([breadth(v, DECK - .02) for v in x])
deck = np.array([[(v, DECK, w * u) for u in np.linspace(-1, 1, 9)] for v, w in zip(x, half)])
m.grid('deck', deck, deck[..., [0, 2]] / 4, .9, flip=True)
x = np.linspace(77, STEM - .4, 34)
edge = np.array([breadth(v, FORE + .02) for v in x])
fore = np.array([[(v - .25 * ((v - 77) / 27) ** 3, FORE, w * u) for u in np.linspace(-1, 1, 9)] for v, w in zip(x, edge)])
m.grid('deck', fore, fore[..., [0, 2]] / 4, .9, flip=True)
wall = np.array([[(77, y, w) for w in np.linspace(-edge[0], edge[0], 13)] for y in (FORE, DECK)])
m.grid('white', wall, wall[..., [2, 1]] / 3.4, .8)
for s in (1, -1):
    top = lines(np.linspace(77, STEM - .15, 40), np.zeros(40)) * (1, 1, s)
    inside = np.stack([top - (0, 0, .22 * s), np.stack([top[:, 0] - .3, np.full(40, FORE), top[:, 2] - .5 * s], -1)])
    m.grid('white', inside, inside[..., :2] / 3.4, (.78, .17, .10), flip=s > 0)
    if s > 0: tip = inside[:, -1]
    for a, b in zip(top[:-1:3], top[3::3]): m.bar('steel', a - (0, 0, .1 * s), b - (0, 0, .1 * s), .46, .12, .02, .7)
    for v in np.arange(79, 102, 1.9):
        e = breadth(v, FORE + 1)
        m.bar('white', (v, FORE, s * (e - 1.0)), (v, FORE + 1.35, s * (e - .3)), .05, .16, .01, .55)
    # A bent rail along the edge of the main deck, with three wires and posts.
    v = np.arange(-102, 77, 1.55)
    e = np.array([breadth(u, DECK - .05) for u in v]) - .12
    for h, r in ((1.12, .024), (.78, .015), (.42, .015)): m.tube('steel', np.stack([v, np.full_like(v, DECK + h), s * e], -1), r, 6, .85)
    for u, w in zip(v, e): m.tube('steel', [(u, DECK, s * w), (u, DECK + 1.12, s * w)], .022, 6, .85)
    # The plate that keeps water off the side, and scuppers.
    lip = np.stack([np.stack([v, np.full_like(v, DECK + h), s * (e + .1)], -1) for h in (.16, 0)])
    for side in (True, False): m.grid('steel', lip, lip[..., :2] / 1.6, .7, flip=side)

# Both sides of the bulwark meet at a plate in the tip of the bow.
end = np.array([[p * (1, 1, w) for w in np.linspace(-1.1, 1.1, 5)] for p in tip])
m.grid('white', end, end[..., [2, 1]] / 3.4, (.78, .17, .10))

# Hatches under the containers. The outer rows stand on posts over the way along the side.
for k, c in enumerate(BAYS):
    wide = 12.4 if k < 8 else 9.9
    m.box('white', (c, (DECK + HATCH) / 2 - .12, 0), (12.9, HATCH - DECK - .24, 2 * wide), None, .05, .62)
    m.box('deck', (c, HATCH - .14, 0), (13.1, .3, 2 * wide + .2), None, .04, .8)
    for v in np.linspace(-5.8, 5.8, 9):
        for s in (1, -1): m.box('white', (c + v, 11.2, s * (wide + .1)), (.05, 2.1, .24), None, .01, .6)
    for s in (1, -1):
        m.tube('steel', [(c - 6.2, 10.55, s * (wide + .2)), (c + 6.2, 10.55, s * (wide + .2))], .07, 8, .6)
        m.tube('yellow', [(c - 6.3, 11.15, s * (wide + .22)), (c + 6.3, 11.15, s * (wide + .22))], .025, 8)
        for v in np.linspace(-6, 6, 7): m.tube('steel', [(c + v, 11.15, s * wide), (c + v, 11.15, s * (wide + .22))], .014, 5)
        if k == 8: continue
        for v in (-5.9, 5.9):
            m.box('white', (c + v, 11.2, s * 14.6), (.34, 2.4, .34), None, .03, .7)
            # One beam stands further forward, over the foot of the stairs to port.
            m.box('white', (c + v + (.3 if k == 3 and v > 0 > s else 0), 12.4, s * 13.7), (.4, .22, 2.6), None, .03, .7)
            m.box('steel', (c + v, 10.06, s * 14.6), (.6, .12, .6), None, .02, .6)
            for h in (.35, .75): m.box('yellow', (c + v, DECK + h, s * 14.6), (.36, .16, .36), None, .02, .8)
        # A tread plate along the walk.
        m.box('tread', (c, 10.02, s * 13.6), (12.4, .05, 1.0), None, .01, .75, shift=False)
        for v in (-3, 3): m.box('steel', (c + v, 10.3, s * 15.2), (.28, .6, .28), None, .04, .7); m.lathe('steel', np.array((c + v, 10.6, s * 15.2)), [(.2, 0), (.2, .1), (.1, .14), (0, .14)], 12, .6)

# On the raised deck: windlasses with their chains, bollards, a breakwater and the foremast.
for s in (1, -1):
    c = np.array((90., FORE, 4.1 * s))
    m.box('steel', c + (0, .15, 0), (3.4, .3, 3.2), None, .04, .6)
    m.lathe('white', c + (0, 1.15, -1.5 * s), [(0, 0), (.95, 0), (.95, .12), (.5, .14), (.5, 1.2), (.95, 1.22), (.95, 1.34), (0, 1.34)], 24, .55, axis=(0, 0, s))
    m.lathe('steel', c + (0, 1.15, .1 * s), [(0, 0), (.8, 0), (.8, .5), (0, .5)], 16, .5, axis=(0, 0, s))
    m.box('white', c + (-1.3, .9, .3 * s), (.9, 1.3, 1.3), None, .06, .55)
    m.lathe('white', c + (-1.3, 1.1, 1.0 * s), [(0, 0), (.36, 0), (.36, .8), (0, .8)], 18, .55, axis=(0, 0, s))
    path = np.array([(90, 14.9, 4.4), (91.6, 14.6, 4.35), (94, 13.5, 4.2), (95.2, 13.25, 4.1)]) * (1, 1, s)
    for j in range(len(path) - 1):
        n = max(2, int(np.linalg.norm(path[j + 1] - path[j]) / .34))
        for i in range(n):
            q = path[j] + (path[j + 1] - path[j]) * (i + .5) / n
            m.box('rust', q, (.42, .13 if i % 2 else .3, .3 if i % 2 else .13), None, .04, .5)
    for v, w in ((82, 11), (97, 6.2), (-98, 11.5), (-70, 14.6), (30, 14.7)):
        base = FORE if v > 77 else DECK
        if v == 30 or v == -70: continue
        m.box('steel', (v, base + .06, s * w), (2.1, .12, .8), None, .02, .6)
        for u in (-.6, .6): m.lathe('yellow', np.array((v + u, base, s * w)), [(.25, 0), (.25, .85), (.32, .87), (.32, 1), (0, 1)], 16, .7)
    # The breakwater: a low V of steel that throws water aside.
    a, b = np.array((86.2, FORE, 0.)), np.array((80.4, FORE, 11.6 * s))
    # It leaves a way around its end to starboard.
    p = np.array([[a + (b - a) * u + (.9 * h, 2.3 * h * (1 - .25 * u), 0) for u in np.linspace(0, .76 if s > 0 else 1, 9)] for h in (1, 0)])
    m.grid('white', p, np.stack([p[..., 2], p[..., 1]], -1) / 3.4, .6, flip=s > 0)
    m.grid('white', p - (.06, 0, 0), np.stack([p[..., 2], p[..., 1]], -1) / 3.4, .6, flip=s < 0)
    # Its upper edge and its ends.
    for edge in (p[0], p[:, 0], p[:, -1]):
        rim = np.stack([edge, edge - (.06, 0, 0)])
        for side in (True, False): m.grid('white', rim, rim[..., [2, 1]] / 3.4, .6, flip=side)
    for u in np.linspace(.06, .72 if s > 0 else .94, 6):
        q = a + (b - a) * u
        m.bar('white', q + (-1.4, 0, 0), q + (.6, 1.7, 0), .06, .14, .01, .5)
mast = np.array((84.2, FORE, 0.))
m.tube('white', [mast, mast + (0, 8, 0), mast + (0, 14.6, 0)], [.42, .34, .2], 18, .75)
for s in (1, -1):
    m.tube('white', [mast + (-2.2, 0, 1.6 * s), mast + (-.15, 8, .1 * s)], .12, 10, .7)
    m.tube('white', [mast + (0, 9.6, 0), mast + (0, 9.6, 1.5 * s)], .06, 8, .7)
    m.box('steel', mast + (.1, 9.4, 1.35 * s), (.4, .35, .5), None, .04, .5)
m.box('tread', mast + (0, 9.0, 0), (1.5, .07, 2.4), None, .01, .6)
for h in np.arange(.4, 14, .33): m.tube('steel', [mast + (-.55, h, -.2), mast + (-.55, h, .2)], .014, 5, .7)
for z in (-.2, .2): m.tube('steel', [mast + (-.55, .1, z), mast + (-.55, 14.2, z)], .02, 5, .7)
m.lathe('black', mast + (0, 14.6, 0), [(.13, 0), (.13, .1), (.16, .12), (.16, .4), (.12, .44), (0, .44)], 14, .4)
for u, w in ((79.4, 7.4), (99.6, 0), (93.5, -7.2), (79.4, -6)):
    m.lathe('white', np.array((u, FORE, w)), [(.3, 0), (.3, .9), (.55, 1.0), (.55, 1.25), (0, 1.35)], 16, .6)

# The house: six decks of cabins, with the bridge on top and wings to both sides. Somebody is awake behind half of the
# windows. They are a part of their own, because they go dark with the power.
cabins = part()
def window(p, n, faces):
    awake = rng.random() < .5
    (cabins if awake else m).put('lamp' if awake else 'pane', p, [n] * 4, [(0, 0)] * 4, faces)
B, F, W = -76., -62., 13.
def storey(y0, y1, w, back, front, tint=.95):
    m.box('white', ((back + front) / 2, (y0 + y1) / 2, 0), (front - back, y1 - y0, 2 * w), None, .06, tint, shift=False)
storey(DECK, BRIDGE - .25, W, B, F)
for k in range(6):
    y = DECK + 3 * k
    m.box('white', (F + .03, y + 2.96, 0), (.14, .14, 2 * W + .2), None, .02, .85)
    for z in np.arange(-11.2, 11.3, 2.8):
        if k == 0: continue
        m.box('steel', (F + .015, y + 1.55, z), (.10, 1.0, .86), None, .03, .45)
        window([(F + .075, y + 1.15, z - .33), (F + .075, y + 1.15, z + .33), (F + .075, y + 1.95, z + .33), (F + .075, y + 1.95, z - .33)], (1, 0, 0), [(0, 2, 1), (0, 3, 2)])
    for s in (1, -1):
        for u in np.arange(-74, -63, 2.6):
            m.box('steel', (u, y + 1.55, s * (W + .015)), (.86, 1.0, .10), None, .03, .45)
            q = [(u - .33, y + 1.15), (u + .33, y + 1.15), (u + .33, y + 1.95), (u - .33, y + 1.95)]
            window([(a, b, s * (W + .075)) for a, b in q], (0, 0, s), [(0, 1, 2), (0, 2, 3)] if s > 0 else [(0, 2, 1), (0, 3, 2)])
        # Outside stairs and landings aft of the wings.
        if k < 5:
            m.box('tread', (-69, y + 3, s * (W + .8)), (13.6, .09, 1.6), None, .01, .7)
            for h in (.55, 1.1): m.tube('steel', [(-75.7, y + 3 + h, s * (W + 1.55)), (-62.3, y + 3 + h, s * (W + 1.55))], .022, 6, .9)
            for u in np.arange(-75.7, -62.2, 1.67): m.tube('steel', [(u, y + 3, s * (W + 1.55)), (u, y + 4.1, s * (W + 1.55))], .02, 6, .9)
        lo, hi = (-74.5, -70.4) if k % 2 else (-70.4, -74.5)
        for w in (.35, 1.25): m.bar('white', (lo, y + .05, s * (W + w)), (hi, y + 3, s * (W + w)), .05, .24, .01, .7)
        for j in range(12): m.box('tread', (lo + (hi - lo) * (j + .5) / 12, y + 3 * (j + .6) / 12, s * (W + .8)), (.27, .04, .88), None, .005, .7)
# The way in from the deck, with a lamp over it.
for s in (1, -1):
    m.box('white', (F + .06, 11.15, s * 11.9), (.14, 2.2, 1.15), None, .03, .8)
    m.box('steel', (F + .15, 11.1, s * 11.9), (.08, 1.95, .86), None, .06, .8)
    m.tube('steel', [(F + .24, 11.0, s * 11.6), (F + .24, 11.0, s * 11.85)], .025, 8, 1)
# Under the bridge wings.
for s in (1, -1):
    m.box('white', (-65.2, BRIDGE - .2, s * 14.4), (7.6, .34, 3.4), None, .04, .9)
    for u in (-68, -63): m.bar('white', (u, 24.6, s * W), (u, 27.8, s * 15.6), .12, .3, .02, .85)
# Roof of the bridge, its rail, the radar mast and what stands around it.
ROOF = 31.15
m.box('white', (-68.4, ROOF, 0), (14.9, .26, 26.4), None, .05, .95, shift=False)
m.box('white', (-65.2, ROOF, 0), (8.6, .27, 32.6), None, .05, .95, shift=False)
corner = [(-61.2, -16), (-61.2, 16), (-69.2, 16), (-69.2, 13), (-75.6, 13), (-75.6, -13), (-69.2, -13), (-69.2, -16)]
for (a, b), (c, d) in zip(corner, corner[1:] + corner[:1]):
    for h in (.55, 1.08): m.tube('steel', [(a, ROOF + .13 + h, b), (c, ROOF + .13 + h, d)], .022, 6, .9)
    n = max(1, int(np.hypot(c - a, d - b) / 1.7))
    for i in range(n): m.tube('steel', [(a + (c - a) * i / n, ROOF + .1, b + (d - b) * i / n), (a + (c - a) * i / n, ROOF + 1.2, b + (d - b) * i / n)], .02, 6, .9)
M = np.array((-68., ROOF, 0.))
for u, w in ((-1.1, -1.1), (-1.1, 1.1), (1.1, -.8), (1.1, .8)): m.bar('white', M + (u, 0, w), M + (u * .45, 9, w * .45), .22, .22, .02, .9)
for h in (2.4, 4.8, 7.0, 9.0): m.box('tread', M + (0, h, 0), (2.4 - .13 * h, .08, 2.6 - .13 * h), None, .01, .6)
m.box('white', M + (.9, 7.2, 0), (1.3, .12, 4.6), None, .03, .85)
m.box('white', M + (1.0, 4.95, 0), (1.6, .12, 1.4), None, .03, .85)
m.tube('white', [M + (0, 9, 0), M + (0, 13.5, 0)], [.13, .06], 10, .9)
m.tube('white', [M + (0, 11, -2.3), M + (0, 11, 2.3)], .05, 8, .9)
for w, h in ((-2.1, 1.9), (2.1, 1.6), (-1.2, 2.6)): m.tube('white', [M + (0, 11, w), M + (0, 11 + h, w)], [.02, .008], 5)
for w, r in ((-7.5, 1.05), (7.8, .75)):
    m.lathe('white', np.array((-70.5, ROOF, w)), [(.35, 0), (.35, .9), (r * .7, 1.0)] + [(r * np.cos(v), 1.0 + r * .8 + r * np.sin(v)) for v in np.linspace(-.75, TAU / 4, 9)], 24, 1)
for w in (-11, 11):
    m.tube('steel', [(-62.6, ROOF, w), (-62.6, ROOF + 1.5, w)], .06, 8, .6)
    m.lathe('steel', np.array((-62.9, ROOF + 1.7, w)), [(0, 0), (.22, .02), (.27, .3), (.27, .62), (.29, .62), (.29, .7), (.22, .7)], 18, .5, axis=(1, -.25, 0))
m.lathe('orange', np.array((-73., ROOF + .75, -10.)), [(0, -.9), (.3, -.86), (.36, -.7), (.36, .7), (.3, .86), (0, .9)], 18, .9, axis=(1, 0, 0))

# Behind the house: the funnel, the free-fall lifeboat on its slide, cranes and vents.
for y0, y1, w, a, b in ((DECK, 23, 9, -92, -78), (23, 33.5, 4.6, -90, -80.5)): m.box('white', ((a + b) / 2, (y0 + y1) / 2, 0), (b - a, y1 - y0, 2 * w), None, .5, .85, shift=False)
m.box('rust', (-85.25, 31.6, 0), (9.6, 2.6, 9.3), None, .5, .35, shift=False)
m.box('orange', (-85.25, 28.4, 0), (9.62, 2.6, 9.32), None, .5, .5, shift=False)
for u, w in ((-87.5, -1.8), (-87.5, 1.8), (-84, -1.3), (-84, 1.3), (-81.9, 0)): m.lathe('rust', np.array((u, 33.3, w)), [(.52, 0), (.52, 2.1), (.46, 2.1), (.46, 1.0), (0, 1.0)], 18, .4, axis=(-.25, 1, 0))
# Louvres, doors and rails on the casing below the funnel.
for s in (1, -1):
    for u, y, w, h in ((-88.4, 19, 3.4, 4.6), (-83, 19, 3.4, 4.6), (-85.7, 13.4, 2.2, 2.6)):
        m.box('steel', (u, y, s * 9.03), (w + .24, h + .24, .12), None, .03, .4)
        for v in np.arange(-h / 2 + .15, h / 2, .3): m.box('steel', (u, y + v, s * 9.12), (w, .05, .22), spin((1, 0, 0), s * .7), .005, .7)
    m.box('white', (-79.8, 11.15, s * 9.05), (1.0, 2.1, .12), None, .03, .7)
    for h in (.55, 1.1): m.tube('steel', [(-91.8, 23 + h, s * 8.8), (-78.2, 23 + h, s * 8.8)], .022, 6, .9)
    for u in np.arange(-91.8, -78, 1.7): m.tube('steel', [(u, 23, s * 8.8), (u, 24.1, s * 8.8)], .02, 6, .9)
    for u in (-90.2, -80.3):
        for j in range(26): m.tube('steel', [(u - .22, DECK + .4 + .5 * j, s * 9.16), (u + .22, DECK + .4 + .5 * j, s * 9.16)], .014, 5, .8)
        for a in (-.22, .22): m.tube('steel', [(u + a, DECK, s * 9.16), (u + a, 23.6, s * 9.16)], .02, 6, .8)
for w in np.arange(-7.2, 7.3, 2.4): window([(-92.03, 20.2, w - .33), (-92.03, 20.2, w + .33), (-92.03, 21.0, w + .33), (-92.03, 21.0, w - .33)], (-1, 0, 0), [(0, 1, 2), (0, 2, 3)])
for h in (.55, 1.1): m.tube('steel', [(-91.8, 23 + h, -8.8), (-91.8, 23 + h, 8.8)], .022, 6, .9)
for w in np.arange(-8.8, 8.9, 1.76): m.tube('steel', [(-91.8, 23, w), (-91.8, 24.1, w)], .02, 6, .9)
for s in (1, -1):
    m.bar('orange', (-94, 20.5, s * 1.5), (-107, 13.0, s * 1.5), .3, .4, .03, .8)
    for u in (-95.5, -102.5): m.bar('white', (u, DECK, s * 1.5), (u, 19.6 + (u + 95.5) * .56, s * 1.5), .3, .3, .03, .8)
turn = spin((0, 0, 1), np.arctan2(7.5, 13))
v, a = np.meshgrid(np.linspace(-1, 1, 21), np.linspace(0, TAU, 25))
r = np.clip(1 - np.abs(v) ** 3.4, 0, 1) ** .5
boat = np.stack([v * 4.3, r * np.cos(a) * 1.35 + .15 * (v ** 2), r * np.sin(a) * 1.4], -1) @ turn + (-99.6, 19.2, 0)
m.grid('orange', boat, np.stack([v * 2, a * .6], -1), flip=False)
m.box('orange', np.array((-2.4, 1.5, 0)) @ turn + (-99.6, 19.2, 0), (1.9, 1.1, 1.7), turn, .25)
for u, w in ((-79.5, 11.5), (-79.5, -11.5), (-93, 9), (-93, -9)):
    m.lathe('white', np.array((u, DECK, w)), [(.45, 0), (.45, 1.9), (.8, 2.1), (.8, 2.6), (0, 2.8)], 18, .8)

# Steel between two bays: posts, three platforms with rails, and crossed bars.
lash = part()
for z in np.linspace(-15, 15, 13):
    # The inner posts stand on the hatches, so that a person can cross the ship below them.
    low = DECK if abs(z) > 14.9 else HATCH
    lash.box('white', (0, (low + 20.8) / 2, z), (.36, 20.8 - low, .16), None, .02, .7)
for y in (HATCH + .05, 15.1, 17.7, 20.3):
    lash.box('tread', (0, y, 0), (.95, .08, 30.2), None, .01, .7, along=2)
    for u in (-.46, .46):
        lash.tube('steel', [(u, y + 1.05, -15.1), (u, y + 1.05, 15.1)], .02, 6, .9)
        lash.tube('steel', [(u, y + .55, -15.1), (u, y + .55, 15.1)], .014, 5, .9)
for k, z in enumerate(np.linspace(-13.75, 13.75, 12)):
    if k % 3 == 1:
        lash.bar('white', (0, 12.6, z - 1.1), (0, 17.6, z + 1.1), .06, .14, .01, .65)
        lash.bar('white', (0, 12.6, z + 1.1), (0, 17.6, z - 1.1), .06, .14, .01, .65)
for s in (1, -1):
    lash.box('white', (0, 11.2, s * 15.0), (.5, 2.5, .3), None, .03, .7)
    for h in np.arange(10.3, 20.4, .3): lash.tube('steel', [(-.2, h, s * 14.72), (.2, h, s * 14.72)], .015, 5, .8)

# Turning antennas for the radar mast.
bar = part()
bar.box('white', (0, 0, 0), (.32, .34, 3.7), None, .1, 1)
bar.lathe('white', np.array((0, -.5, 0)), [(.24, 0), (.24, .3), (.14, .36), (.14, .5)], 16, .9)

print('light')
m.shade(rays=36, reach=5, dark=.35, blockers={'white', 'deck', 'steel', 'tread', 'orange', 'rust', 'hull'})
lash.shade(rays=24, reach=2, dark=.5)

g = Glb()
def paint(name, base, mean, tint=(1, 1, 1), gray=1., rough=1., metal=0., bump=1., size=1024, contrast=.8):
    return g.material(name, photo(pic(base, 'diff'), size, gray, mean, contrast, tint), photo(pic(base, 'nor'), size), photo(pic(base, 'arm'), size), rough, metal, bump)
mats = {
    'hull': g.material('hull', rough=.55),
    'deck': paint('deck', 'metal_plate_02', .095, (1.5, .66, .50), .45, .85, bump=1.3, contrast=.9),
    'white': paint('white', 'blue_metal_plate', .56, (1, 1, .97), .96, .75, contrast=1.0),
    'steel': paint('steel', 'rusty_metal_sheet', .28, gray=.75, rough=.8, metal=.35, size=512),
    'rust': paint('rust', 'rusty_metal_05', .16, gray=.25, size=512),
    'tread': paint('tread', 'metal_plate', .16, gray=.7, rough=.8, metal=.5, bump=1.6, size=512),
    'yellow': paint('yellow', 'rusty_metal_03', .42, gray=.0, rough=.9, size=512),
    'orange': g.material('orange', rough=.42, factor=(.78, .16, .025, 1)),
    'black': g.material('black', rough=.5, factor=(.03, .03, .032, 1)),
    'lamp': g.material('lamp', rough=.4, factor=(1, .72, .42, 1), glow=(1, .72, .42)),
    'pane': g.material('pane', rough=.08, factor=(.02, .025, .03, 1)),
}
g.model('ship', m, mats)
g.model('lashing', lash, mats)
g.model('cabins', cabins, mats)
g.model('antenna', bar, mats)
g.save(OUT)
