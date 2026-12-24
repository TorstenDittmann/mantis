"""Fetch models and pictures from Poly Haven (CC0), and reduce the models with Blender's module for Python (pip install bpy)."""
import concurrent.futures, json, os, sys, urllib.request
import numpy as np

MODELS = 'ocean_buoy lifebuoy old_tyre Barrel_01 wooden_crate_01 plastic_crate_03 boulder_01 rock_09 rock_face_01 namaqualand_cliff_01 industrial_wall_lamp portable_searchlight'.split()
PICTURES = '''weathered_planks worn_planks rough_wood wood_trunk_wall rusty_painted_metal worn_corrugated_iron rusty_metal_02 green_metal_rust blue_metal_plate
rock_face_03 seaworn_stone_tiles concrete_wall_006 grey_roof_01 painted_concrete aerial_grass_rock'''.split()


def fetch(folder):
    def get(url):
        return urllib.request.urlopen(urllib.request.Request(url, headers={'User-Agent': 'mantis-samples'}), timeout=120).read()
    def put(path, url):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        if not os.path.exists(path):
            with open(path, 'wb') as f: f.write(get(url))
    def model(name):
        f = json.loads(get('https://api.polyhaven.com/files/' + name))['gltf']['1k']['gltf']
        put(f'{folder}/m/{name}/{name}.gltf', f['url'])
        for k, v in f['include'].items(): put(f'{folder}/m/{name}/{k}', v['url'])
    def picture(name):
        d = json.loads(get('https://api.polyhaven.com/files/' + name))
        for k, short in (('Diffuse', 'diff'), ('nor_gl', 'nor'), ('arm', 'arm')): put(f'{folder}/t/{name}/{short}.jpg', d[k]['1k']['jpg']['url'])
    with concurrent.futures.ThreadPoolExecutor(8) as pool:
        for job in [pool.submit(model, m) for m in MODELS] + [pool.submit(picture, p) for p in PICTURES]: job.result()


def image(folder, name, slot):
    """The path of a model's picture: color, normal or arm (occlusion, roughness and metal)."""
    root = f'{folder}/m/{name}'
    d = json.load(open(f'{root}/{name}.gltf'))
    m = d['materials'][0]
    t = {'color': lambda: m['pbrMetallicRoughness']['baseColorTexture'], 'normal': lambda: m['normalTexture'], 'arm': lambda: m['pbrMetallicRoughness']['metallicRoughnessTexture']}[slot]()
    return f"{root}/{d['images'][d['textures'][t['index']]['source']]['uri']}"


def empty():
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    return bpy


def arrays(objects, bpy):
    """Triangles of evaluated objects by material, with Y up."""
    found = {}
    graph = bpy.context.evaluated_depsgraph_get()
    for o in objects:
        e = o.evaluated_get(graph)
        mesh = e.to_mesh()
        mesh.calc_loop_triangles()
        world = np.array(o.matrix_world)
        count = len(mesh.loops)
        at = np.empty(count, int); mesh.loops.foreach_get('vertex_index', at)
        p = np.empty(len(mesh.vertices) * 3); mesh.vertices.foreach_get('co', p)
        p = p.reshape(-1, 3) @ world[:3, :3].T + world[:3, 3]
        n = np.empty(count * 3); mesh.corner_normals.foreach_get('vector', n)
        n = n.reshape(-1, 3) @ np.linalg.inv(world[:3, :3])
        uv = np.empty(count * 2); mesh.uv_layers.active.data.foreach_get('uv', uv)
        uv = uv.reshape(-1, 2) * (1, -1) + (0, 1)
        flip = lambda v: np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1)
        for k, slot in enumerate(o.material_slots):
            t = np.array([x.loops[:] for x in mesh.loop_triangles if x.material_index == k])
            if len(t) == 0: continue
            used, t = np.unique(t, return_inverse=True)
            found.setdefault(slot.material.name, []).append((flip(p[at[used]]), flip(n[used]), uv[used], t.reshape(-1, 3)))
        e.to_mesh_clear()
    out = {}
    for name, parts in found.items():
        k, P, N, U, T = 0, [], [], [], []
        for p, n, uv, t in parts:
            P.append(p); N.append(n / np.linalg.norm(n, axis=1, keepdims=True).clip(1e-9)); U.append(uv); T.append(t + k); k += len(p)
        out[name] = tuple(map(np.concatenate, (P, N, U, T)))
    return out


def scan(folder, name, triangles):
    bpy = empty()
    bpy.ops.import_scene.gltf(filepath=f'{folder}/m/{name}/{name}.gltf')
    meshes = [o for o in bpy.data.objects if o.type == 'MESH' and o.material_slots]
    total = sum(len(o.data.loop_triangles) or len(o.data.polygons) for o in meshes)
    for o in meshes:
        if total > triangles:
            o.modifiers.new('join', 'WELD').merge_threshold = 1e-4
            o.modifiers.new('less', 'DECIMATE').ratio = triangles / total
    return arrays(meshes, bpy)


if __name__ == '__main__': fetch(sys.argv[1])
