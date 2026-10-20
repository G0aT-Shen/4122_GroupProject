"""Record the user's approved B+C+D audition and copy its exact bytes into Unity."""
from pathlib import Path
import hashlib
import importlib.util
import json
import sys


OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[4]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write_json(path, data):
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    temporary.replace(path)


def main():
    report_path = OUT / "approved-integration.json"
    if report_path.exists():
        raise RuntimeError("Integration already recorded; inspect the existing result instead of overwriting it.")
    generator_path = ROOT / "tools/generate_harbor_audio.py"
    spec = importlib.util.spec_from_file_location("approved_harbor_generator", generator_path)
    generator = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = generator
    spec.loader.exec_module(generator)
    approved_path = ROOT / "tools/approved_harbor_voices.json"
    game_path = ROOT / "Assets/_Project/Resources/Audio/Harbor/whisper_maw.wav"
    game_meta = Path(str(game_path) + ".meta")
    manifest_path = game_path.parent / "manifest.json"
    source = OUT / "maw-bcd-overlap-space.wav"
    dry = OUT / "maw-bcd-overlap-dry.wav"
    old_approved = json.loads(approved_path.read_text(encoding="utf-8-sig"))
    old_record = old_approved["voices"]["whisper_maw"]
    if sha(game_path) != old_record["sha256"]:
        raise RuntimeError("Current game audio differs from the recorded approved voice; inspect before replacing.")
    meta_hash = sha(game_meta)
    row = generator.metrics(source)
    if row["sample_rate"] != 24000 or row["channels"] != 1 or row["clipped_samples"]:
        raise RuntimeError("Unexpected approved mix format or sample bounds.")
    approved = json.loads(json.dumps(old_approved))
    record = {
        "source_file": source.relative_to(ROOT).as_posix(),
        "sha256": sha(source),
        "transcript": "献出理智，换取力量。",
        "source_voice": "Qwen3-TTS-12Hz-1.7B-VoiceDesign / B+C+D aligned equal-weight layer mix",
        "approved_on": "2026-10-20",
        "approval_quote": "你别说这样效果还真行",
        "approval_scope": "噬渊 B+C+D 三层叠加声音方向及本次实际空间试听音源；其他神明独立选角，游戏内混音尚待实际试听。",
        "processing": "Approved spatial audition copied byte-for-byte; B timing reference, pitch-preserving C/D clause alignment, equal weights after active RMS matching, one shared 15% dark room.",
        "reference_dry": dry.relative_to(ROOT).as_posix(),
        "reference_dry_sha256": sha(dry),
        "generation_metadata": (OUT / "mix-recipe.json").relative_to(ROOT).as_posix(),
        "previous_approval_file": (OUT / "previous-approved-voices.json").relative_to(ROOT).as_posix(),
        "license": "Apache-2.0 model; three original generated voices; no third-party reference recordings",
        "model_card": "https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign",
    }
    approved["voices"]["whisper_maw"] = record
    previous_approved_path = OUT / "previous-approved-voices.json"
    previous_manifest_path = OUT / "previous-harbor-manifest.json"
    if previous_approved_path.exists() or previous_manifest_path.exists():
        raise RuntimeError("Previous snapshot exists; inspect before a repeated integration.")
    previous_approved_path.write_bytes(approved_path.read_bytes())
    previous_manifest_path.write_bytes(manifest_path.read_bytes())
    write_json(approved_path, approved)
    # The production generator must accept and protect the new exact source.
    verified = generator.load_approved_voices()["whisper_maw"]
    generator.copy_approved_voice(game_path, verified)
    if sha(game_path) != record["sha256"] or sha(game_meta) != meta_hash:
        raise RuntimeError("Game copy or preserved Unity metadata failed verification.")
    row.update(category="voice", transcript=record["transcript"], source_voice=record["source_voice"], approved_source=record)
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    manifest["date"] = "2026-10-20"
    manifest["provenance"]["voices"] = "Sun and Night retain the original Windows System.Speech source. Maw uses the approved Qwen3-TTS B+C+D aligned three-layer spatial audition, copied unchanged."
    manifest["clips"]["whisper_maw.wav"] = row
    write_json(manifest_path, manifest)
    report = {
        "date_local": "2026-10-20",
        "approval_quote": record["approval_quote"],
        "approval_scope": record["approval_scope"],
        "asset": game_path.relative_to(ROOT).as_posix(),
        "source": record["source_file"],
        "same_bytes_as_approved_audition": True,
        "sha256": record["sha256"],
        "previous_game_sha256": old_record["sha256"],
        "meta_preserved_sha256": meta_hash,
        "file_metrics": row,
        "expected_subtitle_seconds": row["duration_seconds"] + 0.35,
        "approved_voice_generator_load_passed": True,
        "game_mix_listened_to": False,
        "unity_verification": {"status": "pending"},
    }
    write_json(report_path, report)
    write_json(OUT / "approval.json", {
        "approved_on": record["approved_on"],
        "approval_quote": record["approval_quote"],
        "scope": record["approval_scope"],
        "source": record["source_file"],
        "sha256": record["sha256"],
        "listening_performed_by": "user",
        "in_game_mix_listened_to": False,
    })
    print(json.dumps({"copied": str(game_path), "sha256": record["sha256"], "meta_preserved": True, "generator_load_passed": True}, ensure_ascii=False))


if __name__ == "__main__":
    main()
