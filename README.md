# SHOHIN

Offline-first creative intelligence platform. The first implementation milestone is the **Story Intelligence Engine**.

## Story Intelligence Engine v0.1

- Runs locally with Python 3.10+ and no external API or third-party package requirement.
- Extracts candidate characters, narrative events, conflict signals, turning points, climax candidates and resolution candidates from supplied text.
- Produces JSON for later use by the SHOHIN app and production pipeline.
- Keeps evidence attached to extracted events and explicitly warns that heuristic interpretations need editorial review.

### Run locally

```bash
python -m unittest discover -s tests -v
python -m story_engine.cli examples/sample_story_ru.txt analysis.json
```

## Development roadmap

1. Story Intelligence Engine — source ingestion, narrative graph, evidence-grounded analysis and script structure.
2. Production Engine — licensed/source media workflow, editing, voice, subtitles and export.
3. SHOHIN WEALTH — brand assets, packaging, publishing metadata and analytics.
4. Responsive web preview, then Android APK.

No feature is considered complete until it has working implementation and tests. Paid APIs are not required for the core engine.
