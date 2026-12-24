"""Turn the scans that ASSETS.md lists into the pictures of the game: python3 textures.py SCANS OUT

Every picture keeps the detail of its scan around a middle gray of .5, and the shaders give the color. A second file holds the
height of the detail. Needs numpy, scipy and Pillow."""
import sys
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

scans, out = sys.argv[1:3]
NAMES = {'sand': ('sand_02', 1024, .9), 'crust': ('mud_cracked_dry_03', 1024, 1), 'mire': ('brown_mud_03', 1024, 1), 'rock': ('rock_face_03', 1024, 1), 'snow': ('snow_02', 1024, .9),
         'metal': ('green_metal_rust', 512, 1), 'planks': ('weathered_planks', 512, 1), 'linen': ('rough_linen', 512, 1), 'wool': ('curly_teddy_natural', 512, 1)}
for name, (scan, side, keep) in NAMES.items():
    picture = np.asarray(Image.open(f'{scans}/{scan}-Diffuse.jpg').convert('RGB').resize((side, side), Image.LANCZOS), float) / 255
    # Take out the broad stains, which would show that the picture repeats, and level the color.
    broad = np.stack([gaussian_filter(picture[..., k], side / 7, mode='wrap') for k in range(3)], -1)
    level = np.clip(picture / broad.clip(.02) * .5 * keep + .5 * (1 - keep), 0, 1)
    Image.fromarray((level * 255).round().astype(np.uint8)).save(f'{out}/{name}.jpg', quality=88)
    detail = np.asarray(Image.open(f'{scans}/{scan}-Displacement.jpg').convert('L').resize((side, side), Image.LANCZOS), float)
    detail -= gaussian_filter(detail, side / 7, mode='wrap')
    low, high = np.percentile(detail, (.5, 99.5))
    Image.fromarray(((detail - low) / (high - low) * 255).clip(0, 255).astype(np.uint8)).save(f'{out}/{name}-height.jpg', quality=86)
    print(name, level.mean((0, 1)).round(3), level.std().round(3))
