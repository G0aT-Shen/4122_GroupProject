"""Hash Unity build inputs, including uncommitted candidate files, deterministically."""
import argparse
import hashlib
import json
from pathlib import Path


def fingerprint(root):
    entries = []
    for directory in ("Assets", "Packages", "ProjectSettings", "Vendor"):
        for path in sorted((root / directory).rglob("*")):
            if path.is_file():
                digest = hashlib.sha256(path.read_bytes()).hexdigest()
                entries.append({"path": path.relative_to(root).as_posix(), "sha256": digest})
    entries.sort(key=lambda item: item["path"])
    combined = hashlib.sha256()
    for entry in entries:
        combined.update((entry["path"] + "\0" + entry["sha256"] + "\n").encode("utf-8"))
    return {"algorithm": "sha256-path-null-sha256-newline", "sha256": combined.hexdigest(),
            "fileCount": len(entries), "files": entries}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = fingerprint(args.root.resolve())
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({key: value for key, value in result.items() if key != "files"}))
