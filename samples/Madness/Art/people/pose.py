"""Poses of the men as plain rotations in the world, feet and hands that find their place by two-bone IK, retargeting, and clips out of poses.

Import it when the file with the rig 'Man' is open. Targets are given with Y up, +Z ahead and his left at +X, in metres.
"""
import bpy, math
from mathutils import Matrix, Quaternion, Vector

rig = bpy.data.objects['Man']
RATE = 30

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
    """Fingers point along, the palm looks at face, and the fingers curl toward it. The curl is one number, or one for each finger from the index on."""
    hand = f'hand_{s}'
    delta = frame(along, face) @ frame(aim(hand), palm(s)).inverted()
    p.q[hand] = delta @ turn[hand]
    along = along.normalized(); flat = (face - along * face.dot(along)).normalized(); side = along.cross(flat)
    for k, f in enumerate(('index', 'middle', 'ring', 'pinky')):
        # A finger that bends comes together with its neighbours, and a stretched one stays apart.
        c = curl[k] if isinstance(curl, (tuple, list)) else curl; way = delta @ (head[f'{f}_02_{s}'] - head[f'{f}_01_{s}']); apart = math.atan2(way.dot(side), way.dot(along)); close = Quaternion().slerp((along * math.cos(apart) + side * math.sin(apart)).rotation_difference(along), min(1, c * .85))
        bent = 0
        for i in (1, 2, 3):
            bent += (curl[k] if isinstance(curl, (tuple, list)) else curl) * (.75, 1.1, .8)[i - 1]
            axis = along.normalized().cross(face.normalized())
            p.q[f'{f}_0{i}_{s}'] = Quaternion(axis, bent) @ close @ delta @ turn[f'{f}_0{i}_{s}']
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


def handhold(p, s, knuckle, along, face, curl, bend, thumb=.35):
    hand = f'hand_{s}'
    delta = frame(along, face) @ frame(aim(hand), palm(s)).inverted()
    wrist = knuckle - delta @ (head[f'middle_01_{s}'] - head[hand])
    clav = f'clavicle_{s}'
    side = 1 if s == 'l' else -1
    lift = smooth((wrist.z - p.at(f'upperarm_{s}').z + .1) / .5) * .45
    p.spin(clav, Quaternion((0, 1, 0), -side * lift))
    limb(p, f'upperarm_{s}', f'lowerarm_{s}', hand, wrist, bend)
    grip(p, s, along, face, curl, thumb)



def stand(hips=(0, .975, 0), lean=0, twist=0, nod=0, left=(.17, .13), right=(-.17, .13), up=(0, 0), splay=.45, heel=(0, 0)):
    """A trunk on two feet. Feet are given by where their balls stand, to the side and ahead."""
    p = Pose()
    trunk(p, V(*hips), lean, twist, nod)
    for s, (x, z), h, k in (('l', left, up[0], heel[0]), ('r', right, up[1], heel[1])): foothold(p, s, V(x, head[f'ball_{s}'].z + h, z), -k, splay)
    return p


def hand(p, s, at, along, face, curl=1.1, bend=None, thumb=.35):
    side = 1 if s == 'l' else -1
    handhold(p, s, V(*at), V(*along), V(*face), curl, V(*(bend or (side * .8, -.8, -.35))), thumb)


def nib(p, f, s):
    """The end of a finger."""
    a, b = f'{f}_02_{s}', f'{f}_03_{s}'
    return p.at(b) + p.q[b] @ (turn[b].inverted() @ ((head[b] - head[a]).normalized() * (.024 if f != 'thumb' else .026)))


def pinch(p, s, amount=1.0, apart=.013):
    """Thumb and index come together on whatever is between them, and the middle finger supports it from below."""
    was = {n: p.q[n].copy() for n in order if n.startswith(('thumb', 'index', 'middle'))}
    for _ in range(24):
        a, b = nib(p, 'index', s), nib(p, 'thumb', s); way = b - a; goal = a + way.normalized() * apart
        for i, stiff in ((3, .25), (2, .35), (1, .55)):
            n = f'thumb_0{i}_{s}'
            if not n.endswith(s): continue
            o = p.at(n); q = (nib(p, 'thumb', s) - o).rotation_difference(goal - o); p.spin(n, Quaternion().slerp(q, stiff))
        a, b = nib(p, 'index', s), nib(p, 'thumb', s); goal = b + (a - b).normalized() * apart
        for f in ('index',):
            for i, stiff in ((2, .10), (1, .10)): n = f'{f}_0{i}_{s}'; o = p.at(n); p.spin(n, Quaternion().slerp((nib(p, f, s) - o).rotation_difference(goal - o), stiff))
        a = nib(p, 'index', s); m = nib(p, 'middle', s); goal = a + (m - a).normalized() * .017; o = p.at(f'middle_01_{s}'); p.spin(f'middle_01_{s}', Quaternion().slerp((m - o).rotation_difference(goal - o), .15))
    if amount < 1:
        for n, q in was.items():
            if n.endswith(s): p.q[n] = q.slerp(p.q[n], amount)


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


def record(clips):
    """Turn {name: (poses, seconds)} into tracks that the exporter writes as clips, and leave the rig at rest."""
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
