"""Package a verified, unsigned Mantis SDK with instructions from its source revision."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
from zipfile import ZipFile, ZipInfo

from release_tag import VERSION

ROOT = Path(__file__).resolve().parents[1]


def sha(data):
    return hashlib.sha256(data).hexdigest()


def build(rebuild, destination, *, tag=None, commit=None):
    report = json.loads((rebuild / 'report.json').read_bytes())
    revision = report['commit']
    version = report['notices']['version']
    if not re.fullmatch(r'[0-9a-f]{40}', revision) or not VERSION.fullmatch(version):
        raise ValueError('Expected an SDK rebuild from a Git commit.')
    if tag is not None and tag != 'v' + version:
        raise ValueError('The built package version does not match the release tag.')
    if commit is not None and commit != revision:
        raise ValueError('The rebuild comes from a different commit.')
    package = f'Mantis.Cli.Local.{version}.nupkg'
    release = report['release']
    data = (rebuild / 'release' / package).read_bytes()
    if (release['file'] != package or release['sha256'] != sha(data)
            or report['notices']['license'] != 'MIT' or not (report['identical'] or report['timestampOnly'])
            or (rebuild / 'release/SHA256SUMS').read_bytes() != f'{sha(data)}  {package}\n'.encode()):
        raise ValueError('The distribution package does not match the verified rebuild.')

    def source(path):
        return subprocess.check_output(['git', 'show', f'{revision}:{path}'], cwd=ROOT)

    files = {'packages/' + package: data, 'LICENSE': source('LICENSE'), 'global.json': source('global.json'),
             'README.md': source('docs/beta-start.md'), 'beta-compatibility.md': source('docs/beta-compatibility.md'),
             'beta-feedback.md': source('docs/beta-feedback.md'),
             'build.json': (json.dumps(dict(commit=revision, sdk=report['sdk'], notices=report['notices'],
                                             package=release), indent=2, sort_keys=True) + '\n').encode()}
    pin = re.compile(rb'--version ' + re.escape(version.encode()) + rb'(?=\s|$)')
    if (not pin.search(files['README.md']) or not pin.search(files['beta-compatibility.md'])
            or f'Mantis-{version}.zip.sha256'.encode() not in files['README.md']):
        raise ValueError('The install instructions do not reference this package version.')
    files['SHA256SUMS'] = ''.join(f'{sha(b)}  {name}\n' for name, b in sorted(files.items())).encode()
    destination.mkdir(parents=True, exist_ok=True)
    name = 'Mantis-' + version
    path = destination / (name + '.zip')
    checksum = path.with_suffix('.zip.sha256')
    if checksum.exists():
        raise FileExistsError(checksum)
    # A .nupkg is itself compressed. Store each member with fixed dates and modes.
    with ZipFile(path, 'x') as bundle:
        for member, value in sorted(files.items()):
            entry = ZipInfo(name + '/' + member)
            entry.create_system = 3
            entry.external_attr = 0o100644 << 16
            bundle.writestr(entry, value)
    with ZipFile(path) as bundle:
        if any(bundle.read(name + '/' + key) != data for key, data in files.items()):
            raise ValueError('SDK archive verification failed.')
    checksum.write_bytes(f'{sha(path.read_bytes())}  {path.name}\n'.encode())
    print(checksum.read_text().strip())


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('rebuild', type=Path, help='Directory created by reproduce_sdk.py --emit-release')
    parser.add_argument('destination', type=Path, help='Directory for the ZIP and checksum')
    parser.add_argument('--tag', help='Require the rebuilt version to match this release tag')
    parser.add_argument('--commit', help='Require the rebuild to match this full commit ID')
    args = parser.parse_args()
    build(args.rebuild, args.destination, tag=args.tag, commit=args.commit)
