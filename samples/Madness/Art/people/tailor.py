"""The body that all clothes are cut on, and the tools of the tailor: tubes, ribbons, rolls, cloth that settles, and weights from the nearest place.

man.py and table.py import everything from here, with PACKS and WORK as their arguments. Blender units are metres, Z up, and he faces -Y.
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
