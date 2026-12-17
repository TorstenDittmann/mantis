"""DEV-07. Break and repair a temporary game over a single headless MCP connection."""
import argparse
import hashlib
import itertools
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import tempfile
import threading
import time
from xml.etree import ElementTree


ROOT = Path(__file__).resolve().parents[1]
CLI = ['dotnet', ROOT / 'src/Mantis.Cli/bin/Release/net10.0/mantis.dll']
ENV = {k: v for k, v in os.environ.items() if k not in ('DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_ROOT', 'MANTIS_SCULTA')}


def stop_server(server):
    # A stuck build can leave a descendant holding stdout open.
    if server.poll() is None:
        if os.name == 'posix':
            try:
                os.killpg(server.pid, signal.SIGKILL)
            except ProcessLookupError:
                pass
        else:
            server.kill()


def exercise(server, project, package=None):
    ids = itertools.count(1)

    def request(method, params, *, notify=False):
        packet = dict(jsonrpc='2.0', method=method, params=params)
        if not notify:
            packet['id'] = next(ids)
        print(json.dumps(packet), file=server.stdin, flush=True)
        if notify:
            return
        line = server.stdout.readline()
        assert line, f'MCP closed during {method}'
        reply = json.loads(line)
        assert reply['jsonrpc'] == '2.0' and reply['id'] == packet['id'] and 'result' in reply, reply
        return reply['result']

    def call(name, *, broken=False, **args):
        result = request('tools/call', dict(name=name, arguments=args))
        assert result['isError'] is broken, result
        item = result['content'][0]
        assert item['type'] == 'text', result
        if broken:
            return item['text']
        assert result['structuredContent'] == json.loads(item['text']), result
        return result['structuredContent']

    def inspect(run):
        return call('inspect', runId=run['runId'], objectId='duck-1', tick=15)

    hello = request('initialize', dict(protocolVersion='2025-06-18', capabilities={},
                                      clientInfo=dict(name='mantis-iteration-smoke', version='1')))
    request('notifications/initialized', {}, notify=True)

    source = project / 'Game.cs'
    original = source.read_text(encoding='utf-8')
    target = 'RescueRange = 1'
    assert original.count(target) == 1
    options = dict(seed=17, verify=True, expectComplete=True)
    started = time.monotonic()
    if package:
        assert hello['serverInfo']['version'] == package
        tools = request('tools/list', {})['tools']
        assert any(t['name'] == 'doctor' and not t['inputSchema']['properties'] for t in tools)
        doctor = call('doctor')
        assert doctor['ready'] and doctor['engine'] == 'package' and doctor['version'] == package, doctor
        assert doctor['project'] == dict(selection='explicit', found=True)
        assert 'duck-1' in call('check')['objects']
    before = call('run', **options)
    first_ms = round(1000 * (time.monotonic() - started))
    assert before['verified'] and before['completed'] and before['succeeded'] and before['tick'] == 210, before
    assert before['seed'] == 17, before
    runs = project / 'artifacts/agent/runs'
    path = runs / (before['runId'] + '.json')
    saved = path.read_bytes()
    first = inspect(before)
    assert first['fields']['rescued'] is False, first

    # Derive the exact one-based compiler location from the generated source.
    missing = 'MissingRescueRange'
    broken = original.replace(target, 'RescueRange = ' + missing)
    offset = broken.index(missing)
    line = broken.count('\n', 0, offset) + 1
    column = offset - broken.rfind('\n', 0, offset)
    source.write_text(broken, encoding='utf-8')
    message = call('run', broken=True, **options)
    location = f'Game.cs({line},{column})'
    assert any(location in row and 'CS0103' in row and missing in row
               for row in message.splitlines()), message

    # A failed build must not publish a trace, leave a partial file or make history unavailable.
    assert set(runs.iterdir()) == {path}, list(runs.iterdir())
    assert path.read_bytes() == saved and inspect(before) == first

    source.write_text(original.replace(target, 'RescueRange = 2'), encoding='utf-8')
    edit = time.monotonic()
    after = call('run', **options)
    edit_ms = round(1000 * (time.monotonic() - edit))
    assert after['verified'] and after['completed'] and after['succeeded'] and after['seed'] == 17, after
    assert after['runId'] != before['runId'] and after['build'] != before['build'], after
    assert set(runs.iterdir()) == {path, runs / (after['runId'] + '.json')}, list(runs.iterdir())
    change = call('compare', before=before['runId'], after=after['runId'])
    assert change['equal'] is False and change['difference'] == {
        'tick': 15, 'objectId': 'goal', 'field': 'rescued', 'expected': 0, 'actual': 1
    }, change
    assert inspect(after)['fields']['rescued'] is True
    assert inspect(before) == first and path.read_bytes() == saved
    print(f'DEV-07 passed. Reported CS0103 at {location}, preserved the baseline and verified the rescue at tick 15.')

    if package:
        site = call('export_web')
        review = call('review', before=before['runId'], after=after['runId'], tick=15, view='2d', webId=site['webId'])
        return review, dict(version=package, doctor=doctor, seed=17, ticks=210, compilerError=f'CS0103 {location}',
                            firstVerifiedMs=first_ms, warmEditMs=edit_ms, firstDifference=change['difference'],
                            webBytes=site['bytes'])


def install(work, package):
    version = ElementTree.parse(ROOT / 'src/Mantis.Cli/Mantis.Cli.csproj').findtext('.//Version')
    assert package.name == f'Mantis.Cli.Local.{version}.nupkg'
    feed = work / 'packages'
    feed.mkdir()
    shutil.copyfile(package, feed / package.name)
    subprocess.run(['dotnet', 'tool', 'install', 'Mantis.Cli.Local', '--tool-path', './tools', '--source', './packages',
                    '--version', version], cwd=work, check=True, timeout=120, env=dict(ENV, NUGET_PACKAGES=str(work / 'cache')))
    cli = [work / 'tools' / ('mantis.exe' if os.name == 'nt' else 'mantis')]
    assert subprocess.check_output([*cli, '--version'], cwd=work, env=ENV, text=True).strip() == version
    return cli, version


def browser_review(review, result, out):
    from cinematic_smoke import site
    from playwright.sync_api import expect, sync_playwright
    with site(Path(review['directory']), None) as url, sync_playwright() as p:
        browser = p.chromium.launch(executable_path=os.getenv('CHROMIUM_PATH'),
                                    args=['--enable-unsafe-swiftshader', '--use-angle=swiftshader'])
        page = browser.new_page(viewport={'width': 980, 'height': 680})
        page.set_default_timeout(60000)
        errors = []
        page.on('pageerror', lambda error: errors.append(str(error)))
        page.goto(url + review['pinned'])
        page.locator('#after .play').click()
        page.wait_for_selector('body[data-ready]')
        expect(page.locator('body')).to_have_attribute('data-seed', '17')
        expect(page.locator('#check')).to_contain_text('Matches trace')
        expect(page.locator('#tick')).to_have_text('Tick 15')
        expect(page.locator('#flat')).to_have_attribute('aria-pressed', 'true')
        if out:
            page.screenshot(path=out / 'tick-15.png')
        page.context.set_offline(True)
        page.locator('#switch').click()
        expect(page.locator('#mode')).to_have_text('Live')
        page.wait_for_function('Number(document.querySelector("#tick").textContent.split(" ")[1]) > 15')
        assert not errors, errors
        result.update(chromium=browser.version, pinnedTick=15, offlineTakeover=True)
        browser.close()
    if out:
        (out / 'session.json').write_text(json.dumps(result, indent=2) + '\n')
        shutil.copytree(review['directory'], out / 'review')
    print('Installed package passed MCP setup, repair, replay comparison, web review and offline takeover.')


if __name__ == '__main__':
    if not __debug__:
        raise SystemExit('Run without Python optimization to enable assertions.')
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--package', type=Path, help='Test an isolated SDK installation including WebGL review.')
    parser.add_argument('--out', type=Path, help='Keep the synthetic review in a new directory.')
    args = parser.parse_args()
    if args.out:
        if not args.package:
            parser.error('--out requires --package')
        args.out.mkdir(parents=True)
    with tempfile.TemporaryDirectory(prefix='Mantis agent iteration ') as folder:
        (Path(folder) / 'global.json').write_bytes((ROOT / 'global.json').read_bytes())
        cli, version = install(Path(folder), args.package) if args.package else (CLI, None)
        project = Path(folder) / 'Tidepool'
        created = subprocess.run([*cli, 'new', project], cwd=folder, env=ENV, capture_output=True,
                                 text=True, timeout=60)
        assert created.returncode == 0 and json.loads(created.stdout)['title'] == project.name, created
        with subprocess.Popen([*cli, 'mcp', '--project', project], cwd=folder, env=ENV,
                              stdin=subprocess.PIPE, stdout=subprocess.PIPE, text=True,
                              start_new_session=os.name == 'posix') as process:
            watchdog = threading.Timer(600 if version else 300, stop_server, [process])
            watchdog.start()
            try:
                evidence = exercise(process, project, version)
                process.stdin.close()
                assert process.wait(timeout=30) == 0
            finally:
                watchdog.cancel()
                stop_server(process)
        if args.package:
            review, result = evidence
            result['sha256'] = hashlib.sha256(args.package.read_bytes()).hexdigest()
            browser_review(review, result, args.out)
