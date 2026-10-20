"""Finish Night A/B auditions with one restrained room; preserve the dry WAVs.

Usage: python finish_night_samples.py ../qwen-v1
Only writes new files beneath this trial's docs directory. Refuses overwrites.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import math
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt

from postprocess_deity import active_mask, db, rms, stats


TRIAL_ROOT = Path(__file__).resolve().parent.parent
RATE = 24000
IR_SEED = 4122400
WET_SHARE = 0.12
RT60 = 0.60
PEAK_CEILING_DBFS = -3.0


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def require_trial_path(path: Path) -> Path:
    resolved = path.resolve()
    if not resolved.is_relative_to(TRIAL_ROOT) or "docs" not in (
        part.lower() for part in resolved.parts
    ):
        raise ValueError(f"Output must stay within this trial's docs folder: {resolved}")
    return resolved


def write_json_new(path: Path, value: dict) -> None:
    with path.open("x", encoding="utf-8", newline="\n") as stream:
        json.dump(value, stream, ensure_ascii=False, indent=2, allow_nan=False)
        stream.write("\n")


def write_wav_new(path: Path, samples: np.ndarray) -> tuple[np.ndarray, int]:
    # Exclusive creation prevents a rerun from silently replacing a prior audition.
    with path.open("xb") as stream:
        sf.write(stream, samples, RATE, subtype="PCM_24", format="WAV")
    return sf.read(path, dtype="float64", always_2d=True)


def night_room() -> np.ndarray:
    """Deterministic 350-6500 Hz room, shared by both performances."""
    length = math.ceil((RT60 + 0.080) * RATE)
    impulse = np.zeros(length, dtype=np.float64)
    for delay, gain in ((0.027, 0.48), (0.043, 0.28), (0.073, 0.16)):
        impulse[round(delay * RATE)] += gain
    onset = round(0.050 * RATE)
    time = np.arange(length - onset) / RATE
    band = butter(2, [350, 6500], btype="bandpass", fs=RATE, output="sos")
    diffuse = sosfilt(band, np.random.default_rng(IR_SEED).standard_normal(len(time)))
    diffuse *= np.exp(-math.log(1000) * time / RT60) * np.minimum(time / 0.018, 1)
    fade = round(0.030 * RATE)
    diffuse[-fade:] *= np.linspace(1, 0, fade)
    diffuse *= 0.34 / max(float(np.linalg.norm(diffuse)), 1e-12)
    impulse[onset:] += diffuse
    impulse = sosfilt(band, impulse)
    impulse[-fade:] *= np.linspace(1, 0, fade)
    return impulse


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="Trial WAV directory, normally qwen-v1")
    args = parser.parse_args()
    directory = require_trial_path(args.directory)
    if not directory.is_dir():
        parser.error("The input directory must already exist")

    targets = [directory / "listening-levels.json"]
    for take in ("a", "b"):
        for suffix in ("space", "dry-listen", "space-listen"):
            targets.extend([
                directory / f"night-qwen-{take}-{suffix}.wav",
                directory / f"night-qwen-{take}-{suffix}.analysis.json",
            ])
    existing = [str(path) for path in targets if path.exists()]
    if existing:
        raise ValueError(f"Refusing to overwrite processed outputs: {existing}")

    # Validate both original takes before creating any derived file.
    inputs = []
    for take in ("a", "b"):
        source = directory / f"night-qwen-{take}-dry.wav"
        info = sf.info(source)
        dry, rate = sf.read(source, dtype="float64", always_2d=True)
        if (info.format != "WAV" or info.subtype != "PCM_24" or rate != RATE
                or dry.shape[1] != 1 or len(dry) == 0 or not np.isfinite(dry).all()):
            raise ValueError(f"Expected finite nonempty 24 kHz mono PCM24 WAV: {source}")
        if np.max(np.abs(dry)) >= 1:
            raise ValueError(f"Clipped source: {source}")
        mask = active_mask(dry, rate)
        level = rms(dry[mask]) if mask.any() else 0.0
        if level < 1e-8:
            raise ValueError(f"Silent source: {source}")
        inputs.append((take, source, sha256(source), dry, mask, level))

    impulse = night_room()
    records = []
    for take, source, source_sha, dry, mask, level in inputs:
        room = fftconvolve(dry[:, 0], impulse, mode="full")[:, None]
        room_gain = level / max(rms(room[:len(dry)][mask]), 1e-12)
        mixed = np.pad(dry, ((0, len(room) - len(dry)), (0, 0))) * (1 - WET_SHARE)
        mixed += room * room_gain * WET_SHARE
        requested_gain = level / max(rms(mixed[:len(dry)][mask]), 1e-12)
        gain = min(requested_gain, 10 ** (PEAK_CEILING_DBFS / 20) / np.max(np.abs(mixed)))
        mixed *= gain
        if not np.isfinite(mixed).all():
            raise ValueError("Processing produced non-finite samples")
        target = directory / f"night-qwen-{take}-space.wav"
        saved, saved_rate = write_wav_new(target, mixed)
        output_level = rms(saved[:len(dry)][mask])
        report = {
            "input_path": str(source), "output_path": str(target),
            "input_sha256": source_sha, "output_sha256": sha256(target),
            "input": stats(dry, RATE), "output": stats(saved, saved_rate),
            "parameters": {
                "wet_share": WET_SHARE, "nominal_rt60_seconds": RT60,
                "ir_duration_seconds": len(impulse) / RATE,
                "room_band_hz": [350, 6500], "early_reflections_ms": [27, 43, 73],
                "early_reflection_gains": [0.48, 0.28, 0.16],
                "diffuse_onset_ms": 50, "ir_seed": IR_SEED,
                "pitch_shift_semitones": 0, "dry_equalization": False,
                "dry_compression": False, "additional_voices": False,
                "peak_ceiling_dbfs": PEAK_CEILING_DBFS,
                "room_active_rms_gain_db": db(room_gain),
                "final_uniform_gain_db": db(gain),
                "peak_headroom_reduced_rms_match": bool(gain < requested_gain),
            },
            "input_active_rms_dbfs": db(level),
            "output_active_rms_dbfs": db(output_level),
            "active_rms_difference_db": db(output_level / level),
            "listened_to_by_agent": False, "user_approved": False,
            "integrated_into_game": False,
            "nominal_decay_note": "Designed diffuse-envelope RT60; not measured speech-file RT60.",
        }
        write_json_new(target.with_suffix(".analysis.json"), report)
        records.append((source, target, dry, mask, report))

    # One RMS target and one gain per take apply to its dry and spatial versions.
    # The extra minimum guarantees at least 3 dB headroom in every listening copy.
    target_level = min(-24.0, *(
        report["input_active_rms_dbfs"] + PEAK_CEILING_DBFS
        - max(report["input"]["peak_dbfs"], report["output"]["peak_dbfs"])
        for _, _, _, _, report in records
    ))
    levels = {
        "method": "Uniform input-selected active-block RMS matching; not LUFS or subjective equal loudness",
        "target_active_rms_dbfs": target_level,
        "compression_or_limiting": False, "pitch_shift_semitones": 0,
        "listened_to_by_agent": False, "user_approved": False,
        "integrated_into_game": False, "files": [],
    }
    for source, spatial, dry, mask, report in records:
        gain_db = target_level - report["input_active_rms_dbfs"]
        for path in (source, spatial):
            audio, _ = sf.read(path, dtype="float64", always_2d=True)
            audio *= 10 ** (gain_db / 20)
            target = path.with_name(path.stem + "-listen.wav")
            saved, saved_rate = write_wav_new(target, audio)
            if not np.isfinite(saved).all() or np.max(np.abs(saved)) >= 1:
                raise ValueError(f"Invalid saved listening copy: {target}")
            item = {
                "file": target.name, "source_file": path.name,
                "source_sha256": sha256(path), "gain_db": gain_db,
                **stats(saved, saved_rate),
                "active_rms_dbfs_on_dry_mask": db(rms(saved[:len(dry)][mask])),
                "sha256": sha256(target),
            }
            levels["files"].append(item)
            write_json_new(target.with_suffix(".analysis.json"), {
                **item, "method": levels["method"],
                "uniform_gain_only": True, "compression_or_limiting": False,
                "listened_to_by_agent": False, "user_approved": False,
                "integrated_into_game": False,
            })
    if any(sha256(source) != original_sha for _, source, original_sha, *_ in inputs):
        raise ValueError("A source dry WAV changed during processing")
    levels["original_dry_sources_preserved"] = True
    write_json_new(directory / "listening-levels.json", levels)
    print(json.dumps({
        "target_active_rms_dbfs": target_level,
        "original_dry_sources_preserved": True,
        "files": [{"file": row["file"], "seconds": row["duration_seconds"],
                   "peak_dbfs": row["peak_dbfs"]} for row in levels["files"]],
    }, ensure_ascii=False))


if __name__ == "__main__":
    main()
