"""Tools to sculpt and paint skin out of numbers: soft noise, cells, folds along lines on a surface, and pictures whose texels know their place in space.

sculpt.py and arms.py use them inside Blender. Units are metres, Z up, and the man faces -Y.
"""
import bpy, os, time
import numpy as np
from concurrent.futures import ThreadPoolExecutor
from mathutils import Vector
from mathutils.bvhtree import BVHTree

pool = ThreadPoolExecutor(4)
start = time.time()


def say(*a): print(f'SCULPT {time.time() - start:5.1f}', *a, flush=True)


# ---- Numbers from places

def spread(f, *arrays):
    """Run f over parts of the arrays side by side."""
    n = len(arrays[0]); cuts = np.linspace(0, n, max(1, n // 300000) + 1).astype(int)
    out = list(pool.map(lambda k: f(*[a[cuts[k]:cuts[k + 1]] for a in arrays]), range(len(cuts) - 1)))
    return np.concatenate(out)


def scatter(i, j, k, seed):
    h = (i * 73856093 ^ j * 19349663 ^ k * 83492791 ^ seed * 2654435761).astype(np.uint32)
    h ^= h >> 15; h *= np.uint32(2246822519); h ^= h >> 13; h *= np.uint32(3266489917); h ^= h >> 16
    return h


def noise(p, size, seed=0, stretch=None):
    """Smooth numbers from -1 to 1 whose bumps are about size metres wide."""
    def part(q):
        q = q / size if stretch is None else q * (np.asarray(stretch, np.float32) / size)
        c = np.floor(q); f = q - c; f = f * f * f * (f * (f * 6 - 15) + 10); i, j, k = c.astype(np.int64).T
        r = lambda a, b, d: scatter(i + a, j + b, k + d, seed).astype(np.float32) / 2147483648.0 - 1
        x, y, z = f.T.astype(np.float32); m = lambda a, b, t: a + (b - a) * t
        return m(m(m(r(0, 0, 0), r(1, 0, 0), x), m(r(0, 1, 0), r(1, 1, 0), x), y), m(m(r(0, 0, 1), r(1, 0, 1), x), m(r(0, 1, 1), r(1, 1, 1), x), y), z)
    return spread(part, p)


def layers(p, size, count=4, seed=0): return sum(noise(p, size / 2 ** k, seed + k * 7) * .5 ** k for k in range(count)) / sum(.5 ** k for k in range(count))


def cells(p, size, seed=0):
    """Distance to the closest and the second closest of many loose points, in sizes, and a number for the closest."""
    def part(q):
        q = q / size; c = np.floor(q); f = (q - c).astype(np.float32); i, j, k = c.astype(np.int64).T
        a = np.full(len(q), 9, np.float32); b = a.copy(); who = np.zeros(len(q), np.float32)
        for x in (-1, 0, 1):
            for y in (-1, 0, 1):
                for z in (-1, 0, 1):
                    h = scatter(i + x, j + y, k + z, seed); u = (h & 1023).astype(np.float32) / 1023; v = (h >> 10 & 1023).astype(np.float32) / 1023; w = (h >> 20 & 1023).astype(np.float32) / 1023
                    d = (x + u - f[:, 0]) ** 2 + (y + v - f[:, 1]) ** 2 + (z + w - f[:, 2]) ** 2
                    near = d < a; b = np.where(near, a, np.minimum(b, d)); a = np.where(near, d, a); who = np.where(near, (u * 7.3 + v * 3.1 + w) % 1, who)
        return np.stack([np.sqrt(a), np.sqrt(b), who], 1)
    return spread(part, p)


def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def blob(p, at, size, sharp=1.0):
    """1 at a place on the face, falling to 0 around it. Size may differ along x, y and z."""
    d = (p - np.asarray(at, np.float32)) / np.asarray(size, np.float32); return np.exp(-(d * d).sum(1) * sharp)


# ---- Lines on a surface

class Ground:
    """The surface that lines lie on. On a face, skin hangs over the deep folds from outside."""
    tree, hangs = None, False


def onto(x, z):
    hit = Ground.tree.ray_cast(Vector((x, -.4, z)), Vector((0, 1, 0)), .5)[0]
    return hit if hit is not None else Vector((x, -.10, z))


def side(x, y, z):
    """A point on the side of the head, from a point near it."""
    return Ground.tree.find_nearest(Vector((x, y, z)))[0]


def line(points, step=.0005):
    """A soft curve through points on the face. Points are (x, z) from the front, or (x, y, z) near the surface."""
    q = [onto(*p) if len(p) == 2 else side(*p) for p in points]; out = []
    for i in range(len(q) - 1):
        a, b, c, d = q[max(0, i - 1)], q[i], q[i + 1], q[min(len(q) - 1, i + 2)]; n = max(2, int((c - b).length / step))
        for k in range(n):
            t = k / n; v = ((b * 2) + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) / 2
            out.append(Ground.tree.find_nearest(v)[0])
    return np.array([tuple(v) for v in out + [q[-1]]], np.float32)


def fold(p, curve, wide, deep, lip=.35, ends=(.25, .35), rough=.25, seed=1):
    """A groove along a curve, with skin pushed up beside it. It is deepest inside and runs out at both ends."""
    reach = wide * 5; low, high = curve.min(0) - reach, curve.max(0) + reach; on = np.nonzero(((p > low) & (p < high)).all(1))[0]; out = np.zeros(len(p), np.float32)
    if len(on) == 0: return out
    def part(q):
        best = np.full(len(q), 9, np.float32); at = np.zeros(len(q), np.float32)
        for k in range(0, len(curve), 24):
            d = ((q[:, None] - curve[None, k:k + 24]) ** 2).sum(2); j = d.argmin(1); m = d[np.arange(len(q)), j]; near = m < best; best = np.where(near, m, best); at = np.where(near, k + j, at)
        return np.stack([np.sqrt(best), at / max(1, len(curve) - 1)], 1)
    q = p[on]; loose = q + np.stack([noise(q, .0032, seed + 3), 0 * q[:, 0], noise(q, .0032, seed + 4)], 1) * (.00028 + .10 * wide); r = part(loose) if len(q) < 60000 else np.concatenate(list(pool.map(part, np.array_split(loose, 8))))
    # Skin hangs over a fold from outside, and lies flat within.
    d, t = r[:, 0], r[:, 1]; outer = ease(-.6, .6, (np.abs(q[:, 0]) - np.abs(curve[np.clip((t * (len(curve) - 1)).astype(int), 0, len(curve) - 1), 0])) / wide) if Ground.hangs and wide > .0012 and abs(curve[:, 0].mean()) > .01 else .5; live = ease(0, ends[0], t) * ease(1, 1 - ends[1], t) * (1 + rough * noise(q, wide * 7, seed)); w = wide * (.55 + .45 * live)
    out[on] = deep * live * (-np.exp(-(np.abs(d) / w) ** 1.5) + lip * outer * 1.1 * np.exp(-((d - 2.2 * w) / (1.7 * w)) ** 2)); return out


def both(points, wobble=0.0, seed=0):
    """The same line on both sides, never quite the same."""
    r = np.random.default_rng(seed); out = []
    for s in (1, -1): out.append([(p[0] * s, *(np.array(p[1:]) + r.normal(0, wobble, len(p) - 1))) for p in points])
    return out


def mix(c, to, k): return c + (np.asarray(to, np.float32) - c) * np.clip(k, 0, 1)[:, None]


# ---- Pictures

def spill(img, on, times):
    """Carry colours over the edge of each island, so that no seam shows."""
    img, on = img.copy(), on.copy()
    for _ in range(times):
        total = np.zeros_like(img); count = np.zeros(on.shape, np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            m = np.roll(on, (dy, dx), (0, 1)); q = np.roll(img, (dy, dx), (0, 1)); total += q * (m[..., None] if img.ndim == 3 else m); count += m
        new = ~on & (count > 0); img[new] = total[new] / (count[new][:, None] if img.ndim == 3 else count[new]); on |= new
    return img


class Sheet:
    """A rectangle of an unwrapping. place, facing and full say for each texel where it lies, which way it looks, and whether anything is there."""

    def __init__(self, o, x0, x1, y0, y1, WIDTH, HEIGHT):
        self.size = HEIGHT, WIDTH; X0, X1, Y0, Y1, skin = x0, x1, y0, y1, o
        mesh = skin.data; mesh.calc_loop_triangles(); world = np.array([tuple(skin.matrix_world @ v.co) for v in mesh.vertices], np.float32)
        uv = np.empty(len(mesh.loops) * 2, np.float32); mesh.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2); uv = np.stack([(uv[:, 0] - X0) / (X1 - X0) * WIDTH, ((1 - uv[:, 1]) - Y0) / (Y1 - Y0) * HEIGHT], 1)
        tri = np.empty(len(mesh.loop_triangles) * 3, np.int32); mesh.loop_triangles.foreach_get('loops', tri); tri = tri.reshape(-1, 3); vert = np.empty(len(mesh.loops), np.int32); mesh.loops.foreach_get('vertex_index', vert)
        normal = np.array([tuple(v.normal) for v in mesh.vertices], np.float32)
        place = np.zeros((HEIGHT, WIDTH, 3), np.float32); facing = np.zeros_like(place); full = np.zeros((HEIGHT, WIDTH), bool)
        for t in tri:
            a, b, c = uv[t]; x0, y0 = np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1; x1, y1 = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1
            if x1 <= 0 or y1 <= 0 or x0 >= WIDTH or y0 >= HEIGHT: continue
            x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, WIDTH), min(y1, HEIGHT); gx, gy = np.meshgrid(np.arange(x0, x1) + .5, np.arange(y0, y1) + .5); area = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
            if abs(area) < 1e-9: continue
            v = ((gx - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (gy - a[1])) / area; w = ((b[0] - a[0]) * (gy - a[1]) - (gx - a[0]) * (b[1] - a[1])) / area; u = 1 - v - w; on = (u >= -.02) & (v >= -.02) & (w >= -.02)
            if not on.any(): continue
            k = vert[t]; place[y0:y1, x0:x1][on] = (u[..., None] * world[k[0]] + v[..., None] * world[k[1]] + w[..., None] * world[k[2]])[on]; facing[y0:y1, x0:x1][on] = (u[..., None] * normal[k[0]] + v[..., None] * normal[k[1]] + w[..., None] * normal[k[2]])[on]; full[y0:y1, x0:x1][on] = True
        self.place, self.facing, self.full = place, facing, full

    def slopes(self, height):
        """How steeply the relief climbs along u and along v, for the height of each texel that is on."""
        high = np.zeros(self.size, np.float32); high[self.full] = height; high = spill(high, self.full, 3); where = spill(self.place, self.full, 3); slope = []
        for axis in (1, 0):
            d = np.linalg.norm(np.roll(where, -1, axis) - np.roll(where, 1, axis), axis=2); s = (np.roll(high, -1, axis) - np.roll(high, 1, axis)) / np.maximum(d, 2e-5); s[(d > .004) | (d < 2e-5)] = 0; slope.append(np.clip(s, -1.4, 1.4))
        return slope

    def spread(self, values, back):
        img = np.empty((*self.size, 3), np.float32); img[:] = back; img[self.full] = values if values.ndim == 2 else values[:, None]
        return spill(img, self.full, 8)

    def store(self, path, img, quality):
        out = bpy.data.images.new('out', self.size[1], self.size[0]); out.colorspace_settings.name = 'Non-Color'; rgba = np.ones((*self.size, 4), np.float32); rgba[..., :3] = np.clip(img, 0, 1)[::-1]
        out.pixels.foreach_set(rgba.ravel()); out.filepath_raw = path; out.file_format = 'JPEG'; out.save(quality=quality); say(os.path.basename(path), os.path.getsize(path) // 1024, 'KB')

    def colour(self, path, linear, back, quality=92):
        img = self.spread(np.clip(linear, 0, 1), back); self.store(path, np.where(img <= .0031308, img * 12.92, 1.055 * np.maximum(img, 1e-9) ** (1 / 2.4) - .055), quality)

    def relief(self, path, height, rough, quality=95):
        a, b = self.slopes(height); self.store(path, np.stack([.5 + a / 3, .5 + b / 3, self.spread(rough, .35)[..., 0]], 2), quality)
