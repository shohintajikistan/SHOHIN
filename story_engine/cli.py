"""Command line interface: python -m story_engine.cli input.txt [output.json]."""
import json
from pathlib import Path
import sys
from .analyzer import StoryAnalyzer


def main() -> int:
    if len(sys.argv) not in (2, 3):
        print("Usage: python -m story_engine.cli input.txt [output.json]", file=sys.stderr)
        return 2
    source_path = Path(sys.argv[1])
    result = StoryAnalyzer().analyze(source_path.read_text(encoding="utf-8")).to_dict()
    rendered = json.dumps(result, ensure_ascii=False, indent=2)
    if len(sys.argv) == 3:
        Path(sys.argv[2]).write_text(rendered + "\n", encoding="utf-8")
    else:
        print(rendered)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
