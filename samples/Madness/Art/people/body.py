"""The body below the clothes, from numbers alone: where the joints are, how thick a man is, and hands with every finger.

A body is a field: a number for each place that says how far the skin is. Tubes with oval cuts, balls and flats melt into one skin, and a net of even
quads is laid over it. The head comes from form.py. Metres, Z up, and he faces -Y.

  blender -b --python body.py -- WORK

Writes WORK/body.blend with his skeleton "Man" and what the clothes are made on: "under" is all of him, "tights" a coarse skin that follows him to the wrists
and ankles, "hands" what gloves are knitted around, and "arms" the bare arms for close looks, with places on their picture.
"""
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
import bpy, bmesh, openvdb
from mathutils import Matrix, Vector
import form

mm = .001


def unit(v): v = np.asarray(v, float); return v / np.linalg.norm(v)


def ease(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


# ---- Joints of his left side. A man of 1.81 m who stands at ease, arms out a little and elbows bent.

SPINE = {'Root': (0, 0, 0), 'pelvis': (0, -.006, .976), 'spine_01': (0, .023, 1.066), 'spine_02': (0, .017, 1.139), 'spine_03': (0, .026, 1.206), 'neck_01': (0, -.015, 1.555), 'head': (0, -.046, 1.653)}
SHOULDER, ELBOW, WRIST = np.array([.196, -.018, 1.451]), np.array([.378, -.018, 1.243]), np.array([.511, -.208, 1.113])
HIP, KNEE, ANKLE, BALL, TOE = [np.array(p) for p in ((.108, .002, .968), (.152, -.027, .523), (.194, -.012, .078), (.197, -.148, .012), (.196, -.222, .014))]

# The hand has its own axes: across to the thumb, ahead to the fingers, and out of its back.
AHEAD = unit((.43, -.77, -.47)); ACROSS = unit(np.array((-.50, -.64, .58)) - AHEAD * np.dot(AHEAD, (-.50, -.64, .58))); BACK = np.cross(ACROSS, AHEAD); HAND = np.stack([ACROSS, AHEAD, BACK])


def in_hand(x, y, z): return WRIST + mm * np.array((x, y, z)) @ HAND


# Of each finger: its knuckle in millimetres from the wrist, how far it spreads, its three bones, and how thick it is.
FINGERS = {'index': ((28, 105, -3), 9, (46, 27, 25), 1.0), 'middle': ((3, 109, 0), -3, (50, 31, 26), 1.03), 'ring': ((-20, 102, -2), -13, (47, 29, 26), .97), 'pinky': ((-40, 92, -7), -22, (37, 21, 23), .85)}
CURL = 15, 24, 33
THUMB = (25, 30, -8), (50, 60, -28), (69, 88, -46), (78, 113, -62)


def chain(name):
    """Four places of a finger in millimetres of the hand, from the knuckle to the tip."""
    if name == 'thumb': return [np.array(p, float) for p in THUMB]
    at, wide, bones, _ = FINGERS[name]; out = [np.array(at, float)]
    for long_, bent in zip(bones, CURL): a, b = math.radians(wide), math.radians(bent); out.append(out[-1] + long_ * np.array([math.sin(a) * math.cos(b), math.cos(a) * math.cos(b), -math.sin(b)]))
    return out


def skeleton():
    """Every bone: its parent, both ends, and where its front looks."""
    s = {k: np.array(v, float) for k, v in SPINE.items()}; out = {}
    names = list(s); ends = [s['Root'] + (0, .026, 0)] + [s[n] for n in names[2:5]] + [(0, .048, 1.345), s['head'], (0, -.046, 1.811)]; out['Root'] = None, s['Root'], ends[0], (0, 0, 1)
    for i, n in enumerate(names[1:], 1): out[n] = names[i - 1], s[n], ends[i], (0, -1, 0)
    inside = lambda v: np.asarray(v, float) @ HAND
    for n, up, a, b, front in (('clavicle', 'spine_03', (.024, -.028, 1.478), SHOULDER, (0, -1, 0)), ('upperarm', 'clavicle', SHOULDER, ELBOW, (0, -1, 0)), ('lowerarm', 'upperarm', ELBOW, WRIST, (-.5, -.7, .5)), ('hand', 'lowerarm', WRIST, WRIST + .037 * inside((.10, .99, -.05)), inside((.58, -.10, -.81))),
                               ('thigh', 'pelvis', HIP, KNEE, (-.45, .88, -.11)), ('calf', 'thigh', KNEE, ANKLE, (0, 1, .04)), ('foot', 'calf', ANKLE, BALL, (0, .44, -.90)), ('ball', 'foot', BALL, TOE, (-.52, 0, -.85))): out[n + '_l'] = up + ('_l' if up not in s else ''), a, b, front
    for f in (*FINGERS, 'thumb'):
        q = [in_hand(*p) for p in chain(f)]
        for i in range(3): out[f'{f}_0{i + 1}_l'] = 'hand_l' if i == 0 else f'{f}_0{i}_l', q[i], q[i + 1], inside((-.15, -.35, -.92) if f != 'thumb' else (-.80, .24, -.55))
    for side, s_ in (('l', 1), ('r', -1)): c = form.EYE * (s_, 1, 1); out['eye_' + side] = 'head', c, c + (0, -.02, 0), (0, 0, 1)
    for n in [n for n in out if n.endswith('_l') and n != 'eye_l']: up, a, b, z = out[n]; flip = np.array((-1, 1, 1)); out[n[:-1] + 'r'] = up[:-1] + 'r' if up.endswith('_l') else up, a * flip, b * flip, np.asarray(z) * flip
    return out


# ---- Fields. Below zero is inside.

def melt(a, b, k): h = np.clip(1 - np.abs(a - b) / k, 0, None); return np.minimum(a, b) - h * h * k / 4


def cut(a, b, k): return -melt(-a, -b, k)


def rows(table, t):
    T = np.asarray(table, float); return [np.interp(t, T[:, 0], T[:, i]) for i in range(1, T.shape[1])]


def smooth_rows(table, n=60):
    """The table as a soft curve instead of straight pieces."""
    T = np.asarray(table, float); t = np.linspace(T[0, 0], T[-1, 0], n); d = np.gradient(T, T[:, 0], axis=0); i = np.clip(np.searchsorted(T[:, 0], t) - 1, 0, len(T) - 2); h = (T[i + 1, 0] - T[i, 0]); u = ((t - T[i, 0]) / h)[:, None]; h = h[:, None]
    return np.concatenate([t[:, None], ((1 + 2 * u) * (1 - u) ** 2 * T[i] + u * (1 - u) ** 2 * h * d[i] + u * u * (3 - 2 * u) * T[i + 1] + u * u * (u - 1) * h * d[i + 1])[:, 1:]], 1)


def oval(x, y, a, b, n=2.0):
    """How far a place is from an oval, or from one with corners when n is above two."""
    x, y = np.abs(x) / a, np.abs(y) / b; r = (x ** n + y ** n + 1e-12) ** (1 / n); g = np.sqrt((x / a) ** 2 + (y / b) ** 2 + 1e-12) / np.sqrt(x * x + y * y + 1e-12); return (r - 1) / g


def shut(f, end):
    """A tube that ends: end is how far a place lies past its last cut."""
    return np.where((end > 0) & (f > 0), np.hypot(np.maximum(f, 0), np.maximum(end, 0)), np.maximum(f, end))


def limb(p, path, sides, table, blunt=1.0):
    """One skin along a line of bones. The table counts bones from 0, and says how far the skin is to either side, behind, before, and how square it is there.
    sides says for each bone which way its side is; behind is that side turned by a quarter, against the way."""
    path = np.asarray(path, float); n = len(path) - 1; sides = [np.asarray(sides, float)] * n if np.ndim(sides[0]) == 0 else sides; T = smooth_rows(table, 40 * n); best = out = None
    for i in range(n):
        d = path[i + 1] - path[i]; long_ = np.linalg.norm(d); w = d / long_; q = p - path[i]; t = np.clip(q @ w / long_, 0, 1); q = q - t[..., None] * d; far = np.linalg.norm(q, axis=-1); flat = lambda s: unit(s - w * (s @ w))
        # Towards the next bone the side turns to where that one has it.
        was, now, then = [flat(np.asarray(sides[j], float)) for j in (max(0, i - 1), i, min(n - 1, i + 1))]; m = ease(.5, 0, t)[..., None] * .5; e = ease(.5, 1, t)[..., None] * .5; u = now * (1 - m - e) + was * m + then * e; u /= np.linalg.norm(u, axis=-1)[..., None]
        a, b, f, k = rows(T, i + t); x = (q * u).sum(-1); y = (q * np.cross(u, w)).sum(-1); b = np.where(y > 0, b, f); c = far + 1e-9; end = (a + np.minimum(b, f)) * .5 * blunt
        one = far - ((np.abs(x) / c / a) ** k + (np.abs(y) / c / b) ** k + (np.abs(q @ w) / c / end) ** k + 1e-12) ** (-1 / k)
        if best is None: best, out = far, one
        else: near = ease(-1, 1, (best - far) / (.02 * long_)); out = out + (one - out) * near; best = np.minimum(best, far)
    return out


def ball(p, c, r, turn=None):
    q = p - np.asarray(c, float); q = q if turn is None else q @ np.asarray(turn).T; r = np.asarray(r, float); k = np.sqrt(((q / r) ** 2).sum(-1) + 1e-12); return k * (k - 1) / np.sqrt(((q / r ** 2) ** 2).sum(-1) + 1e-12)


def rod(p, a, b, ra, rb):
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; t = np.clip((p - a) @ d / (d @ d), 0, 1); return np.linalg.norm(p - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)


# Height, half his width, how far he goes ahead and behind, and how square he is.
TORSO = [(.850, .090, .060, .070, 2.0), (.900, .158, .096, .100, 2.2), (.950, .175, .108, .112, 2.3), (1.000, .172, .111, .110, 2.3), (1.050, .163, .112, .101, 2.3), (1.100, .157, .113, .097, 2.3), (1.150, .157, .115, .099, 2.3), (1.200, .161, .118, .107, 2.35),
         (1.250, .167, .122, .118, 2.4), (1.300, .174, .125, .127, 2.45), (1.350, .178, .125, .132, 2.5), (1.400, .172, .116, .130, 2.45), (1.440, .152, .101, .118, 2.3), (1.475, .116, .089, .097, 2.15), (1.505, .084, .086, .072, 2.05), (1.535, .068, .087, .044, 2.0), (1.600, .060, .086, .026, 2.0)]
# Hip to thigh, knee and ankle, then shoulder to elbow, wrist and the root of the hand.
LEG = [(0, .060, .062, .060, 2), (.12, .066, .080, .080, 2), (.30, .074, .084, .086, 2.1), (.60, .067, .070, .076, 2.1), (.88, .058, .058, .063, 2), (1, .056, .054, .064, 2.1), (1.10, .053, .056, .058, 2), (1.30, .057, .076, .050, 2), (1.50, .050, .066, .045, 2), (1.75, .037, .045, .038, 2), (1.92, .034, .043, .037, 2), (2, .036, .048, .040, 2)]
ARM = [(0, .054, .060, .058, 2), (.30, .053, .059, .060, 2), (.60, .049, .053, .053, 2), (.86, .042, .043, .040, 2), (1, .043, .042, .037, 2.1), (1.14, .046, .040, .043, 2), (1.30, .0455, .037, .043, 2), (1.48, .0400, .032, .038, 2), (1.66, .0335, .0265, .0300, 2.1), (1.82, .0295, .0220, .0235, 2.2), (1.93, .0285, .0205, .0205, 2.2), (2, .0290, .0205, .0195, 2.2), (3, .0300, .0190, .0190, 2.2)]
SOLE = [(0, .020, .040), (.07, .031, .066), (.18, .034, .086), (.32, .035, .080), (.48, .040, .062), (.68, .049, .045), (.84, .046, .032), (.94, .034, .026), (1, .018, .018)]


def trunk(p):
    """Belly, chest, shoulders and seat. Only his left side is asked for."""
    x, y, z = p[..., 0], p[..., 1], p[..., 2]; a, ahead, behind, n = rows(smooth_rows(TORSO, 90), np.clip(z, .85, 1.6)); f = shut(oval(x, y, a, np.where(y < 0, ahead, behind), n), np.maximum(.85 - z, z - 1.6))
    f = melt(f, rod(p, (0, .012, 1.512), (.172, -.004, 1.450), .048, .038), .05)                       # from the neck to the shoulder
    f = melt(f, ball(p, (.205, -.012, 1.422), (.056, .062, .072)), .06)                                 # shoulder
    f = melt(f, ball(p, (.084, -.080, 1.352), (.094, .042, .058)), .05); f = melt(f, ball(p, (.100, .082, 1.37), (.080, .046, .10)), .07)   # breast and shoulder blade
    return melt(f, ball(p, (.068, .054, .935), (.086, .072, .084)), .07)


def leg(p):
    f = limb(p, (HIP, KNEE, ANKLE), (1, 0, 0), LEG)
    heel, toe = ANKLE[1] + .056, TOE[1] - .003; t = (heel - p[..., 1]) / (heel - toe); w, high = rows(smooth_rows(SOLE), np.clip(t, 0, 1)); middle = ANKLE[0] + .010 * np.sin(np.clip(t, 0, 1) * 2.6)
    foot = shut(oval(p[..., 0] - middle, p[..., 2] - high * .46, w, high * .54, 2.4), np.maximum(-t, t - 1) * (heel - toe)); foot = cut(foot, .002 - p[..., 2], .008); return melt(f, foot, .03)


def arm(p):
    """From the shoulder into the root of the hand."""
    hinge = np.cross(WRIST - ELBOW, ELBOW - SHOULDER); f = limb(p, (SHOULDER, ELBOW, WRIST, in_hand(0, 24, 0)), (hinge, ACROSS, ACROSS), ARM)
    return melt(f, ball(p, ELBOW + unit(ELBOW * 2 - SHOULDER - WRIST) * .022, (.020, .020, .022)), .020)


# In millimetres: the width of a finger to either side, how thick it is behind and before its bones, and how square. It starts at the root of the hand.
LONG = [(0, 14, 13.5, 14, 2), (.5, 13.2, 11.2, 13.5, 2), (.85, 11.4, 10.6, 12.6, 2), (1, 10.8, 10.9, 12.2, 2), (1.25, 9.9, 9.4, 11.6, 2), (1.55, 9.3, 8.7, 10.2, 2.1), (1.85, 9.7, 9.4, 9.4, 2.1), (2, 9.9, 9.7, 8.9, 2.1), (2.2, 9.3, 8.7, 9.0, 2.1), (2.5, 8.8, 8.0, 8.9, 2.1), (2.85, 8.9, 7.9, 8.3, 2.1), (3, 8.9, 7.7, 8.1, 2.1), (3.3, 8.8, 6.8, 8.5, 2.2), (3.65, 8.6, 5.8, 8.4, 2.3), (4, 7.8, 5.0, 7.7, 2.1)]
THICK = [(0, 13, 11, 12, 2), (.5, 12, 10.6, 13, 2), (.85, 11.6, 11, 11.6, 2), (1, 11.7, 11.2, 10.8, 2.1), (1.5, 10.2, 9.3, 10.4, 2.1), (1.85, 10.8, 9.6, 9.2, 2.1), (2, 11, 9.4, 8.9, 2.1), (2.35, 11.3, 7.8, 9.6, 2.2), (2.65, 11.0, 6.6, 9.8, 2.3), (3, 9.8, 5.6, 8.8, 2.1)]


def finger(q, name):
    """One finger in millimetres of the hand, with its bone in the palm."""
    c = chain(name); thumb = name == 'thumb'; size = 1.0 if thumb else FINGERS[name][3]; back = unit((.62, -.10, .72)) if thumb else np.array((0, 0, 1.)); c[-1] = c[-1] - unit(c[-1] - c[-2]) * 6.4 * size
    path = c if thumb else [np.array((c[0][0] * .50, 12, 0))] + c; k = np.array((1, size, size, size, 1)); table = [tuple(np.array(r) * (k if r[0] > .5 or thumb else 1)) for r in (THICK if thumb else LONG)]
    f = limb(q, path, [np.cross(b - a, back) for a, b in zip(path, path[1:])], table)
    if not thumb: f = melt(f, ball(q, c[0] + (0, -2, 5.0), (7.0 * size, 9 * size, 7.2 * size)), 6)        # the knuckle
    return f


def hand(p):
    """All fingers melt into the palm, and further out each is for itself."""
    q = (p - WRIST) @ HAND.T / mm; close = 2.5 + 9 * ease(132, 106, q[..., 1] + np.abs(q[..., 0] - 4) * .22); f = None
    for name in FINGERS: one = finger(q, name); f = one if f is None else melt(f, one, close)
    for at, *_ in FINGERS.values(): f = melt(f, ball(q, np.array(at) + (0, 4, -8), (9.6, 12, 6.0)), 7)     # pads before the fingers
    t = [np.array(v, float) for v in THUMB]; w = unit(t[1] - t[0]); out = unit(np.array((.62, -.10, .72)) - w * (np.array((.62, -.10, .72)) @ w))
    f = melt(f, ball(q, (-29, 48, -9), (13.0, 38, 12.5)), 14)
    # Skin spans between the fingers, and from thumb to index.
    names = list(FINGERS)
    for a, b in zip(names, names[1:]): p0, p1 = [np.array(FINGERS[n][0]) + (0, 3, -1.5) for n in (a, b)]; f = melt(f, rod(q, p0, p1, 8.6, 8.6), 6); p0, p1 = [(lambda c: c[0] + (c[1] - c[0]) * .36)(chain(n)) for n in (a, b)]; f = melt(f, rod(q, p0 + (0, -3, -1.5), p1 + (0, -3, -1.5), 5.2, 5.2), 6)
    thumb = melt(finger(q, 'thumb'), ball(q, (t[0] + t[1]) / 2 + (-8, 1, -3), (15.5, 34, 14), np.stack([np.cross(w, out), w, out])), 12)
    f = melt(f, rod(q, (27, 72, -7), t[1] * .55 + t[0] * .45 + (0, 5, 0), 7, 8), 16); return melt(f, thumb, 12) * mm


def left(p, hands=True):
    """The whole of him on his left, or without his hand."""
    f = melt(melt(trunk(p), arm(p), .045), leg(p), .045); return melt(f, hand(p), .012) if hands else f


# ---- A net over a field

def whole(field): return lambda p: field(np.abs(p) * (1, 0, 0) + p * (0, 1, 1))


def onto(points, field, step):
    """Move points onto the skin, along the way out of it."""
    g = np.stack([(field(points + step * np.eye(3)[k]) - field(points - step * np.eye(3)[k])) / (2 * step) for k in range(3)], -1); return points - (field(points) / np.maximum((g * g).sum(-1), .25))[:, None] * g


def net(field, low, high, cell, out=0.0, mirrored=False):
    """Points and quads where the field is out. With mirrored, his right side is his left one again."""
    field = whole(field) if mirrored else field; low, high = np.asarray(low, float), np.asarray(high, float); n = np.ceil((high - low) / cell).astype(int) + 1; axes = [low[i] + cell * np.arange(n[i]) for i in range(3)]; values = np.empty(n, np.float32)
    for i in range(0, n[0], 24): g = np.stack(np.meshgrid(axes[0][i:i + 24], axes[1], axes[2], indexing='ij'), -1); values[i:i + 24] = field(g)
    grid = openvdb.FloatGrid(9.0); grid.copyFromArray(np.clip(values - out, -4 * cell, 4 * cell)); points, quads = grid.convertToQuads(0.0); points = low + points * cell
    ends = np.concatenate([quads[:, [k, (k + 1) % 4]] for k in range(4)]); many = np.bincount(ends.ravel(), minlength=len(points))[:, None]
    for turn in range(5):
        # Points move to the middle of their neighbours, so that none sit on each other, and then back.
        if turn < 4: total = np.zeros_like(points); np.add.at(total, ends[:, 0], points[ends[:, 1]]); np.add.at(total, ends[:, 1], points[ends[:, 0]]); points = (points + total / many) / 2
        points = onto(points, lambda p: field(p) - out, cell * .15)
    return points, quads


def mesh(name, points, faces):
    m = bpy.data.meshes.new(name); m.from_pydata([tuple(map(float, p)) for p in points], [], [tuple(map(int, f)) for f in faces]); o = bpy.data.objects.new(name, m); bpy.context.scene.collection.objects.link(o)
    m.polygons.foreach_set('use_smooth', [True] * len(m.polygons)); m.update(); return o


def rig():
    """The skeleton as Blender knows it."""
    data = bpy.data.armatures.new('Man'); o = bpy.data.objects.new('Man', data); bpy.context.scene.collection.objects.link(o); bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode='EDIT')
    todo = skeleton()
    for n, (up, a, b, front) in todo.items(): e = data.edit_bones.new(n); e.head, e.tail = Vector(a), Vector(b); e.align_roll(Vector(front))
    for n, (up, *_) in todo.items():
        if up: data.edit_bones[n].parent = data.edit_bones[up]
    bpy.ops.object.mode_set(mode='OBJECT'); return o


# ---- Meshes, with what each bone moves

def alone(o): bpy.ops.object.select_all(action='DESELECT'); bpy.context.view_layer.objects.active = o; o.select_set(True)


def flow(o, faces, field):
    """New quads that run along the forms of the field. It takes edges below a tenth of a millimetre for mistakes, so he is a giant meanwhile."""
    alone(o); o.data.transform(Matrix.Scale(40, 4)); bpy.ops.object.quadriflow_remesh(mode='FACES', target_faces=faces, use_mesh_symmetry=False, use_preserve_boundary=True, seed=1); o.data.transform(Matrix.Scale(1 / 40, 4))
    at = np.array([v.co for v in o.data.vertices], float); o.data.vertices.foreach_set('co', onto(onto(at, field, .0003), field, .0003).astype(np.float32).ravel()); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); o.data.update(); return o


def both(o):
    """His right side is his left one in a mirror."""
    points = np.array([v.co for v in o.data.vertices]); faces = [tuple(p.vertices) for p in o.data.polygons]; n = len(points); name = o.name; bpy.data.objects.remove(o)
    return mesh(name, np.concatenate([points, points * (-1, 1, 1)]), faces + [tuple(n + i for i in f[::-1]) for f in faces])


def warm(o, man, only=lambda n: True):
    """Bones warm the skin around them, and skin follows the bones that warm it."""
    was = {b.name: b.use_deform for b in man.data.bones}
    for b in man.data.bones: b.use_deform = b.name != 'Root' and not b.name.startswith('eye') and only(b.name)
    alone(o); man.select_set(True); bpy.context.view_layer.objects.active = man; bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    for b in man.data.bones: b.use_deform = was[b.name]
    o.parent = None; o.modifiers.clear(); bare = sum(not v.groups for v in o.data.vertices); print('WARM', o.name, len(o.data.vertices), 'points without a bone:', bare); return o


def skull():
    """The middle one of all heads, with ears, and with the eyes shut by their balls."""
    man = form.Man(); V, F, _, _, _ = form.build(man, .5); parts = [(np.array(V), [list(dict.fromkeys(f)) for f in F])]
    for s in (1, -1): v, f, _ = form.ear(man, 30, 10); parts.append((v * (s, 1, 1), f)); g = np.array([(math.sin(a) * math.cos(b), -math.cos(a), math.sin(a) * math.sin(b)) for a in np.linspace(.01, 3.13, 12) for b in np.linspace(0, math.tau, 24, endpoint=False)]); parts.append((g * form.BALL + form.EYE * (s, 1, 1), [(i * 24 + j, i * 24 + (j + 1) % 24, (i + 1) * 24 + (j + 1) % 24, (i + 1) * 24 + j) for i in range(11) for j in range(24)]))
    points, faces = [], []
    for v, f in parts: faces += [[len(points) + i for i in q] for q in f if len(q) > 2]; points += list(v)
    return points, faces


def spread(arms, rect=(0, 0, 1, .5625), gap=.006):
    """Cut each arm along both sides like the pattern of a glove, lay the halves flat, and put them side by side, head to tail."""
    alone(arms); me = arms.data; normal = np.array([v.normal for v in me.vertices]); links = np.array([e.vertices for e in me.edges]); s = np.sign(np.array([v.co.x for v in me.vertices])); g = (normal * (s[:, None] * (1, 0, 0) + (0, 1, 1)) @ BACK)
    for _ in range(6): total, count = g.copy(), np.ones(len(g)); np.add.at(total, links[:, 0], g[links[:, 1]]); np.add.at(total, links[:, 1], g[links[:, 0]]); np.add.at(count, links.ravel(), 1); g = total / count
    side = np.array([g[list(p.vertices)].mean() > 0 for p in me.polygons]); touch = {}
    for p in me.polygons:
        for k in p.edge_keys: touch.setdefault(k, []).append(p.index)
    beside = [[] for _ in side]
    for q in touch.values():
        if len(q) == 2: beside[q[0]].append(q[1]); beside[q[1]].append(q[0])
    def islands():
        seen, out = np.zeros(len(side), bool), []
        for i in range(len(side)):
            if seen[i]: continue
            stack, own = [i], []; seen[i] = True
            while stack:
                k = stack.pop(); own.append(k)
                for j in beside[k]:
                    if not seen[j] and side[j] == side[k]: seen[j] = True; stack.append(j)
            out.append(own)
        return out
    for own in islands():
        if len(own) < 400: side[own] = ~side[own]
    for e in me.edges: q = touch.get(e.key, []); e.use_seam = len(q) == 2 and bool(side[q[0]] != side[q[1]])
    parts = islands(); print('SPREAD', [len(p) for p in parts])
    if not me.uv_layers: me.uv_layers.new(name='UVMap')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0); bpy.ops.object.mode_set(mode='OBJECT')
    uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2).astype(float); vert = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', vert); co = np.array([v.co for v in me.vertices])
    along = (co * (s[:, None] * (1, 0, 0) + (0, 1, 1)) - WRIST) @ AHEAD; edge = np.full(200, 0.0); right = 0; low, high = along.min(), along.max(); at = lambda y: np.clip(((y - low) / (high - low) * 199), 0, 199).astype(int)
    for k, own in enumerate(sorted(parts, key=lambda p: (co[me.polygons[p[0]].vertices[0]][0] < 0, side[p[0]]))):
        loops = np.array([i for f in own for i in me.polygons[f].loop_indices]); q = uv[loops] - uv[loops].mean(0); a = along[vert[loops]]; w = np.linalg.lstsq(np.c_[q, np.ones(len(q))], a, rcond=None)[0][:2]; w /= np.linalg.norm(w); q = np.stack([q @ (w[1], -w[0]), q @ w], 1)
        area = lambda P, f: abs(sum(P[i - 1][0] * P[i][1] - P[i][0] * P[i - 1][1] for i in range(len(f)))) / 2; at_ = 0; flat_ = 0
        for f in own: n = len(me.polygons[f].vertices); flat_ += area(q[at_:at_ + n], range(n)); at_ += n
        q *= math.sqrt(sum(me.polygons[f].area for f in own) / flat_); q[:, 1] += np.median(a - q[:, 1])
        if k % 2: q = -q; q[:, 1] += low + high
        # As far to the left as the one before lets it.
        h = at(q[:, 1]); mine = np.full(200, 9.0); np.minimum.at(mine, h, q[:, 0]); mine = np.minimum.reduce([np.roll(mine, r) for r in range(-3, 4)]); q[:, 0] += (edge - mine).max() + gap if k else -q[:, 0].min(); ends = np.full(200, -9.0); np.maximum.at(ends, h, q[:, 0]); ends = np.maximum.reduce([np.roll(ends, r) for r in range(-3, 4)]); edge = np.maximum(edge if k == 0 else np.minimum(edge, ends), ends); uv[loops] = q
    x0, y0, w, h = rect; lowest, size = uv.min(0), np.ptp(uv, axis=0); scale = min((w - .012) / size[0], (h - .012) / size[1]); print('SPREAD metres', size, 'one metre is', scale); uv = (uv - lowest) * scale + (x0 + .006, 1 - y0 - h + .006); me.uv_layers[0].data.foreach_set('uv', uv.astype(np.float32).ravel())


if __name__ == '__main__':
    WORK, *_ = sys.argv[sys.argv.index('--') + 1:]
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    man = rig(); under = warm(mesh('under', *net(left, (-.68, -.42, -.01), (.68, .22, 1.605), .0075, mirrored=True)), man)
    loose = lambda p: left(p, False) - .004; tights = warm(flow(mesh('tights', *net(loose, (-.56, -.27, .02), (.56, .20, 1.585), .009, mirrored=True)), 3600, whole(loose)), man)

    def bare(name, start, cell, faces):
        """Both arms from a place before the wrist on, open there."""
        way = unit(WRIST - ELBOW); field = lambda p: np.maximum(melt(arm(p), hand(p), .012), start - (p - WRIST) @ way); o = flow(mesh(name, *net(field, WRIST + (-.155, -.235, -.175), WRIST + (.115, .195, .150), cell)), faces, field); m = bmesh.new(); m.from_mesh(o.data)
        bmesh.ops.delete(m, geom=[f for f in m.faces if (np.array(f.calc_center_median()) - WRIST) @ way < start + .002 and f.normal.dot(Vector(way)) < -.7], context='FACES'); m.to_mesh(o.data); m.free(); return warm(both(o), man, lambda n: n.startswith(('lowerarm', 'hand', 'thumb', *FINGERS)))

    spread(bare('arms', -.215, .0014, 7200)); bare('hands', -.058, .0014, 2600)
    head = mesh('skull', *skull()); m = bmesh.new(); m.from_mesh(head.data); bmesh.ops.holes_fill(m, edges=[e for e in m.edges if e.is_boundary and e.verts[0].co.z > 1.79], sides=0); m.to_mesh(head.data); m.free()
    g = head.vertex_groups.new(name='head'); g.add(range(len(head.data.vertices)), 1, 'REPLACE'); print('BODY', *[(o.name, len(o.data.vertices), len(o.data.polygons)) for o in bpy.data.objects if o.type == 'MESH'])
    bpy.ops.wm.save_as_mainfile(filepath=f'{WORK}/body.blend')
