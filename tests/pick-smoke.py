"""Pick objects in Threshold through the CLI, MCP and a browser review, then compare a material edit.

The CPU-only part needs .NET. The browser part needs Python Playwright and a Chromium build. Set
CHROMIUM_PATH to use a specific executable. Pass --out DIR to keep the review and screenshots.
"""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll'
ENV = {k: v for k, v in os.environ.items() if k.upper() not in
       {'DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_ROOT', 'MANTISROOT', 'VK_DRIVER_FILES', 'VK_ICD_FILENAMES'}}
ENV.update(MANTIS_ROOT=str(ROOT), DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1')
WIDTH, HEIGHT = 640, 360
# The archivolt is a Sculta prop glazed in Game.cs. The edit only roughens it.
BEFORE_GLAZE = 'Prop(assets.Mesh("archivolt"), .24f, .392f)'
AFTER_GLAZE = 'Prop(assets.Mesh("archivolt"), .24f, .82f)'


def project_copy(work):
    game = work / 'Threshold'
    shutil.copytree(ROOT / 'samples/Threshold', game, ignore=shutil.ignore_patterns('bin', 'obj', 'artifacts'))
    shutil.copyfile(ROOT / 'global.json', work / 'global.json')
    assert BEFORE_GLAZE in (game / 'Game.cs').read_text(encoding='utf-8')
    return game


def runner(game, work):
    def cli(command, *args, code=0, stdin=None):
        result = subprocess.run(['dotnet', CLI, command, '--project', game, *map(str, args)], input=stdin,
                                cwd=work, env=ENV, text=True, capture_output=True, timeout=900)
        assert result.returncode == code, (command, args, result.returncode, result.stdout, result.stderr)
        return result.stderr if code == 2 else result.stdout

    def mcp(*calls):
        requests = [
            dict(id=1, method='initialize', params=dict(protocolVersion='2025-06-18', capabilities={},
                                                       clientInfo=dict(name='pick-smoke', version='1'))),
            dict(method='notifications/initialized', params={}),
            dict(id=2, method='tools/list'),
        ]
        requests += [dict(id=3 + i, method='tools/call', params=dict(name=name, arguments=args))
                     for i, (name, args) in enumerate(calls)]
        text = ''.join(json.dumps(dict(jsonrpc='2.0', **p)) + '\n' for p in requests)
        replies = [json.loads(line) for line in cli('mcp', stdin=text).splitlines()]
        assert [p['id'] for p in replies] == list(range(1, 3 + len(calls))), replies
        tools = {t['name']: t['inputSchema'] for t in replies[1]['result']['tools']}
        assert {'x', 'y', 'map', 'bookmark', 'runId', 'tick', 'width', 'height', 'yaw'} <= tools['pick']['properties'].keys()
        assert {'beforePickId', 'afterPickId'} <= tools['review']['properties'].keys()
        assert {'name', 'tick', 'view', 'delete'} <= tools['bookmark']['properties'].keys()
        results = []
        for reply in replies[2:]:
            result = reply['result']
            content = result['content'][0]['text']
            if result['isError']:
                results.append(content)
            else:
                assert result['structuredContent'] == json.loads(content), result
                results.append(result['structuredContent'])
        return results

    return cli, mcp


def lookup(path, x, y):
    """Expand one pixel of a pick map exactly as review.js does."""
    data = json.loads(Path(path).read_text(encoding='utf-8'))
    index = y * data['width'] + x
    runs = data['pixels']
    for i in range(0, len(runs), 2):
        if index < runs[i + 1]:
            signature = runs[i]
            break
        index -= runs[i + 1]
    if signature < 0:
        return dict(hit=None, layers=[], truncated=False)
    entry = data['signatures'][signature]
    layers = [dict(data['objects'][o], decision=d) for o, d in entry['layers']]
    hit = next((l for l in layers if l['decision'] in ('visible', 'blended')), None)
    return dict(hit=hit, layers=layers, truncated=entry['truncated'])


def find(path, match):
    """The matching pixel closest to the centroid of all matching pixels."""
    data = json.loads(Path(path).read_text(encoding='utf-8'))
    width, hits, index = data['width'], set(), 0
    good = set()
    for i, entry in enumerate(data['signatures']):
        front = next((l for l in entry['layers'] if l[1] in ('visible', 'blended')), None)
        if front and match(data['objects'][front[0]]):
            good.add(i)
    runs = data['pixels']
    for i in range(0, len(runs), 2):
        if runs[i] in good:
            hits.update(range(index, index + runs[i + 1]))
        index += runs[i + 1]
    assert hits, 'No pixel matched.'
    cx = sum(p % width for p in hits) / len(hits)
    cy = sum(p // width for p in hits) / len(hits)
    best = min(hits, key=lambda p: (p % width - cx) ** 2 + (p // width - cy) ** 2)
    return best % width, best // width


def picked(result):
    return {key: result[key] for key in ('hit', 'layers', 'truncated')}


def exercise(work, out):
    game = project_copy(work)
    cli, mcp = runner(game, work)

    # Camera bookmarks live in the project and replace tick, view and size.
    saved = json.loads(cli('bookmark', 'entrance', '--tick', 0, '--width', WIDTH, '--height', HEIGHT))
    assert saved['saved'] == dict(name='entrance', tick=0, view='3d', yaw=0, width=WIDTH, height=HEIGHT)
    cli('bookmark', 'open-door', '--tick', 219)
    stored = json.loads((game / 'cameras.json').read_text(encoding='utf-8'))
    assert stored['format'] == 'mantis.cameras/1' and [b['name'] for b in stored['bookmarks']] == ['entrance', 'open-door']
    assert 'Unknown camera bookmark' in cli('pick', '--bookmark', 'missing', '--x', 1, '--y', 1, code=2)
    assert '--bookmark already supplies --tick' in cli('pick', '--bookmark', 'entrance', '--tick', 3, code=2)

    # Before: record, map and pick through MCP, then repeat the picks through the CLI.
    run, = mcp(('run', dict(verify=True, expectComplete=True)))
    before = run['runId']
    trace = game / 'artifacts/agent/runs' / f'{before}.json'
    mapped, = mcp(('pick', dict(runId=before, bookmark='entrance', map=True, noBuild=True)))
    assert mapped['tick'] == 0 and (mapped['width'], mapped['height']) == (WIDTH, HEIGHT) and mapped['runId'] == before
    before_map = game / 'artifacts/agent/picks' / f"{mapped['pickId']}.json"
    door = find(before_map, lambda o: o['objectId'] == 'door' and o['source']['part'] == 'Timber')
    arch = find(before_map, lambda o: o['objectId'] == 'archivolt')
    door_mcp, arch_mcp = mcp(*(('pick', dict(runId=before, bookmark='entrance', x=x, y=y, noBuild=True)) for x, y in (door, arch)))
    for (x, y), via_mcp in ((door, door_mcp), (arch, arch_mcp)):
        via_cli = json.loads(cli('pick', '--from', trace, '--bookmark', 'entrance', '--x', x, '--y', y, '--no-build'))
        assert via_cli == via_mcp, (via_cli, via_mcp)
        assert picked(via_cli) == lookup(before_map, x, y)
    hit = door_mcp['hit']
    assert hit['objectId'] == 'door' and hit['decision'] == 'visible' and hit['stage'] == 'world'
    assert hit['source'] == dict(asset='courtyard', file='Assets/courtyard.glb', part='Timber', material='Peacock blue oak')
    assert hit['material']['kind'] == 'mapped' and hit['material']['name'] == 'Peacock blue oak'
    assert door_mcp['point']['depth'] > 0 and len(door_mcp['point']['position']) == 3
    assert arch_mcp['hit']['source']['file'] == 'Assets/archivolt.glb'
    assert arch_mcp['hit']['material']['roughness'] == 0.392

    # After: roughen the archivolt only. Gameplay is unchanged, so the same tick and camera apply.
    source = game / 'Game.cs'
    source.write_text(source.read_text(encoding='utf-8').replace(BEFORE_GLAZE, AFTER_GLAZE), encoding='utf-8')
    run, mapped = mcp(('run', dict(verify=True, expectComplete=True)), ('pick', dict(bookmark='entrance', map=True, noBuild=True)))
    after = run['runId']
    # Without runId the map follows the default replay with seed 0, which matches the recorded run.
    assert mapped['runId'] is None and mapped['build'] != door_mcp['build'] and mapped['build'] == run['build']
    after_map = game / 'artifacts/agent/picks' / f"{mapped['pickId']}.json"
    after_trace = game / 'artifacts/agent/runs' / f'{after}.json'
    after_arch = json.loads(cli('pick', '--from', after_trace, '--bookmark', 'entrance', '--x', arch[0], '--y', arch[1], '--no-build'))
    assert picked(after_arch) == lookup(after_map, *arch)
    assert after_arch['hit']['objectId'] == 'archivolt' and after_arch['hit']['material']['roughness'] == 0.82
    after_door = json.loads(cli('pick', '--from', after_trace, '--bookmark', 'entrance', '--x', door[0], '--y', door[1], '--no-build'))
    assert picked(after_door) == picked(door_mcp), 'The door should not change.'
    compare, = mcp(('compare', dict(before=before, after=after)))
    assert compare['equal'], compare

    review, wrong = mcp(
        ('review', dict(before=before, after=after, beforePickId=before_map.stem, afterPickId=after_map.stem)),
        ('review', dict(before=before, after=after, tick=5, beforePickId=before_map.stem)))
    assert 'Pick maps must match' in wrong, wrong
    assert review['tick'] == 0, review
    folder = Path(review['directory'])
    picks = sorted(folder.glob('*.pick.js'))
    assert len(picks) == 2, picks
    page = folder / review['pinned'].split('?')[0]
    assert 'entrance' in page.read_text(encoding='utf-8') and 'open-door' in page.read_text(encoding='utf-8')
    # The CLI writes the same review and rejects a map from the other build.
    cli_review = json.loads(cli('review', trace, after_trace, '--out', work / 'cli-review',
                                '--before-pick', before_map, '--after-pick', after_map))
    assert sorted(p.name for p in (work / 'cli-review').glob('*.pick.js')) == sorted(p.name for p in picks)
    assert 'open-door' in (work / 'cli-review' / cli_review['pinned'].split('?')[0]).read_text(encoding='utf-8')
    assert 'does not match the trace' in cli('review', trace, after_trace, '--out', work / 'bad-review',
                                             '--before-pick', after_map, code=2)
    browser(folder, review, door, arch, door_mcp, arch_mcp, after_arch, out)
    if out:
        shutil.copytree(folder, out / 'review', dirs_exist_ok=True)
    print(f'Picked the door at {door} and the archivolt at {arch}. CLI, MCP and browser layers matched. '
          'The review marked the archivolt roughness change.')


def browser(folder, review, door, arch, door_before, arch_before, arch_after, out):
    from playwright.sync_api import expect, sync_playwright
    url = (folder / review['pinned'].split('?')[0]).as_uri() + '?' + review['pinned'].split('?')[1]
    with sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'))
        page = browser.new_page(viewport={'width': 1180, 'height': 1400})
        page.set_default_timeout(60000)
        errors = []
        page.on('pageerror', lambda error: errors.append(str(error)))
        page.goto(url)
        expect(page.locator('#pick-hint')).to_contain_text('Click a view')
        for run, (x, y), expected in ((0, door, door_before), (0, arch, arch_before), (1, arch, arch_after)):
            assert page.evaluate('([r, x, y]) => mantisInspect(r, x, y)', [run, x, y]) == picked(expected)

        # Click the archivolt in the before view. A map pixel can be smaller than a CSS pixel, so
        # read the chosen pixel back, then select the exact one through the page.
        canvas = page.locator('.pick[data-run="0"] canvas')
        canvas.scroll_into_view_if_needed()
        box = canvas.bounding_box()
        canvas.click(position=dict(x=(arch[0] + .5) / WIDTH * box['width'], y=(arch[1] + .5) / HEIGHT * box['height']))
        label = page.locator('.pick[data-run="1"] .result h3 small').text_content()
        x, y = map(int, label.split('pixel ')[1].split(', '))
        assert abs(x - arch[0]) <= 1 and abs(y - arch[1]) <= 1, (label, arch)
        for run in (0, 1):
            shown = page.evaluate('([r, x, y]) => mantisInspect(r, x, y)', [run, x, y])['hit']['objectId']
            expect(page.locator(f'.pick[data-run="{run}"] .result h3')).to_contain_text(shown)
        page.evaluate('([x, y]) => mantisSelect(x, y)', list(arch))
        for run in (0, 1):
            result = page.locator(f'.pick[data-run="{run}"] .result')
            expect(result.locator('h3')).to_contain_text('archivolt')
            expect(result.locator('h3 small')).to_contain_text(f'pixel {arch[0]}, {arch[1]}')
            expect(result.locator('dd.changed')).to_have_text(['0.24 / 0.392' if run == 0 else '0.24 / 0.82'])
        assert f'pick={arch[0]}%2C{arch[1]}' in page.locator('#pin').get_attribute('href')
        if out:
            page.screenshot(path=out / 'archivolt.png', full_page=True)

        page.evaluate('([x, y]) => mantisSelect(x, y)', list(door))
        for run in (0, 1):
            result = page.locator(f'.pick[data-run="{run}"] .result')
            expect(result.locator('h3')).to_contain_text('door')
            expect(result.locator('.decision')).to_have_text('visible')
            expect(result).to_contain_text('Assets/courtyard.glb · Timber')
            expect(result.locator('dd.changed')).to_have_count(0)
        if out:
            page.screenshot(path=out / 'door.png', full_page=True)

        # A bookmark moves the timeline. Pick maps only cover their own tick.
        page.locator('#cameras button', has_text='open-door').click()
        expect(page.locator('#tick')).to_have_value('219')
        expect(page.locator('#pick-hint')).to_contain_text('Pick maps cover tick 0')
        expect(page.locator('#camera-command')).to_contain_text('--tick 219 --view 3d')
        assert not errors, errors
        browser.close()


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Enable Python assertions to run the pick smoke test.')
    parser = argparse.ArgumentParser()
    parser.add_argument('--out', type=Path)
    options = parser.parse_args()
    if options.out:
        options.out.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix='mantis pick ') as tmp:
        exercise(Path(tmp).resolve(), options.out and options.out.resolve())
