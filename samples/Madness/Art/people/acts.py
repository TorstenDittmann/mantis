"""Give the man of man.py his movements and write him for the game, near, middling and far.

  blender -b --python acts.py -- WORK/man.blend UAL1.glb UAL2.glb OUTPUT

Writes OUTPUT/man.glb with every clip, and OUTPUT/man_mid.glb and OUTPUT/man_far.glb with fewer triangles and no clips. Walks, talks and falls come from the
Universal Animation Libraries (CC0) by the change of each bone in the world, so both skeletons may rest differently. Work with the hands is solved here
with two-bone IK. A clip that repeats ends where it begins.
"""
import bpy, bmesh, math, random, sys
from mathutils import Matrix, Quaternion, Vector, noise

BLEND, UAL1, UAL2, OUT = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.open_mainfile(filepath=BLEND)
scene = bpy.context.scene
rig = bpy.data.objects['Man']
WALK, TRUDGE, RUN, RATE = 1.4, .95, 3.2, 30
random.seed(3)


def activate(o):
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)


def ease(a, b, x):
    t = max(0, min(1, (x - a) / (b - a)))
    return t * t * (3 - 2 * t)


# ---- What a point knows about its place: red is how open it is to the sky, green is where snow and dirt cling, blue is wear on edges.
# Alpha holds the fabric, from 0 to 7 eighths, and between two of them how much the wind moves it.

parts = [o for o in bpy.data.objects if o.type == 'MESH']
for o in list(bpy.data.objects):
    if o.type == 'LIGHT': bpy.data.objects.remove(o)
scene.render.engine = 'CYCLES'
scene.cycles.samples = 32
scene.world = scene.world or bpy.data.worlds.new('w')
scene.world.light_settings.distance = .22
for o in parts:
    o.data.color_attributes.active_color = o.data.color_attributes.new('Color', 'FLOAT_COLOR', 'POINT')
for o in parts:
    # Each part is shaded by the clothes and by itself, because hoods and caps never come together.
    for other in parts: other.hide_render = other is not o and other.name not in (('mittens',) if o.name == 'clothes' else ('clothes',))
    activate(o)
    bpy.ops.object.bake(type='AO', target='VERTEX_COLORS')
for o in parts:
    me = o.data
    near = [[] for _ in me.vertices]
    for e in me.edges:
        a, b = e.vertices
        near[a].append(b); near[b].append(a)
    bump = []
    for v in me.vertices:
        c = Vector()
        for k in near[v.index]: c += me.vertices[k].co - v.co
        size = sum((me.vertices[k].co - v.co).length for k in near[v.index]) or 1
        bump.append(max(0, -c.dot(v.normal) / size))
    values = me.color_attributes['Color'].data
    made, sway = me.attributes.get('made'), me.attributes.get('sway')
    for v in me.vertices:
        x, y, z = v.co
        cling = max(1 - ease(.03, .50, z), .75 * ease(.10, .02, abs(z - .52)) * ease(.02, -.06, y), .8 * ease(.08, .0, abs(z - .74)), .5 * ease(.36, .5, abs(x)))
        worn = min(1, 2.2 * max(bump[v.index], sum(bump[k] for k in near[v.index]) / max(1, len(near[v.index]))))
        a = ((made.data[v.index].value if made else 0) + .02 + .9 * (sway.data[v.index].value if sway else 0)) / 8
        values[v.index].color = (values[v.index].color[0], cling, worn, a)
for o in parts:
    o.hide_render = False
    for n in ('made', 'sway'):
        if n in o.data.attributes: o.data.attributes.remove(o.data.attributes[n])
    o.data.materials.clear(); o.data.materials.append(bpy.data.materials.new(o.name))
    for p in o.data.polygons: p.material_index = 0; p.use_smooth = True
    if not any(m.type == 'ARMATURE' for m in o.modifiers): o.modifiers.new('a', 'ARMATURE').object = rig
    o.parent = rig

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



def stand(hips=(0, .975, 0), lean=0, twist=0, nod=0, left=(.17, .13), right=(-.17, .13), up=(0, 0), splay=.45, heel=(0, 0)):
    """A trunk on two feet. Feet are given by where their balls stand, to the side and ahead."""
    p = Pose()
    trunk(p, V(*hips), lean, twist, nod)
    for s, (x, z), h, k in (('l', left, up[0], heel[0]), ('r', right, up[1], heel[1])): foothold(p, s, V(x, head[f'ball_{s}'].z + h, z), -k, splay)
    return p


def hand(p, s, at, along, face, curl=1.1, bend=None):
    side = 1 if s == 'l' else -1
    handhold(p, s, V(*at), V(*along), V(*face), curl, V(*(bend or (side * .8, -.8, -.35))))


def wave(u, k=1, at=0): return math.sin(TAU * (k * u + at))


TAU = math.tau


def loop(f, seconds):
    n = round(seconds * RATE)
    return [f(k / n) for k in range(n + 1)], seconds


def shake(u, k, size, seed=0):
    """A tremble that ends as it begins."""
    a, b = TAU * u, seed * 7.1
    return size * (math.sin(a * k + b) + .6 * math.sin(a * (k * 2 - 1) + b * 2) + .4 * math.sin(a * (k + 3) + b * 3)) / 2


def bulk(poses, out_=.13):
    """Clips from a slim figure: hold the arms off the thick coat."""
    for p in poses:
        for s, side in (('l', 1), ('r', -1)): p.spin(f'upperarm_{s}', Quaternion((0, 1, 0), -side * out_))
    return poses


# ---- Work

def rowing(u):
    """One pull. The oar is in the water until .45, and hands go down and out again to the next one. He sits on a thwart .30 high."""
    pull = ease(.02, .43, u) - ease(.52, .97, u)
    lean = .62 - .92 * (ease(.0, .40, u) - ease(.60, .98, u))
    p = Pose()
    trunk(p, V(0, .43, -.05 - .02 * pull), lean, 0, .10 + .25 * (1 - pull))
    for s, side in (('l', 1), ('r', -1)): foothold(p, s, V(side * .15, .10, .60), .35, .35)
    out_ = u > .47
    high = .80 + .05 * math.sin(math.pi * min(1, u / .45)) if not out_ else .80 - .13 * math.sin(math.pi * (u - .47) / .53)
    reach = .80 - .55 * pull
    for s, side in (('l', 1), ('r', -1)): hand(p, s, (side * .13, high, reach), (-side * .15, .45, 1), (0, -1, .35), 1.35, (side * 1, -.9, -.25))
    return p


def hanging(u):
    """In the water to his chest, both hands on whatever holds him, the legs searching for ground."""
    p = Pose()
    trunk(p, V(.03 * wave(u), .80 + .04 * wave(u, 2), .03 * wave(u, 1, .2)), -.05 + .10 * wave(u, 1, .3), .12 * wave(u, 1, .1), -.45 + .1 * wave(u, 2))
    for s, side, at in (('l', 1, 0), ('r', -1, .5)): foothold(p, s, V(side * .14, .12 + .14 * wave(u, 1, at), .05 + .26 * wave(u, 1, at + .25)), -.9, .3)
    for s, side in (('l', 1), ('r', -1)): hand(p, s, (side * .19, 1.93, .20 + .02 * side * wave(u)), (0, .55, .8), (0, -.8, .6), 1.4, (side * .7, -.5, .4))
    return p


def hauling(u):
    """Hand over hand on a rope that comes from ahead, with his weight behind it."""
    p = stand((.015 * wave(u, 1, .1), .90, -.12 - .05 * wave(u, 2, .1)), -.12 + .10 * wave(u, 2, .35), .16 * wave(u, 1), .05, left=(.13, .42), right=(-.17, -.14), splay=.6)
    for s, side, at in (('l', 1, 0), ('r', -1, .5)):
        t = (u + at) % 1
        # Half of the time it holds and pulls, then it reaches ahead over the other.
        z, y = (.70 - .48 * ease(0, 1, t / .55), 1.13) if t < .55 else (.22 + .48 * ease(0, 1, (t - .55) / .45), 1.13 + .10 * math.sin(math.pi * (t - .55) / .45))
        hand(p, s, (side * .03, y, z), (-side * .35, .35, 1), (side * -.1, -1, .2), 1.4 if t < .6 or t > .95 else .7, (side * .9, -.9, -.2))
    return p


def drilling(u):
    """Both fists on the bar of the drill, and all of him shakes with it."""
    j = lambda k: shake(u, 14, .006, k)
    p = stand((j(1), .90 + .015 * wave(u) + j(2), -.10), .34 + .03 * wave(u), .02 * wave(u, 1, .3), .30 + j(3) * 3, left=(.24, .22), right=(-.24, .02), splay=.7)
    for s, side in (('l', 1), ('r', -1)): hand(p, s, (side * .23 + j(4), 1.04 + .012 * wave(u) + j(5), .40 + j(6)), (-side * .25, -.1, 1), (0, -1, -.1), 1.45, (side * 1, -.4, -.3))
    return p


def sawing(u):
    go = wave(u)
    p = stand((0, .90, -.05), .50, -.16 + .16 * go, .50, left=(.18, .36), right=(-.20, -.08), splay=.6)
    hand(p, 'l', (.24, .84, .42), (-.35, -.4, 1), (0, -1, 0), .8, (.9, -.5, -.4))
    hand(p, 'r', (-.06, .90 - .03 * go, .44 + .17 * go), (.05, -.25, 1), (1, 0, 0), 1.45, (-.7, -.3, -.9))
    return p


def cutting(u):
    go = wave(u)
    p = stand((0, .955, 0), .20, .05 * go, .42 + .03 * wave(u, 1, .2), left=(.16, .20), right=(-.16, .08))
    hand(p, 'l', (.10, 1.10, .36), (-.6, .2, .9), (-.2, -1, 0), 1.35)
    hand(p, 'r', (-.05 + .05 * go, 1.14 - .02 * go, .37 - .05 * go), (.7, .1, .7), (.2, -1, 0), 1.35)
    return p


def lifting(u):
    """Down to something heavy, and up with it."""
    down = ease(.0, .28, u) - ease(.42, .95, u)
    p = stand((0, .955 - .43 * down, -.03 - .16 * down), .10 + .72 * down - .14 * ease(.5, .9, u), 0, .25 * down, left=(.21, .16), right=(-.21, .16), splay=.8, heel=(.25 * down, .25 * down))
    for s, side in (('l', 1), ('r', -1)): hand(p, s, (side * (.26 - .02 * ease(.3, .4, u)), .98 - .74 * down - .02 * (1 - ease(.2, .4, u)), .36 + .06 * down), (-side * .5, -.5, .8), (-side * .8, .5, 0), .9, (side * 1, -.3, -.6))
    return p


def passing(u):
    """Takes something from his left and gives it on to his right."""
    turn_, full = -.62 * math.cos(TAU * u), ease(.02, .10, u) - ease(.50, .60, u)
    p = stand((-.03 * math.cos(TAU * u) * -1, .955, 0), .12 + .08 * abs(math.cos(TAU * u)), -turn_, .10, left=(.21, .13), right=(-.21, .13))
    q = Quaternion((0, 0, 1), -turn_ * -1.5)
    for s, side in (('l', 1), ('r', -1)):
        at = q @ V(side * (.20 - .03 * full), 1.06 + .03 * wave(u, 2), .44)
        along, face = q @ V(-side * .4, .1, 1), q @ V(-side * 1, .2, 0)
        handhold(p, s, at, along, face, .75, V(side * .9, -.9, -.2))
    return p


def holding(u):
    """A lamp held up in his right hand."""
    p = stand((.02, .97, 0), .02 + .01 * wave(u), .10, .04 * wave(u, 1, .2), left=(.16, .10), right=(-.18, .19))
    hang_(p, 'l', u)
    hand(p, 'r', (-.30, 1.56 + .012 * wave(u), .34 + .008 * wave(u, 1, .3)), (.15, .35, 1), (.9, -.3, 0), 1.45, (-.8, -.9, -.1))
    return p


def hang_(p, s, u, out_=.34, z=.03, y=.80):
    """An arm that hangs beside the coat."""
    side = 1 if s == 'l' else -1
    hand(p, s, (side * (out_ + .006 * wave(u, 1, .1)), y + .004 * wave(u), z), (side * .02, -1, .12), (-side * 1, 0, .1), .45, (side * .5, -.2, -.9))


def torch(u):
    p = stand((0, .972, 0), .05, .06, .03 * wave(u, 1, .2), left=(.16, .18), right=(-.17, .10))
    hang_(p, 'l', u)
    hand(p, 'r', (-.23, 1.17 + .006 * wave(u), .40), (.06, .06, 1), (.75, -.65, 0), 1.45, (-.8, -.9, -.4))
    return p


def pointing(u):
    p = stand((.02, .972, 0), .04, .22, .02 * wave(u), left=(.16, .20), right=(-.18, .06))
    hang_(p, 'l', u)
    hand(p, 'r', (-.22, 1.46 + .012 * wave(u), .66), (.04, .08, 1), (.35, -1, 0), 1.35, (-.6, -1, -.1))
    q = p.q[f'hand_r']
    for i in (1, 2, 3): p.q[f'index_0{i}_r'] = q @ turn['hand_r'].inverted() @ turn[f'index_0{i}_r']
    return p


def warming(u):
    """Stamps from foot to foot and rubs his hands before his mouth."""
    a = wave(u)
    p = stand((.035 * a, .955 - .012 * abs(a), -.01), .16, .05 * a, .22 + .03 * wave(u, 2), left=(.14, .15), right=(-.14, .15), up=(.035 * max(0, -a) ** 2, .035 * max(0, a) ** 2))
    rub = .035 * wave(u, 5)
    for s, side in (('l', 1), ('r', -1)):
        p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * .16))
        hand(p, s, (side * .035, 1.36 + side * rub, .27 + side * rub * .4), (-side * .25, 1, .2), (-side * 1, 0, 0), .30, (side * .7, -1, .1))
    return p


def hugging(u):
    """How a man stands in the cold when nothing is asked of him: shoulders up, fists under the arms, never quite still."""
    a = wave(u)
    p = stand((.030 * a, .960 - .008 * abs(a), -.01), .13 + .01 * wave(u, 2), .05 * wave(u, 1, .1), .16 + .04 * wave(u, 1, .4), left=(.15, .14), right=(-.15, .11), up=(.02 * max(0, -a) ** 3, .02 * max(0, a) ** 3))
    for s, side in (('l', 1), ('r', -1)):
        p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * .20))
        hand(p, s, (-side * .13, 1.20 + side * .035 + shake(u, 21, .003, side), .245 + .035 * (side > 0)), (-side * 1, .12, -.12), (0, -.2, -1), .55, (side * .7, -1, .25))
    return p


def cowering(u):
    """On his knees and heels with his hands over his ears."""
    j = shake(u, 17, .007, 1)
    p = stand((j, .44 + .012 * wave(u, 2), -.10), .92 + .04 * wave(u, 2, .1), .05 * wave(u), .75, left=(.17, .20), right=(-.19, .02), splay=.8, heel=(.3, .9))
    ear = p.at(HEAD) + p.q[HEAD] @ turn[HEAD].inverted() @ Vector((0, -.012, .07))
    for s, side in (('l', 1), ('r', -1)):
        across = p.q[HEAD] @ turn[HEAD].inverted()
        at = ear + across @ Vector((side * .115, .0, .01))
        handhold(p, s, at, across @ Vector((-side * .05, .45, .9)), across @ Vector((-side, 0, 0)), .25, V(side * .8, -.8, .7))
    return p


def bracing(u):
    """Holds a wall of canvas or a door against something outside that pushes in blows."""
    hit = math.exp(-((u - .25) / .05) ** 2) + .7 * math.exp(-((u - .72) / .05) ** 2)
    j = shake(u, 19, .004, 2)
    p = stand((j, .87 - .02 * hit, -.10 - .06 * hit), .42 - .10 * hit, .06 * wave(u), -.05 + .2 * hit, left=(.17, .16), right=(-.18, -.42), splay=.5, heel=(0, .55))
    for s, side in (('l', 1), ('r', -1)): hand(p, s, (side * .24, 1.38 + .03 * side + j, .58 - .07 * hit), (0, 1, .18), (0, -.12, 1), .12, (side * 1, -.7, -.2))
    return p


def shouting(u):
    out_ = ease(.10, .25, u) - ease(.55, .80, u)
    p = stand((0, .965, .02 * out_), .02 + .16 * out_, .10, -.16 * out_, left=(.16, .28), right=(-.17, -.02))
    mouth = p.at(HEAD) + p.q[HEAD] @ turn[HEAD].inverted() @ Vector((0, -.13, -.02))
    for s, side in (('l', 1), ('r', -1)):
        if s == 'r': hang_(p, 'r', u); continue
        handhold(p, s, mouth + V(side * .085, .02, .035), V(-side * .1, 1, .35), V(-side * 1, 0, -.35), .25, V(side * .9, -.9, .1))
    return p


def crawling(u):
    """On hands and knees, low under the wind."""
    p = Pose()
    trunk(p, V(.03 * wave(u), .46 + .015 * wave(u, 2), -.25), 1.32, .10 * wave(u), .62)
    for s, side, at in (('l', 1, 0), ('r', -1, .5)):
        t = (u + at) % 1
        z = .36 - .30 * t / .6 if t < .6 else .06 + .30 * ease(.6, 1, t); up = 0 if t < .6 else .09 * math.sin(math.pi * (t - .6) / .4)
        hand(p, s, (side * .23, .06 + up, z + .12), (0, -.05, 1), (0, -1, 0), .25, (side * .6, .1, -1))
        t = (t + .5) % 1
        k = -.08 - .28 * t / .6 if t < .6 else -.36 + .28 * ease(.6, 1, t); up = 0 if t < .6 else .04 * math.sin(math.pi * (t - .6) / .4)
        ankle = V(side * .15, .11 + up, k - .52)
        limb(p, f'thigh_{s}', f'calf_{s}', f'foot_{s}', ankle, V(side * .25, -1, .75))
        q = Quaternion((1, 0, 0), 1.25)
        p.q[f'foot_{s}'] = q @ turn[f'foot_{s}']; p.q[f'ball_{s}'] = Quaternion((1, 0, 0), .5) @ turn[f'ball_{s}']
    return p


def dragged(u):
    """Something has him by the legs and pulls him away on his belly. His hands find nothing to hold."""
    p = Pose()
    trunk(p, V(.05 * wave(u), .20 + .02 * wave(u, 2), -.1), 1.50 - .12 * abs(wave(u, 1, .1)), .28 * wave(u), -.15)
    for s, side, at in (('l', 1, 0), ('r', -1, .5)):
        t = (u + at) % 1
        z = 1.12 - .42 * ease(0, .55, t) if t < .55 else .70 + .42 * ease(.55, 1, t); up = 0 if t < .55 else .16 * math.sin(math.pi * (t - .55) / .45)
        hand(p, s, (side * .24, .05 + up, z - .1), (0, -.10, 1), (0, -1, .1), .9 if t < .55 else .2, (side * 1, .5, -.4))
        limb(p, f'thigh_{s}', f'calf_{s}', f'foot_{s}', V(side * (.10 + .04 * wave(u, 1, at)), .26 + .10 * wave(u, 2, at), -.92), V(side * .4, -1, .1))
        p.q[f'foot_{s}'] = Quaternion((1, 0, 0), 1.7) @ turn[f'foot_{s}']; p.q[f'ball_{s}'] = Quaternion((1, 0, 0), 1.7) @ turn[f'ball_{s}']
    return p


def rifle(kick=0, raise_=1, work=0):
    """The butt at his right shoulder, his cheek on it. The muzzle points straight ahead at the height of his eyes."""
    y = 1.02 + .40 * raise_
    p = stand((0, .955, -.03 - .02 * kick), .10 - .07 * kick, -.42 * raise_, .10 * raise_, left=(.13, .34), right=(-.19, -.08), splay=.55)
    # The head stays on the target and leans to the stock.
    p.spin('neck_01', Quaternion((0, 0, 1), .30 * raise_)); p.spin(HEAD, Quaternion((0, 0, 1), .30 * raise_) @ Quaternion((0, 1, 0), -.20 * raise_))
    back = .035 * kick
    hand(p, 'l', (-.02, y - .04 + .02 * kick, .56 - back), (-.35, .30, 1), (-.2, 1, 0), .95, (.6, -1, .1))
    # The bolt: up, back, forward and down.
    r = (-.095 - .03 * math.sin(math.pi * work), y - .035 + .035 * math.sin(math.pi * work), .20 - back - .10 * math.sin(math.pi * work))
    hand(p, 'r', r, (.25, .25, 1), (.9, -.2, 0), 1.3, (-1, -.55, -.2))
    return p


def fallen(u):
    """He lies half on his side, props himself on one arm and holds what hurts with the other."""
    a = wave(u)
    p = Pose()
    trunk(p, V(0, .155, 0), 0, 0, 0)
    p.spin('pelvis', Quaternion((0, 0, 1), .35) @ Quaternion((1, 0, 0), -1.02 + .02 * a))
    p.spin('spine_01', Quaternion((1, 0, 0), .16 + .02 * a)); p.spin('spine_03', Quaternion((1, 0, 0), .16 + .02 * a))
    p.spin(HEAD, Quaternion((1, 0, 0), .42 + .14 * wave(u, 1, .2)) @ Quaternion((0, 0, 1), -.12 * a))
    foothold(p, 'l', V(.16, head['ball_l'].z + .01, .62), 0, .5)
    limb(p, 'thigh_r', 'calf_r', 'foot_r', V(-.24, .10, .84 + .02 * wave(u, 1, .3)), V(-.5, 1, 0))
    p.q['foot_r'] = Quaternion((0, 0, 1), .5) @ Quaternion((1, 0, 0), -.9) @ turn['foot_r']; p.q['ball_r'] = p.q['foot_r'] @ turn['foot_r'].inverted() @ turn['ball_r']
    hand(p, 'r', (-.40, .045, -.42), (-.5, 0, -.8), (0, -1, 0), .2, (-.6, .4, -.7))
    belly = p.at('spine_01') + p.q['spine_01'] @ turn['spine_01'].inverted() @ Vector((.05, -.175, .07))
    handhold(p, 'l', belly, V(-1, .1, -.15), p.q['spine_01'] @ turn['spine_01'].inverted() @ Vector((0, 1, 0)), .5, V(1, .2, .2))
    return p


def flat(u, still=False):
    """On his back. Asleep he breathes. Dead he does not, and lies as he fell."""
    a = 0 if still else wave(u)
    p = Pose()
    trunk(p, V(0, .15, 0), 0, 0, 0)
    p.spin('pelvis', Quaternion((1, 0, 0), -math.pi / 2 + (.02 if still else 0)))
    p.spin('spine_02', Quaternion((1, 0, 0), .05 + .012 * a))
    if still:
        p.spin('spine_01', Quaternion((0, 0, 1), .06)); p.spin(HEAD, Quaternion((0, 1, 0), 0) @ Quaternion((0, 0, 1), .0) @ Quaternion((0, 1, 0), .55))
        limb(p, 'thigh_l', 'calf_l', 'foot_l', V(.20, .09, .84), V(.6, 1, 0)); limb(p, 'thigh_r', 'calf_r', 'foot_r', V(-.30, .09, .62), V(-1, .55, 0))
        hand(p, 'l', (.62, .05, -.30), (.8, 0, .4), (0, -1, 0), .5, (.2, .3, -1)); hand(p, 'r', (-.16, .30, -.14), (.9, -.1, .1), (0, -1, 0), .45, (-1, .1, .2))
    else:
        for s, side in (('l', 1), ('r', -1)):
            limb(p, f'thigh_{s}', f'calf_{s}', f'foot_{s}', V(side * .13, .09, .87), V(side * .3, 1, 0))
            hand(p, s, (side * .02, .315 + .006 * a, -.16 + side * .05), (-side * .9, -.1, .1), (0, -1, 0), .3, (side * 1, .1, .2))
        p.spin(HEAD, Quaternion((1, 0, 0), .22))
    for s, side in (('l', 1), ('r', -1)):
        q = Quaternion((0, 0, 1), side * -.0) @ Quaternion((0, 1, 0), side * .45) @ Quaternion((1, 0, 0), -math.pi / 2 + .35)
        p.q[f'foot_{s}'] = q @ turn[f'foot_{s}']; p.q[f'ball_{s}'] = q @ turn[f'ball_{s}']
    return p


def camera(u):
    p = stand((0, .965, 0), .05, 0, .10, left=(.15, .20), right=(-.17, .04))
    for s, side in (('l', 1), ('r', -1)): hand(p, s, (side * .085, 1.60 + .003 * wave(u), .24), (-side * .5, .5, .8), (-side * 1, .1, -.2), .9, (side * .6, -1, .2))
    return p


def writing(u):
    p = stand((.02, .965, 0), .10, .06, .48, left=(.15, .12), right=(-.18, .17))
    hand(p, 'l', (.07, 1.13, .36), (-.75, .1, .7), (0, 1, -.2), .5)
    hand(p, 'r', (-.03 + .045 * ((u * 4) % 1), 1.175 + .003 * wave(u, 24), .35 - .012 * int(u * 4)), (.45, -.1, .8), (.3, -1, 0), 1.1)
    return p


def tothemouth(u, stay):
    """A cup, or a pipe that stays there."""
    up = ease(.15, .32, u) - ease(.62, .80, u) if not stay else 1 - .8 * (ease(.45, .58, u) - ease(.80, .93, u))
    p = stand((.02 * wave(u), .97, 0), .04, .06, .05 - .16 * up * (not stay), left=(.16, .12), right=(-.17, .16))
    hang_(p, 'l', u)
    mouth = p.at(HEAD) + p.q[HEAD] @ turn[HEAD].inverted() @ Vector((-.02, -.155, -.035))
    at = V(-.16, 1.18, .32).lerp(mouth, up)
    handhold(p, 'r', at, V(.55, .45, .4), V(.6, 0, -.7), 1.1, V(-.8, -1, .1))
    return p


def praying(u):
    p = Pose()
    trunk(p, V(0, .53, -.02), .30, 0, .45 + .02 * wave(u))
    for s, side in (('l', 1), ('r', -1)):
        limb(p, f'thigh_{s}', f'calf_{s}', f'foot_{s}', V(side * .13, .11, -.42), V(side * .15, -1, .6))
        p.q[f'foot_{s}'] = Quaternion((1, 0, 0), 1.2) @ turn[f'foot_{s}']; p.q[f'ball_{s}'] = Quaternion((1, 0, 0), .4) @ turn[f'ball_{s}']
        hand(p, s, (side * .025, .98 + .004 * wave(u), .33), (-side * .1, 1, .35), (-side * 1, 0, 0), .9, (side * .7, -1, .1))
    return p


def waving(u):
    p = stand((.02, .975, 0), -.02, .05, -.10, left=(.17, .10), right=(-.18, .16))
    hang_(p, 'l', u)
    hand(p, 'r', (-.36 + .16 * wave(u), 1.94 - .03 * abs(wave(u)), .12), (.25 * wave(u), 1, .1), (0, 0, 1), .15, (-1, -.2, .1))
    return p


def panting(u):
    """Hands on his knees, and out of breath."""
    a = wave(u)
    p = stand((0, .86, -.16), .80 + .05 * a, 0, .10 - .10 * a, left=(.20, .10), right=(-.20, .10), splay=.6)
    for s, side in (('l', 1), ('r', -1)):
        knee = p.at(f'calf_{s}')
        handhold(p, s, knee + V(side * .01, .07, .085), V(-side * .5, -.8, .5), V(0, -.6, -.8), .5, V(side * 1, .0, -.4))
        p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * (.10 + .05 * a)))
    return p


def dreading(u):
    """Fear that he tries to hide: small, turned half away, the hands before his chest."""
    j = shake(u, 23, .004, 5)
    p = stand((-.03 + j, .92, -.06), .20, -.28 + .03 * wave(u), .02 + .04 * wave(u, 1, .3), left=(.13, .22), right=(-.17, -.05))
    p.spin('neck_01', Quaternion((0, 0, 1), .22)); p.spin(HEAD, Quaternion((0, 0, 1), .20))
    for s, side in (('l', 1), ('r', -1)):
        p.spin(f'clavicle_{s}', Quaternion((0, 1, 0), -side * .22))
        hand(p, s, (-.03 + side * .055 + j, 1.29 + .02 * side + j, .28), (-side * .35, 1, .15), (-side * 1, 0, -.2), 1.25, (side * .8, -1, .1))
    return p


def trudging(t):
    """Against the wind: bent forward, the head down and turned a little away, one arm before his face, short heavy steps that sink in."""
    p = Pose()
    c = lambda at: math.cos(TAU * (t - at))
    hips = V(.030 * c(.30), .915 - .020 * math.cos(2 * TAU * (t - .06)), .010 * math.cos(2 * TAU * (t - .2)))
    trunk(p, hips, .46 + .03 * math.cos(2 * TAU * (t - .1)), .10 * c(-.02), .34)
    p.spin('pelvis', Quaternion((0, 1, 0), .05 * c(.30))); p.spin('spine_01', Quaternion((0, 1, 0), -.05 * c(.30)))
    p.spin(HEAD, Quaternion((0, 0, 1), -.18))
    for s, side, own in (('l', 1, t % 1), ('r', -1, (t + .5) % 1)):
        ground_ = .62
        if own < ground_: z, up, heel = .26 - TRUDGE * CYCLE * own, 0, .75 * ease(.62, 1, own / ground_) ** 1.4
        else:
            k = (own - ground_) / (1 - ground_); a, b = .26 - TRUDGE * CYCLE * ground_, .26
            z, up, heel = a + (b - a) * ease(0, 1, k), .13 * math.sin(math.pi * k) ** .8, .75 * (1 - ease(0, .6, k)) - .12 * ease(.5, .9, k)
        foothold(p, s, V(side * .125, head[f'ball_{s}'].z + up, z + .02), -heel, .4)
    p.spin('clavicle_l', Quaternion((0, 1, 0), -.25)); p.spin('clavicle_r', Quaternion((0, 1, 0), .12))
    face = p.at(HEAD) + V(.10, .10, .24)
    handhold(p, 'l', face, V(-1, .30, -.05), V(0, .25, -1), .35, V(1, -.35, .25))
    swing = c(.5)
    hand(p, 'r', (-.36, .82, .10 + .12 * swing), (-.05, -1, .25), (1, 0, .1), .9, (-.5, -.1, -1))
    return p


CYCLE = 1.36

# ---- Clips

arm1, clips1, made1 = source(UAL1)
arm2, clips2, made2 = source(UAL2)
UE2 = {n: next(b.name for b in arm2.data.bones if b.name.lower() == n.lower()) for n in UE1}
fps = scene.render.fps
clips = {}


def take(name, arm, action, floor=True, first=False, speed=None, out_=.13, seconds=None):
    poses = retarget(arm, action, UE1 if arm is arm1 else UE2)
    if floor: ground(poses)
    long = action.frame_range[1] / fps
    if first: poses = strike_first(poses)
    if speed: long *= stance_speed(poses, long) / speed
    clips[name] = (bulk(poses, out_), seconds or long)


take('idle', arm1, clips1['Idle_Loop'])
take('walk', arm1, clips1['Walk_Loop'], first=True, speed=WALK)
take('run', arm1, clips1['Jog_Fwd_Loop'], first=True, seconds=.76, out_=.10)
n = round(CYCLE * RATE)
clips['trudge'] = (strike_first([trudging(k / n) for k in range(n + 1)]), CYCLE)
for k in ('walk', 'run', 'trudge'): print(f'CLIP {k}: one cycle in {clips[k][1]:.2f} s')
take('talk', arm1, clips1['Idle_Talking_Loop'])
take('fold', arm2, clips2['Idle_FoldArms_Loop'], out_=.02)
take('no', arm2, clips2['Idle_No_Loop'])
take('sit', arm1, clips1['Sitting_Idle_Loop'], floor=False)
take('kneel', arm1, clips1['Fixing_Kneeling'], out_=.05)
take('aimp', arm1, clips1['Pistol_Aim_Neutral'], out_=0)
take('shootp', arm1, clips1['Pistol_Shoot'], out_=0)
take('loadp', arm1, clips1['Pistol_Reload'], out_=.03)
take('dies', arm1, clips1['Death01'], out_=.08)
take('flinch', arm1, clips1['Hit_Chest'])
take('rise', arm2, clips2['LayToIdle'])
take('take', arm1, clips1['PickUp_Table'])
take('crouch', arm1, clips1['Crouch_Idle_Loop'])
for name, f, seconds in (('row', rowing, 2.0), ('overboard', hanging, 2.2), ('haul', hauling, 1.7), ('drill', drilling, 2.0), ('saw', sawing, .95), ('cut', cutting, 1.5), ('pass', passing, 3.0), ('hold', holding, 3.2), ('torch', torch, 3.2),
                         ('point', pointing, 2.6), ('warm', warming, 1.9), ('hug', hugging, 3.6), ('cover', cowering, 2.2), ('brace', bracing, 2.6), ('shout', shouting, 2.0), ('crawl', crawling, 1.5), ('grabbed', dragged, .9), ('hurt', fallen, 2.8),
                         ('lie', flat, 4.2), ('photograph', camera, 2.5), ('write', writing, 4.0), ('drink', lambda u: tothemouth(u, False), 5.0), ('smoke', lambda u: tothemouth(u, True), 6.0), ('pray', praying, 3.4), ('wave', waving, 1.0), ('pant', panting, 1.4), ('dread', dreading, 2.4)):
    clips[name] = loop(f, seconds)
clips['lift'] = loop(lifting, 2.4)
clips['dead'] = ([flat(0, True)] * 2, .5)
clips['aim'] = loop(lambda u: rifle(.04 * wave(u)), 2.4)
clips['ready'] = loop(lambda u: rifle(0, .12 + .02 * wave(u)), 2.8)
clips['shoot'] = loop(lambda u: rifle(math.exp(-((u - .10) / .07) ** 2) + .25 * math.exp(-((u - .32) / .16) ** 2) if u > 0 else 0), .5)
clips['load'] = loop(lambda u: rifle(0, 1 - .45 * (ease(0, .25, u) - ease(.8, 1, u)), (u * 2) % 1 if u < 1 else 0), 1.5)
for o in made1 + made2: bpy.data.objects.remove(o)

rig.animation_data_create()
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
bpy.context.scene.render.fps = 60
for b in rig.pose.bones: b.rotation_mode = 'QUATERNION'
local_rest = {n: (rest[parent[n]].inverted() @ rest[n]) if parent[n] else rest[n].copy() for n in order}
for name, (poses, seconds) in clips.items():
    action = bpy.data.actions.new(name)
    rig.animation_data.action = action
    if action.slots: rig.animation_data.action_slot = action.slots[0]
    slot = action.slots.new('OBJECT', 'Man') if not action.slots else action.slots[0]
    rig.animation_data.action_slot = slot
    times = [k / (len(poses) - 1) * seconds * 60 for k in range(len(poses))]
    bag = action.layers.new('l').strips.new(type='KEYFRAME').channelbag(slot, ensure=True)
    def track(path, rows):
        for i in range(len(rows[0])):
            c = bag.fcurves.new(path, index=i)
            c.keyframe_points.add(len(rows))
            c.keyframe_points.foreach_set('co', [x for t, r in zip(times, rows) for x in (t, r[i])])
            c.keyframe_points.foreach_set('interpolation', [1] * len(rows))
            c.update()
    hips, last = [], {}
    rows = {n: [] for n in order[1:]}
    for p in poses:
        for n in order[1:]:
            q = local_rest[n].to_quaternion().inverted() @ (p.q[parent[n]].inverted() @ p.q[n])
            if n in last and last[n].dot(q) < 0: q.negate()
            last[n] = q; rows[n].append(tuple(q))
        here = turn[parent['pelvis']].inverted() @ (p.hips - head[parent['pelvis']])
        hips.append(tuple(local_rest['pelvis'].to_quaternion().inverted() @ (here - local_rest['pelvis'].translation)))
    for n, r in rows.items(): track(f'pose.bones["{n}"].rotation_quaternion', r)
    track('pose.bones["pelvis"].location', hips)
    line = rig.animation_data.nla_tracks.new(); line.name = name
    rig.animation_data.action = None
    strip = line.strips.new(name, 0, action)
    if hasattr(strip, 'action_slot'): strip.action_slot = slot
    line.mute = True
for b in rig.pose.bones:
    b.rotation_quaternion = (1, 0, 0, 0)
    b.location = (0, 0, 0)


def write(path, chosen, clips_):
    bpy.ops.object.select_all(action='DESELECT')
    for o in [rig] + chosen: o.select_set(True)
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_animations=clips_, export_animation_mode='NLA_TRACKS', export_vertex_color='ACTIVE', export_active_vertex_color_when_no_material=True, export_materials='EXPORT',
        export_image_format='NONE', export_tangents=False, export_morph=False, export_all_influences=False, export_force_sampling=False, export_optimize_animation_size=True, export_yup=True, export_apply=False)
    for o in chosen: print('PART', path.split('/')[-1], o.name, len(o.data.vertices), sum(len(p.vertices) - 2 for p in o.data.polygons))


def fewer(ratio):
    for o in parts:
        activate(o)
        own = ratio(o)
        if own >= 1: continue
        m = o.modifiers.new('d', 'DECIMATE'); m.ratio = own; m.use_collapse_triangulate = True
        bpy.ops.object.modifier_move_to_index(modifier=m.name, index=0); bpy.ops.object.modifier_apply(modifier=m.name)


def size(o): return sum(len(p.vertices) - 2 for p in o.data.polygons)


NEAR = {'clothes': 46000, 'mittens': 9000, 'hood_up': 7000}
MID = {'clothes': 11000, 'mittens': 1800, 'hood_up': 1800, 'hood_down': 1000, 'cap': 1300, 'helmet': 1300, 'wool': 500, 'goggles_on': 500, 'goggles_up': 500, 'goggles_cap': 500, 'goggles_helmet': 500, 'hands': 1200, 'gloves': 1200}
FAR = {'clothes': 2600, 'mittens': 500, 'hood_up': 520, 'hood_down': 260, 'cap': 260, 'helmet': 260, 'wool': 100, 'goggles_on': 100, 'goggles_up': 100, 'goggles_cap': 100, 'goggles_helmet': 100, 'hands': 300, 'gloves': 300}
fewer(lambda o: NEAR.get(o.name, 1e9) / size(o)); write(OUT + '/man.glb', parts, True)
fewer(lambda o: MID[o.name] / size(o)); write(OUT + '/man_mid.glb', parts, False)
fewer(lambda o: FAR[o.name] / size(o)); write(OUT + '/man_far.glb', parts, False)
