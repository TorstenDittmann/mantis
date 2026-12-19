"""Compare two clean Mantis SDK builds, optionally emit a normalized release, or verify a package."""
import argparse
from datetime import datetime
import hashlib
from io import BytesIO
import json
import os
from pathlib import Path
import platform
import re
import shutil
import struct
import subprocess
import tarfile
import tempfile
from xml.etree import ElementTree
from zipfile import BadZipFile, ZipFile
import zlib


ROOT = Path(__file__).resolve().parents[1]
TOOL = 'tools/net11.0/any/'
SDK = TOOL + 'sdk/'
PACKAGE_ID = 'Mantis.Cli.Local'
# A valid DOS date, 2000-01-01 00:00:00. Four zero bytes are only useful for comparison.
RELEASE_STAMP = struct.pack('<HH', 0, (2000 - 1980) << 9 | 1 << 5 | 1)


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
    if not sdk.startswith('11.'):
        raise SystemExit(f'Expected .NET SDK 11, got {sdk}')
    print(f'Packing {commit[:12]} with .NET SDK {sdk} in {tree}', flush=True)
    output = work / 'feed'
    dotnet('pack', 'src/Mantis.Cli', '-c', 'Release', '-m:1', '-o', output,
           f'-p:RestoreConfigFile={config}', '-p:UseSharedCompilation=false',
           f'-p:SourceRevisionId={commit}', f'-p:PathMap={tree}=/_',
           '-p:Deterministic=true', '-p:DeterministicTimestamp=true')
    [package] = output.glob('*.nupkg')
    return package, sdk


def mask_dates(data, archive, stamp=bytes(4)):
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
        masked[local+10:local+14] = masked[central+12:central+16] = stamp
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
        # The desktop host's package references and redistributed license files. Mantis.Gpu carries wgpu-native.
        names = set(archive.namelist())
        projects = [ElementTree.fromstring(archive.read(SDK + path)) for path in
                    ('src/Mantis.Native/Mantis.Native.csproj', 'src/Mantis.Platform/Mantis.Platform.csproj',
                     'src/Mantis.Gpu/Mantis.Gpu.csproj') if SDK + path in names]
        refs = {p.attrib['Include']: p.attrib['Version'] for project in projects for p in project.iter('PackageReference')}

        def host_notices(host):
            project = SDK + f'templates/hosts/{host}/{host.title()}.csproj'
            copies = ElementTree.fromstring(archive.read(project)).iter('Copy')
            return [p.attrib['DestinationFiles'].removeprefix('$(PublishDir)/')
                    for p in copies if p.get('DestinationFiles', '').endswith('.txt')]

        links = [n.attrib['Link'] for project in projects for n in project.iter('None')
                 if n.get('Link', '').startswith('licenses/')]
        return {'packageId': meta.findtext('{*}id'), 'version': meta.findtext('{*}version'),
                'license': 'MIT', 'licensePath': SDK + 'LICENSE',
                'toolFramework': runtime['framework'],
                'toolDependencies': {name: dep['type'] for name, dep in deps.items()},
                'desktopExportPackages': refs,
                'desktopExportNotices': links + host_notices('desktop'),
                'webExportNotices': host_notices('web')}


def release_bytes(package, expected, commit):
    """Accept only the unsigned .NET tool produced by this revision's pack step."""
    data = package.read_bytes()
    if sha(data) != expected['sha256']:
        raise ValueError('Package changed since comparison.')
    with ZipFile(BytesIO(data)) as archive:
        names = archive.namelist()
        if any(name.casefold().endswith('.signature.p7s') for name in names):
            raise ValueError('Refusing to normalize a signed NuGet package.')
        seen = set()
        for entry in archive.infolist():
            key = entry.filename.casefold()
            if (key in seen or entry.flag_bits & 1 or entry.orig_filename != entry.filename
                    or any(part in ('', '.', '..') for part in key.split('/'))
                    or any(c in key for c in ('\\', '%', ':'))):
                raise ValueError('Ambiguous or encrypted package entries.')
            seen.add(key)
        nuspec = PACKAGE_ID + '.nuspec'
        if [n for n in names if n.casefold().endswith('.nuspec')] != [nuspec]:
            raise ValueError(f'Expected one {nuspec}.')
        meta = ElementTree.fromstring(archive.read(nuspec)).find('{*}metadata')
        version = meta.findtext('{*}version') if meta is not None else None
        repository = meta.find('{*}repository') if meta is not None else None
        if (not version or not re.fullmatch(r'[0-9]+\.[0-9]+\.[0-9]+(?:-[a-zA-Z0-9.-]+)?', version)
                or package.name != f'{PACKAGE_ID}.{version}.nupkg' or meta.findtext('{*}id') != PACKAGE_ID
                or repository is None or repository.get('commit') != commit
                or meta.find('{*}packageTypes/{*}packageType[@name="DotnetTool"]') is None
                or TOOL + 'mantis.dll' not in names or TOOL + 'DotnetToolSettings.xml' not in names):
            raise ValueError('Expected a versioned Mantis SDK tool matching the source commit.')
        settings = ElementTree.fromstring(archive.read(TOOL + 'DotnetToolSettings.xml'))
        if settings.find('Commands/Command[@Name="mantis"][@EntryPoint="mantis.dll"][@Runner="dotnet"]') is None:
            raise ValueError('Expected the Mantis CLI entry point.')
        return mask_dates(data, archive, RELEASE_STAMP)


def write_release(out, report):
    if not (report['identical'] or report['timestampOnly']):
        raise ValueError('Only identical or timestamp-only builds can produce a release.')
    first, second = report['builds']
    name = first['file']
    a = release_bytes(out / 'a' / name, first, report['commit'])
    b = release_bytes(out / 'b' / name, second, report['commit'])
    if a != b:
        raise ValueError('Normalized packages differ.')

    # Keep incomplete output outside the release feed until we have re-read every member.
    with tempfile.TemporaryDirectory(dir=out) as staging:
        feed = Path(staging) / 'release'
        feed.mkdir()
        file = feed / name
        file.write_bytes(a)
        result = inventory(file)
        if (result['sha256'] != sha(b) or result['zipDates'] != ['2000-01-01T00:00:00']
                or any(result[key] != first[key] for key in ('members', 'timestampMaskedSha256'))):
            raise ValueError('Release verification failed. Expected only paired ZIP timestamp changes.')
        (feed / 'SHA256SUMS').write_bytes(f"{result['sha256']}  {name}\n".encode())
        feed.rename(out / 'release')
    del result['members']  # Already recorded for both original packages.
    return result


def verify(release, candidate):
    """Require the exact distributed bytes. Diagnose a mismatch without executing the candidate."""
    files = list(release.glob('*.nupkg'))
    if len(files) != 1:
        raise ValueError('Expected a trusted release directory with exactly one package.')
    reference = files[0]
    with reference.open('rb') as stream:
        expected = hashlib.file_digest(stream, 'sha256').hexdigest()
    if (release / 'SHA256SUMS').read_bytes() != f'{expected}  {reference.name}\n'.encode():
        raise ValueError('Reference package does not match its SHA256SUMS. Rebuild the trusted release.')
    with candidate.open('rb') as stream:
        actual = hashlib.file_digest(stream, 'sha256').hexdigest()
    same = expected == actual and reference.name == candidate.name
    check = {'status': 'verified' if same else 'mismatch', 'expectedFile': reference.name,
             'actualFile': candidate.name, 'expectedSha256': expected, 'actualSha256': actual}
    if not same:
        try:
            # An unknown candidate can be corrupt or too large for member-by-member analysis.
            if candidate.stat().st_size > (64 << 20):
                raise ValueError('Package exceeds diagnostic budget.')
            with ZipFile(candidate) as archive:
                entries = archive.infolist()
                if len(entries) > 4096 or sum(i.file_size for i in entries) > (128 << 20):
                    raise ValueError('Members exceed diagnostic budget.')
            diff = compare(reference, candidate)
            del diff['builds']
            check.update(diff)
        except (BadZipFile, EOFError, OSError, RuntimeError, ValueError, struct.error, zlib.error) as error:
            check['diagnosticError'] = str(error)
    print(json.dumps(check, indent=2, sort_keys=True))
    if not same:
        raise SystemExit(1)


def reproduce(revision, out, emit_release=False):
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
        passed = report['identical'] or report['timestampOnly']
        try:
            if passed:
                report['notices'] = notices(first, commit)
                if emit_release:
                    item = report['release'] = write_release(out, report)
                    checksums.append(f"{item['sha256']}  release/{item['file']}\n")
        except (ValueError, KeyError, ElementTree.ParseError) as error:
            report['validationError'] = str(error)
            raise
        finally:
            (out / 'SHA256SUMS').write_bytes(''.join(checksums).encode())
            (out / 'report.json').write_text(json.dumps(report, indent=2, sort_keys=True) + '\n')
        if not passed:
            changes = ', '.join(report['payloadChanges']) or 'only the filename or ZIP container differs'
            raise SystemExit(f"Packages differ: {changes}. See {out / 'report.json'}")
        print(f"{commit} (.NET SDK {sdk})\n{''.join(checksums)}", end='')
        print('Only ZIP timestamps differ.' if report['timestampOnly'] else 'Both packages are byte-identical.')
        print(f"Payload SHA-256 {report['builds'][0]['payloadSha256']}\n{out / 'report.json'}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument('--emit-release', action='store_true', help='Also write a verified normalized release feed')
    mode.add_argument('--verify', action='store_true', help='Check RELEASE_DIR CANDIDATE.nupkg without building')
    parser.add_argument('source', help='Trusted local Git commit or tag, or trusted release directory with --verify')
    parser.add_argument('target', type=Path, help='New rebuild directory, or candidate .nupkg with --verify')
    args = parser.parse_args()
    try:
        if args.verify:
            verify(Path(args.source), args.target)
        else:
            reproduce(args.source, args.target, args.emit_release)
    except (ValueError, OSError, BadZipFile, KeyError, ElementTree.ParseError) as error:
        parser.error(str(error))


if __name__ == '__main__':
    main()
