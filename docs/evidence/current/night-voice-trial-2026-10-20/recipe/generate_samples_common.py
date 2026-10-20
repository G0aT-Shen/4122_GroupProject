"""Generate small, reproducible deity voice auditions with official Qwen3-TTS."""
from __future__ import annotations

import argparse
import importlib.metadata
import json
import math
import os
from pathlib import Path
import time

# The model is downloaded explicitly before this script runs.
os.environ.setdefault("HF_HUB_OFFLINE", "1")
os.environ.setdefault("TRANSFORMERS_OFFLINE", "1")
os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")

TEXT = "献出理智，换取力量。"
TAKES = {
    "a": {
        "label": "近距离开价",
        "seed": 412201,
        "instruct": (
            "成熟男性，深沉自然的低男中音，声音厚实，略带沙哑颗粒，普通话清晰。"
            "你是古老而有无限耐心的神明，正在对面前唯一的一个人低声提出交易。"
            "很轻地说出条件，语气亲近但笃定，仿佛你早就知道他会答应。"
            "前半句轻描淡写，中间有自然留白，后半句略慢，收尾轻而沉稳。"
            "有自然的气息、重音和句内速度变化，克制中透着饥饿和威压。"
            "近讲的单人干声，不带背景音乐和音效。不要主持人、播音员或宣传片腔，不要喊叫。"
        ),
    },
    "b": {
        "label": "沉静的古老存在",
        "seed": 412202,
        "instruct": (
            "年长男性的低沉声线，胸腔共鸣深厚，低音有自然粗粝纹理，字音完整清楚。"
            "像一个古老、庞大、从容的存在，在寂静中只对眼前的人说话。"
            "放低音量，保留实声，前半句慢而随意地开出代价，停顿后用更轻的声音说出报酬。"
            "平静、耐心、带不容置疑的确定感，温和里藏着危险，末尾不扬起、不鼓动。"
            "自然普通话，轻重和快慢随句意变化。干净单人录音。"
            "避免朗诵、主持、广告、新闻播报、夸张反派笑声、咆哮和机械节拍。"
        ),
    },
}


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--model", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--take", choices=list(TAKES), action="append")
    parser.add_argument("--device", choices=["cuda:0", "cpu"], default="cuda:0")
    args = parser.parse_args()
    if not (args.model / "config.json").is_file():
        parser.error("The model directory is incomplete: config.json is missing.")

    import numpy as np
    import soundfile as sf
    import torch
    from transformers import set_seed
    from qwen_tts import Qwen3TTSModel

    args.output.mkdir(parents=True, exist_ok=True)
    takes = list(dict.fromkeys(args.take or list(TAKES)))
    for key in takes:
        if any((args.output / f"night-qwen-{key}-dry{suffix}").exists() for suffix in (".wav", ".json")):
            parser.error(f"Take {key} already has an audio file or metadata; choose a fresh output directory.")
    gpu = args.device.startswith("cuda")
    if gpu and not torch.cuda.is_available():
        raise RuntimeError("CUDA is unavailable; do not silently substitute another voice engine.")
    torch.set_num_threads(4)
    if gpu:
        torch.cuda.reset_peak_memory_stats()
    print(json.dumps({"event": "loading", "model": str(args.model), "device": args.device}), flush=True)
    started = time.monotonic()
    model = Qwen3TTSModel.from_pretrained(
        str(args.model),
        device_map=args.device,
        dtype=torch.bfloat16 if gpu else torch.float32,
        attn_implementation="sdpa",
        low_cpu_mem_usage=True,
    )
    common = {
        "model": "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign",
        "model_directory": str(args.model.resolve()),
        "package_versions": {
            name: importlib.metadata.version(name)
            for name in ("qwen-tts", "torch", "transformers")
        },
        "device": torch.cuda.get_device_name(0) if gpu else "CPU",
        "dtype": "bfloat16" if gpu else "float32",
        "attention": "sdpa",
        "model_load_seconds": round(time.monotonic() - started, 3),
        "text": TEXT,
        "language": "Chinese",
        "review_status": "Technical checks only; human listening approval is pending.",
    }
    print(json.dumps({"event": "loaded", "seconds": common["model_load_seconds"]}), flush=True)
    for key in takes:
        spec = TAKES[key]
        set_seed(spec["seed"])
        started = time.monotonic()
        print(json.dumps({"event": "generating", "take": key}), flush=True)
        with torch.inference_mode():
            waves, rate = model.generate_voice_design(
                text=TEXT,
                language="Chinese",
                instruct=spec["instruct"],
                non_streaming_mode=True,
                max_new_tokens=180,
            )
        wave = np.asarray(waves[0], dtype=np.float32).reshape(-1)
        duration = len(wave) / rate
        if not len(wave) or not np.isfinite(wave).all():
            raise RuntimeError(f"Take {key} contains invalid audio.")
        peak = float(np.abs(wave).max())
        rms = float(np.sqrt(np.mean(wave.astype(np.float64) ** 2)))
        if peak < 0.001 or not 1.0 <= duration <= 13.5:
            raise RuntimeError(f"Take {key} has suspicious peak/duration: {peak}, {duration}.")
        # Only attenuate to leave 3 dB headroom; never normalize silence or clip.
        gain = min(1.0, 10 ** (-3 / 20) / peak)
        output = args.output / f"night-qwen-{key}-dry.wav"
        sf.write(output, wave * gain, rate, subtype="PCM_24")
        metadata = {
            **common, **spec,
            "output": str(output.resolve()),
            "sample_rate": rate,
            "duration_seconds": round(duration, 4),
            "generation_seconds": round(time.monotonic() - started, 3),
            "raw_peak_dbfs": round(20 * math.log10(peak), 3),
            "raw_rms_dbfs": round(20 * math.log10(max(rms, 1e-12)), 3),
            "output_gain_db": round(20 * math.log10(gain), 3),
            "max_new_tokens": 180,
            "peak_cuda_allocated_mib": round(torch.cuda.max_memory_allocated() / 2**20, 1) if gpu else None,
        }
        output.with_suffix(".json").write_text(json.dumps(metadata, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(json.dumps({"event": "saved", "take": key, "duration": duration, "path": str(output)}, ensure_ascii=False), flush=True)


if __name__ == "__main__":
    main()
