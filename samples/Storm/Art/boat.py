"""Build the fishing boat of The Storm: python boat.py SOURCES ../Assets/boat.glb. SOURCES comes from scans.py."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from shapes import Glb, Model, TAU, photo, plain, relief, spin, unit
import scans

SOURCES, OUT = sys.argv[1:3]
rng = np.random.default_rng(5)
pic = lambda name, slot: f'{SOURCES}/t/{name}/{slot}.jpg'

# The hull follows Harbour.Hull in Harbour.cs, with a rail above its deck.
AFT, BOW = -6.6, 7.25
def deck(x): return np.where(x < 0, 1.2 + .1 * (x / 6.6) ** 2, 1.2 + .95 * (np.maximum(x, 0) / 7.1) ** 1.8)
def rail(x): return deck(x) + np.where(x > 2.2, .75 + .35 * np.clip((x - 2.2) / 2, 0, 1), .75)
def half(x):
    t = np.clip(x / 7.2, 0, 1)
    return np.where(x < 0, 2.27 - .33 * (x / 6.6) ** 2, 2.27 * np.clip(1 - t ** 2.6, 0, 1) ** .72)
def keel(x): return np.where(x < 3.5, -1.6 + .35 * np.clip(-x / 6.6, 0, 1) ** 1.5, -1.6 + 1.25 * (np.clip(x - 3.5, 0, 4) / 3.75) ** 2)
def side(x, t):
    """A point on the starboard side. t runs from the rail to the keel."""
    y = rail(x) + (keel(x) - rail(x)) * t
    full = 2.4 + 1.4 * np.clip(x / 7, 0, 1) * -1 + .8
    z = half(x) * np.clip(1 - t ** full, 0, 1) ** .62 * (1 + .1 * (1 - t) * np.clip(x / 5, 0, 1))
    rake = np.clip((x - 1) / 6.2, 0, 1)
    return np.stack(np.broadcast_arrays(x - 1.15 * t * rake ** 2, y, z), -1)

_x, _t = np.meshgrid(np.linspace(AFT, BOW, 160), np.linspace(0, 1, 90))
_p = side(_x, _t)
def breadth(x, y):
    """Half of the hull's width at a height, with the rake of the stem."""
    x, y = np.broadcast_arrays(np.asarray(x, float), np.asarray(y, float))
    d = (_p[..., 0].ravel() - x.reshape(-1, 1)) ** 2 + (_p[..., 1].ravel() - y.reshape(-1, 1)) ** 2
    near = np.argpartition(d, 4, 1)[:, :4]
    w = 1 / (np.take_along_axis(d, near, 1) + 1e-5)
    return ((_p[..., 2].ravel()[near] * w).sum(1) / w.sum(1)).reshape(x.shape)

m = Model({'hull': 1, 'white': 2.2, 'deck': 2.4, 'steel': 1.6, 'rust': 1.5, 'wood': 1.4, 'net': .5, 'rope': .25, 'glass': 1, 'screen': 1, 'lamp': 1, 'black': 1.6, 'red': 2.2, 'yellow': 1.6, 'orange': 1.6})
WHITE, WARM = .92, (1, .93, .8)

# Hull: one picture over the whole side, from the stem to the transom and from the rail to the keel.
LENGTH, TOP, DEEP = BOW - AFT, 3.35, -1.65
def hull_uv(p): return np.stack([(p[..., 0] - AFT) / LENGTH, (TOP - p[..., 1]) / (TOP - DEEP) * .5], -1)
xs = AFT + LENGTH * (1 - (1 - np.linspace(0, 1, 90)) ** 1.5)
ts = np.linspace(0, 1, 44)
for s in (1, -1):
    p = side(xs[None, :], ts[:, None]) * (1, 1, s)
    uv = hull_uv(p)
    if s < 0: uv[..., 0] = 1 - uv[..., 0]; uv = uv + (1, .0)
    if s < 0: uv[..., 1] += 0
    m.grid('hull', p, uv, flip=s > 0)
# The transom, slightly round, with the name.
zs = np.linspace(-1, 1, 25)
row = []
for t in np.linspace(0, 1, 26):
    e = side(np.array(AFT), np.array(t))
    row.append(np.stack([np.full(25, AFT) - .22 * (1 - zs ** 2) * (1 - t), np.full(25, e[1]), zs * e[2]], -1))
row = np.array(row)
m.grid('hull', row, np.stack([.5 + row[..., 2] / LENGTH, .5 + (TOP - row[..., 1]) / (TOP - DEEP) * .5], -1), flip=False)
# Inside of the bulwark, its stays and the rail on top.
low = 1.02
for s in (1, -1):
    x = np.linspace(AFT + .06, 6.75, 60)
    top = side(x, 0 * x)
    inner = np.stack([np.stack([x, y, np.maximum(breadth(x, y) - .1, 0)], -1) for y in (rail(x) - .02, (rail(x) + deck(x)) / 2, deck(x))]) * (1, 1, s)
    m.grid('white', inner, inner[..., :2] / 2.2, WHITE, flip=s < 0)
    path = np.stack([x, rail(x) + .02, np.maximum(top[:, 2] - .04, 0)], -1) * (1, 1, s)
    for a, b in zip(path[:-1:3], path[3::3]): m.bar('wood', a, b, .19, .075, .015, .8)
    for q in np.arange(-6, 6.2, .85):
        z = float(side(np.array(q), np.array(0.))[2]) - .1
        m.bar('white', (q, deck(q) + .02, s * (z - .16)), (q, rail(q) - .04, s * (z - .02)), .05, .1, .01, .8)
    # A rubbing strake and a second one lower, both worn to the wood.
    for t, size in ((.235, .12), (.36, .075)):
        q = side(np.linspace(AFT + .02, 6.6, 70), np.full(70, t)) * (1, 1, s) + (0, 0, .03 * s)
        m.tube('wood', q, size / 2, 8, .55)
    # Freeing ports in the bulwark.
    for q in (-5.2, -3.6, -2, 2.4):
        c = side(np.array(q), np.array(.12)) * (1, 1, s)
        m.box('black', c + (0, -.06, .012 * s), (.62, .16, .05), spin((0, 1, 0), 0), .01, .2)
m.bar('wood', (AFT - .1, float(rail(AFT)) + .02, -2), (AFT - .1, float(rail(AFT)) + .02, 2), .24, .085, .015, .8)
inner = np.array([[(AFT + .1, float(rail(AFT)), z) for z in (-1.85, 1.85)], [(AFT + .1, float(deck(AFT)), z) for z in (-1.85, 1.85)]])
m.grid('white', inner, inner[..., [2, 1]] / 2.2, WHITE, flip=True)
stem = side(np.full(30, BOW - .05), np.linspace(0, .97, 30)); stem[:, 2] = 0
m.tube('black', stem + (.02, 0, 0), .07, 8, .9)

# Deck planks run from bow to stern.
for z in np.arange(-2.1, 2.11, .14):
    x = np.linspace(AFT + .05, 6.9, 70)
    ok = np.abs(z) < breadth(x, deck(x)) - .1
    if ok.sum() < 3: continue
    x = np.linspace(x[ok][0], x[ok][-1], 24)
    y = deck(x) + .012
    p = np.stack([np.stack([x, y, np.full_like(x, z - .065)], -1), np.stack([x, y, np.full_like(x, z + .065)], -1)])
    o = rng.random(2) * 5
    m.grid('deck', p, np.stack([p[..., 2] / 2.4 + o[0], p[..., 0] / 2.4 + o[1]], -1), .8 + .3 * rng.random(), flip=False)
x = np.linspace(AFT + .05, 7, 50)
edge = np.maximum(breadth(x, deck(x)) - .08, 0)
p = np.stack([np.stack([x, deck(x), -edge], -1), np.stack([x, deck(x), edge], -1)])
m.grid('black', p, p[..., [0, 2]], .25)

# Wheelhouse. The back is open at the door, so you see who steers.
B, F, W = -2.3, 1.15, 1.32          # back, front, half of the width
D = 1.22                            # deck
SILL, HEAD, ROOF = 2.62, 3.5, 3.72
def panel(x0, x1, y0, y1, z, thick=.06): m.box('white', ((x0 + x1) / 2, (y0 + y1) / 2, z), (x1 - x0, y1 - y0, thick), None, .012, WHITE, along=1)
def panel_x(z0, z1, y0, y1, x, thick=.06): m.box('white', (x, (y0 + y1) / 2, (z0 + z1) / 2), (thick, y1 - y0, z1 - z0), None, .012, WHITE, along=1)
m.box('red', ((B + F) / 2, D + .09, 0), (F - B + .1, .2, 2 * W + .1), None, .02, .8)
def window(a, b, y0, y1, z=None, x=None, tilt=0):
    """A pane with a rubber seal and a frame. It lies in a wall across Z or across X."""
    at = lambda u, v, out: (u, v, z + np.sign(z) * out) if x is None else (x + np.sign(x + .5) * out, v, u)
    c = [at(a, y0, .035), at(b, y0, .035), at(b, y1, .035), at(a, y1, .035)]
    for i in range(4): m.bar('steel', c[i], c[(i + 1) % 4], .07, .05, .012, .8, up=(1, 0, 0) if i % 2 else (0, 1, 0))
    i = [at(a, y0, .012), at(b, y0, .012), at(b, y1, .012), at(a, y1, .012)]
    n = np.array(at(0, 0, 1)) - np.array(at(0, 0, 0))
    t = [(0, 1, 2), (0, 2, 3)] if np.cross(np.subtract(i[1], i[0]), np.subtract(i[2], i[0])) @ n > 0 else [(0, 2, 1), (0, 3, 2)]
    m.put('glass', i, [n] * 4, [(0, 1), (1, 1), (1, 0), (0, 0)], t)
for s in (1, -1):
    panel(B, F, D, SILL, s * W)
    panel(B, F, HEAD, ROOF, s * W)
    edges = [B, B + .16, -1.3, -1.14, -.12, .04, F - .16, F]
    for a, b in ((0, 1), (2, 3), (4, 5), (6, 7)): panel(edges[a], edges[b], SILL, HEAD, s * W)
    for a, b in ((1, 2), (3, 4), (5, 6)): window(edges[a] - .01, edges[b] + .01, SILL - .01, HEAD + .01, z=s * W)
panel_x(-W, W, D, SILL, F)
panel_x(-W, W, HEAD, ROOF, F)
for a, b in ((-W, -W + .14), (-.5, -.38), (.38, .5), (W - .14, W)): panel_x(a, b, SILL, HEAD, F)
for a, b in ((-W + .14, -.5), (-.38, .38), (.5, W - .14)): window(a - .01, b + .01, SILL - .01, HEAD + .01, x=F)
# Back wall: a door hooked open to port, a window to starboard.
panel_x(-W, -.62, D, ROOF, B)
panel_x(-.62, .42, 3.42, ROOF, B)
panel_x(.42, W, D, SILL, B)
panel_x(.42, W, HEAD, ROOF, B)
panel_x(.42, .58, SILL, HEAD, B); panel_x(W - .14, W, SILL, HEAD, B)
window(.57, W - .13, SILL - .01, HEAD + .01, x=B)
door = spin((0, 1, 0), 0)
m.box('wood', (B - .07, 2.42, -1.0), (.05, 1.95, .82), door, .012, .85)
m.box('wood', (B - .1, 2.42, -1.0), (.03, 1.6, .55), door, .012, .7)
m.lathe('steel', np.array((B - .11, 2.95, -1.0)), [(.17, -.02), (.17, .02), (.13, .025)], 20, axis=(-1, 0, 0))
m.lathe('glass', np.array((B - .115, 2.95, -1.0)), [(0, .015), (.14, .015)][::-1], 20, axis=(-1, 0, 0))
for z in (-.62, .42): m.box('wood', (B, 2.35, z), (.12, 2.2, .06), None, .01, .8)
# Roof with a camber, a visor and a rail.
r = np.array([[(x, ROOF + .1 - .09 * (z / 1.55) ** 2, z) for z in np.linspace(-1.55, 1.55, 13)] for x in np.linspace(B - .32, F + .42, 8)])
m.grid('white', r, r[..., [0, 2]] / 2.2, WHITE, flip=False)
u = r - (0, .09, 0)
m.grid('white', u, u[..., [0, 2]] / 2.2, WHITE * .8, flip=True)
for z in (-1.55, 1.55): m.bar('white', (B - .33, ROOF - .03, z), (F + .43, ROOF - .03, z), .06, .13, .015, WHITE)
for q in (B - .33, F + .43): m.bar('white', (q, ROOF + .02, -1.55), (q, ROOF + .02, 1.55), .06, .13, .015, WHITE)
for z in (-1.3, 1.3):
    m.tube('steel', [(B - .1, ROOF + .02, z), (B - .1, ROOF + .42, z), (B, ROOF + .5, z), (F - .1, ROOF + .5, z), (F, ROOF + .42, z), (F, ROOF + .02, z)], .02, 8)
    for q in (-1.2, -.1): m.tube('steel', [(q, ROOF + .02, z), (q, ROOF + .5, z)], .016, 6)
# On the roof: radar, searchlight, horn, life raft, funnel and aerials.
m.lathe('steel', np.array((-.1, ROOF + .08, 0)), [(.14, 0), (.12, .45), (0, .45)], 16)
m.box('white', (-.1, ROOF + .62, 0), (.36, .2, .36), None, .05, WHITE)
m.box('white', (-.1, ROOF + .78, 0), (.13, .12, 1.5), spin((0, 1, 0), .5), .04, WHITE)
m.lathe('white', np.array((-1.25, ROOF + .3, .72)), [(0, -.62), (.2, -.6), (.27, -.5), (.27, -.03), (.29, -.03), (.29, .03), (.27, .03), (.27, .5), (.2, .6), (0, .62)], 20, WHITE, axis=(1, 0, 0))
for q in (-1.6, -.9): m.box('steel', (q, ROOF + .1, .72), (.07, .14, .6), None, .01)
m.lathe('black', np.array((-1.75, ROOF + .02, -.75)), [(.17, 0), (.17, 1.1), (.2, 1.12), (.2, 1.2), (.15, 1.2), (.15, 1.0), (0, 1.0)], 20, .6)
m.lathe('red', np.array((-1.75, ROOF + .5, -.75)), [(.175, 0), (.175, .28)], 20)
m.tube('steel', [(.75, ROOF + .3, -.7), (1.3, ROOF + .32, -.7)], [.035, .11], 14)
m.box('steel', (.85, ROOF + .18, -.7), (.1, .22, .1), None, .01)
for q, z, h in ((-2.2, 1.2, 2.6), (-2.2, -1.2, 2.1), (-.7, 1.35, 1.6)): m.tube('white', [(q, ROOF, z), (q - .12, ROOF + h, z)], [.018, .006], 6, WHITE)
# Handrails, lifebuoys, a fire box and a ladder on the walls.
for s in (1, -1):
    m.tube('steel', [(B + .2, 2.42, s * (W + .09)), (F - .2, 2.42, s * (W + .09))], .018, 8)
    for q in np.linspace(B + .25, F - .25, 5): m.tube('steel', [(q, 2.42, s * W), (q, 2.42, s * (W + .09))], .012, 6)
m.box('red', (B - .12, 1.75, .95), (.2, .5, .36), None, .02)
for q in (-.18, .18): m.tube('steel', [(B - .1, D + .1, .95 + q), (B - .12, ROOF + .45, .95 + q)], .018, 8)
for y in np.arange(1.45, 4.1, .28): m.tube('steel', [(B - .11, y, .77), (B - .11, y, 1.13)], .013, 6)
# Inside: a floor, the console with instruments, a chart table and a lamp.
m.box('deck', ((B + F) / 2, 1.62, 0), (F - B - .14, .05, 2 * W - .14), None, .005, .7)
m.box('wood', (F - .4, 2.12, 0), (.55, .95, 2.3), None, .03, .75)
m.box('wood', (-.9, 2.35, W - .32), (1.4, .06, .5), None, .01, .9)
for z, w in ((-.72, .42), (.68, .46)):
    m.box('black', (F - .42, 2.78, z), (.12, .34, w), spin((0, 0, 1), .25), .02, .4)
    q = np.array([(0, -.13, -w / 2 + .04), (0, -.13, w / 2 - .04), (0, .13, w / 2 - .04), (0, .13, -w / 2 + .04)]) @ spin((0, 0, 1), .25) + (F - .49, 2.78, z)
    m.put('screen', q, [(-1, .25, 0)] * 4, [(0, 1), (1, 1), (1, 0), (0, 0)], [(0, 1, 2), (0, 2, 3)])
wheel = np.array((F - .82, 2.66, 0.))
axis = unit((-1, .25, 0))
m.ring('wood', wheel, axis, .33, .022, 1, 36, 10)
m.lathe('steel', wheel, [(.06, -.05), (.06, .05), (0, .06)], 14, axis=axis)
for a in np.arange(8) * TAU / 8:
    y = unit(np.cross(axis, (0, 0, 1)))
    w = np.cos(a) * y + np.sin(a) * np.array((0, 0, 1))
    m.tube('wood', [wheel + w * .05, wheel + w * .3, wheel + w * .36, wheel + w * .46], [.016, .014, .014, .02], 8)
m.tube('steel', [wheel, wheel - axis * .28], .03, 10)

# Mast before the wheelhouse, with a derrick, a crosstree, stays and lamps.
M = np.array((2.05, 0, 0))
m.tube('yellow', [M + (0, 1.2, 0), M + (0, 5, 0), M + (0, 8.9, 0)], [.13, .11, .06], 16)
m.tube('yellow', [M + (0, 6.7, -.95), M + (0, 6.75, .95)], .04, 10)
m.tube('yellow', [M + (.1, 2.1, 0), (6.1, 4.7, 0)], [.085, .055], 12)
for y in (2.1, 6.7, 8.5): m.lathe('steel', M + (0, y - .06, 0), [(.16, 0), (.16, .12)], 16)
def wire(a, b, sag=.0, r=.012, mat='steel', tint=.5):
    t = np.linspace(0, 1, 9 if sag else 2)[:, None]
    m.tube(mat, np.asarray(a) * (1 - t) + np.asarray(b) * t - np.array((0, 1, 0)) * sag * 4 * t * (1 - t), r, 6, tint, caps=False)
wire(M + (0, 8.5, 0), (6.95, float(rail(6.9)) + .05, 0))
wire(M + (0, 8.5, 0), (-5.75, 4.35, 0))
wire(M + (0, 6.7, 0), (6.05, 4.72, 0))
for s in (1, -1):
    for q in (1.35, 1.75, 2.3): wire(M + (0, 6.7, s * .06), (q, float(rail(q)), s * (float(half(np.array(q))) - .05)), 0, .011)
    # Ratlines on the shrouds.
    for k in np.linspace(.08, .75, 11):
        a = np.array((1.35, float(rail(1.35)), s * 2.18)) * (1 - k) + (M + (0, 6.7, s * .06)) * k
        b = np.array((2.3, float(rail(2.3)), s * 2.14)) * (1 - k) + (M + (0, 6.7, s * .06)) * k
        wire(a, b, .01, .009, 'rope', .7)
    wire((-6.1, 4.35, s * 1.25), M + (-.05, 6.7, s * .9), .1, .008)
wire((6.05, 4.65, 0), (6.05, 3.5, 0), 0, .012, 'rope', .8)
m.box('steel', (6.05, 3.42, 0), (.09, .22, .14), None, .03, .8)
m.tube('rust', [(6.05, 3.3, 0), (6.05, 3.16, 0), (6.11, 3.08, 0), (6.18, 3.13, 0), (6.18, 3.2, 0)], .022, 8)

# Foredeck: hatch, windlass, anchor, vents and coils of rope.
fd = lambda x: float(deck(np.array(x)))
m.box('white', (3.75, fd(3.75) + .22, 0), (1.35, .46, 1.35), None, .03, WHITE)
m.box('wood', (3.75, fd(3.75) + .49, 0), (1.45, .1, 1.45), None, .02, .8)
for z in (-.45, 0, .45): m.box('steel', (3.75, fd(3.75) + .55, z), (1.5, .025, .05), None, .005)
m.box('steel', (5.35, fd(5.35) + .16, 0), (.6, .3, .8), None, .03, .7)
for z in (-.33, .33): m.lathe('steel', np.array((5.35, fd(5.35) + .46, z)), [(0, -.2), (.2, -.2), (.2, -.16), (.11, -.13), (.11, .13), (.2, .16), (.2, .2), (0, .2)], 20, .8, axis=(0, 0, 1))
m.tube('rust', [(5.5, fd(5.5) + .55, .33), (6.1, fd(6.1) + .3, .2), (6.75, fd(6.75) + .22, .12)], .03, 8)
a = np.array((6.25, fd(6.2) + .28, .42))
m.tube('rust', [a - (.55, 0, -.1), a + (.35, .05, -.12)], .045, 10)
m.tube('rust', [a + (.1, .02, .28), a + (.38, .06, .1), a + (.42, .06, -.15), a + (.2, .02, -.42)], [.02, .05, .05, .02], 10)
for q, z in ((2.7, 1.5), (2.7, -1.5)):
    y = fd(q)
    m.tube('white', [(q, y, z), (q, y + .55, z), (q + .06, y + .68, z), (q + .2, y + .74, z)], .09, 14, WHITE)
    m.tube('red', [(q + .19, y + .74, z), (q + .24, y + .75, z)], [.14, .16], 14)
def coil(x, y, z, radius, turns, r=.028, tint=1):
    t = np.linspace(0, turns, turns * 18)
    R = radius * (1 - .25 * (t % 1)) + .02 * np.sin(t * 9)
    m.tube('rope', np.stack([x + R * np.cos(t * TAU), y + r + .05 * np.floor(t) * .9 + .012 * np.sin(t * 11), z + R * np.sin(t * TAU)], -1), r, 7, tint)
coil(4.75, fd(4.75), 1.05, .3, 5)
coil(-3.1, fd(-3.1), -1.72, .27, 5, .025, .8)
for q, s in ((6.2, 1), (6.2, -1), (-6.1, 1), (-6.1, -1), (1.8, 1), (1.8, -1)):
    z = s * (float(half(np.array(q))) - .32)
    m.lathe('steel', np.array((q, fd(q), z)), [(.13, 0), (.09, .04), (.09, .34), (.13, .36), (.13, .4), (0, .4)], 16, .8)
# A rail around the bow.
q = np.linspace(3.2, 6.9, 9)
for s in (1, -1):
    top = np.stack([q, rail(q) + .5, s * (np.maximum(side(q, 0 * q)[:, 2] - .06, .02))], -1)
    for h in (0, -.24): m.tube('steel', top + (0, h, 0), .018, 8)
    for a in top[:-1]: m.tube('steel', [a, a - (0, .5, 0)], .018, 8)

# The working deck: a gantry with blocks, the net drum, the winch, trawl doors, crates and fish boxes.
for s in (1, -1):
    m.tube('yellow', [(-5.75, 1.25, s * 1.72), (-5.75, 3.7, s * 1.55), (-5.75, 4.25, s * 1.2), (-5.75, 4.35, 0)], .085, 14)
    m.tube('yellow', [(-5, 1.25, s * 1.72), (-5.72, 3.1, s * 1.6)], .05, 10)
    # A block and its warp, down to the winch.
    c = np.array((-5.95, 3.92, s * .95))
    m.box('steel', c, (.12, .3, .1), None, .03, .8)
    m.lathe('rust', c, [(.13, -.03), (.1, 0), (.13, .03)], 16, axis=(0, 0, 1))
    wire(c + (0, .12, 0), c + (.1, .4, 0), 0, .015)
    wire(c + (.05, .1, 0), (-2.75, 1.95, s * .42), .06, .012, 'steel', .5)
    # A trawl door hangs outside each quarter.
    door = np.array((-5.1, 1.75, s * 2.38))
    turn = spin((1, 0, 0), s * .06)
    m.box('rust', door, (1.5, .95, .07), turn, .02)
    for h in (-.32, 0, .32): m.box('rust', door + (0, h, s * .05), (1.44, .07, .05), turn, .01, .8)
    m.tube('steel', [door + (-.4, .1, s * .08), door + (.05, .12, s * .3), door + (.45, .1, s * .08)], .03, 8)
    wire(door + (.05, .4, 0), (-5.75, 3.7, s * 1.55), 0, .014)
    # Fenders of old tyres are added below as scans.
axis = (0, 0, 1)
drum = np.array((-4.55, 1.98, 0))
for z in (-1.02, 1.02):
    m.lathe('yellow', drum + (0, 0, z), [(0, -.03), (.62, -.03), (.62, .03), (0, .03)], 30, axis=axis)
    m.box('steel', (drum[0], 1.5, z * 1.12), (.5, .75, .08), None, .02, .8)
    for a in np.arange(6) * TAU / 6: m.tube('yellow', [drum + (0, 0, z * 1.04), drum + (.55 * np.cos(a), .55 * np.sin(a), z * 1.04)], .03, 6)
# The net: lumpy turns of mesh with floats along them.
zz, aa = np.meshgrid(np.linspace(-.97, .97, 46), np.linspace(0, TAU, 60), indexing='ij')
lump = .44 + .035 * np.sin(zz * 17 + np.sin(aa * 2) * 2) + .03 * np.sin(aa * 5 + zz * 9) + .02 * np.sin(aa * 13 - zz * 23)
p = np.stack([drum[0] + lump * np.cos(aa), drum[1] + lump * np.sin(aa), zz], -1)
m.grid('net', p, np.stack([aa * .44 / .5, zz / .5], -1), 1, wrap=True, flip=True)
for k in range(13):
    a, z = 1 + 1.9 * k, -.85 + .14 * k
    m.lathe('orange', drum + (.49 * np.cos(a), .49 * np.sin(a), z), [(.075 * np.sin(q), -.075 * np.cos(q)) for q in np.linspace(0, np.pi, 8)], 12)
m.box('steel', (-2.95, 1.42, 0), (.7, .4, 1.5), None, .03, .7)
for z in (-.42, .42):
    m.lathe('rust', np.array((-2.95, 1.86, z)), [(0, -.26), (.33, -.26), (.33, -.23), (.2, -.23), (.2, .23), (.33, .23), (.33, .26), (0, .26)], 26, .9, axis=axis)
    t = np.linspace(0, 11, 11 * 14)
    m.tube('steel', np.stack([-2.95 + .22 * np.cos(t * TAU), 1.86 + .22 * np.sin(t * TAU), z - .21 + .42 * t / 11], -1), .018, 6, .6)
m.lathe('steel', np.array((-2.95, 1.86, .8)), [(.1, -.1), (.13, 0), (.09, .12), (.13, .16), (0, .17)], 16, axis=axis)

# Scanned things from Poly Haven.
materials, scanned = {}, {}
def place(name, triangles, at, size=1., turn=None, key=None):
    if name not in scanned: scanned[name] = scans.scan(SOURCES, name, triangles)
    for mat, (p, n, uv, t) in scanned[name].items():
        r = np.eye(3) if turn is None else turn
        m.tiles.setdefault(mat, 1)
        m.put(mat, p * size @ r + at, n @ r, uv, t)
X90 = spin((0, 1, 0), np.pi / 2)
for s in (1, -1):
    place('lifebuoy', 1500, (-.62, 2.02, s * (W + .1)), .8, spin((0, 1, 0), 0 if s > 0 else np.pi))
    for q in (-4, -1.7, 2.1, 3.9):
        c = side(np.array(q), np.array(.3)) * (1, 1, s)
        place('old_tyre', 900, c + (0, -.05, .1 * s), 1.05, spin((0, 1, 0), 0 if q > 3 else 0))
        for d in (-.1, .1): wire(c + (d, .22, .1 * s), (q + d, float(rail(np.array(q))), c[2] + .02 * s), 0, .014, 'rope', .7)
place('wooden_crate_01', 1800, (-3.85, fd(-3.8), 1.62), 1.05, spin((0, 1, 0), 1.5))
place('plastic_crate_03', 2600, (-3.7, fd(-3.7), -1.55), 1.35, spin((0, 1, 0), .1))
place('plastic_crate_03', 2600, (-3.68, fd(-3.7) + .34, -1.57), 1.35, spin((0, 1, 0), .25))
place('plastic_crate_03', 2600, (2.95, fd(2.9), .95), 1.35, spin((0, 1, 0), 1.2))
place('Barrel_01', 1500, (-2.0, fd(-2) , 1.72), .8, spin((0, 1, 0), 1))
place('portable_searchlight', 1600, (.45, ROOF + .42, .35), 2.6, spin((0, 1, 0), np.pi / 2))
m.tube('steel', [(.45, ROOF, .35), (.45, ROOF + .25, .35)], .05, 12)
for z in (-.95, .85): place('industrial_wall_lamp', 1400, (B - .03, 3.58, z), .55, spin((0, 1, 0), -np.pi / 2))
place('industrial_wall_lamp', 1400, M + (-.12, 5.6, 0), .8, spin((0, 1, 0), -np.pi / 2))

# Who steers: the traveller of the Courtyard sample in oilskins, with both hands on the wheel.
bpy = scans.empty()
bpy.ops.import_scene.gltf(filepath=os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Courtyard/Assets/traveller.glb'))
from mathutils import Matrix, Vector
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
rig.animation_data_clear()
for bone in rig.pose.bones: bone.matrix_basis = Matrix.Identity(4)
FEET, turn = np.array((-.12, 1.645, 0.)), X90
# Blender: the figure looks along -Y, and its left is +X. In the boat it looks along +X.
def blender(at):
    v = (np.asarray(at) - FEET) @ turn.T
    return Vector((v[0], -v[2], v[1]))
probe = np.array((0, 0, 1.)) @ turn
if probe[0] < 0: turn = spin((0, 1, 0), -np.pi / 2)
for s, name in ((-1, 'l'), (1, 'r')):
    goal = bpy.data.objects.new('goal', None); bpy.context.scene.collection.objects.link(goal)
    goal.location = blender(wheel + (-.07, .12, s * .29))
    elbow = bpy.data.objects.new('elbow', None); bpy.context.scene.collection.objects.link(elbow)
    elbow.location = blender(FEET + (.1, .75, s * .75))
    ik = rig.pose.bones['lowerarm_' + name].constraints.new('IK')
    ik.target, ik.chain_count, ik.pole_target, ik.pole_angle = goal, 2, elbow, 0
    for finger in ('index', 'middle', 'ring', 'pinky'):
        for k in (1, 2, 3):
            b = rig.pose.bones[f'{finger}_0{k}_{name}']; b.rotation_mode = 'XYZ'; b.rotation_euler = (.75, 0, 0)
bpy.context.view_layer.update()
keep = {'skin': 3500, 'clothes': 9000, 'boots': 2500, 'cap': 1500, 'hair': 1200}
bodies = []
for o in bpy.data.objects:
    if o.type == 'MESH' and o.name in keep:
        less = o.modifiers.new('less', 'DECIMATE'); less.ratio = min(1, keep[o.name] / len(o.data.polygons)); bodies.append(o)
for mat, (p, n, uv, t) in scans.arrays(bodies, bpy).items():
    m.tiles[mat] = 1
    m.put(mat, p @ turn + FEET, n @ turn, uv, t)

print('Shading'); m.shade(36, 1.7, .22)

# Materials
g = Glb()
W2, H2 = 2048, 1024
def noise(w, h, cells, seed, octaves=4):
    r = np.random.default_rng(seed); out = 0
    for o in range(octaves):
        c = (max(2, cells[1] * 2 ** o), max(2, cells[0] * 2 ** o))
        a = r.random(c); a = np.pad(a, ((0, 1), (0, 1)), 'wrap')
        im = Image.fromarray((a * 255).astype(np.uint8)).resize((w + 2 * w // c[1], h + 2 * h // c[0]), Image.BICUBIC).crop((0, 0, w, h))
        out = out + np.asarray(im, float) / 255 / 2 ** o
    return out / sum(1 / 2 ** o for o in range(octaves))
def step(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
# The upper half of the picture is the side, the lower half the transom.
yy = np.arange(H2) % (H2 // 2)
Y = TOP - (yy + .5) / (H2 // 2) * (TOP - DEEP)
Y = np.repeat(Y[:, None], W2, 1)
fine, wide, spots = noise(W2, H2, (60, 40), 1), noise(W2, H2, (9, 6), 2), noise(W2, H2, (40, 22), 3)
drip = noise(W2, H2, (240, 3), 4, 3)
red, anti, white = np.array((.30, .018, .012)), np.array((.018, .024, .035)), np.array((.62, .6, .54))
wave = .035 * (wide - .5)
C = np.where((Y < .12 + wave)[..., None], anti, red)
C = np.where(((Y > .12 + wave) & (Y < .27 + wave))[..., None], white, C)
C = np.where((Y > 1.86)[..., None] & (np.arange(H2) < H2 // 2)[:, None, None], white * .97, C) if False else C
C = C * (.72 + .5 * fine[..., None]) * (.85 + .3 * wide[..., None])
# Rust runs down from the freeing ports and wherever paint is gone.
rust = np.array((.16, .055, .018))
bare = step(spots * .7 + fine * .3, .63, .7) * (Y > .1)
runs = step(drip, .6, .78) * step(Y, -.1, .5) * (1 - step(Y, 1.4, 2.3)) * (.35 + .65 * wide)
C = C * (1 - .8 * bare[..., None]) + rust * (.8 * bare[..., None])
C = C * (1 - .55 * runs[..., None]) + rust * (.55 * runs[..., None])
# Weed at the waterline.
weed = step(Y, -.5, .05) * (1 - step(Y, .1, .3)) * step(fine, .35, .6)
C = C * (1 - .7 * weed[..., None]) + np.array((.022, .035, .012)) * (.7 * weed[..., None])
ink = Image.new('L', (W2, H2), 0)
d = ImageDraw.Draw(ink)
px, py = W2 / LENGTH, H2 / 2 / (TOP - DEEP)
def write(text, x, y, tall, low):
    f = ImageFont.load_default(400)
    a, b, c, e = f.getbbox(text)
    im = Image.new('L', (c - a, e - b), 0); ImageDraw.Draw(im).text((-a, -b), text, 255, f)
    w = tall * (c - a) / (e - b)
    im = im.resize((int(w * px), int(tall * py)), Image.LANCZOS).filter(ImageFilter.MaxFilter(5))
    ink.paste(im, (int(x * px - im.width / 2), int((TOP - y) * py - im.height / 2 + low)), im)
write('PETREL', LENGTH * .5, 1.42, .3, H2 // 2)
write('NORTH HAVEN', LENGTH * .5, 1.02, .15, H2 // 2)
write('NH 316', LENGTH / 2, .66, .46, 0)
paint = np.asarray(ink, float) / 255 * (1 - .8 * bare) * (.8 + .3 * fine)
C = C * (1 - paint[..., None]) + np.array((.66, .64, .57)) * paint[..., None]
seams = np.abs(((Y + 2) / .19) % 1 - .5) * 2
height = step(1 - seams, .02, .12) * 1.2 + fine * .3 - bare * .6
C *= (.55 + .45 * step(1 - seams, .01, .08))[..., None]
R = np.clip(.34 + .4 * bare + .25 * runs + .2 * fine + .25 * (Y < .1), .2, 1)
hull = [Image.fromarray((np.clip(C, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)), relief(height, 1.1), Image.fromarray(np.dstack([np.full_like(R, 255), R * 255, np.zeros_like(R)]).astype(np.uint8))]
mats = {'hull': g.material('hull', *hull)}
def paper(name, source, color, size=1024, metal=1., bump=1., rough=1.): 
    return g.material(name, photo(pic(source, 'diff'), size, **color), plain(pic(source, 'nor'), size), plain(pic(source, 'arm'), size // 2), rough, metal, bump)
mats['white'] = paper('white', 'rusty_metal_02', dict(gray=.45, mean=.5, contrast=.55), metal=.0, bump=.6)
mats['deck'] = paper('deck', 'weathered_planks', dict(gray=.45, mean=.115, contrast=.9), metal=0)
mats['wood'] = paper('wood', 'rough_wood', dict(gray=0, mean=.13, tint=(1.35, .92, .55)), 512, metal=0)
mats['steel'] = paper('steel', 'blue_metal_plate', dict(gray=1, mean=.12), 512, metal=.6)
mats['rust'] = paper('rust', 'rusty_metal_02', dict(gray=0, mean=.09, contrast=1.2, tint=(1.5, .75, .4)), 512, metal=0)
flat = photo(pic('green_metal_rust', 'diff'), 512, gray=1, mean=.3, contrast=.8)
fn, fa = plain(pic('green_metal_rust', 'nor'), 512), plain(pic('green_metal_rust', 'arm'), 512)
for name, color in (('black', (.12, .12, .13)), ('red', (1, .07, .045)), ('yellow', (1.5, .72, .06)), ('orange', (2.2, .5, .06))):
    mats[name] = g.material(name, flat, fn, fa, .9, 0, .35, (*np.clip(color, 0, 1), 1))
# Net and rope are drawn.
s = 512
u, v = np.meshgrid(np.arange(s) / s, np.arange(s) / s)
k = 9
cord = np.minimum(np.abs(((u + v) * k) % 1 - .5), np.abs(((u - v) * k) % 1 - .5))
cord2 = np.minimum(np.abs(((u + v) * k + .37) % 1 - .5), np.abs(((u - v) * k + .61) % 1 - .5))
top, under = 1 - step(cord, .05, .1), 1 - step(cord2, .05, .1)
n0 = noise(s, s, (30, 30), 9)
tone = (.02 + .3 * top + .12 * under * (1 - top)) * (.6 + .8 * n0)
C = np.array((.10, .62, .42)) * tone[..., None] + np.array((.05, .05, .04)) * n0[..., None]
mats['net'] = g.material('net', Image.fromarray((C.clip(0, 1) ** (1 / 2.2) * 255).astype(np.uint8)), relief(top * 2 + under, 1.6), None, .85)
twist = .5 + .5 * np.sin((u * 3 + v * 6) * TAU)
C = np.array((.36, .27, .15)) * (.25 + .75 * twist ** .6)[..., None] * (.7 + .5 * noise(s, s, (60, 60), 10))[..., None]
mats['rope'] = g.material('rope', Image.fromarray((C.clip(0, 1) ** (1 / 2.2) * 255).astype(np.uint8)).resize((256, 256)), relief(twist * 5, 1).resize((256, 256)), None, .95)
mats['glass'] = g.material('glass', rough=.06, factor=(.02, .03, .035, .32), blend=True)
mats['screen'] = g.material('screen', rough=.3, factor=(.02, .02, .02, 1), glow=(.05, .5, .3))
def scanned_material(mat, model, size=512, **color):
    arm = plain(scans.image(SOURCES, model, 'arm'), size // 2)
    mats[mat] = g.material(mat, photo(scans.image(SOURCES, model, 'color'), size, **color), plain(scans.image(SOURCES, model, 'normal'), size), arm, 1, 1)
for mat, model in (('lifebuoy', 'lifebuoy'), ('old_tyre', 'old_tyre'), ('wooden_crate_01', 'wooden_crate_01'), ('plastic_crate_03', 'plastic_crate_03'), ('Barrel_01', 'Barrel_01'),
                   ('portable_searchlight', 'portable_searchlight'), ('industrial_wall_lamp', 'industrial_wall_lamp')): scanned_material(mat, model)
mats['portable_searchlight_glass'] = g.material('searchlight', rough=.2, factor=(.5, .5, .5, 1), glow=(1, .92, .75))
mats['industrial_wall_lamp_glass'] = g.material('lamp', rough=.3, factor=(.5, .5, .5, 1), glow=(1, .72, .38))
# Clothes: the wardrobe's own pictures, dyed for the weather.
import io, json, struct
raw = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Courtyard/Assets/wardrobe.glb'), 'rb').read()
size = struct.unpack('<I', raw[12:16])[0]
w, blob = json.loads(raw[20:20 + size]), raw[28 + size:]
def worn(slot):
    v = w['bufferViews'][w['images'][w['textures'][slot['index']]['source']]['bufferView']]
    return Image.open(io.BytesIO(blob[v.get('byteOffset', 0):][:v['byteLength']]))
for q in w['materials']:
    name = q['name']
    if name not in keep: continue
    im = worn(q['pbrMetallicRoughness']['baseColorTexture'])
    c = np.asarray(im.convert('RGB').resize((512, 512)), float) / 255
    if name in ('clothes', 'cap', 'boots'):
        y = (c ** 2.2) @ (.2126, .7152, .0722)
        y = np.clip(y / y.mean(), .35, 1.8) ** .6
        dye = {'clothes': (.72, .36, .02), 'cap': (.72, .36, .02), 'boots': (.05, .06, .05)}[name]
        c = np.clip(y[..., None] * dye, 0, 1) ** (1 / 2.2)
    bump = worn(q['normalTexture']).convert('RGB').resize((512, 512)) if 'normalTexture' in q else None
    mats[name] = g.material(name, Image.fromarray((c * 255).astype(np.uint8)), bump, None, {'clothes': .38, 'cap': .4, 'boots': .35}.get(name, .6))
g.model('boat', m, mats)
g.save(OUT)
