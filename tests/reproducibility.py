"""Exercise the SDK comparator without requiring a compiler."""
from pathlib import Path
import json
import sys
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile, ZipInfo

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
from reproduce_sdk import compare, reproduce


class Reproducibility(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)

    def package(self, label, items, year=2000):
        name = self.root / label / 'Mantis.nupkg'
        name.parent.mkdir()
        with ZipFile(name, 'w') as archive:
            for path, data in items:
                archive.writestr(ZipInfo(path, (year, 1, 1, 0, 0, 0)), data)
        return name

    def test_only_matching_timestamp_changes_are_allowed(self):
        entries = [('mantis.dll', b'abc'), ('sdk/LICENSE', b'MIT')]
        a = self.package('one', entries)
        self.assertTrue(compare(a, self.package('two', entries))['identical'])
        b = self.package('three', entries, 2001)
        diff = compare(a, b)
        self.assertFalse(diff['identical'])
        self.assertTrue(diff['timestampOnly'])
        self.assertEqual(['mantis.dll', 'sdk/LICENSE'], diff['zipChanges']['date_time'])
        self.assertEqual({}, diff['payloadChanges'])
        x, y = diff['builds']
        self.assertEqual(x['payloadSha256'], y['payloadSha256'])
        self.assertNotEqual(x['sha256'], y['sha256'])
        # Local header timestamp no longer matches its central directory entry.
        data = bytearray(b.read_bytes())
        data[10] ^= 1
        b.write_bytes(data)
        with self.assertRaisesRegex(ValueError, 'header pair'):
            compare(a, b)

    def test_container_differences_are_not_timestamp_only(self):
        entries = [('mantis.dll', b'abc'), ('sdk/LICENSE', b'MIT')]
        a = self.package('one', entries)
        diff = compare(a, self.package('two', reversed(entries), 2001))
        self.assertTrue(diff['zipOrderChanged'])
        self.assertFalse(diff['timestampOnly'])
        b = self.package('three', entries, 2001)
        b.write_bytes(b.read_bytes() + b'extra')
        self.assertFalse(compare(a, b)['timestampOnly'])

    def test_all_members_are_compared(self):
        names = ['mantis.dll', 'mantis.pdb', 'Mantis.nuspec', '_rels/.rels', 'sdk/Game.cs', 'sdk/LICENSE']
        a = self.package('one', [(name, b'old') for name in names] + [('removed', b'')])
        b = self.package('two', [(name, b'new') for name in names] + [('added', b'')])
        diff = compare(a, b)
        self.assertFalse(diff['identical'])
        self.assertEqual(set(names + ['removed', 'added']), diff['payloadChanges'].keys())
        self.assertIsNone(diff['payloadChanges']['added'][0])
        self.assertIsNone(diff['payloadChanges']['removed'][1])

    def test_duplicate_entries_are_rejected(self):
        with self.assertWarns(UserWarning):
            bad = self.package('invalid', [('mantis.dll', b'a'), ('mantis.dll', b'b')])
        with self.assertRaisesRegex(ValueError, 'Duplicate'):
            compare(bad, bad)

    def test_different_packages_fail_and_preserve_evidence(self):
        a = self.package('one', [('mantis.dll', b'a')])
        b = self.package('two', [('mantis.dll', b'b')])
        out = self.root / 'result'
        with patch('reproduce_sdk.pack', side_effect=[(a, '10.0.100'), (b, '10.0.100')]):
            with self.assertRaisesRegex(SystemExit, 'mantis.dll'):
                reproduce('HEAD', out)
        self.assertEqual((out / 'a/Mantis.nupkg').read_bytes(), a.read_bytes())
        self.assertEqual((out / 'b/Mantis.nupkg').read_bytes(), b.read_bytes())
        self.assertIn('mantis.dll', json.loads((out / 'report.json').read_bytes())['payloadChanges'])


if __name__ == '__main__':
    unittest.main()
