import unittest
from story_engine.analyzer import StoryAnalyzer


class StoryAnalyzerTests(unittest.TestCase):
    def setUp(self):
        self.analyzer = StoryAnalyzer()

    def test_extracts_events_and_turning_points(self):
        text = (
            "Алексей живёт обычной жизнью в небольшом городе. "
            "Но однажды враг угрожает его семье, и Алексей начинает борьбу. "
            "В финале Алексей сталкивается с врагом и спасает семью. "
            "После этого он возвращается домой."
        )
        result = self.analyzer.analyze(text)
        self.assertGreaterEqual(len(result.events), 2)
        self.assertTrue(result.turning_points)
        self.assertTrue(result.climax_candidates)
        self.assertTrue(result.resolution_candidates)

    def test_empty_source_rejected(self):
        with self.assertRaises(ValueError):
            self.analyzer.analyze("   ")

    def test_evidence_disclaimer_present(self):
        result = self.analyzer.analyze("A hero discovers a secret. Finally, he confronts the enemy.")
        self.assertTrue(any("внешние источники не использовались" in note for note in result.evidence_notes))


if __name__ == "__main__":
    unittest.main()
