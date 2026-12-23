"""Pack the rocks that rocks.py reduced with their pictures, and write the pictures of the ground. Needs Pillow and NumPy.
  python3 mountain.py SOURCES SHAPES OUTPUT_FOLDER
"""
import glob, io, json, os, struct, sys
import numpy as np
from PIL import Image, ImageFilter

SOURCES, SHAPES, OUT = sys.argv[1:]


class Glb:
    def __init__(self):
        self.blob, self.views, self.accessors, self.images, self.textures = bytearray(), [], [], [], []
        self.materials, self.meshes, self.nodes, self.known = [], [], [], {}

    def add(self, data):
        while len(self.blob) % 4: self.blob.append(0)
        self.views.append({'buffer': 0, 'byteOffset': len(self.blob), 'byteLength': len(data)})
        self.blob.extend(data)
        return len(self.views) - 1

    def texture(self, im, name, quality=88):
        b = io.BytesIO()
        if im.mode == 'RGBA': im.save(b, 'PNG', optimize=True)
        else: im.save(b, 'JPEG', quality=quality, subsampling=0)
        data = b.getvalue()
        if data not in self.known:
            self.known[data] = len(self.textures)
            self.images.append({'bufferView': self.add(data), 'mimeType': 'image/png' if im.mode == 'RGBA' else 'image/jpeg', 'name': name})
            self.textures.append({'source': len(self.images) - 1, 'sampler': 0})
        return {'index': self.known[data]}

    def material(self, name, base, normal=None, packed=None, cut=False):
        pbr = {'baseColorTexture': self.texture(base, name), 'metallicFactor': 0, 'roughnessFactor': 1 if packed else .8}
        m = {'name': name, 'alphaMode': 'MASK' if cut else 'OPAQUE', 'doubleSided': cut, 'pbrMetallicRoughness': pbr}
        if cut: m['alphaCutoff'] = .4
        if packed:
            m['occlusionTexture'] = pbr['metallicRoughnessTexture'] = self.texture(packed, name + '-surface')
        if normal: m['normalTexture'] = self.texture(normal, name + '-normal', 92)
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

    def mesh(self, name, parts):
        """Parts are (positions, normals, uv, triangles, openness, material). Openness travels in the vertex color."""
        prims = []
        for p, n, uv, t, light, m in parts:
            made = {'POSITION': self.accessor(p, 'VEC3', True), 'NORMAL': self.accessor(n, 'VEC3'), 'TEXCOORD_0': self.accessor(uv, 'VEC2')}
            if light is not None: made['COLOR_0'] = self.accessor(np.repeat(np.clip(light, .1, 1)[:, None], 3, 1), 'VEC3')
            prims.append({'attributes': made, 'indices': self.accessor(np.asarray(t).reshape(-1), 'SCALAR'), 'material': m})
        self.meshes.append({'name': name, 'primitives': prims})
        self.nodes.append({'name': name, 'mesh': len(self.meshes) - 1})

    def save(self, path):
        while len(self.blob) % 4: self.blob.append(0)
        doc = json.dumps({'asset': {'version': '2.0', 'generator': 'mountain.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(self.nodes)))}],
            'nodes': self.nodes, 'meshes': self.meshes, 'materials': self.materials, 'textures': self.textures, 'images': self.images,
            'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}],
            'accessors': self.accessors, 'bufferViews': self.views, 'buffers': [{'byteLength': len(self.blob)}]}).encode()
        doc += b' ' * (-len(doc) % 4)
        with open(path, 'wb') as f:
            f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(doc) + len(self.blob)))
            f.write(struct.pack('<I4s', len(doc), b'JSON') + doc + struct.pack('<I4s', len(self.blob), b'BIN\0') + self.blob)
        print(path, round((len(self.blob) + len(doc)) / 1e6, 1), 'MB', len(self.images), 'images')


def of(model, kind, size):
    best = sorted(glob.glob(f'{SOURCES}/{model}/**/*{kind}*', recursive=True))[-1]
    return Image.open(best).convert('RGB').resize((size, size), Image.LANCZOS)


def tuned(im, mean, hue, contrast=1.0):
    """Bring every scan to the same light and nearly the same gray, as if all of it broke off one mountain."""
    a = (np.asarray(im).astype(float) / 255) ** 2.2
    middle = a.reshape(-1, 3).mean(0)
    gray = a.mean(-1, keepdims=True)
    cool = np.array([1.02, 1.0, .97])
    a = hue * a * (middle.mean() / middle) ** .7 + (1 - hue) * gray * cool
    a = a / a.mean() * mean
    a = mean * (np.maximum(a, 1e-4) / mean) ** contrast
    return Image.fromarray((np.clip(a, 0, 1) ** (1 / 2.2) * 255 + .5).astype(np.uint8))


# rock: model, size of its color, normal and surface pictures, mean light, share of its own hue
ROCKS = {'wall': ('mountainside4', 'mountainside', 4096, 2048, 1024, .17, .55), 
         'boulder': ('namaqualand_boulder_02', None, 2048, 2048, 1024, .18, .4), 'stone': ('boulder_01', None, 1024, 1024, 512, .19, .5)}
# The cliff has a file of its own, because the engine decodes at most 128 MiB of pictures for one file.
files = {'cliff': Glb(), 'rocks': Glb()}
for name, (model, packed, color, normal, surface, mean, hue) in ROCKS.items():
    z = np.load(f'{SHAPES}/{name}.npz')
    g = files['cliff' if name == 'wall' else 'rocks']
    m = g.material(name, tuned(of(model, 'diff', color), mean, hue), of(model, 'nor_gl', normal), of(packed or model, 'arm', surface))
    for level in sorted({k.split('/')[0] for k in z.files}):
        g.mesh(f'{name}-{level}', [(*(z[f'{level}/{k}'] for k in ('p', 'n', 'uv', 't')), None, m)])
for name, g in files.items(): g.save(f'{OUT}/{name}.glb')

# picture of the ground: source, mean light, share of its own hue, contrast
GROUND = {'scree': ('rocks_ground_02', .17, .5, 1), 'stones': ('gray_rocks', .19, .4, 1.05), 'bedrock': ('rocks_ground_05', .20, .5, .9), 'snow': ('snow_02', .74, .1, .8)}
for name, (source, mean, hue, contrast) in GROUND.items():
    a = tuned(Image.open(glob.glob(f'{SOURCES}/{source}/Diffuse.*')[0]).convert('RGB').resize((1024, 1024), Image.LANCZOS), mean, hue, contrast)
    a.save(f'{OUT}/{name}.jpg', quality=86)
    h = np.asarray(Image.open(glob.glob(f'{SOURCES}/{source}/Displacement.*')[0])).astype(float)
    h = h if h.ndim == 2 else h[..., 0]
    low, high = np.percentile(h, (1, 99))
    h = Image.fromarray((np.clip((h - low) / (high - low), 0, 1) * 255).astype(np.uint8)).resize((512, 512), Image.LANCZOS)
    h.convert('RGB').save(f'{OUT}/{name}-height.jpg', quality=88)
