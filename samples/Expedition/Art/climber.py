"""Build the climber: a MakeHuman body with a face that moves, in clothes made here.

Runs inside Blender 4.5 with the MPFB extension. See ASSETS.md for the downloads and the full command:
  blender -b --python climber.py -- MPFB_DATA WORK

Writes WORK/climber.blend. motion.py adds the clips and exports the rig.
The coat, scarf, hat, belt and rucksack are cut from the body's own surface and settled with a cloth simulation, so they
follow the figure and carry real folds. Blender units are meters, Z up, and the figure faces -Y.
"""
import bpy, bmesh, glob, math, os, random, sys
from mathutils import Matrix, Vector, noise
from mathutils.bvhtree import BVHTree
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
import bl_ext.user_default.mpfb as mpfb

DATA, WORK = sys.argv[sys.argv.index('--') + 1:][:2]
TARGETS = os.path.dirname(mpfb.__file__) + '/data/targets'
TAU = math.tau
random.seed(5)
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
scene = bpy.context.scene

# ---- The body

macro = TargetService.get_default_macro_info_dict()
macro.update(gender=0.0, age=.52, muscle=.62, weight=.42, height=.68, proportions=.72, cupsize=.35, firmness=.6, race=dict(asian=.45, caucasian=.4, african=.15))
body = HumanService.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1, macro_detail_dict=macro)
for name, weight in {'cheek/cheek-bones-incr': .35, 'chin/chin-prominent-incr': .15, 'nose/nose-hump-incr': .15, 'head/head-oval': .3, 'mouth/mouth-angles-up': .25}.items():
    folder, stem = name.split('/')
    whole = f'{TARGETS}/{name}.target.gz'
    for path in [whole] if os.path.exists(whole) else [f'{TARGETS}/{folder}/{s}-{stem}.target.gz' for s in 'lr']:
        TargetService.load_target(body, path, weight=weight)
rig = HumanService.add_builtin_rig(body, 'game_engine')
rig.name = 'Climber'
# The eyeballs turn on bones of their own.
balls = HumanService.add_mhclo_asset(glob.glob(f'{DATA}/eyes/high-poly/*.mhclo')[0], body, asset_type='Eyes', subdiv_levels=0, material_type='GAMEENGINE')
bpy.context.view_layer.update()
centers = {}
for side, s in (('l', 1), ('r', -1)):
    q = [v.co for v in balls.data.vertices if v.co.x * s > 0]
    low, high = [Vector([f(p[k] for p in q) for k in range(3)]) for f in (min, max)]
    centers[side] = (low + high) / 2
bpy.ops.object.select_all(action='DESELECT')
bpy.context.view_layer.objects.active = rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
for side, c in centers.items():
    b = rig.data.edit_bones.new('eye_' + side)
    b.head, b.tail, b.parent = c, c + Vector((0, -.02, 0)), rig.data.edit_bones['head']
bpy.ops.object.mode_set(mode='OBJECT')
bones = {b.name: b for b in rig.data.bones}
joint = {n: b.head_local.copy() for n, b in bones.items()}


def wear(folder, kind):
    o = HumanService.add_mhclo_asset(glob.glob(f'{DATA}/{folder}/*.mhclo')[0], body, asset_type=kind, subdiv_levels=0, material_type='GAMEENGINE')
    o.name = folder.split('/')[-1]
    return o


balls.name = 'high-poly'
eyes, teeth, brows, lashes = balls, wear('teeth/teeth_base', 'Teeth'), wear('eyebrows/eyebrow012', 'Eyebrows'), wear('eyelashes/eyelashes01', 'Eyelashes')
trousers, boots, gloves = wear('clothes/toigo_wool_pants', 'Clothes'), wear('clothes/rehmanpolanski_viking_boots', 'Clothes'), wear('clothes/toigo_gloves_short', 'Clothes')


# ---- Shapes of the face: each target as offsets of the body, then carried over to lashes and brows

def coords(o): return [v.co.copy() for v in o.data.vertices]


def carried(mhclo):
    """The three body vertices and weights that each vertex of a fitted part follows."""
    rows, on = [], False
    for line in open(mhclo, errors='replace'):
        w = line.split()
        if line.startswith('verts'): on = True; continue
        if not on or not w: continue
        if len(w) == 1 and w[0].isdigit(): rows.append(((int(w[0]),) * 3, (1, 0, 0))); continue
        try: rows.append((tuple(map(int, w[:3])), tuple(map(float, w[3:6]))))
        except ValueError: break
    return rows


if body.data.shape_keys:
    # Fix the figure as it is. The body keeps its vertex order, which the face targets need.
    mixed = [v.co.copy() for v in body.data.vertices]
    k = body.shape_key_add(name='all', from_mix=True)
    mixed = [p.co.copy() for p in k.data]
    body.shape_key_clear()
    for v, p in zip(body.data.vertices, mixed): v.co = p

shapes = {}
for path in sorted(glob.glob(f'{DATA}/targets/faceunits/*.target')):
    moved = {}
    for line in open(path):
        w = line.split()
        if len(w) != 4 or w[0].startswith('#'): continue
        # MakeHuman is Y up in decimeters.
        moved[int(w[0])] = Vector((float(w[1]), -float(w[3]), float(w[2]))) * .1
    shapes[os.path.basename(path)[:-7]] = moved
print('SHAPES', len(shapes))

# ---- Tools

def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def apply(o, kinds):
    activate(o)
    for m in list(o.modifiers):
        if m.type in kinds: bpy.ops.object.modifier_apply(modifier=m.name)


def groups(o): return {g.index: g.name for g in o.vertex_groups}


def make(name, points, faces, uvs=None):
    m = bpy.data.meshes.new(name)
    m.from_pydata([tuple(p) for p in points], [], faces)
    o = bpy.data.objects.new(name, m)
    scene.collection.objects.link(o)
    if uvs:
        layer = m.uv_layers.new(name='UVMap')
        for loop in m.loops: layer.data[loop.index].uv = uvs[loop.vertex_index]
    for p in m.polygons: p.use_smooth = True
    return o


def tube(name, rows, closed_u=True, scale=1.0, caps=False):
    """A grid of points as a surface. Rows follow each other, columns close into a ring. UVs are in meters times scale."""
    n, m = len(rows), len(rows[0])
    cols = m + 1 if closed_u else m
    points, uvs, faces = [], [], []
    mean = sum((Vector(rows[n // 2][(i + 1) % m]) - Vector(rows[n // 2][i])).length for i in range(m if closed_u else m - 1))
    along = 0
    for j, row in enumerate(rows):
        if j: along += (Vector(row[0]) - Vector(rows[j - 1][0])).length
        for i in range(cols):
            points.append(row[i % m]); uvs.append((mean * scale * i / (cols - 1), along * scale))
    for j in range(n - 1):
        for i in range(cols - 1):
            a = j * cols + i
            faces.append((a, a + 1, a + cols + 1, a + cols))
    return make(name, points, faces, uvs)


def weights_from(source, o, smooth=3, only=None):
    """Each vertex takes the weights of the nearest place on the source, then neighbors even them out."""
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


def limit(o):
    activate(o)
    for g in list(o.vertex_groups):
        if g.name not in bones: o.vertex_groups.remove(g)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)


def rigid(o, bone):
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    for n in bones: o.vertex_groups.new(name=n)
    o.vertex_groups[bone].add(range(len(o.data.vertices)), 1, 'REPLACE')


def unwrap(o, scale, angle=66):
    """Flat islands with the same number of texels per meter everywhere."""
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


def settle(o, frames, grow=0.0, stiff=15, bend=2.0, pins=None, pressure=0, gravity=1, quality=6):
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
    m.point_cache.frame_start, m.point_cache.frame_end = 1, frames
    for f in range(1, frames + 1): scene.frame_set(f)
    activate(o)
    bpy.ops.object.modifier_apply(modifier=m.name)
    scene.frame_set(1)
    if pins: o.vertex_groups.remove(o.vertex_groups['pins'])


def collider(o, thick=.004):
    m = o.modifiers.new('hit', 'COLLISION')
    o.collision.thickness_outer, o.collision.cloth_friction = thick, 12
    return m


# ---- What the coat is cut from

names = groups(body)
helper = {n: set() for n in ('helper-tights', 'helper-skirt', 'body', 'scalp')}
main = {}
for v in body.data.vertices:
    best = 0
    for e in v.groups:
        n = names[e.group]
        if n in helper: helper[n].add(v.index)
        if n in bones and e.weight > best: best, main[v.index] = e.weight, n

WAIST = joint['spine_01'].z + .055
wrist = {s: joint[f'hand_{s}'] for s in 'lr'}
elbow = {s: joint[f'lowerarm_{s}'] for s in 'lr'}


def past_wrist(p):
    s = 'l' if p.x > 0 else 'r'
    way = (wrist[s] - elbow[s]).normalized()
    return main_arm(p) and (p - wrist[s]).dot(way)


def main_arm(p): return abs(p.x) > abs(joint['lowerarm_l'].x) - .02


tights = helper['helper-tights']
co = body.data.vertices
keep = [i for i in tights if co[i].co.z > WAIST - .10 or main_arm(co[i].co)]
keep = {i for i in keep if not (main_arm(co[i].co) and past_wrist(co[i].co) > -.012) and co[i].co.z < joint['neck_01'].z + .025 and not main.get(i, '').startswith(('thigh', 'calf'))}
faces = [tuple(p.vertices) for p in body.data.polygons if all(i in keep for i in p.vertices)]
used = sorted({i for f in faces for i in f})
index = {i: k for k, i in enumerate(used)}
coat = make('coat', [co[i].co for i in used], [tuple(index[i] for i in f) for f in faces])

# A smooth body below the clothes to rest on: what the clothes touch, without helpers.
under = body.copy(); under.data = body.data.copy(); scene.collection.objects.link(under)
under.name = 'under'
for m in list(under.modifiers):
    if m.type == 'ARMATURE': under.modifiers.remove(m)
apply(under, {'MASK'})
collider(under)

bm = bmesh.new(); bm.from_mesh(coat.data)
bm.normal_update()
bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, WAIST - .016), plane_no=(0, 0, -1), clear_outer=True)
for v in bm.verts:
    arm = main_arm(v.co)
    low = max(0, min(1, (joint['spine_03'].z - v.co.z) / .15))
    v.co += v.normal * (.015 if arm else .019 + .004 * low)
bm.to_mesh(coat.data); bm.free()
s = coat.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = 2
apply(coat, {'SUBSURF'})
# The rims stay where they are, and the cloth between them has more length than it needs.
bm = bmesh.new(); bm.from_mesh(coat.data)
rim = {v.index: 1.0 for v in bm.verts if v.is_boundary}
bm.free()
settle(coat, 34, grow=.075, stiff=22, bend=.9, pins=rim)
scene.frame_set(1)
print('COAT', len(coat.data.vertices))
unwrap(coat, 1)
weights_from(body, coat, 2)
collider(coat, .002)

surface = BVHTree.FromObject(coat, bpy.context.evaluated_depsgraph_get())
skinned = BVHTree.FromObject(under, bpy.context.evaluated_depsgraph_get())


def section(z, count, tree=surface, out=0.0, center=None, reach=.4):
    """Points around the torso at a height, from the front and to the figure's left."""
    c = center or Vector((0, joint['spine_02'].y, z))
    ring = []
    for i in range(count):
        a = TAU * i / count
        d = Vector((math.sin(a), -math.cos(a), 0))
        far = Vector((c.x, c.y, z)) + d * reach
        hit = tree.ray_cast(far, -d, reach)
        p = hit[0] if hit[0] is not None else Vector((c.x, c.y, z)) + d * .12
        # Arms hang beside the torso. Do not take them for it.
        if abs(p.x) > .22: p = Vector((c.x, c.y, z)) + d * .17
        ring.append(p + d * out)
    return ring


def even(ring, times):
    for _ in range(times): ring = [(ring[i - 1] + ring[i] * 2 + ring[(i + 1) % len(ring)]) / 4 for i in range(len(ring))]
    return ring


# ---- The skirt of the coat: open in front with one side over the other, and a pleat behind

COLS, ROWS, KNEE = 56, 17, joint['calf_l'].z + .10
waist = even(section(WAIST - .012, 160, out=.006), 6)
hip = even(section(joint['thigh_l'].z - .005, 160, skinned, out=.042), 14)
length = WAIST - KNEE


def around(ring, t):
    x = (t % 1) * len(ring); i = int(x); return ring[i % len(ring)].lerp(ring[(i + 1) % len(ring)], x - i)


rows = []
for j in range(ROWS):
    t = j / (ROWS - 1)
    row = []
    for i in range(COLS):
        # Runs from the left front around the back to the right front and on over it.
        u = -.035 + 1.07 * i / (COLS - 1)
        over = max(0, (u - .965) / .07) + max(0, (.035 - u) / .07) * 0
        a = around(waist, u)
        b = around(hip, u)
        z = WAIST - .012 - length * t
        c = Vector((0, joint['spine_02'].y, z))
        flat = Vector((a.x, a.y, 0)).lerp(Vector((b.x, b.y, 0)), min(1, t * length / (WAIST - joint['thigh_l'].z)))
        out = Vector((flat.x, flat.y - c.y, 0)).normalized()
        flare = .012 * min(1, t * 8) + .062 * max(0, t - .15) + .024 * t * math.sin(u * TAU * 8 + .6 + math.sin(u * 9)) + .009 * over
        p = Vector((flat.x, flat.y, z)) + out * flare
        # The hem hangs lower behind.
        p.z -= .02 * t * (1 - math.cos(u * TAU)) * .5
        row.append(p)
    rows.append(row)
skirt = tube('skirt', rows, closed_u=False)
weights_from(under, skirt, 0)
for v in skirt.data.vertices:
    t = (WAIST - v.co.z) / length
    side = 'l' if v.co.x > 0 else 'r'
    leg = max(0, min(1, (t - .15) / .9)) * min(1, abs(v.co.x) / .05) * .75
    for g in skirt.vertex_groups: g.remove([v.index])
    up = max(0, .5 - 3 * t)
    skirt.vertex_groups['spine_01'].add([v.index], up, 'REPLACE')
    skirt.vertex_groups['thigh_' + side].add([v.index], leg * (1 - up), 'REPLACE')
    skirt.vertex_groups['pelvis'].add([v.index], (1 - leg) * (1 - up), 'REPLACE')
limit(skirt)

# ---- Details of the coat: collar, front edge, buttons, pockets, cuffs, seams

details, leather, brass = [], [], []


def ribbon(path, width, normal, thick, name, scale=1.0, out=0.0, bevel=.3, over=None):
    """A strap along a path that lies on a surface. normal(p, i) is the way out. It bridges the folds of over."""
    rows = []
    n = len(path)
    lift = [0.0] * n
    if over:
        for i, p in enumerate(path):
            way = (path[min(n - 1, i + 1)] - path[max(0, i - 1)]).normalized()
            up = normal(p, i).normalized()
            side = way.cross(up).normalized()
            up = side.cross(way).normalized()
            for x in (-1.15, -.75, -.4, 0, .4, .75, 1.15):
                q = p + side * x * width / 2
                hit = over.ray_cast(q + up * .035, -up, .06)[0]
                if hit is not None: lift[i] = max(lift[i], (hit - q).dot(up) + .0006)
        lift = [max(lift[max(0, i - 2):i + 3]) for i in range(n)]
        for _ in range(3): lift = [lift[0]] + [(lift[i - 1] + lift[i] * 2 + lift[i + 1]) / 4 for i in range(1, n - 1)] + [lift[-1]]
    for i, p in enumerate(path):
        way = (path[min(n - 1, i + 1)] - path[max(0, i - 1)]).normalized()
        up = normal(p, i).normalized()
        side = way.cross(up).normalized()
        up = side.cross(way).normalized()
        w, h = width / 2, thick
        row = []
        for x, y in ((-1, 0), (-1, 1 - bevel), (-1 + bevel * .4, 1), (0, 1.08), (1 - bevel * .4, 1), (1, 1 - bevel), (1, 0)):
            row.append(p + side * x * w + up * (y * h + out + lift[i]))
        rows.append(row)
    return tube(name, rows, closed_u=False, scale=scale)


def way_out(tree):
    def f(p, i=0):
        hit = tree.find_nearest(p)
        n = hit[1]
        return n if n is not None else Vector((0, -1, 0))
    return f


def on_coat(x, z, front=True, tree=surface):
    d = Vector((0, 1 if front else -1, 0))
    hit = tree.ray_cast(Vector((x, -.5 if front else .5, z)), d)
    return hit[0]


NECK = joint['neck_01']
top_z = max(v.co.z for v in coat.data.vertices)
front_top = on_coat(.035, NECK.z - .075).z
# The front edge, with a double row of buttons.
edge = [on_coat(.052 + .012 * (z / 40), WAIST - .02 + (front_top + .035 - WAIST + .02) * z / 40) for z in range(41)]
edge = [p for p in edge if p is not None]
for _ in range(4): edge = [edge[0]] + [(edge[i - 1] + edge[i] * 2 + edge[i + 1]) / 4 for i in range(1, len(edge) - 1)] + [edge[-1]]
details.append(ribbon(edge, .010, way_out(surface), .0045, 'edge'))


def button(p, n, r=.0105):
    n = n.normalized()
    a = n.orthogonal().normalized(); b = n.cross(a)
    rings = []
    for q, h in ((1, 0), (1, .5), (.92, .8), (.78, .85), (.7, .55), (.0, .5)):
        rings.append([p + (a * math.cos(TAU * i / 14) + b * math.sin(TAU * i / 14)) * r * max(q, .001) + n * (h * .0045 + .001) for i in range(14)])
    return tube('button', rings)


for k in range(4):
    z = WAIST + .045 + k * (front_top - WAIST - .035) / 3.4
    for x in (.034, -.062):
        p = on_coat(x, z)
        if p is not None: brass.append(button(p, way_out(surface)(p)))
# Yoke and side seams as narrow raised lines.
for s in (1, -1):
    seam = [on_coat(s * (.015 + .125 * i / 16), joint['spine_03'].z + .135 - .012 * (i / 16) ** 2, False) for i in range(17)]
    seam = [p for p in seam if p is not None]
    if len(seam) > 4: details.append(ribbon(seam, .006, way_out(surface), .0015, 'seam'))
    # A breast pocket with a flap.
    grid = []
    for j in range(7):
        row = []
        for i in range(9):
            x = s * (.052 + .078 * i / 8); z = joint['spine_03'].z + .072 - .033 * j / 6 - (.008 * (1 - abs(i / 4 - 1)) if j == 6 else 0)
            p = on_coat(x, z)
            if p is None: p = Vector((x, -.12, z))
            n = way_out(surface)(p)
            row.append(p + n * (.0055 if 0 < j < 7 and 0 < i < 8 else .001))
        grid.append(row if s < 0 else row[::-1])
    details.append(tube('flap', grid, closed_u=False))
    p = on_coat(s * .091, joint['spine_03'].z + .046)
    if p is not None: brass.append(button(p + way_out(surface)(p) * .005, way_out(surface)(p), .0075))


def limb_ring(a, b, t, out, count=26, tree=surface):
    """Points around an arm at a share of the way between two joints."""
    c = a.lerp(b, t); way = (b - a).normalized()
    x = way.orthogonal().normalized(); y = way.cross(x)
    ring = []
    for i in range(count):
        d = x * math.cos(TAU * i / count) + y * math.sin(TAU * i / count)
        hit = tree.ray_cast(c, d, .12)
        ring.append((hit[0] if hit[0] is not None else c + d * .035) + d * out)
    return ring


for s in 'lr':
    # A turned cuff over the glove.
    rows = [even(limb_ring(elbow[s], wrist[s], t, o), 2) for t, o in ((.74, .001), (.745, .0065), (.82, .0075), (.90, .0085))]
    a, b = elbow[s], wrist[s]
    last = rows[-1]
    for t, o in ((.97, .0), (1.0, -.0015)): rows.append([p + (b - a) * (t - .90) + (p - (a.lerp(b, .90))).normalized() * o for p in last])
    inner = [p + (a.lerp(b, 1.0) - p).normalized() * .005 for p in rows[-1]]
    rows += [inner, [p - (b - a) * .10 for p in inner]]
    cuff = tube('cuff', rows)
    details.append(cuff)
    strap = [Vector(p) for p in even(limb_ring(elbow[s], wrist[s], .87, .0085, 30), 2)]
    leather.append(ribbon(strap + strap[:2], .016, lambda p, i, s=s: p - elbow[s].lerp(wrist[s], .87), .003, 'cuffstrap'))

# A collar that stands around the neck, open in front.
collar = []
CC = 44
for j in range(9):
    t = j / 8
    row = []
    for i in range(CC):
        u = .07 + .86 * i / (CC - 1)
        a = TAU * u
        d = Vector((math.sin(a), -math.cos(a) , 0))
        rx, ry = .068 + .006 * t, .069 + .006 * t
        c = Vector((0, NECK.y - .004 + .010 * t, NECK.z - .040 - .038 * (1 + math.cos(a)) / 2 + .050 * math.sin(t * math.pi * .5)))
        fold = max(0, t - .72) / .28
        row.append(c + Vector((d.x * (rx + .008 * fold), d.y * (ry + .008 * fold), -.022 * fold ** 2)))
    collar.append(row)
collar = tube('collar', collar, closed_u=False)
m = collar.modifiers.new('t', 'SOLIDIFY'); m.thickness, m.offset = .005, 1
apply(collar, {'SOLIDIFY'})
details.append(collar)

# ---- Belt

around_belt = even(section(WAIST - .004, 72, out=.0065), 8)
belt = ribbon(around_belt + around_belt[:2], .042, lambda p, i: Vector((p.x, p.y - joint['spine_02'].y, 0)), .0042, 'belt', over=surface)
leather.append(belt)
front = around_belt[0]
for w, h, d in ((.031, .029, .0032),):
    pts = []
    for i in range(33):
        a = TAU * i / 32
        c, s_ = math.cos(a), math.sin(a)
        r = 1 / max(abs(c) ** 5 + abs(s_) ** 5, 1e-6) ** .2
        pts.append(front + Vector((c * w * r * .82, -.0085, s_ * h * r * .92)))
    rows = [[p + (Vector((p.x - front.x, 0, p.z - front.z)).normalized() * math.cos(b) + Vector((0, -1, 0)) * math.sin(b)) * d for b in [TAU * k / 8 for k in range(8)]] for p in pts]
    brass.append(tube('buckle', rows))
    brass.append(tube('prong', [[front + Vector((x, -.012 + .0018 * math.sin(b), .0018 * math.cos(b))) for b in [TAU * k / 6 for k in range(6)]] for x in (-.026, 0, .028)]))

# ---- Scarf: two turns around the neck with folds along its length

def scarf_turn(height, spread, thick, phase, drop, name):
    rows = []
    N, M = 120, 34
    for i in range(N):
        a = TAU * i / N
        d = Vector((math.sin(a), -math.cos(a), 0))
        ahead = (1 + math.cos(a)) / 2
        c = Vector((d.x * (.074 + spread), NECK.y - .006 + d.y * (.070 + spread + .012 * ahead), NECK.z + height - drop * ahead ** 1.5 + .006 * math.sin(3 * a + phase)))
        row = []
        for k in range(M):
            b = TAU * k / M
            fold = .15 * math.sin(4 * b + 1.6 * math.sin(a + phase) + phase) + .10 * math.sin(7 * b - 2.1 * math.sin(2 * a + phase) + 2 * phase)
            fold += .12 * noise.noise(Vector((d.x * 2.4 + phase, d.y * 2.4, 2.2 * math.cos(b)))) + .06 * noise.noise(Vector((d.x * 9 + phase, d.y * 9, 3 * math.sin(b))))
            w = 1 + .12 * math.sin(2 * a + phase * 1.7)
            up, out = math.cos(b) * thick * 1.55 * (1 + fold) * w, math.sin(b) * thick * .78 * (1 + 1.25 * fold)
            # The lower edge lies on the shoulders, so it leans out.
            row.append(c + d * (out + .30 * max(0, -up)) + Vector((0, 0, up)))
        rows.append(row)
    rows.append(rows[0])
    return tube(name, rows)


scarf = join('scarf', [scarf_turn(.012, .014, .027, .4, .040, 'turn1'), scarf_turn(-.016, .030, .028, 2.3, .062, 'turn2')])
# The knot at the left where both ends come out.
knot = []
KN = Vector((.052, NECK.y - .100, NECK.z - .058))
for i in range(17):
    t = i / 16
    c = KN + Vector((.030 * (t - .5), -.012 * math.sin(math.pi * t), .062 * (.5 - t)))
    knot.append([c + Vector((math.cos(b), -.75 * math.sin(b), .3 * math.cos(b))) * (.016 + .017 * math.sin(math.pi * min(1, .12 + t * .8))) * (1 + .13 * math.sin(5 * b + 3 * t)) for b in [TAU * k / 22 for k in range(22)]])
scarf = join('scarf', [scarf, tube('knot', knot)])
# Its two ends are single layers that the game moves as cloth. They hang from the knot.
tails = []
for k, (wide, long, lean, off) in enumerate(((.150, .50, .10, .000), (.135, .40, -.03, .011))):
    rows = []
    for j in range(27):
        t = j / 26
        row = []
        for i in range(11):
            u = i / 10 - .5
            # The cloth is gathered in the knot and opens below it.
            open_ = .30 + .70 * min(1, t * 4) ** .7
            x = KN.x - .012 + u * wide * open_ + lean * long * t
            z = KN.z - .012 - long * t
            hit = on_coat(x, z)
            y = min(hit.y if hit is not None else KN.y, KN.y + .05 * min(1, t * 5)) - .016 - off - .010 * (1 - min(1, t * 3)) * math.cos(u * TAU * 2.5) - .006 * math.sin(u * 9 + t * 5)
            row.append(Vector((x, y, z)))
        rows.append(row)
    for _ in range(3):
        for j in range(1, 26):
            for i in range(11): rows[j][i].y = (rows[j - 1][i].y + rows[j][i].y * 2 + rows[j + 1][i].y) / 4
    tails.append(tube(f'tail{k}', rows, closed_u=False))
    rigid(tails[-1], 'spine_03')

# ---- Hat: knitted wool over the scalp with a turned brim

H = joint['head']
crown = max(co[i].co.z for i in helper['body'])
hc = Vector((0, sum(co[i].co.y for i in helper['scalp']) / len(helper['scalp']), H.z + .085))
HAT = []
# Two purl and two knit columns make a rib. Five points across each of them.
RIBS = 72
HN = RIBS * 5


def skull(a, e, out):
    d = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e)))
    hit = skinned.ray_cast(hc + d * .3, -d, .3)
    return (hit[0] if hit[0] is not None else hc + d * .1) + d * out


def rim_height(a):
    # Lower at the ears and the nape than on the brow.
    return .004 - .058 * (1 - math.cos(a)) / 2 - .012 * math.sin(a) ** 2


def brim(a, up, out):
    ahead = Vector((math.sin(a), -math.cos(a), 0))
    z = hc.z + rim_height(a) + up
    hit = skinned.ray_cast(Vector((hc.x, hc.y, z)) + ahead * .3, -ahead, .3)
    base = hit[0] if hit[0] is not None else Vector((hc.x, hc.y, z)) + ahead * .08
    # Pass over the ears.
    flat = Vector((hc.x + ahead.x * .083, hc.y + ahead.y * .102, z))
    r = min((base - Vector((hc.x, hc.y, z))).length, (flat - Vector((hc.x, hc.y, z))).length + .004)
    return Vector((hc.x, hc.y, z)) + ahead * (r + out)


def ribbed(ring, center, tall):
    """Push every fifth point in, along the way out from the middle."""
    out = []
    for i, p in enumerate(ring):
        d = Vector((p.x - center.x, p.y - center.y, 0)).normalized()
        out.append(p + d * tall * (math.cos(TAU * i / 5) * .75 + .25 * math.cos(2 * TAU * i / 5)))
    return out


for up, out, tall in ((.016, .001, 0), (.006, .002, .0006), (.0, .0035, .001), (-.0028, .0062, .0016), (-.0012, .0098, .0019), (.004, .0122, .0021), (.014, .0134, .0022), (.026, .0138, .0022), (.038, .0137, .0022),
                      (.050, .0132, .0022), (.057, .0118, .002), (.0605, .0094, .0016), (.0600, .0070, .001), (.0570, .0058, .0010)):
    ring = even([brim(TAU * i / HN, up, out) for i in range(HN)], 60)
    # The turned edge is worn unevenly.
    ring = [p + Vector((0, 0, .0022 * math.sin(3 * TAU * i / HN + .8) + .0012 * math.sin(7 * TAU * i / HN + 2.1))) for i, p in enumerate(ring)]
    HAT.append(ribbed(ring, hc, tall))
start = even(HAT[-1], 30)
apex = Vector((0, hc.y + .020, crown + .034))
for k in range(1, 33):
    t = k / 32
    ring = []
    for i, p in enumerate(start):
        a = TAU * i / HN
        flat = (p - Vector((hc.x, hc.y, p.z)))
        q = Vector((hc.x, hc.y, p.z)).lerp(Vector((apex.x, apex.y, p.z)), t) + flat * max(math.cos(t * math.pi / 2) ** .66 * (1 + .07 * math.sin(min(1, t * 1.6) * math.pi)), .004)
        q.z = p.z + (apex.z - p.z) * math.sin(t * math.pi / 2) ** .92
        # The knit slumps into a few soft folds behind and over the turned edge.
        back, d = (1 - math.cos(a)) / 2, flat.normalized()
        q += d * .0030 * math.sin(math.pi * t) * math.sin(3 * a + 5 * t + 1)
        q += (d * .8 + Vector((0, 0, .5))) * .0065 * (.25 + .75 * back) * math.sin(math.pi * t) * math.sin(t * 9.5 - 1.2 * math.cos(a - .6) + .4)
        q += d * .004 * noise.noise(Vector((d.x * 2.2, d.y * 2.2, t * 3 + 5)))
        ring.append(q)
    HAT.append(ribbed(ring, Vector((hc.x + (apex.x - hc.x) * t, hc.y + (apex.y - hc.y) * t, 0)), .0021 * min(1, t * 6) * min(1, (1 - t) * 3.2)))
hat = tube('hat', HAT)
# Eight columns of stitches on the picture of the knit, one for every rib.
KNIT = 24
for loop in hat.data.loops: hat.data.uv_layers[0].data[loop.index].uv.x = loop.vertex_index % (HN + 1) / HN * RIBS / 8 / KNIT
rigid(hat, 'head')

# ---- Rucksack: canvas with leather straps and a rolled blanket on top

BACK = joint['spine_02'].y
pack_z = (joint['spine_02'].z - .015, joint['spine_03'].z + .175)
face_y = max(p.y for p in section(joint['spine_03'].z + .05, 60) if abs(p.x) < .09) + .004
rows = []
PN, PR = 48, 22
for j in range(PR + 1):
    t = j / PR
    row = []
    z = pack_z[0] + (pack_z[1] - pack_z[0]) * t
    grow = min(1, math.sin(min(1, max(0, t * 5)) * math.pi / 2)) * min(1, math.sin(min(1, (1 - t) * 6) * math.pi / 2))
    grow = max(grow, .02)
    for i in range(PN):
        a = TAU * i / PN
        c, s_ = math.cos(a), math.sin(a)
        r = 1 / (abs(c) ** 3.2 + abs(s_) ** 3.2) ** (1 / 3.2)
        w, d = .137 + .012 * math.sin(math.pi * (1 - t)), .068 + .020 * math.sin(math.pi * min(1, (1 - t) * 1.1))
        row.append(Vector((c * w * r * (.35 + .65 * grow), face_y + d + s_ * d * r * (.35 + .65 * grow), z)))
    rows.append(row)
pack = tube('pack', rows)
unwrap_scale = 1
bm = bmesh.new(); bm.from_mesh(pack.data); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); bmesh.ops.holes_fill(bm, edges=bm.edges, sides=0); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(pack.data); bm.free()
bpy.ops.object.select_all(action='DESELECT')
pin = {v.index: 1.0 for v in pack.data.vertices if v.co.y < face_y + .012}
settle(pack, 26, grow=.05, stiff=16, bend=1.6, pins=pin, pressure=1.6, gravity=.8)
for v in pack.data.vertices:
    # A loaded top lies flat under its flap.
    if v.co.z > pack_z[1] - .02: v.co.z = pack_z[1] - .02 + (v.co.z - pack_z[1] + .02) * .3
s = pack.modifiers.new('s', 'SUBSURF'); s.levels = 1
apply(pack, {'SUBSURF'})
unwrap(pack, 1)
packed = BVHTree.FromObject(pack, bpy.context.evaluated_depsgraph_get())


def on_pack(x, z): return packed.ray_cast(Vector((x, 1, z)), Vector((0, -1, 0)))[0]


canvas = [pack]
# The flap folds over the top and hangs down behind.
grid = []
for j in range(18):
    t = j / 17
    row = []
    for i in range(17):
        x = (-.128 + .256 * i / 16) * (1 - .06 * t)
        if t < .4:
            q = t / .4
            y = face_y + .02 + (.145) * q
            hit = packed.ray_cast(Vector((x * .82, min(y, face_y + .125), pack_z[1] + .3)), Vector((0, 0, -1)))[0]
            if hit is not None: hit = Vector((x, y, hit.z - .012 * abs(i / 8 - 1) ** 3))
            p = (hit if hit is not None else Vector((x, y, pack_z[1]))) + Vector((0, .002, .012))
        else:
            q = (t - .4) / .6
            z = pack_z[1] - .012 - .135 * q - (.012 * (1 - (i / 8 - 1) ** 2) * q)
            hit = on_pack(x * .96, z)
            p = (hit if hit is not None else Vector((x, face_y + .15, z))) + Vector((0, .012, 0))
        row.append(p)
    grid.append(row)
for _ in range(2):
    for j in range(1, 17):
        for i in range(17): grid[j][i] = (grid[j - 1][i] + grid[j][i] * 2 + grid[j + 1][i]) / 4
flap = tube('flap', grid, closed_u=False)
m = flap.modifiers.new('t', 'SOLIDIFY'); m.thickness, m.offset = .004, 1
m = flap.modifiers.new('s', 'SUBSURF'); m.levels = 1
apply(flap, {'SOLIDIFY', 'SUBSURF'})
canvas.append(flap)
flapped = BVHTree.FromObject(flap, bpy.context.evaluated_depsgraph_get())
for s in (1, -1):
    # Two straps close the flap.
    line = []
    for i in range(22):
        z = pack_z[1] - .02 - .235 * i / 21
        a = flapped.ray_cast(Vector((s * .066, 1, z)), Vector((0, -1, 0)))[0]
        b = on_pack(s * .066, z)
        p = max([q for q in (a, b) if q is not None], key=lambda q: q.y, default=None)
        if p is not None: line.append(p + Vector((0, .001, 0)))
    for _ in range(3): line = [line[0]] + [(line[i - 1] + line[i] * 2 + line[i + 1]) / 4 for i in range(1, len(line) - 1)] + [line[-1]]
    leather.append(ribbon(line, .019, lambda p, i: Vector((0, 1, 0)), .0032, 'packstrap'))
    at = line[14]
    pts = [at + Vector((math.cos(a) * .0135, .0045, math.sin(a) * .011)) for a in [TAU * k / 20 for k in range(21)]]
    brass.append(tube('packbuckle', [[p + (Vector((p.x - at.x, 0, p.z - at.z)).normalized() * math.cos(b) + Vector((0, 1, 0)) * math.sin(b)) * .0019 for b in [TAU * k / 6 for k in range(6)]] for p in pts]))

    # Shoulder strap: from the top of the pack over the shoulder, down the chest and under the arm to its foot.
    marks = []
    x0 = s * .088
    for i in range(30):
        a = math.pi * (i / 29)
        # Over the shoulder in an arc seen from the side.
        d = Vector((0, math.cos(a), math.sin(a)))
        origin = Vector((x0 + s * .026 * math.sin(a), joint['spine_03'].y, joint['clavicle_l'].z - .02))
        hit = surface.ray_cast(origin + d * .4, -d, .4)[0]
        if hit is not None: marks.append(hit)
    chest = marks[-1]
    for i in range(1, 22):
        t = i / 21
        x = s * (abs(chest.x) + (.128 - abs(chest.x)) * t ** 1.5)
        z = chest.z + (WAIST + .035 - chest.z) * t
        hit = on_coat(x, z)
        if hit is not None: marks.append(hit)
    base = marks[-1]
    for i in range(1, 12):
        a = math.pi * .10 + (math.pi * .72) * i / 11
        z = base.z - .012 * i / 11
        d = Vector((s * math.sin(a), -math.cos(a), 0))
        c = Vector((0, joint['spine_02'].y, z))
        hit = surface.ray_cast(c, d, .3)[0]
        if hit is not None and abs(hit.x) < .19: marks.append(hit)
    # Keep the order along the way, then smooth.
    clean = [marks[0]]
    for p in marks[1:]:
        if .006 < (p - clean[-1]).length < .12: clean.append(p)
    for _ in range(14): clean = [clean[0]] + [(clean[i - 1] + clean[i] * 2 + clean[i + 1]) / 4 for i in range(1, len(clean) - 1)] + [clean[-1]]
    # The leather is too stiff to follow each fold.
    ups = [way_out(surface)(p) for p in clean]
    for _ in range(30): ups = [ups[0]] + [((ups[i - 1] + ups[i] * 2 + ups[i + 1]) / 4).normalized() for i in range(1, len(ups) - 1)] + [ups[-1]]
    leather.append(ribbon(clean, .034, lambda p, i: ups[i], .0045, 'strap', over=surface))

roll = []
RC = Vector((0, face_y + .060, pack_z[1] + .040))
for i in range(41):
    x = -.185 + .37 * i / 40
    end = min(1, (.185 - abs(x)) / .008)
    pinch = 1 - .13 * math.exp(-((abs(x) - .095) / .012) ** 2)
    roll.append([RC + Vector((x, math.cos(b) * .050 * pinch * (.9 + .1 * end) * (1 + .03 * math.sin(3 * b + x * 20)), math.sin(b) * .047 * pinch * (.9 + .1 * end) * (1 + .03 * math.sin(2 * b + x * 31)))) for b in [TAU * k / 28 for k in range(28)]])
# The ends show the turns of the blanket.
def spiral(x, s):
    rows = []
    for k in range(9):
        r = .045 * (1 - k / 8.2)
        rows.append([RC + Vector((x - s * (.006 if k % 2 else 0) , math.cos(b) * r, math.sin(b) * r * .94)) for b in [TAU * q / 28 for q in range(28)]])
    return rows
blanket = join('blanket', [tube('roll', roll), tube('end1', spiral(-.185, -1)), tube('end2', spiral(.185, 1))])
for x in (-.095, .095):
    ring = [RC + Vector((x, math.cos(b) * .0465, math.sin(b) * .0440)) for b in [TAU * k / 30 for k in range(32)]]
    leather.append(ribbon(ring, .017, lambda p, i: p - RC - Vector((p.x - RC.x, 0, 0)), .003, 'rollstrap'))

# A coil of rope on the right side of the pack.
ropes = []
for k in range(5):
    pts = []
    for i in range(41):
        a = TAU * i / 40
        pts.append(Vector((-.150 - .010 * (k % 2) - .006 * math.sin(a * 2 + k), face_y + .075 + (.052 + .003 * (k % 3)) * math.sin(a) + .004 * k - .008, pack_z[0] + .145 + (.115 + .005 * (k % 2)) * math.cos(a) - .004 * k)))
    rows = []
    for i, p in enumerate(pts):
        way = (pts[(i + 1) % 40] - pts[(i - 1) % 40]).normalized()
        x = Vector((1, 0, 0)); y = way.cross(x).normalized()
        rows.append([p + (x * math.cos(b) + y * math.sin(b)) * .0062 for b in [TAU * q / 9 for q in range(9)]])
    ropes.append(tube('rope', rows))
rope = join('rope', ropes)

canvas = join('canvas', canvas)
for o in (canvas, blanket, rope): rigid(o, 'spine_03')

brass = join('brass', brass)
leather = join('leather', leather)
details = join('trim', details)
for o in (leather, details, scarf, brass): weights_from(coat, o, 1)
weights_from(under, scarf, 6)
# Buckles are stiff, and whatever hangs on the pack follows the pack.
for o in (leather, brass):
    behind = [v.index for v in o.data.vertices if v.co.y > face_y + .02]
    for g in o.vertex_groups: g.remove(behind)
    o.vertex_groups['spine_03'].add(behind, 1, 'REPLACE')
activate(coat)
coat = join('coat', [coat, details])

# ---- Trousers into the boots, and only as much skin as shows

top = max(v.co.z for v in boots.data.vertices)
for o in (trousers, boots, gloves, eyes, teeth, brows, lashes):
    if o.data.shape_keys: activate(o); bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
    for m in list(o.modifiers):
        if m.type not in ('ARMATURE',): o.modifiers.remove(m)
for v in trousers.data.vertices:
    if v.co.z < top + .01:
        s = 'l' if v.co.x > 0 else 'r'
        a, b = joint[f'calf_{s}'], joint[f'foot_{s}']
        t = max(0, min(1, (v.co - a).dot(b - a) / (b - a).length_squared))
        axis = a.lerp(b, t)
        k = max(0, min(1, (top + .01 - v.co.z) / .10))
        v.co = axis + (v.co - axis) * (1 - .36 * k)
for o in (trousers, boots, gloves):
    s = o.modifiers.new('s', 'SUBSURF'); s.levels = 1
    activate(o)
    bpy.ops.object.modifier_move_to_index(modifier=s.name, index=0)
    apply(o, {'SUBSURF'})
    limit(o)

bpy.data.objects.remove(under)
scene['shapes'] = {n: [[i, *v] for i, v in m.items()] for n, m in shapes.items()}
scene['follow'] = {n: [[*a, *b] for a, b in carried(glob.glob(f'{DATA}/{p}/*.mhclo')[0])] for n, p in (('brows', 'eyebrows/eyebrow012'), ('lashes', 'eyelashes/eyelashes01'), ('teeth', 'teeth/teeth_base'))}
for v in eyes.data.vertices:
    for g in eyes.vertex_groups: g.remove([v.index])
for side, s in (('l', 1), ('r', -1)):
    g = eyes.vertex_groups.get('eye_' + side) or eyes.vertex_groups.new(name='eye_' + side)
    g.add([v.index for v in eyes.data.vertices if v.co.x * s > 0], 1, 'REPLACE')
scene['scalp'] = sorted(helper['scalp'])
scene['headwear'] = [*hc]
teeth.name = 'teeth'
brows.name, lashes.name, eyes.name, trousers.name, boots.name, gloves.name, body.name = 'brows', 'lashes', 'eyes', 'trousers', 'boots', 'gloves', 'body'
for o in bpy.data.objects:
    if o.type == 'MESH':
        for m in list(o.modifiers):
            if m.type == 'COLLISION': o.modifiers.remove(m)
        print('PART', o.name, len(o.data.vertices), sum(len(p.vertices) - 2 for p in o.data.polygons))
bpy.ops.wm.save_as_mainfile(filepath=WORK + '/climber.blend')
