"""Verify eight Night audition WAVs and preserve the approved Sun/Maw baseline.

Usage: python verify_night_samples.py ../qwen-v1
Writes one new technical-verification.json in this trial's root, under docs.
This is file/sample verification, not listening, approval, or game integration.
"""

from __future__ import annotations

import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path

import numpy as np
import soundfile as sf

from postprocess_deity import active_mask, db, rms


TRIAL_ROOT = Path(__file__).resolve().parent.parent
PROJECT_ROOT = TRIAL_ROOT.parents[3]


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="Directory containing the eight candidate WAVs")
    args = parser.parse_args()
    directory = args.directory.resolve()
    if not directory.is_relative_to(TRIAL_ROOT):
        parser.error("Inputs must stay within this trial's docs directory")
    output = TRIAL_ROOT / "technical-verification.json"
    if output.exists():
        parser.error(f"Refusing to overwrite {output}")
    levels = json.loads((directory / "listening-levels.json").read_text(encoding="utf-8"))
    listening_hashes = {row["file"]: row["sha256"] for row in levels["files"]}
    files = []
    frames = {}
    for take in ("a", "b"):
        for suffix in ("dry", "space", "dry-listen", "space-listen"):
            path = directory / f"night-qwen-{take}-{suffix}.wav"
            try:
                info = sf.info(path)
                samples, rate = sf.read(path, dtype="float64", always_2d=True)
                digest = sha256(path)
                finite = bool(np.isfinite(samples).all())
                peak = float(np.max(np.abs(samples))) if len(samples) and finite else 0.0
                level = rms(samples) if len(samples) and finite else 0.0
                clipped = int(np.count_nonzero(np.abs(samples) >= 1.0))
                mask = active_mask(samples, rate) if len(samples) and finite else np.zeros(len(samples), bool)
                active = rms(samples[mask]) if mask.any() else 0.0
                expected_sha = listening_hashes.get(path.name)
                if suffix in ("dry", "space"):
                    spatial_report = json.loads((directory / f"night-qwen-{take}-space.analysis.json").read_text(encoding="utf-8"))
                    expected_sha = spatial_report["input_sha256" if suffix == "dry" else "output_sha256"]
                passed = bool(
                    info.format == "WAV" and info.subtype == "PCM_24"
                    and rate == 24000 and info.channels == 1 and len(samples) > 0
                    and finite and peak > 1e-7 and level > 1e-8 and clipped == 0
                    and digest == expected_sha
                )
                row = {
                    "file": path.name, "sha256": digest,
                    "sha256_matches_processing_record": digest == expected_sha,
                    "sample_rate": rate, "channels": info.channels,
                    "format": info.format, "subtype": info.subtype,
                    "frames": len(samples), "seconds": len(samples) / rate,
                    "all_samples_finite": finite, "non_silent": bool(level > 1e-8),
                    "peak_dbfs": db(peak), "whole_file_rms_dbfs": db(level),
                    "active_rms_dbfs": db(active), "full_scale_sample_count": clipped,
                    "passed": passed,
                }
                frames[(take, suffix)] = len(samples)
            except Exception as error:
                row = {"file": path.name, "passed": False, "error": f"{type(error).__name__}: {error}"}
            files.append(row)

    # Convolution extends each take by IR_length - 1; listening copies never alter timing.
    expected_tail_frames = round(0.680 * 24000) - 1
    timing_checks = []
    for take in ("a", "b"):
        required = [(take, suffix) for suffix in ("dry", "space", "dry-listen", "space-listen")]
        valid = all(key in frames for key in required)
        passed = bool(valid and
            frames[(take, "dry")] == frames[(take, "dry-listen")]
            and frames[(take, "space")] == frames[(take, "space-listen")]
            and frames[(take, "space")] - frames[(take, "dry")] == expected_tail_frames)
        timing_checks.append({"take": take, "expected_tail_frames": expected_tail_frames, "passed": passed})

    approved_path = PROJECT_ROOT / "tools" / "approved_harbor_voices.json"
    approved = json.loads(approved_path.read_text(encoding="utf-8"))["voices"]
    protected = []
    for voice in ("whisper_sun", "whisper_maw"):
        entry = approved[voice]
        game_file = PROJECT_ROOT / "Assets" / "_Project" / "Resources" / "Audio" / "Harbor" / f"{voice}.wav"
        source_file = (PROJECT_ROOT / entry["source_file"]).resolve()
        actual_game = sha256(game_file)
        actual_reference = sha256(source_file)
        protected.append({
            "voice": voice, "game_sha256": actual_game,
            "approved_reference_sha256": actual_reference,
            "approved_manifest_sha256": entry["sha256"],
            "matches_approved": actual_game == actual_reference == entry["sha256"],
        })

    report = {
        "verified_utc": datetime.now(timezone.utc).isoformat(),
        "passed": bool(len(files) == 8 and all(row["passed"] for row in files)
                       and all(row["passed"] for row in timing_checks)
                       and all(row["matches_approved"] for row in protected)),
        "expected_wav_count": 8, "files": files, "timing_checks": timing_checks,
        "approved_game_voices": protected,
        "user_listening_approval_pending": True, "user_approved": False,
        "agent_listened_to_audio": False, "speech_recognition_performed": False,
        "night_candidates_integrated_into_game": False,
        "limitations": "File/sample checks cannot establish acting, mystery, coolness, goddess character, diction, or subjective quality. User audition is required.",
    }
    with output.open("x", encoding="utf-8", newline="\n") as stream:
        json.dump(report, stream, ensure_ascii=False, indent=2, allow_nan=False)
        stream.write("\n")
    print(json.dumps({"passed": report["passed"], "verified_wav_count": len(files), "report": str(output)}, ensure_ascii=False))
    if not report["passed"]:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
