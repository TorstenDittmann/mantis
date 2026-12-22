"""Build Assets/traveller.glb: a MakeHuman body in CC0 clothes with CC0 animation on its own skeleton.

Runs inside Blender 4.5 with the MPFB extension. See ASSETS.md for the downloads and the full command:
  blender -b --python traveller.py -- MPFB_DATA UAL1.glb UAL2.glb OUTPUT.glb [PREVIEW_DIR]

Loops, jumps and the reach are retargeted from the Universal Animation Library by the change of each bone
in the world, so both skeletons may rest differently. The trellis climb and the pull up onto the terrace
are solved here with two-bone IK against the battens, which sit .26 m apart from .17 m up.
"""
import bpy, math, sys, glob
from mathutils import Matrix, Quaternion, Vector

DATA, UAL1, UAL2, OUT, *REST = sys.argv[sys.argv.index('--') + 1:]
PREVIEW = REST[0] if REST else None
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService

WALK, RUN, CYCLE, POSES, MANTLE = 1.5, 3.4, .52, 12, 1.2
RATE = 30
JOG, STRIDE = .7, .32

# ---- The body and its clothes

for o in list(bpy.data.objects): bpy.data.objects.remove(o)
macro = TargetService.get_default_macro_info_dict()
macro.update(gender=1.0, age=.56, muscle=.6, weight=.47, height=.55, proportions=.75, race=dict(asian=0, caucasian=1, african=0))
body = HumanService.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True, scale=.1, macro_detail_dict=macro)
rig = HumanService.add_builtin_rig(body, 'game_engine')
rig.name = 'Traveller'


def wear(folder, kind):
    o = HumanService.add_mhclo_asset(glob.glob(f'{DATA}/{folder}/*.mhclo')[0], body, asset_type=kind, subdiv_levels=0, material_type='GAMEENGINE')
    o.name = folder.split('/')[-1]
    return o


parts = {
    'eyes': [wear('eyes/high-poly', 'Eyes')],
    'hair': [wear('hair/short02', 'Hair')],
    'brows': [wear('eyebrows/eyebrow010', 'Eyebrows')],
    'lashes': [wear('eyelashes/eyelashes02', 'Eyelashes')],
    'clothes': [wear('clothes/male_casualsuit05', 'Clothes')],
    'boots': [wear('clothes/toigo_ankle_boots_male', 'Clothes')],
    'cap': [wear('clothes/jujube_newsboy_cap', 'Clothes')],
    'skin': [body],
}
if body.data.shape_keys:
    bpy.context.view_layer.objects.active = body
    body.select_set(True)
    bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
for name, (o,) in parts.items():
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    for m in list(o.modifiers):
        if m.type == 'MASK': bpy.ops.object.modifier_apply(modifier=m.name)
        elif m.type != 'ARMATURE': o.modifiers.remove(m)
    if name in ('clothes', 'boots', 'cap'):
        # Rounder silhouettes, before skinning.
        s = o.modifiers.new('smooth', 'SUBSURF')
        s.levels = 1
        bpy.ops.object.modifier_move_to_index(modifier=s.name, index=0)
        bpy.ops.object.modifier_apply(modifier=s.name)
    # Deform bones only, four at most.
    bones = {b.name for b in rig.data.bones}
    for g in list(o.vertex_groups):
        if g.name not in bones: o.vertex_groups.remove(g)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    bpy.ops.object.shade_smooth()
    mat = bpy.data.materials.new(name)
    o.data.materials.clear()
    o.data.materials.append(mat)
    for p in o.data.polygons: p.material_index = 0
    # One UV set.
    while len(o.data.uv_layers) > 1: o.data.uv_layers.remove(o.data.uv_layers[-1])
    o.name = o.data.name = name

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


# ---- Solving the climb. Targets are in rig space as in Game.cs: Y up, +Z forward, the traveller's left at +X.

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


WALL, FRONT = .26, .215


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


def climb(phase):
    def hold(p, top):
        if p < .72: return top - CYCLE * p, 0
        q = (p - .72) / .28
        return top - CYCLE * .72 * (1 - smooth(q)), math.sin(q * math.pi)
    late = (phase + .5) % 1
    p = Pose()
    sway = .035 * math.sin(2 * math.pi * phase)
    trunk(p, V(sway, .99, -.05), .06, .12 * math.sin(2 * math.pi * phase), -.32)
    # The free foot follows the opposite hand up.
    for s, top, sole in (('l', phase, late), ('r', late, phase)):
        side = 1 if s == 'l' else -1
        y, off = hold(sole, .43)
        foothold(p, s, V(side * .13, y + .02 + head['ball_l'].z + .012 + .03 * off, .165 - .07 * off), .16, .6)
        y, off = hold(top, 1.73)
        along = V(-side * .06, 1, .5 - .3 * off)
        # Knuckles rest just above the batten and the fingers hook over it.
        handhold(p, s, V(side * .2, y + .015 + .02 * off, FRONT - .03 - .08 * off), along, V(0, -.4, 1), 1.0 - .65 * off, V(side * .8, -1, -.35))
    return p


def mantle(u, stand):
    path, rise = 2.04, 1.52
    went = u * path
    edge, forward = rise - min(went, rise), max(0, went - rise)
    push, over = smooth((went - .15) / .9), smooth((went - 1.0) / 1.02)
    hips = V(0, 1.02, -.12).lerp(V(0, .8, .02).lerp(stand.hips, over), push)
    lean = (.16 + .5 * math.sin(math.pi * min(1, push))) * (1 - over) + .3 * push * (1 - over)
    p = Pose()
    trunk(p, hips, lean, 0, -.25 * (1 - over))
    ball = head['ball_l'].z
    step, trail = smooth((went - .55) / .7), smooth((went - 1.15) / .8)
    right = V(-.13, .45, .12).lerp(V(-.12, max(edge, 0) + ball + .1 * math.sin(math.pi * step), .42 - forward * .7), step)
    left = V(.13, .3 - .2 * push, .1).lerp(stand.at('ball_l') + Vector((0, 0, .2 * math.sin(trail * math.pi))), trail)
    foothold(p, 'r', right.lerp(stand.at('ball_r'), over * over), .1 * (1 - over), .4 * (1 - over) + .1)
    foothold(p, 'l', left, .1 * (1 - trail), .4 * (1 - over) + .1)
    press = smooth((.7 - edge) / .5)
    for s in 'lr':
        side = 1 if s == 'l' else -1
        # Fingers hook the edge, then the palm presses down on it.
        along = V(-side * .1, 1, .5).lerp(V(-side * .2, .1, 1), press)
        face = V(0, -.4, 1).lerp(V(0, -1, .05), press)
        handhold(p, s, V(side * .24, max(edge + .02, .72), FRONT + .1 - forward), along, face, 1 - .85 * press, V(side * .8, -.6, -.6))
    return p.mixed(stand, smooth((u - .68) / .32))


# ---- Clips

arm1, clips1, made1 = source(UAL1)
idle = ground(retarget(arm1, clips1['Idle_Loop'], UE1))
clips = {'idle': (idle, clips1['Idle_Loop'].frame_range[1] / bpy.context.scene.render.fps)}
fps = bpy.context.scene.render.fps
walk = strike_first(ground(retarget(arm1, clips1['Walk_Loop'], UE1)))
seconds = clips1['Walk_Loop'].frame_range[1] / fps
clips['walk'] = (walk, seconds * stance_speed(walk, seconds) / WALK)
# The library jogs at over 6 m/s. A relaxed run keeps most of its posture and a third of its stride.
jog = strike_first(ground(retarget(arm1, clips1['Jog_Fwd_Loop'], UE1, seconds)))
run = ground([a.mixed(b, JOG, STRIDE) for a, b in zip(walk, jog)])
clips['run'] = (run, seconds * stance_speed(run, seconds) / RUN)
for name in ('walk', 'run'): print(f'CLIP {name}: one cycle in {clips[name][1]:.2f} s')
air = retarget(arm1, clips1['Jump_Loop'], UE1)
clips['air'] = (air, 1.6)
for name, action, step in (('sprint', 'Sprint_Loop', True), ('crouch', 'Crouch_Fwd_Loop', True), ('crouch_idle', 'Crouch_Idle_Loop', False), ('jump', 'Jump_Start', False), ('land', 'Jump_Land', False)):
    poses = ground(retarget(arm1, clips1[action], UE1))
    clips[name] = (strike_first(poses) if step else poses, clips1[action].frame_range[1] / fps)
    if step: print(f'CLIP {name}: {stance_speed(poses, clips[name][1]):.2f} m/s, one cycle in {clips[name][1]:.2f} s')
clips['reach'] = (ground(retarget(arm1, clips1['PickUp_Table'], UE1)), .8)
for i in range(POSES + 1): clips[f'climb{i}'] = ([climb(i / POSES)] * 2, .5)
frames = round(MANTLE * RATE)
clips['mantle'] = ([mantle(k / frames, idle[0]) for k in range(frames + 1)], MANTLE)
for o in made1: bpy.data.objects.remove(o)

rig.animation_data_create()
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
bpy.context.scene.render.fps = 60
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
            up = p.q[parent[n]]
            q = local_rest[n].to_quaternion().inverted() @ (up.inverted() @ p.q[n])
            if n in last and last[n].dot(q) < 0: q.negate()
            last[n] = q
            b.rotation_quaternion = q
            b.keyframe_insert('rotation_quaternion', frame=t)
            if n == 'pelvis':
                here = turn[parent[n]].inverted() @ (p.hips - head[parent[n]])
                b.location = local_rest[n].to_quaternion().inverted() @ (here - local_rest[n].translation)
                b.keyframe_insert('location', frame=t)
    for c in (action.fcurves if hasattr(action, 'fcurves') else []):
        for key in c.keyframe_points: key.interpolation = 'LINEAR'
    track = rig.animation_data.nla_tracks.new()
    track.name = name
    track.strips.new(name, 0, action)
    track.mute = True
    rig.animation_data.action = None
for b in rig.pose.bones:
    b.rotation_quaternion = (1, 0, 0, 0)
    b.location = (0, 0, 0)

if PREVIEW: bpy.ops.wm.save_as_mainfile(filepath=PREVIEW + '/traveller.blend')
bpy.ops.object.select_all(action='DESELECT')
for o in [rig] + [o for v in parts.values() for o in v]: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', use_selection=True, export_animations=True, export_animation_mode='NLA_TRACKS',
    export_materials='EXPORT', export_image_format='NONE', export_tangents=False, export_morph=False, export_all_influences=False,
    export_force_sampling=False, export_optimize_animation_size=True, export_yup=True, export_apply=False)
for n, (o,) in parts.items(): print('PART', n, len(o.data.vertices), sum(len(f.vertices) - 2 for f in o.data.polygons))
