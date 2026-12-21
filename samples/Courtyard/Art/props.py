"""Reduce the scanned models from Poly Haven to what the square needs. Run in Blender 4.5:
  blender -b -P props.py -- MODELS OUTPUT_FOLDER [PROP...]

MODELS holds one folder per model id with its 1k glTF file. Every prop becomes one .npz with the triangles of
each of its materials, Y up, in meters, standing on the origin. scenery.py packs them with their textures.
"""
import bpy, sys
import numpy as np

SOURCE, OUT, *ONLY = sys.argv[sys.argv.index('--') + 1:]

# prop: model, nodes (all when empty), triangles for solid parts, leaves to keep as flat cards by material
PROPS = {
    'olive': ('island_tree_01', (), 22000, {'island_tree_01_leaves': 22000}),
    'geranium': ('potted_plant_01', (), 9000, {'potted_plant_01_leaves': 0}),
    'arum': ('potted_plant_02', (), 15000, {}),
    'pot': ('planter_pot_clay', (), 1600, {}),
    'gazania': ('flower_gazania', ('flower_gazania_h_LOD0', 'flower_gazania_g_LOD0', 'flower_gazania_f_LOD0'), 9000, {}),
    'periwinkle': ('periwinkle_plant', ('periwinkle_plant_04_LOD0', 'periwinkle_plant_03_LOD0'), 7000, {}),
    'planter': ('planter_box_02', (), 2400, {}),
    'fern': ('fern_02', ('fern_02_b',), 9999, {}),
    'cafe': ('outdoor_table_chair_set_01', (), 9000, {}),
    'barrel': ('wine_barrel_01', (), 3600, {}),
    'chest': ('wooden_crate_02', (), 2400, {}),
    'can': ('watering_can_metal_01', (), 3000, {}),
    'cabinet': ('vintage_cabinet_01', (), 15000, {}),
    'armchair': ('ArmChair_01', (), 6000, {}),
    'chair': ('WoodenChair_01', (), 7000, {}),
    'candles': ('brass_candleholders', ('brass_candleholder_02',), 5000, {}),
    'candelabra': ('brass_candleholders', ('brass_candleholder_03',), 9000, {}),
    'chandelier': ('lantern_chandelier_01', (), 6000, {}),
    'clock': ('vintage_grandfather_clock_01', (), 9000, {}),
    'vase': ('antique_ceramic_vase_01', (), 3000, {}),
    'crock': ('ceramic_vase_01', (), 2000, {}),
    'urn': ('ceramic_vase_03', (), 2000, {}),
    'ewer': ('brass_vase_02', (), 2500, {}),
    'jug': ('jug_01', (), 3000, {}),
    'plate': ('carved_wooden_plate', (), 900, {}),
    'books': ('book_encyclopedia_set_01', (), 9000, {}),
    'basket': ('wicker_basket_01', (), 6000, {}),
    'landscape': ('fancy_picture_frame_01', (), 940, {}),
    'portrait': ('fancy_picture_frame_02', (), 5000, {}),
    'bench': ('painted_wooden_bench', (), 700, {}),
}
SKIP = ('glass', 'flame')


def islands(tri):
    """Label triangles that share vertices."""
    parent = np.arange(tri.max() + 1)
    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    for a, b, c in tri:
        ra, rb, rc = find(a), find(b), find(c)
        parent[rb] = ra
        parent[find(rc)] = ra
    roots = np.array([find(a) for a in tri[:, 0]])
    return np.unique(roots, return_inverse=True)[1]


def cards(p, n, uv, tri, keep, rng):
    """Replace every leaf by the rectangle of its picture, laid through the leaf by least squares."""
    label = islands(tri)
    order = np.argsort(label, kind='stable')
    groups = np.split(tri[order], np.flatnonzero(np.diff(label[order])) + 1)
    total = len(groups)
    if keep and keep < total: groups = [groups[i] for i in rng.permutation(total)[:keep]]
    grow = min(2.1, 1.35 * (total / len(groups)) ** .5)
    P, N, U, T = [], [], [], []
    middle = p.mean(0)
    for g in groups:
        v = np.unique(g)
        q, t = p[v], uv[v]
        lo, hi = t.min(0), t.max(0)
        if (hi - lo).min() < 1e-4: continue
        A = np.c_[t, np.ones(len(v))]
        X = np.linalg.lstsq(A, q, rcond=None)[0]
        corners = np.array([lo, (hi[0], lo[1]), hi, (lo[0], hi[1])])
        c = np.c_[corners, np.ones(4)] @ X
        c = c.mean(0) + (c - c.mean(0)) * grow
        face = np.cross(c[1] - c[0], c[2] - c[0])
        face /= np.linalg.norm(face) + 1e-9
        out = c.mean(0) - middle
        out /= np.linalg.norm(out) + 1e-9
        if face @ out < 0: face = -face
        soft = face * .55 + out * .6
        soft /= np.linalg.norm(soft)
        k = 4 * len(P)
        P.append(c); N.append(np.tile(soft, (4, 1))); U.append(corners); T.append([[k, k + 1, k + 2], [k, k + 2, k + 3]])
    print('cards', len(P), 'of', total, 'grown', round(grow, 2))
    return np.concatenate(P), np.concatenate(N), np.concatenate(U), np.concatenate(T)


def triangles(ob):
    """World positions, normals, texture coordinates and triangles by material, with shared corners joined."""
    ob = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ob.to_mesh()
    me.calc_loop_triangles()
    count = len(me.loop_triangles)
    loops, mats = np.empty(count * 3, int), np.empty(count, int)
    me.loop_triangles.foreach_get('loops', loops)
    me.loop_triangles.foreach_get('material_index', mats)
    where, pos = np.empty(len(me.loops), int), np.empty(len(me.vertices) * 3)
    me.loops.foreach_get('vertex_index', where)
    me.vertices.foreach_get('co', pos)
    nor, uv = np.empty(len(me.loops) * 3), np.empty(len(me.loops) * 2)
    me.corner_normals.foreach_get('vector', nor)
    me.uv_layers.active.data.foreach_get('uv', uv)
    m = np.array(ob.matrix_world)
    pos = pos.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]
    nor = nor.reshape(-1, 3) @ np.linalg.inv(m[:3, :3])
    nor /= np.linalg.norm(nor, axis=1, keepdims=True) + 1e-9
    turn = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]])
    pos, nor, uv = pos @ turn.T, nor @ turn.T, uv.reshape(-1, 2) * (1, -1) + (0, 1)
    loops = loops.reshape(-1, 3)
    for i, slot in enumerate(ob.material_slots):
        t = loops[mats == i]
        if not len(t): continue
        used = np.unique(t)
        key = np.c_[where[used], np.round(nor[used] * 200), np.round(uv[used] * 8192)].astype(np.int64)
        _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True)
        remap = np.zeros(len(where), int)
        remap[used] = back.reshape(-1)
        pick = used[first]
        yield slot.material.name.split('.')[0], pos[where[pick]], nor[pick], uv[pick], remap[t]
    ob.to_mesh_clear()


for name, (model, nodes, budget, leaves) in PROPS.items():
    if ONLY and name not in ONLY: continue
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=f'{SOURCE}/{model}/{model}.gltf')
    obs = [o for o in bpy.data.objects if o.type == 'MESH' and (not nodes or o.name in nodes)]
    for i, ob in enumerate(obs):
        if nodes and len(nodes) > 1:  # Gather flowers that are laid out in a row.
            ob.location = (np.cos(i * 2.4) * .05, np.sin(i * 2.4) * .05, 0)
            ob.rotation_mode = 'XYZ'
    # Solid parts share the budget by the square root of their size.
    parts = []
    for ob in obs:
        bpy.context.view_layer.objects.active = ob
        for o in bpy.data.objects: o.select_set(o == ob)
        if len(ob.material_slots) > 1:
            bpy.ops.object.mode_set(mode='EDIT')
            bpy.ops.mesh.separate(type='MATERIAL')
            bpy.ops.object.mode_set(mode='OBJECT')
        parts += [o for o in bpy.context.selected_objects if o.type == 'MESH']
    parts = [o for o in parts if not any(s in o.data.materials[0].name for s in SKIP)]
    size = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons)
    solid = [o for o in parts if o.data.materials[0].name.split('.')[0] not in leaves]
    total = sum(size(o) ** .75 for o in solid)
    for o in solid:
        want = budget * size(o) ** .75 / total
        if size(o) > want:
            mod = o.modifiers.new('less', 'DECIMATE')
            mod.ratio = want / size(o)
    bpy.context.view_layer.update()
    rng = np.random.default_rng(311)
    found = {}
    for o in parts:
        for mat, p, n, uv, t in triangles(o):
            if mat in leaves: p, n, uv, t = cards(p, n, uv, t, leaves[mat], rng)
            found.setdefault(mat, []).append((p, n, uv, t))
    everything = np.concatenate([p for ps in found.values() for p, *_ in ps])
    lo, hi = everything.min(0), everything.max(0)
    shift = np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2])
    save, count = {}, 0
    for mat, ps in found.items():
        base = np.cumsum([0] + [len(p) for p, *_ in ps])
        save[mat + '/p'] = np.concatenate([p for p, *_ in ps]) - shift
        save[mat + '/n'] = np.concatenate([q[1] for q in ps])
        save[mat + '/uv'] = np.concatenate([q[2] for q in ps])
        save[mat + '/t'] = np.concatenate([q[3] + b for q, b in zip(ps, base)])
        count += len(save[mat + '/t'])
    np.savez(f'{OUT}/{name}.npz', model=model, **save)
    print('PROP', name, count, 'triangles', 'size', np.round(hi - lo, 2), list(found))
