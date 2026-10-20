"""Add one bright hall and level-match Sun auditions; preserve all dry sources."""
import argparse
import hashlib
import json
import math
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt
from postprocess_deity import active_mask, db, rms, stats


def bright_hall(rate, rt60, seed):
    length = math.ceil((rt60 + .10) * rate)
    impulse = np.zeros(length)
    for delay, gain in ((.045, .42), (.069, .30), (.097, .20), (.139, .12)):
        impulse[round(delay * rate)] += gain
    onset = round(.070 * rate)
    time = np.arange(length - onset) / rate
    band = butter(2, [240, min(6500, rate * .42)], btype="bandpass", fs=rate, output="sos")
    diffuse = sosfilt(band, np.random.default_rng(seed).standard_normal(len(time)))
    diffuse *= np.exp(-math.log(1000) * time / rt60) * np.minimum(time / .025, 1)
    fade = round(.060 * rate)
    diffuse[-fade:] *= np.linspace(1, 0, fade)
    diffuse *= .42 / max(float(np.linalg.norm(diffuse)), 1e-12)
    impulse[onset:] += diffuse
    impulse = sosfilt(band, impulse)
    impulse[-fade:] *= np.linspace(1, 0, fade)
    return impulse


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    args = parser.parse_args()
    directory = args.directory.resolve()
    if any(part.lower() == "assets" for part in directory.parts):
        raise ValueError("Auditions must stay outside game Assets")
    targets = [directory / "listening-levels.json"]
    for take in ("a", "b"):
        for suffix in ("space.wav", "space.analysis.json", "dry-listen.wav", "space-listen.wav"):
            targets.append(directory / f"sun-qwen-{take}-{suffix}")
    if any(path.exists() for path in targets):
        raise ValueError("A processed output already exists; choose a fresh directory")
    records = []
    for take in ("a", "b"):
        source = directory / f"sun-qwen-{take}-dry.wav"
        dry, rate = sf.read(source, dtype="float64", always_2d=True)
        if rate != 24000 or dry.shape[1] != 1 or not np.isfinite(dry).all():
            raise ValueError(f"Unexpected input: {source}")
        mask = active_mask(dry, rate)
        level = rms(dry[mask])
        if not mask.any() or level < 1e-8:
            raise ValueError(f"Silent input: {source}")
        impulse = bright_hall(rate, rt60=1.5, seed=4122300)
        room = fftconvolve(dry[:, 0], impulse, mode="full")[:, None]
        room_gain = level / max(rms(room[:len(dry)][mask]), 1e-12)
        mixed = np.pad(dry, ((0, len(room) - len(dry)), (0, 0))) * .82 + room * room_gain * .18
        requested_gain = level / max(rms(mixed[:len(dry)][mask]), 1e-12)
        gain = min(requested_gain, 10 ** (-3 / 20) / np.max(np.abs(mixed)))
        mixed *= gain
        target = directory / f"sun-qwen-{take}-space.wav"
        sf.write(target, mixed, rate, subtype="PCM_24")
        saved, saved_rate = sf.read(target, dtype="float64", always_2d=True)
        report = {
            "input_path": str(source), "output_path": str(target),
            "input_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
            "input": stats(dry, rate), "output": stats(saved, saved_rate),
            "parameters": {
                "wet_share": .18, "nominal_rt60_seconds": 1.5,
                "ir_duration_seconds": len(impulse) / rate,
                "room_band_hz": [240, min(6500, rate * .42)],
                "early_reflections_ms": [45, 69, 97, 139],
                "diffuse_onset_ms": 70, "ir_seed": 4122300,
                "pitch_shift_semitones": 0, "dry_equalization": False,
                "dry_compression": False, "additional_voices": False,
                "final_uniform_gain_db": db(gain),
            },
            "input_active_rms_dbfs": db(level),
            "output_active_rms_dbfs": db(rms(saved[:len(dry)][mask])),
            "listened_to_by_agent": False,
        }
        target.with_suffix(".analysis.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        records.append((source, target, report))
    target_level = min(-24.0, *(report["input_active_rms_dbfs"] - 3 - max(report["input"]["peak_dbfs"], report["output"]["peak_dbfs"]) for _, _, report in records))
    levels = {
        "method": "Uniform active-block RMS matching, not LUFS or subjective equal loudness",
        "target_active_rms_dbfs": target_level, "compression_or_limiting": False,
        "listened_to_by_agent": False, "user_approved": False, "files": [],
    }
    for source, spatial, report in records:
        gain_db = target_level - report["input_active_rms_dbfs"]
        for path in (source, spatial):
            audio, rate = sf.read(path, dtype="float64", always_2d=True)
            audio *= 10 ** (gain_db / 20)
            target = path.with_name(path.stem + "-listen.wav")
            sf.write(target, audio, rate, subtype="PCM_24")
            saved, saved_rate = sf.read(target, dtype="float64", always_2d=True)
            if not np.isfinite(saved).all() or np.max(np.abs(saved)) >= 1:
                raise ValueError("Invalid saved listening copy")
            levels["files"].append({"file": target.name, "gain_db": gain_db, **stats(saved, saved_rate), "sha256": hashlib.sha256(target.read_bytes()).hexdigest()})
    (directory / "listening-levels.json").write_text(json.dumps(levels, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"target_active_rms_dbfs": target_level, "files": [{"file": row["file"], "seconds": row["duration_seconds"], "peak_dbfs": row["peak_dbfs"]} for row in levels["files"]]}, ensure_ascii=False))


if __name__ == "__main__":
    main()
