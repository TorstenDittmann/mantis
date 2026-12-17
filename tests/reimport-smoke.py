"""Exercise Blender reference checks and safe publication without installing Blender."""
import json
from pathlib import Path
import struct
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
from mantis_reimport import ReimportError, publish


def glb(doc, binary=b'vertices'):
    payload = json.dumps(doc, ensure_ascii=False).encode()
    payload += b' ' * (-len(payload) % 4)
    return (struct.pack('<4sIII4s', b'glTF', 2, 28 + len(payload) + len(binary), len(payload), b'JSON')
            + payload + struct.pack('<I4s', len(binary), b'BIN\0') + binary)


def split(data):
    length, = struct.unpack_from('<I', data, 12)
    return json.loads(data[20:20 + length]), data[28 + length:]


def model(rig=False):
    # Only the tables and references inspected by the exporter. Mantis validates geometry at prepare.
    doc = dict(asset=dict(version='2.0'), buffers=[dict(byteLength=8)], scene=0, scenes=[dict(nodes=[0])],
               nodes=[dict(name='Base', children=[1, 2]), dict(name='Shell', mesh=0),
                      dict(name='Tip', extras=dict(mantis_id='socket'))],
               meshes=[dict(primitives=[dict(material=0), dict(material=1)])],
               materials=[dict(name='Oak'), dict(name='Brass', extras=dict(mantis_id='trim'))])
    if rig:
        doc['nodes'][1]['skin'] = 0
        doc.update(skins=[dict(name='Arm', joints=[0, 2])],
                   animations=[dict(name='Open', extras=dict(mantis_id='lift'),
                                    channels=[dict(target=dict(node=2, path='rotation'))])])
    return doc


class ReimportTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.out = Path(folder.name) / 'part.glb'
        self.refs = self.out.with_suffix('.refs.json')

    def export(self, doc, *, rig=False, init=False, check=False):
        return publish(doc if isinstance(doc, bytes) else glb(doc), 'rig' if rig else 'scene',
                       self.out, init=init, check=check)

    def snapshot(self):
        return {p.name: (p.stat().st_ino, p.stat().st_mtime_ns, p.read_bytes()) for p in self.out.parent.iterdir()}

    def rejected(self, doc, status='blocked', **options):
        before = self.snapshot()
        with self.assertRaises(ReimportError) as error:
            self.export(doc, **options)
        self.assertEqual(status, error.exception.report['status'])
        self.assertEqual(before, self.snapshot())
        return error.exception.report.get('changes', [])

    def test_textured_scene_keeps_embedded_images_and_strips_private_properties(self):
        doc, binary = split((ROOT / 'samples/Threshold/Assets/courtyard.glb').read_bytes())
        self.assertTrue(doc['images'])
        doc['extras'] = {'private': 'secret'}
        doc['nodes'][0]['extras'] = {'mantis_id': 'casing', 'private': 'secret'}
        doc['meshes'][0]['primitives'][0]['extras'] = {'private': 'secret'}
        self.export(glb(doc, binary), init=True)
        clean, actual = split(self.out.read_bytes())
        self.assertEqual(binary, actual)
        self.assertEqual(doc['images'], clean['images'])
        self.assertNotIn('extras', json.dumps(clean))
        self.assertNotIn('secret', self.refs.read_text(encoding='utf-8'))
        self.assertIn('id:casing', json.loads(self.refs.read_bytes())['nodes'])

    def test_rig_table_order_and_geometry_edits_preserve_references(self):
        doc = model(True)
        self.export(doc, rig=True, init=True)
        baseline = self.refs.read_bytes()
        doc['nodes'][1], doc['nodes'][2] = doc['nodes'][2], doc['nodes'][1]
        doc['skins'][0]['joints'] = [1, 0]
        doc['animations'][0]['channels'][0]['target']['node'] = 1
        doc['meshes'][0]['primitives'].reverse()
        new = glb(doc, b'new data')
        self.assertEqual('exported', self.export(new, rig=True)['status'])
        self.assertEqual(baseline, self.refs.read_bytes())
        self.assertEqual(b'new data', split(self.out.read_bytes())[1])
        self.assertEqual('current', self.export(new, rig=True, check=True)['status'])

    def test_changed_bindings_block_both_check_and_export(self):
        doc = model(True)
        self.export(doc, rig=True, init=True)
        doc['nodes'][2]['name'] = 'Finger'
        doc['animations'][0]['name'] = 'Raise'
        doc['animations'][0]['channels'][0]['target']['node'] = 0
        doc['skins'][0]['name'] = 'NewArm'
        doc['materials'][0]['name'] = 'Cedar'
        doc['materials'][1]['name'] = 'Gold'
        doc['meshes'][0]['primitives'].pop()
        for check in (True, False):
            blocked = self.rejected(doc, rig=True, check=check)
            changes = {(c.get('id'), c['change']): c for c in blocked}
            for identity, old, new in [('socket', 'Tip', 'Finger'), ('lift', 'Open', 'Raise'), ('trim', 'Brass', 'Gold')]:
                change = changes['id:' + identity, 'renamed']
                self.assertEqual((old, new), (change['before'], change['after']))
            self.assertIn(('name:Oak', 'removed'), changes)
            self.assertIn(('name:Cedar', 'added'), changes)
            self.assertIn(('name:Shell', 'materials'), changes)
            self.assertIn(('id:lift', 'targets'), changes)
            self.assertIn((None, 'armature'), changes)

    def test_removed_socket_and_reparented_mesh_are_diagnosed(self):
        doc = model()
        self.export(doc, init=True)
        doc['nodes'][0]['children'] = [2]
        doc['nodes'][2]['children'] = [1]
        self.assertEqual('parent', self.rejected(doc)[0]['change'])
        doc = model()
        doc['nodes'][0]['children'] = [1]
        doc['nodes'].pop()
        self.assertEqual([dict(group='nodes', id='id:socket', change='removed', name='Tip')], self.rejected(doc))

    def test_initialization_and_dry_runs_never_clobber_files(self):
        doc = model()
        for options in ({}, {'check': True}, {'init': True, 'check': True}):
            with self.assertRaises(ValueError):
                self.export(doc, **options)
        self.assertEqual({}, self.snapshot())
        data = glb(doc)
        self.assertEqual('exported', self.export(data, init=True)['status'])
        before = self.snapshot()
        with self.assertRaises(ValueError):
            self.export(data, init=True)
        self.assertEqual('current', self.export(data, check=True)['status'])
        self.rejected(glb(doc, b'new data'), 'stale', check=True)
        self.assertEqual(before, self.snapshot())
        baseline = json.loads(self.refs.read_bytes())
        baseline['format'] = 'mantis.blender/999'
        self.refs.write_text(json.dumps(baseline), encoding='utf-8')
        before = self.snapshot()
        with self.assertRaises(ValueError):
            self.export(data)
        self.assertEqual(before, self.snapshot())

    def test_interrupted_initialization_can_resume_without_rewriting_reference(self):
        doc = model()
        self.export(doc, init=True)
        self.out.unlink()
        baseline = self.snapshot()
        with self.assertRaises(ValueError):
            self.export(doc, init=True)
        self.rejected(doc, 'stale', check=True)
        self.assertEqual(baseline, self.snapshot())
        self.assertEqual('exported', self.export(doc)['status'])
        self.assertEqual(baseline[self.refs.name], self.snapshot()[self.refs.name])

    def test_bad_envelopes_never_initialize(self):
        data = glb(model())
        for bad in (data[:12], data[:-1], b'xxxx' + data[4:], data.replace(b'JSON', b'junk'),
                    data.replace(b'BIN\0', b'junk'), glb(model(), b'abc')):
            with self.assertRaises(ValueError):
                self.export(bad, init=True)
        self.assertEqual({}, self.snapshot())

    def test_invalid_references_never_initialize(self):
        cases = [
            (('asset', 'version'), '1.0'), (('buffers', 0, 'byteLength'), 100),
            (('buffers', 0, 'uri'), 'mesh.bin'), (('images',), [dict(uri='image.png')]),
            (('nodes', 0, 'extras'), dict(mantis_id='socket')), (('nodes', 0, 'name'), 'Shell'),
            (('nodes', 2, 'extras'), dict(mantis_id='')), (('nodes', 1, 'mesh'), -1),
            (('nodes', 0, 'children'), [1]), (('nodes', 0, 'children'), [1, 3]),
            (('nodes', 2, 'children'), [0]), (('meshes', 0, 'primitives', 0, 'material'), -1),
            (('nodes', 1, 'skin'), -1), (('skins', 0, 'joints'), [0, 0]), (('skins', 0, 'name'), ''),
            (('skins', 0, 'joints'), [-1, 2]), (('animations', 0, 'channels', 0, 'target', 'node'), -1)
        ]
        for index, (key, replacement) in enumerate(cases):
            with self.subTest(key=key, replacement=replacement):
                self.out = self.out.parent / f'{index}.glb'
                doc = model(True)
                item = doc
                for field in key[:-1]:
                    item = item[field]
                item[key[-1]] = replacement
                with self.assertRaises(ValueError):
                    self.export(doc, rig=True, init=True)
                self.assertFalse(self.out.exists())
                self.assertFalse(self.out.with_suffix('.refs.json').exists())


if __name__ == '__main__':
    unittest.main()
