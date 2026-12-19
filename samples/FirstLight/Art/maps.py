"""Build Art/maps.glb from the Poly Haven texture sets the original First Light viewer used.

Each set becomes one textured quad named after the material. `mantis prepare` compresses the
images into GPU formats, and Look.cs lends each quad's maps to the film's meshes. The maps are
CC0 (see CREDITS.md). Run from samples/FirstLight with `python3 Art/maps.py`. Downloads are
checked against Art/maps.json and cached in Art/.maps, which Git ignores.
"""
from hashlib import sha256
import io
import json
from pathlib import Path
import struct
import subprocess
import sys

from PIL import Image

ROOT = Path(__file__).resolve().parent
BASE = 'https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k'
# Name in Look.cs, Poly Haven asset, colour file suffix, metallic, extra maps.
SETS = [
    ('bark', 'bark_willow_02', 'diff', 0, []),
    ('ground', 'forrest_ground_01', 'diff', 0, []),
    ('plate', 'metal_plate_02', 'diff', 1, []),
    ('linen', 'rough_linen', 'diff', 0, []),
    ('leather', 'brown_leather', 'albedo', 0, []),
    ('moss', 'mossy_rock', 'diff', 0, []),
    ('leaves', 'forest_leaves_02', 'diffuse', 0, []),
    ('cliff', 'cliff_side', 'diff', 0, ['ao']),
]
SIZE = 1024


def fetch(name, digests, refresh):
    cache = ROOT / '.maps'
    cache.mkdir(exist_ok=True)
    path = cache / name
    asset = next(folder for _, folder, *_ in SETS if name.startswith(folder + '_'))
    if not path.is_file():
        url = f'{BASE}/{asset}/{name}'
        print(f'Fetching {name}', flush=True)
        subprocess.run(['curl', '--fail', '--location', '--proto', '=https', '--silent', '--show-error', '--retry', '3',
                        '--max-time', '120', '--user-agent', 'Mantis-FirstLight/1.0', '--output', str(path), url], check=True)
    digest = sha256(path.read_bytes()).hexdigest()
    if name not in digests:
        if not refresh:
            raise SystemExit(f'{name} is not pinned in maps.json. Run with --pin after checking the download.')
        digests[name] = digest
    elif digests[name] != digest:
        raise SystemExit(f'Checksum failed for {name}. Delete Art/.maps/{name} and run again.')
    return Image.open(path)


def jpeg(image, quality=88):
    out = io.BytesIO()
    image.convert('RGB').resize((SIZE, SIZE), Image.Resampling.LANCZOS).save(out, 'JPEG', quality=quality, optimize=True)
    return out.getvalue()


def main():
    refresh = '--pin' in sys.argv
    pins = ROOT / 'maps.json'
    digests = json.loads(pins.read_text()) if pins.exists() else {}
    images, materials, meshes, nodes = [], [], [], []
    for index, (name, asset, colour, metal, extra) in enumerate(SETS):
        colour_map = fetch(f'{asset}_{colour}_1k.jpg', digests, refresh)
        normal = fetch(f'{asset}_nor_gl_1k.jpg', digests, refresh)
        rough = fetch(f'{asset}_rough_1k.jpg', digests, refresh).convert('L').resize((SIZE, SIZE), Image.Resampling.LANCZOS)
        # glTF reads occlusion from red, roughness from green and metalness from blue.
        ao = fetch(f'{asset}_ao_1k.jpg', digests, refresh).convert('L').resize((SIZE, SIZE), Image.Resampling.LANCZOS) \
            if 'ao' in extra else Image.new('L', (SIZE, SIZE), 255)
        orm = Image.merge('RGB', (ao, rough, Image.new('L', (SIZE, SIZE), 255 if metal else 0)))
        first = len(images)
        images += [jpeg(colour_map), jpeg(normal, 92), jpeg(orm, 92)]
        material = {
            'name': name,
            'pbrMetallicRoughness': {
                'baseColorTexture': {'index': first, 'texCoord': 1},
                'metallicFactor': float(metal), 'roughnessFactor': 1.0,
                'metallicRoughnessTexture': {'index': first + 2, 'texCoord': 1},
            },
            'normalTexture': {'index': first + 1, 'texCoord': 1},
        }
        if 'ao' in extra:
            material['occlusionTexture'] = {'index': first + 2, 'texCoord': 1}
        materials.append(material)
        meshes.append({'name': name, 'primitives': [{'attributes': {'POSITION': 0, 'NORMAL': 1, 'TEXCOORD_0': 2, 'TEXCOORD_1': 2},
                                                     'indices': 3, 'material': index}]})
        nodes.append({'name': name, 'mesh': index, 'translation': [index * 1.5, 0, 0]})
    pins.write_text(json.dumps(dict(sorted(digests.items())), indent=2) + '\n')

    # One unit quad facing +Z shared by every material.
    positions = struct.pack('<12f', 0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0)
    normals = struct.pack('<12f', *([0, 0, 1] * 4))
    uvs = struct.pack('<8f', 0, 1, 1, 1, 1, 0, 0, 0)
    indices = struct.pack('<6H', 0, 1, 2, 0, 2, 3) + b'\0\0'
    blob = bytearray()
    views = []
    for chunk in [positions, normals, uvs, indices, *images]:
        views.append({'buffer': 0, 'byteOffset': len(blob), 'byteLength': len(chunk)})
        blob += chunk
        blob += b'\0' * (-len(blob) % 4)
    for view in views[:3]:
        view['target'] = 34962
    views[3]['target'] = 34963
    views[3]['byteLength'] = 12
    gltf = {
        'asset': {'version': '2.0', 'generator': 'First Light Art/maps.py'},
        'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}], 'nodes': nodes, 'meshes': meshes,
        'materials': materials,
        'accessors': [
            {'bufferView': 0, 'componentType': 5126, 'count': 4, 'type': 'VEC3', 'min': [0, 0, 0], 'max': [1, 1, 0]},
            {'bufferView': 1, 'componentType': 5126, 'count': 4, 'type': 'VEC3'},
            {'bufferView': 2, 'componentType': 5126, 'count': 4, 'type': 'VEC2'},
            {'bufferView': 3, 'componentType': 5123, 'count': 6, 'type': 'SCALAR'},
        ],
        'bufferViews': views,
        'images': [{'bufferView': 4 + i, 'mimeType': 'image/jpeg'} for i in range(len(images))],
        'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}],
        'textures': [{'source': i, 'sampler': 0} for i in range(len(images))],
        'buffers': [{'byteLength': len(blob)}],
    }
    text = json.dumps(gltf, separators=(',', ':')).encode()
    text += b' ' * (-len(text) % 4)
    out = ROOT / 'maps.glb'
    with out.open('wb') as f:
        f.write(struct.pack('<III', 0x46546C67, 2, 12 + 8 + len(text) + 8 + len(blob)))
        f.write(struct.pack('<II', len(text), 0x4E4F534A) + text)
        f.write(struct.pack('<II', len(blob), 0x004E4942) + bytes(blob))
    print(f'Wrote {out.relative_to(ROOT.parent)} with {len(SETS)} materials, {out.stat().st_size / 1e6:.1f} MB')


if __name__ == '__main__':
    main()
