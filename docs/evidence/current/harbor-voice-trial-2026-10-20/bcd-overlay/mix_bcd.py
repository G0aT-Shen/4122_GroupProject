"""Create a three-voice Maw audition. Never replaces a game voice or source WAV."""
from pathlib import Path
import hashlib
import importlib.util
import json
import math

import librosa
import numpy as np
import soundfile as sf


OUT = Path(__file__).resolve().parent
TRIAL = OUT.parent
EVIDENCE = TRIAL.parent
RATE = 24000
# Independently identified low-energy intervals, not word-level ASR timings.
# Each segment is mapped to the matching interval in B without pitch shifting.
SPECS = {
    "b": {
        "path": EVIDENCE / "harbor-voice-trial-2026-10-18/qwen-v1/maw-qwen-b-dry.wav",
        "boundaries_seconds": [0.0, 1.69, 2.12, 3.52],
    },
    "c": {
        "path": TRIAL / "qwen-v2/maw-qwen-c-dry.wav",
        "boundaries_seconds": [0.0, 1.48, 1.82, 3.12],
    },
    "d": {
        "path": TRIAL / "qwen-v2/maw-qwen-d-dry.wav",
        "boundaries_seconds": [0.02, 1.90, 2.40, 4.08],
    },
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def db(amplitude):
    return 20 * math.log10(max(float(amplitude), 1e-12))


def main():
    output = OUT / "maw-bcd-overlap-dry.wav"
    report_path = OUT / "mix-recipe.json"
    if output.exists() or report_path.exists():
        raise RuntimeError("Choose a new output location; do not overwrite an audition.")
    room_script = TRIAL / "recipe/postprocess_deity.py"
    loader = importlib.util.spec_from_file_location("maw_room_utilities", room_script)
    room = importlib.util.module_from_spec(loader)
    loader.loader.exec_module(room)
    base_bounds = np.round(np.array(SPECS["b"]["boundaries_seconds"]) * RATE).astype(int)
    records = []
    stems = []
    for key, spec in SPECS.items():
        source = spec["path"]
        wave, rate = sf.read(source, dtype="float64")
        if rate != RATE or wave.ndim != 1 or not np.isfinite(wave).all():
            raise RuntimeError(f"Unexpected input format: {source}")
        if key == "b":
            aligned = wave.copy()
            stretches = [1.0, 1.0, 1.0]
        else:
            source_bounds = np.round(np.array(spec["boundaries_seconds"]) * RATE).astype(int)
            aligned = np.zeros(base_bounds[-1], dtype=np.float64)
            stretches = []
            for part in range(3):
                segment = wave[source_bounds[part]:source_bounds[part + 1]]
                target_length = int(base_bounds[part + 1] - base_bounds[part])
                stretch_rate = len(segment) / target_length
                mapped = librosa.effects.time_stretch(segment, rate=stretch_rate, n_fft=1024, hop_length=256)
                mapped = librosa.util.fix_length(mapped, size=target_length)
                # Joins fall in independently measured low-energy regions.
                # Short fades suppress a boundary click without cross-layer delays.
                fade = min(round(RATE * .004), len(mapped) // 2)
                mapped[:fade] *= np.linspace(0.0, 1.0, fade)
                mapped[-fade:] *= np.linspace(1.0, 0.0, fade)
                aligned[base_bounds[part]:base_bounds[part + 1]] = mapped
                stretches.append(stretch_rate)
        active = room.active_mask(aligned[:, None], RATE)
        active_rms = room.rms(aligned[active])
        gain = 10 ** (-24 / 20) / max(active_rms, 1e-12)
        stems.append(aligned * gain / 3.0)
        records.append({
            "take": key,
            "source": str(source),
            "source_sha256": digest(source),
            "source_boundaries_seconds": spec["boundaries_seconds"],
            "target_boundaries_seconds": SPECS["b"]["boundaries_seconds"],
            "pitch_preserving_time_stretch_rates": stretches,
            "aligned_active_rms_before_gain_dbfs": db(active_rms),
            "gain_before_equal_weight_db": db(gain),
            "mix_weight": 1 / 3,
        })
    mixed = np.sum(stems, axis=0)
    active = room.active_mask(mixed[:, None], RATE)
    requested_gain = 10 ** (-24 / 20) / max(room.rms(mixed[active]), 1e-12)
    gain = min(requested_gain, 10 ** (-3 / 20) / np.max(np.abs(mixed)))
    mixed *= gain
    sf.write(output, mixed, RATE, subtype="PCM_24")
    saved, saved_rate = sf.read(output, dtype="float64", always_2d=True)
    if not np.isfinite(saved).all() or np.max(np.abs(saved)) >= 1.0:
        raise RuntimeError("Invalid saved mix")
    report = {
        "date_local": "2026-10-20",
        "user_request": "将bcd重叠在一起我听听效果",
        "text": "献出理智，换取力量。",
        "sources": records,
        "alignment_method": "B reference; low-energy clause boundaries, C/D pitch-preserving phase-vocoder duration mapping. No word-level alignment claim.",
        "librosa_version": librosa.__version__,
        "final_uniform_gain_db": db(gain),
        "compression_or_limiting": False,
        "source_pitch_shift_semitones": 0,
        "pan": "All three centered; mono output",
        "dry_output": room.stats(saved, saved_rate),
        "dry_sha256": digest(output),
        "subjective_listening_performed": False,
        "user_approved": False,
        "integrated_into_game": False,
    }
    report_path.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"output": str(output), "duration": len(saved) / saved_rate, "peak_dbfs": db(np.max(np.abs(saved)))}, ensure_ascii=False))


if __name__ == "__main__":
    main()
