"""Build the containers: python cargo.py SOURCES ../Assets/cargo.glb. SOURCES comes from scans.py.

The color picture holds data for Art/container.glsl, so one picture serves every color of paint: red is how bright the
steel is, green how much of it has rusted and blue where there is lettering.
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from shapes import Glb, Model, unit

SOURCES, OUT = sys.argv[1:3]
rng = np.random.default_rng(9)
L, H, W = 12.19, 2.59, 2.44
PX = 168                                    # pixels per meter
WIDE, TALL = 2048, 3072
SIDE, ROOF, END = 440, 412, 436             # heights of the strips
BRANDS = [None, 'NORDVAKT', 'HALCYON', 'KESTREL LINES', 'NORTH HAVEN RELIEF']

load = lambda name, slot: np.asarray(Image.open(f'{SOURCES}/t/{name}/{slot}.jpg').convert('RGB'), float) / 255
gray = lambda a: a @ (.2126, .7152, .0722)


def tile(a, high, wide, per_meter, turn=False, off=(0, 0)):
    """A picture that repeats, sampled at PX pixels per meter."""
    if turn: a = np.rot90(a)
    n = a.shape[0]
    y = ((np.arange(high) / PX * per_meter * n + off[0]) % n).astype(int)
    x = ((np.arange(wide) / PX * per_meter * n + off[1]) % n).astype(int)
    return a[y][:, x]


def soft(a, r): return np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r)), float) / 255


wall, bumps, arm = load('container_side', 'diff'), load('container_side', 'nor'), load('container_side', 'arm')
flake, scale = gray(load('rusty_metal_04', 'diff')), gray(load('rusty_metal_05', 'diff'))
flaked = np.clip((.36 - flake) * 6, 0, 1)
data, normal, orm = np.zeros((TALL, WIDE, 3)), np.zeros((TALL, WIDE, 3)) + (.5, .5, 1), np.zeros((TALL, WIDE, 3)) + (1, .6, 0)


def strip(y0, x0, high, wide, ribs, seed, frame=.13, turn=False):
    """One wall: ribs from the scan, rust that starts at the edges, runs of dirt below them."""
    r = np.random.default_rng(seed)
    off = r.integers(0, 1024, 2)
    s = 1 / 2.78
    lum = gray(tile(wall, high, wide, s, turn, (0, off[1] if ribs else 0)))
    lum = lum / lum.mean()
    f1, f2 = tile(flaked[..., None], high, wide, 1 / 3.1, off=off)[..., 0], tile(scale[..., None], high, wide, 1 / 2.3, off=off[::-1])[..., 0]
    yy, xx = np.mgrid[0:high, 0:wide]
    edge = np.minimum(np.minimum(yy, high - 1 - yy), np.minimum(xx, wide - 1 - xx)) / PX
    low = (high - 1 - yy) / PX
    rust = np.clip(f1 * (.05 + 1.1 * np.exp(-edge / .07) + .7 * np.exp(-low / .16)) - .06, 0, 1)
    dents = np.zeros((high, wide))
    for _ in range(int(wide / 90)):                    # scratches with a run of rust under each
        x, y, d = r.integers(0, wide), r.integers(int(high * .1), int(high * .9)), r.integers(10, 90)
        dents[y:y + 3, x:x + r.integers(6, 40)] = 1
        n = dents[y:y + d, x:x + 5].shape[0]
        dents[y:y + d, x:x + 4] = np.maximum(dents[y:y + d, x:x + 4], np.linspace(.8, 0, n)[:, None])
    rust = np.clip(rust + soft(dents, 1.2) * 1.2, 0, 1)
    run = soft(np.repeat(r.random((1, wide)), high, 0), 3) ** 2
    dirt = np.clip(run * 1.6 * np.exp(-yy / PX / 1.2) + .8 * np.exp(-low / .3), 0, 1)
    data[y0:y0 + high, x0:x0 + wide, 0] = np.clip(lum * .62 * (1 - .38 * dirt) * (1 - rust) + rust * (.25 + .9 * f2), 0, 1)
    data[y0:y0 + high, x0:x0 + wide, 1] = rust
    if ribs:
        n = tile(bumps, high, wide, s, turn, (0, off[1]))
        if turn: n = np.stack([1 - n[..., 1], n[..., 0], n[..., 2]], -1)
        normal[y0:y0 + high, x0:x0 + wide] = n
        rib = gray(tile(arm, high, wide, s, turn, (0, off[1]))[..., [0, 0, 0]])
        orm[y0:y0 + high, x0:x0 + wide, 0] = np.clip(rib * 1.05, 0, 1)
    orm[y0:y0 + high, x0:x0 + wide, 1] = np.clip(.42 + .4 * rust + .2 * dirt + .1 * (f2 - .3), 0, 1)


def words(y0, x0, text, size, place, mono=False):
    im = Image.new('L', (WIDE, SIDE))
    ImageDraw.Draw(im).text(place, text, 255, ImageFont.load_default(size), anchor='lm', stroke_width=max(size // 26, 1), stroke_fill=255)
    a = np.asarray(im, float) / 255
    worn = np.clip(1.5 - 1.15 * tile(flaked[..., None], SIDE, WIDE, 1 / 1.7)[..., 0], 0, 1)
    region = data[y0:y0 + SIDE, :, 2]
    region[:] = np.maximum(region, a * worn * (1 - .9 * data[y0:y0 + SIDE, :, 1]))


for k, brand in enumerate(BRANDS):
    y = k * SIDE
    strip(y, 0, SIDE, WIDE, True, 20 + k)
    code = f"{'NVKHCYKSLRLF'[3 * max(k - 1, 0):][:3]}U {rng.integers(100000, 999999)} {rng.integers(0, 9)}"
    if brand:
        big = 215 if len(brand) < 12 else 175 if len(brand) < 15 else 128
        words(y, 0, brand, big, (150, SIDE // 2 + (20 if k < 4 else 0)))
    words(y, 0, code, 34, (1640, 60))
    words(y, 0, '45G1', 34, (1640, 100))
y = 5 * SIDE
strip(y, 0, ROOF, WIDE, True, 40, turn=False)
data[y:y + ROOF, :, 0] *= .92
# The ribs of a roof are shallow. Dirt and water lie between them.
normal[y:y + ROOF, :, :2] = .5 + (normal[y:y + ROOF, :, :2] - .5) * .42
orm[y:y + ROOF, :, 1] = np.clip(orm[y:y + ROOF, :, 1] + .16, 0, 1)
E = y + ROOF
strip(E, 0, END, 412, False, 41)
strip(E, 412, END, 412, True, 42)
strip(E, 824, END, WIDE - 824, False, 43)
im = Image.new('L', (412, END)); d = ImageDraw.Draw(im)
for i, t in enumerate(('MAX GROSS  32500 KG', 'TARE        3880 KG', 'NET        28620 KG', 'CU CAP     76.3 CU M')): d.text((228, 120 + 24 * i), t, 255, ImageFont.load_default(15))
d.text((228, 50), 'NVKU 604417 3', 255, ImageFont.load_default(24))
data[E:E + END, 0:412, 2] = np.asarray(im, float) / 255


def uv(x, y): return np.stack([np.asarray(x, float) / WIDE, np.asarray(y, float) / TALL], -1)


def quad(m, p, n, box):
    """Four corners from the lower left, against the clock, with a rectangle of the picture."""
    x0, y0, x1, y1 = box
    m.put('box', p, [n] * 4, uv([x0, x1, x1, x0], [y1, y1, y0, y0]), [(0, 1, 2), (0, 2, 3)])


def block(m, low, high, seed=0, skip=()):
    """A plain steel bar. Its picture is a piece of painted steel."""
    low, high = np.asarray(low, float), np.asarray(high, float)
    r = np.random.default_rng(int(abs(low * (7, 31, 101)).sum() * 1000))
    for a in range(3):
        for s in (0, 1):
            if (a, s) in skip: continue
            u, v = [(1, 2), (2, 0), (0, 1)][a]
            c = np.array([low, low, low, low])
            c[:, a] = high[a] if s else low[a]
            c[1, u] = c[2, u] = high[u]
            c[2, v] = c[3, v] = high[v]
            n = np.eye(3)[a] * (1 if s else -1)
            du, dv = min((high - low)[u] * PX, 1150), min((high - low)[v] * PX, END - 40)
            x, y = 850 + r.random() * max(1170 - du, 0), E + 18 + r.random() * max(END - 36 - dv, 0)
            t = uv([x, x + du, x + du, x], [y + dv, y + dv, y, y])
            m.put('box', c, [n] * 4, t, [(0, 1, 2), (0, 2, 3)] if s else [(0, 2, 1), (0, 3, 2)])


def container(k):
    m = Model({'box': 1})
    x, z = L / 2, W / 2
    y = k * SIDE
    for s in (1, -1):
        p = [(-x + .1, .12, s * (z - .035)), (x - .1, .12, s * (z - .035)), (x - .1, H - .1, s * (z - .035)), (-x + .1, H - .1, s * (z - .035))]
        if s < 0: p = [p[1], p[0], p[3], p[2]]
        quad(m, p, (0, 0, s), (0, y, WIDE, y + SIDE))
    quad(m, [(-x + .05, H - .03, z - .03), (x - .05, H - .03, z - .03), (x - .05, H - .03, -z + .03), (-x + .05, H - .03, -z + .03)], (0, 1, 0), (0, 5 * SIDE, WIDE, E))
    quad(m, [(-x, .13, -z), (x, .13, -z), (x, .13, z), (-x, .13, z)], (0, -1, 0), (830, E, 2040, E + END))
    quad(m, [(x - .04, .1, z - .05), (x - .04, .1, -z + .05), (x - .04, H - .1, -z + .05), (x - .04, H - .1, z - .05)], (1, 0, 0), (412, E, 824, E + END))
    quad(m, [(-x + .05, .1, -z + .05), (-x + .05, .1, z - .05), (-x + .05, H - .1, z - .05), (-x + .05, H - .1, -z + .05)], (-1, 0, 0), (0, E, 412, E + END))
    for a in (-1, 1):
        for s in (-1, 1):
            block(m, (a * x - (.14 if a > 0 else 0), 0, s * z - (.14 if s > 0 else 0)), (a * x + (0 if a > 0 else .14), H, s * z + (0 if s > 0 else .14)))
            for h in (0, H - .12): block(m, (a * (x - .08) - .1, h, s * (z - .07) - .085), (a * (x - .08) + .1, h + .12, s * (z - .07) + .085))
        block(m, (a * (x - .05) - .05, .02, -z + .1), (a * (x - .05) + .05, .16, z - .1), skip=((2, 0), (2, 1)))
        block(m, (a * (x - .05) - .05, H - .13, -z + .1), (a * (x - .05) + .05, H - .01, z - .1), skip=((2, 0), (2, 1)))
    for s in (-1, 1):
        block(m, (-x + .1, .02, s * (z - .035) - .035), (x - .1, .17, s * (z - .035) + .035), skip=((0, 0), (0, 1)))
        block(m, (-x + .1, H - .1, s * (z - .035) - .035), (x - .1, H - .02, s * (z - .035) + .035), skip=((0, 0), (0, 1)))
    # Doors with four bars and their handles.
    for w in (-.86, -.36, .36, .86):
        block(m, (-x - .03, .12, w - .022), (-x + .02, H - .1, w + .022), skip=((0, 1), (1, 0), (1, 1)))
        for h in (.25, .95, 1.7, 2.3): block(m, (-x - .035, h, w - .06), (-x + .04, h + .07, w + .06), skip=((0, 1),))
        lo = min(w, w - .4 * np.sign(w))
        block(m, (-x - .06, 1.05, lo), (-x - .02, 1.1, lo + .42), skip=((0, 1),))
    block(m, (-x + .01, .14, -.02), (-x + .06, H - .12, .02), skip=((0, 1), (1, 0), (1, 1)))
    return m


g = Glb()
image = lambda a, size=None: (lambda i: i.resize(size, Image.LANCZOS) if size else i)(Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)))
mat = g.material('container', image(data), image(normal, (WIDE, TALL)), image(orm, (WIDE // 2, TALL // 2)))
for k, brand in enumerate(BRANDS): g.model(f'container-{k}', container(k), {'box': mat})
g.save(OUT)
