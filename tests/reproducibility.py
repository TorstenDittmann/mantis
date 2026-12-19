"""Exercise the SDK comparator without requiring a compiler."""
from contextlib import redirect_stdout
from io import StringIO
from pathlib import Path
import json
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile, ZipInfo

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
from reproduce_sdk import compare, reproduce, sha, TOOL, SDK, ROOT


class Reproducibility(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)

    def package(self, label, items, year=2000, filename='Mantis.nupkg'):
        name = self.root / label / filename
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
                reproduce('HEAD', out, emit_release=True)
        self.assertFalse((out / 'release').exists())
        self.assertEqual((out / 'a/Mantis.nupkg').read_bytes(), a.read_bytes())
        self.assertEqual((out / 'b/Mantis.nupkg').read_bytes(), b.read_bytes())
        self.assertIn('mantis.dll', json.loads((out / 'report.json').read_bytes())['payloadChanges'])

    def sdk(self, label, year=2000, *, extra=(), package_id='Mantis.Cli.Local', commit=None, dll=b'program'):
        revision = commit or subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip()
        manifest = f'''<package xmlns="urn:test"><metadata>
            <id>{package_id}</id><version>1.2.3-dev.4</version><license>MIT</license>
            <repository type="git" commit="{revision}"/>
            <packageTypes><packageType name="DotnetTool"/></packageTypes></metadata></package>'''
        settings = '''<DotNetCliTool><Commands>
            <Command Name="mantis" EntryPoint="mantis.dll" Runner="dotnet"/></Commands></DotNetCliTool>'''
        files = [('Mantis.Cli.Local.nuspec', manifest), (TOOL + 'mantis.dll', dll),
                 (TOOL + 'DotnetToolSettings.xml', settings),
                 (TOOL + 'mantis.deps.json', '{"libraries":{}}'),
                 (TOOL + 'mantis.runtimeconfig.json', '{"runtimeOptions":{"framework":{}}}'),
                 (SDK + 'LICENSE', subprocess.check_output(['git', 'show', 'HEAD:LICENSE'], cwd=ROOT)),
                 (SDK + 'src/Mantis.Native/Mantis.Native.csproj', '<Project/>'),
                 (SDK + 'templates/hosts/desktop/Desktop.csproj', '<Project/>'),
                 (SDK + 'templates/hosts/web/Web.csproj', '<Project/>'), *extra]
        return self.package(label, files, year, 'Mantis.Cli.Local.1.2.3-dev.4.nupkg')

    def build(self, first, second, directory='out', emit=True):
        out = self.root / directory
        with patch('reproduce_sdk.pack', side_effect=[(first, '10.0.100'), (second, '10.0.100')]), \
                redirect_stdout(StringIO()):
            reproduce('HEAD', out, emit_release=emit)
        return out

    def test_release_converges_to_one_valid_date_without_altering_evidence(self):
        a, b = self.sdk('one', 2001), self.sdk('two', 2026)
        self.assertFalse((self.build(a, b, 'plain', emit=False) / 'release').exists())
        out = self.build(a, b)
        release = out / 'release' / a.name
        self.assertEqual((out / 'a' / a.name).read_bytes(), a.read_bytes())
        self.assertEqual((out / 'b' / b.name).read_bytes(), b.read_bytes())
        # A separate ZIP producer using the canonical date should give exactly these bytes.
        self.assertEqual(self.sdk('reference', 2000).read_bytes(), release.read_bytes())
        report = json.loads((out / 'report.json').read_bytes())
        self.assertTrue(report['timestampOnly'])
        self.assertFalse(report['identical'])
        self.assertEqual(['2000-01-01T00:00:00'], report['release']['zipDates'])
        for original in report['builds']:
            for k in ('payloadSha256', 'timestampMaskedSha256'):
                self.assertEqual(original[k], report['release'][k])
        digest = sha(release.read_bytes())
        self.assertEqual(digest, report['release']['sha256'])
        self.assertEqual(f'{digest}  {a.name}\n', (release.parent / 'SHA256SUMS').read_text())
        self.assertIn(f'{digest}  release/{a.name}\n', (out / 'SHA256SUMS').read_text())
        again = self.build(release, release, 'second-run')
        self.assertEqual(release.read_bytes(), (again / 'release' / a.name).read_bytes())

    def test_release_rejects_signed_foreign_or_ambiguous_archives_and_keeps_raw_files(self):
        for label, kwargs in [('signed', {'extra': [('.Signature.p7s', b'signature')]}),
                              ('wrong-id', {'package_id': 'Other.Tool'}),
                              ('wrong-commit', {'commit': '0' * 40}),
                              ('ambiguous', {'extra': [(TOOL + 'Mantis.dll', b'other')]})]:
            with self.subTest(label=label):
                archive = self.sdk('source-' + label, **kwargs)
                with self.assertRaises(ValueError):
                    self.build(archive, archive, label)
                out = self.root / label
                self.assertFalse((out / 'release').exists())
                self.assertEqual(archive.read_bytes(), (out / 'a' / archive.name).read_bytes())
                self.assertIn('validationError', json.loads((out / 'report.json').read_bytes()))

    def test_matching_but_incorrect_rewrites_cannot_publish_a_changed_member(self):
        a, b = self.sdk('one', 2001), self.sdk('two', 2026)
        wrong = self.sdk('wrong', dll=b'changed').read_bytes()
        with patch('reproduce_sdk.release_bytes', return_value=wrong):
            with self.assertRaisesRegex(ValueError, 'Release verification failed'):
                self.build(a, b)
        self.assertFalse((self.root / 'out/release').exists())

    def test_verification_requires_exact_bytes_and_filename_and_diagnoses_mismatch(self):
        a, b = self.sdk('one', 2002), self.sdk('two', 2003)
        feed = self.build(a, b) / 'release'

        def check(candidate, expected):
            result = subprocess.run([sys.executable, '-B', ROOT / 'tools/reproduce_sdk.py', '--verify',
                                     feed, candidate], capture_output=True, text=True)
            self.assertEqual(result.returncode, expected, result.stdout + result.stderr)
            return json.loads(result.stdout) if expected != 2 else result.stderr

        valid = self.sdk('valid')
        self.assertEqual('verified', check(valid, 0)['status'])
        self.assertTrue(check(a, 1)['timestampOnly'])
        changed = self.sdk('changed', dll=b'changed')
        self.assertIn(TOOL + 'mantis.dll', check(changed, 1)['payloadChanges'])
        changed.write_bytes(b'truncated')
        self.assertIn('diagnosticError', check(changed, 1))
        renamed = valid.rename(valid.with_name('renamed.nupkg'))
        mismatch = check(renamed, 1)
        self.assertEqual(mismatch['expectedSha256'], mismatch['actualSha256'])
        self.assertNotEqual(mismatch['expectedFile'], mismatch['actualFile'])
        (feed / 'SHA256SUMS').write_text('wrong\n')
        self.assertIn('SHA256SUMS', check(a, 2))


if __name__ == '__main__':
    unittest.main()
