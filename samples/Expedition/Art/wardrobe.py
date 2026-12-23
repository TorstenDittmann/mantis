"""Write the pictures of the climber to Assets/look: cloth and leather that repeat, and the skin of her head. Needs Pillow and NumPy.
  python3 wardrobe.py MPFB_DATA SOURCES OUTPUT_FOLDER

SOURCES holds one folder per Poly Haven fabric with its 2k Diffuse, nor_gl, Displacement and Rough pictures. A relief picture holds
the slope to the right and up in red and green, and the height in blue.
"""
import glob, os, sys
import numpy as np
from PIL import Image, ImageFilter

DATA, SOURCES, OUT = sys.argv[1:]
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(5)


def picture(path, size, mode='RGB'):
    im = Image.open(path)
    if im.mode.startswith('I'): im = Image.fromarray((np.asarray(im).astype(float) / 257).astype(np.uint8))
    return np.asarray(im.convert(mode).resize((size, size) if isinstance(size, int) else size, Image.LANCZOS)).astype(float) / 255


def save(name, a, quality=86):
    Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(f'{OUT}/{name}', quality=quality, subsampling=0)


# name: source, size, whether the color keeps its hue
FABRICS = {'wool': ('caban', 1024, 0), 'knit': ('knitted_fleece', 1024, 0), 'canvas': ('hessian_230', 512, 0), 'tweed': ('wool_boucle', 1024, 1),
           'twill': ('poly_wool_herringbone', 512, 0), 'leather': ('brown_leather', 1024, 0)}
for name, (source, size, hue) in FABRICS.items():
    def of(kind): return glob.glob(f'{SOURCES}/{source}/{kind}.*')[0]
    a = picture(of('Diffuse'), size) ** 2.2
    # Every cloth gets its color in the game, so only light and dark stay here, around the same middle gray.
    if not hue: a = np.repeat(a.mean(-1, keepdims=True), 3, -1)
    slow = np.asarray(Image.fromarray((a.mean(-1) * 255 / a.mean(-1).max()).astype(np.uint8)).filter(ImageFilter.GaussianBlur(size / 6))).astype(float) / 255 * a.mean(-1).max()
    a = a * (a.mean() / np.maximum(slow, .01))[..., None] ** .6
    a = np.clip(a / a.mean() * .32, 0, 1) ** (1 / 2.2)
    save(f'{name}.jpg', a)
    n, h = picture(of('nor_gl'), size), picture(of('Displacement'), size, 'L')
    low, high = np.percentile(h, (1, 99))
    save(f'{name}-relief.jpg', np.dstack([n[..., 0], n[..., 1], np.clip((h - low) / (high - low + 1e-6), 0, 1)]), 90)

# ---- Skin: only the part of the sheet with the head, at twice its size, with pores, freckles and a night of wind and cold.
SIZE = 2048
sheet = Image.open(f'{DATA}/skins/cutoff3d_indian_female_skin/indian_skin2e.png').convert('RGB')
w = sheet.width
head = sheet.crop((int(.636 * w), int(.17 * w), w, int(.856 * w)))
print('HEAD', head.size, 'of', w)
a = np.asarray(head.resize((SIZE, SIZE), Image.BICUBIC)).astype(float) / 255


def cloud(cells, seed):
    r = np.random.default_rng(seed).random((cells, cells))
    return np.asarray(Image.fromarray((r * 255).astype(np.uint8)).resize((SIZE, SIZE), Image.BICUBIC)).astype(float) / 255 - .5


blur = lambda x, r: np.asarray(Image.fromarray((np.clip(x, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(r))).astype(float) / 255
# The scan was enlarged. Give it back the grain of real skin at a scale that it lost.
fine = blur(rng.random((SIZE, SIZE)), 1.3) - .5
fine += .7 * (blur(rng.random((SIZE, SIZE)), 3.2) - .5) * 2
a *= (1 + .55 * fine)[..., None]
a *= 1 + (.10 * cloud(60, 1) + .10 * cloud(170, 2))[..., None] * np.array([.5, 1, 1])
# Freckles, thickest where the sun reaches. The place of the face on the sheet: eyes at the middle, nose to the right of them.
marks = np.zeros((SIZE, SIZE))
yy, xx = np.mgrid[0:SIZE, 0:SIZE]
for _ in range(1500):
    x, y = rng.normal(.70, .10) * SIZE, rng.normal(.47, .14) * SIZE
    r, k = rng.uniform(1.4, 4.2), rng.uniform(.12, .5)
    x0, y0, q = int(x), int(y), 14
    if q < x0 < SIZE - q and q < y0 < SIZE - q:
        part = (slice(y0 - q, y0 + q), slice(x0 - q, x0 + q))
        d = np.hypot((xx[part] - x) * rng.uniform(.8, 1.2), yy[part] - y)
        marks[part] = np.maximum(marks[part], k * np.clip(1.4 - d / r, 0, 1))
marks = blur(marks, 1.0)
a = a * (1 - marks[..., None] * np.array([.38, .62, .75]))
save('skin.jpg', a, 90)

eyes = picture(f'{DATA}/eyes/materials/brown_eye.png', 1024)
# Amber in place of the painted red.
iris = np.clip((eyes[..., 0] - eyes[..., 2]) * 3 - .25, 0, 1)[..., None]
gold = eyes.mean(-1, keepdims=True) * np.array([1.9, 1.25, .62])
save('eyes.jpg', eyes * (1 - iris) + gold * iris * 1.25, 92)
save('teeth.jpg', picture(f'{DATA}/teeth/teeth_base/teeth.png', 512))
boots = picture(glob.glob(f'{DATA}/clothes/rehmanpolanski_viking_boots/BootsViking.png')[0], 1024)
save('boots.jpg', boots, 88)
for name, path in (('brows', 'eyebrows/eyebrow012'), ('lashes', 'eyelashes/eyelashes01')):
    im = Image.open(glob.glob(f'{DATA}/{path}/*.png')[0]).convert('RGBA').resize((512, 512), Image.LANCZOS)
    im.save(f'{OUT}/{name}.png', optimize=True)
