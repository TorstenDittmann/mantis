"""Exercise only disposable checklist copies, including the split between release and 3D work."""
from pathlib import Path
import sys
import tempfile
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools'))
from roadmap import END, START, refresh


class RoadmapTests(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name).resolve()
        docs = self.root / 'docs'
        areas = docs / 'roadmap'
        areas.mkdir(parents=True)
        self.index = docs / 'roadmap.md'
        self.index.write_text(f'Introduction\n{START}\nold\n{END}\nConclusion\n')
        for file in (self.root / 'AGENTS.md', docs / 'maintainers.md', docs / 'progress.md'):
            file.write_text('# Guide\n')
        self.handoffs = docs / 'progress'
        self.handoffs.mkdir()
        (self.handoffs / 'README.md').write_text('# Handoffs\n')
        self.handoff = self.handoffs / '2026-12-18-test-01.md'
        self.handoff.write_text('**TEST-01.** See [the guide](../progress.md#guide).\n')
        self.first = areas / '01-test.md'
        for i in range(1, 12):
            (areas / f'{i:02}-test.md').write_text(
                f'# Area {i}\n- [x] `TEST-{i:02}` Done [test](../progress.md#guide)\n'
                f'- [ ] `NEXT-{i:02}` Pending\n- [Guide](../progress.md)\n'
                '```md\n- [x] `TEST-01` Fenced example\n```\n')

    def test_update_is_bounded_and_repeatable(self):
        source = self.first.read_bytes()
        with self.assertRaisesRegex(ValueError, 'Stale'):
            refresh(self.root, check=True)
        refresh(self.root, write=True)
        saved = self.index.read_text()
        self.assertTrue(saved.startswith('Introduction\n') and saved.endswith('Conclusion\n'))
        self.assertIn('**Release criteria** | **6** | **6**', saved)
        self.assertIn('**High-end 3D** | **5** | **5**', saved)
        self.assertIn('**Total** | **11** | **11**', saved)
        self.assertEqual(refresh(self.root, write=True), refresh(self.root, check=True))
        self.assertEqual(saved, self.index.read_text())
        self.assertEqual(source, self.first.read_bytes())

    def test_invalid_evidence_and_malformed_ids(self):
        good = self.first.read_text()
        for old, new, reason in [
            ('NEXT-01', 'TEST-11', 'duplicate'), ('#guide', '#missing', 'missing heading'),
            ('progress.md', 'missing.md', 'missing target'), ('[x]', '[~]', 'malformed'),
            ('[test](../progress.md#guide)', '', 'evidence'), ('[ ] ', '', 'malformed')
        ]:
            with self.subTest(reason=reason), self.assertRaisesRegex(ValueError, reason):
                self.first.write_text(good.replace(old, new))
                refresh(self.root, write=True)
        self.assertIn('\nold\n', self.index.read_text())

    def test_handoff_names_and_links(self):
        refresh(self.root, write=True)
        self.handoff.write_text('[gone](../missing.md)\n')
        with self.assertRaisesRegex(ValueError, 'missing target'):
            refresh(self.root, check=True)
        self.handoff.unlink()
        for name in ('TEST-01.md', '2026-12-18_Test.md', '18-12-2026-test.md'):
            with self.subTest(name=name):
                bad = self.handoffs / name
                bad.write_text('# Handoff\n')
                with self.assertRaisesRegex(ValueError, 'handoff name'):
                    refresh(self.root, check=True)
                bad.unlink()

    def test_omitted_release_area_fails_even_during_refresh(self):
        self.first.unlink()
        with self.assertRaisesRegex(ValueError, 'Expected release areas'):
            refresh(self.root, write=True)


if __name__ == '__main__':
    unittest.main()
