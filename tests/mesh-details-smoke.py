"""Prepare and replay a turned urn, optionally comparing its SDL and WebGL silhouettes."""
import argparse
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
import tempfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
TITLE = 'Turned Clay'
SIZE = ('--width', '640', '--height', '360')
TICKS = range(0, 120, 20)
SLICES, ROWS = 96, 48
RATIOS = [0.5, 0.2]


def radius(y):
    return .53 + .19 * math.cos(math.pi * y) + .055 * math.cos(math.tau * y) - .08 * y


def urn(path):
    # Revolve an open vessel. Fold U at both sides so adjacent faces share one
    # position, normal and UV along each seam but have opposite handedness.
    with path.open('w', encoding='utf-8') as obj:
        for row in range(ROWS + 1):
            y = 2 * row / ROWS - 1
            slope = -.19 * math.pi * math.sin(math.pi * y) - .055 * math.tau * math.sin(math.tau * y) - .08
            for col in range(SLICES):
                angle = math.tau * col / SLICES
                x, z = math.cos(angle), math.sin(angle)
                u = 1 - abs(2 * col / SLICES - 1)
                obj.write(f'v {radius(y)*x:.8f} {y:.8f} {radius(y)*z:.8f}\n')
                obj.write(f'vn {x:.8f} {-slope:.8f} {z:.8f}\n')
                obj.write(f'vt {u:.8f} {row/ROWS:.8f}\n')
        for row in range(ROWS):
            for col in range(SLICES):
                a = 1 + row * SLICES + col
                b = 1 + row * SLICES + (col + 1) % SLICES
                corners = (a, a + SLICES, b + SLICES, b)
                obj.write('f ' + ' '.join(f'{i}/{i}/{i}' for i in corners) + '\n')


def check_hits(run):
    assert run['verified'] and run['completed'] and run['tick'] == 120
    frames = run['frames']
    assert len(frames) == 121 and frames[0]['state'] == frames[-1]['state']
    # Interpolate the front triangle at x = y = .01. This is a reference
    # against the original profile, independent of the generated collider.
    dy = 2 / ROWS
    z = radius(0) - .01 * math.tan(math.pi / SLICES) + .01 / dy * (radius(dy) - radius(0))
    triangle = 2 * ((ROWS // 2) * SLICES + SLICES // 4 - 1) + 1
    for tick, frame in enumerate(frames):
        shot = frame['state']['urn']
        distance = 4 if tick % 120 < 60 else 8
        assert shot['level'] == tick // 20 % 3 and shot['range'] == distance, frame
        assert shot['triangle'] == triangle and abs(shot['hitDistance'] / 10000 - (distance - z)) < .0001, frame
    return frames


def silhouettes(host, images, out):
    from PIL import ImageChops
    differences, areas = [], []
    assert len(images) == len(TICKS)
    assert len({image.tobytes() for image in images}) == len(TICKS), (host, 'Repeated frame')
    for tick, image in zip(TICKS, images):
        assert image.size == (640, 360)
        if out:
            image.save(out / f'{host}-{tick}.png')
        # The darkest shaded clay is still well above the black clear color.
        mask = image.getchannel('G').point(lambda g: 255 if g >= 64 else 0)
        if tick % 60 == 0:
            reference = mask
            areas.append(mask.histogram()[255])
            assert 4000 < areas[-1] < 40000 and mask.getpixel((320, 180)), (host, tick, areas)
        else:
            changed = ImageChops.difference(reference, mask).histogram()[255]
            error = changed / areas[-1]
            assert error < .02, (host, tick, changed, areas[-1], error)
            differences.append(round(error, 6))
    assert 3 * areas[1] < areas[0] < 5 * areas[1], (host, areas)
    return dict(referencePixels=areas, symmetricDifferenceRatio=differences)


def exercise(work, options):
    project = work / TITLE
    env = dict(os.environ, MANTIS_ROOT=str(ROOT), MSBUILDDISABLENODEREUSE='1')
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')

    def cli(command, *args):
        target = [] if command == 'new' else ['--project', project]
        result = subprocess.run(['dotnet', CLI, command, *args, *target], cwd=work, env=env,
                                capture_output=True, text=True, timeout=600)
        assert result.returncode == 0, (command, result.stderr, result.stdout[:2000])
        return json.loads(result.stdout)

    cli('new', project)
    (project / 'Harbor.cs').unlink()
    shutil.copyfile(HERE / 'mesh-details-game.cs', project / 'Game.cs')
    art = project / 'Art'
    art.mkdir()
    urn(art / 'urn.obj')
    recipe = dict(meshes=dict(urn=dict(source='urn.obj', lod=RATIOS, collision=True)), license='Original fixture')
    (art / 'prepare.json').write_text(json.dumps(recipe), encoding='utf-8')
    assert cli('prepare')['meshesBaked'] == ['urn']
    mesh, = cli('check')['assets']
    assert mesh['Id'] == 'urn' and mesh['CollisionTriangles'] == 2 * SLICES * ROWS
    assert mesh['Levels'][0]['Vertices'] == (SLICES + 2) * (ROWS + 1)
    assert all(level['Tangents'] == level['Vertices'] for level in mesh['Levels'])
    frames = check_hits(cli('run', '--no-build', '--trace', '--verify', '--expect-complete'))

    reports = []
    for tick in TICKS:
        shot = cli('audit', '--no-build', '--tick', str(tick), '--view', '3d', *SIZE)
        assert (shot['scenario'], shot['tick'], shot['view']) == (TITLE, tick, '3d')
        report = shot['audit']
        assert report['batchCount'] == report['inspectedDraws'] == 1
        assert not (report['errors'] or report['warnings'] or report['incomplete'] or report['truncated']), report
        reports.append(report)
        if options.out:
            (options.out / f'audit-{tick}.json').write_text(json.dumps(report, indent=2))

    triangles = [r['triangles'] for r in reports[:3]]
    assert triangles[0] == 2 * SLICES * ROWS
    assert triangles == [level['Triangles'] for level in mesh['Levels']]
    for reduced, ratio in zip(triangles[1:], RATIOS):
        assert abs(reduced / triangles[0] - ratio) < .01, triangles
    assert reports[0]['bytes'] > reports[1]['bytes'] > reports[2]['bytes']
    assert triangles == [r['triangles'] for r in reports[3:]]
    assert reports[0]['projectedPixels'] > 3 * reports[3]['projectedPixels'] > 0
    for index, report in enumerate(reports):
        reference = reports[3 * (index // 3)]
        assert abs(report['projectedPixels'] / reference['projectedPixels'] - 1) < .02, report
    subpixel = [r['subpixelTriangles'] for r in reports[3:]]
    assert subpixel[0] > subpixel[1] > subpixel[2], subpixel
    result = dict(triangles=triangles, vertices=[level['Vertices'] for level in mesh['Levels']],
                  farSubpixelTriangles=subpixel, verifiedHits=len(frames))

    if options.native:
        from PIL import Image
        folder = work / 'native'
        seq = cli('sequence', '--tick', '0', '--until', str(TICKS[-1]), '--stride', str(TICKS.step),
                  '--quality', 'review', *SIZE, '--out', folder)
        assert seq['frames'] == len(TICKS) and seq['stages'] == ['opaque'], seq
        images = []
        for i in range(seq['frames']):
            with Image.open(folder / f'{i:06d}.png') as image:
                images.append(image.convert('RGB'))
        result['sdl'] = silhouettes('sdl', images, options.out)
    if options.web:
        from cinematic_smoke import browser_views, site
        web = work / 'web'
        cli('export', 'web', '--out', web)
        with site(web, None) as url:
            views = browser_views(url, TITLE, frames, ['opaque'], TICKS)
        for view, report in zip(views, reports):
            assert view.profile['triangles'] == report['triangles'], view.profile
        result['webgl'] = silhouettes('webgl', [v.image for v in views], options.out)
    print(json.dumps(result, indent=2))


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--native', action='store_true', help='Compare six SDL frames using Pillow.')
    parser.add_argument('--web', action='store_true', help='Compare one WebGL export using Pillow and Playwright.')
    parser.add_argument('--out', type=Path, help='Retain audit reports and PNGs.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='mantis-mesh-') as temp:
        exercise(Path(temp), args)
