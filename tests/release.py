"""Exercise the workflow's shell steps without a token, a remote tag or a real release."""
from hashlib import sha256
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch
from zipfile import ZipFile

import yaml

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / 'tools'))
from beta_kit import build
from release_tag import release_tag

WORKFLOW = yaml.load((ROOT / '.github/workflows/release.yml').read_text(), Loader=yaml.BaseLoader)
JOBS = WORKFLOW['jobs']
COMMIT = 'a' * 40


class ReleaseTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.project = self.root / 'Tool.csproj'
        self.calls = self.root / 'created'
        # Use a stub even on systems where gh is installed. Never inherit credentials.
        gh = self.root / 'gh'
        gh.write_text("""#!/bin/bash
set -eu
case "$1 $2" in
    "api repos/owner/mantis/commits/refs/tags/$TAG") echo "$TARGET" ;;
    "release view") test "$EXISTS" = yes ;;
    "release create") shift 2; printf '%s\\n' "$@" > created ;;
    *) exit 2 ;;
esac
""")
        gh.chmod(0o755)

    def check_version(self, version, tag):
        self.project.write_text(f'<Project><PropertyGroup><Version>{version}</Version></PropertyGroup></Project>')
        return release_tag(self.project, tag)

    def test_tag_must_match_one_canonical_version(self):
        for version in ('0.4.0-beta.1', '1.0.0-rc.2', '1.0.0'):
            self.assertEqual('v' + version, self.check_version(version, 'v' + version))
        for tag in ('0.4.0-beta.1', 'v0.4.0', 'v0.4.0-beta.2', 'v0.4.0-beta.1\nextra=value'):
            with self.subTest(tag=tag), self.assertRaises(ValueError):
                self.check_version('0.4.0-beta.1', tag)
        for version in ('01.2.3', '1.2', '1.2.3-beta.01', '1.2.3-dev.4', '1.2.3+build', '1.2.3/other'):
            with self.subTest(version=version), self.assertRaises(ValueError):
                self.check_version(version, 'v' + version)

    def test_only_tag_creation_can_publish(self):
        self.assertEqual(['v*'], WORKFLOW['on']['push']['tags'])
        self.assertEqual({'contents': 'read'}, WORKFLOW['permissions'])
        publish = JOBS['publish']
        self.assertEqual(['publish'], [job for job, spec in JOBS.items()
                                       if spec.get('permissions', {}).get('contents') == 'write'])
        self.assertIn("github.event_name == 'push'", publish['if'])
        self.assertIn("github.ref_type == 'tag'", publish['if'])
        self.assertIn('github.event.created', publish['if'])
        self.assertIn('!github.event.forced', publish['if'])
        self.assertIn('!github.event.deleted', publish['if'])
        self.assertIn('verify', publish['needs'])
        self.assertTrue({'headless', 'visuals'} <= set(JOBS['verify']['needs']))
        for job in ('verify', 'publish'):
            self.assertEqual('${{ needs.headless.outputs.kit-id }}', JOBS[job]['steps'][0]['with']['artifact-ids'])

    def fixture(self, version):
        feed = self.root / 'release'
        feed.mkdir()
        package = f'Mantis.Cli.Local.{version}.nupkg'
        payload = b'fixture'
        digest = sha256(payload).hexdigest()
        (feed / package).write_bytes(payload)
        (feed / 'SHA256SUMS').write_text(f'{digest}  {package}\n')
        report = dict(commit=COMMIT, sdk='10.0.405', identical=True,
                      notices=dict(version=version, license='MIT'),
                      release=dict(file=package, sha256=digest))
        (self.root / 'report.json').write_text(json.dumps(report))
        return f'Mantis-{version}.zip'

    def test_rejects_rebuild_from_another_version_or_commit(self):
        self.fixture('0.4.0-beta.1')
        for tag, commit in [('v0.4.0', COMMIT), ('v0.4.0-beta.1', 'b' * 40)]:
            with self.subTest(tag=tag), self.assertRaises(ValueError):
                build(self.root, self.root, tag=tag, commit=commit)

    def kit(self, version):
        archive = self.fixture(version)
        guide = f'{archive}.sha256\ninstall --version {version}\nupdate --version {version} --allow-downgrade'
        with patch('beta_kit.subprocess.check_output', return_value=guide.encode()):
            build(self.root, self.root, tag='v' + version, commit=COMMIT)
        with ZipFile(self.root / archive) as bundle:
            self.assertEqual(COMMIT, json.loads(bundle.read(f'Mantis-{version}/build.json'))['commit'])
        return archive

    def step(self, job, archive, *, target=COMMIT, exists='no', digest=None, success=True):
        tag = 'v' + archive.removeprefix('Mantis-').removesuffix('.zip')
        env = dict(PATH=f'{self.root}:/usr/bin:/bin', GH_REPO='owner/mantis', GITHUB_SHA=COMMIT,
                   GITHUB_REF_NAME=tag, TAG=tag, TARGET=target, EXISTS=exists,
                   GITHUB_STEP_SUMMARY=str(self.root / 'summary'),
                   SHA256=digest or sha256((self.root / archive).read_bytes()).hexdigest())
        result = subprocess.run(['/bin/bash', '-eo', 'pipefail', '-c', JOBS[job]['steps'][-1]['run']],
                                env=env, cwd=self.root, capture_output=True, text=True, timeout=10)
        self.assertEqual(success, result.returncode == 0, result)
        self.assertEqual(success and job == 'publish', self.calls.exists(), result)

    def check_release(self, version, flags):
        archive = self.kit(version)
        self.step('verify', archive)
        self.step('publish', archive)
        args = self.calls.read_text().splitlines()
        self.assertEqual(['v' + version, '--verify-tag', '--generate-notes', '--title',
                          'Mantis ' + version, *flags, archive, archive + '.sha256'], args)

    def test_beta_prerelease_with_generated_notes(self):
        self.check_release('0.4.0-beta.1', ['--prerelease', '--latest=false'])

    def test_stable_release_with_generated_notes(self):
        self.check_release('1.0.0', [])

    def test_moved_tag_existing_release_and_corruption_stop_publication(self):
        archive = self.kit('0.4.0-beta.1')
        self.step('publish', archive, target='b' * 40, success=False)
        self.step('publish', archive, exists='yes', success=False)
        expected = sha256((self.root / archive).read_bytes()).hexdigest()
        (self.root / archive).write_bytes(b'changed')
        for job in ('verify', 'publish'):
            self.step(job, archive, digest=expected, success=False)
        (self.root / (archive + '.sha256')).write_text(f'{sha256(b"changed").hexdigest()}  {archive}\n')
        self.step('publish', archive, digest=expected, success=False)


if __name__ == '__main__':
    unittest.main()
