"""Sculpt and paint Lake's bare arms: veins, tendons, knuckles, nails, hair, and what is on his hands after two hours at the table. Then write him for the game.

  blender -b --python arms.py -- WORK/table.blend OUTPUT WIDTH

Writes OUTPUT/face_lakearms.jpg and OUTPUT/relief_lakearms.jpg like sculpt.py, and OUTPUT/table.glb, table_mid.glb and table_far.glb.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from relief import *
from finish import colour, fewer, size, write

BLEND, OUT, WIDTH = sys.argv[sys.argv.index('--') + 1:]; WIDTH = int(WIDTH)
bpy.ops.wm.open_mainfile(filepath=BLEND)
rig = bpy.data.objects['Man']; arms = bpy.data.objects['arms']; Ground.tree = BVHTree.FromObject(arms, bpy.context.evaluated_depsgraph_get())
bone = {b.name: b.head_local.copy() for b in rig.data.bones}; FINGERS = ('index', 'middle', 'ring', 'pinky')


def unroll():
    """The unwrapping of the body scatters the forearms. Here each lies like a cut sleeve in a strip above the hands."""
    me = arms.data; uv = me.uv_layers[0].data; count = 0
    for s, x0 in (('r', .3600), ('l', .5642)):
        hand, elbow = bone[f'hand_{s}'], bone[f'lowerarm_{s}']; way = (elbow - hand).normalized(); long_ = (elbow - hand).length; side = way.cross(Vector((0, 0, 1))).normalized(); up = side.cross(way); off = []
        for f in me.polygons:
            if (me.vertices[f.vertices[0]].co.x > 0) != (s == 'l'): continue
            if all(.3595 < uv[i].uv.x < .7650 and .8017 < 1 - uv[i].uv.y < .9905 for i in f.loop_indices): continue
            off.append(f)
        # The cut runs along the underside. What lies above the hand's own part starts a little before the wrist.
        spin = lambda d: math.atan2(d.dot(side), d.dot(up)); along = [(me.vertices[v].co - hand).dot(way) for f in off for v in f.vertices]; low, high = min(along), max(along); print('PART strip', s, len(off), low, high, long_); count += len(off)
        for f in off:
            middle = spin(sum((me.vertices[v].co for v in f.vertices), Vector()) / len(f.vertices) - hand)
            for i, v in zip(f.loop_indices, f.vertices):
                d = me.vertices[v].co - hand; a = spin(d); a += math.tau * round((middle - a) / math.tau); uv[i].uv = (x0 + .1001 + a / math.tau * .1850, 1 - (.7100 + .0850 * (d.dot(way) - low) / (high - low)))


unroll()
sheet = Sheet(arms, .3600, .7644, .7083, .9900, WIDTH, WIDTH * 3 // 4); P = sheet.place[sheet.full]; N = sheet.facing[sheet.full]; N /= np.linalg.norm(N, axis=1, keepdims=True); say('texels', len(P))
unit = lambda v: v / np.linalg.norm(v); arr = lambda v: np.array(tuple(v), np.float32)
back, lines, nails, tips = {}, [], [], {}
for s in 'lr':
    across = bone[f'pinky_01_{s}'] - bone[f'index_01_{s}']; ahead = bone[f'middle_01_{s}'] - bone[f'hand_{s}']; b = across.cross(ahead).normalized()
    if b.dot(Vector((-1 if s == 'l' else 1, 0, -.3))) > 0: b.negate()
    back[s] = b


def lay(points): return line([tuple(p) for p in points])


for s in 'lr':
    r = np.random.default_rng(3 if s == 'l' else 4); b, hand, elbow = back[s], bone[f'hand_{s}'], bone[f'lowerarm_{s}']; fore = hand - elbow; flat = fore.cross(b).normalized(); up = lambda p, k=.03: p + b * k; loose = lambda k=.003: Vector(r.normal(0, k, 3))
    if (bone[f'index_01_{s}'] - hand).dot(flat) < 0: flat.negate()
    # Tendons fan out from the wrist to the knuckles, and veins cross them.
    for k, f in enumerate(FINGERS): lines.append((lay([up(hand + flat * (.006 - .004 * k)), up(hand.lerp(bone[f'{f}_01_{s}'], .5)), up(bone[f'{f}_01_{s}'].lerp(hand, .12))]), .0032, -.00105 * (1, 1, .8, .7)[k], .25, (.35, .15)))
    gaps = [bone[f'{a}_01_{s}'].lerp(bone[f'{c}_01_{s}'], .5) for a, c in zip(FINGERS, FINGERS[1:])]; mid = hand.lerp(bone[f'ring_01_{s}'], .42)
    for k, g in enumerate(gaps): lines.append((lay([up(g.lerp(hand, .10)), up(g.lerp(hand, .32) + loose(.002)), up(mid.lerp(g, .35) + flat * (.004 * (1 - k)) + loose(.0015)), up(mid + flat * (.007 * (1 - k)))]), .0016, -.00125, .2, (.2, .1)))
    lines.append((lay([up(mid + flat * .007), up(mid + loose(.002)), up(mid - flat * .010), up(hand.lerp(bone[f'pinky_01_{s}'], .30))]), .0016, -.00115, .2, (.1, .2)))
    for k, (a, c) in enumerate(((.012, .022), (-.004, .004), (-.018, -.012))): lines.append((lay([up(mid + flat * a * .8), up(hand - fore * .05 + flat * a + loose()), up(hand - fore * .22 + flat * (a + c) * .5 + loose(.005)), up(hand - fore * .42 + flat * c + loose(.005)), up(hand - fore * .62 + flat * c * 1.2 + loose(.006))], ), .0019, -.00095, .2, (.1, .35)))
    lines.append((lay([up(hand - fore * .20 + flat * .018), up(hand - fore * .30 + flat * .006), up(hand - fore * .40 - flat * .008)]), .0015, -.0007, .2, (.2, .3)))
    for f in FINGERS + ('thumb',):
        j = [bone[f'{f}_0{i}_{s}'] for i in (1, 2, 3)]; way = (j[2] - j[1]).normalized(); wide = .0085 if f != 'pinky' else .007
        out = b if f != 'thumb' else (b * .55 + flat * .85).normalized(); out = (out - way * out.dot(way)).normalized(); side = way.cross(out).normalized()
        hit = Ground.tree.ray_cast(j[2] + way * .06, -way, .06)[0]; tip = hit if hit is not None else j[2] + way * .022; tips[f'{f}_{s}'] = tip; top = Ground.tree.ray_cast(tip - way * .0085 + out * .03, -out, .05)[0] or tip
        nails.append((arr(top), arr(way), arr(side), .0072 if f != 'thumb' else .0085, (.0058 if f != 'pinky' else .0048) if f != 'thumb' else .0076))
        # Skin that folds over each joint from behind.
        for i, n, deep in ((1, 5, .00052), (2, 3, .00038)):
            for k in range(n): c = j[i] + way * ((k - (n - 1) / 2) * .0021 + r.normal(0, .0003)); lines.append((lay([c + side * wide * x * .8 + out * (.014 - .004 * abs(x)) + way * (.0012 * (1 - x * x) * (1 if k > n / 2 else -1)) for x in (-1, -.4, .3, 1)]), .00062, deep * r.uniform(.7, 1.1), .5, (.25, .25)))
        # And the crease of each joint inside.
        for i in (1, 2):
            for k in (0, 1): c = j[i] + way * (.0016 * k); lines.append((lay([c + side * wide * x - out * .014 for x in (-1, 0, 1)]), .0007, .0005, .4, (.15, .15)))
    a, p, w = bone[f'index_01_{s}'], bone[f'pinky_01_{s}'], bone[f'middle_01_{s}']
    for q in ([a - ahead * 0 + flat * .010 - b * .03, w.lerp(hand, .30) - b * .03, p.lerp(hand, .30) - flat * .004 - b * .03], [a.lerp(hand, .10) + flat * .010 - b * .03, w.lerp(hand, .45) - b * .03, p.lerp(hand, .60) - b * .03], [a.lerp(hand, .12) + flat * .010 - b * .03, w.lerp(hand, .60) + flat * .008 - b * .03, hand + ahead * 0 + flat * .010 - b * .03]): lines.append((lay(q), .0011, .0010, .4, (.12, .3)))
say('lines', len(lines))


def sculpt(p, fine): return sum(fold(p, c, w, d, l, e, seed=50 + k) for k, (c, w, d, l, e) in enumerate(lines) if fine or w > .0014)


left = P[:, 0] > 0; B = np.where(left[:, None], arr(back['l']), arr(back['r'])); dorsal = (N * B).sum(1); H = np.where(left[:, None], arr(bone['hand_l']), arr(bone['hand_r'])); F = np.where(left[:, None], unit(arr(bone['hand_l'] - bone['lowerarm_l'])), unit(arr(bone['hand_r'] - bone['lowerarm_r']))); past = ((P - H) * F).sum(1)
big = sculpt(P, True); say('folds')
tip_, joint_ = np.zeros(len(P), np.float32), np.zeros(len(P), np.float32)
for k, t in tips.items(): tip_ = np.maximum(tip_, blob(P, tuple(t), (.013,) * 3))
for s in 'lr':
    for f in FINGERS + ('thumb',):
        for i in (1, 2, 3): joint_ = np.maximum(joint_, blob(P, tuple(bone[f'{f}_0{i}_{s}'] + back[s] * .008), (.011,) * 3) * (1, .8, .6)[i - 1])
nail, edge, moon, under_ = [np.zeros(len(P), np.float32) for _ in range(4)]
for at, way, side, long_, wide in nails:
    d = P - at; u = d @ way / long_; v = d @ side / wide; out = np.cross(side, way); near = (np.abs(d @ out) < .006) & ((N @ out) * np.sign((N[np.argmin((d * d).sum(1))] @ out)) > .25); r = (np.abs(u) ** 3.2 + np.abs(v) ** 3.2) ** (1 / 3.2)
    nail = np.maximum(nail, near * ease(1.04, .95, r)); edge = np.maximum(edge, near * np.exp(-((r - 1.05) / .09) ** 2)); moon = np.maximum(moon, near * ease(.55, .40, np.hypot(u + 1.05, v * .8)) * ease(1.02, .9, r)); under_ = np.maximum(under_, near * np.exp(-((u - .90) / .10) ** 2) * (np.abs(v) < .92))
grain, pore = cells(P, .00085, 9), cells(P, .0013, 3); net = ease(0, .18, grain[:, 1] - grain[:, 0]) - 1; soft, lumps = layers(P, .0030, 3, 21), layers(P, .010, 3, 33)
crepe = np.minimum(0, .16 - np.abs(noise(P + .0006 * np.stack([soft, lumps, soft], 1), .0026, 83)))
height = big * (1 - nail) + (1 - nail) * (.000045 * net - .00005 * np.exp(-(pore[:, 0] / .28) ** 2) + .00006 * soft + .00010 * lumps - crepe * .00016 * (.4 + joint_ + .6 * (dorsal > 0))) + nail * (.00030 + .000012 * noise(P, .0012, 91)) - edge * .00030; say('relief')

patch, spots = layers(P, .022, 4, 101), layers(P, .006, 3, 107); hands = ease(-.035, .01, past)
c = np.tile(np.array([.500, .300, .210], np.float32), (len(P), 1)); c = mix(c, (.440, .215, .150), hands * (.55 + .25 * patch)); c = mix(c, (.480, .240, .180), (dorsal < 0) * hands * .6)
c *= (1 + .12 * patch + .06 * spots)[:, None]; c = mix(c, (.440, .130, .090), np.clip(joint_ * .75 + tip_ * .5, 0, 1) * (.7 + .4 * spots)); raised = np.clip(big / .0009, 0, 1) * (dorsal > 0); c = mix(c, (.270, .215, .190), raised * .34)
low = np.clip(-big / .0005, 0, 1); c = mix(c, (.215, .085, .058), low * .45); c *= (1 + .10 * net)[:, None]
age = cells(P, .0110, 131); c = mix(c, (.265, .130, .072), ease(.27, .12, age[:, 0] + .10 * spots) * (age[:, 2] > .55) * (dorsal > 0) * .5); freckle = cells(P, .0045, 137); c = mix(c, (.300, .145, .080), ease(.26, .10, freckle[:, 0]) * (freckle[:, 2] > .55) * (dorsal > -.2) * .38)
# An old scar on his left hand from a trap, and two fresh nicks.
for pts, w in (([bone['index_01_l'].lerp(bone['hand_l'], .3) + back['l'] * .03, bone['middle_01_l'].lerp(bone['hand_l'], .55) + back['l'] * .03, bone['ring_01_l'].lerp(bone['hand_l'], .65) + back['l'] * .03], .0016),): m = np.clip(-fold(P, lay(pts), w, 1.0, 0, (.1, .1)), 0, 1); c = mix(c, (.62, .44, .36), m * .7); height = height + .00025 * m
c = mix(c, (.56, .335, .265), nail * .9); c = mix(c, (.68, .50, .42), moon * .5); c = mix(c, (.60, .47, .36), nail * under_ * .4); c = mix(c, (.130, .045, .032), edge * .45)
# What the thing on the table left: green and nearly black, thin where it dried, thick between the fingers and under the nails.
wet = ease(.02, .62, .95 * tip_ + .34 * hands + .42 * layers(P, .016, 4, 201) + .22 * low - .18 + .15 * ease(.02, .09, past)); wet *= ease(-.03, .02, past + .03 * patch); run = ease(.35, .75, layers(P, .009, 3, 211)) * ease(-.16, -.02, past) * .5; wet = np.clip(np.maximum(wet, run), 0, 1); thick = ease(.55, .95, wet + .15 * spots)
c = c * (1 - wet[:, None] * np.array([.62, .30, .55], np.float32)); c = mix(c, (.018, .030, .014), thick * .86); c = mix(c, (.012, .016, .010), under_ * .92 + edge * wet * .7)
rough = .56 + .06 * spots - .10 * tip_ - .24 * nail - .34 * wet * ease(-.1, .4, layers(P, .007, 2, 221) + thick * .5) + .03 * net; say('colour')
sheet.colour(f'{OUT}/face_lakearms.jpg', c, (.46, .26, .18)); sheet.relief(f'{OUT}/relief_lakearms.jpg', height, rough)

# ---- The large forms go into the points. Blue says where hair grows: along the forearm and a little on the back of the hand.

m = arms.data; q = np.array([tuple(v.co) for v in m.vertices], np.float32)
for v, n, d in zip(m.vertices, [v.normal.copy() for v in m.vertices], sculpt(q, False)): v.co += n * float(d)
parts = [bpy.data.objects[n] for n in ('sweater', 'collar', 'apron', 'lower', 'arms', 'frame', 'lenses')]
colour(parts, rig, dict(sweater=('apron', 'arms'), apron=('sweater',), arms=('sweater',), lower=('apron',), collar=('sweater',)), ())
values = m.color_attributes['Color'].data
for v in m.vertices:
    s = 'l' if v.co.x > 0 else 'r'; way = (bone[f'hand_{s}'] - bone[f'lowerarm_{s}']).normalized(); t = (v.co - bone[f'hand_{s}']).dot(way); up = v.normal.dot(back[s]); values[v.index].color = (values[v.index].color[0], 0, float(ease(-.35, .5, up) * (ease(.03, -.05, t) + .30 * ease(.065, .03, t) * ease(-.05, .0, t))), 1)
write(OUT + '/table.glb', parts, False, rig)
MID = dict(sweater=9000, collar=900, apron=7000, lower=7000, arms=7000, frame=900, lenses=200); FAR = dict(sweater=1700, collar=200, apron=900, lower=1500, arms=1200, frame=200, lenses=60)
fewer(parts, lambda o: MID[o.name] / size(o)); write(OUT + '/table_mid.glb', parts, False, rig); fewer(parts, lambda o: FAR[o.name] / size(o)); write(OUT + '/table_far.glb', parts, False, rig); say('done')
