"""The water of Art/splash.cpp as pictures that the game reads. Needs numpy, scipy and Pillow.

python Art/splash.py side FOLDER .26    the wave at the side of the ship, from the files in FOLDER with cells of .26 m
python Art/splash.py bow FOLDER .30     the bow that falls into a crest
python Art/splash.py clumps             torn water, the picture on each piece

splash-side.png, splash-bow.png  the paths of 24,576 pieces of water. Each piece has a column and each row is a moment,
             ten to a second. The upper half holds the high bytes of the place and how closed the water is there, the
             lower half the low bytes and the light from above.
clumps.png   sixteen clumps, from closed foam in the first row to lone drops in the last. Red and green hold the slope of
             the water, blue its thickness and alpha how much it covers. Water moves along Y.
"""
import pathlib
import sys
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image
from scipy import ndimage as nd

OUT = pathlib.Path(__file__).resolve().parent.parent / "Assets"


def paths(kind, folder, cell, count=24576):
    KEYS, WIDE = 46, 2048
    rng = np.random.default_rng(4)
    sm = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
    lo = np.array([-64, -20, -64.])  # the corner of a block of 128 m that holds all water
    # The light and how closed the water is come from a coarser grid.
    G = .5; g0 = np.array([-46, -10, -26.]) if kind == 'side' else np.array([-46, -10, -2.]); shape = (150, 130, 124)

    def load(k):
        p = pathlib.Path(folder, f'{k * 3:03d}.bin')
        if not p.exists(): return None
        a = np.fromfile(p, 'f4', offset=4).reshape(-1, 9); ids = a[:, 8].view('u4').astype('i8')
        x, foam, air = a[:, :3], a[:, 6], a[:, 7]; y = x[:, 1]; t = k / 10
        base = sm(-1, 2, y) if kind == 'bow' else sm(-7.5, -4.5, y); wet = air < .05
        base = np.where(wet, base * (sm(.55, 1, foam) * sm(1, 4.5, y) if kind == 'bow' else (.45 + .55 * foam) * (1 - .9 * sm(1.7, 2.8, t))), base)
        keep = (base > .04) & np.all((x > lo + 1) & (x < lo + 126), 1); a = a[keep]; base = base[keep]; ids = ids[keep]; x = a[:, :3]; air = a[:, 7]
        base = (base * np.exp(-air * .10)).astype('f4')
        c = np.clip(((x - g0) / G).astype('i4'), 0, np.array(shape) - 1); flat = np.ravel_multi_index(c.T, shape)
        full = 8 * (G / cell) ** 3; rho = (np.bincount(flat, base, np.prod(shape)).reshape(shape) / full).astype('f4')
        up = np.empty_like(rho); col = np.zeros((shape[0], shape[2]), 'f4')
        for j in range(shape[1] - 1, -1, -1): col = nd.uniform_filter(col, 3); up[:, j] = col; col = col + rho[:, j] * G
        out_ = np.cumsum(rho[:, :, ::-1], 2)[:, :, ::-1] * G - rho * G; along = np.cumsum(rho, 0) * G; along = np.minimum(along, along[-1:] - along)
        light = .46 * np.exp(-1.9 * up) + .36 * np.exp(-1.9 * out_) + .18 * np.exp(-1.6 * along); light = nd.gaussian_filter(light, .55)
        near = nd.gaussian_filter(rho, 1.1); L, N = light.ravel()[flat], near.ravel()[flat]
        return ids, x.astype('f4'), a[:, 3:6].astype('f4'), base, N, L, air

    frames = [f for f in ThreadPoolExecutor(4).map(load, range(KEYS)) if f is not None]
    KEYS = len(frames)
    top = max(f[0].max() for f in frames if len(f[0])) + 1
    picked = np.zeros(top, bool)
    # Every place that anybody can see gets a piece of water. Pieces that were picked before count.
    C = .8 if kind == 'side' else .85
    order = sorted(range(1, KEYS, 2), key=lambda k: abs(k - 11))
    for k in order:
        ids, x, v, base, near, light, air = frames[k]; see = (light > .10) & (base > .12)
        key = np.ravel_multi_index(((x - lo) / C).astype('i4').T, (164, 164, 164)); mine = picked[ids]
        taken = np.zeros(164 ** 3, bool); taken[key[mine]] = True
        can = np.flatnonzero(see & ~mine & ~taken[key]); can = rng.permutation(can); _, first = np.unique(key[can], return_index=True)
        picked[ids[can[first]]] = True
    want = np.flatnonzero(picked)
    if len(want) > count: want = rng.permutation(want)[:count]
    if len(want) < count:
        more = np.setdiff1d(np.unique(np.concatenate([frames[k][0][frames[k][5] > .3] for k in range(4, KEYS, 6)])), want); want = np.concatenate([want, rng.permutation(more)[:count - len(want)]])
    want = np.sort(want); slot = np.full(top, -1); slot[want] = np.arange(len(want)); n = len(want)
    P = np.full((KEYS, n, 3), np.nan); V = np.zeros((KEYS, n, 3)); S = np.zeros((KEYS, n)); L = np.full((KEYS, n), .5)
    for k, (ids, x, v, base, near, light, air) in enumerate(frames):
        s = slot[ids]; ok = s >= 0; s = s[ok]; P[k, s] = x[ok]; V[k, s] = v[ok]; L[k, s] = light[ok]
        S[k, s] = (.10 + .90 * np.clip(near[ok] * 1.6, 0, 1) ** .55) * np.clip(base[ok] * 1.4, 0, 1)
    g = np.array([0, -9.8, 0]) * .1
    for k in range(1, KEYS):
        miss = np.isnan(P[k, :, 0]) & ~np.isnan(P[k - 1, :, 0]); V[k, miss] = V[k - 1, miss] + g; P[k, miss] = P[k - 1, miss] + V[k, miss] * .1; L[k, miss] = L[k - 1, miss]
    for k in range(KEYS - 2, -1, -1):
        miss = np.isnan(P[k, :, 0]); V[k, miss] = V[k + 1, miss] - g; P[k, miss] = P[k + 1, miss] - V[k, miss] * .1; L[k, miss] = L[k + 1, miss]
    P = np.clip((P - lo) / 128, 0, .99999); q = (P * 65536).astype('i4')
    # Two centimeters are enough. What nobody sees needs no place, and smaller numbers make a smaller file.
    q = (q & ~7) | 4; S = np.round(S * 63) / 63; L = np.round(L * 63) / 63
    seen = S > 0; seen[1:] |= S[:-1] > 0; seen[:-1] |= S[1:] > 0; q[~seen] = 0; L[~seen] = 0
    # Neighbors in the picture are neighbors in the air, so the file gets smaller.
    mid = P[min(14, KEYS - 1)]; o = np.lexsort((mid[:, 0], (mid[:, 1] * 40).astype(int), (mid[:, 2] * 40).astype(int))); q, S, L = q[:, o], S[:, o], L[:, o]
    blocks = -(-count // WIDE); img = np.zeros((blocks * KEYS * 2, WIDE, 4), 'u1')
    for i in range(blocks):
        s = slice(i * WIDE, min((i + 1) * WIDE, n)); m = s.stop - s.start; half = blocks * KEYS
        if m <= 0: continue
        img[i * KEYS:(i + 1) * KEYS, :m, :3] = q[:, s] >> 8; img[i * KEYS:(i + 1) * KEYS, :m, 3] = np.round(S[:, s] * 255)
        img[half + i * KEYS:half + (i + 1) * KEYS, :m, :3] = q[:, s] & 255; img[half + i * KEYS:half + (i + 1) * KEYS, :m, 3] = np.round(np.clip(L[:, s], 0, 1) * 255)
    Image.fromarray(img, 'RGBA').save(OUT / f'splash-{kind}.png', optimize=True)


def clumps():
    S, T = 256, 4
    rng = np.random.default_rng(11)

    def noise(freq, stretch=1.0, seed=0):
        r = np.random.default_rng(seed)
        out = np.zeros((S, S)); amp = 1; f = freq
        for _ in range(5):
            n = r.random((int(f / stretch) + 4, int(f) + 4))
            y, x = np.mgrid[0:S, 0:S] / S
            out += amp * nd.map_coordinates(n, [y * f / stretch + 1, x * f + 1], order=3, mode='nearest'); amp *= .55; f *= 2.03
        return (out - out.mean()) / out.std()

    def drops(count, low, high, spread, stretch, cluster, seed):
        """The height of many round drops. Where they touch they flow together."""
        r = np.random.default_rng(seed); h = np.zeros((S, S)); centers = r.normal(0, spread * .7, (cluster, 2))
        for _ in range(count):
            c = centers[r.integers(cluster)] + r.normal(0, spread * .42, 2)
            d = np.hypot(*c)
            rad = (low * (high / low) ** (r.random() ** 2.6)) * (1 - .5 * min(d / 1.0, 1))
            cx, cy = (c * .5 + .5) * S; st = stretch * (.7 + .7 * r.random())
            R = rad * S; x0, x1, y0, y1 = int(cx - 3 * R), int(cx + 3 * R) + 2, int(cy - 3 * R * st), int(cy + 3 * R * st) + 2
            if x0 < 1 or y0 < 1 or x1 > S - 1 or y1 > S - 1: continue
            y, x = np.mgrid[y0:y1, x0:x1]
            h[y0:y1, x0:x1] += R * np.exp(-(((x - cx) / R) ** 2 + ((y - cy) / (R * st)) ** 2) * 1.4)
        return h

    sheet = np.zeros((S * T, S * T, 4)); yy, xx = (np.mgrid[0:S, 0:S] + .5) / S * 2 - 1
    for row in range(T):
        for col in range(T):
            k = row * 4 + col; rad = np.hypot(xx, yy); edge = rad + .16 * noise(5, 1.4, 50 + k)
            if row == 0:
                # Heads of foam with drops at the rim.
                bump = noise(7, 1.3, k) * .5 + noise(17, 1.4, 20 + k) * .35 + noise(40, 1.3, 30 + k) * .2
                body = np.clip((.78 - edge) / .30, 0, 1)
                h = body ** .7 * (12 + 4.2 * bump) + .9 * drops(420, .006, .026, .75, 1.3, 7, 70 + k)
            elif row == 1:
                # A sheet that tears: a net of water with holes.
                holes = 1 - np.abs(noise(6, 1.9, k)) * .8 - .35 * np.abs(noise(14, 1.7, 90 + k))
                body = np.clip((.82 - edge) / .34, 0, 1)
                h = np.maximum(body * (holes * 11 + 2 * noise(30, 1.5, 40 + k)), 0) + drops(520, .005, .026, .72, 1.6, 8, 70 + k)
            elif row == 2: h = drops(760, .0045, .030, .62, 2.1, 6, 70 + k)
            else: h = drops(420, .0036, .015, .78, 1.7, 13, 70 + k)
            h *= np.clip((1.0 - rad) / .14, 0, 1)
            cut = 1.6 if row < 2 else 1.0
            a = np.clip((h - cut * .5) / cut, 0, 1); a = nd.gaussian_filter(a, .6)
            hs = nd.gaussian_filter(h, 1.1); gy, gx = np.gradient(hs)
            n = 1 / np.sqrt(1 + (gx * gx + gy * gy) * .9)
            thick = np.clip(h / 16, 0, 1) ** .6
            # A little mist between the drops.
            mist = np.clip(1 - rad ** 1.4, 0, 1) * (.10 if row > 1 else .05); full = 1 - (1 - a) * (1 - mist)
            sheet[row * S:row * S + S, col * S:col * S + S] = np.stack([-gx * n * .95 * .5 + .5, gy * n * .95 * .5 + .5, thick, full], -1)
    Image.fromarray((np.clip(sheet, 0, 1) * 255 + .5).astype('u1'), 'RGBA').save(OUT / 'clumps.png', optimize=True)


if sys.argv[1] == 'clumps':
    clumps()
else:
    paths(sys.argv[1], sys.argv[2], float(sys.argv[3]))
