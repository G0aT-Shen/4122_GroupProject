"""Waveform validation and unprompted local ASR screening, not human listening."""
import argparse
import hashlib
import json
import math
import os
from pathlib import Path
import re
import subprocess

os.environ['HF_HUB_OFFLINE'] = '1'
os.environ['HF_HUB_DISABLE_TELEMETRY'] = '1'


def distance(a, b):
    row = list(range(len(b) + 1))
    for i, x in enumerate(a, 1):
        nxt = [i]
        for j, y in enumerate(b, 1):
            nxt.append(min(row[j] + 1, nxt[-1] + 1, row[j-1] + (x != y)))
        row = nxt
    return row[-1]


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--directory', type=Path, default=Path(__file__).resolve().parents[1] / 'qwen-v1')
    p.add_argument('--waveforms', action='store_true')
    args = p.parse_args()
    root = args.directory.parent
    waveform_report = root / 'waveform-verification.json'
    if args.waveforms:
        import numpy as np
        import soundfile as sf
        from scipy.signal import resample_poly
        report = []
        for path in sorted(args.directory.glob('*-listen.wav')):
            metadata = json.loads(path.with_suffix('.json').read_text(encoding='utf-8'))
            data, rate = sf.read(path, dtype='float32')
            info = sf.info(path)
            sha = hashlib.sha256(path.read_bytes()).hexdigest()
            peak = float(np.abs(data).max())
            true_peak = float(np.abs(resample_poly(data, 4, 1)).max())
            valid = bool(rate == 24000 and info.channels == 1 and info.subtype == 'PCM_24' and
                         np.isfinite(data).all() and 5 <= len(data)/rate <= 38 and
                         .001 < peak < .72 and true_peak < .85 and sha == metadata['listening_sha256'])
            if not valid:
                raise ValueError(f'{path.name}: waveform validation failed')
            report.append({
                'id': metadata['id'], 'duration_seconds': round(len(data)/rate, 4),
                'sample_rate': rate, 'channels': info.channels, 'format': info.subtype,
                'sample_peak_dbfs': round(20*math.log10(peak), 3),
                'estimated_true_peak_dbfs_4x': round(20*math.log10(true_peak), 3),
                'active_rms_dbfs': metadata['listening_active_rms_dbfs'],
                'sha256': sha, 'waveform_pass': valid,
            })
        assert len(report) == 6, f'Expected 6 auditions, found {len(report)}'
        waveform_report.write_text(json.dumps(report, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
        return
    # Keep waveform libraries and speech recognition in their existing isolated environments.
    subprocess.run(['E:/4122Game/tmp/qwen-voice-trial/.venv/Scripts/python.exe',
                    str(Path(__file__).resolve()), '--directory', str(args.directory.resolve()), '--waveforms'], check=True)
    waveform_results = {x['id']: x for x in json.loads(waveform_report.read_text(encoding='utf-8'))}
    from pypinyin import lazy_pinyin, load_phrases_dict
    from opencc import OpenCC
    import sherpa_onnx
    from faster_whisper.audio import decode_audio
    asr = root / 'asr'
    asr.mkdir(exist_ok=True)
    cc = OpenCC('t2s')
    # Here 系 means tying the boat/rope: ji4, not the dictionary's default xi4.
    load_phrases_dict({'绳还系着': [['sheng2'], ['hai2'], ['ji4'], ['zhe5']]})
    def norm(text):
        return ''.join(re.findall(r'[\u4e00-\u9fffA-Za-z0-9]', cc.convert(text))).lower()
    base = 'E:/4122Game/tmp/qwen-voice-trial/asr-models/sensevoice-int8/'
    model = None
    whisper = None
    report = []
    for path in sorted(args.directory.glob('*-listen.wav')):
        metadata = json.loads(path.with_suffix('.json').read_text(encoding='utf-8'))
        sha = hashlib.sha256(path.read_bytes()).hexdigest()
        waveform = waveform_results[metadata['id']]
        assert sha == waveform['sha256']
        record_path = asr / (metadata['id'] + '.json')
        cached = json.loads(record_path.read_text(encoding='utf-8')) if record_path.exists() else {}
        if cached.get('sha256') == sha:
            actual = cached['recognized']
        else:
            if model is None:
                model = sherpa_onnx.OfflineRecognizer.from_sense_voice(
                    model=base+'model.int8.onnx', tokens=base+'tokens.txt',
                    num_threads=3, language='zh', use_itn=False, provider='cpu')
            stream = model.create_stream()
            stream.accept_waveform(16000, decode_audio(str(path), sampling_rate=16000))
            model.decode_stream(stream)
            actual = stream.result.text
        a = lazy_pinyin(norm(metadata['text']))
        b = lazy_pinyin(norm(actual))
        errors = distance(a, b)
        entry = {
            'id': metadata['id'], 'expected': metadata['text'], 'recognized': actual,
            'sha256': sha, 'pinyin_edit_distance': errors,
            'model': 'sherpa-onnx-sense-voice-int8', 'device': 'cpu',
            'text_prompt': None, 'human_listening': False,
            'pronunciation_policy': 'Contextual 系 in 绳还系着 = ji4 (to tie). Toneless pinyin comparison is only a screening aid.',
        }
        if cached.get('sha256') == sha and cached.get('independent_recheck'):
            entry['independent_recheck'] = cached['independent_recheck']
            entry['independent_recheck']['pinyin_edit_distance'] = distance(a, lazy_pinyin(norm(entry['independent_recheck']['recognized'])))
        elif errors:
            if whisper is None:
                from faster_whisper import WhisperModel
                whisper = WhisperModel('medium', device='cpu', compute_type='int8', cpu_threads=3,
                    num_workers=1, download_root='E:/4122Game/tmp/qwen-voice-trial/asr-models', local_files_only=True)
            segments, _ = whisper.transcribe(str(path), language='zh', beam_size=5, temperature=0,
                condition_on_previous_text=False, vad_filter=False)
            actual2 = ''.join(s.text for s in segments)
            errors2 = distance(a, lazy_pinyin(norm(actual2)))
            entry['independent_recheck'] = {'model': 'Systran/faster-whisper-medium', 'recognized': actual2,
                                           'pinyin_edit_distance': errors2, 'text_prompt': None}
        entry['status'] = 'screen_pass' if errors == 0 or entry.get('independent_recheck', {}).get('pinyin_edit_distance') == 0 else 'review'
        record_path.write_text(json.dumps(entry, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
        result = {
            **waveform, 'asr_status': entry['status'],
        }
        report.append(result)
        print(json.dumps({**result, 'recognized': actual, 'independent_recheck': entry.get('independent_recheck')}, ensure_ascii=False), flush=True)
    assert len(report) == 6, f'Expected 6 auditions, found {len(report)}'
    (root / 'technical-verification.json').write_text(json.dumps({
        'samples': report, 'waveform_pass': all(x['waveform_pass'] for x in report),
        'asr_screen_pass': all(x['asr_status'] == 'screen_pass' for x in report),
        'human_listening': False, 'unity_integration': False,
        'limits': 'Waveforms and automatic recognition do not establish voice suitability, acting quality or final pronunciation.',
    }, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


if __name__ == '__main__':
    main()
