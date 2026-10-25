"""Offline casting samples; retain raw audio, source checks and generation recipe."""
from __future__ import annotations
import argparse
import hashlib
import importlib.metadata
import json
import math
import os
from pathlib import Path
import time

os.environ['HF_HUB_OFFLINE'] = '1'
os.environ['TRANSFORMERS_OFFLINE'] = '1'
os.environ['HF_HUB_DISABLE_TELEMETRY'] = '1'


def dump(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--spec', type=Path, default=Path(__file__).with_name('voice-design.json'))
    p.add_argument('--output', type=Path, default=Path(__file__).resolve().parents[1] / 'qwen-v1')
    p.add_argument('--character', action='append', choices=['bishop', 'doctor', 'ferryman'])
    p.add_argument('--take', action='append', choices=['a', 'b'])
    args = p.parse_args()
    spec = json.loads(args.spec.read_text(encoding='utf-8-sig'))
    project = Path(__file__).resolve().parents[5]
    jobs = []
    for key in args.character or spec['characters']:
        character = spec['characters'][key]
        source = project / character['source_file']
        source_text = source.read_text(encoding='utf-8-sig')
        if 'source_lines' in character:
            lines = {line['id']: line for line in json.loads(source_text)['lines']}
            actual = ''.join(lines[ident]['text'] for ident in character['source_lines'])
            assert actual == character['text'], (key, actual)
            assert all(lines[ident]['speaker'] == '潮蚀主教' for ident in character['source_lines'])
        else:
            assert ''.join(character['source_fragments']) == character['text']
            assert all(fragment in source_text for fragment in character['source_fragments'])
        for take in args.take or character['takes']:
            ident = key + '-' + take
            if any(args.output.glob(ident + '-*')):
                raise FileExistsError(f'{ident} exists; choose a fresh output directory.')
            jobs.append((ident, character, character['takes'][take], sha(source)))
    args.output.mkdir(parents=True, exist_ok=True)

    import numpy as np
    import soundfile as sf
    import torch
    from qwen_tts import Qwen3TTSModel
    from transformers import set_seed
    if not torch.cuda.is_available():
        raise RuntimeError('CUDA unavailable; do not substitute another voice engine.')
    torch.set_num_threads(4)
    torch.cuda.reset_peak_memory_stats()
    started = time.monotonic()
    print(json.dumps({'event': 'loading', 'jobs': len(jobs)}), flush=True)
    model = Qwen3TTSModel.from_pretrained(
        spec['model_directory'], device_map='cuda:0', dtype=torch.bfloat16,
        attn_implementation='sdpa', low_cpu_mem_usage=True,
    )
    common = {
        'model': spec['model'], 'model_directory': spec['model_directory'],
        'language': spec['language'], 'generation': spec['generation'],
        'spec_sha256': sha(args.spec), 'generator_sha256': sha(Path(__file__)),
        'device': torch.cuda.get_device_name(0), 'dtype': 'bfloat16', 'attention': 'sdpa',
        'model_load_seconds': round(time.monotonic() - started, 3),
        'package_versions': {n: importlib.metadata.version(n) for n in ('qwen-tts', 'torch', 'transformers', 'soundfile', 'numpy')},
        'review_status': 'Audition only; human listening approval pending.', 'offline': True,
    }
    print(json.dumps({'event': 'loaded', 'seconds': common['model_load_seconds']}), flush=True)
    for ident, character, take, source_sha in jobs:
        set_seed(take['seed'])
        started = time.monotonic()
        instruct = take['instruct'] + spec['recording_instruction']
        print(json.dumps({'event': 'generating', 'id': ident}), flush=True)
        with torch.inference_mode():
            waves, rate = model.generate_voice_design(
                text=character['text'], language=spec['language'],
                instruct=instruct, **spec['generation'],
            )
        wave = np.asarray(waves[0], dtype=np.float32).reshape(-1)
        duration = len(wave) / rate
        if not len(wave) or not np.isfinite(wave).all():
            raise ValueError(f'{ident}: invalid waveform')
        raw_path = args.output / f'{ident}-raw.wav'
        sf.write(raw_path, wave, rate, subtype='FLOAT')
        peak = float(np.abs(wave).max())
        if peak < .001 or not 5 <= duration <= 38:
            raise ValueError(f'{ident}: suspicious duration/peak {duration}/{peak}; raw retained')
        frame = int(rate * .02)
        padded = np.pad(wave, (0, (-len(wave)) % frame))
        rms = np.sqrt(np.mean(padded.astype(np.float64).reshape(-1, frame) ** 2, axis=1))
        active = np.flatnonzero(rms > max(.001, float(rms.max()) * .025))
        if not len(active):
            raise ValueError(f'{ident}: no active speech')
        start = max(0, int(active[0] * frame - rate * .12))
        stop = min(len(wave), int((active[-1] + 1) * frame + rate * .18))
        listen = wave[start:stop].copy()
        active_rms = float(np.sqrt(np.mean(rms[active] ** 2)))
        gain = min(10 ** (-22 / 20) / active_rms, 10 ** (-3 / 20) / float(np.abs(listen).max()))
        listen *= gain
        listen = np.pad(listen, (int(.15 * rate), int(.25 * rate)))
        path = args.output / f'{ident}-listen.wav'
        sf.write(path, listen, rate, subtype='PCM_24')
        metadata = {
            **common, **take, 'id': ident, 'character': character['name'],
            'text': character['text'], 'instruct': instruct,
            'source_file': character['source_file'], 'source_sha256': source_sha,
            'source_lines': character.get('source_lines'), 'source_fragments': character.get('source_fragments'),
            'sample_rate': rate, 'raw_duration_seconds': round(duration, 4),
            'listening_duration_seconds': round(len(listen) / rate, 4),
            'generation_seconds': round(time.monotonic() - started, 3),
            'raw_peak_dbfs': round(20 * math.log10(peak), 3),
            'listening_gain_db': round(20 * math.log10(gain), 3),
            'listening_active_rms_dbfs': round(20 * math.log10(active_rms * gain), 3),
            'trim_source_seconds': [round(start / rate, 4), round(stop / rate, 4)],
            'processing': 'Constant gain and silence margins only; no EQ, pitch, speed, reverb or layering.',
            'raw_sha256': sha(raw_path), 'listening_sha256': sha(path),
            'peak_cuda_allocated_mib': round(torch.cuda.max_memory_allocated() / 2**20, 1),
        }
        dump(path.with_suffix('.json'), metadata)
        print(json.dumps({'event': 'saved', 'id': ident, 'duration': metadata['listening_duration_seconds'], 'generation_seconds': metadata['generation_seconds']}, ensure_ascii=False), flush=True)


if __name__ == '__main__':
    main()
