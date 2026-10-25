"""Check English coverage of the game's data-authored player text.

Run from any directory: py tools/localization/audit_data_translations.py
Only reads source assets. An optional --report path writes the JSON evidence.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
RESOURCES = ROOT / "Assets/_Project/Resources"
CJK = re.compile(r"[\u3400-\u9fff]")
PLACEHOLDER = re.compile(r"\{[^{}]*\}")
SOURCE_PATHS = [
    *sorted((RESOURCES / "Narrative").glob("*.json")),
    RESOURCES / "Week3Blessings.json",
    RESOURCES / "Audio/Dialogue/manifest.json",
]


def read_json(path: Path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def strings(value, location=""):
    if isinstance(value, dict):
        for key, child in value.items():
            yield from strings(child, f"{location}.{key}")
    elif isinstance(value, list):
        for index, child in enumerate(value):
            yield from strings(child, f"{location}[{index}]")
    elif isinstance(value, str) and CJK.search(value):
        yield value, location


def audit():
    expected: dict[str, list[str]] = {}
    sources = []
    for path in SOURCE_PATHS:
        relative = path.relative_to(ROOT).as_posix()
        found = list(strings(read_json(path), relative))
        sources.append({
            "path": relative,
            "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "chineseStringOccurrences": len(found),
        })
        for value, location in found:
            expected.setdefault(value, []).append(location)

    translations = {}
    duplicates = []
    conflicts = []
    invalid = []
    catalogues = []
    for path in sorted((RESOURCES / "Localization").glob("en*.json")):
        entries = read_json(path)["entries"]
        local_sources = set()
        for entry in entries:
            source = entry["source"]
            text = entry["text"]
            if source in local_sources:
                duplicates.append({"path": str(path.relative_to(ROOT)), "source": source})
            local_sources.add(source)
            if source in translations and translations[source] != text:
                conflicts.append({"source": source, "first": translations[source], "second": text})
            translations[source] = text
            issues = []
            # A UI grammar fragment may intentionally disappear (for example,
            # the Chinese counter after a localized "Wave {n}" heading).
            if source in expected and not text.strip():
                issues.append("empty translation")
            if CJK.search(text):
                issues.append("Chinese remains in English")
            if sorted(PLACEHOLDER.findall(source)) != sorted(PLACEHOLDER.findall(text)):
                issues.append("format placeholders differ")
            if source in expected and source.count("\n") != text.count("\n"):
                issues.append("data paragraph line breaks differ")
            if issues:
                invalid.append({"source": source, "issues": issues})
        catalogues.append({"path": path.relative_to(ROOT).as_posix(), "entries": len(entries)})

    missing = [{"source": source, "locations": locations}
               for source, locations in expected.items() if source not in translations]
    voice_entries = read_json(RESOURCES / "Audio/Dialogue/manifest.json")["entries"]
    voice_missing = [{"id": entry["id"], "speaker": entry["speaker"], "text": entry["text"]}
                     for entry in voice_entries
                     if entry["text"] not in translations or entry["speaker"] not in translations]
    return {
        "passed": not any((missing, voice_missing, duplicates, conflicts, invalid)),
        "sources": sources,
        "catalogues": catalogues,
        "uniqueDataStrings": len(expected),
        "coveredDataStrings": sum(value in translations for value in expected),
        "dialogueMappings": len(voice_entries),
        "speechMappings": sum(entry.get("mode") == "speech" for entry in voice_entries),
        "nonverbalMappings": sum(entry.get("mode") == "nonverbal" for entry in voice_entries),
        "missingDataStrings": missing,
        "missingVoiceTranslations": voice_missing,
        "duplicateSourcesWithinCatalogue": duplicates,
        "conflictingTranslations": conflicts,
        "invalidTranslations": invalid,
        "scope": "Player-facing Narrative data, Week3Blessings, and current dialogue manifest. Audio provenance, approval quotations, and production metadata are excluded. This does not verify rendered layout, speech synthesis, or subjective translation quality.",
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    report = audit()
    output = json.dumps(report, ensure_ascii=False, indent=2) + "\n"
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(output, encoding="utf-8")
    print(json.dumps({key: report[key] for key in (
        "passed", "uniqueDataStrings", "coveredDataStrings", "dialogueMappings", "speechMappings", "nonverbalMappings"
    )}, ensure_ascii=False))
    if not report["passed"]:
        print(output)
    raise SystemExit(0 if report["passed"] else 1)
