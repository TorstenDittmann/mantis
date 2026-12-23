"""Reduce the scanned cliff and stones from Poly Haven, and measure the cliff for climbing. Run in Blender 4.5:
  blender -b --factory-startup -P rocks.py -- SOURCES OUTPUT_FOLDER WALL.bin

SOURCES holds one folder per model id with its glTF file. Every rock becomes one .npz with its triangles at each detail
level, Y up, in meters. WALL.bin holds how far the cliff stands out at every place of a fine grid, seen from the front.
"""
import bpy, glob, struct, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SOURCE, OUT, WALL = sys.argv[sys.argv.index('--') + 1:]
# rock: model, triangles per level, size. A size of None keeps the scan as it is, otherwise its largest side in meters.
ROCKS = {
    'wall': ('mountainside', [110000, 34000, 9000], None),
    'boulder': ('namaqualand_boulder_02', [9000, 2200, 500], None),
    'stone': ('boulder_01', [6000, 1400, 300], None),
}
# Spacing of the grid from the front and of the one from above.
STEP, TOP = .04, .1


def calm(o, keep=.4, reach=.45, step=.1):
    """Take out most of the wide bulges of the cliff and keep its ledges, so that a person can climb straight up."""
    tree = BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get())
    co = np.array([v.co for v in o.data.vertices])
    low, high = co.min(0), co.max(0)
    w, h = int((high[0] - low[0]) / step) + 1, int((high[2] - low[2]) / step) + 1
    depth, there = np.zeros((h, w)), np.zeros((h, w))
    for j in range(h):
        for i in range(w):
            hit = tree.ray_cast(Vector((low[0] + i * step, low[1] - 1, low[2] + j * step)), Vector((0, 1, 0)))[0]
            if hit is not None: depth[j, i], there[j, i] = hit.y, 1
    n = int(reach / step * 3)
    k = np.exp(-.5 * (np.arange(-n, n + 1) * step / reach) ** 2)

    def wide(a):
        a = np.pad(a, n, mode='edge')
        a = np.apply_along_axis(np.convolve, 0, a, k, 'same')
        return np.apply_along_axis(np.convolve, 1, a, k, 'same')[n:-n, n:-n]
    bulge = wide(depth) / np.maximum(wide(there), 1e-3)
    bulge -= bulge[there > 0].mean()
    x, y = np.clip((co[:, 0] - low[0]) / step, 0, w - 1.001), np.clip((co[:, 2] - low[2]) / step, 0, h - 1.001)
    i, j = x.astype(int), y.astype(int)
    a, b = x - i, y - j
    co[:, 1] -= (1 - keep) * ((bulge[j, i] * (1 - a) + bulge[j, i + 1] * a) * (1 - b) + (bulge[j + 1, i] * (1 - a) + bulge[j + 1, i + 1] * a) * b)
    o.data.vertices.foreach_set('co', co.ravel())
    o.data.update()


def join(p, n, uv):
    key = np.c_[np.round(p * 2000), np.round(n * 100), np.round(uv * 4096)].astype(np.int64)
    _, first, back = np.unique(key, axis=0, return_index=True, return_inverse=True)
    return p[first], n[first], uv[first], back.reshape(-1, 3)


def arrays(o, me):
    me.calc_loop_triangles()
    count = len(me.loop_triangles)
    loops, where, pos = np.empty(count * 3, int), np.empty(len(me.loops), int), np.empty(len(me.vertices) * 3)
    me.loop_triangles.foreach_get('loops', loops)
    me.loops.foreach_get('vertex_index', where)
    me.vertices.foreach_get('co', pos)
    nor, uv = np.empty(len(me.loops) * 3), np.empty(len(me.loops) * 2)
    me.corner_normals.foreach_get('vector', nor)
    me.uv_layers[0].data.foreach_get('uv', uv)
    turn = np.array([[1, 0, 0], [0, 0, 1], [0, -1, 0]])
    pos, nor, uv = pos.reshape(-1, 3) @ turn.T, nor.reshape(-1, 3) @ turn.T, uv.reshape(-1, 2) * (1, -1) + (0, 1)
    nor /= np.linalg.norm(nor, axis=1, keepdims=True) + 1e-9
    return join(pos[where[loops]], nor[loops], uv[loops])


for name, (model, levels, size) in ROCKS.items():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    bpy.ops.import_scene.gltf(filepath=glob.glob(f'{SOURCE}/{model}/*.gltf')[0])
    o = next(o for o in bpy.data.objects if o.type == 'MESH')
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    # The import splits corners along seams. Join them, so that a reduction cannot open the surface.
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=.0002)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.shade_smooth()
    if name == 'wall': calm(o)
    else:
        low, high = [np.array([f(v.co[k] for v in o.data.vertices) for k in range(3)]) for f in (min, max)]
        middle = (low + high) / 2
        for v in o.data.vertices: v.co = Vector(v.co) - Vector((middle[0], middle[1], low[2]))
    o.data.calc_loop_triangles()
    whole = len(o.data.loop_triangles)
    out = {}
    for level, want in enumerate(levels):
        m = o.modifiers.new('d', 'DECIMATE')
        m.ratio, m.use_collapse_triangulate = min(1, want / whole), True
        me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        for k, a in zip(('p', 'n', 'uv', 't'), arrays(o, me)): out[f'{level}/{k}'] = a.astype(np.float32 if k != 't' else np.int64)
        print('ROCK', name, level, len(out[f'{level}/p']), len(out[f'{level}/t']))
        o.modifiers.remove(m)
    np.savez_compressed(f'{OUT}/{name}.npz', **out)
    if name == 'wall':
        # Measured on the first level, which is the one the hands touch on screen.
        p, t = out['0/p'], out['0/t']
        tree = BVHTree.FromPolygons([tuple(v) for v in p], [tuple(f) for f in t.tolist()])
        low, high = p.min(0), p.max(0)
        w, h = int((high[0] - low[0]) / STEP), int((high[1] - low[1]) / STEP)
        far = high[2] + 1
        grid = np.zeros((h, w), np.uint16)
        for j in range(h):
            for i in range(w):
                hit = tree.ray_cast(Vector((low[0] + i * STEP, low[1] + j * STEP, far)), Vector((0, 0, -1)))[0]
                # In millimeters in front of the back. Zero is a hole.
                if hit is not None: grid[j, i] = max(1, round((hit.z - low[2]) * 1000))
        with open(WALL, 'wb') as f:
            f.write(struct.pack('<iiffff', w, h, STEP, *map(float, low)) + grid.astype('<u2').tobytes())
            # Its height seen from above, in millimeters over its lowest point, for the ground on top.
            wide, deep = int((high[0] - low[0]) / TOP), int((high[2] - low[2]) / TOP)
            crown = np.zeros((deep, wide), np.uint16)
            for j in range(deep):
                for i in range(wide):
                    hit = tree.ray_cast(Vector((low[0] + i * TOP, high[1] + 1, low[2] + j * TOP)), Vector((0, -1, 0)))[0]
                    if hit is not None: crown[j, i] = max(1, round((hit.y - low[1]) * 1000))
            f.write(struct.pack('<iif', wide, deep, TOP) + crown.astype('<u2').tobytes())
        print('WALL', w, h, low, high, (grid == 0).mean())
