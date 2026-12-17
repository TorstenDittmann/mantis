"""Regenerate the offline comparison with Blender's glTF importer, independently of Mantis.

OPENBLAS_NUM_THREADS=1 blender -b -t 2 --factory-startup --python-exit-code 1 \
    -P tests/courtyard-reference.py -- PATH_TO_COURTYARD

Only the result line starts with '{'. Pretty-print it with python3 -m json.tool
--sort-keys --indent 2 to reproduce courtyard-reference.json.
"""

import hashlib
import json
import math
from pathlib import Path
import sys

import bpy
import numpy as np


def check(condition, message):
    if not condition:
        raise ValueError(message)


def numbers(values):
    return [round(float(v), 6) or 0.0 for v in values]


def linked(socket, kind, output):
    check(len(socket.links) == 1, f"Expected a link to {socket.node.name}.{socket.name}")
    link = socket.links[0]
    check(link.from_node.type == kind and link.from_socket.name == output,
          f"Expected {kind}.{output} at {socket.node.name}.{socket.name}")
    return link.from_node


def texture(socket, name, color_space, channel):
    node = linked(socket, 'TEX_IMAGE', 'Color')
    image = node.image
    check(image and Path(image.name).stem == name, f"Unexpected image for {name}")
    check(image.colorspace_settings.name == color_space, f"{name} color space")
    check(node.interpolation == 'Linear', f"{name} interpolation")
    wrap = {'REPEAT': 10497, 'EXTEND': 33071}[node.extension]
    vector = node.inputs['Vector']
    layer = linked(vector, 'UVMAP', 'UV').uv_map if vector.is_linked else 'UVMap'
    uv = ['UVMap', 'UVMap.001'].index(layer)
    check((uv, wrap) == channel, f"{name} UV or wrap")
    check(image.size[:] == (256, 256), f"{name} dimensions")

    # Blender 4.3 exposes these byte PNG samples as floats, bottom row first.
    pixels = np.empty(256 * 256 * 4, dtype=np.float32)
    image.pixels.foreach_get(pixels)
    check(np.isfinite(pixels).all(), f"{name} non-finite pixels")
    rgba = np.rint(pixels * 255).astype(np.uint8).reshape(256, 256, 4)[::-1]
    return dict(uv=uv, wrap=wrap, sha256=hashlib.sha256(rgba.tobytes()).hexdigest())


def material(mat):
    output = next(n for n in mat.node_tree.nodes if n.type == 'OUTPUT_MATERIAL' and n.is_active_output)
    inputs = linked(output.inputs['Surface'], 'BSDF_PRINCIPLED', 'BSDF').inputs
    maps = {}
    image = {'Peacock blue oak': 'peacock', 'Aged brass': 'patina',
             'Limewash': 'limewash', 'Limestone': 'limestone'}.get(mat.name)
    color = inputs['Base Color']
    check(color.is_linked == bool(image), f"{mat.name} base color assignment")
    if image:
        maps['baseColor'] = texture(color, image, 'sRGB', (0, 10497))
        rgb = [1, 1, 1]  # A direct color link has a unit tint.
    else:
        rgb = color.default_value[:3]

    metal, rough = inputs['Metallic'], inputs['Roughness']
    if mat.name == 'Peacock blue oak':
        # Blender imported B times the metallic factor and G directly.
        multiply = linked(metal, 'MATH', 'Value')
        check(multiply.operation == 'MULTIPLY', "Expected a metallic multiplier")
        a, b = multiply.inputs[:2]
        check(a.is_linked != b.is_linked, "Expected one constant metallic factor")
        split = linked(rough, 'SEPARATE_COLOR', 'Green')
        check(split == linked(a if a.is_linked else b, 'SEPARATE_COLOR', 'Blue'), "Varnish B/G routing")
        maps['metallicRoughness'] = texture(split.inputs[0], 'varnish', 'Non-Color', (1, 33071))
        metallic, roughness = (b if a.is_linked else a).default_value, 1
    else:
        check(not metal.is_linked and not rough.is_linked, f"{mat.name} unexpected factor texture")
        metallic, roughness = metal.default_value, rough.default_value

    check(not inputs['Alpha'].is_linked, f"{mat.name} unexpected alpha link")
    alpha = inputs['Alpha'].default_value
    blended = mat.surface_render_method == 'BLENDED'
    glass = mat.name == 'Sea glass'
    check(blended == glass == (not mat.use_backface_culling), f"{mat.name} transparency or culling")
    check(abs(alpha - (.43 if glass else 1)) < 1e-5, f"{mat.name} alpha")
    return dict(baseColor=numbers([*rgb, alpha]), metallic=round(metallic, 6),
                roughness=round(roughness, 6), alphaMode='BLEND' if blended else 'OPAQUE',
                doubleSided=not mat.use_backface_culling, maps=maps)


def mesh_info(mesh):
    mesh.calc_loop_triangles()
    counts = [0] * len(mesh.materials)
    for triangle in mesh.loop_triangles:
        counts[triangle.material_index] += 1
    check(all(counts) and sum(counts) == len(mesh.polygons), f"{mesh.name} expected nonempty triangle slots")
    slots = [dict(material=m.name, triangles=count) for m, count in zip(mesh.materials, counts)]
    uv = []
    for layer in mesh.uv_layers:
        points = np.empty(2 * len(layer.data), dtype=np.float32)
        layer.data.foreach_get('uv', points)
        points = points.reshape(-1, 2)
        points[:, 1] = 1 - points[:, 1]  # Restore glTF's top-left origin.
        uv.append(numbers([*points.min(axis=0), *points.max(axis=0)]))
    count = 2 if mesh.name in ('Transom', 'Timber') else 1
    check(mesh.uv_layers.keys() == ['UVMap', 'UVMap.001'][:count], f"{mesh.name} UV layers")
    return dict(slots=slots, uv=uv)


def bounds(objects):
    # Inverse of the Blender importer's Y-up to Z-up conversion.
    points = np.array([(x, z, -y) for obj in objects if obj.type == 'MESH'
                       for v in obj.data.vertices for x, y, z in [obj.matrix_world @ v.co]])
    return [numbers(points.min(axis=0)), numbers(points.max(axis=0))]


def read(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    result = bpy.ops.import_scene.gltf(filepath=str(path), merge_vertices=False)
    check(result == {'FINISHED'}, f"Failed to import {path}")
    bpy.context.view_layer.update()
    objects = bpy.context.scene.objects
    meshes = {mesh.name: mesh_info(mesh) for mesh in bpy.data.meshes}
    materials = {mat.name: material(mat) for mat in bpy.data.materials}
    nodes = {}
    for obj in objects:
        local = obj.matrix_local
        check(np.allclose(local.to_3x3(), np.eye(3), atol=1e-6), f"{obj.name} rotation or scale")
        x, y, z = local.translation
        sx, sy, sz = local.to_scale()
        nodes[obj.name] = dict(parent=obj.parent.name if obj.parent else None,
                               mesh=obj.data.name if obj.data else None,
                               translation=numbers((x, z, -y)), scale=numbers((sx, sz, sy)))
    check((len(nodes), len(meshes), len(materials)) == (10, 6, 8), "Unexpected courtyard resource counts")
    pivot, door = objects['LeafPivot'], objects['Door']
    check(door.parent == pivot and pivot.parent == objects['Courtyard'], "Door hierarchy")
    check(nodes['LeafPivot']['translation'] == [-.616, .04, .154], "Door pivot")
    check({obj.name for obj in pivot.children} ==
          {'Door', 'Handle', 'HingeLower', 'HingeMiddle', 'HingeUpper'}, "Door children")
    check(all(objects['Hinge' + suffix].data == bpy.data.meshes['Strap']
              for suffix in ('Lower', 'Middle', 'Upper')), "Expected a shared strap mesh")
    triangles = sum(len(mesh.loop_triangles) for mesh in bpy.data.meshes)
    drawn = sum(len(obj.data.loop_triangles) for obj in objects if obj.type == 'MESH')
    check((triangles, drawn) == (18151, 19623), "Unique or instanced triangle counts")
    closed = bounds(objects)
    check(closed == [[-1.75, 0, -.318], [1.75, 3.68, .252]], "Expected metre-scale courtyard bounds")

    pivot.rotation_mode = 'XYZ'
    pivot.rotation_euler.z = -math.pi / 2
    bpy.context.view_layer.update()
    opened = bounds([door])
    check(opened[1][0] < -.47, "Door no longer clears the opening")
    return dict(nodes=nodes, meshes=meshes, materials=materials, bounds=closed,
                openDoorBounds=opened, triangles=triangles, drawTriangles=drawn)


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    check(len(args) == 1, "Pass -- PATH_TO_COURTYARD after the Blender script")
    folder = Path(args[0]).resolve()
    binary = read(folder / 'courtyard.glb')
    external = read(folder / 'external' / 'courtyard.gltf')
    for section in binary:
        check(binary[section] == external[section], f"GLB and external glTF differ in {section}")
    print(json.dumps(binary, allow_nan=False, sort_keys=True, separators=(',', ':')), flush=True)
