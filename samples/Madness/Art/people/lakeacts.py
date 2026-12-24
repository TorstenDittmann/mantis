"""What Lake does at the dissecting table, all keyed by us: cutting, asking for the lamp, tugging at the hide, marvelling, looking up, wiping his brow, and going still.

  blender -b --python lakeacts.py -- WORK/table.blend OUTPUT

Writes OUTPUT/lake_acts.glb with the clips and the two tools in his hands. Every channel has its own keys, and the head comes a little after the hands.
"""
import os, sys
import bpy
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
BLEND, OUT = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=BLEND)
from pose import *
from mathutils import noise
import finish, math

# ---- Channels. Each holds numbers over time, in seconds, and runs softly through them.

PEN, PINCH, OPEN, FIST = (.27, .42, 1.12, 1.30), (.33, .50, 1.10, 1.28), (.22, .25, .32, .42), (1.25, 1.35, 1.4, 1.4)
# How he stands over his work: hips, lean, twist, nod of the head, turn and tilt of the head, shoulders. Then each hand: place, where the fingers point, where the palm looks, curls, thumb.
BASE = dict(hips=(0, .945, -.02), lean=.34, twist=0, nod=.62, turn=0, tilt=0, shrug=0,
            l=(.125, 1.155, .440), lway=(-.62, -.42, .70), lface=(-.45, -.80, -.25), lcurl=PINCH, lthumb=.30, lpinch=1.0,
            r=(-.085, 1.165, .430), rway=(.55, -.45, .72), rface=(.45, -.80, -.30), rcurl=PEN, rthumb=.30, rpinch=1.0)
LATE = dict(nod=.10, turn=.07, tilt=.12, lean=.03, hips=.0)


def lerp(a, b, t): return tuple(x + (y - x) * t for x, y in zip(a, b)) if isinstance(a, (tuple, list)) else a + (b - a) * t


def add(a, b, k=1): return tuple(x + y * k for x, y in zip(a, b)) if isinstance(a, (tuple, list)) else a + b * k


def run(keys, t, length, around):
    """A value from keys [(seconds, value, ...)]. Between two keys it eases in and out, so that a hand rests where it arrives."""
    if len(keys) == 1: return keys[0][1]
    if around: t %= length; keys = [(keys[-1][0] - length, keys[-1][1])] + keys + [(keys[0][0] + length, keys[0][1])]
    if t <= keys[0][0]: return keys[0][1]
    for (a, x), (b, y) in zip(keys, keys[1:]):
        if t <= b: u = (t - a) / (b - a); return lerp(x, y, u * u * u * (u * (u * 6 - 15) + 10) * .55 + u * u * (3 - 2 * u) * .45)
    return keys[-1][1]


def play(channels, seconds, around=True, live=1.0, extra=None):
    """Poses of a clip. Breath and small unrest go over everything, and end as they begin when the clip repeats."""
    tracks = {k: [(0, v)] for k, v in BASE.items()}; tracks.update(channels); n = round(seconds * RATE); out = []
    for i in range(n + 1):
        t = i / n * seconds; v = {k: run(tr, t - LATE.get(k, 0), seconds, around) for k, tr in tracks.items()}; u = i / n; breaths = max(1, round(seconds / 3.6)); breath = math.sin(TAU * u * breaths)
        r = lambda seed, size: size * live * (math.sin(TAU * u + seed) + .7 * math.sin(TAU * 2 * u + seed * 2.3) + .5 * math.sin(TAU * 3 * u + seed * 4.1)) / 2
        if extra: extra(v, t, u)
        p = stand(add(v['hips'], (r(1, .006), .003 * breath, r(2, .005))), v['lean'] + .012 * breath + r(3, .008), v['twist'] + r(4, .012), v['nod'] + r(5, .018), left=(.17, .06), right=(-.18, .14), splay=.55)
        p.spin('neck_01', Quaternion((0, 0, 1), (v['turn'] + r(6, .02)) * .45) @ Quaternion((0, 1, 0), (v['tilt'] + r(7, .012)) * .4)); p.spin(HEAD, Quaternion((0, 0, 1), (v['turn'] + r(6, .02)) * .55) @ Quaternion((0, 1, 0), (v['tilt'] + r(7, .012)) * .6))
        for s, side in (('l', 1), ('r', -1)): p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * (v['shrug'] + .012 * breath)))
        hand(p, 'l', add(v['l'], (r(8, .002), .0025 * breath, r(9, .002))), v['lway'], v['lface'], v['lcurl'], (.95, -.75, -.30), v['lthumb'])
        hand(p, 'r', add(v['r'], (r(10, .0012), .0020 * breath, r(11, .0012))), v['rway'], v['rface'], v['rcurl'], (-.95, -.75, -.30), v['rthumb'])
        for s in 'lr':
            if v[s + 'pinch'] > .01: pinch(p, s, v[s + 'pinch'])
        out.append(p)
    if around: out[-1] = out[0]
    return out, seconds


B = BASE; clips = {}
off = lambda k, d: add(B[k], d)
# Two long cuts and a short one. The left hand holds the hide up and gives way as it parts. He bends closer at the end of each cut.
clips['lake-cut'] = play(dict(
    r=[(0, off('r', (-.055, .012, .060))), (.35, off('r', (-.060, -.010, .066))), (1.75, off('r', (.045, -.014, -.012))), (2.05, off('r', (.040, .030, -.020))), (2.75, off('r', (-.040, .026, .040))), (3.05, off('r', (-.046, -.010, .044))), (4.05, off('r', (.050, -.014, -.004))), (4.35, off('r', (.040, .034, .0))), (4.95, off('r', (.010, .010, .028))), (5.15, off('r', (.008, -.012, .026))), (5.65, off('r', (.052, -.014, .012))), (6.1, off('r', (.0, .040, .030)))],
    rway=[(0, B['rway']), (1.75, (.70, -.35, .62)), (3.05, B['rway']), (4.05, (.70, -.35, .62)), (5.2, B['rway'])],
    l=[(0, B['l']), (1.6, off('l', (.012, .016, .0))), (2.4, off('l', (.010, .006, -.010))), (3.9, off('l', (.026, .030, -.012))), (4.6, off('l', (.006, .010, .0))), (5.7, off('l', (.016, .020, .004)))],
    nod=[(0, .60), (1.7, .70), (2.5, .60), (4.0, .74), (5.0, .62)], tilt=[(0, .04), (1.6, .13), (2.7, .0), (4.0, -.10), (5.4, .03)], turn=[(0, -.04), (1.7, .06), (3.0, -.05), (4.1, .07), (5.2, .0)], lean=[(0, .34), (1.7, .39), (2.6, .34), (4.0, .41), (5.2, .35)]), 6.4)
# "Nearer with the lamp": he does not look up at once. Two fingers call the light, and then he shows it where to go.
clips['lake-lamp'] = play(dict(
    l=[(0, B['l']), (.45, (.235, 1.235, .455)), (.80, (.215, 1.250, .410)), (1.05, (.240, 1.240, .455)), (1.35, (.210, 1.250, .405)), (1.75, (.150, 1.225, .470)), (2.3, (.140, 1.200, .480)), (3.0, B['l'])],
    lway=[(0, B['lway']), (.45, (.10, .55, .85)), (.80, (-.15, .75, .55)), (1.05, (.10, .55, .85)), (1.35, (-.15, .75, .55)), (1.8, (-.55, -.25, .80)), (2.3, (-.55, -.30, .80)), (3.0, B['lway'])],
    lface=[(0, B['lface']), (.45, (-.20, .75, -.65)), (1.35, (-.20, .65, -.75)), (1.8, (-.20, -.95, .0)), (3.0, B['lface'])], lcurl=[(0, PINCH), (.45, OPEN), (.80, (.9, .95, 1.0, 1.1)), (1.05, OPEN), (1.35, (.9, .95, 1.0, 1.1)), (1.8, (.10, .75, 1.1, 1.2)), (2.4, (.12, .75, 1.1, 1.2)), (3.0, PINCH)], lpinch=[(0, 1.0), (.4, 0.0), (2.5, 0.0), (3.0, 1.0)],
    nod=[(0, .62), (.7, .58), (1.0, .22), (1.6, .24), (2.1, .62), (3.0, .64)], turn=[(0, 0), (.7, .05), (1.0, .28), (1.6, .26), (2.1, .04), (3.0, 0)], twist=[(0, 0), (.6, .06), (1.5, .08), (2.4, 0)]), 3.2, False)
# "Tough as leather": the hide will not come. He sets his feet, pulls three times, and it gives.
def strain(v, t, u):
    k = max(0, math.sin(math.pi * min(1, max(0, (t - .7) / 2.3)))) * .0035; v['l'] = add(v['l'], (k * math.sin(t * 71), k * math.sin(t * 83 + 1), 0)); v['turn'] += k * 3 * math.sin(t * 64)
clips['lake-tug'] = play(dict(
    l=[(0, B['l']), (.5, off('l', (.0, -.012, .020))), (1.0, off('l', (.045, .050, -.045))), (1.3, off('l', (.036, .036, -.032))), (1.75, off('l', (.060, .066, -.065))), (2.0, off('l', (.050, .054, -.052))), (2.45, off('l', (.078, .086, -.085))), (2.62, off('l', (.120, .135, -.130))), (3.1, off('l', (.090, .085, -.080))), (4.2, B['l'])],
    r=[(0, B['r']), (.6, off('r', (.02, .015, .045))), (2.5, off('r', (.0, .010, .055))), (2.7, off('r', (-.030, .045, .030))), (4.2, B['r'])], lcurl=[(0, PINCH), (.5, (1.0, 1.05, 1.15, 1.2)), (3.2, (1.0, 1.05, 1.15, 1.2)), (4.2, PINCH)],
    lean=[(0, .34), (.6, .42), (1.0, .26), (1.35, .30), (1.75, .20), (2.05, .24), (2.45, .15), (2.65, .04), (3.2, .22), (4.2, .34)], shrug=[(0, 0), (.9, .14), (2.5, .20), (2.8, .04), (4.2, 0)], twist=[(0, 0), (1.0, .12), (2.5, .20), (2.65, .28), (3.4, .06), (4.2, 0)],
    nod=[(0, .62), (1.0, .52), (2.4, .40), (2.7, .18), (3.3, .55), (4.2, .62)], hips=[(0, B['hips']), (.8, (.0, .930, -.02)), (2.45, (.012, .925, -.06)), (2.7, (.015, .945, -.09)), (3.5, B['hips'])]), 4.4, False, 1, strain)
# "Five lobes. Nerves everywhere": the knife is forgotten. Something hangs from the forceps, and he turns his head around it.
clips['lake-marvel'] = play(dict(
    l=[(0, off('l', (-.050, .060, .010))), (2.2, off('l', (-.048, .092, .000))), (4.4, off('l', (-.056, .074, .012)))], lway=[(0, (-.62, -.30, .72)), (2.4, (-.70, -.15, .70)), (4.6, (-.60, -.28, .74))], r=[(0, off('r', (-.060, .030, -.040))), (3.2, off('r', (-.052, .046, -.034)))],
    lean=[(0, .40), (2.5, .46), (5.0, .42)], nod=[(0, .56), (2.4, .50), (5.0, .58)], turn=[(0, .16), (2.6, -.10), (5.2, .14)], tilt=[(0, .16), (2.4, -.18), (5.0, .10)], hips=[(0, (.0, .935, .0)), (3.0, (.015, .930, .01))]), 6.6, True, .8)
# He straightens and looks across the table, hands held away from himself as a surgeon does.
clips['lake-look'] = play(dict(
    hips=[(0, (0, .968, -.045)), (3.0, (.012, .968, -.045))], lean=[(0, .07), (2.6, .10)], nod=[(0, .10), (2.4, .06), (3.6, .13)], turn=[(0, 0), (2.2, .05)], tilt=[(0, .03), (2.6, -.05)],
    l=[(0, (.165, 1.165, .330)), (2.7, (.170, 1.180, .335))], lway=[(0, (-.42, .45, .80))], lface=[(0, (-.75, -.15, -.40))], lcurl=[(0, (.55, .70, .85, .95))], lpinch=[(0, .9)], r=[(0, (-.170, 1.150, .330)), (2.4, (-.165, 1.160, .325))], rway=[(0, (.42, .30, .85))], rface=[(0, (.75, -.25, -.40))]), 5.2, True, .9)
# Sweat and tiredness: the back of the right forearm goes over his brow, because the hand is not clean. Then he sets to work again.
clips['lake-wipe'] = play(dict(
    r=[(0, B['r']), (.55, (-.10, 1.330, .260)), (.95, (.120, 1.640, .165)), (1.55, (-.060, 1.655, .185)), (2.2, (-.13, 1.300, .300)), (3.0, B['r'])], rway=[(0, B['rway']), (.55, (.65, .55, .40)), (.95, (.93, .20, -.15)), (1.55, (.93, .24, .0)), (2.2, (.6, .2, .7)), (3.0, B['rway'])], rface=[(0, B['rface']), (.55, (.4, -.3, .85)), (.95, (.10, -.15, .97)), (1.55, (.05, -.15, .97)), (2.2, (.5, -.5, .4)), (3.0, B['rface'])],
    lean=[(0, .34), (.8, .08), (1.6, .06), (3.0, .34)], nod=[(0, .62), (.8, .22), (1.2, .26), (1.7, .02), (2.2, .14), (3.0, .62)], turn=[(0, 0), (.95, .16), (1.55, -.16), (2.3, 0)], l=[(0, B['l']), (1.0, (.170, 1.120, .360)), (2.0, (.170, 1.120, .360)), (3.0, B['l'])], hips=[(0, B['hips']), (.9, (0, .962, -.05)), (2.0, (0, .962, -.05)), (3.0, B['hips'])], shrug=[(0, 0), (.95, .06), (1.9, 0)]), 3.2, False)
# "No.": the knife stops. For a while nothing of him moves. Then both hands come back from it, an inch, and stay in the air.
def still(v, t, u): pass
clips['lake-still'] = play(dict(
    r=[(0, off('r', (.010, -.012, .010))), (.35, off('r', (.022, -.012, .002))), (2.0, off('r', (.022, -.010, .002))), (3.0, off('r', (-.020, .050, -.060))), (6.0, off('r', (-.022, .056, -.066)))], l=[(0, off('l', (.010, .012, 0))), (1.7, off('l', (.010, .010, 0))), (2.1, off('l', (.012, .006, 0))), (3.1, off('l', (.040, .055, -.070))), (6.0, off('l', (.044, .058, -.074)))],
    lcurl=[(0, PINCH), (1.9, PINCH), (2.6, (.40, .5, .7, .8)), (6.0, (.42, .5, .7, .8))], lean=[(0, .37), (1.8, .37), (3.2, .20), (6.0, .18)], nod=[(0, .68), (.5, .70), (2.0, .66), (3.3, .52), (6.0, .50)], shrug=[(0, 0), (1.8, .02), (3.0, .12), (6.0, .10)], tilt=[(0, 0), (1.2, .07), (3.0, .0)]), 6.0, False, .35, still)

for name, (poses, seconds) in clips.items():
    p = poses[0]; print('ACT', name, seconds, 'hands', *[tuple(round(x, 3) for x in p.at(f'index_03_{s}')) for s in 'lr'])

# ---- Tools. In his hands they lie as the fingers of the first cut hold them.

for o in list(bpy.data.objects):
    if o.type == 'MESH': bpy.data.objects.remove(o)
first = clips['lake-cut'][0][0]


def held(s, points): return [turn[f'hand_{s}'] @ (first.q[f'hand_{s}'].inverted() @ (p - first.at(f'hand_{s}'))) + head[f'hand_{s}'] for p in points]


def fingertip(f, s): return nib(first, f, s)


def bar(name, s, a, b, sections, flat):
    """A tool between two points in the world of the first pose. Sections are (along, half width, half thickness)."""
    way = (b - a).normalized(); up = (flat - way * flat.dot(way)).normalized(); side = way.cross(up); rows = [held(s, [a + (b - a) * t + side * math.copysign(abs(math.cos(q)) ** .6, math.cos(q)) * w + up * math.copysign(abs(math.sin(q)) ** .6, math.sin(q)) * h for q in [TAU * k / 12 for k in range(12)]]) for t, w, h in sections]
    m = bpy.data.meshes.new(name); m.from_pydata([p for r in rows for p in r], [], [(j * 12 + i, j * 12 + (i + 1) % 12, (j + 1) * 12 + (i + 1) % 12, (j + 1) * 12 + i) for j in range(len(rows) - 1) for i in range(12)]); o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o); uv = m.uv_layers.new(name='UVMap')
    for l in m.loops: uv.data[l.index].uv = (l.vertex_index % 12 * .001, l.vertex_index // 12 * .01)
    bm = bmesh.new(); bm.from_mesh(m); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(m); bm.free()
    for p in m.polygons: p.use_smooth = True
    for n in order: o.vertex_groups.new(name=n)
    o.vertex_groups[f'hand_{s}'].add(range(len(m.vertices)), 1, 'REPLACE')
    for n, x in (('made', 6.0), ('sway', 0.0)):
        at = m.attributes.new(n, 'FLOAT', 'POINT')
        for v in m.vertices: at.data[v.index].value = x
    return o


import bmesh
tips = {s: (fingertip('index', s) + fingertip('thumb', s)) / 2 for s in 'lr'}; webs = {}
for s in 'lr':
    # It rests on the knuckle of the index, beside the web of the thumb.
    over = -(first.q[f'hand_{s}'] @ (turn[f'hand_{s}'].inverted() @ palm(s))); inner = (first.at(f'index_01_{s}') - first.at(f'pinky_01_{s}')).normalized(); webs[s] = first.at(f'index_01_{s}') + over * .013 + inner * .014
print('GAP', {s: round((fingertip('index', s) - fingertip('thumb', s)).length, 4) for s in 'lr'})
made = []
for s in 'lr':
    way = (tips[s] - webs[s]).normalized(); web = webs[s]; end = tips[s] + way * .040; begin = web - way * .055; up = Vector((0, 0, 1))
    if s == 'r': made.append(bar('scalpel', s, begin, end, [(0, .0002, .0002), (.002, .0030, .0020), (.55, .0036, .0022), (.72, .0044, .0024), (.76, .0020, .0014), (.80, .0040, .0005), (.90, .0046, .0004), (.97, .0026, .0003), (1, .0002, .0001)], up.cross(way)))
    else:
        for k in (1, -1): made.append(bar(f'forceps{k}', s, begin, end, [(0, .0040, .0008), (.3, .0050, .0008), (.62, .0052, .0009), (.85, .0022, .0009), (1, .0009, .0008)], up)); 
        for k, o in zip((1, -1), made[-2:]):
            for v in o.data.vertices: t = (v.index // 12) / 4; v.co += (turn['hand_l'] @ (first.q['hand_l'].inverted() @ (up * k))) * (.0012 + .0060 * math.sin(math.pi * min(1, t * 1.02)) ** .8)
bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = made[0]
for o in made: o.select_set(True)
bpy.ops.object.join(); tools = made[0]; tools.name = tools.data.name = 'tools'
finish.colour([tools], rig, {}, ()); record(clips); finish.write(OUT + '/lake_acts.glb', [tools], True, rig)
