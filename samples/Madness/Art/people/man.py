"""Build one man of the expedition in his furs: a MakeHuman body, and clothes made here.

Runs inside Blender 4.5 with the MPFB extension. See ASSETS.md for the downloads and the full command:
  blender -b --python man.py -- PACKS WORK

Writes WORK/man.blend. acts.py adds the clips and exports the rig, and heads.py builds the faces on the same body.
Parka, trousers and hood start from the body's own surface and settle with a cloth simulation. Boots and mittens are grown as one skin around
the bones. Blender units are metres, Z up, and he faces -Y. Every UV is in metres, so one weave fits all.
"""
import bpy, bmesh, glob, math, os, random, sys
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService

DATA, WORK = sys.argv[sys.argv.index('--') + 1:][:2]
TAU = math.tau
random.seed(5)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
scene = bpy.context.scene

# ---- The body. heads.py uses the same numbers, so that every head fits.

macro = TargetService.get_default_macro_info_dict()
macro.update(gender=1.0, age=.56, muscle=.60, weight=.52, height=.56, proportions=.62, race=dict(asian=0.0, caucasian=1.0, african=0.0))
body = HumanService.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1, macro_detail_dict=macro)
rig = HumanService.add_builtin_rig(body, 'game_engine')
rig.name = 'Man'
balls = HumanService.add_mhclo_asset(glob.glob(f'{DATA}/eyes/high-poly/*.mhclo')[0], body, asset_type='Eyes', subdiv_levels=0, material_type='GAMEENGINE')
bpy.context.view_layer.update()
centers = {}
for side, s in (('l', 1), ('r', -1)):
    q = [v.co for v in balls.data.vertices if v.co.x * s > 0]
    low, high = [Vector([f(p[k] for p in q) for k in range(3)]) for f in (min, max)]
    centers[side] = (low + high) / 2


def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


activate(rig)
bpy.ops.object.mode_set(mode='EDIT')
for side, c in centers.items():
    b = rig.data.edit_bones.new('eye_' + side)
    b.head, b.tail, b.parent = c, c + Vector((0, -.02, 0)), rig.data.edit_bones['head']
bpy.ops.object.mode_set(mode='OBJECT')
bones = {b.name: b for b in rig.data.bones}
joint = {n: b.head_local.copy() for n, b in bones.items()}
trousers = HumanService.add_mhclo_asset(glob.glob(f'{DATA}/clothes/toigo_wool_pants/*.mhclo')[0], body, asset_type='Clothes', subdiv_levels=0, material_type='GAMEENGINE')
if body.data.shape_keys:
    k = body.shape_key_add(name='all', from_mix=True)
    mixed = [p.co.copy() for p in k.data]
    body.shape_key_clear()
    for v, p in zip(body.data.vertices, mixed): v.co = p
print('TALL', max(v.co.z for v in body.data.vertices), {n: tuple(round(x, 3) for x in joint[n]) for n in ('pelvis', 'spine_01', 'spine_02', 'spine_03', 'neck_01', 'head', 'upperarm_l', 'lowerarm_l', 'hand_l', 'thigh_l', 'calf_l', 'foot_l', 'ball_l', 'eye_l')})

# ---- Tools


def apply(o, kinds):
    activate(o)
    for m in list(o.modifiers):
        if m.type in kinds: bpy.ops.object.modifier_apply(modifier=m.name)


def make(name, points, faces, uvs=None):
    m = bpy.data.meshes.new(name)
    m.from_pydata([tuple(p) for p in points], [], faces)
    o = bpy.data.objects.new(name, m)
    scene.collection.objects.link(o)
    layer = m.uv_layers.new(name='UVMap')
    if uvs:
        for loop in m.loops: layer.data[loop.index].uv = uvs[loop.vertex_index]
    for p in m.polygons: p.use_smooth = True
    return o


def tube(name, rows, closed=True, scale=1.0, flip=False):
    """A grid of points as a surface. Rows follow each other, columns close into a ring. UVs are in metres times scale."""
    n, m = len(rows), len(rows[0])
    cols = m + 1 if closed else m
    points, uvs, faces = [], [], []
    mid = rows[n // 2]
    mean = sum((Vector(mid[(i + 1) % m]) - Vector(mid[i])).length for i in range(m if closed else m - 1))
    along = 0
    for j, row in enumerate(rows):
        if j: along += (Vector(row[0]) - Vector(rows[j - 1][0])).length
        for i in range(cols):
            points.append(row[i % m]); uvs.append((mean * scale * i / (cols - 1), along * scale))
    for j in range(n - 1):
        for i in range(cols - 1):
            a = j * cols + i
            f = (a, a + 1, a + cols + 1, a + cols)
            faces.append(f[::-1] if flip else f)
    return make(name, points, faces, uvs)


def limit(o):
    activate(o)
    for g in list(o.vertex_groups):
        if g.name not in bones: o.vertex_groups.remove(g)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)


def weights_from(source, o, smooth=3, only=None):
    """Each vertex takes the weights of the nearest place on the source, then neighbours even them out."""
    activate(o)
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    for n in bones: o.vertex_groups.new(name=n)
    m = o.modifiers.new('w', 'DATA_TRANSFER')
    m.object, m.use_vert_data, m.data_types_verts, m.vert_mapping = source, True, {'VGROUP_WEIGHTS'}, 'POLYINTERP_NEAREST'
    m.layers_vgroup_select_src, m.layers_vgroup_select_dst = 'ALL', 'NAME'
    bpy.ops.object.modifier_apply(modifier=m.name)
    if only:
        for g in o.vertex_groups:
            if g.name not in only: g.remove(range(len(o.data.vertices)))
    limit(o)
    if smooth:
        bpy.ops.object.mode_set(mode='WEIGHT_PAINT')
        bpy.ops.object.vertex_group_smooth(group_select_mode='ALL', factor=.5, repeat=smooth)
        bpy.ops.object.mode_set(mode='OBJECT')
    limit(o)


def rigid(o, bone):
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    for n in bones: o.vertex_groups.new(name=n)
    o.vertex_groups[bone].add(range(len(o.data.vertices)), 1, 'REPLACE')


def unwrap(o, scale=1, angle=66):
    """Flat islands, in metres."""
    activate(o)
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UVMap')
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(angle), island_margin=.002, correct_aspect=False, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    uv = o.data.uv_layers[0].data
    area3 = area2 = 0
    for p in o.data.polygons:
        q = [uv[i].uv for i in p.loop_indices]
        area2 += abs(sum(q[k - 1].x * q[k].y - q[k].x * q[k - 1].y for k in range(len(q)))) / 2
        area3 += p.area
    f = scale * math.sqrt(area3 / area2)
    for d in uv: d.uv *= f


def join(name, parts):
    activate(parts[0])
    for p in parts: p.select_set(True)
    bpy.ops.object.join()
    parts[0].name = parts[0].data.name = name
    return parts[0]


def settle(o, frames, grow=0.0, stiff=15, bend=2.0, pins=None, pressure=0, gravity=1, quality=6, itself=False):
    """Let cloth fall onto the body and keep the shape that it takes."""
    m = o.modifiers.new('cloth', 'CLOTH')
    s = m.settings
    s.quality, s.mass, s.tension_stiffness, s.compression_stiffness, s.shear_stiffness, s.bending_stiffness = quality, .35, stiff, stiff, stiff * .4, bend
    s.tension_damping = s.compression_damping = 8
    s.air_damping = 3
    s.shrink_min = -grow
    s.effector_weights.gravity = gravity
    if pins:
        g = o.vertex_groups.new(name='pins')
        for i, w in pins.items(): g.add([i], w, 'REPLACE')
        s.vertex_group_mass = 'pins'
    if pressure: s.use_pressure, s.uniform_pressure_force = True, pressure
    m.collision_settings.collision_quality, m.collision_settings.distance_min = 3, .004
    if itself: m.collision_settings.use_self_collision, m.collision_settings.self_distance_min = True, .006
    m.point_cache.frame_start, m.point_cache.frame_end = 1, frames
    for f in range(1, frames + 1): scene.frame_set(f)
    activate(o)
    bpy.ops.object.modifier_apply(modifier=m.name)
    scene.frame_set(1)
    if pins: o.vertex_groups.remove(o.vertex_groups['pins'])


def collider(o, thick=.004):
    o.modifiers.new('hit', 'COLLISION')
    o.collision.thickness_outer, o.collision.cloth_friction = thick, 12


def tree_of(o): return BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get())


def even(ring, times):
    for _ in range(times): ring = [(ring[i - 1] + ring[i] * 2 + ring[(i + 1) % len(ring)]) / 4 for i in range(len(ring))]
    return ring


def ease(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def grown(name, blobs, cell=.006, smooth=8, keep=1.0):
    """One skin around closed pieces that overlap, with even quads."""
    o = join(name, blobs)
    m = o.modifiers.new('r', 'REMESH'); m.mode, m.voxel_size = 'VOXEL', cell
    m = o.modifiers.new('s', 'SMOOTH'); m.factor, m.iterations = .5, smooth
    apply(o, {'REMESH', 'SMOOTH'})
    for p in o.data.polygons: p.use_smooth = True
    return o


def hull(name, points, out=0.0):
    bm = bmesh.new()
    for p in points: bm.verts.new(p)
    r = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=list({g for g in r['geom_interior'] + r['geom_unused'] if isinstance(g, bmesh.types.BMVert)}), context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    if out:
        for v in bm.verts: v.co += v.normal * out
    m = bpy.data.meshes.new(name); bm.to_mesh(m); bm.free()
    o = bpy.data.objects.new(name, m); scene.collection.objects.link(o)
    return o


def closed(name, rows):
    """A tube with both ends shut."""
    o = tube(name, rows)
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0002)
    bmesh.ops.holes_fill(bm, edges=bm.edges, sides=0)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data); bm.free()
    return o


def ribbon(path, width, normal, thick, name, bevel=.3, over=None, out=0.0):
    """A strap along a path that lies on a surface. normal(p, i) is the way out. It bridges the folds of over."""
    rows, n = [], len(path)
    lift = [0.0] * n
    if over:
        for i, p in enumerate(path):
            way = (path[min(n - 1, i + 1)] - path[max(0, i - 1)]).normalized()
            up = normal(p, i).normalized(); side = way.cross(up).normalized(); up = side.cross(way).normalized()
            for x in (-1.15, -.75, -.4, 0, .4, .75, 1.15):
                q = p + side * x * width / 2
                hit = over.ray_cast(q + up * .035, -up, .06)[0]
                if hit is not None: lift[i] = max(lift[i], (hit - q).dot(up) + .0006)
        lift = [max(lift[max(0, i - 2):i + 3]) for i in range(n)]
        for _ in range(3): lift = [lift[0]] + [(lift[i - 1] + lift[i] * 2 + lift[i + 1]) / 4 for i in range(1, n - 1)] + [lift[-1]]
    for i, p in enumerate(path):
        way = (path[min(n - 1, i + 1)] - path[max(0, i - 1)]).normalized()
        up = normal(p, i).normalized(); side = way.cross(up).normalized(); up = side.cross(way).normalized()
        w, h = width / 2, thick
        rows.append([p + side * x * w + up * (y * h + out + lift[i]) for x, y in ((-1, 0), (-1, 1 - bevel), (-1 + bevel * .4, 1), (0, 1.08), (1 - bevel * .4, 1), (1, 1 - bevel), (1, 0))])
    return tube(name, rows, closed=False)


def roll(name, ring, thick, wobble=.12, sides=12, close=True, squash=1.0, seed=0):
    """A soft roll along a closed line, for fur trim to grow on."""
    n, rows = len(ring), []
    mid = sum(ring, Vector()) / n
    flat = sum(((ring[i - 1] - mid).cross(ring[i] - mid) for i in range(1, n)), Vector()).normalized() if close else Vector((0, 0, 1))
    for i, p in enumerate(ring):
        way = (ring[(i + 1) % n] - ring[i - 1]).normalized() if close else (ring[min(n - 1, i + 1)] - ring[max(0, i - 1)]).normalized()
        a = way.cross(flat).normalized(); b = way.cross(a)
        r = thick(i / n) if callable(thick) else thick
        end = 1 if close else min(1, .2 + 6 * min(i, n - 1 - i) / n)
        rows.append([p + (a * math.cos(TAU * k / sides) + b * math.sin(TAU * k / sides) * squash) * r * end * (1 + wobble * noise.noise(p * 40 + Vector((k * .7, seed, 0)))) for k in range(sides)])
    if close: rows.append(rows[0])
    return tube(name, rows)


KIND = {}


def kind(o, name, sway=0.0):
    """What a part is made of, and how much it moves in the wind, which may differ from vertex to vertex. For fur it says how long the hair is."""
    KIND[o.name] = name
    a = o.data.attributes.new('made', 'FLOAT', 'POINT'); b = o.data.attributes.new('sway', 'FLOAT', 'POINT')
    for v in o.data.vertices: a.data[v.index].value, b.data[v.index].value = FABRIC.index(name), sway(v.co) if callable(sway) else sway
    return o


# The order is the order of the pictures in weaves.png.
FABRIC = ['canvas', 'twill', 'knit', 'leather', 'hide', 'fur', 'metal', 'glass']

# ---- What the clothes are cut from

names = {g.index: g.name for g in body.vertex_groups}
helper = {n: set() for n in ('helper-tights', 'body', 'scalp')}
main = {}
for v in body.data.vertices:
    best = 0
    for e in v.groups:
        n = names[e.group]
        if n in helper: helper[n].add(v.index)
        if n in bones and e.weight > best: best, main[v.index] = e.weight, n
co = body.data.vertices
WAIST = joint['spine_01'].z + .045
wrist = {s: joint[f'hand_{s}'] for s in 'lr'}
elbow = {s: joint[f'lowerarm_{s}'] for s in 'lr'}
NECK, MIDDLE = joint['neck_01'], joint['spine_02'].y


def main_arm(p): return abs(p.x) > abs(joint['lowerarm_l'].x) - .02


def past_wrist(p):
    s = 'l' if p.x > 0 else 'r'
    return (p - wrist[s]).dot((wrist[s] - elbow[s]).normalized())


# A smooth body below the clothes to rest on: what the clothes touch, without helpers.
under = body.copy(); under.data = body.data.copy(); scene.collection.objects.link(under)
under.name = 'under'
for m in list(under.modifiers):
    if m.type == 'ARMATURE': under.modifiers.remove(m)
apply(under, {'MASK'})
skinned = tree_of(under)

# ---- The parka: canvas over a thick lining, so it stands off and folds in few, large folds

keep = {i for i in helper['helper-tights'] if co[i].co.z > WAIST - .12 or main_arm(co[i].co)}
keep = {i for i in keep if not (main_arm(co[i].co) and past_wrist(co[i].co) > .004) and co[i].co.z < NECK.z + .035 and not main.get(i, '').startswith(('thigh', 'calf'))}
faces = [tuple(p.vertices) for p in body.data.polygons if all(i in keep for i in p.vertices)]
used = sorted({i for f in faces for i in f}); index = {i: k for k, i in enumerate(used)}
parka = make('parka', [co[i].co for i in used], [tuple(index[i] for i in f) for f in faces])
bm = bmesh.new(); bm.from_mesh(parka.data); bm.normal_update()
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, WAIST - .02), plane_no=(0, 0, -1), clear_outer=True)
moves = {}
for v in bm.verts:
    p = v.co
    s = 'l' if p.x > 0 else 'r'
    up = max(0, min(1, (p.z - WAIST) / .10))
    out = .020 + .022 * up
    if abs(p.x) > .17:
        # Sleeves are wide above the elbow and gather at the wrist.
        t = (p - joint[f'upperarm_{s}']).dot((wrist[s] - joint[f'upperarm_{s}']).normalized()) / (wrist[s] - joint[f'upperarm_{s}']).length
        out = .034 - .014 * ease(.55, 1.0, t)
    moves[v] = v.normal * out
for v, d in moves.items(): v.co += d
bm.to_mesh(parka.data); bm.free()
m = parka.modifiers.new('m', 'SMOOTH'); m.iterations, m.factor = 16, .5
s = parka.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 2
apply(parka, {'SMOOTH', 'SUBSURF'})
bm = bmesh.new(); bm.from_mesh(parka.data)
rim = {v.index: 1.0 for v in bm.verts if v.is_boundary}
bm.free()
collider(under, .016)
settle(parka, 44, grow=.095, stiff=26, bend=5, pins=rim)
# The sleeves end inside the cuffs of the mittens.
bm = bmesh.new(); bm.from_mesh(parka.data)
for s in 'lr':
    way = wrist[s] - elbow[s]
    own = [v for v in bm.verts if v.co.x * way.x > 0]
    own = set(own); geom = [v for v in own] + [e for e in bm.edges if e.verts[0] in own and e.verts[1] in own] + [f for f in bm.faces if all(v in own for v in f.verts)]
    bmesh.ops.bisect_plane(bm, geom=geom, plane_co=elbow[s] + way * .76, plane_no=way, clear_outer=True)
bm.to_mesh(parka.data); bm.free()
print('PARKA', len(parka.data.vertices))
unwrap(parka)
weights_from(body, parka, 4)
collider(parka, .003)
surface = tree_of(parka)


def section(z, count, tree=surface, out=0.0, reach=.45):
    """Points around the torso at a height, from the front and to his left."""
    ring = []
    for i in range(count):
        a = TAU * i / count
        d = Vector((math.sin(a), -math.cos(a), 0))
        c = Vector((0, MIDDLE, z))
        hit = tree.ray_cast(c + d * reach, -d, reach)
        p = hit[0] if hit[0] is not None else c + d * .15
        if abs(p.x) > .25: p = c + d * .2
        ring.append(p + d * out)
    return ring


def around(ring, t):
    x = (t % 1) * len(ring); i = int(x); return ring[i % len(ring)].lerp(ring[(i + 1) % len(ring)], x - i)


# ---- Trousers: wool, wide, and tucked into the boots

for o in (trousers,):
    if o.data.shape_keys: activate(o); bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
    for m in list(o.modifiers): o.modifiers.remove(m)
SHAFT = joint['calf_l'].z - .085
bm = bmesh.new(); bm.from_mesh(trousers.data); bm.normal_update()
for v in bm.verts:
    v.co += v.normal * .012 * ease(.0, .10, v.co.z - .1)
bm.to_mesh(trousers.data); bm.free()
for v in trousers.data.vertices:
    s = 'l' if v.co.x > 0 else 'r'
    a, b = joint[f'calf_{s}'], joint[f'foot_{s}']
    t = max(0, min(1, (v.co - a).dot(b - a) / (b - a).length_squared)); axis = a.lerp(b, t)
    v.co = axis + (v.co - axis) * (1 - .42 * ease(SHAFT + .06, SHAFT - .06, v.co.z))
s = trousers.modifiers.new('s', 'SUBSURF'); s.levels = 1
apply(trousers, {'SUBSURF'})
under.collision.thickness_outer = .008
settle(trousers, 34, grow=.05, stiff=24, bend=4, pins={v.index: 1.0 for v in trousers.data.vertices if v.co.z < SHAFT - .02 or v.co.z > WAIST - .05})
bm = bmesh.new(); bm.from_mesh(trousers.data)
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, SHAFT - .05), plane_no=(0, 0, -1), clear_outer=True)
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, WAIST - .11), plane_no=(0, 0, 1), clear_outer=True)
bm.to_mesh(trousers.data); bm.free()
unwrap(trousers)
weights_from(body, trousers, 3)
kind(trousers, 'twill')

collider(trousers, .010)
legs = tree_of(trousers)

# ---- Its skirt, down to the middle of the thighs, as one tube below the belt

COLS, ROWS, HEM = 88, 24, joint['calf_l'].z + .185
waist = even(section(WAIST - .008, 180, out=.0), 10)
hip = [max(p, q, key=lambda v: math.hypot(v.x, v.y - MIDDLE)) for p, q in zip(section(joint['thigh_l'].z - .02, 180, legs, out=.030), section(joint['thigh_l'].z - .16, 180, legs, out=.030))]
hip = even(hip, 30)
length = WAIST - HEM
rows = []
for j in range(ROWS):
    t = j / (ROWS - 1)
    row = []
    for i in range(COLS):
        u = i / COLS
        a, b, z = around(waist, u), around(hip, u), WAIST - .008 - length * t
        flat = Vector((a.x, a.y, 0)).lerp(Vector((b.x, b.y, 0)), min(1, t * length / (WAIST - joint['thigh_l'].z)) ** .7)
        out = Vector((flat.x, flat.y - MIDDLE, 0)).normalized()
        flare = .018 * min(1, t * 7) + .035 * max(0, t - .2) + (.006 + .016 * t) * math.sin(u * TAU * 9 + .6 + 1.4 * math.sin(u * 9))
        row.append(Vector((flat.x, flat.y, z)) + out * flare)
    rows.append(row)
skirt = tube('skirt', rows)
bm = bmesh.new(); bm.from_mesh(skirt.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0002); bm.to_mesh(skirt.data); bm.free()
settle(skirt, 30, grow=.012, stiff=24, bend=4, pins={v.index: 1.0 for v in skirt.data.vertices if v.co.z > WAIST - .012}, gravity=.7)
bm = bmesh.new(); bm.from_mesh(skirt.data)
low = [e for e in bm.edges if e.is_boundary and e.verts[0].co.z < WAIST - .1]
# The hem is turned in.
r = bmesh.ops.extrude_edge_only(bm, edges=low)
for v in [g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]:
    d = Vector((v.co.x, v.co.y - MIDDLE, 0)).normalized(); v.co += -d * .010 + Vector((0, 0, .002))
r = bmesh.ops.extrude_edge_only(bm, edges=[e for e in r['geom'] if isinstance(e, bmesh.types.BMEdge) and e.is_boundary])
for v in [g for g in r['geom'] if isinstance(g, bmesh.types.BMVert)]: v.co += Vector((0, 0, .045))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(skirt.data); bm.free()
unwrap(skirt)
for p in skirt.data.polygons: p.use_smooth = True


def hang(o):
    """The skirt goes with the hips, and each side a little with its leg."""
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    for n in bones: o.vertex_groups.new(name=n)
    for v in o.data.vertices:
        t = max(0, min(1, (WAIST - v.co.z) / length))
        x = v.co.x
        leg = ease(.12, .95, t) * .86
        up = max(0, .5 - 3 * t)
        left = ease(-.075, .075, x)
        o.vertex_groups['spine_01'].add([v.index], up, 'REPLACE')
        o.vertex_groups['thigh_l'].add([v.index], leg * (1 - up) * left, 'REPLACE')
        o.vertex_groups['thigh_r'].add([v.index], leg * (1 - up) * (1 - left), 'REPLACE')
        o.vertex_groups['pelvis'].add([v.index], (1 - leg) * (1 - up), 'REPLACE')
    limit(o)


hang(skirt)
kind(parka, 'canvas')
kind(skirt, 'canvas', lambda p: ease(.25, 1, (WAIST - p.z) / length))

# ---- Seams, pockets and the belt

trim, leather, metal = [], [], []


def way_out(tree):
    def f(p, i=0):
        n = tree.find_nearest(p)[1]
        return n if n is not None else Vector((0, -1, 0))
    return f


def on_coat(x, z, front=True, tree=surface):
    return tree.ray_cast(Vector((x, -.6 if front else .6, z)), Vector((0, 1 if front else -1, 0)))[0]


def pocket(tree, x0, x1, z0, z1, flap, s):
    """A bellows pocket that stands off the coat, with a flap over it."""
    out = way_out(tree)
    for top, bottom, high, name in ((z1, z0, .014, 'pocket'), (z1 + .012, z1 - flap, .020, 'flap')):
        grid = []
        for j in range(11):
            row = []
            for i in range(11):
                u, w = i / 10, j / 10
                x, z = s * (x0 + (x1 - x0) * u), top + (bottom - top) * w
                p = on_coat(x, z, tree=tree)
                if p is None: p = Vector((x, -.17, z))
                edge = min(1, 9 * min(u, 1 - u), 9 * min(w, 1 - w))
                row.append(p + Vector((0, -1, 0)).lerp(out(p), .4).normalized() * high * (edge ** .5 if edge > 0 else -.1) * (.85 + .15 * noise.noise(p * 30)))
            grid.append(row)
        for _ in range(2):
            for j in range(1, 10):
                for i in range(1, 10): grid[j][i] = (grid[j - 1][i] + grid[j + 1][i] + grid[j][i - 1] + grid[j][i + 1] + grid[j][i] * 2) / 6
        trim.append(tube(name, grid, closed=False, flip=s < 0))


chest = joint['spine_03'].z
for s in (1, -1): pocket(surface, .055, .150, chest - .055, chest + .045, .038, s)
skirted = tree_of(skirt)
for s in (1, -1): pocket(skirted, .070, .185, WAIST - .235, WAIST - .095, .045, s)
belt = even(section(WAIST - .004, 96, out=.010), 14)
leather.append(ribbon(belt + belt[:2], .050, lambda p, i: Vector((p.x, p.y - MIDDLE, 0)), .005, 'belt', over=surface))
front = belt[0]


def ring_of(at, w, h, d, push, name, seg=33):
    pts = []
    for i in range(seg):
        a = TAU * i / (seg - 1); c, s_ = math.cos(a), math.sin(a)
        r = 1 / max(abs(c) ** 5 + abs(s_) ** 5, 1e-6) ** .2
        pts.append(at + Vector((c * w * r, -push, s_ * h * r)))
    rows = [[p + (Vector((p.x - at.x, 0, p.z - at.z)).normalized() * math.cos(b) + Vector((0, -1, 0)) * math.sin(b)) * d for b in [TAU * k / 8 for k in range(8)]] for p in pts]
    return tube(name, rows)


metal.append(ring_of(front, .030, .031, .0032, .012, 'buckle'))

# ---- Boots: reindeer hide sewn like a stocking, stuffed with dry grass and tied with thongs

boots, thongs = [], []
for s in 'lr':
    side = 1 if s == 'l' else -1
    ankle, knee, ball = joint[f'foot_{s}'], joint[f'calf_{s}'], joint[f'ball_{s}']
    own = [co[i].co.copy() for i in helper['body'] if co[i].co.z < ankle.z + .05 and co[i].co.x * side > 0]
    heel, toe = max(p.y for p in own), min(p.y for p in own)
    foot = hull('foot', own, .016)
    # A flat, wide sole a little longer than the foot.
    line = []
    for i in range(40):
        a = TAU * i / 40
        along = (1 - math.cos(a)) / 2
        y = toe - .022 + (heel - toe + .040) * along
        near = sorted(own, key=lambda p: abs(p.y - y))[:60]
        mid, wide = (max(p.x for p in near) + min(p.x for p in near)) / 2, (max(p.x for p in near) - min(p.x for p in near)) / 2
        line.append(Vector((mid + math.copysign(1, math.sin(a)) * abs(math.sin(a)) ** .55 * (wide * .9 + .014), y, 0)))
    line = even(line, 3)
    sole = closed('sole', [[p + Vector((0, 0, z)) + (p - sum(line, Vector()) / 40) * g for p in line] for z, g in ((.001, -.03), (.004, 0), (.020, .01), (.026, -.02))])
    way = (knee - ankle)
    rows = []
    for j in range(16):
        t = -.10 + (.10 + (SHAFT + .040 - ankle.z) / way.z) * j / 15
        c = ankle + way * t
        ring = []
        for i in range(28):
            a = TAU * i / 28
            d = Vector((math.sin(a), -math.cos(a), 0))
            hit = skinned.ray_cast(c + d * .16, -d, .16)[0]
            r = (hit - c).length if hit is not None else .05
            ring.append(c + d * (max(.045, min(.085, r)) + .021 + .012 * ease(.45, .85, t)))
        ring = even(ring, 5)
        rows.append(ring)
    boot = grown('boot', [foot, sole, closed('shaft', rows)], cell=.0075, smooth=7)
    # Hide that slumps around the ankle.
    bm = bmesh.new(); bm.from_mesh(boot.data); bm.normal_update()
    for v in bm.verts:
        p, h = v.co, (v.co.z - ankle.z)
        if p.z > .035:
            wave = math.sin(p.z * 210 + 2.2 * math.sin(math.atan2(p.x - ankle.x, p.y - ankle.y) * 2 + side)) * .0042 * ease(-.04, .0, h) * ease(.16, .05, h)
            v.co += v.normal * (wave + .0035 * noise.noise(p * 26))
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().z > SHAFT + .038 and f.normal.z > .5], context='FACES')
    bm.to_mesh(boot.data); bm.free()
    unwrap(boot, angle=50)
    tree = tree_of(boot)

    def on_boot(t, a, out=.002):
        c = ankle + way * t; d = Vector((math.sin(a), -math.cos(a), 0))
        hit = tree.ray_cast(c + d * .25, -d, .25)[0]
        return (hit if hit is not None else c + d * .08) + d * out
    # Thongs cross over the instep and climb the shaft.
    for turn in (1, -1):
        path = [on_boot(.02 + .50 * k / 95, turn * TAU * (.5 + 2.5 * k / 95)) for k in range(96)]
        for _ in range(4): path = [path[0]] + [(path[i - 1] + path[i] * 2 + path[i + 1]) / 4 for i in range(1, 95)] + [path[-1]]
        thongs.append(ribbon(path, .010, way_out(tree), .0035, 'thong'))
    band = even([on_boot((SHAFT + .022 - ankle.z) / way.z, TAU * k / 40, .004) for k in range(40)], 3)
    boots.append(boot)
    trim.append(roll(f'cuff_boot_{s}', band, .017, squash=1.5, seed=3 * side))
boots = join('boots', boots)
weights_from(under, boots, 3, only=[f'{b}_{s}' for s in 'lr' for b in ('calf', 'foot', 'ball')])
kind(boots, 'hide')
thongs = join('thongs', thongs)
weights_from(boots, thongs, 0)
kind(thongs, 'leather')

# ---- Mittens: fur outside, with long cuffs over the sleeves, on a cord around the neck

mittens = []
sleeved = surface
for s in 'lr':
    side = 1 if s == 'l' else -1
    hand = joint[f'hand_{s}']
    fingers = ('index', 'middle', 'ring', 'pinky')
    chain = [hand, sum((joint[f'{f}_01_{s}'] for f in fingers), Vector()) / 4, sum((joint[f'{f}_02_{s}'] for f in fingers), Vector()) / 4, sum((joint[f'{f}_03_{s}'] for f in fingers), Vector()) / 4]
    tips = [rig.data.bones[f'{f}_03_{s}'].tail_local for f in fingers]
    chain.append(sum(tips, Vector()) / 4 + (chain[3] - chain[2]).normalized() * .012)
    across = (joint[f'index_01_{s}'] - joint[f'pinky_01_{s}']).normalized()
    marks = [(0, .040, .034), (.55, .049, .034), (1, .056, .034), (1.6, .056, .033), (2.3, .055, .031), (3, .050, .029), (3.6, .040, .025), (3.92, .024, .016), (4.0, .006, .005)]
    rows = []
    for t, wide, high in marks:
        k = min(3, int(t)); c = chain[k].lerp(chain[k + 1], t - k); way = (chain[k + 1] - chain[k]).normalized()
        x = (across - way * across.dot(way)).normalized(); y = way.cross(x)
        rows.append([c + x * math.copysign(abs(math.cos(a)) ** .85, math.cos(a)) * wide + y * math.copysign(abs(math.sin(a)) ** .85, math.sin(a)) * high for a in [TAU * i / 24 for i in range(24)]])
    palm = closed('palm', rows)
    th = [joint[f'thumb_0{i}_{s}'] for i in (1, 2, 3)] + [rig.data.bones[f'thumb_03_{s}'].tail_local]
    rows = []
    for t, r in ((-.2, .018), (.4, .030), (1, .029), (1.6, .027), (2.3, .025), (3.0, .020), (3.35, .009), (3.42, .003)):
        k = max(0, min(2, int(t))); c = th[k] + (th[k + 1] - th[k]) * (t - k); way = (th[k + 1] - th[k]).normalized()
        x = way.orthogonal().normalized(); y = way.cross(x)
        rows.append([c + (x * math.cos(a) + y * math.sin(a)) * r for a in [TAU * i / 16 for i in range(16)]])
    thumb = closed('thumb', rows)
    # The cuff: a funnel over the sleeve.
    a, b = elbow[s], hand
    way = (b - a).normalized(); x = way.orthogonal().normalized(); y = way.cross(x)
    rows = []
    for t in (.50, .56, .64, .73, .82, .90, .97, 1.04, 1.12):
        c = a.lerp(b, t); ring = []
        for i in range(26):
            d = x * math.cos(TAU * i / 26) + y * math.sin(TAU * i / 26)
            hit = sleeved.ray_cast(c + d * .16, -d, .16)[0] if t < .99 else None
            r = (hit - c).length if hit is not None else .038
            r = min(.095, r) + .010 + .010 * ease(.75, .5, t)
            if t > .8: r = r + (.041 - r) * ease(.8, 1.0, t)
            ring.append(c + d * r)
        rows.append(even(ring, 6))
    cuff = closed('gauntlet', rows)
    mitt = grown('mitten', [palm, thumb, cuff], cell=.0065, smooth=6)
    bm = bmesh.new(); bm.from_mesh(mitt.data); bm.normal_update()
    for v in bm.verts:
        d = (v.co - hand).length
        v.co += v.normal * (.0022 * math.sin(v.co.z * 260 + 3 * noise.noise(v.co * 20)) * ease(.07, .01, d) + .004 * noise.noise(v.co * 22))
    # It is open towards the elbow.
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if (f.calc_center_median() - a).dot(way) < (b - a).length * .52 and f.normal.dot(way) < -.5], context='FACES')
    bm.to_mesh(mitt.data); bm.free()
    unwrap(mitt, angle=50)
    only = [f'{n}_{s}' for n in ('lowerarm', 'hand', 'middle_01', 'middle_02', 'middle_03', 'thumb_01', 'thumb_02', 'thumb_03')]
    for g in list(mitt.vertex_groups): mitt.vertex_groups.remove(g)
    for n in bones: mitt.vertex_groups.new(name=n)
    lines = {n: (joint[n], (joint[only[i + 1]] if n in (only[0], only[1], only[2], only[3], only[5], only[6]) else rig.data.bones[n].tail_local)) for i, n in enumerate(only)}
    for v in mitt.data.vertices:
        if (v.co - hand).dot(way) < 0: mitt.vertex_groups[only[0]].add([v.index], 1, 'REPLACE'); continue
        near = []
        for n, (p, q) in lines.items():
            if n == only[0]: continue
            t = max(0, min(1, (v.co - p).dot(q - p) / (q - p).length_squared)); near.append(((v.co - p.lerp(q, t)).length, n))
        near.sort()
        for d, n in near[:3]:
            w = max(0, 1 - (d - near[0][0]) / .012)
            if w > 0: mitt.vertex_groups[n].add([v.index], w, 'REPLACE')
    limit(mitt)
    activate(mitt)
    bpy.ops.object.mode_set(mode='WEIGHT_PAINT'); bpy.ops.object.vertex_group_smooth(group_select_mode='ALL', factor=.5, repeat=4); bpy.ops.object.mode_set(mode='OBJECT')
    limit(mitt)
    mittens.append(mitt)
    ring = []
    for i in range(36):
        d = x * math.cos(TAU * i / 36) + y * math.sin(TAU * i / 36); c = a.lerp(b, .51)
        hit = sleeved.ray_cast(c + d * .16, -d, .16)[0]
        ring.append(c + d * (min(.095, (hit - c).length if hit is not None else .06) + .018))
    r = roll(f'cuff_hand_{s}', even(ring, 6), .016, squash=1.3, seed=7 * side); rigid(r, f'lowerarm_{s}'); trim.append(r)
    strap = [a.lerp(b, .985) + (x * math.cos(TAU * i / 30) + y * math.sin(TAU * i / 30)) * .046 for i in range(32)]
    strap_ = ribbon(strap, .016, lambda p, i, c=a.lerp(b, .985): p - c, .004, 'wriststrap', over=tree_of(mitt)); rigid(strap_, f'lowerarm_{s}'); leather.append(strap_)
mittens = join('mittens', mittens)
kind(mittens, 'fur', .2)

# ---- Bare hands, and hands in knitted gloves, for work that needs fingers

for name, out in (('hands', 0), ('gloves', .0035)):
    own = {i for i in helper['body'] if main_arm(co[i].co) and past_wrist(co[i].co) > -.05}
    faces = [tuple(p.vertices) for p in body.data.polygons if all(i in own for i in p.vertices)]
    used = sorted({i for f in faces for i in f}); index = {i: k for k, i in enumerate(used)}
    o = make(name, [co[i].co for i in used], [tuple(index[i] for i in f) for f in faces])
    if name == 'hands':
        layer = body.data.uv_layers[0].data; own_ = o.data.uv_layers[0].data
        kept = [p for p in body.data.polygons if all(i in own for i in p.vertices)]
        for p, q in zip(o.data.polygons, kept):
            for a_, b_ in zip(p.loop_indices, q.loop_indices): own_[a_].uv = layer[b_].uv
    weights_from(body, o, 0)
    if out:
        bm = bmesh.new(); bm.from_mesh(o.data); bm.normal_update()
        for v in bm.verts: v.co += v.normal * (out + .0008 * noise.noise(v.co * 90))
        bm.to_mesh(o.data); bm.free()
        unwrap(o); kind(o, 'knit')
    limit(o)

# ---- Wool around the neck, up to the chin

HEAD = joint['head']
crown = max(co[i].co.z for i in helper['body'])
chin = min((v.co for v in under.data.vertices if abs(v.co.x) < .02 and v.co.z > NECK.z + .03 and v.co.y < HEAD.y - .06), key=lambda p: p.z)
print('CHIN', chin, 'CROWN', crown, 'HEAD', HEAD)
rows = []
for j in range(26):
    t = j / 25
    row = []
    for i in range(72):
        a = TAU * i / 72
        ahead = (1 + math.cos(a)) / 2
        d = Vector((math.sin(a), -math.cos(a), 0))
        # Thick folds lie over each other.
        fat = .010 * math.sin(t * 9.5 + 1.1 * math.sin(a + .7)) + .005 * noise.noise(Vector((d.x * 2.5, d.y * 2.5, t * 5)))
        z0, z1 = NECK.z - .055 - .045 * ahead, NECK.z + .052 + .020 * ahead
        c = Vector((0, NECK.y - .006 - .022 * ahead * t, z0 + (z1 - z0) * math.sin(t * math.pi * .56) / math.sin(math.pi * .56)))
        row.append(c + Vector((d.x * (.080 - .004 * t), d.y * (.080 + .000 * t), 0)) + d * (fat + .012 * (1 - t) * ahead - .020 * ease(.90, 1, t)))
    rows.append(row)
wool = tube('wool', rows, flip=True)
weights_from(under, wool, 8, only=['spine_03', 'neck_01', 'head', 'clavicle_l', 'clavicle_r'])
kind(wool, 'knit')

# ---- Heads: a hood drawn up, a hood that hangs back, a knitted cap and a flying helmet

hc = Vector((0, (min(co[i].co.y for i in helper['scalp']) + max(co[i].co.y for i in helper['scalp'])) / 2, HEAD.z + .085))
print('SKULL', hc)


def skull(d, out):
    hit = skinned.ray_cast(hc + d * .35, -d, .35)[0]
    return hc + d * (((hit - hc).length if hit is not None else .1) + out)


# The hood up. Rings run back from an oval in front of the face, which tilts a little down.
HN, HR = 72, 26
FACE = Vector((0, hc.y - .150, hc.z - .052))
rows = []
for j in range(HR):
    t = j / (HR - 1)
    row = []
    for i in range(HN):
        a = TAU * i / HN
        c, s_ = math.cos(a), math.sin(a)
        oval = FACE + Vector((s_ * .104, .034 * c + .012, c * (.142 if c > 0 else .150)))
        # Directions around the head from the rim to a point behind and above.
        far = Vector((0, .60, .80)).normalized()
        flat = Vector((s_, 0, c))
        ang = t * math.pi * .5
        q = Vector((s_ * .150 * math.cos(ang) ** .72, 0, c * (.158 if c > 0 else .20) * math.cos(ang) ** .72))
        p = Vector((0, hc.y - .045 + .19 * math.sin(ang) ** .9, hc.z - .035 + .055 * math.sin(ang))) + q
        # Below, it widens and lies on the shoulders.
        lower = ease(.15, .95, -c) * ease(.12, .5, t) * (1 - ease(.72, .98, t))
        p += Vector((s_ * .085, .030 * lower, -.055)) * lower
        p = oval.lerp(p, ease(0, .30, t))
        fold = .0065 * math.sin(a * 5 + 9 * t + 2 * noise.noise(Vector((s_, c, t * 2)) * 1.4)) + .012 * noise.noise(Vector((s_ * 1.7, c * 1.7, t * 3 + 4)))
        p += (p - hc).normalized() * fold * max(0, math.sin(math.pi * min(1, t * 1.02))) ** .6
        row.append(p)
    rows.append(row)
hood = tube('hood', rows)
bm = bmesh.new(); bm.from_mesh(hood.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004)
bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary and e.calc_length() < .02 and e.verts[0].co.y > hc.y], sides=0)
# It never touches the skull.
for v in bm.verts:
    d = (v.co - hc); r = d.length; d.normalize()
    need = (skull(d, .020) - hc).length
    if r < need: v.co = hc + d * need
for _ in range(3): bmesh.ops.smooth_vert(bm, verts=[v for v in bm.verts if not v.is_boundary], factor=.4, use_axis_x=True, use_axis_y=True, use_axis_z=True)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
bm.to_mesh(hood.data); bm.free()
if sum(p.normal.dot(p.center - hc) for p in hood.data.polygons) < 0: hood.data.flip_normals()
inside = hood.copy(); inside.data = hood.data.copy(); scene.collection.objects.link(inside); inside.data.flip_normals(); inside.name = 'lining'
for v in inside.data.vertices: v.co -= (v.co - hc).normalized() * .007
for o in (hood, inside):
    unwrap(o)
    weights_from(under, o, 0, only=['head'])
    # Its lower edge stays with the shoulders.
    for v in o.data.vertices:
        w = ease(NECK.z + .085, NECK.z - .02, v.co.z)
        o.vertex_groups['head'].add([v.index], 1 - .8 * w, 'REPLACE'); o.vertex_groups['spine_03'].add([v.index], .8 * w, 'REPLACE')
    limit(o)
kind(hood, 'canvas', .10); kind(inside, 'fur')
rim = [Vector(p) for p in rows[0]]
ruff = roll('ruff', rim, .022, seed=1); rigid(ruff, 'head'); kind(ruff, 'fur', .95)
hood_up = join('hood_up', [hood, inside, ruff])

# The hood down: a heavy fold around the shoulders, thick behind.
rows, edge = [], []
for i in range(64):
    a = TAU * i / 64
    back = (1 - math.cos(a)) / 2
    d = Vector((math.sin(a), -math.cos(a), 0))
    c = Vector((d.x * (.118 + .020 * back), NECK.y + .010 + d.y * (.098 + .035 * back), NECK.z - .040 - .035 * (1 - back) + .030 * back))
    wide, high = .024 + .040 * back ** 1.5, .026 + .034 * back
    ring = []
    for k in range(20):
        b = TAU * k / 20
        fold = 1 + .14 * math.sin(3 * b + 3 * math.sin(a * 2) + a) + .10 * noise.noise(Vector((d.x * 3, d.y * 3, 2 * math.cos(b))))
        ring.append(c + d * math.cos(b) * wide * fold + Vector((0, 0, math.sin(b) * high * fold - .035 * back * max(0, math.cos(b)))))
    rows.append(ring)
    edge.append(c + d * wide * (.25 - .9 * (1 - back)) * .6 + Vector((0, 0, high * .92)))
rows.append(rows[0])
fallen = tube('fallen', rows)
if sum(p.normal.dot(p.center - Vector((p.center.x * .8, NECK.y + (p.center.y - NECK.y) * .8, NECK.z - .04))) for p in fallen.data.polygons) < 0: fallen.data.flip_normals()
kind(fallen, 'canvas')
ruff2 = roll('ruff2', even(edge, 3), .020, seed=2); kind(ruff2, 'fur', .95)
for o in (fallen, ruff2): weights_from(under, o, 10, only=['spine_03', 'clavicle_l', 'clavicle_r', 'neck_01'])
hood_down = join('hood_down', [fallen, ruff2])


def cap(name, low, out, rows_, folds, n=96):
    """Rows from a lower edge, given per angle, up over the skull. The lowest row turns in."""
    rows = []
    for j in range(rows_):
        t = j / (rows_ - 1)
        row = []
        for i in range(n):
            a = TAU * i / n
            e0 = low(a); e = e0 + (math.pi / 2 - .002 - e0) * t
            d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
            row.append(skull(d, out + folds(a, t, d)))
        rows.append(row)
    # Even out ears and nose below it.
    for _ in range(5):
        rows = [rows[0]] + [[(rows[j][i - 1] + rows[j][(i + 1) % n] + rows[j - 1][i] + rows[j + 1][i] + rows[j][i] * 2) / 6 for i in range(n)] for j in range(1, rows_ - 1)] + [rows[-1]]
    first = even(rows[0], 4)
    turn = [[p - (p - Vector((hc.x, hc.y, p.z))).normalized() * (out * .8) + Vector((0, 0, .001)) for p in first], first]
    return tube(name, turn + rows[1:])


def cap_edge(a): return .10 - .40 * ((1 - math.cos(a)) / 2) - .10 * math.sin(a) ** 2


knit = cap('cap', cap_edge, .010, 26, lambda a, t, d: .010 * math.sin(math.pi * min(1, t * .62)) + .0045 * math.sin(3 * a + 6 * t) * math.sin(math.pi * t) + .006 * noise.noise(d * 3 + Vector((3, 1, t * 3))) * math.sin(math.pi * t))
edge = []
for i in range(96):
    a = TAU * i / 96
    for_ = []
    for k in range(9):
        b = TAU * k / 8
        e = cap_edge(a) + .13 + .115 * math.cos(b)
        d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); for_.append(skull(d, .017 + .0065 * math.sin(b)))
    edge.append(for_[:8])
edge = [even(list(c), 6) for c in zip(*edge)]
edge = list(map(list, zip(*edge))); edge.append(edge[0])
turned = tube('turned', edge)
if sum(p.normal.dot(p.center - hc) for p in turned.data.polygons) < 0: turned.data.flip_normals()
if sum(p.normal.dot(p.center - hc) for p in knit.data.polygons) < 0: knit.data.flip_normals()
for o in (knit, turned): rigid(o, 'head'); kind(o, 'knit')
join('cap', [knit, turned])


def helmet_edge(a):
    # Open at the face, down over the ears, and short in the nape.
    side = abs(((a + math.pi) % TAU) - math.pi)
    return .30 - .95 * ease(.55, 1.05, side) + .50 * ease(1.9, 2.5, side)


helm = cap('helmet', helmet_edge, .008, 28, lambda a, t, d: .003 * noise.noise(d * 6) + .0022 * math.exp(-(d.x / .012) ** 2))
if sum(p.normal.dot(p.center - hc) for p in helm.data.polygons) < 0: helm.data.flip_normals()
rigid(helm, 'head'); kind(helm, 'leather')
ring = []
for i in range(96):
    a = TAU * i / 96; e = helmet_edge(a) + .02
    ring.append(skull(Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))), .011))
pile = roll('pile', even(ring, 3), .0065, seed=4); rigid(pile, 'head'); kind(pile, 'fur', .3)
join('helmet', [helm, pile])

# ---- Goggles: two round glasses in metal, with leather to the face, over the eyes or pushed up on the forehead

for name, lift, back, over in (('goggles_on', 0, 0, 'helmet'), ('goggles_up', .068, -.004, None), ('goggles_cap', .068, -.004, 'cap'), ('goggles_helmet', .068, -.004, 'helmet')):
    hat = tree_of(bpy.data.objects[over]) if over else None
    rims, sides, panes = [], [], []
    tilt = Matrix.Rotation(-.42 if lift else -.02, 4, 'X')
    mid = (centers['l'] + centers['r']) / 2 + Vector((0, -.030 + back, lift))
    at = {}
    for s in (1, -1):
        flat = Matrix.Rotation(s * .20, 4, 'Z')
        c = Vector((s * .036, 0, 0)); at[s] = c
        def lens(r, y, squash=.90): return [mid + tilt @ (c + flat @ Vector((math.cos(a) * r, y, math.sin(a) * r * squash))) for a in [TAU * i / 32 for i in range(32)]]
        rims.append(tube('rim', [lens(.0262, .001), lens(.0290, .000), lens(.0296, -.0045), lens(.0282, -.0072), lens(.0258, -.0070), lens(.0252, -.0040)], flip=True))
        panes.append(tube('pane', [lens(.0255, -.0045), lens(.018, -.0068), lens(.009, -.0080), lens(.0004, -.0084)], flip=True))
        # Soft leather from the rim to the skin.
        inner = []
        for k, (r, y) in enumerate(((.0285, .000), (.0300, .006), (.0330, .014), (.0360, .022))):
            ring = lens(r, y)
            if k >= 2:
                out = []
                for p in ring:
                    hit = skinned.ray_cast(p + Vector((0, -.05, 0)), Vector((0, 1, 0)), .12)[0]
                    out.append(p if hit is None else Vector((p.x, min(p.y, hit.y - .001) if k == 3 else min(p.y, hit.y - .004), p.z)))
                ring = even(out, 2)
            inner.append(ring)
        sides.append(tube('side', inner, flip=True))
    sides.append(roll('bridge', [mid + tilt @ Vector((x, -.002 - .004 * math.cos(x * 200), 0)) for x in (-.012, -.006, 0, .006, .012)], .004, close=False, sides=8))
    # The strap runs around the head, over cap or helmet.
    band = []
    for i in range(61):
        a = TAU * (.115 + .77 * i / 60)
        e = (.02 if not lift else .46) - (.02 if not lift else .30) * (1 - math.cos(a)) / 2
        d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); band.append(skull(d, .021))
    ends = [mid + tilt @ Vector((s * .066, .006, 0)) for s in (1, -1)]
    for k in range(8):
        w = 1 - k / 8
        band[k] = band[k].lerp(ends[0], w ** 1.5); band[-1 - k] = band[-1 - k].lerp(ends[1], w ** 1.5)
    if hat:
        # It lies on the hat, whatever the hat's shape.
        for i, p in enumerate(band):
            d = p - hc; n = d.normalized(); hit = hat.ray_cast(hc + n * .35, -n, .35)[0]
            if hit is not None: band[i] = hc + n * ((hit - hc).length + .0035) if 5 < i < 55 else hc + n * max(d.length, (hit - hc).length + .0035)
    for _ in range(6): band = [band[0]] + [(band[i - 1] + band[i] * 2 + band[i + 1]) / 4 for i in range(1, 60)] + [band[-1]]
    sides.append(ribbon(band, .022, lambda p, i: p - Vector((0, hc.y, p.z)), .003, 'gogglestrap'))
    parts = []
    for list_, what in ((rims, 'metal'), (sides, 'leather'), (panes, 'glass')):
        o = join(name + what, list_); rigid(o, 'head'); parts.append(kind(o, what))
    join(name, parts)

# ---- Everything together

for o in trim:
    if o.name.startswith('cuff_boot'): weights_from(under, o, 0, only=['calf_l', 'calf_r']); kind(o, 'fur', .5)
    elif o.name.startswith('cuff_hand'): kind(o, 'fur', .5)
    else:
        low = max(v.co.z for v in o.data.vertices) < WAIST
        if low: hang(o)
        else: weights_from(parka, o, 1)
        kind(o, 'canvas', .25 if low else 0)
for o in leather:
    if o.name.startswith('wriststrap'): kind(o, 'leather'); continue
    weights_from(parka, o, 1); kind(o, 'leather')
for o in metal: weights_from(parka, o, 1); kind(o, 'metal')
hands_ = [o for o in trim + leather if o.name.startswith(('cuff_hand', 'wriststrap'))]
rest = [o for o in trim + leather + metal if o not in hands_]
join('mittens', [mittens] + hands_)
join('clothes', [parka, skirt, trousers, boots, thongs] + rest)

for o in (under, body, balls): bpy.data.objects.remove(o)
scene['skull'] = [*hc]
for o in bpy.data.objects:
    if o.type == 'MESH':
        for m in list(o.modifiers):
            if m.type != 'ARMATURE': o.modifiers.remove(m)
        o.data.name = o.name
        print('PART', o.name, len(o.data.vertices), sum(len(p.vertices) - 2 for p in o.data.polygons))
bpy.ops.wm.save_as_mainfile(filepath=WORK + '/man.blend')
