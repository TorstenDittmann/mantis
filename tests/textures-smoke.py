"""Prepare 2K, 4K and 8K textures offline and check normal maps, cutouts and a grazing floor on SDL and the web.

The test writes original synthetic art and three glTF scenes, runs `mantis prepare` for the desktop and web
targets plus a lossless reference, then renders every encoding through the real loaders on both hosts.
It prints a cost table with disk, download and GPU bytes per size and encoding.
"""
import argparse
import base64
import io
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess
import tempfile
import time

import numpy as np
from PIL import Image

from render_probe import ROOT, build, webgl

SIZES = (2048, 4096, 8192)
REFERENCE = (2048, 4096)
CUTOFF = .5
# Orthographic card frame: world [-4, 4] x [-2, 2] maps to 320 x 160 pixels, 40 pixels per unit.
CARD = (320, 160)
FLOOR = (320, 200)
# Pixel boxes (x0, y0, x1, y1) of the cards. Each near card shows 80 texels across 80 pixels.
WALL_NEAR, WALL_FAR = (0, 0, 80, 80), (100, 30, 120, 50)
FENCE_NEAR, FENCE_FAR = (160, 0, 240, 80), (240, 0, 320, 80)
SKY = (0, 0, 255)


def noise(size, seed):
    """Value noise from 4 to size/4 cells, weighted toward fine detail like small leaves, normalized to 0..1."""
    rng = np.random.default_rng(seed)
    total = np.zeros((size, size), np.float32)
    weight = 0
    cells = 4
    while cells <= size // 4:
        grid = Image.fromarray(rng.random((cells, cells), dtype=np.float32), 'F')
        total += np.asarray(grid.resize((size, size), Image.BILINEAR)) * cells ** .5
        weight += cells ** .5
        cells *= 2
    total /= weight
    return (total - total.min()) / (total.max() - total.min())


def art(folder, size):
    """Original procedural sources. Return the alpha-test coverage of the leaves at full size and in the near window."""
    y, x = np.mgrid[0:size, 0:size].astype(np.float32)
    # High-contrast checker, 64 squares across.
    period = size // 64
    checker = ((x // period + y // period) % 2).astype(bool)
    floor = np.where(checker[..., None], np.array([235, 230, 220], np.uint8), np.array([30, 35, 45], np.uint8))
    Image.fromarray(floor, 'RGB').save(folder / f'checker_{size}.png', compress_level=1)
    # Ripples: 32 bumps across, unit normals with +Y toward decreasing V.
    k = 2 * np.pi * 32 / size
    dx = .35 * np.cos(k * x) * np.sin(k * y)
    dy = .35 * np.sin(k * x) * np.cos(k * y)
    n = np.stack([-dx, dy, np.ones_like(dx)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    Image.fromarray(np.round((n + 1) * 127.5).astype(np.uint8), 'RGB').save(folder / f'ripple_{size}.png', compress_level=1)
    del n, dx, dy
    # Leaves: soft-edged clusters on a quarter of the texels. Plain averaging thins such sparse cutouts.
    value = noise(size, size)
    alpha = np.clip((value - np.quantile(value[::8, ::8], .75)) * 12 + .5, 0, 1)
    shade = (.75 + .25 * value)[..., None] * np.array([70, 150, 60], np.float32)
    leaves = np.concatenate([shade, alpha[..., None] * 255], -1).round().astype(np.uint8)
    Image.fromarray(leaves, 'RGBA').save(folder / f'leaves_{size}.png', compress_level=1)
    passed = leaves[..., 3] >= CUTOFF * 255
    return float(passed.mean()), float(passed[:80, :80].mean())


def glb(path, size):
    """Five quads and three materials. Near cards show an 80-texel window at one texel per pixel."""
    near = 80 / size
    quads = {
        # Ground: 400 x 200 units at y = 0, receding along -Z, with one checker tile per 4 units.
        'floor': ([(-200, 0, -1), (200, 0, -1), (200, 0, -201), (-200, 0, -201)], (0, 1, 0),
                  [(0, 0), (100, 0), (100, 50), (0, 50)], 0),
        'wall_near': (None, (0, 0, 1), near, 1), 'wall_far': (None, (0, 0, 1), 1, 1),
        'fence_near': (None, (0, 0, 1), near, 2), 'fence_far': (None, (0, 0, 1), 1, 2),
    }
    blob, views, accessors, meshes, nodes = bytearray(), [], [], [], []

    def add(data, kind, component, count, extra=None):
        views.append({'buffer': 0, 'byteOffset': len(blob), 'byteLength': len(data)})
        accessors.append({'bufferView': len(views) - 1, 'componentType': component, 'count': count, 'type': kind, **(extra or {})})
        blob.extend(data)
        blob.extend(b'\0' * (-len(blob) % 4))
        return len(accessors) - 1

    for name, (corners, normal, uv, material) in quads.items():
        if corners is None:
            corners = [(-.5, -.5, 0), (.5, -.5, 0), (.5, .5, 0), (-.5, .5, 0)]
            uv = [(0, uv), (uv, uv), (uv, 0), (0, 0)]
        position = add(struct.pack('<12f', *sum(corners, ())), 'VEC3', 5126, 4,
                       {'min': [min(c[i] for c in corners) for i in range(3)], 'max': [max(c[i] for c in corners) for i in range(3)]})
        normals = add(struct.pack('<12f', *normal * 4), 'VEC3', 5126, 4)
        coords = add(struct.pack('<8f', *sum(uv, ())), 'VEC2', 5126, 4)
        indices = add(struct.pack('<6H', 0, 1, 2, 0, 2, 3), 'SCALAR', 5123, 6)
        meshes.append({'name': name, 'primitives': [{'attributes': {'POSITION': position, 'NORMAL': normals, 'TEXCOORD_0': coords},
                                                     'indices': indices, 'material': material}]})
        nodes.append({'name': name, 'mesh': len(meshes) - 1})
    doc = {
        'asset': {'version': '2.0', 'generator': 'Mantis texture smoke test'},
        'scene': 0, 'scenes': [{'nodes': list(range(len(nodes)))}], 'nodes': nodes, 'meshes': meshes,
        'materials': [
            {'name': 'checker', 'pbrMetallicRoughness': {'baseColorTexture': {'index': 0}, 'metallicFactor': 0, 'roughnessFactor': 1}},
            {'name': 'ripple', 'normalTexture': {'index': 1},
             'pbrMetallicRoughness': {'baseColorFactor': [.6, .6, .6, 1], 'metallicFactor': 0, 'roughnessFactor': .6}},
            {'name': 'leaves', 'alphaMode': 'MASK', 'alphaCutoff': CUTOFF, 'doubleSided': True,
             'pbrMetallicRoughness': {'baseColorTexture': {'index': 2}, 'metallicFactor': 0, 'roughnessFactor': 1}}],
        'textures': [{'source': i} for i in range(3)],
        'images': [{'uri': f'{kind}_{size}.png'} for kind in ('checker', 'ripple', 'leaves')],
        'buffers': [{'byteLength': len(blob)}], 'bufferViews': views, 'accessors': accessors,
    }
    text = json.dumps(doc, separators=(',', ':')).encode()
    text += b' ' * (-len(text) % 4)
    path.write_bytes(struct.pack('<III', 0x46546C67, 2, 28 + len(text) + len(blob)) + struct.pack('<II', len(text), 0x4E4F534A)
                     + text + struct.pack('<II', len(blob), 0x004E4942) + bytes(blob))


def mantis(*args, cwd=None):
    cli = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
    result = subprocess.run(['dotnet', cli, *map(str, args)], cwd=cwd, capture_output=True, text=True, timeout=1800)
    if result.returncode != 0:
        raise SystemExit(f'mantis {" ".join(map(str, args))} failed:\n{result.stdout}\n{result.stderr}')
    return json.loads(result.stdout.strip().splitlines()[-1])


def project(folder, sizes, recipe):
    (folder / 'Art').mkdir(parents=True)
    (folder / 'Game.csproj').write_text('<Project/>')
    for size in sizes:
        glb(folder / f'Art/panel_{size}.glb', size)
    recipe['license'] = 'Procedural test art generated by tests/textures-smoke.py'
    (folder / 'Art/prepare.json').write_text(json.dumps(recipe, indent=2))
    return folder


def link(source, target):
    """Hard-link prepared files into a flat folder that the probes read. Symbolic links are refused by prepare."""
    target.mkdir()
    for file in source.iterdir():
        if file.suffix in ('.glb', '.mtex'):
            os.link(file, target / file.name)
    return target


def scenes(project_dir):
    """Map each source size to its GLB and texture files, from the verified preparation metadata."""
    metadata = json.loads((project_dir / 'Assets/Prepared/metadata.json').read_text())
    result = {}
    for source, scene in metadata['scenes'].items():
        size = int(source.split('_')[1].split('.')[0])
        result[size] = [scene['output'].split('/')[1], *(t.split('/')[1] for t in scene['textures'])]
    return result, metadata['textures']


def pixels(data):
    with Image.open(io.BytesIO(data) if isinstance(data, bytes) else data) as image:
        assert image.size == (320, 200), image.size
        return np.asarray(image.convert('RGB'), np.float32)


def box(image, area):
    x0, y0, x1, y1 = area
    return image[y0:y1, x0:x1]


def coverage(image, area):
    region = box(image, area)
    sky = (region[..., 2] > 200) & (region[..., 0] < 40) & (region[..., 1] < 40)
    return float(1 - sky.mean())


def luminance(region):
    return region @ np.array([.2126, .7152, .0722], np.float32)


def measure(cards, floor, iso, aliased):
    """Numbers that the checks and the evidence table use."""
    wall = luminance(box(cards, WALL_NEAR))
    # The horizon is row 100. Rows 102-108 lie 22 to 87 units away, rows 112-135 lie 5 to 14 units away.
    far, mid = luminance(floor[102:109]), luminance(floor[112:136])
    return {
        'fenceNear': coverage(cards, FENCE_NEAR), 'fenceFar': coverage(cards, FENCE_FAR),
        'wallRelief': float(wall.std()), 'wallNear': float(wall.mean()),
        'wallFar': float(luminance(box(cards, WALL_FAR)).mean()),
        'floorFarNoise': float(far.std(axis=1).mean()), 'floorFar': float(far.mean()),
        'floorMidContrast': float(mid.std(axis=1).mean()), 'floorMid': float(mid.mean()),
        'isoMidContrast': float(luminance(iso[112:136]).std(axis=1).mean()) if iso is not None else None,
        'aliasedFarNoise': float(luminance(aliased[102:109]).std(axis=1).mean()) if aliased is not None else None,
        'cards': cards, 'floor': floor,
    }


def frames(glb, variant, extras=True):
    result = [f'{glb},{variant},cards', f'{glb},{variant},floor']
    if extras:
        result += [f'{glb},{variant}+iso,floor', f'{glb},{variant}+aliased,floor']
    return result


def native(probe, folder, plan, env):
    """plan: list of (size, variant, files, extras). Returns measurements keyed by (size, variant)."""
    args = [str(folder)]
    for size, variant, files, extras in plan:
        args += frames(files[0], variant, extras)
    started = time.time()
    lines = subprocess.check_output(['dotnet', 'dist/Probe.dll', *args], cwd=probe, env=env, timeout=1800).splitlines()
    stats = [json.loads(line) for line in lines]
    result, at = {}, 0
    for size, variant, files, extras in plan:
        count = 4 if extras else 2
        shots = [pixels(probe / f'{i}.png') for i in range(at, at + count)]
        result[size, variant] = measure(*shots[:2], *(shots[2:] if extras else (None, None)))
        result[size, variant]['gpuBytes'] = stats[at]['bytes'] + stats[at + 1]['bytes']
        result[size, variant]['encoding'] = stats[at]['encoding']
        at += count
    print(f'SDL drew {at} frames from {folder.name} in {time.time() - started:.1f} s', flush=True)
    return result


def browser(probe, folder, plan):
    site = probe / 'dist/wwwroot'
    shutil.copytree(folder, site / folder.name, copy_function=os.link)
    requests = {f'{size}-{variant}': dict(folder=folder.name, files=files, frames=frames(files[0], variant, extras))
                for size, variant, files, extras in plan}
    started = time.time()
    answers = webgl(probe, 'textures', requests)
    shutil.rmtree(site / folder.name)
    result = {}
    for size, variant, files, extras in plan:
        answer = answers[f'{size}-{variant}']
        shots = [pixels(base64.b64decode(r['png'])) for r in answer['results']]
        result[size, variant] = measure(*shots[:2], *(shots[2:] if extras else (None, None)))
        result[size, variant]['gpuBytes'] = answer['results'][0]['bytes'] + answer['results'][1]['bytes']
        result[size, variant]['encoding'] = answer['results'][0]['encoding']
        result[size, variant]['formats'] = sorted({f for r in answer['results'] for f in r['formats']})
        result[size, variant]['generated'] = max(r['generated'] for r in answer['results'])
        result[size, variant]['features'] = answer['features']
    print(f'Web drew {sum(len(r["frames"]) for r in requests.values())} frames from {folder.name} '
          f'in {time.time() - started:.1f} s', flush=True)
    return result


def run(root):
    started = time.time()
    full = project(root / 'full-project', SIZES, {
        'scenes': {f'panel{size}': f'panel_{size}.glb' for size in SIZES},
        'textures': {'formats': ['bc'], 'anisotropy': 8},
        'targets': {'web': {'textures': {'formats': ['astc', 'bc'], 'anisotropy': 8}}},
    })
    reference = project(root / 'reference-project', REFERENCE, {
        'scenes': {f'panel{size}': f'panel_{size}.glb' for size in REFERENCE},
        'textures': {'formats': ['rgba8', 'etc2'], 'anisotropy': 8},
    })
    cover = {}
    for size in SIZES:
        cover[size] = art(full / 'Art', size)
        if size in REFERENCE:
            for kind in ('checker', 'ripple', 'leaves'):
                os.link(full / f'Art/{kind}_{size}.png', reference / f'Art/{kind}_{size}.png')
    print(f'Wrote procedural art in {time.time() - started:.1f} s', flush=True)

    reports = {}
    for name, folder, target in (('desktop', full, 'desktop'), ('reference', reference, 'universal')):
        began = time.time()
        reports[name] = mantis('prepare', '--project', folder, '--target', target)
        assert reports[name]['status'] == 'prepared' and len(reports[name]['textures']['encoded']) == 3 * len(
            SIZES if folder == full else REFERENCE), reports[name]
        print(f'Prepared {name} in {time.time() - began:.1f} s', flush=True)
        link(folder / 'Assets/Prepared', root / name)
    desktop_files, desktop_costs = scenes(full)
    reference_files, reference_costs = scenes(reference)

    # A second run reuses every texture. Changing only the web settings re-encodes nothing for desktop.
    again = mantis('prepare', '--project', full, '--target', 'desktop')
    assert again['cached'] and again['textures']['count'] == 9 and not again['textures']['encoded'], again
    began = time.time()
    reports['web'] = mantis('prepare', '--project', full, '--target', 'web')
    print(f'Prepared web in {time.time() - began:.1f} s', flush=True)
    assert not set(reports['web']['outputs']['reused']) & {f'Prepared/{f}' for f in sum(desktop_files.values(), [])}
    check = mantis('prepare', '--project', full, '--target', 'web', '--check')
    assert check['cached'] and check['textures']['diskBytes'] == reports['web']['textures']['diskBytes'], check
    link(full / 'Assets/Prepared', root / 'web')
    web_files, web_costs = scenes(full)

    env = dict(os.environ, XDG_RUNTIME_DIR=str(root))
    build(root / 'native', 'textures', web=False, game=True)
    sdl = native(root / 'native', root / 'desktop', [(s, 'bc', desktop_files[s], True) for s in SIZES], env)
    sdl |= native(root / 'native', root / 'reference',
                  [(s, v, reference_files[s], v == 'rgba8') for s in REFERENCE for v in ('rgba8', 'etc2', 'runtime')], env)
    build(root / 'browser', 'textures', web=True, game=True)
    gl = browser(root / 'browser', root / 'web', [(s, v, web_files[s], v == 'astc') for s in SIZES for v in ('astc', 'bc')])
    gl |= browser(root / 'browser', root / 'reference',
                  [(s, v, reference_files[s], v == 'rgba8') for s in REFERENCE for v in ('rgba8', 'etc2', 'runtime')])
    files = {('SDL', 'bc'): (desktop_files, desktop_costs), ('web', 'bc'): (web_files, web_costs),
             ('web', 'astc'): (web_files, web_costs)}
    for host in ('SDL', 'web'):
        for variant in ('rgba8', 'etc2'):
            files[host, variant] = (reference_files, reference_costs)
    return cover, sdl, gl, files, {'desktop': desktop_costs, 'web': web_costs, 'reference': reference_costs}


def expected_bytes(files, costs, encoding):
    """GPU bytes for the scene's textures in the encoding a host chose, from the preparation costs."""
    total = 0
    for name in files[1:]:
        cost = costs[f'Prepared/{name}']
        if encoding == 'rgba8':
            total += cost['fallbackGpuBytes']
            continue
        # Normal maps use the two-channel encoding of the same family.
        family = {'bc7': ('bc7', 'bc5'), 'astc4x4': ('astc4x4',), 'etc2-rgba8': ('etc2-rgba8', 'eac-rg11')}[encoding]
        total += next(f['gpuBytes'] for f in cost['formats'] if f['format'] in family)
    return total


def check(cover, sdl, gl, files):
    """Assertions over every frame. Return the number of checked frames."""
    for host, results in (('SDL', sdl), ('web', gl)):
        for (size, variant), m in results.items():
            name = f'{host} {size} {variant}'
            full, window = cover[size]
            # Near cutouts show the source window texel for texel. Distant cutouts keep their coverage.
            assert abs(m['fenceNear'] - window) < .03, (name, m['fenceNear'], window)
            if variant == 'runtime':
                assert m['fenceFar'] < .4 * full, (name, 'runtime mips should thin the leaves', m['fenceFar'])
            else:
                assert m['fenceFar'] > .75 * full, (name, 'prepared mips lost cutout coverage', m['fenceFar'], full)
            # Normal maps light the near wall unevenly. Far away they average to a flat, evenly lit wall.
            assert m['wallRelief'] > 10, (name, m['wallRelief'])
            assert abs(m['wallFar'] - 162) < 3, (name, m['wallFar'])
            # Mipmapped floors fade to the checker average at grazing distances instead of aliasing.
            assert m['floorFarNoise'] < 2 and abs(m['floorFar'] - 172.4) < 3, (name, m['floorFarNoise'], m['floorFar'])
            assert m['floorMidContrast'] > 8, (name, m['floorMidContrast'])
            if m['isoMidContrast'] is not None:
                assert m['floorMidContrast'] > 5 * m['isoMidContrast'] + 2, (name, 'anisotropic filtering', m)
                assert m['aliasedFarNoise'] > 40, (name, 'aliased reference', m['aliasedFarNoise'])
            # Compressed frames stay close to the lossless frames of the same size and host.
            reference = results.get((size, 'rgba8'))
            if reference is not None and variant != 'rgba8':
                for key in ('wallNear', 'floorMid'):
                    assert abs(m[key] - reference[key]) < 5, (name, key, m[key], reference[key])
                for key in ('cards', 'floor'):
                    assert np.abs(m[key] - reference[key]).mean() < 6, (name, key, np.abs(m[key] - reference[key]).mean())
            if variant != 'runtime':
                set_files, costs = files[host, variant]
                encoding = m.get('encoding') or {'bc': 'bc7', 'astc': 'astc4x4', 'etc2': 'etc2-rgba8'}.get(variant, 'rgba8')
                assert m['gpuBytes'] == expected_bytes(set_files[size], costs, encoding), (name, m['gpuBytes'], encoding)
            if host == 'web':
                # Live WebGPU textures show the chosen encoding. Prepared images arrive with every level,
                # so the GPU generates mips only for runtime pixels. BC and ASTC need the adapter feature.
                formats, generated = m['formats'], m['generated']
                feature = {'bc': 'texture-compression-bc', 'astc': 'texture-compression-astc'}.get(variant)
                if variant in ('astc', 'bc'):
                    compressed = m['encoding'] != 'rgba8'
                    assert compressed == (feature in m['features']), (name, m['encoding'], m['features'])
                    assert compressed == any(f.startswith(variant) for f in formats), (name, formats)
                if variant in ('astc', 'bc', 'etc2', 'rgba8'):
                    assert generated == 0, (name, formats, generated)
                elif variant == 'runtime':
                    assert generated > 0, (name, formats, generated)
    # Both hosts decode the same BC blocks the same way, and the lossless reference matches across hosts too.
    for key in set(sdl) & set(gl):
        a, b = sdl[key], gl[key]
        for metric in ('wallNear', 'floorMid', 'fenceNear', 'fenceFar'):
            assert abs(a[metric] - b[metric]) < (.01 if metric.startswith('fence') else 1.5), (key, metric, a[metric], b[metric])
    # The renderer samples no ETC2 formats on either host and decodes them on the CPU.
    assert all(results[s, 'etc2']['encoding'] == 'rgba8' for results in (sdl, gl) for s in REFERENCE)
    return len(sdl) + len(gl)


def table(costs):
    """Markdown cost table: one row per size, target and encoding, in megabytes."""
    rows = ['| Source | Target | Encoding | Disk MB | Download MB | GPU MB | RGBA8 fallback GPU MB |',
            '| --- | --- | --- | ---: | ---: | ---: | ---: |']
    for target, items in costs.items():
        by_size = {}
        for cost in items.values():
            by_size.setdefault(cost['width'], []).append(cost)
        for size, group in sorted(by_size.items()):
            disk = sum(c['diskBytes'] for c in group) / 1e6
            download = sum(c['downloadBytes'] for c in group) / 1e6
            fallback = sum(c['fallbackGpuBytes'] for c in group) / 1e6
            gpu = {}
            for c in group:
                for f in c['formats']:
                    family = {'bc5': 'bc7', 'eac-rg11': 'etc2-rgba8'}.get(f['format'], f['format'])
                    gpu[family] = gpu.get(family, 0) + f['gpuBytes'] / 1e6
            for family, value in gpu.items():
                label = {'bc7': 'BC7 + BC5 normals', 'astc4x4': 'ASTC 4x4', 'etc2-rgba8': 'ETC2 + EAC RG normals',
                         'rgba8': 'RGBA8'}[family]
                rows.append(f'| {size // 1024}K x3 | {target} | {label} | {disk:.1f} | {download:.1f} | {value:.1f} | {fallback:.1f} |')
    return '\n'.join(rows)


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, help='Keep captures and the cost table in a new directory.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-textures-') as temp:
        cover, sdl, gl, files, costs = run(Path(temp))
    for host, results in (('sdl', sdl), ('web', gl)):
        for key, m in results.items():
            print(host, *key, {k: (round(v, 3) if isinstance(v, float) else v) for k, v in m.items()
                               if k not in ('cards', 'floor')}, flush=True)
            if args.out:
                for view in ('cards', 'floor'):
                    Image.fromarray(m[view].astype(np.uint8)).save(args.out / f'{host}-{key[0]}-{key[1]}-{view}.png')
    frames_checked = check(cover, sdl, gl, files)
    costs_table = table(costs)
    print(costs_table)
    if args.out:
        (args.out / 'costs.md').write_text(costs_table + '\n')
    print(f'SDL and web passed {frames_checked} texture sets at 2K, 4K and 8K: cutout coverage, normal relief, '
          f'mipmapped and anisotropic floors, compressed against lossless frames and GPU bytes against the costs.')
