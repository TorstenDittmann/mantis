"""Exercise budget failures deterministically without wall-clock limits on shared CI."""
from copy import deepcopy
import importlib.util
from pathlib import Path
import unittest

spec = importlib.util.spec_from_file_location('iteration', Path(__file__).resolve().parents[1] / 'benchmarks/iteration.py')
iteration = importlib.util.module_from_spec(spec)
spec.loader.exec_module(iteration)


class IterationTests(unittest.TestCase):
    def setUp(self):
        self.baseline = dict(schema=iteration.SCHEMA, environment=dict(label='worker', sdk='11.0.101'),
                             trials=5, warmups=1, fixture='demo',
                             metrics={k: iteration.summary([100, 101, 99, 100, 110]) for k in iteration.METRICS})
        self.candidate = deepcopy(self.baseline)

    def check(self):
        return iteration.compare(self.baseline, self.candidate)

    def test_regression_uses_samples_not_cached_statistics(self):
        self.assertEqual([], self.check())
        self.candidate['metrics']['edit']['samplesMs'] = [146] * 5
        self.assertEqual([dict(metric='edit', allowedMs=145, observedMs=146)], self.check())

    def test_stale_or_incompatible_runs_fail_closed(self):
        for field in ['schema', 'fixture', 'environment', 'trials', 'warmups']:
            with self.subTest(field=field), self.assertRaises(ValueError):
                self.candidate = deepcopy(self.baseline)
                self.candidate[field] = 'mismatch'
                self.check()

    def test_invalid_noisy_and_incomplete_samples(self):
        for samples in [[0] * 5, [float('nan')] * 5, [10] * 4, [1, 2, 3, 95, 100]]:
            with self.subTest(samples=samples), self.assertRaises(ValueError):
                self.candidate['metrics']['inspectLate']['samplesMs'] = samples
                self.check()

    def test_shared_runner_timings_are_informational(self):
        for doc in [self.baseline, self.candidate]:
            doc['environment']['label'] = None
        with self.assertRaises(ValueError):
            self.check()


if __name__ == '__main__':
    unittest.main()
