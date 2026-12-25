"""Pictures that Art/storm.glsl reads: a loop of small waves, foam and clouds. Needs numpy and Pillow.

python Art/water.py [waves]

ripples.png  64 moments of a square of choppy water, one 128 x 128 tile each. Red and green hold the slope, blue the
             height and alpha the foam that is left where a wave has broken. Every wave repeats after 16 seconds, so
             the last moment leads back to the first.
foam.png     how much foam it takes for a spot to turn white: lace in red, bubbles in green, streaks in blue, noise in alpha
clouds.png   64 layers of a block of cloud, one 64 x 64 tile each: billows, smaller billows, wisps and broad noise
"""
import pathlib
import sys
import numpy as np
from PIL import Image

OUT = pathlib.Path(__file__).resolve().parent.parent / "Assets"
TAU = 2 * np.pi


def bytes_of(a): return (np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)


def tiles(volume, across):
    """Layers first, laid out in rows."""
    d, h, w, c = volume.shape
    return volume.reshape(d // across, across, h, w, c).swapaxes(1, 2).reshape(d // across * h, across * w, c)


def even(a):
    """Give every value the same share of the picture, so a threshold of x covers x of it."""
    order = np.argsort(a, axis=None, kind="stable")
    out = np.empty(a.size)
    out[order] = np.linspace(0, 1, a.size)
    return out.reshape(a.shape)


def ripples(n=128, frames=64, size=64., period=16., wind=17., seed=4):
    rng = np.random.default_rng(seed)
    k1 = TAU * np.fft.fftfreq(n, size / n)
    kx, kz = np.meshgrid(k1, k1)
    k = np.hypot(kx, kz)
    k[0, 0] = 1
    omega = np.sqrt(9.81 * k)
    longest = 24.
    along = kx / k
    p = np.exp(-1 / (k * wind * wind / 9.81) ** 2) / k ** 3.7 * (.12 + .88 * np.clip(along, 0, 1) ** 2)
    p *= 1 / (1 + (TAU / longest / k) ** 8)          # The mesh carries the longer waves.
    p *= np.exp(-(omega / 6.4) ** 6)                 # A wave needs four moments per beat.
    p[0, 0] = 0
    h0 = (rng.normal(size=k.shape) + 1j * rng.normal(size=k.shape)) * np.sqrt(p)
    omega = np.round(omega * period / TAU) * TAU / period
    slope = []
    raw = []
    for f in range(frames):
        t = f * period / frames
        h = h0 * np.exp(-1j * omega * t)
        real = lambda s: np.fft.ifft2(s).real * n * n
        raw.append([real(h), real(1j * kx * h), real(1j * kz * h), real(-kx * kx / k * h), real(-kz * kz / k * h), real(-kx * kz / k * h)])
    raw = np.array(raw)
    scale = .27 / np.sqrt((raw[:, 1] ** 2 + raw[:, 2] ** 2).mean())
    raw *= scale
    h, sx, sz, dxx, dzz, dxz = raw.swapaxes(0, 1)
    chop = 1.15
    jx, jz = 1 + chop * dxx, 1 + chop * dzz
    jacobian = jx * jz - (chop * dxz) ** 2
    foam = np.zeros((n, n))
    left = np.empty_like(h)
    for lap in range(2):
        for f in range(frames):
            foam = np.maximum(foam * .9, np.clip((.62 - jacobian[f]) * 2.4, 0, 1))
            left[f] = foam
    nx, nz = sx / np.clip(jx, .45, 3), sz / np.clip(jz, .45, 3)
    print("ripples: slope", np.abs(nx).max(), "height", h.std(), np.abs(h).max(), "foam", left.mean())
    v = np.stack([nx / 2.4 + .5, nz / 2.4 + .5, h / (8 * h.std()) + .5, left], -1)
    Image.fromarray(bytes_of(tiles(v, 8))).save(OUT / "ripples.png", optimize=True)


def waves():
    """Write the long waves into Sea.cs and swell.glsl. The mesh and the ship must see the same sea."""
    rng = np.random.default_rng(11)
    length = np.array([336, 296, 258, 226, 194, 164, 134, 110, 90, 73, 59, 48, 39, 31.5, 25.5, 21, 17.2, 14, 11.4, 9.3])
    height = np.array([2.5, 3.6, 3.9, 3.0, 2.1, 1.5, 1.15, .95, .78, .63, .51, .42, .34, .275, .225, .186, .152, .124, .1, .082])
    spread = np.where(length > 130, .2, np.where(length > 60, .42, .8))
    turn = np.clip(rng.normal(size=len(length)), -1.6, 1.6) * spread
    turn[:6] = [-.16, .1, -.02, .22, -.3, .34]
    # An old swell comes from the starboard quarter. It rolls the ship while she holds her bow into the storm.
    length[4], height[4], turn[4] = 205, 1.8, -1.93
    phase = rng.random(len(length)) * TAU
    rows = [(-np.cos(a) * TAU / l, np.sin(a) * TAU / l, h, f) for l, h, a, f in zip(length, height, turn, phase)]
    print("waves: significant height", 4 * np.sqrt((height ** 2).sum() / 2), "steepness", (height * TAU / length).sum())
    text = lambda form: ",\n".join("    " + ", ".join(form % r for r in rows[i:i + 4]) for i in range(0, len(rows), 4))
    for name, form in (("Sea.cs", "new(%.6ff, %.6ff, %.3ff, %.4ff)"), ("Art/swell.glsl", "vec4(%.6f, %.6f, %.3f, %.4f)")):
        path = OUT.parent / name
        head, rest = path.read_text().split("// waves\n")
        path.write_text(head + "// waves\n" + text(form) + "\n" + rest[rest.index("// end"):])


def value(n, cells, rng, depth=None):
    """Smooth noise that repeats, on a square or a cube, from random gradients."""
    dims = 2 if depth is None else 3
    g = rng.normal(size=(cells,) * dims + (dims,))
    g /= np.linalg.norm(g, axis=-1, keepdims=True)
    axis = np.arange(n) * cells / n
    grid = np.stack(np.meshgrid(*[axis] * dims, indexing="ij"), -1)
    base = np.floor(grid).astype(int)
    f = grid - base
    s = f * f * f * (f * (f * 6 - 15) + 10)
    out = 0
    for corner in np.ndindex(*(2,) * dims):
        c = np.array(corner)
        at = tuple(((base + c) % cells)[..., d] for d in range(dims))
        w = np.prod(np.where(c == 1, s, 1 - s), -1)
        out = out + w * (g[at] * (f - c)).sum(-1)
    return out * 1.5


def cells2(u, v, count, rng, squash=1.):
    """Distance to the nearest and the second nearest point of a jittered grid that repeats."""
    px, py = rng.random((count, count)), rng.random((count, count))
    x, y = u * count, v * count
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    a, b = np.full(u.shape, 9.), np.full(u.shape, 9.)
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            cx, cy = ix + dx, iy + dy
            d = np.hypot(cx + px[cy % count, cx % count] - x, (cy + py[cy % count, cx % count] - y) * squash)
            b = np.where(d < a, a, np.minimum(b, d))
            a = np.minimum(a, d)
    return a, b


def foam(n=1024, seed=8):
    rng = np.random.default_rng(seed)
    axis = np.arange(n) / n
    v, u = np.meshgrid(axis, axis, indexing="ij")
    warp = lambda cells, amount: (amount * value(n, cells, rng), amount * value(n, cells, rng))
    a, b = warp(5, .06), warp(14, .02)
    c = warp(40, .006)
    uu, vv = u + a[0] + b[0] + c[0], v + a[1] + b[1] + c[1]
    lace = np.zeros((n, n))
    for count, weight, width in ((9, 1., .34), (19, .86, .42), (41, .7, .5), (83, .5, .6)):
        f1, f2 = cells2(uu % 1, vv % 1, count, rng)
        lace = np.maximum(lace, weight * np.clip(1 - (f2 - f1) / width, 0, 1) ** 1.6)
    patches = sum(value(n, c, rng) * w for c, w in ((4, .5), (9, .32), (22, .2), (60, .12)))
    fine = sum(value(n, c, rng) * w for c, w in ((90, .5), (180, .4)))
    lace = even(lace * .62 + .62 * patches + .14 * fine)
    bubbles = np.zeros((n, n))
    for count, weight in ((60, .8), (120, .65), (210, .5)):
        f1, _ = cells2((u + b[0]) % 1, (v + b[1]) % 1, count, rng)
        ring = np.exp(-((f1 - .34) / .1) ** 2)
        bubbles = np.maximum(bubbles, weight * ring)
    bubbles = even(bubbles + .45 * patches + .2 * fine)
    # The wind draws foam out into lines along U.
    streak = 0
    for su, sv, w in ((3, 38, .6), (6, 80, .5), (12, 170, .34)):
        g = rng.random((sv, su))
        wander = v + .012 * value(n, 3, rng) + .004 * value(n, 9, rng)
        x, y = u * su, (wander % 1) * sv
        ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
        fx, fy = x - ix, y - iy
        fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
        at = lambda i, j: g[j % sv, i % su]
        streak = streak + w * ((at(ix, iy) * (1 - fx) + at(ix + 1, iy) * fx) * (1 - fy) + (at(ix, iy + 1) * (1 - fx) + at(ix + 1, iy + 1) * fx) * fy)
    streak = even(streak + .2 * fine + .16 * lace)
    noise = even(sum(value(n, c, rng) * w for c, w in ((3, 1.), (6, .6), (13, .36), (27, .2), (55, .12), (110, .07))))
    Image.fromarray(bytes_of(np.stack([lace, bubbles, streak, noise], -1))).save(OUT / "foam.png", optimize=True)


def cells3(n, count, rng):
    p = rng.random((count,) * 3 + (3,))
    axis = (np.arange(n) + .5) * count / n
    grid = np.stack(np.meshgrid(axis, axis, axis, indexing="ij"), -1)
    base = np.floor(grid).astype(int)
    best = np.full((n,) * 3, 9.)
    for c in np.ndindex(3, 3, 3):
        cell = base + np.array(c) - 1
        q = cell + p[tuple((cell % count)[..., d] for d in range(3))]
        best = np.minimum(best, ((q - grid) ** 2).sum(-1))
    return np.clip(1 - np.sqrt(best), 0, 1)


def clouds(n=64, seed=15):
    rng = np.random.default_rng(seed)
    perlin = sum(value(n, c, rng, n) * w for c, w in ((4, 1.), (8, .5), (16, .25), (32, .12)))
    perlin = (perlin - perlin.min()) / np.ptp(perlin)
    w4, w8, w16, w32 = (cells3(n, c, rng) for c in (4, 8, 16, 28))
    coarse = .6 * w4 + .27 * w8 + .13 * w16
    middle = .6 * w8 + .27 * w16 + .13 * w32
    wisps = sum(np.abs(value(n, c, rng, n)) * w for c, w in ((6, .6), (12, .4), (24, .25)))
    broad = sum(value(n, c, rng, n) * w for c, w in ((2, 1.), (4, .5), (8, .2)))
    billow = perlin * .55 + coarse * .6
    stretch = lambda a: np.clip((a - np.quantile(a, .003)) / (np.quantile(a, .997) - np.quantile(a, .003)), 0, 1)
    v = np.stack([stretch(billow), stretch(middle), stretch(wisps), stretch(broad)], -1)
    Image.fromarray(bytes_of(tiles(v, 8))).save(OUT / "clouds.png", optimize=True)


if __name__ == "__main__":
    waves()
    if "waves" not in sys.argv:
        ripples()
        foam()
        clouds()
