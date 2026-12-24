"""Make the pictures of the men: one sheet with all fabrics, and their skins, eyes, teeth, brows and lashes, named by looks.gltf.

  blender -b --python looks.py -- PACKS FOUNDRY OUTPUT

FOUNDRY is the folder where Art/foundry/foundry.cs leaves its pictures: gabardine, blanket, knit, leather and brass. heads.py has written OUTPUT/skin_NAME.jpg before.
The sheet has eight cells of 1024 pixels in the order of FABRIC in man.py. Each holds its picture twice across and twice down, so that coarser levels
never see the neighbour. A second sheet holds the slope to the right and up in red and green, and the height in blue.
"""
import bpy, glob, json, math, os, sys
import numpy as np

DATA, LOOK, OUT = sys.argv[sys.argv.index('--') + 1:]
rng = np.random.default_rng(11)
N = 512


def load(path, size=None):
    image = bpy.data.images.load(path, check_existing=False)
    if size: image.scale(*size)
    w, h = image.size; a = np.empty(w * h * 4, np.float32); image.pixels.foreach_get(a)
    return a.reshape(h, w, 4).astype(float)


def save(name, a, quality=90):
    h, w = a.shape[:2]
    alpha = a.shape[2] == 4 and name.endswith('.png')
    b = np.ones((h, w, 4), np.float32); b[..., :a.shape[2]] = np.clip(a, 0, 1)
    image = bpy.data.images.new(name, w, h, alpha=alpha); image.colorspace_settings.name = 'sRGB'
    image.pixels.foreach_set(b.ravel()); image.filepath_raw = f'{OUT}/{name}'; image.file_format = 'PNG' if alpha else 'JPEG'; image.save(quality=quality)


def around(a, r):
    """Blurs across the edges of the picture, so it repeats."""
    f = np.fft.fft2(a, axes=(0, 1)); y, x = np.meshgrid(np.fft.fftfreq(a.shape[0]), np.fft.fftfreq(a.shape[1]), indexing='ij')
    return np.real(np.fft.ifft2(f * np.exp(-2 * (math.pi * r) ** 2 * (x * x + y * y)), axes=(0, 1)))


def slopes(h, k):
    gx, gy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * N / 2, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * N / 2
    n = np.dstack([-gx * k, -gy * k, np.ones_like(gx)]); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return np.dstack([n[..., 0] * .5 + .5, n[..., 1] * .5 + .5, np.clip(h, 0, 1)])


def light(a):
    """Light and dark around one middle grey. The colour comes in the game."""
    return np.clip(a / a.mean() * .32, 0, 1) ** (1 / 2.2)


def fabric(name):
    """One surface of the foundry: its light and dark, and its slopes with the height."""
    c = load(newest(f'{name}-*-color.png'), (N, N)); d = load(newest(f'{name}-*-facts.png'), (N, N)); tone = c[..., :3] ** 2.2
    high = c[..., 3]; return np.clip(tone / tone.mean((0, 1)) * .32, 0, 1) ** (1 / 2.2), np.dstack([d[..., 0], d[..., 1], np.clip((high - high.mean()) / (high.std() * 5) + .5, 0, 1)])


def newest(what): return max(glob.glob(f'{LOOK}/{what}'), key=os.path.getmtime)


def pelt(count, long, curl):
    """Short hair that lies one way."""
    tall, tone = np.zeros((N, N)), np.full((N, N), .3)
    for k in range(count):
        x, y, a = rng.random() * N, rng.random() * N, -math.pi / 2 + rng.normal(0, .28) + .5 * math.sin(k * .37)
        bend, shade, high = rng.normal(0, curl), rng.uniform(.35, 1), k / count
        steps = int(rng.uniform(.6, 1.2) * long)
        for i in range(steps):
            t = i / steps; px, py = int(x) % N, int(y) % N
            h = high * .75 + .25 * math.sin(math.pi * (.2 + .7 * t))
            if h > tall[py, px]: tall[py, px] = h; tone[py, px] = shade * (.55 + .6 * t)
            qx = (px + 1) % N
            if h * .96 > tall[py, qx]: tall[py, qx] = h * .96; tone[py, qx] = shade * (.5 + .55 * t)
            x, y, a = x + math.cos(a), y + math.sin(a), a + bend
    return np.repeat(light(around(tone, .6))[..., None], 3, -1), slopes(around(tall, .9), .020)


def dull(size, k):
    a = sum(around(rng.random((N, N)) - .5, r) * r for r in size); a = a / np.abs(a).max() * .5 + .5
    return np.repeat(light(.8 + .4 * a)[..., None], 3, -1), slopes(a, k)


leather = fabric('leather')
hide = dull((2, 6, 18, 40), .004)
cells = [fabric('gabardine'), fabric('blanket'), fabric('knit'), leather, (hide[0] * .6 + leather[0] * .4, hide[1] * .5 + leather[1] * .5), pelt(15000, 46, .012), fabric('brass'), dull((60,), 0)]
for k, name in enumerate(('weaves.jpg', 'reliefs.jpg')):
    sheet = np.zeros((2048, 4096, 3))
    for i, cell in enumerate(cells):
        # Rows count from the top in the game, and from the bottom here.
        x, y = i % 4 * 1024, (1 - i // 4) * 1024; sheet[y:y + 1024, x:x + 1024] = np.tile(cell[k], (2, 2, 1))
    save(name, sheet, 88)
for name in ('brown', 'blue', 'grey', 'green'):
    a = load(f'{DATA}/eyes/materials/{name}_eye.png', (1024, 1024))[..., :3]; grey = a.mean(-1, keepdims=True)
    save(f'eyes_{name}.jpg', grey + (a - grey) * .72, 90)
save('teeth.jpg', load(f'{DATA}/teeth/teeth_base/teeth.png', (512, 512))[..., :3])
kept = []
for name, path in [('lashes', 'eyelashes/eyelashes01')] + [(f'brows_{b}', f'eyebrows/{b}') for b in ('eyebrow002', 'eyebrow004', 'eyebrow006', 'eyebrow008', 'eyebrow010')]:
    save(f'{name}.png', load(glob.glob(f'{DATA}/{path}/*.png')[0], (512, 512))); kept.append(name)

# ---- Name them for `mantis prepare`: one tiny triangle for each material, because a scene keeps only what it draws.
skins = sorted(os.path.basename(p)[5:-4] for p in glob.glob(f'{OUT}/skin_*.jpg'))
materials, images, textures = [], [], []


def texture(file):
    if file not in images: images.append(file); textures.append(dict(source=len(images) - 1, sampler=0))
    return dict(index=images.index(file))


def material(name, colour, data=None, blend=False):
    m = dict(name=name, pbrMetallicRoughness=dict(baseColorTexture=texture(colour)))
    if data: m['pbrMetallicRoughness']['metallicRoughnessTexture'] = texture(data)
    if blend: m['alphaMode'] = 'BLEND'
    materials.append(m)


material('weaves', 'weaves.jpg', 'reliefs.jpg')
for s in skins: material(f'skin_{s}', f'skin_{s}.jpg')
# Sculpted faces of our own, from sculpt.py.
for s in sorted(os.path.basename(p)[5:-4] for p in glob.glob(f'{OUT}/face_*.jpg')): material(f'face_{s}', f'face_{s}.jpg', f'relief_{s}.jpg')
for e in sorted(os.path.basename(p)[5:-4] for p in glob.glob(f'{OUT}/eyes_*.jpg')): material(f'eyes_{e}', f'eyes_{e}.jpg')
material('teeth', 'teeth.jpg')
for b in kept: material(b, f'{b}.png', blend=True)
import base64
data = np.array([0, 0, 0, .001, 0, 0, 0, .001, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1], np.float32).tobytes() + np.array([0, 1, 2], np.uint16).tobytes()
json.dump(dict(asset=dict(version='2.0'), scene=0, scenes=[dict(nodes=[0])], nodes=[dict(mesh=0, name='looks')],
    meshes=[dict(name='looks', primitives=[dict(attributes=dict(POSITION=0, NORMAL=1, TEXCOORD_0=2), indices=3, material=i) for i in range(len(materials))])],
    materials=materials, textures=textures, images=[dict(uri=f) for f in images], samplers=[dict(magFilter=9729, minFilter=9987, wrapS=10497, wrapT=10497)],
    buffers=[dict(byteLength=len(data), uri='data:application/octet-stream;base64,' + base64.b64encode(data).decode())],
    bufferViews=[dict(buffer=0, byteOffset=0, byteLength=36), dict(buffer=0, byteOffset=36, byteLength=36), dict(buffer=0, byteOffset=72, byteLength=24), dict(buffer=0, byteOffset=96, byteLength=6)],
    accessors=[dict(bufferView=0, componentType=5126, count=3, type='VEC3', min=[0, 0, 0], max=[.001, .001, 0]), dict(bufferView=1, componentType=5126, count=3, type='VEC3'), dict(bufferView=2, componentType=5126, count=3, type='VEC2'), dict(bufferView=3, componentType=5123, count=3, type='SCALAR')]),
    open(f'{OUT}/looks.gltf', 'w'), indent=1)
