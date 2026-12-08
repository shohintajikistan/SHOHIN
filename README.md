# SHOHIN

**SHOHIN** is the Android-first video discovery and repurposing studio for the **SHOHIN WEALTH** media brand.

## Product goal

Find under-discovered, genuinely interesting existing videos from smaller creators, unusual places, independent sources and public video collections. Analyze the real footage, identify a compelling story, and edit permitted material into polished short-form content. This is **not** a text-to-video generator.

## Current browser milestone

Live preview: https://shohintajikistan.github.io/SHOHIN/

The preview currently performs real searches against:
- Wikimedia Commons (video files and available file metadata)
- Internet Archive (movie/video collection metadata)

It supports manually adding a source URL, previewing a local video file in the browser, maintaining a research shortlist, and exporting that shortlist as JSON.

Search results are candidates, not automatically approved assets. Commons licenses have file-specific conditions (attribution and sometimes ShareAlike). Internet Archive items require individual rights verification; an archive record alone does not grant reuse rights. No third-party video is downloaded or edited by this preview.

## Planned modules

1. **Discovery adapters** — official/public search interfaces for additional sources (YouTube, Vimeo, Dailymotion, Reddit and independent sites where permitted).
2. **Story Intelligence** — speech transcription, scene understanding, story beats, compelling moments and source-backed context.
3. **Rights gate** — license/permission checks, attribution records and reuse restrictions before editing.
4. **Intelligent Editor** — select segments, vertical reframing, pacing, captions, narration and FFmpeg rendering.
5. **SHOHIN WEALTH finishing** — cover, English title, description, hashtags and export.
6. **Android app** — installable APK after the browser workflow is tested.

## Principles

- Prioritize free/open-source tools and avoid mandatory paid APIs.
- Never bypass platform access controls or download/re-edit content without rights.
- Do not label a source as reusable merely because it is publicly viewable.
- Do not fabricate discovery results, analysis, metrics, or successful renders.
- Browser preview and testing come before the Android APK.
