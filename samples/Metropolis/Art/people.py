"""Build one of the townspeople: a MakeHuman body in CC0 clothes, baked into one atlas with three levels of detail.

Runs inside Blender 4.5 with the MPFB extension. See ASSETS.md for the downloads. Art/people.sh builds everyone:
  blender -b --python people.py -- MPFB_DATA UAL1.glb FIGURE OUTPUT_DIR

Clips are retargeted from the Universal Animation Library by the change of each bone in the world, so both
skeletons may rest differently. Looking at a phone and riding the scooter are solved here with two-bone IK.
The integer part of U names the piece of clothing, so the crowd's shader can dye it.
"""
import bpy, bmesh, math, sys, glob, os
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from mathutils.bvhtree import BVHTree

DATA, UAL1, WHO, OUT = sys.argv[sys.argv.index('--') + 1:]
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService

RATE = 30
FIXED, TOP, BOTTOM, HAIR, SHOES, PHONE, BAG = range(7)

# Each piece: folder, part, color multiplier, saturation. Later pieces lie over earlier ones.
# A suit splits at the hip into TOP and BOTTOM.
WHITE = (1, 1, 1)
PEOPLE = {
    'salaryman': dict(male=1, age=.55, weight=.5, race='asian', skin='middleage_asian_male', hair=('short02', (.5, .45, .45), .5), bag='cross',
        wear=[('toigo_male_suit_3', TOP, (1.1, 1.05, 1), .7), ('shoes03', SHOES, WHITE, 1)]),
    'manager': dict(male=1, age=.78, weight=.62, race='caucasian', skin='old_caucasian_male', hair=('short04', (2.6, 2.6, 2.6), .1), bag='cross', brow=(2, 2, 2),
        wear=[('male_elegantsuit01', TOP, (1.25, 1.2, 1.1), .8), ('shoes01', SHOES, (.6, .5, .45), .9)]),
    'student': dict(male=1, age=.42, weight=.42, race='asian', skin='young_asian_male', hair=('short01', (.7, .6, .55), .8), bag='pack',
        wear=[('male_casualsuit05', TOP, WHITE, 1), ('shoes06', SHOES, (.9, .9, .9), .5)]),
    'worker': dict(male=1, age=.6, weight=.6, race='african', skin='middleage_african_male', hair=('afro01', (.45, .4, .4), .8), bag='pack',
        wear=[('male_casualsuit01', TOP, (1.05, 1, .95), .8), ('toigo_ankle_boots_male', SHOES, (1, .9, .8), 1)]),
    'neighbor': dict(male=1, age=.5, weight=.55, race='caucasian', skin='young_caucasian_male', hair=('short04', (1.15, .85, .6), 1), bag='cross',
        wear=[('cortu_cargo_pants', BOTTOM, (1.5, 1.35, 1.1), .9), ('namuhekam_male_polo_shirt', TOP, (.85, .95, 1.05), 1), ('shoes04', SHOES, (1.3, 1.2, 1.1), .8)]),
    'office': dict(male=0, age=.5, weight=.45, race='asian', skin='young_asian_female', hair=('toigo_blunt_bob_with_bangs', (.28, .22, .22), .5), bag='cross',
        wear=[('toigo_female_suit', TOP, (1.2, 1.15, 1.1), .8), ('toigo_flats', SHOES, (.25, .2, .2), .1)]),
    'shopper': dict(male=0, age=.45, weight=.45, race='caucasian', skin='young_caucasian_female', hair=('rehmanpolanski_hair_bun_brown', (.8, .7, .6), .9), bag='cross',
        wear=[('female_elegantsuit01', TOP, (1.15, 1.1, 1.05), .8), ('toigo_ankle_boots_female', SHOES, (.3, .2, .15), .8)]),
    'artist': dict(male=0, age=.42, weight=.47, race='african', skin='young_african_female', hair=('afro01', (.6, .45, .35), .9), bag='pack',
        wear=[('toigo_basic_tucked_t-shirt', TOP, (1.2, 1.15, 1), 1), ('toigo_long_full_skirt', BOTTOM, (1.2, 1.1, 1), .2), ('toigo_flats', SHOES, (.4, .32, .28), .2)]),
    'aunt': dict(male=0, age=.75, weight=.6, race='asian', skin='old_asian_female', hair=('toigo_curled_under_bob', (.75, .75, .78), .08), bag='cross', brow=(1.6, 1.6, 1.6),
        wear=[('toigo_wool_pants', BOTTOM, (1.1, 1, .9), .8), ('toigo_fisherman_sweater', TOP, (1, .95, .85), .55), ('toigo_flats', SHOES, (.3, .25, .25), .2)]),
    'friend': dict(male=0, age=.4, weight=.42, race='asian', skin='onlytheghosts_young_eurasian_female', hair=('long01', (.55, .45, .4), .8), bag='pack',
        wear=[('female_casualsuit01', TOP, (1.1, 1.05, 1), .5), ('shoes06', SHOES, (1.4, 1.35, 1.3), .15)]),
    'rider': dict(male=0, age=.44, weight=.45, race='caucasian', skin='young_caucasian_female2', hair=('ponytail01', (1.0, .62, .42), 1.1), bag='pack', hero=True,
        wear=[('toigo_wool_pants', BOTTOM, (.75, .85, 1.25), 1), ('toigo_fisherman_sweater', TOP, (1.25, 2.9, .55), 1), ('toigo_ankle_boots_female', SHOES, (.4, .22, .12), 1)]),
}
who = PEOPLE[WHO]
HERO = who.get('hero', False)
SIZE = 2048 if HERO else 1024
LEVELS = (22000, 5000, 1200) if HERO else (9000, 1700, 440)

# ---- The body and its clothes

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
macro = TargetService.get_default_macro_info_dict()
race = dict(asian=0, caucasian=0, african=0)
race[who['race']] = 1
macro.update(gender=float(who['male']), age=who['age'], muscle=.55 if who['male'] else .45, weight=who['weight'], height=.52, proportions=.7, race=race)
body = HumanService.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1, macro_detail_dict=macro)
rig = HumanService.add_builtin_rig(body, 'game_engine')
rig.name = WHO


def wear(folder, kind):
    o = HumanService.add_mhclo_asset(glob.glob(f'{DATA}/{folder}/*.mhclo')[0], body, asset_type=kind, subdiv_levels=0, material_type='GAMEENGINE')
    o['folder'] = f'{DATA}/{folder}'
    return o


def maps(folder):
    """The color, normal and height images that a MakeHuman material names."""
    found = {}
    files = glob.glob(f'{folder}/*.mhmat')
    for line in open(files[0], errors='ignore') if files else ():
        word = line.split(None, 1)
        if len(word) == 2 and word[0].lower() in ('diffusetexture', 'normalmaptexture', 'bumptexture'):
            path = os.path.join(folder, word[1].strip())
            if os.path.exists(path): found[word[0].lower()[:4]] = path
    return found


def material(name, images, tint, saturation, rough, grime=0, weave=0):
    """Emission carries the color or roughness to bake, and a Principled shader the normals."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    t.nodes.clear()
    add = lambda kind, **k: (n := t.nodes.new(kind), [setattr(n, a, v) for a, v in k.items()])[0]
    join = t.links.new
    uv = add('ShaderNodeUVMap', uv_map='source')
    if 'diff' in images:
        tex = add('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(images['diff'], check_existing=True)
        if name == 'female_casualsuit01':
            # Plain cloth over the logo.
            w = tex.image.size[0]
            px = np.empty(w * w * 4, np.float32)
            tex.image.pixels.foreach_get(px)
            px = px.reshape(w, w, 4)
            y0, y1, x0, x1, back = (round(v * w / 700) for v in (700 - 214, 700 - 110, 498, 608, 112))
            px[y0:y1, x0:x1] = px[y0:y1, x0 - back:x1 - back]
            plain = bpy.data.images.new('plain', w, w)
            plain.pixels.foreach_set(px.ravel())
            tex.image = plain
        join(uv.outputs[0], tex.inputs[0])
        color, alpha = tex.outputs[0], tex.outputs[1]
    else:
        flat = add('ShaderNodeRGB')
        flat.outputs[0].default_value = (1, 1, 1, 1)
        color, alpha = flat.outputs[0], None
    hue = add('ShaderNodeHueSaturation')
    hue.inputs['Saturation'].default_value = saturation
    join(color, hue.inputs['Color'])
    dye = add('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY')
    dye.inputs[0].default_value = 1
    dye.inputs[7].default_value = (*tint, 1)
    join(hue.outputs[0], dye.inputs[6])
    color = dye.outputs[2]
    spot = add('ShaderNodeNewGeometry')
    if weave or grime:
        # Creased, faded cloth and street dirt that climbs from the ground.
        fade = add('ShaderNodeTexNoise')
        fade.inputs['Scale'].default_value, fade.inputs['Detail'].default_value = 9, 6
        join(spot.outputs['Position'], fade.inputs['Vector'])
        ramp = add('ShaderNodeMapRange')
        ramp.inputs[1].default_value, ramp.inputs[2].default_value, ramp.inputs[3].default_value, ramp.inputs[4].default_value = .3, .7, 1 - weave, 1 + weave
        join(fade.outputs[0], ramp.inputs[0])
        worn = add('ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY')
        worn.inputs[0].default_value = 1
        join(color, worn.inputs[6])
        join(ramp.outputs[0], worn.inputs[7])
        color = worn.outputs[2]
        split = add('ShaderNodeSeparateXYZ')
        join(spot.outputs['Position'], split.inputs[0])
        low = add('ShaderNodeMapRange')
        low.inputs[1].default_value, low.inputs[2].default_value, low.inputs[3].default_value, low.inputs[4].default_value = 0, .32, grime, 0
        join(split.outputs[2], low.inputs[0])
        patch = add('ShaderNodeMath', operation='MULTIPLY')
        join(low.outputs[0], patch.inputs[0])
        join(fade.outputs[0], patch.inputs[1])
        dirty = add('ShaderNodeMix', data_type='RGBA')
        dirty.inputs[7].default_value = (.13, .1, .075, 1)
        join(patch.outputs[0], dirty.inputs[0])
        join(color, dirty.inputs[6])
        color = dirty.outputs[2]
    glow = add('ShaderNodeEmission', name='glow')
    join(color, glow.inputs[0])
    cover = add('ShaderNodeEmission', name='cover')
    if alpha: join(alpha, cover.inputs[0])
    gloss = add('ShaderNodeEmission', name='gloss')
    gloss.inputs[0].default_value = (rough, rough, rough, 1)
    lit = add('ShaderNodeBsdfPrincipled', name='lit')
    if 'norm' in images or 'bump' in images:
        tex = add('ShaderNodeTexImage')
        tex.image = bpy.data.images.load(images.get('norm') or images['bump'], check_existing=True)
        tex.image.colorspace_settings.name = 'Non-Color'
        join(uv.outputs[0], tex.inputs[0])
        if 'norm' in images:
            n = add('ShaderNodeNormalMap', uv_map='source')
            join(tex.outputs[0], n.inputs[1])
        else:
            n = add('ShaderNodeBump')
            n.inputs['Distance'].default_value = .004
            join(tex.outputs[0], n.inputs['Height'])
        join(n.outputs[0], lit.inputs['Normal'])
    add('ShaderNodeOutputMaterial', name='out')
    m['part'] = 0
    return m


pieces = []


def take(o, name, part, mat, smooth=True):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    for m in list(o.modifiers):
        if m.type == 'MASK': bpy.ops.object.modifier_apply(modifier=m.name)
        elif m.type != 'ARMATURE': o.modifiers.remove(m)
    if smooth:
        s = o.modifiers.new('smooth', 'SUBSURF')
        s.levels = 1
        bpy.ops.object.modifier_move_to_index(modifier=s.name, index=0)
        bpy.ops.object.modifier_apply(modifier=s.name)
    bones = {b.name for b in rig.data.bones}
    for g in list(o.vertex_groups):
        if g.name not in bones: o.vertex_groups.remove(g)
    bpy.ops.object.shade_smooth()
    o.data.materials.clear()
    o.data.materials.append(mat)
    mat['part'] = part
    for p in o.data.polygons: p.material_index = 0
    while len(o.data.uv_layers) > 1: o.data.uv_layers.remove(o.data.uv_layers[-1])
    if part == TOP:
        # A one-piece outfit splits at the hip.
        low = mat.copy()
        low['part'] = BOTTOM
        o.data.materials.append(low)
        hip = rig.data.bones['pelvis'].head_local.z - .01
        for p in o.data.polygons: p.material_index = int(p.center.z < hip and abs(p.center.x) < .24)
    o.data.uv_layers[0].name = 'source'
    o.name = o.data.name = name
    pieces.append(o)


skin = glob.glob(f'{DATA}/skins/{who["skin"]}/*.mhmat')[0]
hair, tint, saturation = who['hair']
brow = who.get('brow', (.6, .5, .5))
worn = [wear(f'clothes/{c[0]}', 'Clothes') for c in who['wear']]
others = [('eyes', wear('eyes/high-poly', 'Eyes'), FIXED, WHITE, 1, .15), ('brows', wear('eyebrows/eyebrow010', 'Eyebrows'), HAIR, brow, .5, .8),
    ('lashes', wear('eyelashes/eyelashes02', 'Eyelashes'), FIXED, (.3, .3, .3), 1, .8), ('hair', wear(f'hair/{hair}', 'Hair'), HAIR, tint, saturation, .5)]
if body.data.shape_keys:
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
take(body, 'skin', FIXED, material('skin', maps(os.path.dirname(skin)), WHITE, 1, .52), smooth=HERO)
eyes = glob.glob(f'{DATA}/eyes/materials/brown*.mhmat')
for name, o, part, color, sat, rough in others:
    images = maps(o['folder'])
    if name == 'eyes':
        for line in open(eyes[0], errors='ignore'):
            if line.startswith('diffuseTexture'): images = {'diff': os.path.join(os.path.dirname(eyes[0]), line.split(None, 1)[1].strip())}
    take(o, name, part, material(name, images, color, sat, rough), smooth=False)
for (folder, part, color, sat), o in zip(who['wear'], worn):
    shoe = part == SHOES
    take(o, folder, part, material(folder, maps(o['folder']), color, sat, .5 if shoe else .82, grime=1.0 if shoe else .5, weave=.12))

# ---- Skeletons as plain matrices

order = [b.name for b in rig.data.bones]
parent = {b.name: b.parent.name if b.parent else None for b in rig.data.bones}
rest = {b.name: b.matrix_local.copy() for b in rig.data.bones}
head = {n: rest[n].translation.copy() for n in order}
turn = {n: rest[n].to_quaternion() for n in order}


def find(n): return next((k for k in order if k.lower() == n), None)


HEAD = find('head')
UE1 = {'pelvis': 'DEF-hips', 'spine_01': 'DEF-spine.001', 'spine_02': 'DEF-spine.002', 'spine_03': 'DEF-spine.003', 'neck_01': 'DEF-neck', HEAD: 'DEF-head'}
for s in 'lr':
    S = '.' + s.upper()
    UE1 |= {f'clavicle_{s}': 'DEF-shoulder' + S, f'upperarm_{s}': 'DEF-upper_arm' + S, f'lowerarm_{s}': 'DEF-forearm' + S, f'hand_{s}': 'DEF-hand' + S,
            f'thigh_{s}': 'DEF-thigh' + S, f'calf_{s}': 'DEF-shin' + S, f'foot_{s}': 'DEF-foot' + S, f'ball_{s}': 'DEF-toe' + S}
    for f in ('index', 'middle', 'ring', 'pinky', 'thumb'):
        for i in (1, 2, 3): UE1[f'{f}_0{i}_{s}'] = f'DEF-{"" if f == "thumb" else "f_"}{f}.0{i}{S}'


def tip(n):
    """Where the bone points: its child that continues the limb, or its own axis."""
    follow = {'upperarm': 'lowerarm', 'lowerarm': 'hand', 'hand': 'middle_01', 'thigh': 'calf', 'calf': 'foot', 'foot': 'ball'}
    stem, side = n[:-2], n[-2:]
    if stem in follow: return head[follow[stem] + side]
    for i in (1, 2):
        if stem.endswith(f'_0{i}'): return head[stem[:-1] + str(i + 1) + side]
    return head[n] + turn[n] @ Vector((0, .03, 0))


def aim(n): return (tip(n) - head[n]).normalized()


class Pose:
    """World rotations per bone and one hip position. Joints follow from the rest skeleton."""

    def __init__(self):
        self.q = {n: turn[n].copy() for n in order}
        self.hips = head['pelvis'].copy()

    def at(self, n):
        if n == 'pelvis': return self.hips.copy()
        p = parent[n]
        if p is None: return head[n].copy()
        return self.at(p) + self.q[p] @ (turn[p].inverted() @ (head[n] - head[p]))

    def spin(self, n, delta):
        """Turn a bone and everything below it."""
        for k in [n] + [c for c in order if under(c, n)]: self.q[k] = delta @ self.q[k]

    def mixed(self, other, t, legs=None):
        r = Pose()
        r.hips = self.hips.lerp(other.hips, t)
        for n in order: r.q[n] = self.q[n].slerp(other.q[n], legs if legs is not None and n.startswith(('thigh', 'calf', 'foot', 'ball')) else t)
        return r


def under(c, n):
    c = parent[c]
    while c:
        if c == n: return True
        c = parent[c]
    return False


def frame(direction, hint):
    y = direction.normalized()
    z = (hint - y * hint.dot(y)).normalized()
    x = y.cross(z)
    return Matrix((x, y, z)).transposed().to_quaternion()


# ---- Retargeting

def source(path):
    before, actions = set(bpy.data.objects), set(bpy.data.actions)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == 'ARMATURE')
    clips = {a.name.split('.')[0]: a for a in bpy.data.actions if a not in actions}
    return arm, clips, new


LEAN = [f'{b}_{s}' for s in 'lr' for b in ('upperarm', 'lowerarm', 'hand', 'thigh', 'calf')] + \
    [f'{f}_0{i}_{s}' for s in 'lr' for f in ('index', 'middle', 'ring', 'pinky', 'thumb') for i in (1, 2, 3)]


def retarget(arm, action, names, seconds=None):
    """Sample a clip as a list of poses at RATE."""
    arm.animation_data_create()
    arm.animation_data.action = action
    if action.slots: arm.animation_data.action_slot = action.slots[0]
    fps = bpy.context.scene.render.fps
    length = seconds or action.frame_range[1] / fps
    count = max(2, round(length * RATE))
    bones = arm.data.bones
    s_rest = {n: bones[names[n]].matrix_local.to_quaternion() for n in names}
    base = {}
    for n in names:
        q = turn[n]
        if n in LEAN:
            b = bones[names[n]]
            kids = [c for c in b.children]
            stem = n[:-2]
            to = b.children[0].head_local if len(kids) == 1 else b.tail_local
            if stem == 'hand': to = next(c for c in kids if 'middle' in c.name).head_local
            q = aim(n).rotation_difference((to - b.head_local).normalized()) @ q
        base[n] = q
    ratio = head['pelvis'].z / bones[names['pelvis']].head_local.z
    out = []
    for k in range(count + 1):
        t = k / count * action.frame_range[1]
        bpy.context.scene.frame_set(int(t), subframe=t - int(t))
        p = Pose()
        for n in names:
            m = arm.pose.bones[names[n]].matrix
            p.q[n] = m.to_quaternion() @ s_rest[n].inverted() @ base[n]
        moved = arm.pose.bones[names['pelvis']].matrix.translation - bones[names['pelvis']].head_local
        p.hips = head['pelvis'] + moved * ratio
        out.append(p)
    return out


def ground(poses, floor=None):
    """Put the lowest ball of the foot where it stands at rest."""
    low = min(p.at(f'ball_{s}').z for p in poses for s in 'lr')
    for p in poses: p.hips.z += head['ball_l'].z - low
    return poses


def stance_speed(poses, seconds):
    """How fast a foot in contact moves back. The rig faces -Y."""
    speeds = []
    for s in 'lr':
        z = [p.at(f'ball_{s}') for p in poses]
        low = min(v.z for v in z)
        for a, b in zip(z, z[1:]):
            if a.z < low + .015 and b.z < low + .015: speeds.append((b.y - a.y) / (seconds / (len(poses) - 1)))
    speeds.sort()
    return speeds[len(speeds) // 2]


def strike_first(poses):
    """Start a loop as the left foot reaches farthest forward, so gaits blend in step."""
    loop = poses[:-1]
    first = min(range(len(loop)), key=lambda i: loop[i].at('foot_l').y)
    return loop[first:] + loop[:first + 1]


# ---- Solving limbs. Targets are in rig space: Y up, +Z forward, the left hand at +X.

def V(x, y, z): return Vector((x, -z, y))


def limb(p, upper, lower, end, target, bend):
    """Two bones reach the target with the joint pushed toward bend."""
    a = p.at(upper)
    l1, l2 = (head[lower] - head[upper]).length, (head[end] - head[lower]).length
    d = target - a
    reach = min(max(d.length, abs(l1 - l2) + .01), (l1 + l2) * .995)
    d.normalize()
    side = (bend - d * bend.dot(d)).normalized()
    c = (l1 * l1 + reach * reach - l2 * l2) / (2 * l1 * reach)
    joint = a + d * l1 * c + side * l1 * math.sqrt(max(0, 1 - c * c))
    stop = a + d * reach
    # In the rest pose knees point forward and elbows back.
    ref = Vector((0, -1, 0)) if 'thigh' in upper else Vector((0, 1, 0))
    p.q[upper] = frame(joint - a, side) @ frame(head[lower] - head[upper], ref).inverted() @ turn[upper]
    p.q[lower] = frame(stop - joint, side) @ frame(head[end] - head[lower], ref).inverted() @ turn[lower]


def palm(s):
    across = head[f'pinky_01_{s}'] - head[f'index_01_{s}']
    n = across.cross(aim(f'hand_{s}'))
    # Palms face the thighs at rest.
    return n.normalized() if n.dot(Vector((-1 if s == 'l' else 1, 0, -.3))) > 0 else -n.normalized()


def grip(p, s, along, face, curl, thumb=.35):
    """Fingers point along, the palm looks at face, and the fingers curl toward it."""
    hand = f'hand_{s}'
    delta = frame(along, face) @ frame(aim(hand), palm(s)).inverted()
    p.q[hand] = delta @ turn[hand]
    for f in ('index', 'middle', 'ring', 'pinky'):
        bent = 0
        for i in (1, 2, 3):
            bent += curl * (.75, 1.1, .8)[i - 1]
            axis = along.normalized().cross(face.normalized())
            p.q[f'{f}_0{i}_{s}'] = Quaternion(axis, bent) @ delta @ turn[f'{f}_0{i}_{s}']
    for i in (1, 2, 3): p.q[f'thumb_0{i}_{s}'] = Quaternion(along.normalized().cross(face.normalized()), thumb * i) @ delta @ turn[f'thumb_0{i}_{s}']


def trunk(p, hips, lean, twist=0, nod=0):
    p.hips = hips
    for n in order: p.q[n] = turn[n].copy()
    # Leaning turns about +X toward -Y.
    p.spin('pelvis', Quaternion((0, 0, 1), -twist * .5) @ Quaternion((1, 0, 0), lean * .35))
    p.spin('spine_01', Quaternion((1, 0, 0), lean * .25))
    p.spin('spine_02', Quaternion((0, 0, 1), twist) @ Quaternion((1, 0, 0), lean * .2))
    p.spin('spine_03', Quaternion((0, 0, 1), twist * .5) @ Quaternion((1, 0, 0), lean * .2))
    p.spin('neck_01', Quaternion((1, 0, 0), (nod - lean) * .4))
    p.spin(HEAD, Quaternion((1, 0, 0), (nod - lean) * .5))


def smooth(t): t = min(max(t, 0), 1); return t * t * (3 - 2 * t)


def foothold(p, s, ball, pitch, splay):
    """Set the ball of the foot down with the toes pitched up."""
    foot = f'foot_{s}'
    side = 1 if s == 'l' else -1
    q = Quaternion((0, 0, 1), side * splay * .35) @ Quaternion((1, 0, 0), -pitch)
    ankle = ball - q @ (head[f'ball_{s}'] - head[foot])
    limb(p, f'thigh_{s}', f'calf_{s}', foot, ankle, V(side * splay, 0, 1))
    p.q[foot] = q @ turn[foot]
    p.q[f'ball_{s}'] = q @ turn[f'ball_{s}']


def handhold(p, s, knuckle, along, face, curl, bend):
    hand = f'hand_{s}'
    delta = frame(along, face) @ frame(aim(hand), palm(s)).inverted()
    wrist = knuckle - delta @ (head[f'middle_01_{s}'] - head[hand])
    clav = f'clavicle_{s}'
    side = 1 if s == 'l' else -1
    lift = smooth((wrist.z - p.at(f'upperarm_{s}').z + .1) / .5) * .45
    p.spin(clav, Quaternion((0, 1, 0), -side * lift))
    limb(p, f'upperarm_{s}', f'lowerarm_{s}', hand, wrist, bend)
    grip(p, s, along, face, curl)


# ---- What the clothes hide would poke through them in motion

def covered(o, outer, reach, inset=.004):
    verts, faces = [], []
    for c in outer:
        k = len(verts)
        verts += [v.co.copy() for v in c.data.vertices]
        faces += [[k + i for i in p.vertices] for p in c.data.polygons]
    if not faces: return
    tree = BVHTree.FromPolygons(verts, faces)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bm.normal_update()
    under = {v for v in bm.verts if tree.ray_cast(v.co - v.normal * inset, v.normal, reach)[0]}
    for _ in range(2 if o.name == 'skin' else 1): under = {v for v in under if all(e.other_vert(v) in under for e in v.link_edges)}
    if o.name == 'skin': under = {v for v in under if v.co.z < head['neck_01'].z}
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(v in under for v in f.verts)], context='FACES')
    bm.to_mesh(o.data)
    bm.free()


layers = [next(o for o in pieces if o.name == w[0]) for w in who['wear']]
covered(next(o for o in pieces if o.name == 'skin'), layers, .08, .02)
for k, o in enumerate(layers): covered(o, [c for c in layers[k + 1:] if c.name != who['wear'][-1][0]], .05)

# ---- The phone, and the bag

def solid(name, part, color, rough, bone, verts, faces, bevel=0, weave=.1):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(v) for v in verts], [], faces)
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    if bevel:
        b = o.modifiers.new('bevel', 'BEVEL')
        b.width, b.segments, b.limit_method = bevel, 3, 'NONE'
        bpy.ops.object.modifier_apply(modifier=b.name)
    bm = bmesh.new()
    bm.from_mesh(me)
    if faces and len(faces) == 6: bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project()
    bpy.ops.object.mode_set(mode='OBJECT')
    weights = bone if callable(bone) else (lambda v: {bone: 1})
    for v in me.vertices:
        for b, w in weights(v.co).items():
            g = o.vertex_groups.get(b) or o.vertex_groups.new(name=b)
            g.add([v.index], w, 'REPLACE')
    o.modifiers.new('rig', 'ARMATURE').object = rig
    o.parent = rig
    take(o, name, part, material(name, {}, color, 1, rough, weave=weave), smooth=False)
    return o


def box(center, x, y, z, size):
    a, b, c = (v.normalized() * s / 2 for v, s in zip((x, y, z), size))
    v = [center + a * i + b * j + c * k for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)]
    return v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]


verts, faces = [], []
for o in pieces:
    if o.name not in [w[0] for w in who['wear']]: continue
    k = len(verts)
    verts += [v.co.copy() for v in o.data.vertices]
    # Keep the arms out, so a strap lies on the trunk.
    arms = {g.index for g in o.vertex_groups if g.name.startswith(('lowerarm', 'hand', 'upperarm'))}
    free = [sum(g.weight for g in v.groups if g.group in arms) < .5 for v in o.data.vertices]
    faces += [[k + i for i in p.vertices] for p in o.data.polygons if all(free[i] for i in p.vertices)]
clothes = BVHTree.FromPolygons(verts, faces)


def strap(name, center, u, v, start, end, width, color, off=.008, steps=60):
    """A band around the trunk in the plane of u and v, laid on the clothes."""
    across = u.cross(v).normalized() * width / 2
    vs, fs = [], []
    for i in range(steps + 1):
        a = math.radians(start + (end - start) * i / steps)
        out = u * math.cos(a) + v * math.sin(a)
        hits = []
        for e in (-1, 1):
            hit = clothes.ray_cast(center + across * e + out * .6, -out, .6)
            hits.append((hit[0] - center - across * e).dot(out) if hit[0] else None)
        found = [h for h in hits if h]
        r = (max(found) if found else .13) + off
        vs += [center + across * e + out * r for e in (-1, 1)] + [center + across * e + out * (r + .004) for e in (-1, 1)]
        if i:
            k = 4 * i
            fs += [(k - 4, k - 3, k + 1, k), (k - 2, k + 2, k + 3, k - 1), (k - 4, k, k + 2, k - 2), (k - 3, k - 1, k + 3, k + 1)]
    chest, hip = head['spine_03'].z, head['pelvis'].z
    def weights(p):
        t = min(max((p.z - hip) / (chest - hip), 0), 1)
        return {'pelvis': 1 - t, 'spine_02': t * (1 - t) * 2, 'spine_03': t * t + .001} if t < 1 else {'spine_03': 1}
    # Normals outward.
    return solid(name, BAG, color, .8, weights, vs, fs)


x, y, z = Vector((1, 0, 0)), Vector((0, 1, 0)), Vector((0, 0, 1))
chest, hip = head['spine_03'], head['pelvis']
if who['bag'] == 'cross':
    leather = (.16, .075, .04) if who['male'] else (.3, .13, .07)
    center = Vector((0, chest.y, (chest.z + hip.z) / 2 + .04))
    # From the right shoulder down to the left hip.
    v = Vector((-.55, 0, 1)).normalized()
    strap('strap', center, v, y, -143, 143, .028, leather)
    side = clothes.ray_cast(Vector((.7, hip.y - .01, hip.z + .0)), -x, .7)[0]
    at = Vector(((side.x if side else .17) + .05, hip.y + .01, hip.z - .03))
    solid('bag', BAG, leather, .55, lambda p: {'pelvis': .8, 'spine_01': .2}, *box(at, x, y, z, (.085, .3, .23)), bevel=.018)
    solid('flap', BAG, tuple(c * .75 for c in leather), .5, lambda p: {'pelvis': .8, 'spine_01': .2}, *box(at + Vector((.046, 0, .045)), x, y, z, (.012, .285, .145)), bevel=.005)
else:
    cloth = (.09, .11, .14) if not HERO else (.42, .4, .34)
    back = clothes.ray_cast(Vector((0, .7, chest.z)), -y, .8)[0]
    at = Vector((0, back.y + .075, chest.z - .06))
    solid('bag', BAG, cloth, .85, lambda p: {'spine_03': .6, 'spine_02': .4}, *box(at, x, y, z, (.29, .16, .43)), bevel=.05)
    solid('pocket', BAG, tuple(c * .8 for c in cloth), .85, lambda p: {'spine_03': .6, 'spine_02': .4}, *box(at + Vector((0, .085, -.09)), x, y, z, (.23, .06, .2)), bevel=.022)
    for s in (-1, 1): strap(f'strap{s}', Vector((s * .095, chest.y, chest.z - .04)), z, -y, -35, 118, .042, tuple(c * .7 for c in cloth))
palm_r, fingers = palm('r'), aim('hand_r')
phone_at = head['middle_01_r'] + palm_r * .024 + fingers * .012
solid('phone', PHONE, (.02, .02, .025), .12, 'hand_r', *box(phone_at, palm_r, fingers.cross(palm_r), fingers, (.009, .073, .148)), bevel=.003, weave=0)

# ---- One atlas

bpy.ops.object.select_all(action='DESELECT')
for o in pieces: o.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
o = body
o.name = 'full'
atlas = o.data.uv_layers.new(name='atlas')
o.data.uv_layers.active = atlas
atlas.active_render = True
names = [m.name for m in o.data.materials]
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.average_islands_scale()
bpy.ops.object.mode_set(mode='OBJECT')


def islands(me, layer):
    """Faces that share an edge of the layout, as one number per face."""
    group = list(range(len(me.polygons)))
    def root(i):
        while group[i] != i: group[i] = group[group[i]]; i = group[i]
        return i
    seen = {}
    for p in me.polygons:
        for l in p.loop_indices:
            uv = layer.data[l].uv
            key = (me.loops[l].vertex_index, round(uv.x, 5), round(uv.y, 5))
            if key in seen: group[root(p.index)] = root(seen[key])
            else: seen[key] = p.index
    return [root(i) for i in range(len(group))]


def scale_of(name, z):
    # Faces are looked at. Straps are not.
    if name == 'skin': return 2.0 if z > head[HEAD].z else 1.0
    if name.startswith(('strap', 'phone')): return .7
    return {'eyes': 1.8, 'hair': .8, 'brows': 1.2, 'lashes': .8, 'bag': .7}.get(name, 1.0)


isle = islands(o.data, atlas)
middle = {}
for p in o.data.polygons: middle.setdefault(isle[p.index], []).append(p.center.z)
for p in o.data.polygons:
    zs = middle[isle[p.index]]
    k = scale_of(names[p.material_index].split('.')[0], sum(zs) / len(zs))
    for l in p.loop_indices: atlas.data[l].uv *= k
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.select_all(action='SELECT')
bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=.0035, shape_method='CONCAVE' if HERO else 'AABB')
bpy.ops.object.mode_set(mode='OBJECT')

scene = bpy.context.scene
scene.render.engine = 'CYCLES'
scene.cycles.device = 'CPU'
scene.render.bake.margin = 6
scene.view_settings.view_transform = 'Standard'


def bake(kind, node=None, samples=1, size=SIZE):
    image = bpy.data.images.new(kind + (node or ''), size, size, float_buffer=True)
    image.colorspace_settings.name = 'Non-Color'
    for m in o.data.materials:
        t = m.node_tree
        t.links.new(t.nodes[node or 'lit'].outputs[0], t.nodes['out'].inputs[0])
        target = t.nodes.get('target') or t.nodes.new('ShaderNodeTexImage')
        target.name, target.image = 'target', image
        t.nodes.active = target
    scene.cycles.samples = samples
    bpy.ops.object.bake(type=kind, use_clear=True)
    out = np.empty(size * size * 4, np.float32)
    image.pixels.foreach_get(out)
    return out.reshape(size, size, 4)[..., :3]


bpy.ops.object.select_all(action='DESELECT')
o.select_set(True)
bpy.context.view_layer.objects.active = o
scene.world = bpy.data.worlds.new('w')
scene.world.light_settings.distance = .22
color = bake('EMIT', 'glow')
cover = bake('EMIT', 'cover')[..., :1]
gloss = bake('EMIT', 'gloss')[..., :1]
shade = bake('AO', None, 24)[..., :1]
normal = bake('NORMAL', None, 2)


def save(name, data, alpha=None, size=None):
    h, w = data.shape[:2]
    if size and size < w:
        k = w // size
        data = data.reshape(size, k, size, k, -1).mean((1, 3))
        if alpha is not None: alpha = alpha.reshape(size, k, size, k, -1).mean((1, 3))
        w = h = size
    image = bpy.data.images.new(name, w, h, alpha=alpha is not None)
    image.colorspace_settings.name = 'Non-Color'
    rgba = np.concatenate([np.clip(data, 0, 1), np.ones((h, w, 1)) if alpha is None else np.clip(alpha, 0, 1)], 2).astype(np.float32)
    image.pixels.foreach_set(rgba.ravel())
    image.file_format = 'JPEG' if alpha is None else 'PNG'
    image.filepath_raw = f'{OUT}/{name}.{"jpg" if alpha is None else "png"}'
    image.save(quality=90)


def encoded(c): return np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055)


# Creases keep their dirt: the shade also browns what it darkens.
shade = np.where(gloss < .2, 1, shade)  # Eyes and the phone stay clear.
crease = np.clip(.38 + .62 * shade ** .8, 0, 1) ** np.array([.92, 1.0, 1.1])
save(WHO, encoded(np.clip(color * crease, 0, 1)))
# X and Y of the normal, roughness, and the gaps between strands of hair.
save(WHO + '-detail', np.concatenate([normal[..., :2], gloss], 2), np.clip((cover - .2) * 1.6, 0, 1), size=SIZE // 2)

# ---- Levels of detail

parts = [m['part'] for m in o.data.materials]
o.data.uv_layers.remove(o.data.uv_layers['source'])
levels = []
for k, budget in enumerate(LEVELS):
    c = o.copy()
    c.data = o.data.copy()
    bpy.context.collection.objects.link(c)
    c.name = c.data.name = f'level{k}'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = c
    c.select_set(True)
    if k:
        # Lashes and pockets are gone at a distance.
        bm = bmesh.new()
        bm.from_mesh(c.data)
        gone = {i for i, n in enumerate(names) if n in ('lashes',) or k > 1 and n in ('brows', 'eyes', 'flap')}
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index in gone], context='FACES')
        bm.to_mesh(c.data)
        bm.free()
    d = c.modifiers.new('fewer', 'DECIMATE')
    d.ratio = min(1, budget / sum(len(p.vertices) - 2 for p in c.data.polygons))
    d.use_collapse_triangulate = True
    bpy.ops.object.modifier_move_to_index(modifier=d.name, index=0)
    bpy.ops.object.modifier_apply(modifier=d.name)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=3)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    uv = c.data.uv_layers[0]
    for p in c.data.polygons:
        for l in p.loop_indices:
            at = uv.data[l].uv
            uv.data[l].uv = (min(max(at.x, .0005), .9995) + parts[p.material_index], at.y)
        p.material_index = 0
    c.data.materials.clear()
    c.data.materials.append(bpy.data.materials.new(f'{WHO}{k}'))
    levels.append(c)
    print('LEVEL', WHO, k, len(c.data.vertices), len(c.data.polygons))

# ---- Clips

arm, library, made = source(UAL1)
fps = scene.render.fps


def length(name): return library[name].frame_range[1] / fps


def look(poses, sway):
    """Raise the right hand to read a phone, with the head bent over it."""
    out = []
    for i, p in enumerate(poses):
        r = p.mixed(p, 0)
        chest = r.at('spine_03')
        lean = r.q['spine_03'] @ turn['spine_03'].inverted()
        lean = Quaternion().slerp(lean, .6)
        r.spin('neck_01', Quaternion((1, 0, 0), .22))
        r.spin(HEAD, Quaternion((1, 0, 0), .3))
        r.spin('clavicle_r', Quaternion((0, 1, 0), .06))
        along = lean @ Vector((.55, -.35, .62)).normalized()
        face = lean @ Vector((.12, .86, .5)).normalized()
        delta = frame(along, face) @ frame(aim('hand_r'), palm('r')).inverted()
        knuckle = chest + lean @ Vector((-.05, -.4, .06 + sway * math.sin(i * .4)))
        wrist = knuckle - delta @ (head['middle_01_r'] - head['hand_r'])
        limb(r, 'upperarm_r', 'lowerarm_r', 'hand_r', wrist, Vector((-.5, .35, -1)))
        grip(r, 'r', along, face, .28, .25)
        out.append(r)
    return out


def ride():
    """Astride the scooter: the seat is .8 m up, the footboard .35 m and the grips 1.1 m. The origin is the bike's."""
    p = Pose()
    trunk(p, V(0, .9, -.3), .14, 0, .02)
    ball = head['ball_l'].z
    for s in 'lr':
        side = 1 if s == 'l' else -1
        foothold(p, s, V(side * .12, .35 + ball, .17), .1, .35)
        handhold(p, s, V(side * .29, 1.115, .15), V(side * .1, -.25, 1), V(0, -1, -.2), .95, V(side * .7, -1, -.4))
    return p




def stand(poses):
    """The library stands like a fighter. Townspeople keep their feet under them."""
    return ground([p.mixed(p.mixed(Pose(), 0, .78), 1) for p in poses])


idle = stand(retarget(arm, library['Idle_Loop'], UE1))
walk = strike_first(ground(retarget(arm, library['Walk_Loop'], UE1)))
talk = stand(retarget(arm, library['Idle_Talking_Loop'], UE1))
stride = stance_speed(walk, length('Walk_Loop'))
clips = {'walk': (walk, length('Walk_Loop')), 'walkphone': (look(walk, .002), length('Walk_Loop')), 'idle': (idle, length('Idle_Loop')),
    'idlephone': (look(idle, 0), length('Idle_Loop')), 'talk': (talk, length('Idle_Talking_Loop')), 'ride': ([ride()] * 2, 1)}
if HERO:
    jog = strike_first(ground(retarget(arm, library['Jog_Fwd_Loop'], UE1, length('Walk_Loop'))))
    run = ground([a.mixed(b, .75, .5) for a, b in zip(walk, jog)])
    clips['run'] = (run, length('Walk_Loop'))
    print(f'RUN {stance_speed(run, length("Walk_Loop")):.3f} m/s')
print(f'WALK {WHO} {stride:.3f} m/s over {length("Walk_Loop"):.3f} s, height {max(v.co.z for v in o.data.vertices):.2f}')
for a in made: bpy.data.objects.remove(a)
rig.animation_data_create()
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
scene.render.fps = 60
for b in rig.pose.bones: b.rotation_mode = 'QUATERNION'
local_rest = {n: (rest[parent[n]].inverted() @ rest[n]) if parent[n] else rest[n].copy() for n in order}
for name, (poses, seconds) in clips.items():
    action = bpy.data.actions.new(name)
    rig.animation_data.action = action
    last = {}
    for k, p in enumerate(poses):
        t = k / (len(poses) - 1) * seconds * 60
        for n in order[1:]:
            b = rig.pose.bones[n]
            q = local_rest[n].to_quaternion().inverted() @ (p.q[parent[n]].inverted() @ p.q[n])
            if n in last and last[n].dot(q) < 0: q.negate()
            last[n] = q
            b.rotation_quaternion = q
            b.keyframe_insert('rotation_quaternion', frame=t)
            if n == 'pelvis':
                here = turn[parent[n]].inverted() @ (p.hips - head[parent[n]])
                b.location = local_rest[n].to_quaternion().inverted() @ (here - local_rest[n].translation)
                b.keyframe_insert('location', frame=t)
    for c in action.fcurves:
        for key in c.keyframe_points: key.interpolation = 'LINEAR'
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, 0, action)
    track.mute = True
    rig.animation_data.action = None
for b in rig.pose.bones:
    b.rotation_quaternion = (1, 0, 0, 0)
    b.location = (0, 0, 0)

bpy.ops.object.select_all(action='DESELECT')
for c in [rig] + levels: c.select_set(True)
bpy.ops.export_scene.gltf(filepath=f'{OUT}/{WHO}.glb', export_format='GLB', use_selection=True, export_animations=True, export_animation_mode='NLA_TRACKS',
    export_materials='EXPORT', export_image_format='NONE', export_tangents=False, export_morph=False, export_all_influences=False,
    export_force_sampling=False, export_optimize_animation_size=True, export_yup=True, export_apply=False)
