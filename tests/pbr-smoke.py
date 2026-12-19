"""Compare every pixel of the native and browser material grids with a scalar reference."""
import argparse
import base64
import io
import json
from math import copysign, exp, hypot, sqrt
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageChops

from render_probe import build, webgl


def tile(name, base, metal, rough, glow=(0, 0, 0), *, block=-1, uv=(0, 0, 1, 1), scale=1, ao=1, zero=False):
    return dict(Name=name, Base=base, Metal=metal, Rough=rough, Glow=glow, Block=block,
                Uv=uv, Scale=scale, Occlusion=ao, ZeroNormal=zero)


def mapped(name, block=0, scale=.78, ao=.7, **args):
    return tile(name, (.81, .72, .91), .85, .93, (.32, .58, .21), block=block, scale=scale, ao=ao, **args)


# Adjacent tiles deliberately use the same shader with different constants and regions.
SWATCHES = [
    tile('copper', (.96, .59, .43), 1, .21), tile('iron', (.56, .57, .58), 1, .43),
    tile('gold', (1, .766, .336), 1, .64), tile('brass', (.89, .73, .38), .96, .88),
    tile('slate', (.085, .109, .138), 0, .51), tile('granite', (.22, .24, .21), 0, .76),
    tile('sandstone', (.58, .45, .31), 0, .96), tile('basalt', (.028, .021, .017), .08, .61),
    tile('oak', (.53, .20, .061), 0, .31), tile('hickory', (.43, .251, .118), 0, .47),
    tile('walnut', (.168, .058, .025), 0, .81), tile('embers', (.12, .052, .023), 0, .95, (.62, .18, 0)),
    mapped('standard'), mapped('second block', 1), mapped('mirror U', uv=(1, 0, -1, 1)),
    mapped('mirror V', uv=(0, 1, 1, -1)), mapped('clamped edges', uv=(-.5, -.5, 2, 2)),
    mapped('constant UV', uv=(1, 1, 0, 0)), mapped('zero normal', zero=True),
    mapped('no AO or perturbation', scale=0, ao=0)
]
# Raw 2x2 maps in base, normal, ORM, emission order. Feed the engine unpacked
# texels. The reference samples these directly without knowing the atlas layout.
MAPS = [[
    [(237, 191, 133), (74, 172, 235), (111, 208, 91), (203, 101, 57)],
    [(202, 84, 222), (77, 169, 220), (52, 48, 226), (182, 198, 192)],
    [(18, 142, 12), (251, 189, 247), (80, 2, 106), (102, 217, 45)],
    [(5, 19, 71), (14, 92, 52), (63, 12, 8), (123, 53, 29)]
]]
MAPS.append([list(reversed(texels)) for texels in MAPS[0]])
SUNS = [(.45, .72, .88, .93), (-.64, -.42, .92, 1.21)]
EYE = (0, 0, 2.65)
# Each light is a sun with exposure, an eye and the haze color and extinction.
# Haze starts 3 units from the eye, so the hazy lights view the grid from farther away.
# The third one looks toward the sun to cover the in-scattered glow. The last
# has no sun, so its dark haze keeps its own color instead of the sky blue.
LIGHTS = [dict(Sun=sun, Eye=EYE, Haze=(0, 0, 0, 0)) for sun in SUNS] + [
    dict(Sun=SUNS[0], Eye=(.3, -.2, 4.9), Haze=(.91, .835, .69, .41)),
    dict(Sun=(-.18, .31, -.93, 1.08), Eye=(-.25, .35, 5.6), Haze=(.62, .71, .83, .27)),
    dict(Sun=(0, 0, 0, 1.15), Eye=(.2, .1, 5.3), Haze=(.07, .045, .1, .38)),
]
GOLD = (1, .725, .386)
VERTEX, INSTANCE = (.93, .82, .97, 1), (.88, 1, .78, 1)
COLUMNS, CELL = 4, 64
WIDTH, HEIGHT = COLUMNS * CELL, len(SWATCHES) // COLUMNS * CELL


def grid():
    def encode(texels):
        rgba = bytes(v for pixel in texels for v in (*pixel, 255))
        return base64.b64encode(rgba).decode('ascii')
    return dict(Columns=COLUMNS, Lights=LIGHTS, VertexTint=VERTEX, InstanceTint=INSTANCE,
                Maps=[[encode(m) for m in block] for block in MAPS], Swatches=SWATCHES)


def normalize(x, y, z):
    length = hypot(x, y, z)
    return x/length, y/length, z/length


def direction(v):
    """A unit sun direction, or zero for a scene without a sun."""
    return normalize(*v) if any(v) else (0, 0, 0)


def dot(a, b):
    return max(0, min(1, sum(x*y for x, y in zip(a, b))))


def linear(byte):
    x = byte/255
    return x/12.92 if x <= .04045 else ((x + .055)/1.055)**2.4


def srgb(value):
    x = max(0, min(1, value))
    return round(255 * (x*12.92 if x <= .0031308 else 1.055*x**(1/2.4) - .055))


def material(tile, u, v):
    base = [a*b*c for a, b, c in zip(tile['Base'], VERTEX, INSTANCE)]
    glow, metal, rough = tile['Glow'], tile['Metal'], tile['Rough']
    n = (0, 1, 0) if tile['ZeroNormal'] else (0, 0, 1)
    ao = 1
    if tile['Block'] >= 0:
        x, y, du, dv = tile['Uv']
        # Nearest sampling a clamped 2x2 page depends only on which half we're in.
        index = int(x + du*u >= .5) + 2*int(y + dv*v >= .5)
        color, normal, orm, emission = [m[index] for m in MAPS[tile['Block']]]
        base = [b*linear(c) for b, c in zip(base, color)]
        glow = [g*linear(e) for g, e in zip(glow, emission)]
        ao = 1 - tile['Occlusion'] * (1 - orm[0]/255)
        rough *= orm[1]/255
        metal *= orm[2]/255
        # Top-left UVs give +X and -Y on this plane. A collapsed derivative
        # or a normal parallel to the V axis leaves no tangent frame.
        if du and dv and not tile['ZeroNormal']:
            x, y, z = (2*q/255 - 1 for q in normal)
            n = normalize(x*copysign(tile['Scale'], du), -y*copysign(tile['Scale'], dv), z)
    return base, glow, metal, max(.045, rough), ao, n


def haze(rgb, light, eye, world):
    """Blend linear radiance toward the decoded haze color, like the legacy shader."""
    color, density = light['Haze'][:3], light['Haze'][3]
    if density <= 0:
        return rgb
    sun = direction(light['Sun'][:3])
    path = [w - e for w, e in zip(world, eye)]
    dist = hypot(*path)
    toward = max(0, sum(p*s for p, s in zip(path, sun))/dist)
    height = .86 + .14*max(0, min(1, 1 - world[1]*.05))
    air = 1 - exp(-density*max(0, dist - 3)*height)
    glow = .42*toward**38 + .29*toward**7
    # Without a sun the haze keeps its color. With one, it turns sky blue away from the sun.
    away = .74*(1 - toward**4) if any(sun) else 0
    out = []
    for c, sky, fog, g in zip(rgb, (.53, .645, .728), color, GOLD):
        far = fog + (sky - fog)*away + g*glow
        out.append(c + (linear(255*far) - c)*air)
    return out


def reference(light):
    """Double-precision metallic-roughness BRDF, with white radiance pi.

    Khronos glTF Sample Renderer at 82d229b66428194190e5d8d99c406c4651cdd4c5
    https://github.com/KhronosGroup/glTF-Sample-Renderer
    source/Renderer/shaders/brdf.glsl lines 74–99 (V_GGX, D_GGX)
    source/Renderer/shaders/pbr.frag lines 503–643 (dielectric and metal)

    Evaluate the height-correlated Smith masking function via the two lambda
    terms. The pi in the GGX distribution and Lambertian cancels the sun.
    """
    eye = light['Eye']
    sun, exposure = direction(light['Sun'][:3]), light['Sun'][3]
    image = Image.new('RGB', (WIDTH, HEIGHT))
    pixels = image.load()
    for y in range(HEIGHT):
        for x in range(WIDTH):
            swatch = SWATCHES[(y//CELL)*COLUMNS + x//CELL]
            u, v = (x % CELL + .5)/CELL, (y % CELL + .5)/CELL
            base, glow, metal, rough, ao, n = material(swatch, u, v)
            world = (-1 + (2*x+1)/WIDTH, 1 - (2*y+1)/HEIGHT, .4)
            view = normalize(*(e - w for e, w in zip(eye, world)))
            half = normalize(*(l+e for l, e in zip(sun, view)))
            nl, nv, nh, vh = dot(n, sun), dot(n, view), dot(n, half), dot(view, half)
            assert nv > 0
            specular = 0
            if nl > 0:
                alpha2 = rough**4
                def masking(cosine):
                    return (sqrt(1 + alpha2*(1/cosine**2 - 1)) - 1)/2
                smith = 1/(1 + masking(nv) + masking(nl))
                distribution = alpha2 / (1 - (1-alpha2)*nh**2)**2
                specular = distribution * smith/(4*nv*nl)
            grazing = (1-vh)**5
            f0 = .04 + .96*grazing
            radiance = []
            for b, e in zip(base, glow):
                dielectric = (1-f0)*b + f0*specular
                conductor = (b + (1-b)*grazing)*specular
                direct = nl*((1-metal)*dielectric + metal*conductor)
                ambient = .12*b*(1-metal)*ao
                radiance.append(direct + ambient + e)
            pixels[x, y] = tuple(srgb(c*exposure) for c in haze(radiance, light, eye, world))
    return image


def compare(expected, actual, label):
    assert actual.size == expected.size, (label, actual.size)
    delta = ImageChops.difference(expected, actual)
    worst = max(high for _, high in delta.getextrema())
    if worst > 2:
        for y in range(HEIGHT):
            for x in range(WIDTH):
                if max(delta.getpixel((x, y))) == worst:
                    name = SWATCHES[(y//CELL)*COLUMNS + x//CELL]['Name']
                    raise AssertionError((label, name, x, y, expected.getpixel((x, y)), actual.getpixel((x, y))))
    print(f'{label}: maximum channel error {worst}/255', flush=True)


def check(root, out):
    native, browser = root / 'native', root / 'browser'
    data = grid()
    build(native, 'pbr', web=False)
    subprocess.run(['dotnet', 'dist/Probe.dll', str(WIDTH), str(HEIGHT), str(len(LIGHTS))], cwd=native,
                   input=json.dumps(data).encode(), check=True, env=dict(os.environ, XDG_RUNTIME_DIR=str(root)), timeout=90)
    expected = []
    for i, light in enumerate(LIGHTS):
        expected.append(reference(light))
        with Image.open(native / f'{i}.png') as capture:
            if out:
                capture.save(out / f'sdl-{i}.png')
                expected[i].save(out / f'reference-{i}.png')
            compare(expected[i], capture.convert('RGB'), f'SDL light {i}')
    build(browser, 'pbr', web=True)
    result = webgl(browser, 'pbr', {'grid': dict(width=WIDTH, height=HEIGHT, grid=data)})['grid']
    for i, (target, png) in enumerate(zip(expected, result, strict=True)):
        with Image.open(io.BytesIO(base64.b64decode(png))) as capture:
            if out:
                capture.save(out / f'webgl-{i}.png')
            compare(target, capture.convert('RGB'), f'Web light {i}')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep reference and host PNGs in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-pbr-') as temp:
        check(Path(temp), args.out)
