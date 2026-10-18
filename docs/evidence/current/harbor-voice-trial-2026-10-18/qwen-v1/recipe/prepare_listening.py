"""Create level-matched listening copies; preserve raw samples and dynamics."""
import argparse
import json
import math
from pathlib import Path

import numpy as np
import soundfile as sf

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("directory", type=Path)
args = parser.parse_args()
records = []
for report_file in sorted(args.directory.glob("maw-qwen-*-space.analysis.json")):
    report = json.loads(report_file.read_text(encoding="utf-8"))
    rms_db = report["level_comparison"]["input_active_rms_dbfs"]
    peak_db = max(report["input"]["peak_dbfs"], report["output"]["peak_dbfs"])
    records.append((report, rms_db, peak_db))
if not records:
    raise SystemExit("No spatial reports found.")
# Choose one target all takes can reach without limiting or compression.
target_db = min(-24.0, *(rms_db - 3.0 - peak_db for _, rms_db, peak_db in records))
outputs = []
for report, rms_db, _ in records:
    for field in ("input_path", "output_path"):
        source = Path(report[field])
        target = source.with_name(source.stem + "-listen.wav")
        if target.exists():
            raise SystemExit(f"Listening copy already exists: {target}")
        outputs.append((source, target, target_db - rms_db))
manifest_path = args.directory / "listening-levels.json"
if manifest_path.exists():
    raise SystemExit("Listening manifest already exists.")
manifest = {
    "method": "Uniform gain; matching active-block RMS, not a perceptual LUFS measurement.",
    "target_active_rms_dbfs": target_db,
    "compression_or_limiting": False,
    "listened_to_by_agent": False,
    "files": [],
}
for source, target, gain_db in outputs:
    samples, rate = sf.read(source, dtype="float64", always_2d=True)
    samples *= 10 ** (gain_db / 20)
    if not np.isfinite(samples).all() or np.abs(samples).max() >= 1:
        raise SystemExit(f"Invalid output for {source}.")
    sf.write(target, samples, rate, subtype="PCM_24")
    saved, saved_rate = sf.read(target, dtype="float64", always_2d=True)
    manifest["files"].append({
        "file": target.name,
        "gain_db": gain_db,
        "peak_dbfs": 20 * math.log10(float(np.abs(saved).max())),
        "sample_rate": saved_rate,
        "channels": saved.shape[1],
        "duration_seconds": len(saved) / saved_rate,
        "all_samples_finite": bool(np.isfinite(saved).all()),
    })
manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps(manifest, ensure_ascii=False, indent=2))
