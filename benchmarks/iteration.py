"""Measure the headless developer workflow using fresh generated games and real CLI processes."""
import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import platform
import shutil
from statistics import median
import struct
import subprocess
import sys
import tempfile
import time
import zlib

ROOT = Path(__file__).resolve().parents[1]
CLI = ROOT / 'src/Mantis.Cli/bin/Release/net11.0/mantis.dll'
ENV = {k: v for k, v in os.environ.items() if k not in ('DISPLAY', 'WAYLAND_DISPLAY', 'MANTIS_ROOT')}
ENV.update(DOTNET_NOLOGO='1', DOTNET_CLI_TELEMETRY_OPTOUT='1',
           DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='true', MSBUILDDISABLENODEREUSE='1',
           DOTNET_CLI_USE_MSBUILD_SERVER='0', UseSharedCompilation='false', NuGetAudit='false')
SCHEMA = 'mantis.iteration/1'
METRICS = ('create', 'coldBuild', 'noChange', 'edit', 'assetChange', 'assetCached', 'inspectLate')


def require(ok, message):
    if not ok:
        raise ValueError(message)


def fixture_hash():
    digest = hashlib.sha256()
    for path in sorted([ROOT / 'tests/trace-soak-fixture.cs', ROOT / 'templates/game/Game.csproj',
                        ROOT / 'templates/game/Assets/manifest.json', *(ROOT / 'templates/game').glob('*.cs')]):
        digest.update(path.relative_to(ROOT).as_posix().encode() + b'\0')
        digest.update(hashlib.sha256(path.read_bytes()).digest())
    return digest.hexdigest()


def environment(label):
    def read(name):
        file = Path(name)
        return file.read_text().strip() if file.is_file() else None

    def dotnet(*options):
        return subprocess.check_output(['dotnet', *options], cwd=ROOT, env=ENV, text=True, timeout=30).strip()

    runtimes = [line.split(' [')[0] for line in dotnet('--list-runtimes').splitlines()
                if line.startswith('Microsoft.NETCore.App 10.')]
    cpu = next((line.partition(':')[2].strip() for line in (read('/proc/cpuinfo') or '').splitlines()
                if line.startswith('model name')), platform.processor())
    return dict(label=label, os=platform.system(), kernel=platform.release(), arch=platform.machine(),
                cpu=cpu, affinity=sorted(os.sched_getaffinity(0)) if hasattr(os, 'sched_getaffinity') else None,
                quota=read('/sys/fs/cgroup/cpu.max'), memory=read('/sys/fs/cgroup/memory.max'),
                processorCount=ENV.get('DOTNET_PROCESSOR_COUNT'), sdk=dotnet('--version'), runtimes=runtimes,
                python=platform.python_version(), configuration='Release', sharedCompilation=False)


def sprite(phase):
    def chunk(tag, data):
        return struct.pack('>I', len(data)) + tag + data + struct.pack('>I', zlib.crc32(tag + data))

    # Two deterministic 256x256 RGBA checkerboards with different palettes.
    colors = (bytes([22, 76, 148, 255]), bytes([220, 137 + phase, 60, 255]))
    pixels = b''.join(b'\0' + b''.join(colors[(x ^ y) & 1] * 16 for x in range(16))
                      for y in range(16) for _ in range(16))
    return (b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', 256, 256, 8, 6, 0, 0, 0))
            + chunk(b'IDAT', zlib.compress(pixels)) + chunk(b'IEND', b''))


def summary(samples):
    require(isinstance(samples, list) and samples and all(type(x) in (float, int) and math.isfinite(x)
            and x > 0 for x in samples), 'Expected finite positive samples in milliseconds')
    center = median(samples)
    return dict(samplesMs=samples, medianMs=round(center, 3),
                p95Ms=sorted(samples)[math.ceil(.95 * len(samples)) - 1],
                madMs=round(median(abs(x - center) for x in samples), 3))


def compare(reference, candidate):
    # Compare raw samples. Never trust derived statistics from an old report.
    for key in ('schema', 'environment', 'fixture', 'trials', 'warmups'):
        require(candidate[key] == reference[key], f'Incompatible {key}')
    count = candidate['trials']
    require(candidate['schema'] == SCHEMA and candidate['environment']['label'] and count >= 5,
            'Budget checks require a named runner and at least five trials')
    failures = []
    for name in METRICS:
        old, new = [summary(report['metrics'][name]['samplesMs']) for report in (reference, candidate)]
        for result in (old, new):
            require(len(result['samplesMs']) == count, f'Incorrect trial count for {name}')
            require(result['madMs'] <= result['medianMs'] * .15, f'Unstable {name} timings. Repeat on a quiet runner.')
        # CLI startup and short file operations have a larger fixed component of scheduling noise.
        limit = round(old['medianMs'] * 1.20 + 25, 3)
        if new['medianMs'] > limit:
            failures.append(dict(metric=name, allowedMs=limit, observedMs=new['medianMs']))
    return failures


def measure(folder, trials, label):
    require(CLI.is_file(), 'Build the Release CLI first.')
    runner = environment(label)
    times = {key: [] for key in METRICS}
    shutil.copyfile(ROOT / 'global.json', folder / 'global.json')

    def invoke(*args, metric=None):
        start = time.perf_counter_ns()
        result = subprocess.run(['dotnet', CLI, *args], cwd=folder, env=ENV,
                                capture_output=True, timeout=240, text=True)
        ms = (time.perf_counter_ns() - start) / 1e6
        require(result.returncode == 0, f'{args[0]} failed. {result.stderr} {result.stdout[:1500]}')
        if metric:
            times[metric].append(round(ms, 3))
        return json.loads(result.stdout)

    # Creating the archive is setup. The reported lookup includes CLI startup.
    game, archive = folder / 'Endurance', folder / 'hour'
    game.mkdir()
    shutil.copyfile(ROOT / 'templates/game/Game.csproj', game / 'Game.csproj')
    shutil.copyfile(ROOT / 'tests/trace-soak-fixture.cs', game / 'Game.cs')
    shutil.copytree(ROOT / 'templates/game/Assets', game / 'Assets')
    trace = invoke('run', '--project', game, '--verify', '--expect-complete', '--segments', archive)
    require(trace['verified'] and trace['tick'] == 216000 and trace['state']['agent']['pulses'] == 900,
            'Endurance recording failed')

    for i in range(trials + 1):
        print('Warmup' if i == 0 else f'Trial {i}/{trials}', file=sys.stderr, flush=True)
        project = folder / str(i) / 'Duck Patrol'
        created = invoke('new', project, metric='create')
        require(created['title'] == 'Duck Patrol', 'Unexpected project title')
        source = project / 'Game.cs'
        original = source.read_text()
        require(original.count('RescueRange = 1') == 1, 'Unexpected starter game')

        def run(metric, rescued):
            path = project.parent / (metric + '.json')
            outcome = invoke('run', '--project', project, '--seed', '17', '--verify', '--expect-complete',
                             '--save', path, metric=metric)
            require(outcome['verified'] and outcome['succeeded'] and outcome['tick'] == 210,
                    f'Invalid run in {metric}')
            frames = json.loads(path.read_bytes())['frames']
            require(frames[15]['state']['duck-1']['rescued'] is rescued, f'Stale behavior in {metric}')
            return outcome['build']

        first = run('coldBuild', False)
        require(run('noChange', False) == first, 'Unchanged build has changed identity')
        source.write_text(original.replace('RescueRange = 1', 'RescueRange = 2'))
        require(run('edit', True) != first, 'Edited build has old identity')

        art = project / 'Art'
        art.mkdir()
        (art / 'prepare.json').write_text('{"sprites":{"tile":"tile.png"},"license":"MIT"}')
        (art / 'tile.png').write_bytes(sprite(0))
        prepare = ['prepare', '--project', project]
        initial = invoke(*prepare)
        atlas = project / 'Assets/Prepared/atlas.png'
        before = atlas.read_bytes()
        (art / 'tile.png').write_bytes(sprite(1))
        changed = invoke(*prepare, metric='assetChange')
        require(not changed['cached'] and not changed['atlasReused'] and changed['changed'] == ['tile.png']
                and changed['fingerprint'] != initial['fingerprint'] and atlas.read_bytes() != before,
                'Changed sprite did not rebuild the atlas')
        cached = invoke(*prepare, metric='assetCached')
        require(cached['cached'] and cached['fingerprint'] == changed['fingerprint'], 'Asset cache miss')
        late = invoke('inspect', archive, 'marker', '--tick', '215999', metric='inspectLate')
        require(late['lastChange'] == {'tick': 240, 'previous': {'active': False}}, 'Incorrect late marker')

    revision = subprocess.run(['git', 'rev-parse', 'HEAD'], cwd=ROOT, capture_output=True, text=True)
    return dict(schema=SCHEMA, revision=revision.stdout.strip() or None,
                cliSha256=hashlib.sha256(CLI.read_bytes()).hexdigest(), environment=runner,
                fixture=fixture_hash(), trials=trials, warmups=1,
                metrics={key: summary(values[1:]) for key, values in times.items()})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--trials', type=int, choices=range(1, 101), metavar='N', default=5)
    parser.add_argument('--runner', help='Stable dedicated runner identity. Omit on shared CI.')
    parser.add_argument('--baseline', type=Path, help='Compare against a previous report on this runner')
    parser.add_argument('--out', type=Path, help='New report file. Otherwise print JSON to stdout.')
    options = parser.parse_args()
    if options.baseline and (not options.runner or options.trials < 5):
        parser.error('Comparison requires --runner and at least five trials.')
    if options.out and options.out.exists():
        parser.error('Choose a new path for --out.')
    reference = json.loads(options.baseline.read_bytes()) if options.baseline else None
    with tempfile.TemporaryDirectory(prefix='Mantis timing ') as folder:
        report = measure(Path(folder), options.trials, options.runner)
    if options.baseline:
        report['regressions'] = compare(reference, report)
    payload = json.dumps(report, indent=2, allow_nan=False)
    if options.out:
        options.out.parent.mkdir(exist_ok=True, parents=True)
        with options.out.open('x', encoding='utf-8') as f:
            print(payload, file=f)
    else:
        print(payload)
    if report.get('regressions'):
        print(json.dumps(report['regressions']), file=sys.stderr)
        return 1
    return 0


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (OSError, KeyError, TypeError, ValueError, OverflowError, subprocess.SubprocessError) as exc:
        print(f'Benchmark error. {exc}', file=sys.stderr)
        sys.exit(2)
