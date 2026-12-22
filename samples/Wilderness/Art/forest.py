"""Pack the scanned plants, stones and ground of the Wilderness. Needs Pillow and NumPy.
  python3 forest.py fetch SOURCES                     download the CC0 sources from Poly Haven
  python3 forest.py pack SOURCES SHAPES OUTPUT.glb    the plants that shapes.py reduced, with their textures
"""
import concurrent.futures, glob, io, json, os, struct, sys, urllib.request
import numpy as np
from PIL import Image, ImageFilter

MODELS = ('fir_tree_01', 'fir_sapling_medium', 'fern_02', 'dead_tree_trunk', 'tree_stump_01', 'rock_moss_set_01')

# material of the .blend file: texture set, its resolution there, size of color, normal and surface maps here, cutout
FINISHES = {
    'fern_02': ('fern_02', '', '1k', (512, 0, 0), True),
    'dead_tree_trunk': ('dead_tree_trunk', '', '1k', (1024, 1024, 256), False),
    'tree_stump_01': ('tree_stump_01', '', '1k', (1024, 1024, 256), False),
    'rock_moss_set_01': ('rock_moss_set_01', '', '1k', (1024, 1024, 256), False),
}
# All firs share one picture, so a tree is one draw. Material: texture set, part of it to keep, place in the shared picture,
# both as left, top, right and bottom
FIR = 2048
FIRS = {
    'twig': ('twig_', (.18, .03, .97, .84), (0, 0, 1024, 1024)),
    'trunk_a': ('trunk_a_', (0, 0, 1, 1), (1024, 0, 2048, 1024)),
    'trunk_b': ('trunk_b_', (0, 0, 1, 1), (0, 1024, 1024, 2048)),
    'trunk_c': ('trunk_c_', (0, 0, 1, 1), (1024, 1536, 2048, 2048)),
    'bark': ('bark_', (0, 0, 1, 1), (1024, 1024, 2048, 1536)),
}
# name in the game: photographed ground, size, mean brightness, share of its own hue, contrast
GROUND = {
    'needles': ('forrest_ground_03', 1024, .30, 1, 1.25),
    'moss': ('forrest_ground_01', 1024, .30, 1, 1.15),
    'rock': ('mossy_rock', 1024, .40, .75, 1),
    'gravel': ('rocky_trail', 1024, .36, .8, 1.1),
}


def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'asset-fetch/1.0'}), timeout=600).read()


def fetch(folder):
    jobs = {}
    def add(path, url):
        assert '..' not in path and not path.startswith('/')
        if not os.path.exists(f'{folder}/{path}'): jobs[path] = url
    for model in MODELS:
        files = json.loads(get(f'https://api.polyhaven.com/files/{model}'))
        blend = files['blend']['1k']['blend']
        add(f'{model}/{model}.blend', blend['url'])
        for path, f in blend['include'].items(): add(f'{model}/{path}', f['url'])
        # Textures again as plain images. Cutouts come without loss.
        sets = [*FINISHES.values(), *(('fir_tree_01', part, '2k', None, part == 'twig_') for part, *_ in FIRS.values())]
        for source, part, size, _, cut in sets:
            if source != model: continue
            for key, maps in files.items():
                low = key.lower()
                if not isinstance(maps, dict) or size not in maps or part and not low.startswith(part): continue
                kind = next((k for k in ('nor_gl', 'arm', 'rough', 'alpha', 'diff') if k in low[len(part):]), None)
                if not kind: continue
                form = 'png' if cut or kind == 'alpha' else 'jpg'
                if form in maps[size]: add(f'maps/{model}_{part}{kind}.{form}', maps[size][form]['url'])
    for photo, *_ in GROUND.values():
        files = json.loads(get(f'https://api.polyhaven.com/files/{photo}'))
        for key, kind in (('Diffuse', 'diff'), ('Displacement', 'disp')): add(f'maps/{photo}_{kind}.jpg', files[key]['1k']['jpg']['url'])
    def one(job):
        path = f'{folder}/{job[0]}'
        os.makedirs(os.path.dirname(path), exist_ok=True)
        data = get(job[1])
        with open(path, 'wb') as f: f.write(data)
    with concurrent.futures.ThreadPoolExecutor(8) as pool: list(pool.map(one, jobs.items()))
    print('fetched', len(jobs), 'files')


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
        doc = json.dumps({'asset': {'version': '2.0', 'generator': 'forest.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(self.nodes)))}],
            'nodes': self.nodes, 'meshes': self.meshes, 'materials': self.materials, 'textures': self.textures, 'images': self.images,
            'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}],
            'accessors': self.accessors, 'bufferViews': self.views, 'buffers': [{'byteLength': len(self.blob)}]}).encode()
        doc += b' ' * (-len(doc) % 4)
        with open(path, 'wb') as f:
            f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(doc) + len(self.blob)))
            f.write(struct.pack('<I4s', len(doc), b'JSON') + doc + struct.pack('<I4s', len(self.blob), b'BIN\0') + self.blob)
        print(path, round((len(self.blob) + len(doc)) / 1e6, 1), 'MB', len(self.images), 'images')


def finish(g, folder, name):
    model, part, _, (color, normal, surface), cut = FINISHES[name]
    def image(kind, mode='RGB'):
        path = next((p for p in (f'{folder}/maps/{model}_{part}{kind}.{e}' for e in ('png', 'jpg')) if os.path.exists(p)), None)
        return Image.open(path).convert(mode) if path else None
    base = image('diff').resize((color, color), Image.LANCZOS)
    if cut:
        alpha = image('alpha', 'L').resize((color, color), Image.LANCZOS)
        a = np.asarray(base).astype(int).copy()
        seen = np.asarray(alpha) > 100
        # Smaller levels mix in the color behind the cutout, so spread the needles' own.
        a[~seen] = a[seen].mean(0)
        a = a & 0xf8 | a >> 5
        base = Image.fromarray(np.dstack([a, np.asarray(alpha) & 0xf0 | np.asarray(alpha) >> 4]).astype(np.uint8), 'RGBA')
        return g.material(name, base, cut=True)
    rough, arm = image('rough', 'L'), image('arm')
    if arm: ao, rough = arm.split()[0], arm.split()[1]
    else: ao = Image.new('L', rough.size, 255)
    ao, rough = (x.resize((surface, surface), Image.LANCZOS) for x in (ao, rough))
    return g.material(name, base, image('nor_gl').resize((normal, normal), Image.LANCZOS), Image.merge('RGB', (ao, rough, Image.new('L', rough.size, 0))))


def fir_part(material):
    return next((k for k in FIRS if k in material), 'twig' if 'twigs' in material else 'bark')


def fir(g, folder):
    """The needles, trunks and bark of all firs in one picture."""
    def sheet(kind, size, empty):
        whole = Image.new('L' if kind == 'alpha' else 'RGB', (size, size), empty)
        for key, (part, keep, place) in FIRS.items():
            path = next((p for p in (f'{folder}/maps/fir_tree_01_{part}{kind}.{e}' for e in ('png', 'jpg')) if os.path.exists(p)), None)
            if not path or key == 'twig' and kind in ('nor_gl', 'arm') or key != 'twig' and kind == 'alpha': continue
            im = Image.open(path).convert(whole.mode)
            im = im.crop([round(v * im.width) for v in keep])
            left, top, right, bottom = (v * size // FIR for v in place)
            whole.paste(im.resize((right - left, bottom - top), Image.LANCZOS), (left, top))
        return whole
    base, alpha = np.asarray(sheet('diff', FIR, 0)).astype(int).copy(), np.asarray(sheet('alpha', FIR, 255)).astype(int)
    left, top, right, bottom = FIRS['twig'][2]
    needles, cover = base[top:bottom, left:right], alpha[top:bottom, left:right]
    # Smaller levels mix in the color behind the cutout, so spread the needles' own.
    needles[cover <= 100] = needles[cover > 100].mean(0)
    base = base & 0xf8 | base >> 5
    alpha = alpha & 0xf0 | alpha >> 4
    return g.material('fir', Image.fromarray(np.dstack([base, alpha]).astype(np.uint8), 'RGBA'), sheet('nor_gl', 1024, (128, 128, 255)),
        sheet('arm', 512, (255, 205, 0)).point([*range(256), *range(256), *[0] * 256]), cut=True)


def inside(uv, t, p, n, light, key):
    """Move texture coordinates into the shared picture. Every triangle gets the repeat that it lies in."""
    q = uv[t]
    q = np.clip(q - np.floor(q.mean(1, keepdims=True)), 0, 1)
    _, keep, place = FIRS[key]
    low, high = np.array(keep[:2]), np.array(keep[2:])
    q = np.clip((q - low) / (high - low), .004, .996)
    q = (np.array(place[:2]) + q * (np.array(place[2:]) - np.array(place[:2]))) / FIR
    flat = t.reshape(-1)
    whole = np.c_[p[flat], n[flat], q.reshape(-1, 2), light[flat]]
    _, first, back = np.unique(np.round(whole * 4096).astype(np.int64), axis=0, return_index=True, return_inverse=True)
    whole = whole[first]
    return whole[:, :3], whole[:, 3:6], whole[:, 6:8], back.reshape(-1, 3), whole[:, 8]


def ground(folder, photo, size, mean, hue, contrast):
    """An evenly bright photo with the height of its detail in alpha, so that it can repeat and blend by height."""
    a = np.asarray(Image.open(f'{folder}/maps/{photo}_diff.jpg').convert('RGB').resize((size, size), Image.LANCZOS)).astype(float) / 255
    h = np.asarray(Image.open(f'{folder}/maps/{photo}_disp.jpg').convert('L').resize((size, size), Image.LANCZOS)).astype(float)
    gray = a.mean(-1)
    wide = np.tile(gray * 255, (3, 3)).astype(np.uint8)
    slow = np.asarray(Image.fromarray(wide).filter(ImageFilter.GaussianBlur(size / 9))).astype(float)[size:2 * size, size:2 * size] / 255
    a *= (.25 + .75 * gray.mean() / np.maximum(slow, .02))[..., None]
    middle = a.reshape(-1, 3).mean(0)
    a = middle.mean() * (1 - hue) * a / middle + hue * a
    a = a / a.mean() * mean
    a = mean + (a - mean) * contrast
    low, high = np.percentile(h, (1, 99))
    h = np.clip((h - low) / (high - low), 0, 1)
    return np.dstack([a, h])


def pack(folder, shapes, out):
    g, made = Glb(), {}
    for path in sorted(glob.glob(f'{shapes}/*.npz')):
        name, z = os.path.basename(path)[:-4], np.load(path)
        keys = [k for k in z.files if '/' in k]
        for level in sorted({k.split('/')[0] for k in keys}):
            parts, trees = [], []
            for m in sorted({k.split('/')[1] for k in keys if k.startswith(level + '/')}):
                p, n, uv, t = (z[f'{level}/{m}/{k}'] for k in ('p', 'n', 'uv', 't'))
                if name.startswith('fir-'):
                    trees.append(inside(uv, t, p, n, z[f'{level}/{m}/open'], fir_part(m)))
                    continue
                source = FINISHES[m][:2]
                if source not in made: made[source] = finish(g, folder, m)
                parts.append((p, n, uv, t, None, made[source]))
            if trees:
                if 'fir' not in made: made['fir'] = fir(g, folder)
                base = np.cumsum([0] + [len(q[0]) for q in trees])
                p, n, uv, _, light = (np.concatenate([q[k] for q in trees]) for k in range(5))
                parts = [(p, n, uv, np.concatenate([q[3] + b for q, b in zip(trees, base)]), light, made['fir'])]
            g.mesh(f'{name}-{level}', parts)
    g.save(out)
    for name, (photo, size, *look) in GROUND.items():
        a = ground(folder, photo, size, *look)
        # A repeating picture needs no alpha channel of its own as a JPEG: the height goes into a second, small one.
        Image.fromarray((np.clip(a[..., :3], 0, 1) * 255 + .5).astype(np.uint8)).save(f'{os.path.dirname(out)}/{name}.jpg', quality=86)
        Image.fromarray((a[..., 3] * 255 + .5).astype(np.uint8)).resize((512, 512), Image.LANCZOS).convert('RGB').save(f'{os.path.dirname(out)}/{name}-height.jpg', quality=85)


{'fetch': fetch, 'pack': pack}[sys.argv[1]](*sys.argv[2:])
