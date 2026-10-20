"""Preserve the user's actual Night A audition and record its game integration."""
from pathlib import Path
import hashlib
import importlib.util
import json
import sys

import soundfile as sf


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
    backup = TRIAL / "before-night-integration"
    if report_path.exists() or backup.exists():
        raise RuntimeError("Prior integration evidence exists; inspect it instead of overwriting.")
    spec = importlib.util.spec_from_file_location("night_approved_generator", ROOT / "tools/generate_harbor_audio.py")
    generator = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = generator
    spec.loader.exec_module(generator)
    approved_path = ROOT / "tools/approved_harbor_voices.json"
    game = ROOT / "Assets/_Project/Resources/Audio/Harbor/whisper_night.wav"
    meta = Path(str(game) + ".meta")
    manifest_path = game.parent / "manifest.json"
    source = TRIAL / "qwen-v1/night-qwen-a-space-listen.wav"
    dry = TRIAL / "qwen-v1/night-qwen-a-dry.wav"
    technical = json.loads((TRIAL / "technical-verification.json").read_text(encoding="utf-8"))
    approved = json.loads(approved_path.read_text(encoding="utf-8-sig"))
    manifest = json.loads(manifest_path.read_text(encoding="utf-8-sig"))
    if "whisper_night" in approved["voices"]:
        raise RuntimeError("Night already has an approval; inspect before replacing it.")
    if not technical["passed"] or sha(source) != "122fe44de227d5a354e4f0ea71361ee3c1285b67fa20404fb791c845a5ce4e5f":
        raise RuntimeError("Selected Night audition differs from the verified user-listened file.")
    if sha(game) != manifest["clips"]["whisper_night.wav"]["sha256"]:
        raise RuntimeError("Current game Night differs from its manifest; inspect before replacement.")
    protected = {}
    for name in ("whisper_sun", "whisper_maw"):
        protected[name] = sha(game.with_name(name + ".wav"))
        if protected[name] != approved["voices"][name]["sha256"]:
            raise RuntimeError(f"{name} differs from its approved source.")
    meta_hash, before_hash = sha(meta), sha(game)
    row = generator.metrics(source)
    info = sf.info(source)
    if row["sample_rate"] != 24000 or row["channels"] != 1 or row["clipped_samples"] or info.frames != 71999:
        raise RuntimeError("Selected Night source has unexpected format or samples.")
    record = {
        "source_file": source.relative_to(ROOT).as_posix(), "sha256": sha(source),
        "transcript": "别出声，它在听。",
        "source_voice": "Qwen3-TTS-12Hz-1.7B-VoiceDesign / Night A - 月下低语",
        "approved_on": "2026-10-20", "approval_quote": "a吧",
        "approval_scope": "缄夜 A 月下低语声线与本次实际轻空间试听版；黑夜女神、神秘、清冷，疏离静谧的成熟女声。游戏内混音另行试听。",
        "processing": "Selected space-listen WAV copied byte-for-byte; 12% dark short room, nominal 0.6s decay, uniform active RMS listening gain, no pitch shift or additional voices.",
        "reference_dry": dry.relative_to(ROOT).as_posix(), "reference_dry_sha256": sha(dry),
        "generation_metadata": (TRIAL / "qwen-v1/night-qwen-a-dry.json").relative_to(ROOT).as_posix(),
        "spatial_metadata": (TRIAL / "qwen-v1/night-qwen-a-space.analysis.json").relative_to(ROOT).as_posix(),
        "listening_levels": (TRIAL / "qwen-v1/listening-levels.json").relative_to(ROOT).as_posix(),
        "license": "Apache-2.0 model; original generated voice; no third-party reference recording",
        "model_card": "https://huggingface.co/Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign",
    }
    backup.mkdir()
    for source_path, name in ((game, "whisper_night.wav"), (meta, "whisper_night.wav.meta"),
                              (approved_path, "approved_harbor_voices.json"), (manifest_path, "harbor-manifest.json")):
        (backup / name).write_bytes(source_path.read_bytes())
    approved["voices"]["whisper_night"] = record
    write_json(approved_path, approved)
    generator.copy_approved_voice(game, generator.load_approved_voices()["whisper_night"])
    if sha(game) != record["sha256"] or sha(meta) != meta_hash:
        raise RuntimeError("Game copy or preserved Unity metadata differs.")
    for name, digest in protected.items():
        if sha(game.with_name(name + ".wav")) != digest:
            raise RuntimeError(f"Protected voice changed: {name}")
    row.update(category="voice", transcript=record["transcript"], source_voice=record["source_voice"], approved_source=record)
    manifest["date"] = "2026-10-20"
    manifest["provenance"]["voices"] = "All three deities use their approved original Qwen3-TTS auditions copied unchanged: Sun A (圣光神谕), Night A (月下低语), and the aligned Maw B+C+D mix."
    manifest["provenance"]["license_note"] = "Original procedural environment/mechanic synthesis and generated deity voices; approved voice provenance and Apache-2.0 model licensing are recorded in each approved_source and its referenced evidence."
    manifest["clips"]["whisper_night.wav"] = row
    write_json(manifest_path, manifest)
    write_json(report_path, {
        "date_local": "2026-10-20", "approval_quote": "a吧", "approval_scope": record["approval_scope"],
        "asset": game.relative_to(ROOT).as_posix(), "source": record["source_file"],
        "same_bytes_as_approved_audition": True, "sha256": record["sha256"],
        "previous_game_sha256": before_hash, "meta_preserved_sha256": meta_hash,
        "protected_approved_voice_sha256": protected, "file_metrics": row,
        "source_frames": info.frames, "source_duration_seconds": info.frames / info.samplerate,
        "expected_subtitle_seconds": info.frames / info.samplerate + .35,
        "approved_voice_generator_load_passed": True, "game_mix_listened_to": False,
        "unity_verification": {"status": "pending"},
    })
    write_json(TRIAL / "approval.json", {
        "approved_on": "2026-10-20", "approval_quote": "a吧", "scope": record["approval_scope"],
        "source": record["source_file"], "sha256": record["sha256"],
        "listening_performed_by": "user", "in_game_mix_listened_to": False,
    })
    print(json.dumps({"copied": str(game), "sha256": record["sha256"], "meta_preserved": True, "other_approved_voices_preserved": True}))


if __name__ == "__main__":
    main()
