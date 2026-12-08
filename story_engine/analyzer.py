"""Deterministic, offline-first narrative analysis.

This first engine release deliberately avoids pretending to understand facts that
are not present in the supplied source. It extracts evidence-backed structure
and labels uncertain interpretations as candidates.
"""
from __future__ import annotations

from collections import Counter
from dataclasses import asdict, dataclass
import re
from typing import Any

_SENTENCE_SPLIT = re.compile(r"(?<=[.!?…])\s+|\n+")
_WORD = re.compile(r"[\w'-]+", re.UNICODE)
_NAME = re.compile(r"\b[A-ZА-ЯЁ][a-zа-яё-]+(?:\s+[A-ZА-ЯЁ][a-zа-яё-]+){0,2}\b")
_STOP_NAMES = {
    "The", "This", "That", "When", "Then", "After", "Before", "But", "And",
    "Однако", "Когда", "После", "Перед", "Затем", "Потом", "Однажды",
    "Вскоре", "Наконец", "Поэтому", "Из-за", "Сначала", "Позже",
}
_CONFLICT = ("conflict", "enemy", "fight", "threat", "betray", "danger", "против", "враг", "борьб", "угроз", "предател", "опасност", "ссор", "конфликт")
_TURN = ("but", "however", "suddenly", "instead", "discovers", "reveals", "но", "однако", "вдруг", "вместо", "узнаёт", "выясняется", "обнаруж")
_PEAK = ("final", "finally", "confront", "decides", "saves", "defeats", "dies", "reveals", "решающ", "финал", "наконец", "сталкивается", "побеждает", "спасает", "погиб", "раскрывает")
_RESOLUTION = ("afterwards", "peace", "returns", "forgives", "начинается новая", "возвращается", "мир", "прощает", "после этого", "в итоге")


@dataclass
class AnalysisResult:
    language_hint: str
    source_characters: int
    sentences: list[str]
    characters: list[dict[str, Any]]
    events: list[dict[str, Any]]
    central_conflict: dict[str, Any] | None
    turning_points: list[dict[str, Any]]
    climax_candidates: list[dict[str, Any]]
    resolution_candidates: list[dict[str, Any]]
    story_beats: list[dict[str, Any]]
    evidence_notes: list[str]

    def to_dict(self) -> dict[str, Any]:
        return asdict(self)


class StoryAnalyzer:
    """Analyze supplied text using explainable, offline heuristics."""

    def analyze(self, source: str) -> AnalysisResult:
        if not isinstance(source, str) or not source.strip():
            raise ValueError("Передайте непустой текст источника.")
        sentences = [s.strip() for s in _SENTENCE_SPLIT.split(source.strip()) if len(s.strip()) > 12]
        if not sentences:
            sentences = [source.strip()]

        character_counts: Counter[str] = Counter()
        for sentence in sentences:
            for name in _NAME.findall(sentence):
                if name not in _STOP_NAMES and len(name) > 2:
                    character_counts[name] += 1
        characters = [
            {"name": name, "mentions": count, "evidence": "Имя найдено в исходном тексте"}
            for name, count in character_counts.most_common(20)
        ]

        events: list[dict[str, Any]] = []
        turning: list[dict[str, Any]] = []
        climax: list[dict[str, Any]] = []
        resolution: list[dict[str, Any]] = []
        for index, sentence in enumerate(sentences):
            lower = sentence.lower()
            conflict_score = sum(1 for term in _CONFLICT if term in lower)
            turn_score = sum(1 for term in _TURN if term in lower)
            peak_score = sum(1 for term in _PEAK if term in lower)
            resolve_score = sum(1 for term in _RESOLUTION if term in lower)
            score = conflict_score + turn_score * 1.5 + peak_score * 2 + resolve_score
            if score >= 1 or len(sentence.split()) >= 18:
                event = {
                    "id": f"E{len(events) + 1:03d}",
                    "position": index + 1,
                    "text": sentence,
                    "signals": {
                        "conflict": conflict_score,
                        "turn": turn_score,
                        "climax": peak_score,
                        "resolution": resolve_score,
                    },
                    "importance": round(min(10.0, 1.0 + score * 1.5 + min(len(sentence.split()), 30) / 15), 1),
                }
                events.append(event)
                if turn_score:
                    turning.append(event)
                if peak_score:
                    climax.append(event)
                if resolve_score:
                    resolution.append(event)

        conflict_events = [e for e in events if e["signals"]["conflict"] > 0]
        central_conflict = None
        if conflict_events:
            central_conflict = {
                "statement": "В источнике обнаружена линия противостояния; формулировка требует проверки редактором.",
                "evidence_event_ids": [e["id"] for e in conflict_events[:5]],
                "confidence": "low" if len(conflict_events) < 2 else "medium",
            }

        beats = self._build_beats(events, sentences)
        notes = [
            "Анализ выполнен локально по переданному тексту; внешние источники не использовались.",
            "Персонажи и события — кандидаты, извлечённые из текста, а не подтверждённые сведения о реальном фильме.",
            "Кульминация определяется по языковым сигналам и позиции; перед публикацией нужна редакторская проверка.",
        ]
        if not characters:
            notes.append("Не удалось надёжно выделить имена персонажей: исходный текст может требовать разметки или локальной языковой модели.")
        return AnalysisResult(
            language_hint=self._language_hint(source),
            source_characters=len(source),
            sentences=sentences,
            characters=characters,
            events=events,
            central_conflict=central_conflict,
            turning_points=turning[:8],
            climax_candidates=climax[:5],
            resolution_candidates=resolution[:5],
            story_beats=beats,
            evidence_notes=notes,
        )

    @staticmethod
    def _language_hint(text: str) -> str:
        cyr = len(re.findall(r"[А-Яа-яЁё]", text))
        lat = len(re.findall(r"[A-Za-z]", text))
        if cyr > lat:
            return "ru-or-other-cyrillic"
        if lat > cyr:
            return "en-or-other-latin"
        return "unknown"

    @staticmethod
    def _build_beats(events: list[dict[str, Any]], sentences: list[str]) -> list[dict[str, Any]]:
        if not events:
            return [{"beat": "Исходный материал", "description": sentences[0], "status": "needs_editor_review"}]
        chosen = [
            ("Завязка", events[0]),
            ("Развитие", events[len(events) // 3]),
            ("Усложнение", events[(2 * len(events)) // 3]),
            ("Финальный кандидат", max(events, key=lambda e: e["importance"])),
        ]
        unique: list[dict[str, Any]] = []
        seen: set[str] = set()
        for label, event in chosen:
            if event["id"] not in seen:
                unique.append({"beat": label, "event_id": event["id"], "description": event["text"], "status": "candidate"})
                seen.add(event["id"])
        return unique


def analyze_text(source: str) -> dict[str, Any]:
    """Convenience API for callers and tests."""
    return StoryAnalyzer().analyze(source).to_dict()
