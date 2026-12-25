"""Bevelled building blocks and a GLB writer, for boat.py and harbour.py. X points to the bow, Y up, units are meters."""
import io, json, struct
import numpy as np
from PIL import Image

TAU = 2 * np.pi


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def spin(axis, angle):
    """A rotation as a matrix for row vectors."""
    x, y, z = unit(axis)
    c, s = np.cos(angle), np.sin(angle)
    k = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return (np.eye(3) * c + s * k + (1 - c) * np.outer((x, y, z), (x, y, z))).T


class Model:
    """Triangles by material. Texture coordinates are meters over the size of the material's picture."""

    def __init__(self, tiles, seed=1):
        self.tiles, self.parts, self.rng = tiles, {}, np.random.default_rng(seed)

    def put(self, mat, p, n, uv, tri, tint=1):
        part = self.parts.setdefault(mat, [[], [], [], [], [], 0])
        p = np.asarray(p, float)
        c = np.broadcast_to(np.asarray(tint, float) if np.ndim(tint) else np.full(3, float(tint)), p.shape)
        for i, a in enumerate((p, n, uv, c)): part[i].append(np.asarray(a, float))
        part[4].append(np.asarray(tri, int).reshape(-1, 3) + part[5])
        part[5] += len(p)

    def box(self, mat, center, size, turn=None, bevel=.012, tint=1, shift=True, along=None):
        """A box with chamfered edges. The grain follows the longest side."""
        size = np.asarray(size, float)
        h = size / 2
        b = min(bevel, .45 * size.min())
        tile = self.tiles[mat]
        along = int(np.argmax(size)) if along is None else along
        off = self.rng.random(2) * 7 if shift else np.zeros(2)
        P, N, U, T, k = [], [], [], [], 0
        def face(points, normals):
            nonlocal k
            q, m = np.array(points), np.array(normals)
            main = int(np.argmax(np.abs(m.mean(0))))
            others = [a for a in range(3) if a != main]
            v = along if along in others else others[0]
            u = others[0] if others[1] == v else others[1]
            if np.dot(np.cross(q[1] - q[0], q[2] - q[0]), m.mean(0)) < 0: q, m = q[::-1], m[::-1]
            P.append(q); N.append(m); U.append(np.c_[q[:, u], q[:, v]] / tile + off)
            T.extend([(k, k + i, k + i + 1) for i in range(1, len(q) - 1)])
            k += len(q)
        e = np.eye(3)
        for a in range(3):
            o, w = (a + 1) % 3, (a + 2) % 3
            for s in (-1, 1):
                n = e[a] * s
                face([n * h[a] + e[o] * i * (h[o] - b) + e[w] * j * (h[w] - b) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [n] * 4)
            for s in (-1, 1):
                for t in (-1, 1):
                    n1, n2 = e[o] * s, e[w] * t
                    A = n1 * h[o] + n2 * (h[w] - b)
                    B = n1 * (h[o] - b) + n2 * h[w]
                    L = e[a] * (h[a] - b)
                    m1, m2 = unit(n1 * 1.4 + n2 * .6), unit(n1 * .6 + n2 * 1.4)
                    face([A - L, A + L, B + L, B - L], [m1, m1, m2, m2])
        for s in np.array(np.meshgrid((-1, 1), (-1, 1), (-1, 1))).T.reshape(-1, 3):
            face([s * (h - b * (1 - e[a])) for a in range(3)], [unit(s)] * 3)
        P, N = np.concatenate(P), np.concatenate(N)
        if turn is not None: P, N = P @ turn, N @ turn
        self.put(mat, P + center, N, np.concatenate(U), T, tint)

    def bar(self, mat, a, b, wide, high, bevel=.008, tint=1, up=(0, 1, 0)):
        """A squared timber from one point to another."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        x = unit(b - a)
        if abs(x @ up) > .95: up = (1, 0, 0)
        z = unit(np.cross(x, up))
        self.box(mat, (a + b) / 2, (np.linalg.norm(b - a), high, wide), np.array([x, np.cross(z, x), z]), bevel, tint)

    def grid(self, mat, points, uv, tint=1, wrap=False, flip=False):
        """A smooth surface over rows of points."""
        p = np.asarray(points, float)
        r, c = p.shape[:2]
        du = np.gradient(p, axis=1)
        if wrap: du[:, 0] = du[:, -1] = (p[:, 1] - p[:, -2]) / 2
        dv = np.gradient(p, axis=0)
        n = np.cross(dv, du)
        flat = np.linalg.norm(n, axis=-1) < 1e-9
        if flat.any(): n[flat] = np.broadcast_to(n[~flat].mean(0) if (~flat).any() else (0, 1, 0), n.shape)[flat]
        n = unit(n) * (-1 if flip else 1)
        i = (np.arange(r - 1)[:, None] * c + np.arange(c - 1)).ravel()
        t = np.stack([i, i + c, i + 1, i + 1, i + c, i + c + 1], 1)
        if flip: t = t[:, ::-1]
        if np.ndim(tint) == 3: tint = np.reshape(tint, (-1, 3))
        self.put(mat, p.reshape(-1, 3), n.reshape(-1, 3), np.reshape(uv, (-1, 2)), t.reshape(-1, 3), tint)

    def tube(self, mat, path, radius, sides=10, tint=1, caps=True, closed=False, smooth=True):
        """A round bar along a path. The radius can change from point to point."""
        path = np.asarray(path, float)
        n = len(path)
        r = np.broadcast_to(np.asarray(radius, float), n)
        way = unit(np.roll(path, -1, 0) - np.roll(path, 1, 0)) if closed else unit(np.gradient(path, axis=0))
        side = unit(np.cross(way[0], (0, 1, 0) if abs(way[0][1]) < .9 else (1, 0, 0)))
        a = np.linspace(0, TAU, sides + 1)
        rows, run, tile = [], 0, self.tiles[mat]
        U = []
        for i in list(range(n)) + ([0] if closed else []):
            side = unit(side - way[i] * (side @ way[i]))
            other = np.cross(way[i], side)
            if rows: run += np.linalg.norm(path[i] - path[i - 1])
            rows.append(path[i] + r[i] * (np.cos(a)[:, None] * side + np.sin(a)[:, None] * other))
            U.append(np.c_[a * r.max() / tile, np.full(sides + 1, run / tile)])
        self.grid(mat, rows, U, tint, wrap=True, flip=True)
        if not caps or closed: return
        for i, s in ((0, -1), (n - 1, 1)):
            ring = np.vstack([path[i], rows[i][:-1]])
            t = [(0, 1 + (k + 1) % sides, 1 + k) if s < 0 else (0, 1 + k, 1 + (k + 1) % sides) for k in range(sides)]
            v = ring - path[i]
            self.put(mat, ring, np.tile(way[i] * s, (len(ring), 1)), np.c_[v @ side, v @ np.cross(way[i], side)] / tile, t, tint)

    def ring(self, mat, center, axis, radius, thick, tint=1, around=28, sides=10):
        x = unit(np.cross(axis, (0, 1, 0) if abs(unit(axis)[1]) < .9 else (1, 0, 0)))
        y = np.cross(unit(axis), x)
        a = np.linspace(0, TAU, around, endpoint=False)[:, None]
        self.tube(mat, np.asarray(center) + radius * (np.cos(a) * x + np.sin(a) * y), thick, sides, tint, closed=True)

    def lathe(self, mat, center, profile, sides=24, tint=1, axis=(0, 1, 0)):
        """Turn a profile of (radius, height) around an axis. Corners stay sharp."""
        up = unit(axis)
        x = unit(np.cross(up, (0, 0, 1) if abs(up[2]) < .9 else (1, 0, 0)))
        y = np.cross(up, x)
        a = np.linspace(0, TAU, sides + 1)
        tile, run = self.tiles[mat], 0
        for (r0, h0), (r1, h1) in zip(profile, profile[1:]):
            length = np.hypot(r1 - r0, h1 - h0)
            if length < 1e-6: continue
            out = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y
            n = unit(out * (h1 - h0) - up * (r1 - r0))
            p = np.concatenate([center + out * r0 + up * h0, center + out * r1 + up * h1])
            wide = max(r0, r1)
            uv = np.concatenate([np.c_[a * wide / tile, np.full(sides + 1, run / tile)], np.c_[a * wide / tile, np.full(sides + 1, (run + length) / tile)]])
            i = np.arange(sides)
            t = np.stack([i, i + sides + 1, i + 1, i + 1, i + sides + 1, i + sides + 2], 1)
            q = p[t[0, :3]] if r0 > 1e-6 else p[t[0, 3:]]
            if np.cross(q[1] - q[0], q[2] - q[0]) @ n[0] < 0: t = t[:, ::-1]
            self.put(mat, p, np.concatenate([n, n]), uv, t.reshape(-1, 3), tint)
            run += length

    def add(self, other, mat, p, n, uv, tri, tint=1):
        self.put(mat, p, n, uv, tri, tint)

    def arrays(self):
        for mat, (p, n, uv, c, t, _) in self.parts.items():
            p, n, uv, c, t = map(np.concatenate, (p, n, uv, c, t))
            # Leave out collapsed triangles.
            area = np.linalg.norm(np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]]), axis=1)
            yield mat, p, n, uv, c, t[area > 1e-9]

    def shade(self, rays=40, reach=1.6, dark=.3, seed=4, blockers=None):
        """Darken vertices that see little of the open, by rays against the model itself."""
        import bpy
        from mathutils.bvhtree import BVHTree
        P, T, k = [], [], 0
        for mat, p, _, _, _, t in self.arrays():
            if blockers and mat not in blockers: continue
            P.append(p); T.append(t + k); k += len(p)
        P, T = np.concatenate(P), np.concatenate(T)
        tree = BVHTree.FromPolygons(P.tolist(), T.tolist())
        rng = np.random.default_rng(seed)
        ways = unit(rng.normal(size=(rays, 3)))
        for mat, part in self.parts.items():
            p, n, c = np.concatenate(part[0]), np.concatenate(part[1]), np.concatenate(part[3]).copy()
            keys, back = np.unique(np.round(np.c_[p, n * 4], 2), axis=0, return_inverse=True)
            light = np.empty(len(keys))
            for i, key in enumerate(keys):
                m = key[3:] / 4
                side = ways * np.where(ways @ m < 0, -1, 1)[:, None]
                start = key[:3] + unit(m) * .02
                hit = 0
                for w in side:
                    d = tree.ray_cast(start.tolist(), w.tolist(), reach)[3]
                    if d is not None: hit += 1 - d / reach
                light[i] = 1 - hit / rays
            c *= (dark + (1 - dark) * np.clip(light[back.ravel()] * 1.15, 0, 1))[:, None]
            part[3] = [c]


# Pictures

def photo(path, size=1024, gray=0., mean=None, contrast=1., tint=(1, 1, 1)):
    """A photograph with less of its own color and a chosen brightness. The mean is linear light."""
    im = np.asarray(Image.open(path).convert('RGB').resize((size, size), Image.LANCZOS), float) / 255
    lin = im ** 2.2
    y = lin @ (.2126, .7152, .0722)
    lin = lin * (1 - gray) + y[..., None] * gray
    if mean:
        lin = np.clip(lin / y.mean(), 0, None) ** contrast
        lin *= mean / (lin @ (.2126, .7152, .0722)).mean()
    lin = lin * np.asarray(tint)
    return Image.fromarray((np.clip(lin, 0, 1) ** (1 / 2.2) * 255 + .5).astype(np.uint8))


def plain(path, size=1024):
    return Image.open(path).convert('RGB').resize((size, size), Image.LANCZOS)


def relief(height, strength):
    """A normal map from an image of heights that repeats."""
    x = (np.roll(height, 1, 1) - np.roll(height, -1, 1)) * strength
    y = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = unit(np.dstack([x, y, np.ones_like(x)]))
    return Image.fromarray((n * 127.5 + 127.5).astype(np.uint8))


class Glb:
    def __init__(self):
        self.blob, self.d, self.known = bytearray(), {k: [] for k in ('bufferViews', 'accessors', 'images', 'textures', 'materials', 'meshes', 'nodes')}, {}

    def view(self, data):
        while len(self.blob) % 4: self.blob.append(0)
        self.d['bufferViews'].append({'buffer': 0, 'byteOffset': len(self.blob), 'byteLength': len(data)})
        self.blob.extend(data)
        return len(self.d['bufferViews']) - 1

    def texture(self, im, quality):
        b = io.BytesIO()
        im.save(b, 'PNG', optimize=True) if im.mode == 'RGBA' else im.save(b, 'JPEG', quality=quality, subsampling=0 if quality > 88 else 2, optimize=True)
        data = b.getvalue()
        if data not in self.known:
            self.known[data] = len(self.d['textures'])
            self.d['images'].append({'bufferView': self.view(data), 'mimeType': 'image/png' if im.mode == 'RGBA' else 'image/jpeg'})
            self.d['textures'].append({'source': len(self.d['images']) - 1, 'sampler': 0})
        return {'index': self.known[data]}

    def material(self, name, color=None, normal=None, arm=None, rough=1., metal=0., bump=1., factor=(1, 1, 1, 1), glow=None, blend=False, both=False):
        m = {'name': name, 'pbrMetallicRoughness': {'baseColorFactor': list(factor), 'roughnessFactor': rough, 'metallicFactor': metal}, 'doubleSided': both}
        if color is not None: m['pbrMetallicRoughness']['baseColorTexture'] = self.texture(color, 82)
        if normal is not None: m['normalTexture'] = self.texture(normal, 80) | {'scale': bump}
        if arm is not None:
            m['pbrMetallicRoughness']['metallicRoughnessTexture'] = t = self.texture(arm, 75)
            m['occlusionTexture'] = t
        if glow: m['emissiveFactor'] = list(glow)
        if blend: m['alphaMode'] = 'BLEND'
        self.d['materials'].append(m)
        return len(self.d['materials']) - 1

    def accessor(self, a, kind, bounds=False):
        a = np.asarray(a)
        whole = a.dtype.kind in 'iu'
        a = a.astype(('<u2' if a.max() < 65535 else '<u4') if whole else '<f4')
        d = {'bufferView': self.view(a.tobytes()), 'componentType': {2: 5123, 4: 5125}[a.itemsize] if whole else 5126, 'count': len(a), 'type': kind}
        if bounds: d |= {'min': a.min(0).tolist(), 'max': a.max(0).tolist()}
        self.d['accessors'].append(d)
        return len(self.d['accessors']) - 1

    def model(self, name, model, materials):
        """One node with a primitive for each material."""
        prims = []
        for mat, p, n, uv, c, t in model.arrays():
            used, t = np.unique(t, return_inverse=True)
            # Join corners that are the same, which the building blocks repeat.
            whole = np.c_[p[used], n[used], uv[used], c[used]].astype('f4')
            whole, back = np.unique(whole.round(4), axis=0, return_inverse=True)
            t = back.ravel()[t.reshape(-1, 3)]
            # Triangles that joining made flat.
            q = whole[t][:, :, :3]
            t = t[np.linalg.norm(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]), axis=1) > 0].reshape(-1)
            # A folded scan can leave a corner without a direction.
            whole[np.linalg.norm(whole[:, 3:6], axis=1) < .01, 3:6] = 0, 1, 0
            prims.append({'attributes': {'POSITION': self.accessor(whole[:, :3], 'VEC3', True), 'NORMAL': self.accessor(unit(whole[:, 3:6]), 'VEC3'),
                'TEXCOORD_0': self.accessor(whole[:, 6:8], 'VEC2'), 'COLOR_0': self.accessor(whole[:, 8:11].clip(0, 1), 'VEC3')},
                'indices': self.accessor(t, 'SCALAR'), 'material': materials[mat]})
            print(f'{name}: {mat} {len(t) // 3} triangles')
        self.d['meshes'].append({'name': name, 'primitives': prims})
        self.d['nodes'].append({'name': name, 'mesh': len(self.d['meshes']) - 1})

    def swatch(self, name, material):
        """A small square that only carries a material for shapes made in C#."""
        m = Model({0: 1})
        m.put(0, [(0, 0, 0), (.1, 0, 0), (.1, .1, 0), (0, .1, 0)], [(0, 0, 1)] * 4, [(0, 1), (1, 1), (1, 0), (0, 0)], [(0, 1, 2), (0, 2, 3)])
        self.model(name, m, {0: material})

    def save(self, path):
        while len(self.blob) % 4: self.blob.append(0)
        doc = json.dumps({'asset': {'version': '2.0', 'generator': 'shapes.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(self.d['nodes'])))}],
            'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}], 'buffers': [{'byteLength': len(self.blob)}],
            **{k: v for k, v in self.d.items() if v}}, separators=(',', ':')).encode()
        doc += b' ' * (-len(doc) % 4)
        with open(path, 'wb') as f:
            f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(doc) + len(self.blob)) + struct.pack('<I4s', len(doc), b'JSON') + doc
                + struct.pack('<I4s', len(self.blob), b'BIN\0') + self.blob)
        print(path, round((len(self.blob) + len(doc)) / 1e6, 1), 'MB')
