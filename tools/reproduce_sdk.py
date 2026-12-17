"""Pack a trusted Mantis revision twice in clean directories and compare the original packages."""
import argparse
from datetime import datetime
import hashlib
import json
import os
from pathlib import Path
import platform
import shutil
import struct
import subprocess
import tarfile
import tempfile
from xml.etree import ElementTree
from zipfile import ZipFile


ROOT = Path(__file__).resolve().parents[1]
TOOL = 'tools/net10.0/any/'
SDK = TOOL + 'sdk/'


def sha(data):
    return hashlib.sha256(data).hexdigest()


def pack(work, commit):
    tree = work / 'source'
    tree.mkdir(parents=True)
    archive = work / 'source.tar'
    subprocess.run(['git', 'archive', '--format=tar', '-o', archive, commit], cwd=ROOT, check=True)
    with tarfile.open(archive) as snapshot:
        snapshot.extractall(tree, filter='data')

    # The development tool only requires the SDK's reference packs. Keep restores offline.
    config = work / 'NuGet.Config'
    config.write_text('<configuration><packageSources><clear /></packageSources></configuration>')
    home = work / 'home'
    home.mkdir()
    env = {k: v for k, v in os.environ.items()
           if k.upper() in {'PATH', 'DOTNET_ROOT', 'SYSTEMROOT', 'WINDIR', 'COMSPEC', 'PATHEXT', 'LANG'}}
    env.update(HOME=str(home), USERPROFILE=str(home), DOTNET_CLI_HOME=str(home),
               NUGET_PACKAGES=str(work / 'cache'), DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1',
               DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='true', DOTNET_CLI_USE_MSBUILD_SERVER='0',
               MSBUILDDISABLENODEREUSE='1', DOTNET_PROCESSOR_COUNT='2')

    def dotnet(*args):
        result = subprocess.run(['dotnet', *args], cwd=tree, env=env, capture_output=True, text=True)
        if result.returncode:
            raise SystemExit(result.stdout + result.stderr)
        return result.stdout.strip()

    sdk = dotnet('--version')
    if not sdk.startswith('10.'):
        raise SystemExit(f'Expected .NET SDK 10, got {sdk}')
    print(f'Packing {commit[:12]} with .NET SDK {sdk} in {tree}', flush=True)
    output = work / 'feed'
    dotnet('pack', 'src/Mantis.Cli', '-c', 'Release', '-m:1', '-o', output,
           f'-p:RestoreConfigFile={config}', '-p:UseSharedCompilation=false',
           f'-p:SourceRevisionId={commit}', f'-p:PathMap={tree}=/_',
           '-p:Deterministic=true', '-p:DeterministicTimestamp=true')
    [package] = output.glob('*.nupkg')
    return package, sdk


def mask_dates(data, archive):
    # ZIP APPNOTE 4.3.7 and 4.3.12. Never reserialize the ZIP. Compare every byte
    # except the matching 4-byte DOS time/date in each pair of file headers.
    masked = bytearray(data)
    central = archive.start_dir
    for entry in archive.infolist():
        local = entry.header_offset
        if (data[local:local+4] != b'PK\x03\x04' or data[central:central+4] != b'PK\x01\x02'
                or struct.unpack_from('<I', data, central + 42)[0] != local
                or data[local+10:local+14] != data[central+12:central+16]):
            raise ValueError(f'Unexpected ZIP header pair for {entry.filename}')
        masked[local+10:local+14] = masked[central+12:central+16] = bytes(4)
        central += 46 + sum(struct.unpack_from('<HHH', data, central + 28))
    return masked


def inventory(package):
    with ZipFile(package) as archive:
        names = archive.namelist()
        if len(set(names)) != len(names):
            raise ValueError(f'Duplicate ZIP entry in {package}')
        members = {name: sha(archive.read(name)) for name in sorted(names)}
        payload = json.dumps(members, separators=(',', ':')).encode()
        data = package.read_bytes()
        dates = sorted({datetime(*entry.date_time).isoformat() for entry in archive.infolist()})
        return {'file': package.name, 'sha256': sha(data), 'zipDates': dates,
                'timestampMaskedSha256': sha(mask_dates(data, archive)),
                'payloadSha256': sha(payload), 'members': members}


def compare(first, second):
    a, b = inventory(first), inventory(second)
    left, right = a['members'], b['members']
    changed = {name: [left.get(name), right.get(name)] for name in sorted(left.keys() | right.keys())
               if left.get(name) != right.get(name)}
    with ZipFile(first) as x, ZipFile(second) as y:
        fields = ('date_time', 'external_attr', 'internal_attr', 'comment', 'extra',
                  'create_system', 'flag_bits', 'compress_type', 'compress_size')
        metadata = {field: sorted(name for name in left.keys() & right.keys()
                                  if getattr(x.getinfo(name), field) != getattr(y.getinfo(name), field))
                    for field in fields}
        same_name = a['file'] == b['file']
        identical = same_name and a['sha256'] == b['sha256']
        dates_only = (same_name and not identical and not changed and
                      a['timestampMaskedSha256'] == b['timestampMaskedSha256'])
        return {'identical': identical, 'timestampOnly': dates_only,
                'builds': [a, b], 'payloadChanges': changed,
                'zipOrderChanged': x.namelist() != y.namelist(), 'zipCommentChanged': x.comment != y.comment,
                'zipChanges': {k: v for k, v in metadata.items() if v}}


def notices(package, commit):
    with ZipFile(package) as archive:
        [manifest] = [n for n in archive.namelist() if n.endswith('.nuspec')]
        meta = ElementTree.fromstring(archive.read(manifest)).find('{*}metadata')
        license_bytes = subprocess.check_output(['git', 'show', f'{commit}:LICENSE'], cwd=ROOT)
        if meta.findtext('{*}license') != 'MIT' or archive.read(SDK + 'LICENSE') != license_bytes:
            raise ValueError('Expected MIT declaration and the exact license from the source revision.')
        deps = json.loads(archive.read(TOOL + 'mantis.deps.json'))['libraries']
        runtime = json.loads(archive.read(TOOL + 'mantis.runtimeconfig.json'))['runtimeOptions']
        sdl = ElementTree.fromstring(archive.read(SDK + 'src/Mantis.Sdl/Mantis.Sdl.csproj'))
        version = sdl.findtext('.//SdlVersion')
        refs = {p.attrib['Include']: p.attrib['Version'].replace('$(SdlVersion)', version)
                for p in sdl.iter('PackageReference')}

        def host_notices(host):
            project = SDK + f'templates/hosts/{host}/{host.title()}.csproj'
            copies = ElementTree.fromstring(archive.read(project)).iter('Copy')
            return [p.attrib['DestinationFiles'].removeprefix('$(PublishDir)/')
                    for p in copies if p.get('DestinationFiles', '').endswith('.txt')]

        links = [n.attrib['Link'] for n in sdl.iter('None') if n.get('Link', '').startswith('licenses/')]
        return {'packageId': meta.findtext('{*}id'), 'version': meta.findtext('{*}version'),
                'license': 'MIT', 'licensePath': SDK + 'LICENSE',
                'toolFramework': runtime['framework'],
                'toolDependencies': {name: dep['type'] for name, dep in deps.items()},
                'desktopExportPackages': refs,
                'desktopExportNotices': links + host_notices('desktop'),
                'webExportNotices': host_notices('web')}


def reproduce(revision, out):
    commit = subprocess.check_output(['git', 'rev-parse', '--verify', '--end-of-options',
                                      revision + '^{commit}'], cwd=ROOT, text=True).strip()
    out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='mantis-pack-') as directory:
        work = Path(directory).resolve()
        if ROOT in work.parents:
            raise SystemExit('Use a temporary directory outside the checkout.')
        first, sdk = pack(work / 'one', commit)
        second, other = pack(work / 'second-location', commit)
        if sdk != other:
            raise SystemExit(f'SDK changed between runs: {sdk} to {other}')
        report = dict(commit=commit, sdk=sdk, system=platform.system(), architecture=platform.machine(),
                      **compare(first, second))
        checksums = []
        for label, package, item in zip(('a', 'b'), (first, second), report['builds']):
            (out / label).mkdir()
            shutil.copyfile(package, out / label / package.name)
            checksums.append(f"{item['sha256']}  {label}/{package.name}\n")
        (out / 'SHA256SUMS').write_text(''.join(checksums))
        passed = report['identical'] or report['timestampOnly']
        if passed:
            report['notices'] = notices(first, commit)
        (out / 'report.json').write_text(json.dumps(report, indent=2, sort_keys=True) + '\n')
        if not passed:
            changes = ', '.join(report['payloadChanges']) or 'only the filename or ZIP container differs'
            raise SystemExit(f"Packages differ: {changes}. See {out / 'report.json'}")
        print(f"{commit} (.NET SDK {sdk})\n{''.join(checksums)}", end='')
        print('Only ZIP timestamps differ.' if report['timestampOnly'] else 'Both packages are byte-identical.')
        print(f"Payload SHA-256 {report['builds'][0]['payloadSha256']}\n{out / 'report.json'}")


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('revision', help='Trusted local Git commit or tag')
    parser.add_argument('output', type=Path, help='New directory for both packages, checksums and report')
    args = parser.parse_args()
    reproduce(args.revision, args.output)
