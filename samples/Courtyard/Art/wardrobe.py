"""Build Assets/wardrobe.glb: one small quad per material of the traveller, carrying its textures.

A rig cannot embed images, so the game takes them from this scene by mesh name. Needs Pillow:
  python3 wardrobe.py MPFB_DATA OUTPUT.glb
"""
import sys
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps
from pack import Glb, bump, color, surface

DATA, OUT = sys.argv[1:]


def load(path, size, mode='RGB'):
    im = Image.open(f'{DATA}/{path}')
    if mode == 'RGB' and im.mode == 'RGBA': im = Image.alpha_composite(Image.new('RGBA', im.size, (90, 90, 90, 255)), im)
    return im.convert(mode).resize((size, size), Image.LANCZOS)


def ramp(gray, low, high):
    return gray.point([round(255 * (low + (high - low) * i / 255)) for i in range(256)])


def tint(im, light):
    """Keep the cloth's shading and give it another color."""
    g = ImageOps.grayscale(im)
    return Image.merge('RGB', [g.point([min(255, round(i * c)) for i in range(256)]) for c in light])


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

# The soles are the brightest part of the sheet, so the light end of the range is pressed down.
boots = tint(load('clothes/toigo_ankle_boots_male/BootsAnkleM.png', 512).point([round(i if i < 70 else 70 + (i - 70) * .22) for i in range(256)] * 3), (1.1, .86, .66))
wear = load('clothes/toigo_ankle_boots_male/BootsAnkle-spec.png', 1024, 'L')
cap = tint(load('clothes/jujube_newsboy_cap/newsboy_cap.png', 1024), (.62, .52, .42))
hair = load('hair/short02/short02_diffuse.png', 1024, 'RGBA')

g = Glb()
for name, base, size, relief, packed, alpha, both in (
    ('skin', skin, 2048, None, surface(512, ramp(fine.resize((512, 512)), .62, .42)), 'OPAQUE', False),
    ('eyes', load('eyes/materials/brownlight_eye.png', 512), 256, None, surface(4, .12), 'OPAQUE', False),
    ('hair', hair, 1024, ('hair/short02/short02_normal.png', 512, 1), surface(4, .55), 'MASK', True),
    ('brows', load('eyebrows/eyebrow010/eyebrow010.png', 512, 'RGBA'), 256, None, surface(4, .7), 'BLEND', True),
    ('lashes', load('eyelashes/eyelashes02/eyelashes02.png', 512, 'RGBA'), 256, None, surface(4, .7), 'BLEND', True),
    ('clothes', cloth, 2048, ('clothes/male_casualsuit05/male_casualsuit05_normal.png', 1024, 1), surface(512, .82, ramp(ao, .35, 1)), 'OPAQUE', True),
    ('boots', boots, 512, ('clothes/toigo_ankle_boots_male/BootsAnkle-norm.png', 512, 1), surface(256, ramp(wear, .62, .4)), 'OPAQUE', True),
    ('cap', cap, 512, ('clothes/jujube_newsboy_cap/newsboy_cap_normals.png', 512, .7), surface(4, .92), 'OPAQUE', True),
):
    normal = bump(load(relief[0], relief[1]), relief[1], relief[2], 4) if relief else None
    g.swatch(name, g.material(name, color(base, size, 256), normal, packed, alpha, both))
g.save(OUT)
