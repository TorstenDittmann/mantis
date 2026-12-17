"""Exit a real prepare process at each rename, then restart using the Release CLI."""
from pathlib import Path
import json
import os
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
PENDING = '.mantis-prepare'
EXIT = 97


def instrument(work):
    """Use a temporary MSBuild override. No fault-injection code ships with Mantis."""
    source = ROOT / 'src/Mantis.Cli/Projects/AssetPrep.Output.cs'
    code = source.read_text(encoding='utf-8')
    code = code.replace('Directory.Move(', 'StopAfter.DirectoryMove(').replace('File.Move(', 'StopAfter.FileMove(')
    probe = """
internal static class StopAfter
{
    private static int _remaining = int.Parse(Environment.GetEnvironmentVariable("RENAME_LIMIT")!);
    private static void Moved()
    {
        if (--_remaining == 0) Environment.Exit(97);
    }
    public static void DirectoryMove(string from, string to) { Directory.Move(from, to); Moved(); }
    public static void FileMove(string from, string to) { File.Move(from, to); Moved(); }
}
"""
    (work / 'probe.cs').write_text(code + probe, encoding='utf-8')
    targets = work / 'probe.targets'
    targets.write_text("""<Project>
  <ItemGroup Condition="'$(MSBuildProjectName)' == 'Mantis.Cli'">
    <Compile Remove="Projects/AssetPrep.Output.cs" />
    <Compile Include="$(MSBuildThisFileDirectory)probe.cs" />
  </ItemGroup>
</Project>""", encoding='utf-8')
    out = work / 'artifacts'
    subprocess.run(['dotnet', 'build', 'src/Mantis.Cli', '-c', 'Release', '--artifacts-path', out,
                    f'-p:CustomAfterMicrosoftCommonTargets={targets}', '--nologo', '-v:q'],
                   cwd=ROOT, check=True, timeout=600)
    return out / 'bin/Mantis.Cli/release/mantis.dll'


def run(game, *, stop=0, check=False, error=False):
    args = ['dotnet', crash_cli if stop else CLI, 'prepare', '--project', game]
    if check:
        args.append('--check')
    result = subprocess.run(args, text=True, capture_output=True, cwd=game.parent, timeout=60,
                            env={**os.environ, 'RENAME_LIMIT': str(stop)})
    expected = EXIT if stop else 2 if error else 0
    assert result.returncode == expected, (args, stop, result.returncode, result.stdout, result.stderr)
    if stop:
        return
    return result.stderr if error else json.loads(result.stdout)


def snapshot(folder, timestamps=False):
    return {f.relative_to(folder): (f.lstat().st_mtime_ns if timestamps else None,
                                    f.readlink() if f.is_symlink() else f.read_bytes() if f.is_file() else None)
            for f in folder.rglob('*')}


def recipe(game, color):
    spec = dict(materials={'paint': color}, meshes={'boat': 'boat.obj'}, license='fixture')
    (game / 'Art/prepare.json').write_text(json.dumps(spec), encoding='utf-8')


def initial(game, kind):
    (game / 'Art').mkdir(parents=True)
    (game / 'Game.csproj').write_text('<Project/>', encoding='utf-8')
    if kind != 'empty':
        (game / 'Assets').mkdir()
        (game / 'Assets/leave alone.txt').write_text('mine', encoding='utf-8')
    (game / 'Art/boat.obj').write_text('v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3', encoding='utf-8')
    if kind == 'starter':
        (game / 'Assets/manifest.json').write_bytes(b' {}\r\n')
    elif kind == 'existing':
        recipe(game, '#008888')
        run(game)
    recipe(game, '#ff8800')


def interrupted(game):
    before = snapshot(game, timestamps=True)
    message = run(game, check=True, error=True)
    assert 'Interrupted' in message and PENDING in message and '--check' in message, message
    assert before == snapshot(game, timestamps=True), 'A read-only check modified the project'


def forward(work):
    for kind, commit in [('empty', 3), ('starter', 4), ('existing', 5)]:
        base = work / kind
        initial(base, kind)
        old = snapshot(base / 'Assets')
        good = shutil.copytree(base, work / (kind + '-reference'))
        run(good)
        new = snapshot(good / 'Assets')
        assert old != new
        # Activation, optional backup moves, new directory, commit, retirement.
        for stop in range(1, commit + 2):
            game = shutil.copytree(base, work / f'{kind} {stop}')
            run(game, stop=stop)
            if stop <= commit:
                interrupted(game)
            else:
                assert run(game, check=True)['cached']
                assert len(list(game.glob('.mantis-prepare-*'))) == 1
            # Force a recipe error so a rebuild cannot conceal an incorrect recovery.
            (game / 'Art/prepare.json').write_bytes(b'{')
            assert 'Art/prepare.json' in run(game, error=True)
            assert not (game / PENDING).exists()
            assert snapshot(game / 'Assets') == (old if stop < commit else new), (kind, stop)
            recipe(game, '#ff8800')
            assert run(game)['cached'] == (stop >= commit)
            assert snapshot(game / 'Assets') == new, (kind, stop)


def rollback(work):
    broken = shutil.copytree(work / 'existing', work / 'interrupted')
    run(broken, stop=4)  # Both originals saved, new Prepared installed, no manifest yet.
    for stop in range(1, 5):
        game = shutil.copytree(broken, work / f'rollback {stop}')
        (game / 'Art/prepare.json').unlink()
        run(game, stop=stop)
        if stop < 4:
            interrupted(game)
        assert 'Art/prepare.json' in run(game, error=True)
        assert not (game / PENDING).exists()
        assert snapshot(game / 'Assets') == snapshot(work / 'existing/Assets')
    return broken


def damaged(work, broken):
    cases = ['before/Prepared/metadata.json', 'before/manifest.json', 'after/manifest.json',
             'before/Prepared/my-file.txt', 'after/notes', 'publication.json', 'personal', 'intruder']
    for i, item in enumerate(cases):
        game = shutil.copytree(broken, work / f'edited {i}')
        path = game / PENDING / item if item != 'intruder' else game / 'Assets/manifest.json'
        path.write_bytes(b'hand-edited')
        refuse(game)
    # A valid receipt for another generation is insufficient.
    game = shutil.copytree(broken, work / 'substitution')
    backup = game / PENDING / 'before'
    backup.rename(game / 'saved')
    shutil.copytree(work / 'existing-reference/Assets', backup)
    (backup / 'leave alone.txt').unlink()
    refuse(game)
    # Editing a committed generation must also preserve the old backup.
    game = shutil.copytree(work / 'existing', work / 'committed')
    run(game, stop=5)
    next((game / 'Assets/Prepared').glob('*.obj')).write_bytes(b'edited')
    refuse(game)
    if os.name != 'nt':
        for i, item in enumerate(['', 'before', 'before/Prepared', 'publication.json', 'after/manifest.json']):
            game = shutil.copytree(broken, work / f'link {i}')
            path = game / PENDING / item
            other = game / 'moved'
            path.rename(other)
            path.symlink_to(other, target_is_directory=other.is_dir())
            refuse(game)


def refuse(game):
    original = snapshot(game, timestamps=True)
    run(game, error=True)
    assert snapshot(game, timestamps=True) == original, game


if __name__ == '__main__':
    if not __debug__ or not CLI.is_file():
        raise SystemExit('Build the Release CLI first and enable Python assertions.')
    with tempfile.TemporaryDirectory(prefix='mantis publication ') as tmp:
        root = Path(tmp).resolve()
        crash_cli = instrument(root)
        forward(root)
        damaged(root, rollback(root))
        print('Verified 15 publish exits, 4 interrupted rollbacks and refusal of modified transactions.')
