"""Verify the measured cost and visual effect of a single geometry edit in a new project."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import tempfile


HERE = Path(__file__).resolve().parent
ROOT = HERE.parent
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
TITLE, TICK = 'Signal Box', 60
SIZE = ('--width', '640', '--height', '360')
STAGES = ['shadow', 'opaque']


def digest(data):
    return hashlib.sha256(data).hexdigest()


def audit_frame(result, dense):
    assert (result['scenario'], result['view'], result['tick']) == (TITLE, '3d', TICK)
    report = result['audit']
    assert (report['width'], report['height']) == (640, 360)
    assert not (report['errors'] or report['warnings'] or report['incomplete'] or report['truncated']), report
    assert report['batchCount'] == report['inspectedDraws'] == 9
    tile = next(d for d in report['draws'] if d['draw'] == 5)
    assert tile['fullyVisibleTriangles'] == tile['triangles'] == (32768 if dense else 2)
    assert abs(tile['projectedPixels'] - 160 * 128) < .1
    assert report['subpixelTriangles'] == tile['subpixelTriangles'] == (32768 if dense else 0)
    assert report['candidates'] == ([tile] if dense else []) and bool(tile['fix']) == dense
    assert report['triangles'] == tile['triangles'] + 1028
    return report


def capture(host, label, image, frame, report, out):
    assert (frame['tick'], frame['width'], frame['height']) == (TICK, 640, 360)
    assert frame['stages'] == STAGES and frame['drawCalls'] == report['batchCount']
    assert frame['triangles'] == report['triangles'] and frame['geometryBytes'] == report['bytes'], frame
    assert frame['textures']['materialBytes'] == 40 * 32 * 4
    assert image.size == (640, 360)
    # Sky, snowcap, sun and water. A blank or fallback image cannot pass by matching itself.
    for xy, expected in [((142, 118), (35, 50, 88)), ((190, 154), (255, 230, 192)),
                         ((254, 158), (255, 205, 115)), ((142, 242), (57, 150, 162))]:
        actual = image.getpixel(xy)
        assert max(abs(a-b) for a, b in zip(actual, expected)) <= 2, (host, xy, expected, actual)
    if out:
        image.save(out / f'{host}-{label}.png')
        (out / f'{host}-{label}.json').write_text(json.dumps(frame, indent=2))
    return dict(rgb=digest(image.tobytes()), triangles=frame['triangles'], geometryBytes=frame['geometryBytes'])


def exercise(work, options):
    project = work / TITLE
    env = dict(os.environ, MANTIS_ROOT=str(ROOT), MSBUILDDISABLENODEREUSE='1')

    def cli(command, *args):
        target = [] if command == 'new' else ['--project', project]
        result = subprocess.run(['dotnet', CLI, command, *args, *target], cwd=work, env=env,
                                capture_output=True, text=True, timeout=600)
        assert result.returncode == 0, (command, result.stderr, result.stdout[:2000])
        return json.loads(result.stdout)

    def variant(label, dense):
        source = (HERE / 'audit-game.cs').read_text()
        assert source.count('Divisions = 128') == 1
        (project / 'Game.cs').write_text(source if dense else source.replace('Divisions = 128', 'Divisions = 1'))
        info = cli('check')
        run = cli('run', '--no-build', '--trace', '--verify', '--expect-complete')
        assert run['verified'] and run['tick'] == 120 and run['completed'] and len(run['frames']) == 121
        frames = run['frames']
        assert frames[TICK]['events'][0]['kind'] == 'tuned' and frames[TICK]['state']['receiver']['channel'] == 60
        report = audit_frame(cli('audit', '--no-build', '--tick', str(TICK), '--view', '3d', *SIZE), dense)
        if options.out:
            (options.out / f'audit-{label}.json').write_text(json.dumps(report, indent=2))
        host = {}
        if options.native:
            from PIL import Image
            bench = cli('benchmark', '--tick', str(TICK - 1), '--frames', '1', '--quality', 'review', *SIZE)
            shot = cli('capture', '--no-build', '--tick', str(TICK), '--quality', 'review', *SIZE,
                       '--out', work / f'{label}.png')
            assert shot['tick'] == bench['tick'] == TICK and shot['quality'] == bench['quality']
            assert shot['state'] == bench['state'] == frames[TICK]['state']
            with Image.open(shot['path']) as image:
                host['sdl'] = capture('sdl', label, image.convert('RGB'), bench['measurements']['lastFrame'],
                                      report, options.out)
        if options.web:
            from cinematic_smoke import browser_views, site
            web = work / label
            cli('export', 'web', '--out', web)
            with site(web, None) as url:
                view, = browser_views(url, TITLE, frames, STAGES, (TICK,))
            host['webgl'] = capture('webgl', label, view.image, view.profile, report, options.out)
        return info, frames, report, host

    cli('new', project)
    (project / 'Harbor.cs').unlink(missing_ok=True)
    first, before, dense, original = variant('before', True)
    second, after, simple, revised = variant('after', False)
    assert first['build'] != second['build'] and before == after
    for key in ('pbr', 'mappedMaterials', 'renderGraph'):
        assert first[key] == second[key], key
    assert first['mappedMaterials']['3d']['count'] == 1
    assert dense['triangles'] - simple['triangles'] == 32766
    # Four corners replace 129² vertices. Each has a 48-byte vertex plus UV1, each triangle three uint indices.
    assert dense['bytes'] - simple['bytes'] == (129 * 129 - 4) * 56 + 32766 * 12
    for host, result in original.items():
        changed = revised[host]
        assert result['rgb'] == changed['rgb'], (host, result, changed)
        assert result['triangles'] > changed['triangles'] and result['geometryBytes'] > changed['geometryBytes']
    print(json.dumps(dict(tick=TICK, traceSha256=digest(json.dumps(before, sort_keys=True).encode()),
                          triangles=[dense['triangles'], simple['triangles']], bytes=[dense['bytes'], simple['bytes']],
                          before=original, after=revised), indent=2))


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--native', action='store_true', help='Also compare SDL profiles and pixels (Pillow).')
    parser.add_argument('--web', action='store_true', help='Also compare WebGL exports (Pillow, Playwright, Chromium).')
    parser.add_argument('--out', type=Path, help='Retain audit reports, profiles and PNGs.')
    args = parser.parse_args()
    if args.out:
        args.out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='mantis-audit-') as temp:
        exercise(Path(temp), args)
