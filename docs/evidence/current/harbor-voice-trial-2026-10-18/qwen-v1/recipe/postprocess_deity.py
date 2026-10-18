"""Subtle dark room for a naturally performed deity voice; never changes pitch.

Example:
    python postprocess_deity.py maw_dry.wav maw_space.wav

Requires numpy, scipy and soundfile. Keeps the input sample rate and channels.
The original dry signal is untouched except for final uniform level matching.
This is technical processing, not a substitute for judging the performance.
"""

from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.signal import butter, fftconvolve, sosfilt


def db(value: float) -> float | None:
    return 20.0 * math.log10(value) if value > 0.0 else None


def rms(samples: np.ndarray) -> float:
    return float(np.sqrt(np.mean(np.square(samples), dtype=np.float64)))


def active_mask(samples: np.ndarray, sample_rate: int) -> np.ndarray:
    """Use 20 ms blocks above -40 dB relative to the strongest RMS block."""
    block = max(1, int(round(sample_rate * 0.020)))
    energies = np.array([
        rms(samples[start:start + block])
        for start in range(0, len(samples), block)
    ])
    selected = energies > max(float(energies.max()) * 0.01, 1e-8)
    return np.repeat(selected, block)[:len(samples)]


def dark_impulse(sample_rate: int, rt60: float, seed: int) -> np.ndarray:
    """Fixed early reflections plus a damped, deterministic diffuse FIR tail."""
    # FIR length includes predelay and a 30 ms fade; no abrupt tail truncation.
    length = int(math.ceil((rt60 + 0.080) * sample_rate))
    impulse = np.zeros(length, dtype=np.float64)
    for delay, gain in ((0.024, 0.50), (0.037, 0.32),
                        (0.053, 0.20), (0.071, 0.11)):
        impulse[int(round(delay * sample_rate))] += gain

    tail_start = int(round(0.050 * sample_rate))
    time = np.arange(length - tail_start) / sample_rate
    rng = np.random.default_rng(seed)
    diffuse = rng.standard_normal(len(time))
    # Filter only the room. The actor's consonants, pitch and transients stay dry.
    band = butter(2, [180.0, min(3200.0, sample_rate * 0.40)],
                  btype="bandpass", fs=sample_rate, output="sos")
    diffuse = sosfilt(band, diffuse)
    diffuse *= np.exp(-math.log(1000.0) * time / rt60)
    diffuse *= np.minimum(time / 0.018, 1.0)
    fade = min(len(diffuse), int(round(0.030 * sample_rate)))
    diffuse[-fade:] *= np.linspace(1.0, 0.0, fade)
    # Unit-energy normalization keeps the diffuse part predictable across rates.
    diffuse *= 0.34 / max(float(np.linalg.norm(diffuse)), 1e-12)
    impulse[tail_start:] += diffuse
    impulse = sosfilt(band, impulse)
    impulse[-fade:] *= np.linspace(1.0, 0.0, fade)
    return impulse


def stats(samples: np.ndarray, sample_rate: int) -> dict:
    peak = float(np.max(np.abs(samples)))
    return {
        "frames": int(len(samples)),
        "duration_seconds": round(len(samples) / sample_rate, 6),
        "sample_rate": int(sample_rate),
        "channels": int(samples.shape[1]),
        "peak_linear": peak,
        "peak_dbfs": db(peak),
        "whole_file_rms_dbfs": db(rms(samples)),
        "samples_at_or_above_full_scale": int(np.count_nonzero(np.abs(samples) >= 1.0)),
        "all_samples_finite": bool(np.isfinite(samples).all()),
    }


def safe_output(path: Path, input_path: Path) -> None:
    if path == input_path:
        raise ValueError("Output must differ from the input; the dry voice is preserved.")
    if any(part.lower() == "assets" for part in path.parts):
        raise ValueError("This trial script must not write into an Assets directory.")
    if path.exists():
        raise ValueError(f"Refusing to overwrite an existing file: {path}")
    if not path.parent.is_dir():
        raise ValueError(f"Output parent directory does not exist: {path.parent}")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("input", type=Path, help="Natural dry WAV; preserved unchanged")
    parser.add_argument("output", type=Path, help="New spatial WAV, outside game Assets")
    parser.add_argument("--report", type=Path, help="New JSON report (default: output.analysis.json)")
    parser.add_argument("--wet", type=float, default=0.12,
                        help="Room share after active-window RMS matching, 0.08-0.15 (default 0.12)")
    parser.add_argument("--rt60", type=float, default=0.90,
                        help="Nominal room decay in seconds, 0.7-1.1 (default 0.90)")
    parser.add_argument("--seed", type=int, default=4122,
                        help="Fixed diffuse-tail seed for reproducibility")
    args = parser.parse_args()
    if not 0.08 <= args.wet <= 0.15:
        parser.error("--wet must be between 0.08 and 0.15")
    if not 0.7 <= args.rt60 <= 1.1:
        parser.error("--rt60 must be between 0.7 and 1.1 seconds")

    source = args.input.resolve()
    target = args.output.resolve()
    report_path = (args.report or target.with_suffix(".analysis.json")).resolve()
    if source.suffix.lower() != ".wav" or target.suffix.lower() != ".wav":
        parser.error("Input and output must be WAV paths")
    if report_path.suffix.lower() != ".json" or report_path == target:
        parser.error("Report must be a separate JSON file")
    try:
        safe_output(target, source)
        safe_output(report_path, source)
    except ValueError as error:
        parser.error(str(error))

    dry, sample_rate = sf.read(source, dtype="float64", always_2d=True)
    if len(dry) == 0 or dry.shape[1] not in (1, 2):
        parser.error("Input must be a non-empty mono or stereo WAV")
    if sample_rate < 8000:
        parser.error("Input sample rate must be at least 8000 Hz")
    if not np.isfinite(dry).all():
        parser.error("Input contains non-finite samples")
    mask = active_mask(dry, sample_rate)
    if not mask.any():
        parser.error("Input has no detectable signal")
    dry_level = rms(dry[mask])

    # Shared room for both channels avoids a doubled actor or artificial width.
    impulse = dark_impulse(sample_rate, args.rt60, args.seed)
    room = np.column_stack([
        fftconvolve(dry[:, channel], impulse, mode="full")
        for channel in range(dry.shape[1])
    ])
    room_level = rms(room[:len(dry)][mask])
    room_match = dry_level / max(room_level, 1e-12)
    padded_dry = np.pad(dry, ((0, len(room) - len(dry)), (0, 0)))
    result = padded_dry * (1.0 - args.wet) + room * room_match * args.wet
    mix_level = rms(result[:len(dry)][mask])
    requested_gain = dry_level / max(mix_level, 1e-12)
    peak = float(np.max(np.abs(result)))
    # Uniform gain, never a compressor or limiter: preserve the actor's dynamics.
    ceiling = 10.0 ** (-1.0 / 20.0)
    actual_gain = min(requested_gain, ceiling / max(peak, 1e-12))
    result *= actual_gain
    if not np.isfinite(result).all():
        raise ValueError("Processing produced non-finite samples")

    sf.write(target, result, sample_rate, subtype="PCM_24", format="WAV")
    # Validate the saved/quantized WAV instead of reporting only the float buffer.
    saved, saved_rate = sf.read(target, dtype="float64", always_2d=True)
    active_out = rms(saved[:len(dry)][mask])
    report = {
        "input_path": str(source),
        "output_path": str(target),
        "input": stats(dry, sample_rate),
        "output": stats(saved, saved_rate),
        "parameters": {
            "wet_share": args.wet,
            "nominal_rt60_seconds": args.rt60,
            "ir_length_seconds": len(impulse) / sample_rate,
            "early_reflections_ms": [24, 37, 53, 71],
            "diffuse_onset_ms": 50,
            "room_band_hz": [180, min(3200.0, sample_rate * 0.40)],
            "seed": args.seed,
            "output_subtype": "PCM_24",
            "pitch_shift_semitones": 0,
            "dry_equalization": False,
            "peak_ceiling_dbfs": -1.0,
            "room_active_rms_gain_db": db(room_match),
            "final_gain_db": db(actual_gain),
            "peak_headroom_reduced_rms_match": actual_gain < requested_gain,
        },
        "level_comparison": {
            "method": "RMS on the same input-selected active 20 ms blocks; not LUFS",
            "input_active_rms_dbfs": db(dry_level),
            "output_active_rms_dbfs": db(active_out),
            "active_rms_difference_db": db(active_out / dry_level),
        },
        "verification": {
            "technical_only": True,
            "listened_to": False,
            "requires_listening": "Assess diction, acting, room amount and deity character; metrics cannot establish these.",
            "nominal_decay_note": "RT60 describes the designed diffuse envelope, not a measured room decay of the speech file.",
        },
    }
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"output": str(target), "report": str(report_path),
                      "active_rms_difference_db": db(active_out / dry_level)}, ensure_ascii=False))


if __name__ == "__main__":
    main()
