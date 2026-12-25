"""Sculpt and paint a face of our own: folds, bags, pores, veins and weather, all from numbers. No photograph and no scan goes in.

  blender -b --python sculpt.py -- NAME WIDTH WORK

Reads WORK/head_NAME.glb from faces.py. Every texel of the head's picture knows its place in space, so folds are lines on the face and not in the picture.
Writes bodies/face_NAME.jpg (colour), bodies/relief_NAME.jpg (slope along u and v, and roughness) and bodies/own_NAME.glb, the head with the large forms.
Units are metres, Z up, and he faces -Y.
"""
import math, os, sys
import bmesh
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from relief import *

NAME, WIDTH, WORK = sys.argv[sys.argv.index('--') + 1:][:3]; WIDTH = int(WIDTH)
HERE = os.path.dirname(os.path.abspath(__file__)) + '/bodies/'
# The part of the unwrapping that holds the head, as face.glsl reads it: left, right, and from the top.
X0, X1, Y0, Y1 = .63574, 1.0, .16992, .85596
HEIGHT = WIDTH * 2

# Who he is. lines, brow, eyes and cheek say how deep life has cut into him, compared with Lake, and tone is his skin against Lake's. frost is the side of the face that froze.
MEN = {
    'lake': {},
    # Twenty-four. Nothing has stayed in his face yet but sun and wind: freckles everywhere, a red nose, chapped lips.
    'gedney': dict(lines=.42, brow=.26, eyes=.55, cheek=.40, bags=.35, jowl=0, hump=0, veins=.5, spots=0, freckles=1.0, tone=(1.10, 1.04, .98), burn=.75, frost=-1, seed=11, pores=.8, soot=.5),
    # Twenty-three, and he has not slept. Smooth, pale, blue under the eyes.
    'danforth': dict(lines=.50, brow=.34, eyes=.50, cheek=.45, bags=.75, jowl=0, hump=0, veins=.15, spots=0, freckles=.10, tone=(1.10, 1.10, 1.12), burn=.38, frost=0, seed=23, pores=.7, blue=.8),
    # Fifty-four and dry: long thin lines and no fat to fill them.
    'dyer': dict(lines=1.0, brow=1.0, eyes=1.25, cheek=1.05, bags=1.0, jowl=.4, hump=.4, veins=.45, spots=1.0, freckles=.2, tone=(1.02, 1.02, 1.0), burn=.45, frost=0, seed=37, pores=.9),
    # Forty-five, an engineer who boxed: a scar through the brow, oil in the pores.
    'pabodie': dict(lines=.75, brow=.8, eyes=.85, cheek=.85, bags=.6, jowl=.3, hump=1.3, veins=.4, spots=.3, freckles=0, tone=(.88, .84, .80), burn=.45, frost=0, seed=41, pores=1.25, scar=1, soot=2.2),
    'old': dict(lines=1.35, brow=1.25, eyes=1.45, cheek=1.2, bags=1.3, jowl=1.2, hump=.3, veins=1.4, spots=1.6, freckles=.3, tone=(1.04, 1.0, .98), burn=.60, frost=-1, seed=53, pores=1.1),
    'broad': dict(lines=.7, brow=.7, eyes=.8, cheek=.8, bags=.8, jowl=.8, hump=.7, veins=1.0, spots=.4, freckles=.2, tone=(.98, .92, .88), burn=.62, frost=0, seed=67, pores=1.3),
    'dark': dict(lines=.6, brow=.7, eyes=.6, cheek=.75, bags=.6, jowl=.3, hump=.2, veins=0, spots=.2, freckles=0, tone=(.30, .235, .20), burn=.2, frost=0, seed=71, pores=1.1),
    'lean': dict(lines=.5, brow=.5, eyes=.65, cheek=.7, bags=.6, jowl=0, hump=.2, veins=.3, spots=.1, freckles=.3, tone=(1.04, 1.0, .96), burn=.55, frost=1, seed=83, pores=.9),
}
M = dict(lines=1.0, brow=1.0, eyes=1.0, cheek=1.0, bags=1.0, jowl=1.0, hump=1.0, veins=1.0, spots=1.0, freckles=0.0, tone=(1, 1, 1), burn=1.0, frost=1, seed=0, pores=1.0, scar=0, soot=1.0, blue=0.0) | MEN[NAME]


def load(name):
    was = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{WORK}/head_{name}.glb'); return {o.name.split('.')[0]: o for o in bpy.data.objects if o not in was and o.type == 'MESH'}


# Every head has the unwrapping of Lake's. So each place on a face is found on his, and all men share his landmarks: a fold belongs to the corner of the mouth wherever that is.
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
parts = load('lake'); skin = parts['skin']
Ground.hangs = True; Ground.tree = BVHTree.FromObject(skin, bpy.context.evaluated_depsgraph_get())


# ---- Lake: fifty, broad, out of doors all his life, three days without sleep

def folds():
    """Every line: curve, width, depth, height of its lips."""
    all_ = []
    kind = ['lines']; own = np.random.default_rng(900 + M['seed'])
    def add(points, wide, deep, lip=.35, ends=(.25, .35)):
        if M['seed']: n = own.normal(0, .0009, 2); points = [(*q[:-2], q[-2] + (n[0] if len(q) == 2 else 0), q[-1] + n[1]) for q in points]; deep = deep * own.uniform(.75, 1.2)
        all_.append((line(points), wide, deep * M[kind[0]], lip, ends))
    kind[0] = 'brow'
    # The brow: four long lines that never run straight, and short ones between them.
    for k, z in enumerate((1.7225, 1.7315, 1.7405, 1.7490)):
        w = (.050, .054, .049, .036)[k]; r = np.random.default_rng(40 + k); xs = np.linspace(-w, w * .94, 9)
        add([(x, z + .0032 * math.cos(x / w * 2.6) - .0022 + r.normal(0, .0006)) for x in xs], .0021, .00062 * (.8, 1.15, 1, .5)[k], .30, (.42, .42))
    add([(-.040, 1.7268), (-.022, 1.7276), (-.008, 1.7268)], .0007, .00030); add([(.012, 1.7362), (.028, 1.7368), (.041, 1.7352)], .0007, .00034); add([(-.030, 1.7452), (-.012, 1.7462), (.002, 1.7450)], .0007, .00028)
    # Between the brows: he has thought hard for thirty years.
    add([(-.0088, 1.6985), (-.0096, 1.7055), (-.0082, 1.7140), (-.0068, 1.7195)], .0019, .00068, .35, (.4, .6)); add([(.0078, 1.6990), (.0089, 1.7050), (.0080, 1.7115), (.0072, 1.7150)], .0018, .00054, .35, (.4, .6)); add([(.0012, 1.7030), (.0004, 1.7110)], .0008, .00035)
    for k, z in enumerate((1.6935, 1.6900, 1.6868)): add([(-.0095, z - .0010), (0, z + .0004), (.0092, z - .0012)], .0009, (.00060, .00042, .00028)[k], .4)
    for s in (1, -1):
        r = np.random.default_rng(60 + s)
        kind[0] = 'eyes'
        # Crow's feet: a fan from the corner of the eye to the temple.
        for k, a in enumerate((52, 33, 15, -4, -22, -40)):
            a = math.radians(a + r.normal(0, 3)); l = (.013, .020, .024, .025, .021, .015)[k] * r.uniform(.85, 1.15); x0, z0 = .0505 + .0012 * r.uniform(0, 1), 1.6885 - .0018 * (k - 2.5)
            add([(s * (x0 + l * t * math.cos(a) * .72), -.128 + .034 * t, z0 + l * t * math.sin(a) - .003 * t * t) for t in (0, .33, .66, 1)], .00085, .00072 * (.6, .9, 1, 1, .85, .6)[k], .5, (.15, .5))
        # The lid's fold, the rims of the bag below it, and thin lines where the cheek pushes up.
        add([(s * .0175, 1.6935), (s * .024, 1.6985), (s * .033, 1.7003), (s * .043, 1.6985), (s * .0515, 1.6925)], .0010, .00075, .3, (.2, .2))
        add([(s * .0165, 1.6838), (s * .022, 1.6782), (s * .031, 1.6745), (s * .041, 1.6758), (s * .0495, 1.6815)], .0016, .00105, .5, (.12, .4))
        add([(s * .0205, 1.6806), (s * .028, 1.6786), (s * .038, 1.6790), (s * .046, 1.6828)], .0008, .00040, .4); add([(s * .0235, 1.6720), (s * .033, 1.6690), (s * .044, 1.6712), (s * .053, 1.6765)], .0010, .00036, .4)
        kind[0] = 'cheek'
        # From the wing of the nose to the corner of the mouth, and on down.
        add([(s * .0242, 1.6550), (s * .0268, 1.6485), (s * .0304, 1.6400), (s * .0336, 1.6300), (s * .0348, 1.6205), (s * .0338, 1.6120)], .0023, .00200, .55, (.10, .45))
        add([(s * .0275, 1.6185), (s * .0290, 1.6110), (s * .0288, 1.6010)], .0014, .00085, .4)
        kind[0] = 'lines'
        # Long creases in the cheek, and one before the ear.
        add([(s * .0445, 1.6560), (s * .0480, 1.6430), (s * .0482, 1.6290), (s * .0455, 1.6160)], .0016, .00036, .5); add([(s * .0560, 1.6640), (s * .0585, 1.6510), (s * .0575, 1.6380)], .0012, .00020, .5)
        add([(s * .0735, -.075, 1.690), (s * .0750, -.076, 1.675), (s * .0745, -.078, 1.655), (s * .072, -.080, 1.635)], .0011, .00060, .4)
        # The wing of the nose sets itself off.
        all_.append((line([(s * .0150, 1.6610), (s * .0196, 1.6580), (s * .0224, 1.6525), (s * .0218, 1.6455)]), .0014, .00018 + .00034 * M['lines'], .2, (.25, .35)))
    # The chin's fold, and rings around the neck.
    add([(-.016, 1.6050), (0, 1.6066), (.016, 1.6048)], .0022, .0009, .3, (.3, .3))
    if M['scar']: all_.append((line([(-.0275, 1.7185), (-.0300, 1.7110), (-.0335, 1.7020), (-.0345, 1.6990)]), .0011, .00095, .7, (.2, .2)))
    return all_


def sculpt(p, fine):
    """How far the skin stands out at each place. Without fine it holds only what the points of the mesh can carry."""
    x, y, z = p.T; a = np.abs(x); h = np.zeros(len(p), np.float32)
    for s in (1, -1):
        # Heavy bags, the ball of the cheek above the fold, a slack jowl, a bone at the brow.
        h += .0021 * M['bags'] * blob(p, onto(s * .032, 1.6800), (.0135, .02, .0042)) + .0019 * M['cheek'] * blob(p, onto(s * .036, 1.6545), (.013, .02, .012)) + .0022 * M['jowl'] * blob(p, onto(s * .045, 1.6080), (.012, .02, .013))
        h += .0026 * min(1, M['lines'] + .1) * blob(p, onto(s * .031, 1.7060), (.019, .02, .0058))
        h += .0012 * blob(p, onto(s * .0105, 1.6975), (.005, .02, .007)) + .0009 * blob(p, onto(s * .034, 1.6960), (.013, .02, .0035))
    # A nose that was broken once: a hump to the left of the middle, and a thick, uneven tip.
    h += .0017 * M['hump'] * blob(p, onto(.0014, 1.6755), (.0058, .02, .0075)) + .0008 * blob(p, onto(-.0042, 1.6520), (.0042, .01, .0045)) + .0010 * blob(p, onto(.0045, 1.6530), (.0042, .01, .0042)) - .0006 * blob(p, onto(.0004, 1.6545), (.0012, .01, .005))
    h += .0008 * layers(p, .035, 2, 5 + M['seed'])
    lines = LINES if fine else [l for l in LINES if l[1] >= .0013]
    for k, (curve, wide, deep, lip, ends) in enumerate(lines): h += fold(p, curve, wide * (1 if fine else 1.4), deep * (1 if fine else .8), lip, ends, seed=90 + k)
    return h


LINES = folds()
say('lines', len(LINES))

# ---- Where every texel is

sheet = Sheet(skin, X0, X1, Y0, Y1, WIDTH, HEIGHT)
P = sheet.place[sheet.full]; x, y, z = P.T; a = np.abs(x)
say('texels', sheet.full.mean(), len(P))

# ---- The relief

big = sculpt(P, True); say('folds')
near = lambda at, size: blob(P, at, size)
nose = np.clip(near(onto(0, 1.653), (.019, .03, .015)) + near(onto(0, 1.675), (.010, .02, .016)), 0, 1); half = .0276; over = z - (1.6206 - .0003 * np.exp(-(x / .0060) ** 2) + .0007 * np.exp(-((a - .0110) / .0060) ** 2) - .0011 * np.minimum(a / half, 1.15) ** 2.4); bow = np.clip(1 - (a / half) ** 2, 1e-4, 1) ** .72; lips = ease(1.22, .58, np.abs(over) / (bow * np.where(over > 0, .0077 * (1 - .12 * np.exp(-(a / .0040) ** 2)), .0112)) + .10 * noise(P, .0021, 77)) * (y < -.130) * (a < half)
cheeks = np.clip(sum(near(onto(s * .040, 1.664), (.020, .03, .018)) for s in (1, -1)), 0, 1); lid = np.clip(sum(np.exp(-(((x - s * .0325) / .0225) ** 2 + ((z - 1.6895) / .0125) ** 2) ** 2) for s in (1, -1)), 0, 1) * (y < -.12)
ears = (np.nonzero(sheet.full)[1] > .862 * WIDTH).astype(np.float32); front = ease(-.06, -.11, y)
pore = cells(P, .00095, 3); deep_ = np.exp(-(pore[:, 0] / .30) ** 2) * (.35 + .9 * pore[:, 2]) * np.clip(.35 + .9 * nose + .75 * cheeks + .25 * front, 0, 1.3) * (1 - lips) * (1 - .85 * lid)
grain = cells(P, .00052, 9); net = ease(.0, .16, grain[:, 1] - grain[:, 0]) - 1; say('pores')
soft = layers(P, .0028, 3, 21); lumps = layers(P, .009, 3, 33)
crack = noise(P, .0011, 71, (1, 1, .16)) * .6 + noise(P, .0006, 72, (1, 1, .2)) * .4; split = np.minimum(0, .25 - np.abs(noise(P, .0032, 73, (1, 1, .12))) * 3)
fine = -.000085 * M['pores'] * deep_ + .000020 * net * (1 - lips) + .000050 * soft + .00011 * lumps * (1 - lid) + lips * (.00010 * crack)
fine += .00004 * noise(P, .0009, 81, (.25, 1, 1)) * lid
# Thin crossing lines, as in old leather: around the eyes, on the cheeks and the brow.
crepe = lambda size, seed, way: np.minimum(0, .16 - np.abs(noise(P + .0006 * np.stack([soft, lumps, soft], 1), size, seed, way))) * 1.4
eye = np.clip(sum(np.exp(-(((x - s * .040) / .030) ** 2 + ((z - 1.6830) / .020) ** 2) ** 2) for s in (1, -1)), 0, 1) * (y < -.09)
fine += (-crepe(.0024, 83, (.42, .6, 1)) - crepe(.0021, 85, (1, .6, .45)) - .6) * .000060 * (.25 + 1.2 * eye + .5 * cheeks) * min(1.2, .3 + .7 * M['eyes']) * (1 - lips)
height = big + fine


say('relief')

# ---- The colour. Numbers are linear.


patch = layers(P, .022, 4, 101 + M['seed']); spots = layers(P, .006, 3, 107 + M['seed'])
c = np.tile(np.array([.475, .270, .185], np.float32), (len(P), 1))
c = mix(c, (.520, .330, .215), ease(1.705, 1.735, z) * .55); c = mix(c, (.400, .215, .150), ease(1.605, 1.580, z) * .5)
c *= (1 + .10 * patch + .07 * spots)[:, None] * (1 + np.array([-.02, .05, .07], np.float32) * layers(P, .012, 3, 113)[:, None])
# Weeks of wind and glare: burnt below the goggles, pale where they sat.
goggles = np.clip(sum(np.exp(-(((x - s * .034) / .0315) ** 2 + ((z - 1.6885) / .0235) ** 2) ** 4) for s in (1, -1)) + np.exp(-((z - 1.6890) / .0085) ** 4) * (a < .03), 0, 1) * ease(-.088, -.104, y); strap = np.exp(-((z - 1.6930) / .0095) ** 4) * ease(-.108, -.090, y) * ease(-.02, -.035, y)
burn = front * (1 - goggles) * (.40 + .30 * cheeks + .45 * nose + .25 * patch + .2 * near(onto(0, 1.722), (.05, .05, .012))) + .3 * ears
c = mix(c, (.430, .135, .085), np.clip(burn * .85 * M['burn'], 0, .95)); c = mix(c, (.560, .390, .290), np.maximum(goggles, .8 * strap) * .42 * min(1, M['burn']))
c = mix(c, (.330, .125, .105), lid * .42 + sum(near(onto(s * .031, 1.679), (.013, .02, .0045)) for s in (1, -1)) * .55); c = mix(c, (.42, .10, .075), np.clip(sum(np.exp(-((np.hypot((x - s * .033) / .0178, (z - 1.6893) / .0068) - 1) / .13) ** 2) for s in (1, -1)), 0, 1) * (y < -.13) * .75)
c = mix(c, (.460, .150, .105), ears * .6)
# Small veins on nose and cheeks, spots of age on brow and temples, two moles, and skin that froze and peeled on the left cheekbone.
vein = ease(.085, .0, np.abs(noise(P + .0012 * np.stack([noise(P, .003, 121), noise(P, .003, 122), noise(P, .003, 123)], 1), .0052, 125))) * ease(.05, .45, layers(P, .013, 2, 127)); c = mix(c, (.40, .060, .050), vein * np.clip(nose * .8 + cheeks * .7, 0, 1) * min(.8, .60 * M['veins']))
age = cells(P, .0125, 131); c = mix(c, (.235, .115, .062), ease(.26, .12, age[:, 0] + .10 * spots) * (age[:, 2] > .62) * ease(1.700, 1.72, z) * min(.8, .55 * M['spots'])); freckle = cells(P, .0042, 137); c = mix(c, (.270, .125, .070), ease(.24, .10, freckle[:, 0]) * (freckle[:, 2] > .70) * front * .32)
if M['blue']: c = mix(c, (.235, .165, .190), sum(near(onto(s * .030, 1.6785), (.0145, .02, .0062)) for s in (1, -1)) * .55 * M['blue'])
if M['freckles']:
    # Freckles: thick on nose and cheeks, thinner up to the hair, never two of one size.
    where = np.clip(front * (.30 + .75 * nose + .85 * cheeks + .30 * ease(1.70, 1.73, z)) + .25 * ears, 0, 1) * (1 - lips)
    for size, seed, dark in ((.0058, 301, .62), (.0040, 303, .62), (.0027, 305, .50)): f = cells(P + .0004 * np.stack([soft, lumps, spots], 1), size, seed); c = mix(c, (.235, .088, .034), ease(.50, .30, f[:, 0] + .30 * (1 - f[:, 2]) + .10 * soft) * (f[:, 2] < where * (.35 + .75 * M['freckles'])) * dark * min(1, .4 + M['freckles']))
for at, size in ((onto(.0365, 1.6500), .0012), (onto(-.0245, 1.7305), .0009)) if not M['seed'] else [(onto(*np.random.default_rng(M['seed']).uniform((.024, 1.630), (.050, 1.668))), .0009)]: d = np.linalg.norm(P - np.array(tuple(at)), axis=1); c = mix(c, (.090, .040, .025), ease(size * 1.3, size * .7, d))
frozen = ease(.45, .75, near(onto(.0475 * (M['frost'] or 1), 1.6675), (.0095, .02, .0065)) + .35 * spots) * abs(M['frost']); c = mix(c, (.250, .060, .055), frozen * .65); peel = ease(.05, .2, layers(P, .0021, 2, 141)) * frozen; c = mix(c, (.60, .42, .33), peel * .5)
# Lips: dry, cracked, darker in the splits.
c = mix(c, (.365, .125, .105), lips * .85); c = mix(c, (.55, .36, .29), lips * ease(.15, .5, layers(P, .0016, 2, 151)) * .35); c = mix(c, (.150, .020, .016), lips * ease(.10, .0, np.abs(noise(P, .0042, 153, (1, 1, .10)))) * ease(.2, .5, noise(P, .008, 155)) * .8)
# Dirt and blood sit in the folds and pores.
low = np.clip(-(big - .0004) / .0011, 0, 1); c *= (1 - .42 * low * (1 - lips))[:, None]; c = mix(c, (.20, .070, .045), low * .28); c *= (1 - .30 * np.clip(deep_, 0, 1))[:, None]; c *= (1 + .10 * net)[:, None]
soot = .7 * ease(.25, .8, layers(P, .018, 4, 161) + .25 * near(onto(-.040, 1.715), (.03, .05, .02))) * .22 * M['soot']; c = mix(c, (.060, .050, .042), soot)
c = c * np.array(M['tone'], np.float32)
if M['seed']: c = mix(c, np.repeat(c.mean(1, keepdims=True), 3, 1), np.full(len(c), .14, np.float32))
# Oil on nose and brow, dry cheeks, wet rims of the eyes.
rough = .60 - .13 * nose - .07 * near(onto(0, 1.728), (.035, .05, .022)) + .05 * cheeks + .07 * spots + .10 * peel + .05 * deep_ - .06 * lips - .22 * np.clip(sum(np.exp(-((np.hypot((x - s * .033) / .0165, (z - 1.6893) / .0062) - 1) / .10) ** 2) for s in (1, -1)), 0, 1) * (y < -.13) + .03 * net
say('colour')


# Whatever has no place in this picture is the inside of the mouth: dark and red.
sheet.colour(f'{HERE}face_{NAME}.jpg', c, (.10, .018, .015)); sheet.relief(f'{HERE}relief_{NAME}.jpg', height, rough)

# ---- The eyes: tired, with fibres that run to the pupil, and red threads from the corners. Lake's run also makes the four that the others share.

EYES = {'lake': ((.115, .165, .175), (.205, .135, .055), .62), 'blue': ((.100, .145, .185), (.165, .165, .135), .45), 'grey': ((.150, .170, .175), (.150, .130, .090), .70), 'green': ((.115, .150, .075), (.190, .110, .035), .50), 'brown': ((.085, .040, .017), (.120, .055, .018), .50)}
ball = parts['eyes']; eye_ = Sheet(ball, 0, 1, 0, 1, 512, 512); P = eye_.place[eye_.full]; middle = np.array([(np.array([tuple(ball.matrix_world @ v.co) for v in ball.data.vertices if v.co.x > 0]).min(0) + np.array([tuple(ball.matrix_world @ v.co) for v in ball.data.vertices if v.co.x > 0]).max(0)) / 2], np.float32)[0]
d = np.stack([np.abs(P[:, 0]) - middle[0], P[:, 1] - middle[1], P[:, 2] - middle[2]], 1); d /= np.linalg.norm(d, axis=1, keepdims=True); off = np.arccos(np.clip(-d[:, 1], -1, 1)); round_ = np.arctan2(d[:, 2], d[:, 0]); ring = np.stack([np.cos(round_), np.sin(round_), off * .35], 1).astype(np.float32)
for of, (outer, inner, red) in EYES.items() if NAME == 'lake' else ():
    c = np.tile(np.array([.56, .50, .43], np.float32), (len(P), 1)); c = mix(c, (.55, .36, .24), ease(.75, 1.3, off) * .7); vein = ease(.10, 0, np.abs(noise(ring + .06 * noise(ring, .10, 5)[:, None], .16, 7, (1, 1, .5)))) * ease(.55, 1.0, off); c = mix(c, (.42, .055, .040), vein * red)
    fibre = .6 * noise(ring, .055, 11, (1, 1, .25)) + .4 * noise(ring, .025, 13, (1, 1, .3)); iris = np.tile(np.array(outer, np.float32), (len(P), 1)) * (1 + .75 * fibre)[:, None]; iris = mix(iris, inner, ease(.30, .19, off + .03 * fibre) * .75); iris *= (.35 + .65 * ease(.49, .41, off))[:, None]; c = mix(c, iris, ease(.505, .465, off)); c = mix(c, (.004, .004, .004), ease(.172, .150, off + .006 * fibre))
    eye_.colour(f'{HERE}eyes_{of}.jpg', c, (.5, .3, .22), 93)

# ---- Teeth of men who drink tea and smoke: ivory, brown at the necks, wet gums

if NAME == 'lake':
    o = parts['teeth']; mouth = Sheet(o, 0, 1, 0, 1, 512, 512); m = o.data; near_ = {}; tie = list(range(len(m.vertices)))
    def top(i):
        while tie[i] != i: tie[i] = tie[tie[i]]; i = tie[i]
        return i
    # Points of one tooth hang together, also where the unwrapping cuts it.
    for v in m.vertices: k = tuple(round(x, 5) for x in v.co); tie[top(v.index)] = top(near_.setdefault(k, v.index))
    for e in m.edges: tie[top(e.vertices[0])] = top(e.vertices[1])
    size = {}
    for v in m.vertices: size.setdefault(top(v.index), []).append(v.index)
    crowns = o.copy(); crowns.data = m.copy(); bpy.context.scene.collection.objects.link(crowns); b = bmesh.new(); b.from_mesh(crowns.data); b.verts.ensure_lookup_table()
    bmesh.ops.delete(b, geom=[b.verts[i] for k in size.values() if len(k) > 200 for i in k], context='VERTS'); b.to_mesh(crowns.data); b.free(); tooth = Sheet(crowns, 0, 1, 0, 1, 512, 512).full
    P = mouth.place[mouth.full]; on = tooth[mouth.full]; n1, n2 = layers(P, .003, 3, 501), layers(P, .0012, 2, 503)
    # How far each place of a tooth is from its cutting edge: the upper row ends below, the lower above.
    edge = np.zeros(len(P), np.float32)
    for k in size.values():
        if len(k) > 200: continue
        q = np.array([tuple(o.matrix_world @ m.vertices[i].co) for i in k]); lo, hi = q.min(0), q.max(0); of = on & np.all((P > lo - 1e-5) & (P < hi + 1e-5), axis=1); upper = hi[2] > 1.6240; t = (P[:, 2] - lo[2]) / (hi[2] - lo[2]); edge[of] = (t if upper else 1 - t)[of]
    white = mix(np.tile(np.array([.44, .36, .235], np.float32), (len(P), 1)) * (1 + .12 * n1 + .05 * n2)[:, None], (.50, .46, .38), ease(.35, .0, edge) * .5); white = mix(white, (.150, .080, .032), ease(.45, .95, edge + .16 * n1) * .75)
    gum = np.tile(np.array([.200, .040, .036], np.float32), (len(P), 1)) * (1 + .25 * n1)[:, None]
    mouth.colour(f'{HERE}teeth.jpg', np.where(on[:, None], white, gum), (.06, .012, .010), 92); bpy.data.objects.remove(crowns)

# ---- The large forms go into the points of the head

def spots(o):
    """Where each point lies in the unwrapping."""
    uv = {}; layer = o.data.uv_layers[0].data
    for l in o.data.loops: uv.setdefault(l.vertex_index, layer[l.index].uv)
    return [Vector((*uv[i], 0)) if i in uv else None for i in range(len(o.data.vertices))]


def lakes(theirs, o):
    """For each point of a head the same point on Lake's."""
    from mathutils.kdtree import KDTree
    tree = KDTree(len(theirs.data.vertices))
    for i, q in enumerate(spots(theirs)):
        if q is not None: tree.insert(q, i)
    tree.balance(); return np.array([tuple(theirs.matrix_world @ theirs.data.vertices[tree.find(q)[1]].co) for q in spots(o)], np.float32)


own = load(NAME) if NAME != 'lake' else parts
for part in ('skin', 'far'):
    o = own[part]; theirs = parts[part]; m = o.data; inv = o.matrix_world.inverted(); q = lakes(theirs, o); out = sculpt(q, False); turn = o.matrix_world.to_3x3()
    ns = [(turn @ v.normal).normalized() for v in m.vertices]
    for v, n, d in zip(m.vertices, ns, out):
        # Nothing inside the mouth moves.
        v.co = inv @ (o.matrix_world @ v.co + n * float(d))
    m.update()
if own is not parts:
    # Lake leaves, and his rig with him.
    for o in list(bpy.data.objects):
        if o not in own.values() and o.type == 'MESH' or o.type == 'ARMATURE' and o not in {q.find_armature() for q in own.values()}: bpy.data.objects.remove(o)
rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); bpy.ops.object.select_all(action='DESELECT'); rig.select_set(True)
for o in own.values():
    if o.name.split('.')[0] in ('skin', 'far', 'scalp', 'eyes', 'teeth', 'brows', 'lashes'): o.select_set(True); o.name = o.data.name = o.name.split('.')[0]
bpy.ops.export_scene.gltf(filepath=f'{HERE}own_{NAME}.glb', export_format='GLB', use_selection=True, export_animations=False, export_vertex_color='ACTIVE', export_active_vertex_color_when_no_material=True, export_materials='EXPORT', export_image_format='NONE', export_tangents=False, export_morph=True, export_morph_normal=False, export_all_influences=False, export_yup=True, export_apply=False)
say('done')
