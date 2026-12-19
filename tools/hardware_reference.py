"""Collect fixed native frames, record a human decision and compare without a GPU."""
import argparse
from datetime import datetime, timezone
import hashlib
from io import BytesIO
import json
import math
from pathlib import Path
import re
import subprocess
import sys
import tempfile

from PIL import Image, ImageChops

FORMAT = 'mantis.desktop-frame/1'
REVIEW = 'mantis.frame-review/1'
PRESETS = ('review', 'standard', 'cinematic')
# A driver string can rule a device out. It cannot attest to a physical GPU.
SOFTWARE = re.compile(r'llvmpipe|lavapipe|swiftshader|softpipe|software|\bwarp\b|basic render|'
                      r'virtualbox|virgl|virtio|vmware|\bcpu\b|\blvp\b|swrast', re.I)
UNKNOWN = re.compile(r'\b(unknown|unavailable|n/a|none|generic|unspecified)\b', re.I)
FIXED = ('scenario', 'build', 'rendererBuild', 'seed', 'runId', 'tick', 'state', 'completed',
         'succeeded', 'view', 'yaw', 'width', 'height', 'quality', 'stages', 'hdrStatus', 'worldFormat')
LAST = ('tick', 'width', 'height', 'view', 'yaw', 'stages', 'hdrStatus', 'worldFormat')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def text(value):
    return isinstance(value, str) and bool(value.strip())


def valid_int(n, lo=0, hi=2**63 - 1):
    return type(n) is int and lo <= n <= hi


def finite(n):
    return type(n) in (int, float) and math.isfinite(n)


def sha(data):
    return hashlib.sha256(data).hexdigest()


def serialize(value):
    return (json.dumps(value, allow_nan=False, sort_keys=True, ensure_ascii=False) + '\n').encode()


def parse(data):
    def unique(entries):
        result = dict(entries)
        require(len(result) == len(entries), 'Duplicate JSON keys')
        return result

    obj = json.loads(data, object_pairs_hook=unique)
    require(isinstance(obj, dict), 'Expected a JSON object')
    serialize(obj)  # Reject NaN and infinity, including nested state fields.
    return obj


def save(path, data):
    with path.open('xb') as out:
        out.write(data)


def same(a, b, keys, source):
    mismatch = [k for k in keys if serialize(a[k]) != serialize(b[k])]
    require(not mismatch, f'{source} mismatch: {", ".join(mismatch)}')


def check_frame(frame, exposure):
    require(all(k in frame for k in FIXED), 'Incomplete desktop receipt')
    require(frame['followingReplay'] is True and isinstance(frame['state'], dict) and text(frame['scenario']),
            'Expected replay-following project state')
    require(re.fullmatch(r'[0-9a-f]{32}(/[0-9a-f]{32}){2}', frame['build']) and
            re.fullmatch(r'[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}', frame['rendererBuild']),
            'Invalid game or renderer build')
    require(frame['runId'] is None or re.fullmatch('[0-9a-f]{32}', frame['runId']), 'Invalid trace runId')
    require(valid_int(frame['tick']) and valid_int(frame['seed'], -2**31, 2**31 - 1)
            and type(frame['completed']) is bool and type(frame['succeeded']) is bool, 'Invalid replay metadata')
    require(frame['view'] in ('2d', '3d') and finite(frame['yaw']) and
            valid_int(frame['width'], 320, 4096) and valid_int(frame['height'], 180, 4096), 'Invalid view')
    quality, stages = frame['quality'], frame['stages']
    require(isinstance(stages, list) and 'opaque' in stages and
            stages == [s for s in ('shadow', 'opaque', 'transparent', 'postProcess', 'hud') if s in stages],
            'Invalid render stages')
    edge = 1024 if quality['preset'] == 'review' else 2048
    require(quality['preset'] in PRESETS and quality['shadowSize'] == (edge if 'shadow' in stages else 0)
            and valid_int(quality['samples']) and quality['samples'] in (1, 2, 4)
            and (quality['preset'] == 'cinematic' or quality['samples'] == 1), 'Expected a fixed quality preset')
    hdr = frame['hdrStatus']
    require((exposure is None and hdr == 'off') or
            (finite(exposure) and -12 <= exposure <= 12 and hdr in ('active', 'fallback')
             and 'shadow' in stages and 'postProcess' in stages), 'Exposure does not match HDR mode')
    require(frame['worldFormat'] == ('rgba16f' if hdr == 'active' else 'rgba8')
            and (text(frame['hdrReason']) if hdr == 'fallback' else frame['hdrReason'] is None),
            'Inconsistent HDR format or fallback reason')


def profile_for(receipt, benchmark):
    if benchmark is None:
        return None
    same(receipt, benchmark, (*FIXED, 'driver', 'followingReplay', 'targetCount', 'hdrReason'), 'Benchmark')
    m = benchmark['measurements']
    last = m['lastFrame']
    same(receipt, last, LAST, 'Benchmark last frame')
    matrix = last['viewProjection']
    require(isinstance(matrix, list) and len(matrix) == 16 and all(map(finite, matrix)), 'Invalid camera matrix')
    require(benchmark['path'] is None and valid_int(m['frames'], 1, min(36000, receipt['tick']))
            and last['textures']['targetCount'] == receipt['targetCount'], 'Inconsistent benchmark metadata')
    counts = {k: m[k] for k in ('frames', 'peakWorkingSetBytes', 'totalUploadBytes')}
    counts.update({k: last[k] for k in ('uploadedBytes', 'geometryBytes', 'triangles', 'drawCalls')})
    counts.update({k: last['textures'][k] for k in ('atlasBytes', 'targetBytes', 'targetCount')})
    times = {k: m[k] for k in ('firstFrameMs', 'medianMs', 'p95Ms', 'p99Ms', 'worstMs')}
    require(all(map(valid_int, counts.values())) and all(finite(n) and n >= 0 for n in times.values())
            and times['medianMs'] <= times['p95Ms'] <= times['p99Ms'] <= times['worstMs'],
            'Invalid memory or timing measurements')
    return {**counts, **times, 'viewProjection': matrix, 'gpuStatus': m['gpuStatus']}


def inspect(record, png):
    require(record['format'] == FORMAT and record['pngSha256'] == sha(png), 'Wrong format or PNG checksum')
    receipt = record['capture']
    require(text(receipt['path']) and receipt['measurements'] is None and valid_int(receipt['targetCount']),
            'Expected a desktop capture sidecar')
    check_frame(receipt, record['exposureStops'])
    match = re.fullmatch(r'(?:SDL|WebGPU wgpu-native) \d+(?:\.\d+){2,3} / (vulkan|metal|d3d12) / (.+)', receipt['driver'], re.I)
    require(match and text(match[2]), 'Expected a native Vulkan, Metal or D3D12 driver and adapter')
    require(all(text(record[k]) for k in ('os', 'driverVersion', 'revision')) and
            type(record['physicalConfirmed']) is bool, 'Missing device or revision metadata')
    device = {k: record[k] for k in ('os', 'driverVersion')}
    device.update(driver=receipt['driver'], backend=match[1].lower(), adapter=match[2])
    source = 'software' if SOFTWARE.search(match[2]) else 'unverified'
    if record['physicalConfirmed']:
        require(source != 'software' and not UNKNOWN.search(match[2]) and not UNKNOWN.search(record['driverVersion']),
                'Cannot confirm software or an unidentified adapter/driver')
        source = 'operator-confirmed'
    device['source'] = source
    with Image.open(BytesIO(png), formats=['PNG']) as image:
        require(image.size == (receipt['width'], receipt['height']) and image.mode == 'RGBA'
                and png[24] == 8 and image.n_frames == 1, 'Expected one RGBA8 PNG matching receipt dimensions')
        image.load()
    summary = dict(recordSha256=sha(serialize(record)), pngSha256=sha(png), device=device,
                   revision=record['revision'], exposureStops=record['exposureStops'],
                   frame={k: receipt[k] for k in FIXED if k != 'state'},
                   stateSha256=sha(serialize(receipt['state'])), hdrReason=receipt['hdrReason'],
                   profile=profile_for(receipt, record['benchmark']))
    return summary, image


def load(directory):
    record = parse((directory / 'record.json').read_bytes())
    summary, image = inspect(record, (directory / 'frame.png').read_bytes())
    return record['capture'], summary, image


def acquire(args, work):
    player = args.player.resolve(strict=True)
    prefix = ['dotnet', player] if player.suffix.lower() == '.dll' else [player]
    common = ['--width', str(args.width), '--height', str(args.height), '--view', args.view,
              '--yaw', str(args.yaw), '--quality', args.quality]
    common += ['--from', args.trace.resolve(strict=True)] if args.trace else ['--seed', str(args.seed)]
    require(valid_int(args.frames, 0, min(args.tick, 36000)), 'Expected 0 <= frames <= tick and frames <= 36000')

    def invoke(*command):
        return parse(subprocess.check_output([*prefix, *command, *common], timeout=1800))

    png = work / 'frame.png'
    receipt = invoke('capture', '--tick', str(args.tick), '--out', png)
    require(Path(receipt['path']).resolve() == png.resolve() and receipt == parse(Path(str(png) + '.json').read_bytes()),
            'Capture path, stdout and sidecar disagree')
    require(receipt['tick'] == args.tick and receipt['quality']['preset'] == args.quality and
            math.isclose(receipt['yaw'], args.yaw, rel_tol=1e-6, abs_tol=1e-7) and
            (receipt['width'], receipt['height'], receipt['view']) == (args.width, args.height, args.view) and
            (receipt['runId'] is not None if args.trace else receipt['runId'] is None and receipt['seed'] == args.seed),
            'Desktop capture did not honor the requested replay or view')
    benchmark = None
    if args.frames:
        benchmark = invoke('benchmark', '--tick', str(args.tick - args.frames), '--frames', str(args.frames))
        require(benchmark['measurements']['frames'] == args.frames, 'Unexpected measured frame count')
    return png.read_bytes(), receipt, benchmark


def collect(args):
    require(not args.out.exists(), 'Choose a new output directory')
    if args.command == 'capture':
        with tempfile.TemporaryDirectory(prefix='mantis-reference-') as tmp:
            png, receipt, benchmark = acquire(args, Path(tmp))
    else:
        png = args.png.read_bytes()
        receipt = parse(Path(str(args.png) + '.json').read_bytes())
        require(receipt['path'].replace('\\', '/').split('/')[-1] == args.png.name, 'PNG name and receipt disagree')
        benchmark = parse(args.benchmark.read_bytes()) if args.benchmark else None
    record = dict(format=FORMAT, capture=receipt, benchmark=benchmark, pngSha256=sha(png),
                  os=args.os, driverVersion=args.driver_version, revision=args.revision,
                  exposureStops=None if args.exposure == 'off' else float(args.exposure),
                  physicalConfirmed=args.confirm_physical)
    summary, _ = inspect(record, png)
    args.out.mkdir(parents=True)
    save(args.out / 'frame.png', png)
    save(args.out / 'record.json', serialize(record))
    return summary


def tolerance(values):
    require(isinstance(values, list) and len(values) == 4 and all(valid_int(x, 0, 255) for x in values),
            'Each RGBA tolerance must be an integer from 0 to 255')
    return values


def eligible(receipt, summary):
    require(summary['device']['source'] == 'operator-confirmed' and receipt['hdrStatus'] != 'fallback',
            'Only explicitly confirmed physical devices without HDR fallback can use a reviewed comparison')


def review(args):
    receipt, summary, _ = load(args.reference)
    eligible(receipt, summary)
    require(text(args.reviewer), 'Provide the actual reviewer')
    decision = dict(format=REVIEW, recordSha256=summary['recordSha256'], reviewer=args.reviewer,
                    utc=datetime.now(timezone.utc).isoformat(), tolerance=tolerance(args.tolerance))
    raw = serialize(decision)
    save(args.reference / 'review.json', raw)
    return dict(reviewSha256=sha(raw), **decision)


def diff(left, right, limits):
    errors = ImageChops.difference(left, right)
    peak = failed = Image.new('L', left.size)
    area = left.width * left.height
    channels = {}
    for key, band, limit in zip('RGBA', errors.split(), limits, strict=True):
        hist = band.histogram()
        channels[key] = dict(max=band.getextrema()[1], over=sum(hist[limit + 1:]),
                             meanAbsolute=sum(i * n for i, n in enumerate(hist)) / area)
        peak = ImageChops.lighter(peak, band)
        failed = ImageChops.lighter(failed, band.point(lambda x: 255 if x > limit else 0))
    result = dict(channels=channels, changedPixels=area - peak.histogram()[0],
                  failedPixels=failed.histogram()[255], failedBounds=failed.getbbox())
    return result, Image.merge('RGB', (failed, peak, errors.getchannel('A')))


def compare(args):
    before, reference, left = load(args.reference)
    after, candidate, right = load(args.candidate)
    same(before, after, FIXED, 'Frame')
    same(reference, candidate, ('revision', 'exposureStops'), 'Source')
    if not args.cross_device:
        same(reference['device'], candidate['device'], reference['device'], 'Device')
    delta = None
    if reference['profile']:
        require(candidate['profile'], 'The reference includes a benchmark. Supply a matching candidate benchmark.')
        same(reference['profile'], candidate['profile'], ('viewProjection', 'frames'), 'Camera or workload')
        delta = {key: candidate['profile'][key] - value for key, value in reference['profile'].items()
                 if key.endswith(('Ms', 'Bytes'))}
    if args.review:
        eligible(before, reference)
        eligible(after, candidate)
        raw = (args.reference / 'review.json').read_bytes()
        decision = parse(raw)
        require(sha(raw) == args.review and decision['format'] == REVIEW and text(decision['reviewer'])
                and decision['recordSha256'] == reference['recordSha256'], 'Review hash or reference mismatch')
        limits = tolerance(decision['tolerance'])
    else:
        limits = tolerance(args.diagnostic)
    result, heatmap = diff(left, right, limits)
    report = dict(mode='reviewed-comparison' if args.review else 'diagnostic', reviewSha256=args.review,
                  reference=reference, candidate=candidate, tolerance=limits, measurementDelta=delta, **result)
    if args.out:
        args.out.mkdir(parents=True)
        with (args.out / 'difference.png').open('xb') as out:
            heatmap.save(out, 'PNG')
        save(args.out / 'comparison.json', serialize(report))
    return report


def run(argv):
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command', required=True)
    capture = commands.add_parser('capture', help='run a trusted prebuilt Desktop executable or DLL')
    capture.add_argument('player', type=Path)
    capture.add_argument('--tick', type=int, required=True)
    capture.add_argument('--frames', type=int, default=0, help='measure N frames ending at tick')
    capture.add_argument('--quality', required=True, choices=PRESETS)
    capture.add_argument('--view', choices=('2d', '3d'), default='3d')
    capture.add_argument('--yaw', type=float, default=0)
    capture.add_argument('--width', type=int, default=1280)
    capture.add_argument('--height', type=int, default=720)
    source = capture.add_mutually_exclusive_group()
    source.add_argument('--seed', type=int, default=0)
    source.add_argument('--from', dest='trace', type=Path)
    record = commands.add_parser('import', help='read a matching desktop PNG and .png.json without execution')
    record.add_argument('png', type=Path)
    record.add_argument('--benchmark', type=Path)
    for cmd in (capture, record):
        cmd.add_argument('--out', type=Path, required=True)
        cmd.add_argument('--revision', required=True)
        cmd.add_argument('--os', required=True)
        cmd.add_argument('--driver-version', required=True)
        cmd.add_argument('--exposure', default='off', help='HDR stops, or off')
        cmd.add_argument('--confirm-physical', action='store_true', help='operator attests this ran on a real device')
    decision = commands.add_parser('review', help='record an existing human review')
    decision.add_argument('reference', type=Path)
    decision.add_argument('--reviewer', required=True)
    rgba = dict(type=int, nargs=4, metavar=('R', 'G', 'B', 'A'))
    decision.add_argument('--tolerance', required=True, **rgba)
    check = commands.add_parser('compare', help='verify metadata and compare RGBA pixels')
    check.add_argument('reference', type=Path)
    check.add_argument('candidate', type=Path)
    check.add_argument('--out', type=Path)
    check.add_argument('--cross-device', action='store_true', help='allow different device, OS or driver records')
    mode = check.add_mutually_exclusive_group(required=True)
    mode.add_argument('--review', metavar='REVIEW_SHA256', help='pin an externally recorded human decision')
    mode.add_argument('--diagnostic', help='unreviewed comparison only', **rgba)
    args = parser.parse_args(argv)
    result = {'capture': collect, 'import': collect, 'review': review, 'compare': compare}[args.command](args)
    print(serialize(result).decode(), end='')
    return int(bool(result.get('failedPixels')))


def main(argv=None):
    try:
        return run(argv)
    except (OSError, ValueError, TypeError, KeyError, IndexError, OverflowError, AttributeError,
            Image.DecompressionBombError, subprocess.SubprocessError) as exc:
        print(f'Hardware reference error: {exc}', file=sys.stderr)
        return 2


if __name__ == '__main__':
    sys.exit(main())
