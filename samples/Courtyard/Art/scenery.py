"""Pack the scanned props and the photographed building materials. Needs Pillow and NumPy.
  python3 scenery.py fetch FOLDER                          download the CC0 sources from Poly Haven
  python3 scenery.py masonry FOLDER OUTPUT.glb             one small square per building material
  python3 scenery.py props FOLDER NPZ_FOLDER OUTPUT.glb    the props that props.py reduced
"""
import concurrent.futures, glob, json, math, os, random, sys, urllib.request
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from pack import Glb, FLAT, bump, color, surface

MODELS = ('island_tree_01 potted_plant_01 potted_plant_02 planter_pot_clay flower_gazania periwinkle_plant planter_box_02 fern_02 '
    'outdoor_table_chair_set_01 wine_barrel_01 wooden_crate_02 watering_can_metal_01 vintage_cabinet_01 ArmChair_01 WoodenChair_01 '
    'brass_candleholders lantern_chandelier_01 vintage_grandfather_clock_01 antique_ceramic_vase_01 ceramic_vase_01 ceramic_vase_03 '
    'brass_vase_02 jug_01 carved_wooden_plate book_encyclopedia_set_01 wicker_basket_01 fancy_picture_frame_01 fancy_picture_frame_02 '
    'painted_wooden_bench').split()
CUTOUTS = {'island_tree_01': 'leaves_alpha', 'potted_plant_01': 'leaves_alpha', 'potted_plant_02': 'leaves_alpha', 'periwinkle_plant': 'opacity', 'fern_02': 'Alpha'}

# material: texture, how much of the photo's own hue stays, contrast, mean brightness, relief
MASONRY = {
    'plaster': ('red_plaster_weathered', .08, .8, 226, 1.0),
    'limestone': ('worn_rock_natural_01', .5, 1.0, 218, .75),
    'granite': ('rock_boulder_dry', .5, .75, 212, .6),
    'flagstone': ('rock_surface', .4, 1.2, 218, .7),
    'timber': ('rough_wood', .5, .95, 200, .9),
    'grain': ('fine_grained_wood', .3, .9, 215, 1.0),
    'roof': ('clay_roof_tiles_02', 1, 1, 0, 1.0),
    'earth': ('farm_soil', 1, 1, 0, 1.0),
}


def fetch(folder):
    def get(url):
        request = urllib.request.Request(url, headers={'User-Agent': 'asset-fetch/1.0'})
        return urllib.request.urlopen(request, timeout=300).read()
    def put(path, url):
        if os.path.exists(path): return
        os.makedirs(os.path.dirname(path), exist_ok=True)
        data = get(url)
        with open(path, 'wb') as f: f.write(data)
    def one(name):
        files = json.loads(get(f'https://api.polyhaven.com/files/{name}'))
        if name in MODELS:
            g = files['gltf']['1k']['gltf']
            put(f'{folder}/{name}/{name}.gltf', g['url'])
            for path, f in g['include'].items():
                assert '..' not in path and not path.startswith('/')
                put(f'{folder}/{name}/{path}', f['url'])
            if name in CUTOUTS: put(f'{folder}/{name}/alpha.png', files[CUTOUTS[name]]['1k']['png']['url'])
        else:
            for key, short in (('Diffuse', 'diff'), ('nor_gl', 'nor'), ('arm', 'arm')): put(f'{folder}/textures/{name}_{short}.jpg', files[key]['1k']['jpg']['url'])
        return name
    with concurrent.futures.ThreadPoolExecutor(6) as pool:
        for name in pool.map(one, [*MODELS, *(m[0] for m in MASONRY.values())]): print(name)


def neutral(im, hue, contrast, mean):
    """Even out a photo so that it multiplies the masonry's own colors."""
    a = np.asarray(im.convert('RGB')).astype(float)
    if not mean: return im
    average = a.reshape(-1, 3).mean(0)
    # Remove slow changes in brightness, which would show up as a repeating pattern on a long wall.
    gray = a.mean(-1)
    slow = np.asarray(Image.fromarray(np.tile(gray, (3, 3)).astype(np.uint8)).filter(ImageFilter.GaussianBlur(150))).astype(float)
    h, w = gray.shape
    slow = slow[h:2 * h, w:2 * w]
    a *= (.35 + .65 * gray.mean() / np.maximum(slow, 1))[..., None]
    toward = average * hue + average.mean() * (1 - hue)
    a = a / average * (toward / toward.mean())
    a = 1 + (a - 1) * contrast
    return Image.fromarray((a * mean).clip(0, 255).astype(np.uint8))


def masonry(folder, out):
    g = Glb()
    for name, (photo, hue, contrast, mean, relief) in MASONRY.items():
        diff, nor, arm = (Image.open(f'{folder}/textures/{photo}_{s}.jpg').convert('RGB') for s in ('diff', 'nor', 'arm'))
        size = 512 if name == 'earth' else 1024
        ao, rough, _ = arm.split()
        # Roughness stays relative, because each material sets its own.
        if name not in ('roof', 'earth'):
            level = np.asarray(rough).mean()
            rough = rough.point([max(120, min(255, round(225 + (i - level) * 1.1))) for i in range(256)])
        g.swatch(name, g.material(name, color(neutral(diff, hue, contrast, mean), size), bump(nor, size, relief), surface(512, rough, ao)))
    g.swatch('cypress', g.material('cypress', color(spray(), 256), None, surface(4, .9), 'MASK', True))
    g.save(out)


def spray():
    """A flat branchlet of cypress: a stem with overlapping scaly twigs on both sides."""
    rng = random.Random(311)
    im = Image.new('RGBA', (512, 512), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    def twig(x, y, angle, length, depth):
        steps = int(length / 5)
        for i in range(steps):
            t = i / steps
            r = (1 - t * .7) * (5.5 if depth else 7.5)
            shade = rng.uniform(.62, 1.2) * (.75 + .4 * t)
            d.ellipse((x - r, y - r, x + r, y + r), fill=(*(min(255, round(c * shade)) for c in (62, 86, 44)), 255))
            if depth < 2 and i % 3 == 1:
                for s in (-1, 1): twig(x, y, angle + s * rng.uniform(.5, .8), length * (.62 - .42 * t), depth + 1)
            x += math.sin(angle) * 5
            y -= math.cos(angle) * 5
            angle += rng.uniform(-.05, .05)
    twig(256, 505, 0, 470, 0)
    return im


def clean(p, n, uv, t):
    """Drop triangles without an area and vertices without a use, and give every vertex a unit normal."""
    p = p.astype(np.float32)
    face = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]])
    keep = np.linalg.norm(face, axis=1) > 1e-9
    t, face = t[keep], face[keep]
    n = n.copy()
    lost = np.linalg.norm(n, axis=1) < .5
    for i in range(3): n[t[:, i][lost[t[:, i]]]] = face[lost[t[:, i]]]
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    used, back = np.unique(t, return_inverse=True)
    return p[used], n[used], uv[used], back.reshape(-1, 3)


def props(folder, shapes, out):
    g, made = Glb(), {}
    for path in sorted(glob.glob(f'{shapes}/*.npz')):
        name, z = os.path.basename(path)[:-4], np.load(path)
        model = str(z['model'])
        doc = json.load(open(f'{folder}/{model}/{model}.gltf'))
        parts = []
        for mat in sorted({k.split('/')[0] for k in z.files if '/' in k}):
            if mat not in made: made[mat] = finish(g, folder, model, doc, next(m for m in doc['materials'] if m['name'] == mat))
            parts.append((*clean(*(z[f'{mat}/{k}'] for k in ('p', 'n', 'uv', 't'))), made[mat]))
        g.mesh(name, parts)
    g.save(out)


LARGE = {'vintage_cabinet_01_a'}
SMALL = {'carved_wooden_plate', 'jug_01', 'brass_candleholders_02', 'brass_candleholders_candles', 'watering_can_metal_01', 'ceramic_vase_01', 'ceramic_vase_03',
    'book_encyclopedia_set_01_paper', 'lantern_chandelier_01_lamp', 'island_tree_01_branches', 'fancy_picture_frame_01', 'fancy_picture_frame_01_canvas', 'planter_box_02'}


def finish(g, folder, model, doc, m):
    name, pbr = m['name'], m['pbrMetallicRoughness']
    def image(slot):
        if not slot: return None
        return Image.open(f"{folder}/{model}/{doc['images'][doc['textures'][slot['index']]['source']]['uri']}").convert('RGB')
    size = 1024 if name in LARGE else 256 if name in SMALL else 512
    base = image(pbr.get('baseColorTexture')) or Image.new('RGB', (8, 8), tuple(round(255 * c ** (1 / 2.2)) for c in pbr.get('baseColorFactor', [.8] * 3)[:3]))
    cut = os.path.exists(f'{folder}/{model}/alpha.png') and ('leaves' in name or model in ('periwinkle_plant', 'fern_02'))
    if cut: base.putalpha(Image.open(f'{folder}/{model}/alpha.png').convert('L').resize(base.size))
    if name == 'island_tree_01_leaves':  # An olive's leaves are paler and grayer than this tree's.
        *rgb, a = base.split()
        gray = Image.merge('RGB', rgb).convert('L')
        base = Image.merge('RGBA', [Image.blend(c, gray, .35).point([min(255, round(i * 1.55)) for i in range(256)]) for c in rgb] + [a])
    slot = pbr.get('metallicRoughnessTexture')
    if slot:
        ao, rough, metal = image(slot).split()
        if 'rough' in doc['images'][doc['textures'][slot['index']]['source']]['uri']: ao, metal = None, None
        # Leaves shade each other, so a wet one does not mirror the whole sky.
        if cut or model == 'flower_gazania':
            ao = Image.new('L', rough.size, 110)
            rough = rough.point([max(i, 200) for i in range(256)])
        packed = surface(size // 2, rough, ao, metal)
    else: packed = surface(4, pbr.get('roughnessFactor', .5))
    nor = image(m.get('normalTexture'))
    plant = cut or model == 'flower_gazania'
    return g.material(name, color(base, size), bump(nor, size) if nor else None, packed, 'MASK' if cut else 'OPAQUE', plant, 0 if plant else 1)


{'fetch': fetch, 'masonry': masonry, 'props': props}[sys.argv[1]](*sys.argv[2:])
