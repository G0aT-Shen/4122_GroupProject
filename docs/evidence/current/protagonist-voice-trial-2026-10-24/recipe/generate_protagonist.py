"""Offline protagonist auditions. Preserve raw output and every generation setting."""
from __future__ import annotations

import argparse
import hashlib
import importlib.metadata
import json
import math
import os
from pathlib import Path
import time

os.environ["HF_HUB_OFFLINE"] = "1"
os.environ["TRANSFORMERS_OFFLINE"] = "1"
os.environ["HF_HUB_DISABLE_TELEMETRY"] = "1"


def dump(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--spec", type=Path, default=Path(__file__).with_name("voice-design.json"))
    parser.add_argument("--output", type=Path, default=Path(__file__).resolve().parents[1] / "qwen-v1")
    parser.add_argument("--take", action="append", choices=["a", "b"])
    args = parser.parse_args()
    spec = json.loads(args.spec.read_text(encoding="utf-8-sig"))
    args.output.mkdir(parents=True, exist_ok=True)
    keys = list(dict.fromkeys(args.take or spec["takes"]))
    for key in keys:
        if any(args.output.glob(f"nate-{key}-*")):
            raise FileExistsError(f"Take {key} already exists. Choose a new output directory.")

    import numpy as np
    import soundfile as sf
    import torch
    from qwen_tts import Qwen3TTSModel
    from transformers import set_seed

    if not torch.cuda.is_available():
        raise RuntimeError("CUDA unavailable; do not substitute another voice engine.")
    torch.set_num_threads(4)
    torch.cuda.reset_peak_memory_stats()
    started = time.monotonic()
    print(json.dumps({"event": "loading", "device": torch.cuda.get_device_name(0)}), flush=True)
    model = Qwen3TTSModel.from_pretrained(
        spec["model_directory"], device_map="cuda:0", dtype=torch.bfloat16,
        attn_implementation="sdpa", low_cpu_mem_usage=True,
    )
    common = {
        "model": spec["model"], "model_directory": spec["model_directory"],
        "language": spec["language"], "text": spec["text"],
        "source_lines": spec["source_lines"], "generation": spec["generation"],
        "device": torch.cuda.get_device_name(0), "dtype": "bfloat16", "attention": "sdpa",
        "model_load_seconds": round(time.monotonic() - started, 3),
        "package_versions": {n: importlib.metadata.version(n) for n in ("qwen-tts", "torch", "transformers", "soundfile", "numpy")},
        "review_status": "Technical validation only; subjective listening and text accuracy pending.",
        "offline": True,
    }
    print(json.dumps({"event": "loaded", "seconds": common["model_load_seconds"]}), flush=True)
    for key in keys:
        take = spec["takes"][key]
        set_seed(take["seed"])
        started = time.monotonic()
        print(json.dumps({"event": "generating", "take": key}), flush=True)
        with torch.inference_mode():
            waves, rate = model.generate_voice_design(
                text=spec["text"], language=spec["language"],
                instruct=take["instruct"], **spec["generation"],
            )
        wave = np.asarray(waves[0], dtype=np.float32).reshape(-1)
        duration = len(wave) / rate
        if not len(wave) or not np.isfinite(wave).all():
            raise ValueError(f"Take {key}: invalid waveform")
        peak = float(np.max(np.abs(wave)))
        if peak < 0.001 or not 6 <= duration <= 33:
            raise ValueError(f"Take {key}: suspicious duration/peak: {duration}/{peak}")
        raw_path = args.output / f"nate-{key}-raw.wav"
        sf.write(raw_path, wave, rate, subtype="FLOAT")

        # Listening copy: trim only near-silence, add short margins, constant gain.
        frame = max(1, int(rate * .02))
        padded = np.pad(wave, (0, (-len(wave)) % frame))
        frame_rms = np.sqrt(np.mean(padded.astype(np.float64).reshape(-1, frame) ** 2, axis=1))
        active = np.flatnonzero(frame_rms > max(.001, float(frame_rms.max()) * .025))
        if not len(active):
            raise ValueError(f"Take {key}: no active speech")
        start = max(0, int(active[0] * frame - rate * .12))
        stop = min(len(wave), int((active[-1] + 1) * frame + rate * .18))
        listen = wave[start:stop].copy()
        active_rms = float(np.sqrt(np.mean(frame_rms[active] ** 2)))
        target_gain = 10 ** (-22 / 20) / active_rms
        gain = min(target_gain, 10 ** (-3 / 20) / float(np.abs(listen).max()))
        listen *= gain
        listen = np.pad(listen, (int(.15 * rate), int(.25 * rate)))
        # Fades affect only the added silent margins.
        fade = min(int(rate * .005), len(listen) // 2)
        listen[:fade] *= np.linspace(0, 1, fade)
        listen[-fade:] *= np.linspace(1, 0, fade)
        path = args.output / f"nate-{key}-listen.wav"
        sf.write(path, listen, rate, subtype="PCM_24")
        metadata = {
            **common, **take, "take": key, "sample_rate": rate,
            "generation_seconds": round(time.monotonic() - started, 3),
            "raw_duration_seconds": round(duration, 4),
            "listening_duration_seconds": round(len(listen) / rate, 4),
            "raw_peak_dbfs": round(20 * math.log10(peak), 3),
            "raw_active_rms_dbfs": round(20 * math.log10(active_rms), 3),
            "listening_gain_db": round(20 * math.log10(gain), 3),
            "listening_peak_dbfs": round(20 * math.log10(float(np.abs(listen).max())), 3),
            "listening_active_rms_dbfs": round(20 * math.log10(active_rms * gain), 3),
            "trim_source_seconds": [round(start / rate, 4), round(stop / rate, 4)],
            "processing": "Constant gain and silence margins only. No EQ, pitch, speed, reverb or layering.",
            "raw_sha256": hashlib.sha256(raw_path.read_bytes()).hexdigest(),
            "listening_sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "peak_cuda_allocated_mib": round(torch.cuda.max_memory_allocated() / 2**20, 1),
        }
        dump(path.with_suffix(".json"), metadata)
        print(json.dumps({"event": "saved", "take": key, "seconds": metadata["listening_duration_seconds"], "path": str(path)}, ensure_ascii=False), flush=True)


if __name__ == "__main__":
    main()
