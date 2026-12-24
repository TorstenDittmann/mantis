"""Build Assets/climber.glb from the figure that climber.py leaves behind: a finer head with the shapes of its face,
and CC0 animation on its skeleton.

  blender -b --python motion.py -- WORK/climber.blend UAL1.glb OUTPUT.glb

Loops are retargeted from the Universal Animation Library by the change of each bone in the world, so both skeletons may
rest differently. The poses on the wall are solved here with two-bone IK, and the game moves each hand and foot to its hold.
"""
import bpy, bmesh, math, sys
from mathutils import Matrix, Quaternion, Vector

BLEND, UAL1, OUT = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=BLEND)
scene = bpy.context.scene
rig = bpy.data.objects['Climber']
body = bpy.data.objects['body']
shapes = {n: {int(r[0]): Vector(r[1:]) for r in rows} for n, rows in scene['shapes'].to_dict().items()}
follow = scene['follow'].to_dict()
# Shapes that this story never needs stay out of the file.
SKIP = {'cheekPuff', 'jawForward', 'jawLeft', 'jawRight', 'mouthLeft', 'mouthRight', 'tongueOut', 'mouthShrugUpper', 'eyeLookInLeft', 'eyeLookInRight',
        'eyeLookOutLeft', 'eyeLookOutRight', 'mouthRollUpper', 'mouthFunnel', 'mouthPucker', 'mouthClose'}
shapes = {n: s for n, s in shapes.items() if n not in SKIP}
WALK, RUN, RATE, MANTLE, FRONT = 1.4, 3.0, 30, 1.7, .235

# ---- The head: one step finer, with every shape carried through the same step


def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


for m in list(body.modifiers):
    if m.type != 'ARMATURE': body.modifiers.remove(m)
neck = rig.data.bones['neck_01'].head_local
bodies = {v.index for v in body.data.vertices if any(body.vertex_groups[g.group].name == 'body' and g.weight > .5 for g in v.groups)}
keep = {i for i in bodies if body.data.vertices[i].co.z > neck.z - .055 and abs(body.data.vertices[i].co.x) < .105}


def cut(name, inside):
    """The part of the body with these vertices, and which vertex each one was."""
    o = body.copy(); o.data = body.data.copy(); o.name = o.data.name = name
    scene.collection.objects.link(o)
    bm = bmesh.new(); bm.from_mesh(o.data)
    was = bm.verts.layers.int.new('was')
    for v in bm.verts: v[was] = v.index
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index not in inside], context='VERTS')
    order = [v[was] for v in bm.verts]
    bm.to_mesh(o.data); bm.free()
    return o, order


def clean(o, kind=None):
    """Four deforming bones at most, one UV set and one material named after the part."""
    activate(o)
    names = {b.name for b in rig.data.bones}
    for g in list(o.vertex_groups):
        if g.name not in names: o.vertex_groups.remove(g)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4)
    bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    bpy.ops.object.shade_smooth()
    while len(o.data.uv_layers) > 1: o.data.uv_layers.remove(o.data.uv_layers[-1])
    o.data.materials.clear()
    o.data.materials.append(bpy.data.materials.new(kind or o.name))
    for p in o.data.polygons: p.material_index = 0
    if not any(m.type == 'ARMATURE' for m in o.modifiers):
        o.modifiers.new('a', 'ARMATURE').object = rig
    o.parent = rig
    o.data.name = o.name


def finer(o):
    m = o.modifiers.new('s', 'SUBSURF')
    m.levels, m.uv_smooth, m.boundary_smooth = 1, 'PRESERVE_BOUNDARIES', 'PRESERVE_CORNERS'
    return m


def refine(o, order):
    arm = [m for m in o.modifiers if m.type == 'ARMATURE']
    for m in arm: o.modifiers.remove(m)
    m = finer(o)
    base = [v.co.copy() for v in o.data.vertices]

    def shaped(moved):
        for v, p, i in zip(o.data.vertices, base, order): v.co = p + moved.get(i, Vector())
        o.data.update()
        e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        return [v.co.copy() for v in e.to_mesh().vertices]
    out = {n: shaped(s) for n, s in shapes.items()}
    shaped({})
    activate(o)
    bpy.ops.object.modifier_apply(modifier=m.name)
    return out


def keyed(o, places):
    o.shape_key_add(name='Basis')
    here = [v.co.copy() for v in o.data.vertices]
    for n, points in places.items():
        if max((a - b).length for a, b in zip(points, here)) < 2e-5: continue
        k = o.shape_key_add(name=n)
        for d, p in zip(k.data, points): d.co = p


skin, order = cut('skin', keep)
for v in skin.data.vertices:
    if v.co.z < neck.z - .03: v.select = True
places = refine(skin, order)
scalp, _ = cut('scalp', set(scene['scalp']) & bodies)
for o in (skin, scalp): clean(o)
keyed(skin, places)
for name in ('brows', 'lashes', 'teeth'):
    o = bpy.data.objects[name]
    clean(o)
    rows = follow[name]
    assert len(rows) == len(o.data.vertices), (name, len(rows), len(o.data.vertices))
    points = {}
    for n, s in shapes.items():
        zero = Vector()
        points[n] = [v.co + sum((s.get(int(r[k]), zero) * r[3 + k] for k in range(3)), Vector()) for v, r in zip(o.data.vertices, rows)]
    keyed(o, points)
bpy.data.objects.remove(body)
parts = [o for o in bpy.data.objects if o.type == 'MESH']
for o in parts:
    if o.name not in ('skin', 'scalp', 'brows', 'lashes', 'teeth'): clean(o)

# ---- What a vertex knows about its place: red is how open it is to the sky, green is dirt or cold skin, and blue is wear
# on edges or wet skin.

for o in list(bpy.data.objects):
    if o.type == 'LIGHT': bpy.data.objects.remove(o)
scene.render.engine = 'CYCLES'
scene.cycles.samples = 48
scene.world = scene.world or bpy.data.worlds.new('w')
scene.world.light_settings.distance = .16
BACKED = [o for o in parts if o.name not in ('scalp',)]
bpy.data.objects['scalp'].hide_render = True
for o in ('tail0', 'tail1'): bpy.data.objects[o].hide_render = True
bpy.ops.object.select_all(action='DESELECT')
for o in BACKED:
    a = o.data.color_attributes.new('Color', 'FLOAT_COLOR', 'POINT')
    o.data.color_attributes.active_color = a
    if o.name.startswith('tail'): continue
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
NOSE, FLOOR = None, 0
if True:
    face = bpy.data.objects['skin'].data
    NOSE = min((v.co for v in face.vertices), key=lambda c: c.y).copy()


def ease(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


for o in BACKED:
    me = o.data
    near = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        near[a].append(b); near[b].append(a)
    values = me.color_attributes['Color'].data
    bump = []
    for v in me.vertices:
        c = Vector()
        for k in near[v.index]: c += me.vertices[k].co - v.co
        size = sum((me.vertices[k].co - v.co).length for k in near[v.index]) or 1
        bump.append(max(0, -c.dot(v.normal) / size))
    for v in me.vertices:
        open_ = 1 if o.name.startswith('tail') else values[v.index].color[0]
        x, y, z = v.co
        if o.name == 'skin':
            # Cold air reddens the nose, the cheeks and the ears.
            cold = 1 - ease(.012, .034, (v.co - NOSE - Vector((0, .008, .004))).length)
            for side in (1, -1): cold = max(cold, .75 * (1 - ease(.012, .036, (v.co - NOSE - Vector((side * .041, .030, .006))).length)))
            cold = max(cold, .25 * ease(.066, .078, abs(x)) * ease(NOSE.z - .05, NOSE.z - .02, z))
            green, blue = cold, 0
        else:
            # Mud reaches up from the ground, and knees, elbows and cuffs touch the rock.
            green = 1 - ease(.12, .62, z)
            if o.name in ('coat', 'skirt'): green = max(green, .7 * (1 - ease(.62, .78, z)), .8 * ease(.50, .60, abs(x)))
            if o.name == 'trousers': green = max(green, .9 * ease(.0, .06, .10 - abs(z - .50)) * ease(0, .04, -y))
            if o.name == 'gloves': green = .6
            if o.name == 'canvas': green = .35 + .5 * (1 - ease(1.02, 1.18, z))
            blue = max(bump[v.index], sum(bump[k] for k in near[v.index]) / max(1, len(near[v.index])))
            blue = min(1, blue * 2.2)
        # Small parts have a plain picture, which the light on them multiplies.
        if o.name in ('brows', 'lashes'): green = blue = open_ = 1
        if o.name in ('teeth', 'brass'): green = blue = open_ = .25 + .75 * open_
        values[v.index].color = (open_, green, blue, 1)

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


def wall(across, reach_l, reach_r, foot_l, foot_r):
    """Hold on to a wall in front. Heights are above the soles' ground, as for a standing figure."""
    p = Pose()
    trunk(p, V(across, .96, -.02), .05, 0, -.30)
    for s, foot, hand in (('l', foot_l, reach_l), ('r', foot_r, reach_r)):
        side = 1 if s == 'l' else -1
        foothold(p, s, V(side * .15, foot + head['ball_l'].z, .20), .12, .7)
        handhold(p, s, V(side * .22, hand, FRONT), V(-side * .10, 1, .45), V(0, -.35, 1), 1.0, V(side * .9, -1, -.30))
    return p


def mantle(u, stand):
    """From both hands on the edge to standing on top. The game moves the figure up by RISE and then forward by REST."""
    path, rise = 2.02, 1.55
    went = u * path
    edge, forward = rise - min(went, rise), max(0, went - rise)
    push, over = smooth((went - .15) / .9), smooth((went - 1.0) / 1.02)
    hips = V(0, .98, -.08).lerp(V(0, .8, .02).lerp(stand.hips, over), push)
    lean = (.16 + .5 * math.sin(math.pi * min(1, push))) * (1 - over) + .3 * push * (1 - over)
    p = Pose()
    trunk(p, hips, lean, 0, -.25 * (1 - over))
    ball = head['ball_l'].z
    step, trail = smooth((went - .55) / .7), smooth((went - 1.15) / .8)
    right = V(-.13, .45, .16).lerp(V(-.12, max(edge, 0) + ball + .1 * math.sin(math.pi * step), .42 - forward * .7), step)
    left = V(.13, .3 - .2 * push, .14).lerp(stand.at('ball_l') + Vector((0, 0, .2 * math.sin(trail * math.pi))), trail)
    foothold(p, 'r', right.lerp(stand.at('ball_r'), over * over), .1 * (1 - over), .4 * (1 - over) + .1)
    foothold(p, 'l', left, .1 * (1 - trail), .4 * (1 - over) + .1)
    press = smooth((.7 - edge) / .5)
    for s in 'lr':
        side = 1 if s == 'l' else -1
        along = V(-side * .1, 1, .5).lerp(V(-side * .2, .1, 1), press)
        face = V(0, -.4, 1).lerp(V(0, -1, .05), press)
        handhold(p, s, V(side * .24, max(edge + .02, .72), FRONT + .1 - forward), along, face, 1 - .85 * press, V(side * .8, -.6, -.6))
    return p.mixed(stand, smooth((u - .68) / .32))


def haul(high):
    """Both hands on a line in front of the chest: one high, one low."""
    p = Pose()
    trunk(p, V(0, .985 if high else .955, -.02), .06 if high else .14, .10 if high else -.10, -.18 if high else -.02)
    for s in 'lr':
        side = 1 if s == 'l' else -1
        ball = head[f'ball_{s}']
        foothold(p, s, Vector((side * .13, ball.y - (.10 if s == 'l' else -.12), ball.z)), 0, .35)
        up = (s == 'l') == high
        handhold(p, s, V(side * .015, 1.62 if up else 1.08, .34), V(-side * .8, .25, .5), V(0, .1, 1), 1.15, V(side * .9, -.9, -.2))
    return p


# The run: where the ball of a foot is, from one landing to the next. Phase, meters behind the hips, meters above the ground,
# and how far the heel is up, in degrees. On the ground it moves back at exactly RUN.
STRIDE, GROUNDED, LANDS = .72, .35, -.30
OFF = LANDS + RUN * STRIDE * GROUNDED
SWING = [(GROUNDED, OFF, 0, 48), (.43, OFF + .07, .13, 78), (.52, OFF - .03, .27, 92), (.62, .13, .32, 78), (.72, -.17, .24, 42), (.82, -.40, .15, 10), (.91, -.42, .065, -10), (1, LANDS, 0, -8)]


def path(t):
    t %= 1
    if t <= GROUNDED:
        u = t / GROUNDED
        return LANDS + RUN * STRIDE * t, 0, -8 * (1 - smooth(u / .25)) + 48 * smooth((u - .45) / .55) ** 1.3
    # A smooth curve through the points of the swing. It leaves and meets the ground at the ground's speed.
    k = next(i for i in range(len(SWING) - 1) if SWING[i + 1][0] >= t)
    def slope(i, c):
        if c == 1 and i in (0, len(SWING) - 1): return RUN * STRIDE
        if i == 0: return {2: .9, 3: 330}[c]
        if i == len(SWING) - 1: return {2: -.55, 3: 25}[c]
        return (SWING[i + 1][c] - SWING[i - 1][c]) / (SWING[i + 1][0] - SWING[i - 1][0])
    (a, b), wide = (SWING[k], SWING[k + 1]), SWING[k + 1][0] - SWING[k][0]
    u = (t - a[0]) / wide
    return tuple((2 * u ** 3 - 3 * u * u + 1) * a[c] + (u ** 3 - 2 * u * u + u) * wide * slope(k, c) + (3 * u * u - 2 * u ** 3) * b[c] + (u ** 3 - u * u) * wide * slope(k + 1, c) for c in (1, 2, 3))


def runner(t):
    """An easy run uphill with a rucksack: short quick steps, a quiet head, and arms that swing from the shoulder."""
    p = Pose()
    wave = lambda at: math.cos(math.tau * (t - at))
    # The body sinks as a leg takes the weight and rises over the flight. It leans over the leg that stands.
    middle = GROUNDED * .5
    hips = V(.018 * wave(middle), .945 - .030 * math.cos(2 * math.tau * (t - middle - .02)), .012 * math.cos(2 * math.tau * (t - middle - .2)))
    twist = .13 * wave(-.06)
    trunk(p, hips, .19, twist, .03)
    # The hip of the free leg drops a little.
    p.spin('pelvis', Quaternion((0, 1, 0), .045 * wave(middle)))
    p.spin('spine_01', Quaternion((0, 1, 0), -.06 * wave(middle)))
    for s in 'lr':
        side, own = (1, t) if s == 'l' else (-1, t + .5)
        back, up, heel = path(own)
        foothold(p, s, Vector((side * .062, back, head[f'ball_{s}'].z + up)), -math.radians(heel), .10)
        # The arm goes with the other leg, and the elbow opens on its way back.
        swing = math.cos(math.tau * (own - .5 + .06))
        angle, bend = math.radians(-14 + 30 * swing), math.radians(88 + 16 * swing)
        out_ = .20 - .05 * swing
        upper = V(side * out_, -math.cos(angle), math.sin(angle)).normalized()
        fore = V(-side * (.02 + .08 * max(0, swing)), -math.cos(angle + bend), math.sin(angle + bend)).normalized()
        l1, l2 = (head[f'lowerarm_{s}'] - head[f'upperarm_{s}']).length, (head[f'hand_{s}'] - head[f'lowerarm_{s}']).length
        p.spin(f'clavicle_{s}', Quaternion((0, 0, 1), side * -.10 * swing))
        shoulder = p.at(f'upperarm_{s}')
        elbow = shoulder + upper * l1
        limb(p, f'upperarm_{s}', f'lowerarm_{s}', f'hand_{s}', elbow + fore * l2, elbow - (shoulder + elbow + fore * l2) / 2)
        # A loose fist with the thumb on top.
        grip(p, s, (fore + V(0, .05, 0)).normalized(), V(-side, -.15, 0), .62, .22)
    return p


# The clear front of the eyeball has a patch of its own in the picture. The engine draws the ball below it as wet instead.
eyes = bpy.data.objects['eyes']
bm = bmesh.new(); bm.from_mesh(eyes.data)
layer = bm.loops.layers.uv.active
bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(l[layer].uv.x > .86 and l[layer].uv.y < .14 for l in f.loops)], context='FACES')
bm.to_mesh(eyes.data); bm.free()

# ---- Clips

arm1, clips1, made1 = source(UAL1)
fps = scene.render.fps
idle = ground(retarget(arm1, clips1['Idle_Loop'], UE1))
clips = {'idle': (idle, clips1['Idle_Loop'].frame_range[1] / fps)}
walk = strike_first(ground(retarget(arm1, clips1['Walk_Loop'], UE1)))
seconds = clips1['Walk_Loop'].frame_range[1] / fps
clips['walk'] = (walk, seconds * stance_speed(walk, seconds) / WALK)
count = round(STRIDE * RATE * 2)
clips['run'] = (strike_first([runner(k / count) for k in range(count + 1)]), STRIDE)
for name in ('walk', 'run'): print(f'CLIP {name}: one cycle in {clips[name][1]:.2f} s')
clips['air'] = (retarget(arm1, clips1['Jump_Loop'], UE1), 1.6)
clips['land'] = (ground(retarget(arm1, clips1['Jump_Land'], UE1)), clips1['Jump_Land'].frame_range[1] / fps)
clips['reach'] = (ground(retarget(arm1, clips1['PickUp_Table'], UE1)), .9)
clips['wall'] = ([wall(0, 1.62, 1.62, .42, .42)] * 2, .5)
clips['wall_l'] = ([wall(.03, 1.86, 1.50, .30, .62)] * 2, .5)
clips['wall_r'] = ([wall(-.03, 1.50, 1.86, .62, .30)] * 2, .5)
clips['haul0'] = ([haul(True)] * 2, .5)
clips['haul1'] = ([haul(False)] * 2, .5)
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

bpy.ops.object.select_all(action='DESELECT')
for o in [rig] + parts: o.select_set(True)
bpy.ops.export_scene.gltf(filepath=OUT, export_format='GLB', use_selection=True, export_animations=True, export_animation_mode='NLA_TRACKS',
    export_vertex_color='ACTIVE', export_active_vertex_color_when_no_material=True, export_materials='EXPORT', export_image_format='NONE', export_tangents=False, export_morph=True, export_morph_normal=True, export_morph_animation=False,
    export_all_influences=False, export_force_sampling=False, export_optimize_animation_size=True, export_yup=True, export_apply=False)
for o in parts: print('PART', o.name, len(o.data.vertices), sum(len(p.vertices) - 2 for p in o.data.polygons), len(o.data.shape_keys.key_blocks) - 1 if o.data.shape_keys else 0)
print('EYES', *[tuple(round(x, 4) for x in head[f'eye_{s}']) for s in 'lr'], 'HEAD', tuple(round(x, 4) for x in head[HEAD]), 'CAP', *[round(x, 4) for x in scene['headwear']])
