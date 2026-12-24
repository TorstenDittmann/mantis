"""Reduce the scanned stones from Poly Haven. Run in Blender 4.5:
  blender -b --factory-startup -P rocks.py -- SOURCES OUTPUT_FOLDER

SOURCES holds one folder per model id with its glTF file. Every rock becomes one .npz with its triangles at each detail
level, Y up, in meters.
"""
import bpy, glob, sys
import numpy as np
from mathutils import Vector

SOURCE, OUT = sys.argv[sys.argv.index('--') + 1:]
# rock: model, triangles per level, its largest side in meters or None to keep the scan as it is
ROCKS = {
    'crag': ('namaqualand_boulder_04', [58000, 14000, 2600], None),
    'boulder': ('namaqualand_boulder_03', [40000, 8000, 1200], 1.5),
    'slab': ('namaqualand_boulder_05', [40000, 7000, 900], None),
    'stone': ('namaqualand_boulder_06', [24000, 3600, 500], 1.3),
}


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
    low, high = [np.array([f(v.co[k] for v in o.data.vertices) for k in range(3)]) for f in (min, max)]
    middle, scale = (low + high) / 2, size / (high - low).max() if size else 1
    for v in o.data.vertices: v.co = (Vector(v.co) - Vector((middle[0], middle[1], low[2]))) * scale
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
