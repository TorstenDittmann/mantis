"""Build the faces of the expedition on the body of man.py: the head with its shapes, eyes, teeth, brows and lashes, and the picture of the skin.

  blender -b --python heads.py -- PACKS OUTPUT [NAME ...]

Writes OUTPUT/head_NAME.glb without pictures, and OUTPUT/skin_NAME.jpg. All heads have the same points in the same order and the same skeleton as the
man, so his clips fit all of them. Nobody here is a real person: each face is a set of numbers for the CC0 MakeHuman base.
"""
import bpy, bmesh, glob, math, os, sys
import numpy as np
from mathutils import Vector
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
import bl_ext.user_default.mpfb as mpfb

DATA, OUT, *ONLY = sys.argv[sys.argv.index('--') + 1:]
TARGETS = os.path.dirname(mpfb.__file__) + '/data/targets'
scene = bpy.context.scene

# Which numbers make which face. The names are MakeHuman's targets: "folder/name", and l- and r- are added where a face has two of them.
FACES = {
    # A geologist of fifty-four, long and dry, who has slept badly for a year.
    'dyer': dict(skin='middleage_caucasian_male', brows='eyebrow008', shape={'head/head-rectangular': .55, 'head/head-age-incr': .55, 'head/head-fat-decr': .5, 'nose/nose-hump-incr': .45, 'nose/nose-scale-vert-incr': .30, 'nose/nose-point-width-decr': .2,
        'cheek/cheek-inner-decr': .5, 'cheek/cheek-bones-incr': .4, 'mouth/mouth-upperlip-volume-decr': .4, 'mouth/mouth-lowerlip-volume-decr': .3, 'mouth/mouth-angles-down': .25, 'eyes/eye-bag-incr': .5, 'eyes/eye-eyefold-down': .4, 'chin/chin-height-incr': .25,
        'forehead/forehead-scale-vert-incr': .3, 'ears/ear-scale-incr': .25, 'mouth/mouth-laugh-lines-in': .5}),
    # Twenty-three, quick and thin, all eyes. The one people like at once.
    'danforth': dict(skin='young_caucasian_male', brows='eyebrow010', shape={'head/head-oval': .5, 'head/head-fat-decr': .55, 'head/head-triangular': .3, 'cheek/cheek-bones-incr': .35, 'cheek/cheek-volume-decr': .4, 'nose/nose-width2-decr': .35, 'nose/nose-point-up': .15,
        'nose/nose-scale-horiz-decr': .25, 'eyes/eye-scale-incr': .30, 'eyes/eye-height2-incr': .25, 'mouth/mouth-scale-horiz-incr': .15, 'mouth/mouth-angles-up': .25, 'chin/chin-width-decr': .35, 'chin/chin-prominent-incr': .15, 'ears/ear-wing-incr': .45, 'asym/asym-brown-1-l': .3}),
    # A biologist of fifty who fills a tent: broad, bearded, never in doubt.
    'lake': dict(skin='jartur69_middleage_slavic_male_with_genitals_and_beard', brows='eyebrow006', shape={'head/head-square': .55, 'head/head-fat-incr': .35, 'head/head-age-incr': .35, 'nose/nose-scale-horiz-incr': .35, 'nose/nose-volume-incr': .35, 'nose/nose-curve-convex': .3,
        'chin/chin-width-incr': .5, 'chin/chin-prominent-incr': .35, 'forehead/forehead-scale-vert-incr': .35, 'forehead/forehead-temple-incr': .3, 'eyebrows/eyebrows-trans-down': .3, 'eyes/eye-bag-incr': .25, 'neck/neck-scale-horiz-incr': .3, 'cheek/cheek-volume-incr': .3}),
    # Twenty-four, freckled, cheerful, with a gap in his moustache.
    'gedney': dict(skin='toigo_light_skin_male_freckles', brows='eyebrow002', shape={'head/head-round': .5, 'head/head-fat-incr': .15, 'nose/nose-point-up': .45, 'nose/nose-scale-vert-decr': .3, 'nose/nose-width3-incr': .25, 'cheek/cheek-volume-incr': .35, 'cheek/cheek-bones-incr': .2,
        'mouth/mouth-angles-up': .45, 'mouth/mouth-scale-horiz-incr': .3, 'mouth/mouth-dimples-in': .5, 'chin/chin-cleft-incr': .4, 'chin/chin-height-decr': .2, 'ears/ear-wing-incr': .3, 'eyes/eye-trans-out': .15}),
    # An engineer of forty-five with a boxer's nose and a level look.
    'pabodie': dict(skin='toigo_light_skin_male_bronze', brows='eyebrow004', shape={'head/head-square': .35, 'head/head-age-incr': .3, 'head/head-diamond': .2, 'nose/nose-scale-horiz-incr': .25, 'nose/nose-hump-incr': .35, 'nose/nose-compression-compress': .25, 'asym/asym-nose-1-l': .5,
        'chin/chin-prominent-incr': .45, 'chin/chin-width-incr': .3, 'chin/chin-cleft-incr': .3, 'mouth/mouth-upperlip-volume-decr': .3, 'eyebrows/eyebrows-trans-down': .35, 'eyes/eye-eyefold-down': .35, 'cheek/cheek-bones-incr': .45, 'cheek/cheek-inner-decr': .3}),
    # Four more faces for all the others, whom beard, cap and glasses tell apart.
    'old': dict(skin='old_caucasian_male', brows='eyebrow008', shape={'head/head-age-incr': .8, 'head/head-rectangular': .3, 'nose/nose-volume-incr': .4, 'nose/nose-point-down': .3, 'ears/ear-scale-incr': .4, 'eyes/eye-bag-incr': .5, 'mouth/mouth-lowerlip-volume-decr': .3, 'cheek/cheek-inner-decr': .4}),
    'broad': dict(skin='jartur69_old_slavic_male_with_genitals_and_beard', brows='eyebrow006', shape={'head/head-round': .4, 'head/head-fat-incr': .4, 'nose/nose-width2-incr': .4, 'nose/nose-scale-vert-decr': .2, 'cheek/cheek-bones-incr': .5, 'eyes/eye-height2-decr': .35, 'chin/chin-width-incr': .4, 'head/head-age-incr': .3}),
    'dark': dict(skin='mindfront_skin_male_african_middleage', brows='eyebrow004', shape={'head/head-oval': .3, 'nose/nose-scale-horiz-incr': .6, 'nose/nose-flaring-incr': .4, 'mouth/mouth-upperlip-volume-incr': .5, 'mouth/mouth-lowerlip-volume-incr': .5, 'cheek/cheek-bones-incr': .4, 'forehead/forehead-nubian-incr': .3, 'chin/chin-prognathism-incr': .15}),
    'lean': dict(skin='mindfront_aksel_skin', brows='eyebrow010', shape={'head/head-invertedtriangular': .4, 'head/head-fat-decr': .3, 'nose/nose-greek-incr': .4, 'nose/nose-scale-depth-incr': .2, 'cheek/cheek-inner-decr': .3, 'chin/chin-height-incr': .3, 'eyes/eye-corner1-up': .3, 'mouth/mouth-scale-horiz-decr': .2, 'ears/ear-lobe-incr': .3}),
}
# What no line and no fear of this story needs stays out of the file.
SKIP = {'jawForward', 'jawLeft', 'jawRight', 'tongueOut', 'mouthLeft', 'mouthRight', 'mouthShrugUpper', 'eyeLookInLeft', 'eyeLookInRight', 'eyeLookOutLeft', 'eyeLookOutRight', 'mouthRollUpper'}


def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def targets(name):
    whole = f'{TARGETS}/{name}.target.gz'
    if os.path.exists(whole): return [whole]
    folder, stem = name.split('/')
    both = [f'{TARGETS}/{folder}/{s}-{stem}.target.gz' for s in 'lr']
    if not all(map(os.path.exists, both)): raise FileNotFoundError(name)
    return both


def carried(mhclo):
    """The three body points and weights that each point of a fitted part follows."""
    rows, on = [], False
    for line in open(mhclo, errors='replace'):
        w = line.split()
        if line.startswith('verts'): on = True; continue
        if not on or not w: continue
        if len(w) == 1 and w[0].isdigit(): rows.append(((int(w[0]),) * 3, (1, 0, 0))); continue
        try: rows.append((tuple(map(int, w[:3])), tuple(map(float, w[3:6]))))
        except ValueError: break
    return rows


units = {}
for path in sorted(glob.glob(f'{DATA}/targets/faceunits/*.target')):
    moved = {}
    for line in open(path):
        w = line.split()
        # MakeHuman is Y up in decimetres.
        if len(w) == 4 and not w[0].startswith('#'): moved[int(w[0])] = Vector((float(w[1]), -float(w[3]), float(w[2]))) * .1
    units[os.path.basename(path)[:-7]] = moved
units = {n: s for n, s in units.items() if n not in SKIP}


def ease(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


def export(name, parts, rig):
    bpy.ops.object.select_all(action='DESELECT')
    for o in [rig] + parts: o.select_set(True); o.hide_render = False
    bpy.ops.export_scene.gltf(filepath=f'{OUT}/head_{name}.glb', export_format='GLB', use_selection=True, export_animations=False, export_vertex_color='ACTIVE', export_active_vertex_color_when_no_material=True, export_materials='EXPORT', export_image_format='NONE',
        export_tangents=False, export_morph=True, export_morph_normal=False, export_all_influences=False, export_yup=True, export_apply=False)


def build(name, face):
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    macro = TargetService.get_default_macro_info_dict()
    macro.update(gender=1.0, age=.56, muscle=.60, weight=.52, height=.56, proportions=.62, race=dict(asian=0.0, caucasian=1.0, african=0.0))
    body = HumanService.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1, macro_detail_dict=macro)
    # The skeleton comes before the face, so it is the same for everybody.
    rig = HumanService.add_builtin_rig(body, 'game_engine'); rig.name = 'Man'
    for target, weight in face['shape'].items():
        for path in targets(target): TargetService.load_target(body, path, weight=weight)

    def wear(path, kind):
        return HumanService.add_mhclo_asset(path, body, asset_type=kind, subdiv_levels=0, material_type='GAMEENGINE')
    files = dict(eyes=f'{DATA}/eyes/high-poly/high-poly.mhclo', teeth=f'{DATA}/teeth/teeth_base/teeth_base.mhclo', brows=glob.glob(f'{DATA}/eyebrows/{face["brows"]}/*.mhclo')[0], lashes=f'{DATA}/eyelashes/eyelashes01/eyelashes01.mhclo')
    worn = {n: wear(path, {'eyes': 'Eyes', 'teeth': 'Teeth', 'brows': 'Eyebrows', 'lashes': 'Eyelashes'}[n]) for n, path in files.items()}
    bpy.context.view_layer.update()
    k = body.shape_key_add(name='all', from_mix=True)
    mixed = [p.co.copy() for p in k.data]
    body.shape_key_clear()
    for v, p in zip(body.data.vertices, mixed): v.co = p
    centers = {}
    for side, s in (('l', 1), ('r', -1)):
        q = [v.co for v in worn['eyes'].data.vertices if v.co.x * s > 0]
        low, high = [Vector([f(p[k] for p in q) for k in range(3)]) for f in (min, max)]
        centers[side] = (low + high) / 2
    activate(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    for side, c in centers.items():
        b = rig.data.edit_bones.new('eye_' + side)
        b.head, b.tail, b.parent = c, c + Vector((0, -.02, 0)), rig.data.edit_bones['head']
    bpy.ops.object.mode_set(mode='OBJECT')
    bones = {b.name for b in rig.data.bones}
    neck = rig.data.bones['neck_01'].head_local

    def clean(o, part):
        activate(o)
        for m in list(o.modifiers):
            if m.type != 'ARMATURE': o.modifiers.remove(m)
        for g in list(o.vertex_groups):
            if g.name not in bones: o.vertex_groups.remove(g)
        bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
        bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
        bpy.ops.object.shade_smooth()
        while len(o.data.uv_layers) > 1: o.data.uv_layers.remove(o.data.uv_layers[-1])
        o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new(part))
        for p in o.data.polygons: p.material_index = 0
        if not any(m.type == 'ARMATURE' for m in o.modifiers): o.modifiers.new('a', 'ARMATURE').object = rig
        o.parent = rig; o.name = o.data.name = part

    def keyed(o, places):
        o.shape_key_add(name='Basis')
        here = [v.co.copy() for v in o.data.vertices]
        for n, points in places.items():
            if max((a - b).length for a, b in zip(points, here)) < 2e-5: continue
            k = o.shape_key_add(name=n)
            for d, p in zip(k.data, points): d.co = p

    groups = {g.index: g.name for g in body.vertex_groups}
    inside = {v.index for v in body.data.vertices if any(groups[g.group] == 'body' and g.weight > .5 for g in v.groups)}
    keep = {i for i in inside if body.data.vertices[i].co.z > neck.z - .02 and abs(body.data.vertices[i].co.x) < .105}
    scalp = {v.index for v in body.data.vertices if any(groups[g.group] == 'scalp' for g in v.groups)} & keep

    def cut(part, own):
        o = body.copy(); o.data = body.data.copy(); o.name = part; scene.collection.objects.link(o)
        bm = bmesh.new(); bm.from_mesh(o.data)
        was = bm.verts.layers.int.new('was')
        for v in bm.verts: v[was] = v.index
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in own], context='VERTS')
        order = [v[was] for v in bm.verts]
        bm.to_mesh(o.data); bm.free()
        for m in list(o.modifiers): o.modifiers.remove(m)
        return o, order
    skin, order = cut('skin', keep)
    # The far head: as it is, without shapes. The near one: one step finer, with every shape carried through the same step.
    far, _ = cut('far', keep)
    hair, _ = cut('scalp', scalp)
    m = skin.modifiers.new('s', 'SUBSURF'); m.levels, m.uv_smooth, m.boundary_smooth = 1, 'PRESERVE_BOUNDARIES', 'PRESERVE_CORNERS'
    base = [v.co.copy() for v in skin.data.vertices]

    def shaped(moved):
        for v, p, i in zip(skin.data.vertices, base, order): v.co = p + moved.get(i, Vector())
        skin.data.update()
        e = skin.evaluated_get(bpy.context.evaluated_depsgraph_get())
        return [v.co.copy() for v in e.to_mesh().vertices]
    places = {n: shaped(s) for n, s in units.items()}
    shaped({})
    activate(skin); bpy.ops.object.modifier_apply(modifier='s')
    for o, part in ((skin, 'skin'), (far, 'far'), (hair, 'scalp')): clean(o, part)
    # Every head has the same shapes, because a target is a set of offsets. So one file holds them for all.
    if name == 'danforth':
        whole = skin.copy(); whole.data = skin.data.copy(); scene.collection.objects.link(whole); keyed(whole, places); export('shapes', [whole], rig); bpy.data.objects.remove(whole)
    for part in ('brows', 'lashes', 'teeth'):
        o = worn[part]
        if o.data.shape_keys: activate(o); bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
        clean(o, part)
        rows = carried(files[part])
        assert len(rows) == len(o.data.vertices), (part, len(rows), len(o.data.vertices))
        zero = Vector()
        keyed(o, {n: [v.co + sum((s.get(a[k], zero) * w[k] for k in range(3)), Vector()) for v, (a, w) in zip(o.data.vertices, rows)] for n, s in units.items()})
    eyes = worn['eyes']
    if eyes.data.shape_keys: activate(eyes); bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
    clean(eyes, 'eyes')
    for g in list(eyes.vertex_groups): eyes.vertex_groups.remove(g)
    for side, s in (('l', 1), ('r', -1)): eyes.vertex_groups.new(name='eye_' + side).add([v.index for v in eyes.data.vertices if v.co.x * s > 0], 1, 'REPLACE')
    # The clear front of the eyeball has a patch of its own in the picture. The engine draws the ball below it as wet instead.
    bm = bmesh.new(); bm.from_mesh(eyes.data); layer = bm.loops.layers.uv.active
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(l[layer].uv.x > .86 and l[layer].uv.y < .14 for l in f.loops)], context='FACES')
    bm.to_mesh(eyes.data); bm.free()
    bpy.data.objects.remove(body)
    parts = [skin, far, hair, eyes, worn['teeth'], worn['brows'], worn['lashes']]

    # What a point knows about its place: red is how open it is to the sky, green is cold skin, and blue is where a beard grows.
    scene.render.engine = 'CYCLES'; scene.cycles.samples = 48
    scene.world = scene.world or bpy.data.worlds.new('w'); scene.world.light_settings.distance = .12
    hair.hide_render = far.hide_render = True
    bpy.ops.object.select_all(action='DESELECT')
    for o in parts:
        o.data.color_attributes.active_color = o.data.color_attributes.new('Color', 'FLOAT_COLOR', 'POINT')
        if o not in (hair, far): o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
    nose = min((v.co for v in skin.data.vertices), key=lambda c: c.y).copy()
    lips = Vector((0, min(v.co.y for v in skin.data.vertices if abs(v.co.z - (nose.z - .035)) < .006), nose.z - .036))
    for o in parts:
        values = o.data.color_attributes['Color'].data
        for v in o.data.vertices:
            open_ = values[v.index].color[0] if o not in (hair, far) else .9
            x, y, z = v.co; green = blue = 0
            if o in (skin, far):
                cold = 1 - ease(.012, .034, (v.co - nose - Vector((0, .008, .004))).length)
                for side in (1, -1): cold = max(cold, .75 * (1 - ease(.012, .036, (v.co - nose - Vector((side * .041, .030, .006))).length)))
                green = max(cold, .5 * ease(.066, .078, abs(x)) * ease(nose.z - .05, nose.z - .02, z))
                # Jaw, chin and cheeks up to the ears, and the lip under the nose. Not the lips themselves.
                line = nose.z - .012 - .038 * (1 - ease(.030, .062, abs(x)))
                beard = (1 - ease(line - .010, line + .006, z)) * ease(neck.z + .012, neck.z + .045, z) * ease(nose.y + .115, nose.y + .085, y)
                beard = max(beard, (1 - ease(.024, .034, abs(x))) * ease(nose.z - .032, nose.z - .026, z) * (1 - ease(nose.z - .016, nose.z - .010, z)))
                mouth = math.hypot(x / .029, (z - lips.z) / .0105)
                blue = beard * ease(.85, 1.25, mouth)
            values[v.index].color = (open_, green, blue, 1)

    export(name, parts, rig)
    for o in parts: print('PART', name, o.name, len(o.data.vertices), sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.shape_keys.key_blocks) - 1 if o.data.shape_keys else 0)
    print('EYES', name, *[tuple(round(x, 4) for x in centers[s]) for s in 'lr'])


def picture(name, folder):
    """The part of the sheet with the head, 1024 wide."""
    files = [f for f in glob.glob(f'{DATA}/skins/{folder}/*') if f.lower().endswith(('.png', '.jpg')) and not any(w in f.upper() for w in ('_NRM', '_SPEC', 'NORMAL'))]
    image = bpy.data.images.load(max(files, key=os.path.getsize))
    w, h = image.size; a = np.empty(w * h * 4, np.float32); image.pixels.foreach_get(a); a = a.reshape(h, w, 4)
    x0, x1, y0, y1 = .63574, 1, .16992, .85596
    a = a[int((1 - y1) * h):int((1 - y0) * h), int(x0 * w):int(x1 * w)].copy()
    # A label of the makers stands in a corner that no head uses.
    a[:int(.045 * a.shape[0]), int(.55 * a.shape[1]):, :3] = a[int(.06 * a.shape[0]), int(.5 * a.shape[1]), :3]
    a[..., 3] = 1
    out = bpy.data.images.new('crop', a.shape[1], a.shape[0]); out.pixels.foreach_set(a.ravel()); out.scale(1024, 1024 if a.shape[0] < 1500 else 2048)
    out.filepath_raw = f'{OUT}/skin_{name}.jpg'; out.file_format = 'JPEG'; scene.render.image_settings.quality = 90; out.save(quality=90)
    print('SKIN', name, w, h, a.shape, os.path.basename(files[0]))


for name in ONLY or FACES:
    build(name, FACES[name]); picture(name, FACES[name]['skin'])
