"""Build the cliff from two scanned rock faces. Needs NumPy, SciPy and Pillow.
  python3 cliff.py SOURCES OUTPUT_FOLDER

The cliff is one sheet: a front, a rounded edge and the first meters of the top. The relief of the scans pushes it outwards.
wall.bin holds that relief. The game makes its mesh from it and climbs on the same numbers, so that a hand which touches the
rock in the rules touches it on screen. Coordinates: X to the right for someone who faces the wall, Y up, Z out of it.
"""
import struct, sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates, grey_dilation

Image.MAX_IMAGE_PIXELS = None
SOURCE, OUT = sys.argv[1:]
# scan: meters across, meters from its deepest to its highest point, size of its pictures, mean light, share of its own hue
BLOCKS, SLABS = ('marble_cliff_06', 8.14, .74, 4096, .20, .30), ('marble_cliff_03', 5.75, .72, 2048, .19, .32)
# The largest forms: meters across, meters deep.
FORMS = ('marble_cliff_05', 17., 2.3)
WIDE, HIGH, LOW, ROUND, CAP = 25., 10.15, -3.2, .30, 2.6
rng = np.random.default_rng(315)


def grey(path):
    a = np.asarray(Image.open(path)).astype(np.float32)
    a = a if a.ndim == 2 else a[..., 0]
    return a / (65535 if a.max() > 300 else 255)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def swell(x, y, size, seed, octaves=3):
    """Smooth noise around zero."""
    out, gain = np.zeros(np.broadcast(x, y).shape), 1
    for k in range(octaves):
        g = np.random.default_rng(seed + k).standard_normal((64, 64))
        out += gain * map_coordinates(g, [np.broadcast_to(y, out.shape) / size + 20, np.broadcast_to(x, out.shape) / size + 32], order=3, mode='wrap')
        size, gain = size / 2, gain / 2
    return out


# Columns lie closer together where she climbs.
xs = [0.]
while xs[-1] < WIDE: xs.append(xs[-1] + .016 + .084 * smooth(2.8, 13, xs[-1]))
half = len(xs) // 8 * 8
xs = np.array(xs[:half + 1])
xs = np.r_[-xs[:0:-1], xs]
ax = np.abs(xs)


def face(x):
    """How the whole cliff bends back into the mountain on both sides."""
    a = np.abs(x)
    return -.018 * np.maximum(0, a - 4.5) * a


base = face(xs)
across = np.r_[0, np.cumsum(np.hypot(np.diff(xs), np.diff(base)))]
across -= across[len(xs) // 2]
rim = HIGH - .055 * np.maximum(0, ax - 9) ** 2 + .22 * swell(xs, 0., 2.6, 5) * smooth(1.8, 4, ax)
rim = np.maximum(rim, LOW + 1.6)
# The way from the foot up, around the edge and back over the top, as a share of its length. Every column has the same rows.
rows = 8 * 92
front = HIGH - ROUND - LOW
arc = ROUND * np.pi / 2
length = front + arc + CAP
s = np.linspace(0, length, rows + 1)


def profile(k):
    """Points and outward directions along one column in (Y, Z)."""
    top = rim[k] - ROUND
    # The rows of the front spread over what this column has.
    t = np.where(s < front, LOW + s / front * (top - LOW), 0)
    a = np.clip((s - front) / ROUND, 0, np.pi / 2)
    y = np.where(s < front, t, top + ROUND * np.sin(a))
    z = base[k] - ROUND + ROUND * np.cos(a) - np.maximum(0, s - front - arc)
    return np.stack([y, z], 1), np.stack([np.sin(a), np.cos(a)], 1)


lines = [profile(k) for k in range(len(xs))]
place = np.stack([p for p, _ in lines], 1)
way = np.stack([n for _, n in lines], 1)
u = np.broadcast_to(across, (rows + 1, len(xs)))
v = np.broadcast_to(s[:, None] + LOW, u.shape)


def relief(scan, u, v, offset):
    name, wide, deep = scan[:3]
    h = grey(f'{SOURCE}/{name}/Displacement.png')
    h = np.asarray(Image.fromarray(h).resize((1024, 1024), Image.BOX))
    n = 1024
    out = map_coordinates(h, [((-v / wide + offset[1]) * n - .5) % n, ((u / wide + offset[0]) * n - .5) % n], order=1, mode='grid-wrap')
    return (out - np.median(h)) * deep


near = 1 - smooth(2.2, 6.0, np.abs(u))
large = (1 - near) * (relief(FORMS, u, v, (.13, .4)) + .25 * swell(u, v * .45, 4.5, 41, 2) - .1) + .05 * near * swell(u, v, 1.6, 51, 2)
large = gaussian_filter(large, [3, 3])
# The scans follow the large forms around their sides instead of stretching across them.
turn = np.diff(large, axis=1) / np.diff(xs)
u = np.cumsum(np.c_[np.zeros(rows + 1), np.sqrt((np.diff(xs) ** 2 + np.diff(base) ** 2)[None] + (np.clip(turn, -2.2, 2.2) * np.diff(xs)) ** 2)], 1)
u = gaussian_filter(u - u[:, [len(xs) // 2]], [6, 0])
A, B = (.36, .10), (.2, .55)
a, b = relief(BLOCKS, u, v, A), relief(SLABS, u, v, B)
# Smooth slabs take over beside the way up, first where they stand out.
share = smooth(3.0, 5.2, np.abs(u) + .8 * swell(u, v, 2.2, 21)) * smooth(-.5, .4, swell(u, v, 4.5, 31) + .3)
share = smooth(.3, .7, share + (b - a) * .9)
share *= smooth(2.2, 3.2, np.abs(u))
bump = a * (1 - share) + b * share
# Take out most of what is wide where she climbs, and add buttresses and gullies beside it.
def grid(f, size):
    step = 4 if size > .2 else 1
    out = gaussian_filter(f[::step, ::step], [size / (length / rows) / step, size / .016 / step], mode='nearest')
    if step == 1: return out
    j, i = np.meshgrid(np.arange(f.shape[0]) / step, np.arange(f.shape[1]) / step, indexing='ij')
    return map_coordinates(out, [j, i], order=1, mode='nearest')


# The deep clefts end in shade. Nothing needs them deeper than this.
bump = np.where(bump < -.30, -.30 - .22 * np.tanh((-.30 - bump) / .22), bump)
bump -= .55 * near * grid(bump, .55)
bump += large
# The edge itself is worn, and the top is flat enough to stand on.
over = smooth(front - .5, front + arc + .3, s)[:, None]
bump = bump * (1 - .72 * over) + .02 * over
point = place + way * bump[..., None]
# How open each place is, from what stands out around it at several sizes.
shade = np.ones_like(bump)
for size, k in ((.04, 9.), (.12, 4.), (.4, 1.5)): shade *= np.exp(-k * np.maximum(0, grid(bump, size) - bump))
shade = np.clip(shade, .12, 1)

# How far out the rock is for a body, which rests on what stands out around it and does not follow single ledges.
ROOM = .08
gx, gy = np.arange(-11, 11 + ROOM, ROOM), np.arange(LOW + .2, HIGH - ROUND, ROOM)
j, i = np.meshgrid((gy - LOW) / (length / rows), np.interp(gx, xs, np.arange(len(xs))), indexing='ij')
out = map_coordinates(point[..., 1], [j, i], order=1)
k = np.arange(-5, 6) * ROOM
weight = np.exp(-(k[:, None] ** 2 + k[None] ** 2) / .064)
room = .55 * gaussian_filter(out, .18 / ROOM) + .45 * grey_dilation(out, structure=-.35 * (1 - weight))

lowest, highest = bump.min(), bump.max()
with open(f'{OUT}/wall.bin', 'wb') as f:
    f.write(struct.pack('<iiff', len(xs), rows + 1, lowest, (highest - lowest) / 65535))
    for line in (xs, rim, base, s + LOW): f.write(line.astype('<f4').tobytes())
    f.write(struct.pack('<fff', front, ROUND, LOW))
    f.write(np.round((bump - lowest) / (highest - lowest) * 65535).astype('<u2').tobytes())
    # Meters across the rock, in millimeters.
    f.write(np.round(u * 1000).astype('<i2').tobytes())
    f.write(np.round(shade * 255).astype(np.uint8).tobytes())
    f.write(np.round(share * 255).astype(np.uint8).tobytes())
with open(f'{OUT}/wall.bin', 'ab') as f:
    f.write(struct.pack('<iifff', len(gx), len(gy), gx[0], gy[0], ROOM) + room.astype('<f4').tobytes())
print('WALL', len(xs), rows + 1, lowest, highest, 'step', length / rows)


def tuned(a, mean, hue):
    """Bring every scan to the same light and nearly the same gray, as if all of it broke off one mountain."""
    a = (a / 255) ** 2.2
    middle = a.reshape(-1, 3).mean(0)
    gray = a.mean(-1, keepdims=True)
    a = hue * a * (middle.mean() / middle) ** .8 + (1 - hue) * gray * np.array([1.02, 1.0, .97])
    # The light that the photographs caught on wide parts goes, the grain stays.
    wide = gaussian_filter(gray[..., 0], a.shape[0] / 7, mode='wrap')[..., None]
    a *= (gray.mean() / wide) ** .5
    return np.clip(a / a.mean() * mean, 0, 1) ** (1 / 2.2) * 255 + .5


for name, scan in (('blocks', BLOCKS), ('slabs', SLABS)):
    source, wide, deep, size, mean, hue = scan
    load = lambda kind: np.asarray(Image.open(f'{SOURCE}/{source}/{kind}.jpg').convert('RGB').resize((size, size), Image.LANCZOS)).astype(np.float32)
    Image.fromarray(tuned(load('Diffuse'), mean, hue).astype(np.uint8)).save(f'{OUT}/{name}.jpg', quality=86)
    # The mesh carries every form down to three centimeters. The picture adds the slopes of what is finer.
    n = load('nor_gl') / 127.5 - 1
    slope = -n[..., :2] / np.maximum(n[..., 2:], .25)
    fine = slope - np.stack([gaussian_filter(slope[..., k], .022 * size / wide, mode='wrap') for k in (0, 1)], -1)
    rough = load('Rough')[..., :1]
    detail = np.concatenate([np.clip(fine / 3 * 127.5 + 127.5, 0, 255), rough], -1)
    Image.fromarray((detail + .5).astype(np.uint8)).save(f'{OUT}/{name}-relief.jpg', quality=88, subsampling=0)
