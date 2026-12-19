"""Build a semaphore in Blender and replay it before and after a mesh edit."""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'
BLENDER = ['blender', '-b', '-t', '2', '--factory-startup', '--disable-autoexec']
OPTIONS = ['--python-exit-code', '1', '-P']
PAIRS = [('scene', 'signal'), ('rig', 'paddle')]


def exercise(work, options):
    project = work / 'Semaphore'
    art = project / 'Art'
    source = work / 'Sources'
    env = dict(os.environ, OPENBLAS_NUM_THREADS='1', MANTIS_ROOT=str(ROOT), MSBUILDDISABLENODEREUSE='1')
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')

    def cli(command, *args):
        selector = [] if command == 'new' else ['--project', project]
        p = subprocess.run(['dotnet', CLI, command, *args, *selector], cwd=work, env=env,
                           capture_output=True, text=True, timeout=600)
        assert not p.returncode, (command, p.stderr[-2000:], p.stdout[:2000])
        return json.loads(p.stdout)

    def export(kind, name, suffix='', mode=None, *, status='exported'):
        cmd = [*BLENDER, source / (kind + suffix + '.blend'), *OPTIONS, ROOT / 'tools/mantis_blender.py',
               '--', '--kind', kind, '--out', art / (name + '.glb')]
        p = subprocess.run(cmd + ([mode] if mode else []), cwd=work, env=env, timeout=180,
                           capture_output=True, text=True)
        rows = [json.loads(line) for line in p.stdout.splitlines() if line.startswith('{"kind":')]
        assert len(rows) == 1, (p.stderr[-1000:], p.stdout[-1200:])
        result, = rows
        assert result['status'] == status and bool(p.returncode) == (status in ('blocked', 'stale')), result
        return result

    def run(width, height):
        cli('prepare')
        assert cli('prepare', '--check')['cached']
        replay = cli('run', '--trace', '--verify', '--expect-complete')
        assert replay['verified'] and replay['completed'] and replay['tick'] == 60
        states = [f['state']['signal'] for f in replay['frames']]
        assert len(states) == 61
        assert {(s['widthMm'], s['heightMm']) for s in states} == {(width, height)}
        lamp = [(s['lampX'], s['lampY']) for s in states]
        assert lamp[::30] == [(1000, 0), (866, 500), (500, 866)], lamp[::30]
        return lamp, replay['frames']

    cli('new', project)
    (project / 'Harbor.cs').unlink()
    shutil.copyfile(HERE / 'reimport-game.cs', project / 'Game.cs')
    art.mkdir()
    recipe = dict(scenes={'signal': 'signal.glb'}, rigs={'paddle': 'paddle.glb'}, license='Original Mantis fixture')
    (art / 'prepare.json').write_text(json.dumps(recipe))
    subprocess.run([*BLENDER, *OPTIONS, HERE / 'semaphore-blender.py', '--', source],
                   cwd=work, env=env, check=True, timeout=180, stdout=subprocess.DEVNULL)
    for kind, name in PAIRS:
        initial = export(kind, name, mode='--init')
        repeat = export(kind, name, mode='--check', status='current')
        assert initial['sha256'] == repeat['sha256']
    before, _ = run(600, 150)
    diagnostics = {}
    for kind, name in PAIRS:
        out = art / (name + '.glb')
        sidecar = art / (name + '.refs.json')
        original, baseline = out.read_bytes(), sidecar.read_bytes()
        export(kind, name, '-edited', '--check', status='stale')
        assert out.read_bytes() == original
        export(kind, name, '-edited')
        edited = out.read_bytes()
        assert edited != original
        for suffix in ('-renamed', '-removed'):
            result = export(kind, name, suffix, status='blocked')
            assert out.read_bytes() == edited and sidecar.read_bytes() == baseline
            diagnostics[kind + suffix] = result['changes']
    renamed = {(c['before'], c['after']) for group in diagnostics.values() for c in group if c['change'] == 'renamed'}
    removed = {c['name'] for group in diagnostics.values() for c in group if c['change'] == 'removed'}
    assert renamed == {('PivotSocket', 'PivotHook'), ('Hinge', 'Fulcrum'), ('Raise', 'Lift')}, diagnostics
    assert removed == {'Foot', 'LampSocket'}, diagnostics
    after, frames = run(900, 225)
    assert before == after
    result = dict(verifiedPoses=len(after), lampMm=after[::30], changes=diagnostics)

    if options.native or options.web:
        from PIL import Image, ImageChops
        images = {}
        ticks = [0, 30, 60]
        if options.native:
            folder = work / 'native'
            seq = cli('sequence', '--tick', '0', '--until', '60', '--stride', '30',
                      '--quality', 'review', '--width', '640', '--height', '360', '--out', folder)
            assert seq['frames'] == 3, seq
            images['sdl'] = [Image.open(folder / f'{i:06d}.png').convert('RGB') for i in range(3)]
        if options.web:
            from cinematic_smoke import browser_views, site
            web = work / 'web'
            cli('export', 'web', '--out', web)
            stages = [node['stage'] for node in cli('check', '--no-build')['renderGraph']['3d']]
            with site(web, None) as url:
                images['webgl'] = [v.image for v in browser_views(url, 'Semaphore', frames, stages, ticks)]
        for host, pictures in images.items():
            for tick, picture in zip(ticks, pictures):
                if options.out:
                    picture.save(options.out / f'{host}-{tick}.png')
            for a, b in zip(pictures, pictures[1:]):
                delta = ImageChops.difference(a.convert('RGB'), b.convert('RGB')).convert('L')
                assert sum(delta.histogram()[10:]) > 600, (host, delta.getbbox())
    if options.out:
        (options.out / 'comparison.json').write_text(json.dumps(result, indent=2) + '\n')
    print(json.dumps(result))


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--native', action='store_true')
    parser.add_argument('--web', action='store_true')
    parser.add_argument('--out', type=Path)
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='mantis-semaphore-') as folder:
        exercise(Path(folder), args)
