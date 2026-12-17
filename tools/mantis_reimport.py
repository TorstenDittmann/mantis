"""Compare Blender bindings by identity before replacing an Art source. Pure Python, no bpy."""
import hashlib
import json
import os
from pathlib import Path
import struct
import tempfile


FORMAT = 'mantis.blender/1'


class ReimportError(ValueError):
    def __init__(self, report):
        self.report = report
        super().__init__(report['error'])


def _references(doc, kind):
    """Keep bindings stable when Blender renumbers tables, reorders joints or splits primitives."""
    def lookup(items, number):
        if type(number) is not int or not 0 <= number < len(items):
            raise ValueError(f'Invalid Blender reference index {number!r}.')
        return items[number]

    nodes = doc['nodes']
    scenes = doc['scenes']
    if len(scenes) != 1 or not nodes:
        raise ValueError('Export one active scene containing mesh objects.')
    pending = list(lookup(scenes, doc.get('scene', 0))['nodes'])
    active = set()
    while pending:
        i = pending.pop()
        node = lookup(nodes, i)
        if i in active:
            raise ValueError('Cycle or repeated node in Blender scene.')
        active.add(i)
        pending.extend(node.get('children', []))
    if len(active) != len(nodes):
        raise ValueError('Found unreachable Blender nodes.')

    joints = set()
    skins = doc.get('skins', [])
    if kind == 'rig':
        if len(skins) != 1 or sum('skin' in n for n in nodes) != 1:
            raise ValueError('Export a single armature with one skinned mesh.')
        skin = skins[0]
        if not skin.get('name'):
            raise ValueError('Name the armature before exporting.')
        for joint in skin['joints']:
            lookup(nodes, joint)
            if joint in joints:
                raise ValueError('Duplicate rig joint.')
            joints.add(joint)
        if not joints or any('mesh' in n and 'skin' not in n for n in nodes):
            raise ValueError('The rig needs joints and exactly one skinned mesh.')
    elif kind != 'scene' or skins or doc.get('animations'):
        raise ValueError('Expected a static scene or a single rig.')
    result = {'format': FORMAT, 'kind': kind, 'nodes': {}, 'materials': {}, 'clips': {}}

    def table(group, items):
        identities = []
        names = set()
        for item in items:
            name = item.get('name')
            if not isinstance(name, str) or not name.strip() or name in names:
                raise ValueError(f'Expected unique nonempty names in {group}. Found {name!r}.')
            names.add(name)
            # Blender custom properties are optional. A fallback name cannot identify a rename.
            tag = item.get('extras', {}).get('mantis_id')
            if tag is None:
                identity = 'name:' + name
            elif isinstance(tag, str) and tag.strip():
                identity = 'id:' + tag
            else:
                raise ValueError(f'Expected a nonempty string mantis_id on {name!r}.')
            if identity in result[group]:
                raise ValueError(f'Duplicate mantis_id on {name!r} in {group}.')
            result[group][identity] = {'name': name}
            identities.append(identity)
        return identities

    node_ids = table('nodes', nodes)
    material_ids = table('materials', doc.get('materials', []))
    clips = doc.get('animations', [])
    clip_ids = table('clips', clips)
    parents = {}
    for index, node in enumerate(nodes):
        for child in node.get('children', []):
            parents[child] = node_ids[index]
    for index, node in enumerate(nodes):
        ref = result['nodes'][node_ids[index]]
        ref['parent'] = parents.get(index)
        ref['role'] = 'joint' if index in joints else 'transform'
        if 'mesh' in node:
            ref['role'] = 'skinned' if 'skin' in node else 'mesh'
            if 'skin' in node:
                lookup(skins, node['skin'])
            primitives = lookup(doc['meshes'], node['mesh'])['primitives']
            ref['materials'] = sorted({lookup(material_ids, p['material']) for p in primitives if 'material' in p})
    for identity, clip in zip(clip_ids, clips):
        targets = [c['target'] for c in clip['channels']]
        result['clips'][identity]['targets'] = sorted(
            [lookup(node_ids, t['node']), t['path']] for t in targets)
    if skins:
        result['armature'] = skins[0]['name']
    return result


def _changes(old, new):
    if old.get('format') != FORMAT or old.get('kind') != new['kind']:
        raise ValueError('Reference file has a different version or asset kind.')
    changes = []
    for group in ('nodes', 'materials', 'clips'):
        previous, current = old[group], new[group]
        for key in sorted(previous.keys() | current.keys()):
            a, b = previous.get(key), current.get(key)
            where = {'group': group, 'id': key}
            if a is None or b is None:
                changes.append(dict(where, change='added' if a is None else 'removed', name=(a or b)['name']))
                continue
            if a['name'] != b['name']:
                changes.append(dict(where, change='renamed', before=a['name'], after=b['name']))
            for field in sorted((a.keys() | b.keys()) - {'name'}):
                if a.get(field) != b.get(field):
                    changes.append(dict(where, change=field, before=a.get(field), after=b.get(field)))
    if old.get('armature') != new.get('armature'):
        changes.append(dict(group='rig', change='armature', before=old.get('armature'), after=new.get('armature')))
    return changes


def _strip_extras(value):
    # The exporter needs custom properties for identity. None of the author's private
    # metadata should travel with the playable game, including extras on nested objects.
    if isinstance(value, list):
        for item in value:
            _strip_extras(item)
    elif isinstance(value, dict):
        value.pop('extras', None)
        for child in value.values():
            _strip_extras(child)


def _prepare(data, kind):
    if len(data) < 28 or len(data) > 128 * 1024 * 1024:
        raise ValueError('Expected a Blender GLB up to 128 MiB.')
    magic, version, length, size, tag = struct.unpack_from('<4sIII4s', data)
    if (magic, version, length, tag) != (b'glTF', 2, len(data), b'JSON') or size % 4 or size + 28 > length:
        raise ValueError('Invalid Blender GLB header.')
    bin_size, tag = struct.unpack_from('<I4s', data, 20 + size)
    if tag != b'BIN\0' or bin_size + size + 28 != length or not bin_size or bin_size % 4:
        raise ValueError('Expected one embedded Blender geometry buffer.')
    doc = json.loads(data[20:20 + size])
    buffers = doc.get('buffers', [])
    if doc.get('asset', {}).get('version') != '2.0' or len(buffers) != 1:
        raise ValueError('Expected glTF 2.0 with one embedded buffer.')
    used = buffers[0].get('byteLength')
    if type(used) is not int or used <= 0 or not 0 <= bin_size - used <= 3:
        raise ValueError('Invalid GLB buffer length.')
    if any('uri' in obj for group in ('images', 'buffers') for obj in doc.get(group, [])):
        raise ValueError('Use embedded buffers and textures.')
    references = _references(doc, kind)
    _strip_extras(doc)
    payload = json.dumps(doc, ensure_ascii=False, separators=(',', ':'), allow_nan=False).encode()
    payload += b' ' * (-len(payload) % 4)
    header = struct.pack('<4sIII4s', magic, version, 28 + len(payload) + bin_size, len(payload), b'JSON')
    return header + payload + data[20 + size:], references


def _write(path, content, *, create=False):
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as stream:
        temp = Path(stream.name)
        try:
            stream.write(content)
            stream.close()
            if create:
                os.link(temp, path)
            else:
                os.replace(temp, path)
        finally:
            temp.unlink(missing_ok=True)


def publish(data: bytes, kind: str, out: Path, *, init: bool, check: bool) -> dict:
    """Create a reference contract once, then require matching bindings on every export."""
    sidecar = out.with_suffix('.refs.json')
    if out.suffix.lower() != '.glb' or out.is_symlink() or sidecar.is_symlink() or (init and check):
        raise ValueError('Use a regular .glb destination and choose at most one mode.')
    if init and (sidecar.exists() or out.exists()):
        raise ValueError('Initialization requires a fresh GLB and reference path.')
    if not init and not sidecar.is_file():
        raise ValueError(f'Missing {sidecar.name}. Use --init for the first export.')
    content, refs = _prepare(data, kind)
    result = dict(kind=kind, file=out.name, references=sidecar.name, sha256=hashlib.sha256(content).hexdigest(),
                  nodes=len(refs['nodes']), materials=len(refs['materials']), clips=len(refs['clips']))
    if init:
        out.parent.mkdir(parents=True, exist_ok=True)
        # If interrupted here the next normal export can finish writing the missing GLB.
        _write(sidecar, (json.dumps(refs, indent=2, sort_keys=True, ensure_ascii=False) + '\n').encode(), create=True)
    else:
        baseline = json.loads(sidecar.read_text(encoding='utf-8'))
        changes = _changes(baseline, refs)
        if changes:
            raise ReimportError(dict(result, status='blocked', changes=changes,
                                     error='Blender references changed. Review the bindings before reimport.'))
    if out.exists() and out.read_bytes() == content:
        return dict(result, status='current')
    if check:
        raise ReimportError(dict(result, status='stale', error='Exported GLB differs from the Blender source.'))
    _write(out, content, create=init)
    return dict(result, status='exported')
