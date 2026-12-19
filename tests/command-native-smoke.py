"""Exercise the actual SDL window and controller loop under an isolated X server."""
import json
import math
import os
from pathlib import Path
import shutil
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'


def run(*args, probe=None):
    command = ['dotnet', *args]
    env = dict(os.environ, MANTIS_ROOT=str(ROOT), XDG_RUNTIME_DIR=str(work), XDG_DATA_HOME=str(work / 'data'))
    env.pop('MANTIS_PROBE', None)
    if probe:
        env.update(MANTIS_VIDEO_DRIVER='x11', MANTIS_AUDIO_DRIVER='dummy', MANTIS_PROBE=probe)
        command = ['xvfb-run', '-a', *command]
    if not env.get('VK_DRIVER_FILES'):
        env['VK_DRIVER_FILES'] = str(next(Path('/usr/share/vulkan/icd.d').glob('lvp_icd*.json')))
    return json.loads(subprocess.check_output(command, cwd=work, env=env, timeout=60 if probe else 240))


def check_controls(rows):
    first = rows[0]
    assert (first['moveX'], first['moveY'], first['lean']) == (1, 1, -1), first
    assert math.isclose(first['lookX'], .020) and math.isclose(first['lookY'], .010), first
    held = {'sprint', 'crouch', 'prone', 'aim', 'fire', 'interact', 'reload', 'vault', 'use', 'inventory'}
    assert set(first['held']) == held and set(first['pressed']) == held | {'jump'}, first
    assert first['released'] == ['jump'], first
    assert set(rows[1]['held']) == held and rows[1]['moveY'] == 1, rows[1]
    assert all(not {'lookX', 'lookY', 'pressed'}.intersection(row) for row in rows[1:]), rows
    assert any(row.get('moveX') == 1 and 'moveY' not in row and set(row['held']) == held for row in rows)
    assert [set(row['released']) for row in rows[1:] if 'released' in row] == [held], rows
    assert rows[-1] == {}, rows[-1]


def check_pad(rows, action='jump'):
    active = [row for row in rows if 'moveX' in row]
    expected = {action, 'sprint', 'aim', 'fire', 'pause', 'inventory'}
    assert len(active) >= 2 and set(active[0]['pressed']) == expected, rows
    for row in active:
        assert math.isclose(row['moveX'], (16384 / 32767 - .18) / .82), row
        assert row['moveY'] == 1 and row['lean'] == 1 and math.isclose(row['lookX'], .05), row
        assert math.isclose(row['lookY'], .05 * (.5 - .18) / .82), row
    assert sum('pressed' in row for row in rows) == 1, rows
    assert any(row.get('held') == [action] and 'moveX' not in row for row in rows), rows
    assert [set(row['released']) for row in rows if 'released' in row] == [expected - {action}, {action}], rows
    assert rows[-1] == {}, rows[-1]


with tempfile.TemporaryDirectory(prefix='mantis-command-') as tmp:
    work = Path(tmp)
    (work / 'Assets').mkdir()
    (work / 'Assets/manifest.json').write_text('{}')
    shutil.copy(Path(__file__).with_name('command-native-fixture.cs'), work / 'Game.cs')
    # The probe uses the same SDL assembly as the desktop host to attach a virtual pad.
    (work / 'Game.csproj').write_text('''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="$(MantisRoot)/src/Mantis.Game/Mantis.Game.csproj" />
    <ProjectReference Include="$(MantisRoot)/src/Mantis.Native/Mantis.Native.csproj" />
    <EmbeddedResource Include="Assets/**/*" LogicalName="%(Identity)" WithCulture="false" />
  </ItemGroup>
</Project>''')
    trace = run(CLI, 'run', '--project', work, '--trace', '--verify')
    assert trace['verified'] and trace['tick'] == 12, trace
    (work / 'trace.json').write_text(json.dumps(trace))
    args = ['--from', 'trace.json', '--tick', '12', '--width', '320', '--height', '180']
    shot = run(CLI, 'capture', '--project', work, '--out', 'probe.png', *args)
    assert shot['state'] == trace['state']
    host = work / 'obj/mantis/desktop/bin/Release/net11.0/Desktop.dll'
    for mode in ['controls', 'pad', 'replay', 'live']:
        result = run(host, 'play', *args, probe=mode)
        assert result['followingReplay'] == (mode == 'replay') and result['view'] == '3d', result
        rows = result['state']['probe']['samples']
        if mode == 'controls':
            check_controls(rows[12:])
        elif mode == 'pad':
            check_pad(rows[12:])
        elif mode == 'replay':
            assert result['state'] == trace['state'], rows
        else:
            assert len(rows) >= 12 and all(row == {} for row in rows), rows
        print(f'Passed native command input ({mode})', flush=True)

    # Install keyboard and controller remaps, then launch new processes. The
    # pre-existing recording includes a logical reload at tick 8.
    changed = run(host, 'play', *args, '--bind', 'KeyW=KeyI,KeyR=KeyJ',
                  '--swap', 'PadSouth=PadWest', probe='remapped')
    check_controls(changed['state']['probe']['samples'][12:])
    check_pad(run(host, 'play', *args, probe='rebound-pad')['state']['probe']['samples'][12:], 'reload')
    assert run(host, 'play', *args, probe='replay')['state'] == trace['state']
    # If one change conflicts, don't persist earlier edits from the same request.
    rejected = subprocess.run(['dotnet', host, 'play', '--bind', 'KeyJ=KeyH,Space=KeyF'], cwd=work,
                              env=dict(os.environ, XDG_DATA_HOME=str(work / 'data')),
                              capture_output=True, text=True, timeout=20)
    assert rejected.returncode == 2 and 'already controls Interact' in rejected.stderr, rejected
    invalid = subprocess.run(['dotnet', host, 'play', '--bind', 'reset', '--quality', 'typo'], cwd=work,
                             env=dict(os.environ, XDG_DATA_HOME=str(work / 'data')),
                             capture_output=True, text=True, timeout=20)
    assert invalid.returncode == 2 and '--quality expects' in invalid.stderr, invalid
    check_controls(run(host, 'play', *args, probe='remapped')['state']['probe']['samples'][12:])
    check_controls(run(host, 'play', *args, '--bind', 'reset', probe='controls')['state']['probe']['samples'][12:])
    check_pad(run(host, 'play', *args, probe='pad')['state']['probe']['samples'][12:])
    print('Passed persistent SDL command bindings, conflict rollback and historical replay.')
