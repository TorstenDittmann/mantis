"""REL-05. Upgrade an actual older packaged SDK, interrupt its first build and recover on Linux."""
import argparse
from contextlib import suppress
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import sys
import tarfile
import tempfile
import time
from xml.etree import ElementTree


ROOT = Path(__file__).resolve().parents[1]
PACKAGE = 'Mantis.Cli.Local'
REVISIONS = {
    '0.4.0-dev.1': 'dc6743cb51a855c8c7fc37b94e253d6f18d100b2',
    '0.4.0-dev.20': '75004bda1d40828778046c709f7cbfa98d4a8638',
}
CURRENT = ElementTree.parse(ROOT / 'src/Mantis.Cli/Mantis.Cli.csproj').findtext('.//Version')


def interrupt(tool, project, env):
    # Halt the first upgrade at a real MSBuild boundary. The marker proves the new
    # SDK was already selected. Never use a timing guess to choose when to kill it.
    marker = project / 'compiling'
    with subprocess.Popen([tool, 'check'], cwd=project, env=dict(env, MantisUpgradeProbe='1'),
                          start_new_session=True) as process:
        try:
            deadline = time.monotonic() + 300
            while not marker.exists():
                assert process.poll() is None, 'Upgrade exited before reaching the build probe.'
                assert time.monotonic() < deadline, 'Timed out waiting for the first upgrade build.'
                time.sleep(.05)
        finally:
            with suppress(ProcessLookupError):
                os.killpg(process.pid, signal.SIGKILL)
            process.wait(timeout=30)
    assert process.returncode == -signal.SIGKILL
    marker.unlink()


def exercise(work, candidate, previous):
    assert ROOT not in work.parents, 'Choose a system temporary directory outside the checkout.'
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')
    feed, tools, game = work / 'feed', work / 'tools', work / 'Duck Patrol'
    feed.mkdir()
    env = {k: v for k, v in os.environ.items() if k.upper() not in
           {'MANTIS_ROOT', 'MANTISROOT', 'PWD', 'OLDPWD', 'DISPLAY', 'WAYLAND_DISPLAY', 'MANTISUPGRADEPROBE'}}
    env.update(DOTNET_CLI_HOME=str(work / 'home'), NUGET_PACKAGES=str(work / 'cache'),
               DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1', MSBUILDDISABLENODEREUSE='1',
               DOTNET_CLI_USE_MSBUILD_SERVER='0', UseSharedCompilation='false')
    # This headless fixture needs only the SDK's own reference packs and the local tool feed.
    (work / 'NuGet.Config').write_text('<configuration><packageSources><clear /></packageSources></configuration>')

    def execute(*cmd, cwd=work, expected=0):
        result = subprocess.run(cmd, cwd=cwd, env=env, capture_output=True, text=True, timeout=600)
        if result.returncode != expected:
            raise RuntimeError(f'{cmd} exited {result.returncode}\n{result.stdout}\n{result.stderr}')
        return result.stderr if expected else result.stdout

    prior = REVISIONS[previous]
    # Pack the prior sources without changing the current worktree. Remove the
    # snapshot before creating the game so a checkout cannot mask packaging bugs.
    with tempfile.TemporaryDirectory(dir=work) as directory:
        old = Path(directory)
        archive = old / 'snapshot.tar'
        execute('git', 'archive', '--format=tar', '-o', archive, prior, cwd=ROOT)
        with tarfile.open(archive) as snapshot:
            snapshot.extractall(old, filter='data')
        execute('dotnet', 'pack', 'src/Mantis.Cli', '-c', 'Release', '-m:1', '-o', feed, cwd=old)

    def install(command, version, destination=tools):
        # NuGet orders beta.1 before dev.* for the same numeric version.
        flags = ['--allow-downgrade'] if command == 'update' else []
        execute('dotnet', 'tool', command, PACKAGE, '--tool-path', destination, '--source', feed,
                '--version', version, *flags)

    tool = tools / 'mantis'
    install('install', previous)
    execute(tool, 'new', game)
    props = game / 'Mantis.local.props'
    original_hint = props.read_bytes()
    old_sdk = Path(ElementTree.parse(props).findtext('.//MantisRoot'))
    parent = game / 'obj/mantis'
    assert old_sdk.parent == parent and old_sdk.is_dir()
    # A user edit and an asset must survive the upgrade. The first rescue now occurs at tick 15.
    source = game / 'Game.cs'
    source.write_text(source.read_text().replace('RescueRange = 1', 'RescueRange = 2'))
    (game / 'Assets/custom.txt').write_text('Keep this file unchanged.')
    (game / 'Directory.Build.targets').write_text('''<Project>
  <Target Name="PauseUpgrade" BeforeTargets="CoreCompile"
          Condition="'$(MSBuildProjectName)' == 'Game' and '$(MantisUpgradeProbe)' == '1'">
    <WriteLinesToFile File="$(MSBuildProjectDirectory)/compiling" Lines="$(MantisRoot)" Overwrite="true" />
    <Exec Command="sleep 120" />
  </Target>
</Project>''')

    def mantis(*args):
        return json.loads(execute(tool, *args, cwd=game))

    def user_files():
        return {path.relative_to(game): path.read_bytes() for path in game.rglob('*')
                if path.is_file() and path != props and path.relative_to(game).parts[0] not in ('bin', 'obj')}

    run = ('run', '--seed', '17', '--verify', '--expect-complete', '--save')
    before, after = game / 'old recording.json', work / 'new recording.json'
    original = mantis(*run, before)
    assert original['verified'] and original['succeeded'] and original['tick'] == 210, original
    saved = user_files()
    print(f'Packed {prior[:7]} and recorded the edited game under {previous}.', flush=True)
    backup = work / 'backup'
    shutil.copytree(game, backup, ignore=shutil.ignore_patterns('bin', 'obj', 'Mantis.local.props'))

    shutil.copyfile(candidate, feed / candidate.name)
    install('update', CURRENT)
    assert execute(tool, '--version').strip() == CURRENT
    interrupt(tool, game, env)
    assert props.read_bytes() == original_hint and user_files() == saved
    assert old_sdk.is_dir()
    [sdk] = set(parent.glob('sdk-*')) - {old_sdk}
    assert mantis('inspect', before, 'duck-1', '--tick', '15')['fields']['rescued']
    error = execute(tool, 'run', '--no-build', expected=2, cwd=game)
    assert 'Build the headless host' in error, error

    # Exercise recovery from incomplete generated files as well as a killed compilation.
    reference = sdk / 'src/Mantis.Game/Mantis.Game.csproj'
    reference.write_text('<Project')
    check = mantis('check')
    assert 'duck-1' in check['objects'], check
    assert Path(ElementTree.parse(props).findtext('.//MantisRoot')) == sdk
    execute('dotnet', 'build', 'Game.csproj', '-c', 'Release', '-m:1', cwd=game)
    assets = json.loads((game / 'obj/project.assets.json').read_bytes())
    frameworks = assets['project']['restore']['frameworks'].values()
    assert {Path(p) for fw in frameworks for p in fw['projectReferences']} == {reference}
    upgraded = mantis(*run, after, '--no-build')
    assert upgraded['verified'] and upgraded['succeeded'] and upgraded['build'] != original['build'], upgraded
    assert mantis('compare', before, after) == {'equal': True, 'difference': None}
    assert user_files() == saved and old_sdk.is_dir()
    print(f'Upgraded to {CURRENT}. Recovered the interrupted build and matched all 211 historical frames.')
    rollback = work / 'previous-tool'
    install('install', previous, rollback)
    restored = work / 'restored.json'
    result = json.loads(execute(rollback / 'mantis', *run, restored, cwd=backup))
    assert result['verified'] and result['tick'] == 210
    assert mantis('compare', before, restored) == {'equal': True, 'difference': None}
    assert user_files() == saved
    print(f'Restored a backup with {previous}. All 211 replay states matched.')


if __name__ == '__main__':
    if not __debug__ or not sys.platform.startswith('linux'):
        raise SystemExit('Run on Linux with Python assertions enabled.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('packages', type=Path, nargs='?', default=ROOT / 'artifacts/packages')
    parser.add_argument('--previous', choices=REVISIONS, default='0.4.0-dev.1')
    options = parser.parse_args()
    package = options.packages / f'{PACKAGE}.{CURRENT}.nupkg'
    if not package.is_file():
        parser.error(f'Missing tool package {package}')
    with tempfile.TemporaryDirectory(prefix='mantis-upgrade-') as folder:
        exercise(Path(folder).resolve(), package.resolve(), options.previous)
