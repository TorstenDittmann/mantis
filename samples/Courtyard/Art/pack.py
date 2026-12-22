"""Shared by wardrobe.py and scenery.py: textures reduced to what survives on screen, and a small GLB writer."""
import io, json, struct
import numpy as np
from PIL import Image

FLAT = (128, 128, 255)


def color(im, size, colors=192):
    """A small palette. Cutouts keep five bits per channel and spread their color under the transparent parts."""
    im = im.resize((size, size), Image.LANCZOS)
    if im.mode != 'RGBA':
        im = im.convert('RGB')
        # Pillow stores 16 or fewer colors in less than 8 bits, which the engine does not read.
        return im if im.getcolors(16) else im.quantize(colors, Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    a = np.asarray(im).astype(int)
    seen = a[..., 3] > 100
    a[~seen, :3] = a[seen, :3].mean(0) if seen.any() else 128
    a[..., :3] = a[..., :3] & 0xf8 | a[..., :3] >> 5
    a[..., 3] = np.where(a[..., 3] < 12, 0, np.where(a[..., 3] > 243, 255, a[..., 3] & 0xf0))
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


def bump(im, size, strength=1.0, step=6):
    """A normal map in coarse steps, with its third channel following from the other two."""
    v = np.asarray(im.convert('RGB').resize((size, size), Image.LANCZOS)).astype(float)[..., :2]
    v = np.clip(np.round(((v - 128) * strength) / step) * step, -124, 124)
    z = np.sqrt(np.clip(1 - (v ** 2).sum(-1) / 127 ** 2, .02, 1)) * 127
    return Image.fromarray(np.dstack([v + 128, np.round(z / step) * step + 128]).clip(0, 255).astype(np.uint8), 'RGB')


def surface(size, rough, occlusion=None, metal=None):
    """Occlusion, roughness and metalness in one image, each a number or a gray image."""
    def channel(x, default):
        x = default if x is None else x
        if not isinstance(x, Image.Image): return Image.new('L', (size, size), round(x * 255))
        return x.convert('L').resize((size, size), Image.LANCZOS).point([min(255, round(i / 8) * 8) for i in range(256)])
    return Image.merge('RGB', (channel(occlusion, 1), channel(rough, 1), channel(metal, 0)))


class Glb:
    def __init__(self):
        self.blob, self.views, self.accessors, self.images, self.textures = bytearray(), [], [], [], []
        self.materials, self.meshes, self.nodes, self.known = [], [], [], {}

    def add(self, data):
        while len(self.blob) % 4: self.blob.append(0)
        self.views.append({'buffer': 0, 'byteOffset': len(self.blob), 'byteLength': len(data)})
        self.blob.extend(data)
        return len(self.views) - 1

    def texture(self, im, name):
        b = io.BytesIO()
        im.save(b, 'PNG', optimize=True)
        data = b.getvalue()
        if data not in self.known:
            self.known[data] = len(self.textures)
            self.images.append({'bufferView': self.add(data), 'mimeType': 'image/png', 'name': name})
            self.textures.append({'source': len(self.images) - 1, 'sampler': 0})
        return {'index': self.known[data]}

    def material(self, name, base, normal, packed, alpha='OPAQUE', both=False, metal=0.0):
        packed = self.texture(packed, name + '-surface')
        m = {'name': name, 'alphaMode': alpha, 'doubleSided': both, 'occlusionTexture': packed,
             'pbrMetallicRoughness': {'baseColorTexture': self.texture(base, name), 'metallicRoughnessTexture': packed, 'metallicFactor': metal}}
        if alpha == 'MASK': m['alphaCutoff'] = .45
        if normal: m['normalTexture'] = self.texture(normal, name + '-normal')
        self.materials.append(m)
        return len(self.materials) - 1

    def accessor(self, a, kind, bounds=False):
        a = np.asarray(a)
        whole = a.dtype.kind in 'iu'
        a = a.astype(('<u2' if a.max() < 65535 else '<u4') if whole else '<f4')
        d = {'bufferView': self.add(a.tobytes()), 'componentType': {2: 5123, 4: 5125}[a.itemsize] if whole else 5126, 'count': len(a), 'type': kind}
        if bounds: d |= {'min': a.min(0).tolist(), 'max': a.max(0).tolist()}
        self.accessors.append(d)
        return len(self.accessors) - 1

    def mesh(self, name, parts, at=(0, 0, 0)):
        """Parts are (positions, normals, uv, triangles, material)."""
        prims = [{'attributes': {'POSITION': self.accessor(p, 'VEC3', True), 'NORMAL': self.accessor(n, 'VEC3'), 'TEXCOORD_0': self.accessor(uv, 'VEC2')},
                  'indices': self.accessor(np.asarray(t).reshape(-1), 'SCALAR'), 'material': m} for p, n, uv, t, m in parts]
        self.meshes.append({'name': name, 'primitives': prims})
        self.nodes.append({'name': name, 'mesh': len(self.meshes) - 1, 'translation': list(at)})

    def swatch(self, name, material):
        """A small square that only carries a material."""
        self.mesh(name, [([(0, 0, 0), (.1, 0, 0), (0, .1, 0), (.1, .1, 0)], [(0., 0, 1)] * 4, [(0., 1), (1, 1), (0, 0), (1, 0)],
            np.array([(0, 1, 2), (2, 1, 3)]), material)], (len(self.nodes) * .12, 0, 0))

    def save(self, path):
        while len(self.blob) % 4: self.blob.append(0)
        doc = json.dumps({'asset': {'version': '2.0', 'generator': 'pack.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(self.nodes)))}],
            'nodes': self.nodes, 'meshes': self.meshes, 'materials': self.materials, 'textures': self.textures, 'images': self.images,
            'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}],
            'accessors': self.accessors, 'bufferViews': self.views, 'buffers': [{'byteLength': len(self.blob)}]}).encode()
        doc += b' ' * (-len(doc) % 4)
        with open(path, 'wb') as f:
            f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(doc) + len(self.blob)))
            f.write(struct.pack('<I4s', len(doc), b'JSON') + doc + struct.pack('<I4s', len(self.blob), b'BIN\0') + self.blob)
        print(path, round((len(self.blob) + len(doc)) / 1e6, 1), 'MB')
