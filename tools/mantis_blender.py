"""Export the active Blender scene or a single skinned rig for Mantis. See docs/reimport.md."""
import argparse
import json
from pathlib import Path
import struct
import sys
import tempfile

import bpy


def _linked_images(tree):
    pending, seen = [tree], set()
    while pending:
        group = pending.pop()
        if group in seen:
            continue
        seen.add(group)
        for node in group.nodes:
            if not any(pin.is_linked for pin in node.outputs):
                continue
            if node.type == 'GROUP' and node.node_tree:
                pending.append(node.node_tree)
            elif node.type in ('TEX_IMAGE', 'TEX_ENVIRONMENT'):
                yield node


def _check_textures(data: bytes, rig: bool):
    # The exporter can report FINISHED even after dropping a texture. Check linked
    # image nodes against the core glTF channels the engine actually samples.
    size, = struct.unpack_from('<I', data, 12)
    gltf = json.loads(data[20:20 + size])
    materials = {m['name']: m for m in gltf.get('materials', []) if 'name' in m}
    sockets = {'Base Color': 'baseColorTexture', 'Alpha': 'baseColorTexture',
               'Roughness': 'metallicRoughnessTexture', 'Metallic': 'metallicRoughnessTexture',
               'Emission Color': 'emissiveTexture', 'Normal': 'normalTexture', 'Occlusion': 'occlusionTexture'}
    active = {slot.material for obj in bpy.context.scene.objects if obj.type == 'MESH'
              for slot in obj.material_slots if slot.material and slot.material.use_nodes}
    for material in sorted(active, key=lambda m: m.name):
        slot = materials.get(material.name, {})
        for node in _linked_images(material.node_tree):
            if rig:
                raise ValueError(f"Rig material '{material.name}' uses an image. Use a base color or vertex colors.")
            if node.id_data != material.node_tree or node.type != 'TEX_IMAGE':
                raise ValueError(f"Expose '{material.name}' images as top-level Image Texture nodes.")
            if not node.image or not all(node.image.size):
                raise ValueError(f"Missing image for '{material.name}' node '{node.name}'.")
            links = [link for pin in node.outputs for link in pin.links]
            seen = set()
            used = False
            while links:
                link = links.pop()
                target = link.to_node
                if target.type in ('BSDF_PRINCIPLED', 'GROUP'):
                    name = sockets.get(link.to_socket.name)
                    if name not in slot and name not in slot.get('pbrMetallicRoughness', {}):
                        raise ValueError(f"'{material.name}' lost its '{link.to_socket.name}' image. "
                                         "Use the glTF Principled BSDF layout.")
                    used = True
                elif target not in seen:
                    links.extend(edge for pin in target.outputs for edge in pin.links)
                    seen.add(target)
            if not used:
                raise ValueError(f"Unsupported image connection on '{material.name}' node '{node.name}'.")


def export(kind: str) -> bytes:
    """Stage the active scene in a fresh directory so failed exports cannot publish partial data."""
    if kind not in ('scene', 'rig'):
        raise ValueError('Expected scene or rig.')
    rig = kind == 'rig'
    with tempfile.TemporaryDirectory(prefix='mantis-blender-') as folder:
        path = Path(folder) / 'model.glb'
        result = bpy.ops.export_scene.gltf(
            filepath=str(path), export_format='GLB', use_active_scene=True,
            export_yup=True, export_normals=True, export_texcoords=True,
            export_materials='EXPORT', export_image_format='NONE' if rig else 'AUTO',
            export_extras=True, export_cameras=False, export_lights=False,
            export_tangents=False, export_morph=False, export_skins=rig,
            export_influence_nb=4, export_all_influences=False, export_def_bones=False,
            export_armature_object_remove=False, export_animations=rig,
            export_animation_mode='ACTIONS', export_force_sampling=True)
        if result != {'FINISHED'} or not path.is_file():
            raise ValueError('Blender failed to export the active scene.')
        data = path.read_bytes()
        _check_textures(data, rig)
        return data


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--kind', required=True, choices=['scene', 'rig'])
    parser.add_argument('--out', required=True, type=Path)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument('--init', action='store_true')
    mode.add_argument('--check', action='store_true')
    args = parser.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    from mantis_reimport import publish
    try:
        if not bpy.data.filepath:
            raise ValueError('Pass a saved .blend file before -P.')
        report = publish(export(args.kind), args.kind, args.out, init=args.init, check=args.check)
    except Exception as exc:
        error = getattr(exc, 'report', {'status': 'error', 'error': str(exc)})
        print(json.dumps(error, separators=(',', ':')), flush=True)
        raise
    print(json.dumps(report, separators=(',', ':')), flush=True)


if __name__ == '__main__':
    main()
