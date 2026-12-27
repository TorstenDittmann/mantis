"""Dress Lake for the dissecting table: a fisherman's sweater with its sleeves pushed up, a leather apron, wire spectacles, and bare arms.

  blender -b --python table.py -- WORK

Reads WORK/body.blend for his body and arms, WORK/man.blend for trousers and boots, and bodies/own_lake.glb for the face that the spectacles sit on. Writes WORK/table.blend with the parts sweater,
collar, apron, lower, arms, frame and lenses on the skeleton of everybody. arms.py paints the arms and exports it all.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from tailor import *

HERE = os.path.dirname(os.path.abspath(__file__))
way_ = {s: (wrist[s] - elbow[s]) for s in 'lr'}
SLEEVE = .27     # Where the sleeve ends on the forearm, from elbow to wrist.


def along(p):
    s = 'l' if p.x > 0 else 'r'
    return (p - elbow[s]).dot(way_[s]) / way_[s].length_squared


# ---- Trousers and boots of the man in furs

with bpy.data.libraries.load(f'{WORK}/man.blend') as (there, here): here.objects = ['clothes', 'wool']
lower, collar = here.objects
for o in (lower, collar):
    scene.collection.objects.link(o)
    for m in list(o.modifiers): o.modifiers.remove(m)
    o.parent = None
bm = bmesh.new(); bm.from_mesh(lower.data); made = bm.verts.layers.float['made']
# Keep the pieces that are trousers and boots: an island goes when anything of it hangs from above the hips.
todo = set(bm.verts); gone = []
while todo:
    v = todo.pop(); island = [v]; stack = [v]
    while stack:
        for e in stack.pop().link_edges:
            for q in e.verts:
                if q in todo: todo.discard(q); island.append(q); stack.append(q)
    if max(q.co.z for q in island) > WAIST - .09 or max(abs(q.co.x) for q in island) > .36 or island[0][made] == 0: gone += island
bmesh.ops.delete(bm, geom=gone, context='VERTS'); bm.to_mesh(lower.data); bm.free()
lower.name = 'lower'; print('LOWER', len(lower.data.vertices), max(v.co.z for v in lower.data.vertices))

# ---- The sweater: thick wool that hangs a little and gathers at the elbows

sweater = cloth('sweater', lambda p, bone: (p.z > WAIST - .17 or main_arm(p)) and not (main_arm(p) and along(p) > SLEEVE + .12) and p.z < NECK.z + .026 + .25 * (p.y - NECK.y) and not bone.startswith('calf'))
bm = bmesh.new(); bm.from_mesh(sweater.data); bm.normal_update()
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, WAIST - .125), plane_no=(0, 0, -1), clear_outer=True)
moves = {v: v.normal * (.018 + (.012 if abs(v.co.x) > .19 else .008 * ease(WAIST + .2, WAIST, v.co.z))) for v in bm.verts}
for v, d in moves.items(): v.co += d
bm.to_mesh(sweater.data); bm.free()
m = sweater.modifiers.new('m', 'SMOOTH'); m.iterations, m.factor = 8, .5
s = sweater.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 2
apply(sweater, {'SMOOTH', 'SUBSURF'})
bm = bmesh.new(); bm.from_mesh(sweater.data)
rim = {v.index: 1.0 for v in bm.verts if v.is_boundary}
bm.free()
collider(under, .009)
settle(sweater, 46, grow=.075, stiff=20, bend=2.5, pins=rim)
bm = bmesh.new(); bm.from_mesh(sweater.data)
for s in 'lr':
    own = {v for v in bm.verts if v.co.x * way_[s].x > 0}; geom = list(own) + [e for e in bm.edges if e.verts[0] in own and e.verts[1] in own] + [f for f in bm.faces if all(v in own for v in f.verts)]
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=elbow[s] + way_[s] * SLEEVE, plane_no=way_[s], clear_outer=True)
bm.to_mesh(sweater.data); bm.free()
# Its hem lies close to the hips, so that the apron falls over it.
for v in sweater.data.vertices:
    if abs(v.co.x) < .25: t = ease(WAIST - .045, WAIST - .12, v.co.z); v.co.x *= 1 - .085 * t; v.co.y = MIDDLE + (v.co.y - MIDDLE) * (1 - .11 * t)
# The collar rises out of the sweater.
for v in collar.data.vertices:
    t = ease(NECK.z - .012, NECK.z - .05, v.co.z); v.co.x *= 1 - .20 * t; v.co.y = NECK.y - .02 + (v.co.y - NECK.y + .02) * (1 - .26 * t)
unwrap(sweater); weights_from(under, sweater, 3); kind(sweater, 'knit')
wool_ = tree_of(sweater)


def sleeve(s, t, count=40, reach=.12):
    """A ring on the sleeve, t along the forearm."""
    c, w = elbow[s] + way_[s] * t, way_[s].normalized(); a = w.cross(Vector((0, 0, 1))).normalized(); b = w.cross(a); ring = []
    for i in range(count):
        d = a * math.cos(TAU * i / count) + b * math.sin(TAU * i / count); hit = wool_.ray_cast(c + d * reach, -d, reach)[0]
        ring.append(hit if hit is not None else c + d * .055)
    return even(ring, 3)


# Pushed up, the wool lies in rolls over each other. Two ribs of the cuff close them.
rolls = []
for s in 'lr':
    r = random.Random(7 if s == 'l' else 8)
    for k, (t, thick, lean) in enumerate(((SLEEVE - .005, .0085, .10), (SLEEVE - .070, .0125, -.16), (SLEEVE - .150, .0135, .14), (SLEEVE - .235, .0110, -.20), (SLEEVE - .315, .0075, .16))):
        ring = sleeve(s, max(-.02, t)); c = sum(ring, Vector()) / len(ring); w = way_[s].normalized()
        at = [p + w * ((p - c).dot(Vector((0, 0, 1))) * lean + .004 * math.sin(3 * TAU * i / len(ring) + k * 2)) - (p - c).normalized() * thick * .35 for i, p in enumerate(ring)]
        o = roll(f'fold{s}{k}', at, lambda x, h=thick, q=r.random() * 9: h * (1 + .30 * math.sin(TAU * x + q) + .16 * math.sin(TAU * 3 * x + q * 2)), .10, 12, seed=k); rolls.append(o)
for o in rolls: weights_from(under, o, 3, only=['lowerarm_l', 'lowerarm_r', 'upperarm_l', 'upperarm_r']); kind(o, 'knit')
join('sweater', [sweater] + rolls)

# ---- The apron: oiled leather, stiff, held by two straps and a string

collider(sweater, .003); collider(lower, .004); under.modifiers.remove(under.modifiers['hit'])
TOP, LOW, COLS, ROWS = NECK.z - .165, joint['thigh_l'].z - .33, 56, 64
both_ = [tree_of(sweater), tree_of(lower)]


def outside(a, z, out):
    d = Vector((math.sin(a), -math.cos(a), 0)); c = Vector((0, MIDDLE, z)); far = [(h - c).length for t in both_ for h in [t.ray_cast(c + d * .6, -d, .6)[0]] if h is not None and abs(h.x) < .24]
    return c + d * (max(far, default=.15) + out)


rows = []
for j in range(ROWS + 1):
    t = j / ROWS; z = TOP + (LOW - TOP) * t
    # A bib over the chest, then wide enough to meet behind his back.
    wide = .62 + 1.55 * ease(TOP - .13, WAIST + .035, z) + .10 * ease(WAIST, LOW, z); row = []
    for i in range(COLS + 1):
        u = i / COLS * 2 - 1; a = wide * u; hang_ = max(0, WAIST - z)
        p = outside(a, max(z, WAIST - .20) if z < WAIST - .20 else z, .014 + .11 * hang_ + .06 * hang_ * math.sin(u * 11 + 1)); row.append(Vector((p.x, p.y, z)))
    rows.append(row)
for _ in range(5): rows = [[rows[j][i] if j in (0, ROWS) or i in (0, COLS) else (rows[j - 1][i] + rows[j + 1][i] + rows[j][i - 1] + rows[j][i + 1] + rows[j][i] * 2) / 6 for i in range(COLS + 1)] for j in range(ROWS + 1)]
apron = tube('apron', rows, closed=False)
bm = bmesh.new(); bm.from_mesh(apron.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0001); bm.to_mesh(apron.data); bm.free()
pins = {}
for v in apron.data.vertices:
    tie = math.exp(-((v.co.z - WAIST - .010) / .010) ** 2)
    if v.co.z > TOP - .012 and abs(v.co.x) > .060: pins[v.index] = 1.0
    elif tie > .4: pins[v.index] = tie
settle(apron, 40, grow=-.012, stiff=34, bend=9, pins=pins)
s = apron.modifiers.new('s', 'SUBSURF'); s.levels = 1
apply(apron, {'SUBSURF'})
# The bib is worn soft and lies on his chest. Below the string it hangs straight down from where the hem of the sweater holds it off.
chest = tree_of(sweater); HEM, BINS = min(v.co.z for v in sweater.data.vertices), 72; off = [0.0] * BINS


def turn_of(p): return (math.atan2(p.x, -(p.y - MIDDLE)) / TAU * BINS) % BINS


for v in sweater.data.vertices:
    if v.co.z < WAIST - .035 and abs(v.co.x) < .24: k = int(turn_of(v.co)); off[k] = max(off[k], math.hypot(v.co.x, v.co.y - MIDDLE) + .009)
off = [max(off[k - 1], off[k], off[(k + 1) % BINS]) for k in range(BINS)]
for _ in range(4): off = [(off[k - 1] + off[k] * 2 + off[(k + 1) % BINS]) / 4 for k in range(BINS)]
for v in apron.data.vertices:
    at, n = chest.find_nearest(v.co)[:2]; near = ease(WAIST + .02, WAIST + .11, v.co.z)
    if n.dot(v.co - at) > .007: v.co = v.co.lerp(at + n * .007, near)
    x = turn_of(v.co); k = int(x); r = math.hypot(v.co.x, v.co.y - MIDDLE); least = off[k] + (off[(k + 1) % BINS] - off[k]) * (x - k) + .05 * max(0, HEM - v.co.z) + .004 * math.sin(x * .9 + 1); more = max(0, least - r) * ease(WAIST - .004, WAIST - .050, v.co.z)
    v.co += Vector((v.co.x, v.co.y - MIDDLE, 0)) / r * more
bm = bmesh.new(); bm.from_mesh(apron.data)
for _ in range(24): bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary and HEM - .06 < v.co.z < WAIST - .035], factor=.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
bm.to_mesh(apron.data); bm.free()
m = apron.modifiers.new('t', 'SOLIDIFY'); m.thickness, m.offset = .0032, 1
apply(apron, {'SOLIDIFY'}); unwrap(apron); front_ = tree_of(apron)
weights_from(sweater, apron, 4)
for v in apron.data.vertices:
    # The skirt follows his hips and not each leg by itself.
    t = ease(WAIST, WAIST - .15, v.co.z)
    if t > 0:
        for g in apron.vertex_groups: g.remove([v.index])
        side_ = ease(-.10, .10, v.co.x); apron.vertex_groups['spine_01'].add([v.index], .5 * (1 - t), 'REPLACE'); apron.vertex_groups['pelvis'].add([v.index], .5 * (1 - t) + .62 * t, 'REPLACE'); apron.vertex_groups['thigh_l'].add([v.index], .38 * t * side_, 'REPLACE'); apron.vertex_groups['thigh_r'].add([v.index], .38 * t * (1 - side_), 'REPLACE')
kind(apron, 'leather', lambda p: .35 * ease(WAIST - .1, LOW, p.z))

extra = []
wool_ = tree_of(sweater)


def on_wool(x, z, front):
    """A place on the sweater, a little lower where the shoulder has ended already."""
    while (hit := wool_.ray_cast(Vector((x, -.6 if front else .6, z)), Vector((0, 1 if front else -1, 0)))[0]) is None: z -= .004
    return hit


for s in (1, -1):
    # A strap goes from the bib over the shoulder, and crosses to the other hip behind.
    path = []; knots = [(.098, TOP - .012, -1), (.103, TOP + .06, -1), (.110, NECK.z - .062, -1)]
    for x, z, f in knots: path.append(on_wool(s * x, z, True))
    path.append(next(h for h in (wool_.ray_cast(Vector((s * (.118 + .003 * k), NECK.y + .005, NECK.z + .25)), Vector((0, 0, -1)))[0] for k in range(20)) if h is not None))
    for x, z in ((.106, NECK.z - .07), (.058, NECK.z - .16), (-.01, NECK.z - .26), (-.07, WAIST + .08), (-.105, WAIST + .015)): path.append(on_wool(s * x, z, False))
    fine = []
    for i in range(len(path) - 1):
        a, b, c, d = path[max(0, i - 1)], path[i], path[i + 1], path[min(len(path) - 1, i + 2)]
        for k in range(12): t = k / 12; q = ((b * 2) + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * t * t + (b * 3 - a - c * 3 + d) * t ** 3) / 2; fine.append(wool_.find_nearest(q)[0])
    fine.append(path[-1])
    for _ in range(26): fine = [fine[0]] + [(fine[i - 1] + fine[i] * 2 + fine[i + 1]) / 4 for i in range(1, len(fine) - 1)] + [fine[-1]]
    ups = [wool_.find_nearest(p)[1] for p in fine]
    for _ in range(14): ups = [(ups[max(0, i - 1)] + ups[i] * 2 + ups[min(len(ups) - 1, i + 1)]) / 4 for i in range(len(ups))]
    o = ribbon(fine, .026, lambda p, i: ups[i], .0032, f'strap{s}', over=wool_, out=.0012 if s > 0 else .0046); weights_from(sweater, o, 1); kind(o, 'leather'); extra.append(o)
    # Its brass button on the bib.
    at = front_.ray_cast(Vector((s * .096, -.6, TOP - .022)), Vector((0, 1, 0)))[0]
    if at is not None: o = tube('button', [[at + Vector((math.cos(TAU * i / 20) * r, -y, math.sin(TAU * i / 20) * r)) for i in range(20)] for r, y in ((.0088, .000), (.0088, .0032), (.0072, .0046), (.0030, .0040), (.0002, .0040))], flip=True); weights_from(sweater, o, 0); kind(o, 'metal'); extra.append(o)
string = []
for i in range(120):
    a = TAU * i / 120; d = Vector((math.sin(a), -math.cos(a), 0)); c = Vector((0, MIDDLE, WAIST + .010 + .004 * math.sin(2 * a + 1))); far = [(h - c).length for t in (front_, wool_) for h in [t.ray_cast(c + d * .6, -d, .6)[0]] if h is not None and abs(h.x) < .24]; string.append(c + d * (max(far, default=.15) + .0025))
o = roll('string', even(string, 3), .0034, .05, 8); weights_from(sweater, o, 1); kind(o, 'hide'); extra.append(o)
join('apron', [apron] + extra)

# ---- Spectacles: round lenses in steel wire, a little down the nose

was = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{HERE}/bodies/own_lake.glb'); new = [o for o in bpy.data.objects if o not in was]
face = next(o for o in new if o.type == 'MESH' and o.name.startswith('skin')); on = BVHTree.FromPolygons([face.matrix_world @ v.co for v in face.data.vertices], [tuple(p.vertices) for p in face.data.polygons])
wire, panes = [], []
R, Z = .0205, centers['l'].z - .0050
for s in (1, -1):
    mid = Vector((s * .0330, -.1655, Z)); turn = Matrix.Rotation(s * .13, 3, 'Z') @ Matrix.Rotation(-.12, 3, 'X'); at = lambda a, r=R, y=0: mid + turn @ Vector((math.cos(a) * r, y, math.sin(a) * r * .97))
    wire.append(roll('rim', [at(TAU * i / 64) for i in range(64)], .00095, 0, 8))
    panes.append(tube('pane', [[at(TAU * i / 40, r, y) for i in range(40)] for r, y in ((R - .0004, 0), (.014, -.0008), (.007, -.0012), (.0002, -.0013))], flip=True))
    hinge = at(math.pi / 2 - s * math.pi / 2 + s * .28, R + .0016); ear = Vector((s * .083, -.052, Z + .012)); back = [hinge, hinge + Vector((s * .0035, .004, .0005))]
    for t in (.2, .4, .6, .8): p = back[1].lerp(ear, t); hit = on.ray_cast(p + Vector((s * .05, 0, 0)), Vector((-s, 0, 0)), .06)[0]; back.append(p if hit is None or abs(hit.x) + .0015 < abs(p.x) else Vector((hit.x + s * .0015, p.y, p.z)))
    back += [ear, ear + Vector((s * .001, .010, -.004)), ear + Vector((0, .016, -.014)), ear + Vector((-s * .002, .016, -.026))]
    wire.append(roll('temple', back, .00090, 0, 8, close=False)); wire.append(roll('hinge', [hinge - Vector((s * .0022, 0, 0)), hinge, hinge + Vector((s * .0030, .001, 0))], .0017, 0, 8, close=False))
bridge = []
for i in range(17):
    x = (i / 8 - 1) * .0130; hit = on.ray_cast(Vector((x, -.4, Z + .010 - 20 * x * x)), Vector((0, 1, 0)))[0]; bridge.append(Vector((x, min(-.1665, hit.y - .0010), Z + .0105 - 22 * x * x)))
wire.append(roll('bridge', bridge, .00105, 0, 8, close=False))
frame = join('frame', wire); rigid(frame, 'head'); kind(frame, 'metal'); lenses = join('lenses', panes); rigid(lenses, 'head'); kind(lenses, 'glass')
for o in new: bpy.data.objects.remove(o)

parts = [bpy.data.objects[n] for n in ('sweater', 'collar', 'apron', 'lower', 'arms', 'frame', 'lenses') if n in bpy.data.objects or n == 'collar' and not setattr(collar, 'name', 'collar')]
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o not in parts: bpy.data.objects.remove(o)
for o in parts:
    for m in list(o.modifiers):
        if m.type != 'ARMATURE': o.modifiers.remove(m)
bpy.ops.wm.save_as_mainfile(filepath=f'{WORK}/table.blend')
