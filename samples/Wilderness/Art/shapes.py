"""Reduce the scanned plants and stones from Poly Haven to what a forest can draw. Run in Blender 4.5:
  blender -b --factory-startup -P shapes.py -- SOURCES OUTPUT_FOLDER [PLANT...]

SOURCES holds one folder per model id with its 1k .blend file, as `forest.py fetch` leaves it. Every plant becomes one
.npz with the triangles of each of its materials at each detail level, Y up, in meters, standing on the origin.
"""
import bpy, sys
import numpy as np

SOURCE, OUT, *ONLY = sys.argv[sys.argv.index('--') + 1:]

# The last level of each only casts the shadows of distant trees.
# plant: model, object, then per level: share of the needle cards to keep, triangles for needles, branches, trunk and dead twigs
FIRS = {
    'fir-tall': ('fir_tree_01', 'fir_tree_01_a_LOD2', [(.6, 7600, 1300, 500, 700), (.24, 2300, 260, 140, 120), (.1, 700, 0, 60, 0), (.045, 250, 0, 30, 0)]),
    'fir-wide': ('fir_tree_01', 'fir_tree_01_b_LOD2', [(.75, 6000, 1000, 480, 800), (.3, 1900, 220, 130, 140), (.13, 600, 0, 60, 0), (.055, 220, 0, 30, 0)]),
    'fir-bare': ('fir_tree_01', 'fir_tree_01_c_LOD2', [(1, 3400, 1000, 480, 900), (.55, 1300, 260, 130, 260), (.3, 500, 60, 60, 60), (.14, 200, 20, 30, 0)]),
    'fir-young': ('fir_sapling_medium', 'fir_sapling_medium_a_LOD2', [(1, 3000, 500, 0, 500), (.45, 1000, 200, 0, 60), (.18, 380, 90, 0, 0), (.08, 150, 60, 0, 0)]),
}
# plant: model, object, triangles per level
SOLIDS = {
    'fern-large': ('fern_02', 'fern_02_b', [900, 260]),
    'log': ('dead_tree_trunk', None, [1800, 300]),
    'stump': ('tree_stump_01', None, [1400, 260]),
}
MOSSY = 'rock_moss_set_01'


def triangles(me, matrix):
    """Positions, normals, texture coordinates and triangles by material, with shared corners joined."""
    me.calc_loop_triangles()
    count = len(me.loop_triangles)
    loops, mats = np.empty(count * 3, int), np.empty(count, int)
    me.loop_triangles.foreach_get('loops', loops)
    me.loop_triangles.foreach_get('material_index', mats)
    where, pos = np.empty(len(me.loops), int), np.empty(len(me.vertices) * 3)
    me.loops.foreach_get('vertex_index', where)
    me.vertices.foreach_get('co', pos)
    nor = np.empty(len(me.loops) * 3)
    me.corner_normals.foreach_get('vector', nor)
    # The trees come out of geometry nodes, which leave their texture coordinates in a plain attribute.
    a = me.attributes['UVMap']
    wide = {'FLOAT2': 2, 'FLOAT_VECTOR': 3}[a.data_type]
    uv = np.empty(len(a.data) * wide)
    a.data.foreach_get('vector', uv)
    uv = uv.reshape(-1, wide)[:, :2]
    if a.domain == 'POINT': uv = uv[where]
    m = np.array(matrix)
    pos = pos.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
    nor = nor.reshape(-1, 3) @ np.linalg.inv(m[:3, :3])
    turn = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]])
    pos, nor, uv = pos @ turn.T, nor @ turn.T, uv * (1, -1) + (0, 1)
    nor /= np.linalg.norm(nor, axis=1, keepdims=True) + 1e-9
    loops = loops.reshape(-1, 3)
    for i, slot in enumerate(me.materials):
        t = loops[mats == i]
        if not len(t): continue
        yield slot.name.split('.')[0], *join(pos[where[t.ravel()]], nor[t.ravel()], uv[t.ravel()])


def join(p, n, uv):
    key = np.c_[np.round(p * 2000), np.round(n * 100), np.round(uv * 4096)].astype(np.int64)
    _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True)
    return p[first], n[first], uv[first], back.reshape(-1, 3)


def reduce(p, n, uv, t, want, name='part'):
    """Collapse edges until about `want` triangles are left. Texture seams stay closed."""
    if len(t) <= want: return p, n, uv, t
    key = np.round(p * 2000).astype(np.int64)
    _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True)
    back = back.reshape(-1)
    faces = back[t]
    good = (faces[:, 0] != faces[:, 1]) & (faces[:, 1] != faces[:, 2]) & (faces[:, 2] != faces[:, 0])
    me = bpy.data.meshes.new(name)
    me.from_pydata(p[first].tolist(), [], faces[good].tolist())
    layer = me.uv_layers.new(name='UVMap')
    layer.data.foreach_set('uv', uv[t[good]].reshape(-1))
    me.shade_smooth()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    mod = ob.modifiers.new('less', 'DECIMATE')
    mod.ratio = want / len(faces[good])
    bpy.context.view_layer.update()
    out = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    out.calc_loop_triangles()
    k = len(out.loop_triangles)
    loops = np.empty(k * 3, int); out.loop_triangles.foreach_get('loops', loops)
    where = np.empty(len(out.loops), int); out.loops.foreach_get('vertex_index', where)
    q = np.empty(len(out.vertices) * 3); out.vertices.foreach_get('co', q)
    m = np.empty(len(out.loops) * 3); out.corner_normals.foreach_get('vector', m)
    w = np.empty(len(out.loops) * 2); out.uv_layers[0].data.foreach_get('uv', w)
    result = join(q.reshape(-1, 3)[where[loops]], m.reshape(-1, 3)[loops], w.reshape(-1, 2)[loops])
    bpy.data.objects.remove(ob)
    return result


def tubes(p, n, uv, t, widest=.13):
    """Drop the few faces that collapsing has pulled right across between two branches."""
    e = p[t]
    longest = np.linalg.norm(e - np.roll(e, 1, 1), axis=2).max(1)
    width = np.linalg.norm(np.cross(e[:, 1] - e[:, 0], e[:, 2] - e[:, 0]), axis=1) / (longest + 1e-9)
    return tidy(p, n, uv, t[width < widest])


def islands(t):
    parent = np.arange(t.max() + 1)
    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    for a, b, c in t:
        ra = find(a)
        parent[find(b)] = ra
        parent[find(c)] = ra
    return np.unique([find(a) for a in t[:, 0]], return_inverse=True)[1]


def thin(p, n, uv, t, keep, rng):
    """Leave out whole twigs and enlarge the others around their inner end to cover the same area."""
    if keep >= 1: return p, n, uv, t
    where = np.unique(np.round(p * 2000).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    label = islands(where[t])
    chosen = rng.permutation(label.max() + 1)[:max(1, int((label.max() + 1) * keep))]
    grow = min(2.1, keep ** -.42) if keep < .1 else min(1.6, keep ** -.42)
    q, kept = p.copy(), []
    for l in chosen:
        tri = t[label == l]
        v = np.unique(tri)
        root = p[v[np.argmin(np.hypot(p[v, 0], p[v, 2]))]]
        q[v] = root + (p[v] - root) * grow
        kept.append(tri)
    return tidy(q, n, uv, np.concatenate(kept))


def slim(p, n, uv, t, want, rng):
    """Leave out the smallest branches, because a tube cannot have fewer than about ten triangles."""
    where = np.unique(np.round(p * 2000).astype(np.int64), axis=0, return_inverse=True)[1].reshape(-1)
    label = islands(where[t])
    size = np.array([np.linalg.norm(np.ptp(p[t[label == l]].reshape(-1, 3), axis=0)) for l in range(label.max() + 1)])
    keep = np.argsort(-size)[:max(1, want // 10)]
    return tidy(p, n, uv, t[np.isin(label, keep)])


def tidy(p, n, uv, t):
    used, back = np.unique(t, return_inverse=True)
    return p[used], n[used], uv[used], back.reshape(-1, 3)


def soften(p, n, keep=.35):
    """Needles are lit like the crown they are part of, so flat cards do not flash one by one."""
    axis = np.c_[p[:, 0], np.zeros(len(p)), p[:, 2]]
    out = axis / (np.linalg.norm(axis, axis=1, keepdims=True) + .15) * .8 + (0, .55, 0)
    n = np.where((n * out).sum(1, keepdims=True) < 0, -n, n) * keep + out * (1 - keep)
    return n / np.linalg.norm(n, axis=1, keepdims=True)


def openness(p, low, high, wide):
    """How much sky a needle sees: less near the trunk and low in the crown."""
    up = np.clip((p[:, 1] - low) / (high - low), 0, 1)
    out = np.clip(np.hypot(p[:, 0], p[:, 2]) / (wide * np.clip(1.15 - up, .12, 1)), 0, 1)
    return np.clip(.16 + .84 * (out ** 1.3 * .75 + up * .35), 0, 1)


def save(name, model, levels):
    data, line = {'model': model}, []
    for i, parts in enumerate(levels):
        for material, (p, n, uv, t, *rest) in parts.items():
            for key, value in zip(('p', 'n', 'uv', 't', 'open'), (p, n, uv, t, *rest)): data[f'{i}/{material}/{key}'] = value
        line.append(sum(len(q[3]) for q in parts.values()))
    np.savez_compressed(f'{OUT}/{name}.npz', **data)
    high = np.concatenate([q[0] for q in levels[0].values()])
    print('SHAPE', name, 'triangles', line, 'from', high.min(0).round(2), 'to', high.max(0).round(2), {k: len(v[3]) for k, v in levels[0].items()})


def merge(parts):
    base = np.cumsum([0] + [len(q[0]) for q in parts])
    return tuple(np.concatenate([q[k] for q in parts]) for k in range(3)) + (np.concatenate([q[3] + b for q, b in zip(parts, base)]),)


def stand(parts, sink=0.0):
    """Center an object over the origin with its lowest point a little below the ground."""
    p = np.concatenate([q[0] for q in parts.values()])
    lo, hi = p.min(0), p.max(0)
    shift = np.array([(lo[0] + hi[0]) / 2, lo[1] + (hi[1] - lo[1]) * sink, (lo[2] + hi[2]) / 2])
    return {k: (q[0] - shift, *q[1:]) for k, q in parts.items()}


wanted = lambda name: not ONLY or name in ONLY
opened = None
def load(model):
    global opened
    if opened != model: bpy.ops.wm.open_mainfile(filepath=f'{SOURCE}/{model}/{model}.blend')
    opened = model

for name, (model, node, levels) in FIRS.items():
    if not wanted(name): continue
    load(model)
    ob = bpy.data.objects[node]
    ob.location = (0, 0, 0)
    bpy.context.view_layer.update()
    parts = {m: q for m, *q in triangles(ob.data, ob.matrix_world)}
    needles = next(m for m in parts if 'twig' in m)
    foot = min(q[0][:, 1].min() for q in parts.values())
    crown = parts[needles][0]
    low, high, wide = crown[:, 1].min(), crown[:, 1].max(), np.percentile(np.hypot(crown[:, 0], crown[:, 2]), 97)
    out = []
    for keep, needle, branch, trunk, dead in levels:
        rng = np.random.default_rng(313)
        made = {}
        for m, q in parts.items():
            if m == needles:
                p, n, uv, t = reduce(*thin(*q, keep, rng), needle)
                made[m] = (p, soften(p, n), uv, t, openness(p, low, high, wide))
                continue
            want = dead if 'dead' in m else trunk if 'trunk' in m else branch
            if not want: continue
            p, n, uv, t = reduce(*q, want) if 'trunk' in m else tubes(*reduce(*slim(*q, want, rng), want))
            made[m] = (p, n, uv, t, np.full(len(p), .55) if 'dead' in m else np.clip(1 - .6 * np.clip((p[:, 1] - low) / 2, 0, 1), 0, 1))
        out.append(made)
    save(name, model, out)

for name, (model, node, levels) in SOLIDS.items():
    if not wanted(name): continue
    load(model)
    obs = [o for o in bpy.data.objects if o.type == 'MESH' and (node is None or o.name == node)]
    found = {}
    for o in obs:
        for m, *q in triangles(o.data, o.matrix_world): found.setdefault(m, []).append(q)
    whole = stand({m: merge(q) for m, q in found.items()}, 0 if 'fern' in name else .06)
    size = sum(len(q[3]) for q in whole.values())
    save(name, model, [{m: reduce(*q, int(k * len(q[3]) / size)) for m, q in whole.items()} for k in levels])

if wanted('mossy'):
    load(MOSSY)
    stones = [o for o in bpy.data.objects if o.type == 'MESH']
    for i, o in enumerate(sorted(stones, key=lambda o: o.name)):
        if i in (1, 5): continue
        whole = stand({m: q for m, *q in triangles(o.data, o.matrix_world)}, .15)
        save(f'mossy-{i}', MOSSY, [{m: reduce(*q, k) for m, q in whole.items()} for k in (1100, 180)])
