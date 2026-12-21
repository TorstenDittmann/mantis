"""Build Assets/wardrobe.glb: one small quad per material of the traveller, carrying its textures.

A rig cannot embed images, so the game takes them from this scene by mesh name. Needs Pillow:
  python3 wardrobe.py MPFB_DATA OUTPUT.glb
"""
import io, json, struct, sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps

DATA, OUT = sys.argv[1:]


def load(path, size, mode='RGB'):
    im = Image.open(f'{DATA}/{path}')
    if mode == 'RGB' and im.mode == 'RGBA': im = Image.alpha_composite(Image.new('RGBA', im.size, (90, 90, 90, 255)), im)
    return im.convert(mode).resize((size, size), Image.LANCZOS)


def orm(size, rough, occlusion=None):
    """Occlusion, roughness and metalness in one image."""
    r = rough if isinstance(rough, Image.Image) else Image.new('L', (size, size), round(rough * 255))
    return Image.merge('RGB', (occlusion or Image.new('L', (size, size), 255), r, Image.new('L', (size, size), 0)))


def ramp(gray, low, high):
    return gray.point([round(255 * (low + (high - low) * i / 255)) for i in range(256)])


def tint(im, light):
    """Keep the cloth's shading and give it another color."""
    g = ImageOps.grayscale(im)
    return Image.merge('RGB', [g.point([min(255, round(i * c)) for i in range(256)]) for c in light])


def normal(path, size, strength=1.0):
    im = load(path, size)
    if strength == 1: return im
    return Image.blend(Image.new('RGB', im.size, (128, 128, 255)), im, strength) if strength < 1 else im


# Skin: only the head and the hands show. The rest becomes flat, which also keeps the file small.
skin = load('skins/middleage_caucasian_male/middleage_lightskinned_male_diffuse.png', 2048)
ImageDraw.Draw(skin).rectangle((0, 0, 1280, 1660), fill=(196, 146, 118))
skin = Image.eval(skin, lambda v: round(v * .9))
fine = ImageOps.autocontrast(ImageChops.subtract(ImageOps.grayscale(skin), ImageOps.grayscale(skin).filter(ImageFilter.GaussianBlur(5)), 1, 128), 1)

# Clothes: a waxed jacket over a shirt, with the jeans dyed to dark brown twill.
S = 2048
cloth = load('clothes/male_casualsuit05/male_casualsuit05_diffuse.png', S)
h, s, v = cloth.convert('HSV').split()
denim = Image.new('L', (S, S), 0)
# Trouser pieces fill the lower left of the sheet. The jacket's front is to their right.
ImageDraw.Draw(denim).rectangle((0, round(S * .555), round(S * .615), S), fill=255)
cloth = Image.composite(tint(cloth, (.74, .56, .41)), cloth, denim)
red = Image.new('L', (S, S), 0)
mask = ImageChops.multiply(s.point([255 if i > 70 else 0 for i in range(256)]), ImageChops.invert(denim))
cloth = Image.composite(tint(cloth, (1.9, 1.75, 1.45)), cloth, mask)
jacket = ImageChops.multiply(ImageChops.invert(mask), ImageChops.invert(denim))
cloth = Image.composite(tint(cloth, (1.15, 1.02, .72)), cloth, jacket)
ao = load('clothes/male_casualsuit05/male_casualsuit05_ao.png', S, 'L')

boots = tint(load('clothes/toigo_ankle_boots_male/BootsAnkleM.png', 1024), (1.35, 1.0, .72))
wear = load('clothes/toigo_ankle_boots_male/BootsAnkle-spec.png', 1024, 'L')
cap = tint(load('clothes/jujube_newsboy_cap/newsboy_cap.png', 1024), (.62, .52, .42))
hair = load('hair/short02/short02_diffuse.png', 1024, 'RGBA')

LOOKS = {
    # name: base, normal, occlusion-roughness-metalness, alpha, double sided
    'skin': (skin, None, orm(1024, ramp(fine.resize((1024, 1024)), .62, .42)), 'OPAQUE', False),
    'eyes': (load('eyes/materials/brownlight_eye.png', 512), None, orm(4, .12), 'OPAQUE', False),
    'hair': (hair, normal('hair/short02/short02_normal.png', 1024), orm(4, .55), 'MASK', True),
    'brows': (load('eyebrows/eyebrow010/eyebrow010.png', 512, 'RGBA'), None, orm(4, .7), 'BLEND', True),
    'lashes': (load('eyelashes/eyelashes02/eyelashes02.png', 512, 'RGBA'), None, orm(4, .7), 'BLEND', True),
    'clothes': (cloth, normal('clothes/male_casualsuit05/male_casualsuit05_normal.png', S), orm(S, .82, ramp(ao, .35, 1)), 'OPAQUE', True),
    'boots': (boots, normal('clothes/toigo_ankle_boots_male/BootsAnkle-norm.png', 1024), orm(1024, ramp(wear, .62, .4)), 'OPAQUE', True),
    'cap': (cap, normal('clothes/jujube_newsboy_cap/newsboy_cap_normals.png', 1024, .7), orm(4, .92), 'OPAQUE', True),
}

blob, views, images, textures, materials, meshes, nodes = bytearray(), [], [], [], [], [], []


def add(data):
    while len(blob) % 4: blob.append(0)
    views.append({'buffer': 0, 'byteOffset': len(blob), 'byteLength': len(data)})
    blob.extend(data)
    return len(views) - 1


def texture(im, name):
    b = io.BytesIO()
    im.save(b, 'PNG', optimize=True)
    images.append({'bufferView': add(b.getvalue()), 'mimeType': 'image/png', 'name': name})
    textures.append({'source': len(images) - 1, 'sampler': 0})
    return {'index': len(textures) - 1}


quad = add(struct.pack('<12f', 0, 0, 0, .1, 0, 0, 0, .1, 0, .1, .1, 0))
up = add(struct.pack('<12f', *(0, 0, 1) * 4))
uv = add(struct.pack('<8f', 0, 1, 1, 1, 0, 0, 1, 0))
index = add(struct.pack('<6H', 0, 1, 2, 2, 1, 3))
accessors = [
    {'bufferView': quad, 'componentType': 5126, 'count': 4, 'type': 'VEC3', 'min': [0, 0, 0], 'max': [.1, .1, 0]},
    {'bufferView': up, 'componentType': 5126, 'count': 4, 'type': 'VEC3'},
    {'bufferView': uv, 'componentType': 5126, 'count': 4, 'type': 'VEC2'},
    {'bufferView': index, 'componentType': 5123, 'count': 6, 'type': 'SCALAR'},
]
for i, (name, (base, bump, surface, alpha, both)) in enumerate(LOOKS.items()):
    packed = texture(surface, name + '-surface')
    m = {'name': name, 'alphaMode': alpha, 'doubleSided': both, 'occlusionTexture': packed,
         'pbrMetallicRoughness': {'baseColorTexture': texture(base, name), 'metallicRoughnessTexture': packed}}
    if alpha == 'MASK': m['alphaCutoff'] = .45
    if bump: m['normalTexture'] = texture(bump, name + '-normal')
    materials.append(m)
    meshes.append({'name': name, 'primitives': [{'attributes': {'POSITION': 0, 'NORMAL': 1, 'TEXCOORD_0': 2}, 'indices': 3, 'material': i}]})
    nodes.append({'name': name, 'mesh': i, 'translation': [i * .12, 0, 0]})
while len(blob) % 4: blob.append(0)
doc = json.dumps({'asset': {'version': '2.0', 'generator': 'wardrobe.py'}, 'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}],
    'nodes': nodes, 'meshes': meshes, 'materials': materials, 'textures': textures, 'images': images,
    'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}],
    'accessors': accessors, 'bufferViews': views, 'buffers': [{'byteLength': len(blob)}]}).encode()
doc += b' ' * (-len(doc) % 4)
with open(OUT, 'wb') as f:
    f.write(struct.pack('<4sII', b'glTF', 2, 28 + len(doc) + len(blob)))
    f.write(struct.pack('<I4s', len(doc), b'JSON') + doc + struct.pack('<I4s', len(blob), b'BIN\0') + blob)
