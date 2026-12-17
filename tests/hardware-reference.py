"""Synthetic SDL records only. No GPU, network, real player or reviewer required."""
from contextlib import redirect_stdout, redirect_stderr
from io import StringIO
import json
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest.mock import patch

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
from tools import hardware_reference as tool

SOFTWARE = 'SDL 3.4.20 / vulkan / llvmpipe (LLVM 19.1.7, 256 bits)'
SIMULATED = 'SDL 3.4.20 / metal / Fixture GPU'
METADATA = ['--revision', 'fixture-1', '--os', 'Fixture OS 1', '--driver-version', '1.0']
BLACK = (0, 0, 0, 255)


def receipt(png, driver=SOFTWARE, **overrides):
    frame = dict(scenario='Fixture', path=str(png), view='3d', yaw=0, width=320, height=180, tick=30,
                 state={'door': {'open': True}}, completed=False, succeeded=False, seed=0, runId=None,
                 followingReplay=True, build='/'.join(c * 32 for c in 'abc'), driver=driver,
                 rendererBuild='01234567-89ab-cdef-0123-456789abcdef', targetCount=3, targetReleases=0,
                 stages=['shadow', 'opaque'], quality=dict(preset='review', shadowSize=1024, samples=1),
                 worldFormat='rgba8', hdrStatus='off', hdrReason=None, measurements=None, audio=None)
    frame.update(overrides)
    return frame


def profile(frame):
    last = {k: frame[k] for k in tool.LAST}
    last.update(viewProjection=[1, 0, 0, 0] * 4, drawCalls=3, triangles=6, uploadedBytes=80, geometryBytes=400,
                textures=dict(atlasBytes=4, targetBytes=4655104, targetCount=3))
    return dict(frame, path=None, measurements=dict(
        lastFrame=last, frames=3, peakWorkingSetBytes=50000000, totalUploadBytes=240, gpuStatus='unavailable',
        firstFrameMs=10, medianMs=3, p95Ms=4, p99Ms=4, worstMs=4))


class References(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.work = Path(temp.name)
        self.png = self.work / 'frame.png'

    def cli(self, *args, code=0, error=''):
        with redirect_stdout(StringIO()) as out, redirect_stderr(StringIO()) as err:
            result = tool.main(list(map(str, args)))
        self.assertEqual(result, code, out.getvalue() + err.getvalue())
        if code == 2:
            self.assertIn(error, err.getvalue())
            return
        return json.loads(out.getvalue())

    def record(self, folder, *options, pixel=BLACK, benchmark=None, code=0, error='', **changes):
        frame = receipt(self.png, **changes)
        image = Image.new('RGBA', (320, 180), BLACK)
        image.putpixel((17, 15), pixel)
        image.save(self.png)
        Path(str(self.png) + '.json').write_text(json.dumps(frame))
        if benchmark:
            file = self.work / 'timing.json'
            file.write_text(json.dumps(benchmark))
            options += ('--benchmark', file)
        return self.cli('import', self.png, '--out', folder, *METADATA, *options, code=code, error=error)

    def test_channel_limits_and_diff(self):
        base, other, report = (self.work / name for name in ('base', 'other', 'diff'))
        self.record(base)
        self.record(other, pixel=(2, 7, 1, 250))
        result = self.cli('compare', base, other, '--diagnostic', 2, 6, 1, 4, '--out', report, code=1)
        self.assertEqual(result['mode'], 'diagnostic')
        self.assertEqual(result['reference']['device']['source'], 'software')
        self.assertIsNone(result['candidate']['profile'])
        self.assertEqual(result['failedPixels'], 1)
        self.assertEqual(result['failedBounds'], [17, 15, 18, 16])
        self.assertEqual([result['channels'][k]['over'] for k in 'RGBA'], [0, 1, 0, 1])
        with Image.open(report / 'difference.png') as image:
            self.assertEqual(image.getpixel((17, 15)), (255, 7, 5))
        self.assertEqual(json.loads((report / 'comparison.json').read_text()), result)
        passed = self.cli('compare', base, other, '--diagnostic', 2, 7, 1, 5)
        self.assertEqual((passed['changedPixels'], passed['failedPixels']), (1, 0))
        self.cli('compare', base, other, '--diagnostic', 255, 255, 255, 4, code=1)
        self.cli('compare', base, other, '--diagnostic', 0, 0, 0, 256, code=2, error='RGBA')
        self.record(base, code=2, error='new output')

    def test_metadata_and_integrity(self):
        base = self.work / 'base'
        self.record(base)
        for field, value in [('tick', 31), ('state', {'door': {'open': False}}), ('yaw', .125),
                             ('runId', 'a' * 32), ('build', '/'.join(c * 32 for c in 'def')),
                             ('quality', dict(preset='standard', shadowSize=2048, samples=1))]:
            with self.subTest(field=field):
                other = self.work / field
                self.record(other, **{field: value})
                self.cli('compare', base, other, '--diagnostic', 255, 255, 255, 255, code=2, error=field)
        self.record(self.work / 'size', width=640, code=2, error='dimensions')
        self.record(self.work / 'hdr', '--exposure', 0, code=2, error='Exposure')
        self.record(self.work / 'auto', quality=dict(preset='auto', shadowSize=1024, samples=1),
                    code=2, error='preset')
        (base / 'frame.png').write_bytes(b'corrupt')
        self.cli('compare', base, base, '--diagnostic', 0, 0, 0, 0, code=2, error='checksum')

    def test_physical_and_review_gates(self):
        review = ['--reviewer', 'Simulated reviewer', '--tolerance', 2, 0, 0, 0]
        base, other = self.work / 'base', self.work / 'other'
        self.record(other)
        self.cli('review', other, *review, code=2, error='physical')
        for name in ('llvmpipe', 'lavapipe', 'SwiftShader', 'Microsoft Basic Render Driver', 'unknown'):
            self.record(base, '--confirm-physical', driver='SDL 3.4.20 / vulkan / ' + name,
                        code=2, error='Cannot confirm')
        fallback = self.work / 'fallback'
        self.record(fallback, '--confirm-physical', '--exposure', '0', driver=SIMULATED, hdrStatus='fallback',
                    hdrReason='Unavailable', stages=['shadow', 'opaque', 'postProcess'])
        self.cli('review', fallback, *review, code=2, error='fallback')
        self.record(base, '--confirm-physical', driver=SIMULATED)
        pin = self.cli('review', base, *review)['reviewSha256']
        self.cli('review', base, *review, code=2)
        self.cli('compare', base, other, '--cross-device', '--review', pin, code=2, error='physical')
        rerun = self.work / 'rerun'
        self.record(rerun, '--confirm-physical', '--driver-version', '2.0', driver=SIMULATED, pixel=(2, 0, 0, 255))
        self.cli('compare', base, rerun, '--review', pin, code=2, error='driverVersion')
        compare = ['compare', base, rerun, '--cross-device', '--review', pin]
        self.assertEqual(self.cli(*compare)['mode'], 'reviewed-comparison')
        raw = (base / 'review.json').read_bytes()
        (base / 'review.json').write_bytes(raw + b' ')
        self.cli(*compare, code=2, error='Review hash')
        (base / 'review.json').write_bytes(raw)
        record = json.loads((base / 'record.json').read_text())
        record['driverVersion'] = 'edited'
        (base / 'record.json').write_text(json.dumps(record))
        self.cli(*compare, code=2, error='reference mismatch')

    def test_profile_and_capture_command(self):
        base, other = self.work / 'base', self.work / 'other'
        benchmark = profile(receipt(self.png))
        bad = dict(benchmark, tick=29)
        self.record(base, benchmark=bad, code=2, error='Benchmark mismatch')
        camera = benchmark['measurements']['lastFrame']['viewProjection']
        camera[0] = 2
        self.record(other, benchmark=benchmark)
        player = self.work / 'Desktop.dll'
        player.touch()

        def simulate(argv, timeout):
            self.assertEqual(argv[:2], ['dotnet', player])
            tick = int(argv[argv.index('--tick') + 1])
            if argv[2] == 'capture':
                self.assertEqual(tick, 30)
                png = argv[argv.index('--out') + 1]
                Image.new('RGBA', (320, 180), BLACK).save(png)
                frame = json.dumps(receipt(png))
                Path(str(png) + '.json').write_text(frame)
                return frame.encode()
            self.assertEqual(argv[2], 'benchmark')
            self.assertEqual(tick, 27)
            return json.dumps(profile(receipt(self.png))).encode()

        with patch.object(subprocess, 'check_output', simulate):
            numbers = self.cli('capture', player, '--tick', 30, '--frames', 3, '--quality', 'review',
                               '--width', 320, '--height', 180, '--out', base, *METADATA)['profile']
        self.assertEqual(numbers['geometryBytes'], 400)
        self.assertEqual(numbers['peakWorkingSetBytes'], 50000000)
        self.cli('compare', base, other, '--diagnostic', 0, 0, 0, 0, code=2, error='viewProjection')
        camera[0] = 1
        benchmark['measurements']['lastFrame']['geometryBytes'] += 32
        matched = self.work / 'matched'
        self.record(matched, benchmark=benchmark)
        delta = self.cli('compare', base, matched, '--diagnostic', 0, 0, 0, 0)['measurementDelta']
        self.assertEqual(delta['geometryBytes'], 32)
        self.assertEqual(delta['peakWorkingSetBytes'], 0)


if __name__ == '__main__':
    unittest.main()
