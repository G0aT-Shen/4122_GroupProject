"""Preserve the user's Sun A audition exactly and record its approval/integration."""
from pathlib import Path
import hashlib
import importlib.util
import json
import sys


TRIAL = Path(__file__).resolve().parents[1]
ROOT = TRIAL.parents[3]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def write_json(path, value):
    temporary = path.with_suffix(path.suffix + ".tmp")
    temporary.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    temporary.replace(path)


def main():
    report_path = TRIAL / "approved-integration.json"
    backup = TRIAL / "before-sun-integration"
    if report_path.exists() or backup.exists():
        raise RuntimeError("Prior integration evidence exists; inspect instead of overwriting it.")
    generator_spec = importlib.util.spec_from_file_location("sun_approved_generator", ROOT / "tools/generate_harbor_audio.py")
    generator = importlib.util.module_from_spec(generator_spec)
    sys.modules[generator_spec.name] = generator
    generator_spec.loader.exec_module(generator)
    approved_path = ROOT / "tools/approved_harbor_voices.json"
    game = ROOT / "Assets/_Project/Resources/Audio/Harbor/whisper_sun.wav"
    meta = Path(str(game) + ".meta")
    manifest_path = game.parent / "manifest.json"
    maw = game.with_name("whisper_maw.wav")
    source = TRIAL / "qwen-v1/sun-qwen-a-space-listen.wav"
    dry = TRIAL / "qwen-v1/sun-qwen-a-dry.wav"
    technical = json.loads((TRIAL / "technical-verification.json").read_text(encoding="utf-8"))
    approved = json.loads(approved_path.read_text(encoding="utf-8-sig"))
    if sha(game) != technical["game_sun_file_sha256"]:
        raise RuntimeError("Sun audio changed after auditions; inspect before replacement.")
    if sha(maw) != approved["voices"]["whisper_maw"]["sha256"]:
        raise RuntimeError("Maw differs from its approved BCD source; inspect first.")
    meta_hash, before_hash, maw_hash = sha(meta), sha(game), sha(maw)
    row = generator.metrics(source)
    if row["sample_rate"] != 24000 or row["channels"] != 1 or row["clipped_samples"]:
        raise RuntimeError("Selected Sun source format or sample bounds are invalid.")
    record = {
        "source_file": source.relative_to(ROOT).as_posix(), "sha256": sha(source),
        "transcript": "余火未熄，向光而行。",
        "source_voice": "Qwen3-TTS-12Hz-1.7B-VoiceDesign / Sun A - 圣光神谕",
        "approved_on": "2026-10-20", "approval_quote": "a吧",
        "approval_scope": "燧日 A 圣光神谕声线与本次实际空间试听版；宏大、正义、光明，温厚庄严。游戏内混音另行试听。",
        "processing": "Selected space-listen WAV copied byte-for-byte; 18% bright hall, nominal 1.5s decay, uniform active RMS listening gain, no pitch shift or additional voices.",
        "reference_dry": dry.relative_to(ROOT).as_posix(), "reference_dry_sha256": sha(dry),
        "generation_metadata": (TRIAL / "qwen-v1/sun-qwen-a-dry.json").relative_to(ROOT).as_posix(),
        "spatial_metadata": (TRIAL / "qwen-v1/sun-qwen-a-space.analysis.json").relative_to(ROOT).as_posix(),
        "listening_levels": (TRIAL / "qwen-v1/listening-levels.json").relative_to(ROOT).as_posix(),
        "license": "Apache-2.0 model; original generated voice; no third-party reference recording",
        "model_card": "https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign",
    }
    backup.mkdir()
    (backup / "whisper_sun.wav").write_bytes(game.read_bytes())
    (backup / "approved_harbor_voices.json").write_bytes(approved_path.read_bytes())
    (backup / "harbor-manifest.json").write_bytes(manifest_path.read_bytes())
    approved["voices"]["whisper_sun"] = record
    write_json(approved_path, approved)
    generator.copy_approved_voice(game, generator.load_approved_voices()["whisper_sun"])
    if sha(game) != record["sha256"] or sha(meta) != meta_hash or sha(maw) != maw_hash:
        raise RuntimeError("Game copy, preserved metadata, or Maw invariant failed.")
    row.update(category="voice", transcript=record["transcript"], source_voice=record["source_voice"], approved_source=record)
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    manifest["date"] = "2026-10-20"
    manifest["provenance"]["voices"] = "Sun uses approved Qwen3-TTS Sun A (圣光神谕), and Maw uses the approved aligned B+C+D audition, both copied unchanged. Night retains the original Windows System.Speech source."
    manifest["clips"]["whisper_sun.wav"] = row
    write_json(manifest_path, manifest)
    write_json(report_path, {
        "date_local": "2026-10-20", "approval_quote": "a吧", "approval_scope": record["approval_scope"],
        "asset": game.relative_to(ROOT).as_posix(), "source": record["source_file"],
        "same_bytes_as_approved_audition": True, "sha256": record["sha256"],
        "previous_game_sha256": before_hash, "meta_preserved_sha256": meta_hash,
        "maw_approved_bcd_preserved_sha256": maw_hash, "file_metrics": row,
        "expected_subtitle_seconds": row["duration_seconds"] + .35,
        "approved_voice_generator_load_passed": True, "game_mix_listened_to": False,
        "unity_verification": {"status": "pending"},
    })
    write_json(TRIAL / "approval.json", {
        "approved_on": "2026-10-20", "approval_quote": "a吧", "scope": record["approval_scope"],
        "source": record["source_file"], "sha256": record["sha256"],
        "listening_performed_by": "user", "in_game_mix_listened_to": False,
    })
    print(json.dumps({"copied": str(game), "sha256": record["sha256"], "meta_preserved": True, "maw_preserved": True}))


if __name__ == "__main__":
    main()
