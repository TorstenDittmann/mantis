"""Shape the mountains around the ridge from measured elevations. Needs NumPy, SciPy, tifffile and imagecodecs.
  python3 summits.py n44w111.tif OUTPUT_FOLDER

The elevations are the Teton Range in the 1/3 arc-second dataset of the U.S. Geological Survey's 3D Elevation Program, which is
in the public domain. They are laid out on rings around the climber: X is east, Z is south. Everything below the clouds and
behind a nearer ridge is left out. Every point carries how much snow lies on it, how open it is and how high the ridge towards
the sunrise stands above it, so that the first light comes down from the summits.
"""
import struct, sys
import numpy as np, tifffile
from scipy.ndimage import gaussian_filter, map_coordinates

SOURCE, OUT = sys.argv[1:]
STEP, NORTH, WEST = 9.259259e-05, 44.0005555, -111.0005555
LEVEL = 2900.
CELL = 6.
TURNS, NEAR, GROW = 5400, 1100., 1.0022
sheet = tifffile.imread(SOURCE).astype(np.float32)


def patch(lat, lon, half, turn=0.):
    """Elevations over LEVEL on a square grid of CELL meters around a place, seen after a turn."""
    n = int(half / CELL)
    g = np.arange(-n, n + 1) * CELL
    x, z = np.meshgrid(g, g)
    c, s = np.cos(turn), np.sin(turn)
    east, south = x * c - z * s, x * s + z * c
    i = (NORTH - lat) / STEP + south / (111320 * STEP)
    j = (lon - WEST) / STEP + east / (111320 * np.cos(np.radians(lat)) * STEP)
    return map_coordinates(sheet, [i, j], order=3, mode='nearest').astype(np.float32) - LEVEL


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(n, size, seed):
    g = np.random.default_rng(seed).standard_normal((256, 256)).astype(np.float32)
    k = np.arange(n) * CELL / size
    j, i = np.meshgrid(k, k, indexing='ij')
    return map_coordinates(g, [j + .37 * i, i - .37 * j], order=3, mode='wrap')


HALF = 13500.
h = patch(43.720, -110.768, HALF)
n = h.shape[0]
g = (np.arange(n) - n // 2) * CELL
x, z = np.meshgrid(g, g)
away, angle = np.hypot(x, z), np.degrees(np.arctan2(x, -z)) % 360
# To the south the real land is low. There the northern half of the range stands again, farther off and lower, with a gap where
# the sun comes up.
other = patch(43.835, -110.792, HALF, np.radians(148)) - 380
turned = smooth(103, 118, angle) * (1 - smooth(296, 318, angle)) * smooth(3500, 6000, away)
h = np.where(turned > 0, h * (1 - turned) + other * turned, h)
other = patch(43.90, -110.79, HALF, np.radians(-75)) - 640
turned = smooth(52, 60, angle) * (1 - smooth(74, 80, angle)) * smooth(5000, 8000, away)
h = np.where(turned > 0, h * (1 - turned) + other * turned, h)
del other, turned, angle


def slope(a):
    gz, gx = np.gradient(a, CELL)
    return gx, gz


# The survey sees ten meters. Broken rock goes on below that: ribs that run down the steep faces.
gx, gz = slope(gaussian_filter(h, 2))
steep = np.hypot(gx, gz)
for size, tall, seed in ((90, 9, 1), (45, 5.5, 2), (24, 3.2, 3)):
    v = noise(n, size, seed)
    h += (1 - 2 * np.abs(v).clip(0, 1)) * tall * smooth(.55, 1.4, steep)
gx, gz = slope(h)
steep = np.hypot(gx, gz)
wide = gaussian_filter(h, 6) - h
snow = 1 - smooth(.72, 1.15, gaussian_filter(steep, .8) - np.clip(wide / 14, -.25, .5) + .10 * noise(n, 130, 7))
snow = np.maximum(snow, smooth(7, 15, wide) * (1 - smooth(1.5, 2.3, steep)))
snow *= smooth(-450, 150, h + 60 * noise(n, 300, 8))
open_ = np.ones_like(h)
for size, k in ((4, .035), (14, .012), (45, .004)):
    s = 4 if size > 8 else 1
    b = gaussian_filter(h[::s, ::s], size / s)
    if s > 1: b = map_coordinates(b, np.meshgrid(np.arange(n) / s, np.arange(n) / s, indexing='ij'), order=1, mode='nearest')
    open_ *= np.exp(-k * np.maximum(0, b - h))

# The height of the horizon towards the sunrise, as a slope: walk east and keep the steepest line of sight.
sun = np.radians(97)
dx, dz = np.sin(sun) , -np.cos(sun)
horizon = np.full_like(h, -1)
r = 24.
jj, ii = np.meshgrid(np.arange(n, dtype=np.float32), np.arange(n, dtype=np.float32), indexing='ij')
while r < 7000:
    a, b = int(round(dz * r / CELL)), int(round(dx * r / CELL))
    there = np.full_like(h, -500)
    there[max(0, -a):n - max(0, a), :n - b] = h[max(0, a):n - max(0, -a), b:]
    horizon = np.maximum(horizon, (there - h) / r)
    r *= 1.09
horizon = gaussian_filter(horizon, .8)

# Rings around the climber.
rings = int(np.log(13300 / NEAR) / np.log(GROW))
rr = NEAR * GROW ** np.arange(rings)
t = np.arange(TURNS) * 2 * np.pi / TURNS
at = lambda a: map_coordinates(a, [(-np.cos(t)[None] * rr[:, None]) / CELL + n // 2, np.sin(t)[None] * rr[:, None] / CELL + n // 2], order=1)
high = at(h) - rr[:, None] ** 2 / 1.274e7 * .87
high -= 500 * (1 - smooth(NEAR, NEAR * 1.5, rr))[:, None]
normal = [at(a) for a in slope(gaussian_filter(h, .7))]
sight = high / rr[:, None]
front = np.maximum.accumulate(sight, 0)
seen = (sight > front - .012) & (high > -90)
grow = seen.copy()
for a in (0, 1):
    for d in (-1, 1): grow |= np.roll(seen, d, a)
k = 1 / np.sqrt(1 + normal[0] ** 2 + normal[1] ** 2)
low, top = -140., float(high.max())
with open(f'{OUT}/summits.bin', 'wb') as f:
    f.write(struct.pack('<iifffff', TURNS, rings, NEAR, GROW, low, (top - low) / 65535, float(grow.sum())))
    # One bit says whether a point is there. The rest is only written for the points that are.
    f.write(np.packbits(grow, bitorder='little').tobytes())
    f.write(np.round(np.clip((high[grow] - low) / (top - low), 0, 1) * 65535).astype('<u2').tobytes())
    # Slopes, snow, openness and the horizon, only for the points that are left.
    pick = grow.ravel()
    for a in ((-normal[0] * k) * 127 + 128, (-normal[1] * k) * 127 + 128, at(snow) * 255, at(open_) * 255, np.clip(at(horizon) + .25, 0, 1) * 255):
        f.write(np.clip(np.round(a), 0, 255).astype(np.uint8).ravel()[pick].tobytes())
print('SUMMITS', TURNS, rings, grow.mean(), grow.sum(), top)
