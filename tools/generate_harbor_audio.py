"""Rebuild the Whisper Harbor audio pack, preserving approved voice recordings.

Development record: Shen Hanyang.
Run generate_harbor_voices.ps1 first for voices without an approved recording.
Approved voices are verified and copied unchanged from approved_harbor_voices.json.
"""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import hashlib
import io
import json
from pathlib import Path
import uuid
import wave

import numpy as np

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/_Project/Resources/Audio/Harbor"
EVIDENCE = ROOT / "docs/evidence/current/harbor-audio-2026-10-18"
APPROVED_VOICES = ROOT / "tools/approved_harbor_voices.json"
RATE = 48000
SEED = 412220261018
RNG = np.random.default_rng(SEED)
TAU = 2 * np.pi


def db(value: float) -> float:
    return float(20 * np.log10(max(float(value), 1e-12)))


def rms(x: np.ndarray) -> float:
    return float(np.sqrt(np.mean(np.square(x, dtype=np.float64))))


def filtered_noise(n: int, lo: float, hi: float, slope: float = 0.0) -> np.ndarray:
    """Periodic, smooth band-shaped noise; never a hard frequency cut."""
    f = np.fft.rfftfreq(n, 1 / RATE)
    spectrum = np.fft.rfft(RNG.normal(size=n))
    highpass = 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-9)) ** 6)
    lowpass = 1 / np.sqrt(1 + (f / hi) ** 8)
    spectrum *= highpass * lowpass * np.maximum(f, lo) ** (-slope / 2)
    spectrum[0] = 0
    x = np.fft.irfft(spectrum, n)
    return x / max(rms(x), 1e-9)


def fade(x: np.ndarray, attack: float = 0.015, release: float = 0.08) -> np.ndarray:
    x = x.copy()
    a, r = min(round(RATE * attack), len(x) // 2), min(round(RATE * release), len(x) // 2)
    if a:
        e = np.sin(np.linspace(0, np.pi / 2, a)) ** 2
        x[:a] *= e[:, None] if x.ndim == 2 else e
    if r:
        e = np.cos(np.linspace(0, np.pi / 2, r)) ** 2
        x[-r:] *= e[:, None] if x.ndim == 2 else e
    return x


def finish(x: np.ndarray, peak_db: float, cyclic: bool = False) -> np.ndarray:
    x = x.astype(np.float64)
    x -= np.mean(x, axis=0)
    if not cyclic:
        x = fade(x, 0.004, 0.08)
        # Remove any fade-induced DC with an endpoint-safe correction envelope.
        correction = fade(np.ones(len(x)), 0.004, 0.08)
        dc = x.sum(axis=0) / correction.sum()
        x -= correction[:, None] * dc if x.ndim == 2 else correction * dc
    x *= 10 ** (peak_db / 20) / max(np.max(np.abs(x)), 1e-9)
    return x


def soften_crest(x: np.ndarray, crest_db: float) -> np.ndarray:
    """Gentle soft peak reduction for consistent quiet playback after bus attenuation."""
    level = max(rms(x), 1e-9)
    low, high = 0.15, 100.0
    if db(np.max(np.abs(x)) / level) <= crest_db:
        return x
    for _ in range(30):
        knee = (low + high) / 2
        shaped = np.tanh(x / (knee * level))
        actual = db(np.max(np.abs(shaped)) / rms(shaped))
        if actual > crest_db:
            high = knee
        else:
            low = knee
    return np.tanh(x / (((low + high) / 2) * level))


def stereo_reverb(x: np.ndarray, seconds: float, wet: float, dark: bool = True) -> np.ndarray:
    """Small deterministic reflection field with diffuse, low-passed late energy."""
    size = len(x) + round(seconds * RATE)
    result = np.zeros((size, 2))
    result[:len(x), :] = x[:, None]
    for channel in range(2):
        for i, delay in enumerate((0.043, 0.077, 0.131, 0.211, 0.337, 0.509, 0.733, 1.03)):
            delay += channel * (0.006 + 0.0015 * i)
            if delay >= seconds:
                continue
            start = round(delay * RATE)
            gain = wet * np.exp(-delay * 3.4 / seconds) * (0.8 if i % 2 else 1.0)
            if dark:
                # A small moving average softens individual reflections without latency dependencies.
                length = 5 + i * 4
                reflection = np.convolve(x, np.ones(length) / length, mode='same')
            else:
                reflection = x
            result[start:start + len(x), channel] += reflection * gain
    return result


def sea() -> np.ndarray:
    duration = 28.0
    n = round(duration * RATE)
    t = np.arange(n) / RATE
    swell = (0.50 + 0.18 * np.sin(TAU * 3 * t / duration + 0.6)
             + 0.11 * np.sin(TAU * 5 * t / duration + 2.0)
             + 0.06 * np.cos(TAU * 9 * t / duration))
    broad = filtered_noise(n, 95, 4100, 0.8)
    low = filtered_noise(n, 34, 340, 1.0)
    foam = filtered_noise(n, 550, 6200, 0.25)
    foam_env = (0.55 + 0.45 * np.sin(TAU * 4 * t / duration - 0.6)) ** 2
    center = 0.76 * broad * swell + 0.23 * low + 0.15 * foam * foam_env
    width = filtered_noise(n, 180, 4700, 0.7) * 0.18 * swell
    # All source/envelope frequencies are period-compatible, including the slow stereo drift.
    drift = 0.07 * np.sin(TAU * t / duration)
    result = np.column_stack((center * (1 + drift) + width,
                              center * (1 - drift) - width))
    return finish(soften_crest(result, 12.0), -6.0, cyclic=True)


def creak() -> np.ndarray:
    n = round(3.6 * RATE)
    t = np.arange(n) / RATE
    result = np.zeros(n)
    for start, length, pitch in ((0.16, 1.25, 94), (1.86, 1.12, 123)):
        local = t - start
        active = (local >= 0) & (local < length)
        q = np.clip(local / length, 0, 1)
        e = np.sin(np.pi * q) ** 1.7 * active
        frequency = pitch * (1 + 0.13 * np.sin(TAU * q) + 0.025 * np.sin(TAU * local * 29))
        phase = TAU * np.cumsum(frequency) / RATE
        wood = sum(np.sin(phase * k + 0.2 * k) / (k ** 1.7) for k in (1, 2, 3, 5, 8))
        grains = 0.5 + 0.5 * np.sin(TAU * (37 * local + 5 * local ** 2))
        result += e * (wood * 0.45 + filtered_noise(n, 400, 3200) * 0.12 * grains)
    return finish(stereo_reverb(result, 0.3, 0.09), -9.0)


def bell() -> np.ndarray:
    duration = 6.4
    t = np.arange(round(duration * RATE)) / RATE
    fundamental = 178.0
    modes = ((0.50, 0.20, 2.8), (1, 1.0, 2.5), (1.496, 0.52, 2.3),
             (2.01, 0.39, 1.7), (2.73, 0.17, 1.0), (4.07, 0.065, 0.65))
    x = np.zeros(len(t))
    for ratio, level, decay in modes:
        x += level * np.sin(TAU * fundamental * ratio * t) * np.exp(-t / decay)
        x += level * 0.16 * np.sin(TAU * (fundamental * ratio + 0.53) * t + 0.1) * np.exp(-t / decay)
    x *= 1 - np.exp(-t * 105)
    x += filtered_noise(len(t), 180, 1800) * 0.09 * np.exp(-t * 28) * (1 - np.exp(-t * 300))
    return finish(stereo_reverb(fade(x, 0.015, 0.9), 0.9, 0.22), -6.0)


def mechanism(index: int, release: bool) -> np.ndarray:
    duration = (0.62 if release else 0.34) + index * 0.021
    n = round(duration * RATE)
    t = np.arange(n) / RATE
    x = np.zeros(n)
    fundamental = (173 if release else 430) * (1 + (index - 1) * 0.035)
    onsets = (0.0, 0.031, 0.057, 0.080, 0.103, 0.127) if not release else (0.0, 0.052, 0.111)
    for j, onset in enumerate(onsets):
        u = np.maximum(t - onset, 0)
        gate = t >= onset
        strength = (0.82 ** j) if release else (0.62 + 0.1 * j)
        tonal = (np.sin(TAU * fundamental * u) * np.exp(-u * (21 if release else 75))
                 + 0.45 * np.sin(TAU * fundamental * 2.63 * u) * np.exp(-u * 45)
                 + 0.23 * np.sin(TAU * fundamental * 4.11 * u) * np.exp(-u * 80))
        click = filtered_noise(n, 700, 6800) * np.exp(-u * 175) * 0.42
        x += strength * gate * (1 - np.exp(-u * 2800)) * (tonal + click)
    if release:
        x += np.sin(TAU * (82 * t + 10 * (1 - np.exp(-t * 8)))) * np.exp(-t * 13) * 0.48
        x += filtered_noise(n, 200, 3800) * np.exp(-t * 17) * 0.16
    else:
        x += filtered_noise(n, 420, 5100) * np.sin(np.pi * np.clip(t / 0.2, 0, 1)) ** 2 * 0.16
    return finish(x, -4.0 if release else -5.0)


def read_pcm_wave(path: Path, payload: bytes | None = None) -> tuple[np.ndarray, int, int]:
    """Read PCM16/24 without trimming, resampling, or changing channel layout."""
    with wave.open(io.BytesIO(payload) if payload is not None else str(path), 'rb') as f:
        width = f.getsampwidth()
        if f.getcomptype() != 'NONE' or width not in (2, 3):
            raise ValueError(f"Expected PCM16 or PCM24 WAV: {path}")
        rate, channels, count = f.getframerate(), f.getnchannels(), f.getnframes()
        raw = f.readframes(count)
    if not count or len(raw) != count * channels * width:
        raise ValueError(f"Empty or truncated WAV: {path}")
    if width == 2:
        x = np.frombuffer(raw, dtype='<i2').astype(float) / 32768
    else:
        octets = np.frombuffer(raw, dtype=np.uint8).reshape(-1, 3).astype(np.int32)
        integers = octets[:, 0] | (octets[:, 1] << 8) | (octets[:, 2] << 16)
        integers = (integers ^ 0x800000) - 0x800000
        x = integers.astype(float) / 8388608
    return x.reshape(-1, channels), rate, width


def resample_for_preview(x: np.ndarray, rate: int) -> np.ndarray:
    if rate == RATE:
        return x
    positions = np.arange(round(len(x) * RATE / rate)) * rate / RATE
    return np.column_stack([np.interp(positions, np.arange(len(x)), channel) for channel in x.T])


def read_wave(path: Path) -> np.ndarray:
    x, rate, _ = read_pcm_wave(path)
    x = x.mean(axis=1)
    energetic = np.flatnonzero(np.abs(x) > 0.004)
    if energetic.size:
        x = x[max(0, energetic[0] - int(rate * 0.065)):min(len(x), energetic[-1] + int(rate * 0.14))]
    positions = np.arange(round(len(x) * RATE / rate)) * rate / RATE
    return np.interp(positions, np.arange(len(x)), x)


@dataclass
class ApprovedVoice:
    metadata: dict
    payload: bytes
    preview_samples: np.ndarray


def load_approved_voices(manifest: Path | None = None) -> dict[str, ApprovedVoice]:
    """Fail before any audio writes if approval data or any approved source is invalid."""
    manifest = APPROVED_VOICES if manifest is None else manifest
    data = json.loads(manifest.read_text(encoding='utf-8-sig'))
    if data.get('version') != 1 or not isinstance(data.get('voices'), dict):
        raise ValueError(f"Unsupported approved voice manifest: {manifest}")
    approved = {}
    for name, record in data['voices'].items():
        if name not in ('whisper_sun', 'whisper_night', 'whisper_maw'):
            raise ValueError(f"Unknown approved voice: {name}")
        if not isinstance(record, dict):
            raise ValueError(f"Invalid approval record for {name}")
        for field in ('source_file', 'sha256', 'transcript', 'source_voice'):
            if not isinstance(record.get(field), str) or not record[field]:
                raise ValueError(f"Missing {field} for approved voice {name}")
        path = ROOT / record['source_file']
        payload = path.read_bytes()
        if hashlib.sha256(payload).hexdigest() != record['sha256'].lower():
            raise ValueError(f"Approved voice SHA256 mismatch: {path}")
        x, rate, _ = read_pcm_wave(path, payload)
        metrics(path, payload=payload)
        approved[name] = ApprovedVoice(record, payload, resample_for_preview(x, rate))
    return approved


def copy_approved_voice(path: Path, approved: ApprovedVoice) -> None:
    """Write the already verified bytes; leave Unity's adjacent .meta untouched."""
    path.parent.mkdir(parents=True, exist_ok=True)
    pending = path.with_suffix('.tmp')
    pending.write_bytes(approved.payload)
    pending.replace(path)


def soften_to_whisper(x: np.ndarray) -> np.ndarray:
    """Excite the source's smoothed vocal envelope with noise, retaining a clear dry layer."""
    frame, hop = 2048, 512
    padded = np.pad(x, (frame, frame))
    result, norm = np.zeros(len(padded)), np.zeros(len(padded))
    window = np.hanning(frame)
    f = np.fft.rfftfreq(frame, 1 / RATE)
    band = 1 / np.sqrt(1 + (220 / np.maximum(f, 1e-9)) ** 6)
    band *= 1 / np.sqrt(1 + (f / 5100) ** 8)
    smooth = np.ones(11) / 11
    for start in range(0, len(padded) - frame, hop):
        chunk = padded[start:start + frame] * window
        spec = np.fft.rfft(chunk)
        envelope = np.sqrt(np.convolve(np.abs(spec) ** 2, smooth, mode='same'))
        excitation = np.exp(1j * RNG.uniform(-np.pi, np.pi, len(spec)))
        whisper = np.fft.irfft(envelope * excitation * band, frame)
        result[start:start + frame] += whisper * window
        norm[start:start + frame] += window ** 2
    result = (result / np.maximum(norm, 1e-6))[frame:frame + len(x)]
    result *= rms(x) / max(rms(result), 1e-9)
    return result


def voice(name: str) -> np.ndarray:
    x = read_wave(EVIDENCE / 'source-voices' / f'whisper_{name}.wav')
    # Modest time/pitch shifts retain recognizable Mandarin consonants and phrasing.
    speed = {'sun': 0.98, 'night': 0.96, 'maw': 0.94}[name]
    x = np.interp(np.arange(round(len(x) / speed)) * speed, np.arange(len(x)), x)
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    highpass = 1 / np.sqrt(1 + (115 / np.maximum(f, 1e-9)) ** 6)
    lowpass = 1 / np.sqrt(1 + (f / 6100) ** 8)
    x = np.fft.irfft(np.fft.rfft(x) * highpass * lowpass, len(x))
    whisper = soften_to_whisper(x)
    dry = 0.72 if name == 'sun' else 0.66
    x = dry * x + (1 - dry) * whisper
    x = fade(x, 0.025, 0.1)
    performance = stereo_reverb(x, 0.48 if name != 'night' else 0.62, 0.075)
    return finish(soften_crest(performance, 13.5), -3.5)


def write_wave(path: Path, x: np.ndarray) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    quantized = np.round(np.clip(x, -1, 1) * 32767).astype('<i2')
    pending = path.with_suffix('.tmp')
    with wave.open(str(pending), 'wb') as f:
        f.setnchannels(1 if x.ndim == 1 else x.shape[1])
        f.setsampwidth(2)
        f.setframerate(RATE)
        f.writeframes(quantized.tobytes())
    pending.replace(path)


def meta(path: Path, kind: str) -> None:
    meta_path = Path(str(path) + '.meta')
    if meta_path.exists():
        return
    guid = uuid.uuid5(uuid.NAMESPACE_URL, 'whisper-harbor-audio/' + path.relative_to(ROOT).as_posix()).hex
    head = f'fileFormatVersion: 2\nguid: {guid}\n'
    if kind == 'folder':
        body = 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'
    elif kind in ('stream', 'clip'):
        body = f'''AudioImporter:
  externalObjects: {{}}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: {2 if kind == 'stream' else 0}
    sampleRateSetting: 0
    sampleRateOverride: 48000
    compressionFormat: {1 if kind == 'stream' else 0}
    quality: 0.85
    conversionMode: 0
    preloadAudioData: {0 if kind == 'stream' else 1}
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 0
  loadInBackground: {1 if kind == 'stream' else 0}
  ambisonic: 0
  3D: 1
'''
    else:
        body = 'TextScriptImporter:\n  externalObjects: {}\n'
    meta_path.write_text(head + body + '  userData: \n  assetBundleName: \n  assetBundleVariant: \n', encoding='utf-8')


def metrics(path: Path, loop: bool = False, payload: bytes | None = None) -> dict:
    payload = path.read_bytes() if payload is None else payload
    x, rate, width = read_pcm_wave(path, payload)
    count, channels = x.shape
    result = {
        'duration_seconds': round(count / rate, 4), 'sample_rate': rate,
        'channels': channels, 'encoding': f'PCM signed {width * 8}-bit',
        'peak_dbfs': round(db(np.max(np.abs(x))), 3),
        'rms_dbfs': round(db(rms(x)), 3),
        'max_abs_dc': float(np.max(np.abs(x.mean(axis=0)))),
        'clipped_samples': int(np.count_nonzero(np.abs(x) >= 0.999)),
        'sha256': hashlib.sha256(payload).hexdigest(),
    }
    if loop:
        seam = float(np.max(np.abs(x[0] - x[-1])))
        steps = np.abs(np.diff(x, axis=0))
        p99 = float(np.quantile(steps, 0.99))
        result['loop'] = {
            'method': 'Periodic FFT sources multiplied by period-compatible swell envelopes; no silence at seam',
            'boundary_step_dbfs': round(db(seam), 3),
            'ordinary_step_p99_dbfs': round(db(p99), 3),
            'boundary_below_p99': seam < p99,
            'start_100ms_rms_dbfs': round(db(rms(x[:round(rate * 0.1)])), 3),
            'end_100ms_rms_dbfs': round(db(rms(x[-round(rate * 0.1):])), 3),
        }
        assert seam < p99, 'Loop boundary discontinuity exceeds normal waveform step'
    assert result['peak_dbfs'] <= -3.0
    assert result['max_abs_dc'] < 0.0002
    assert result['clipped_samples'] == 0
    return result


def preview(assets: dict[str, np.ndarray]) -> None:
    n = RATE * 35
    ocean = assets['sea_loop']
    ambience_gain = 10 ** (-10 / 20) * 0.7
    voice_gain = 10 ** (-3 / 20) * 0.8
    mix = np.tile(ocean, (2, 1))[:n] * ambience_gain
    cues = [(3.0, 'distant_bell', 10 ** (-10 / 20) * 0.7),
            (8.4, 'harbor_creak', 10 ** (-9 / 20) * 0.7),
            (12.5, 'hook_pull_01', 10 ** (-10 / 20) * 0.8),
            (13.25, 'hook_pull_02', 10 ** (-8 / 20) * 0.8),
            (14.0, 'hook_pull_03', 10 ** (-5 / 20) * 0.8),
            (15.2, 'hook_release_01', 10 ** (-10 / 20) * 0.8),
            (16.1, 'hook_release_02', 10 ** (-8 / 20) * 0.8),
            (17.0, 'hook_release_03', 10 ** (-5 / 20) * 0.8),
            (19.0, 'whisper_sun', voice_gain), (24.0, 'whisper_night', voice_gain),
            (28.5, 'whisper_maw', voice_gain)]
    for time, name, gain in cues:
        x = assets[name]
        if x.ndim == 1:
            x = np.column_stack((x, x))
        start = round(time * RATE)
        length = min(len(x), n - start)
        if name.startswith('whisper'):
            # Illustrate 7 dB of ambience ducking, with slow release to avoid pumping.
            duck = fade(np.ones(length), 0.12, 0.5)
            mix[start:start + length] *= (1 - duck[:, None] * (1 - 10 ** (-7 / 20)))
        mix[start:start + length] += x[:length] * gain
    mix = fade(mix, 0.4, 1.5)
    write_wave(EVIDENCE / 'listening-preview.wav', mix)
    preview_info = {'duration_seconds': 35, 'note': 'Demonstration mix; runtime mixing varies with game state.',
                    'cues': [{'time_seconds': t, 'clip': name} for t, name, _ in cues],
                    'qa': metrics(EVIDENCE / 'listening-preview.wav')}
    (EVIDENCE / 'preview-cues.json').write_text(json.dumps(preview_info, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def main() -> None:
    approved = load_approved_voices()
    OUT.mkdir(parents=True, exist_ok=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    assets = {'sea_loop': sea(), 'harbor_creak': creak(), 'distant_bell': bell()}
    for release in (False, True):
        for i in range(3):
            name = f"hook_{'release' if release else 'pull'}_{i + 1:02}"
            assets[name] = mechanism(i, release)
    for name in ('sun', 'night', 'maw'):
        key = 'whisper_' + name
        assets[key] = approved[key].preview_samples if key in approved else voice(name)
    for directory in (OUT.parent, OUT):
        meta(directory, 'folder')
    transcripts = {
        'whisper_sun': ('余火未熄，向光而行。', 'Microsoft Huihui'),
        'whisper_night': ('别出声，它在听。', 'Microsoft Yaoyao'),
        'whisper_maw': ('献出理智，换取力量。', 'Microsoft Kangkang'),
    }
    report = {
        'pack': 'Whisper Harbor original audio / 雾港声音身份', 'version': 1,
        'date': '2026-10-18', 'development_record': 'Shen Hanyang',
        'deterministic_seed': SEED,
        'generator': 'tools/generate_harbor_audio.py; tools/generate_harbor_voices.ps1; tools/approved_harbor_voices.json',
        'provenance': {
            'environment_and_mechanics': 'Self-authored procedural synthesis using NumPy; no sampled recordings.',
            'voices': 'Unapproved voices use Microsoft Windows System.Speech Chinese TTS with breathy processing. Approved voices are copied unchanged from their documented source: ' + ', '.join(v.metadata['source_voice'] for v in approved.values()),
            'license_note': 'Procedural synthesis and processed Microsoft TTS are not represented as CC0; Microsoft voice software is not redistributed. Approved voice provenance and licensing are recorded in approved_source metadata and its referenced evidence.',
            'rebuild_note': 'Signal synthesis is seeded. Unapproved TTS depends on installed Microsoft voice/version. Approved WAVs are SHA256-verified before any audio writes and copied byte-for-byte; preview resampling does not change these assets.',
        },
        'clips': {},
    }
    for name, x in assets.items():
        path = OUT / (name + '.wav')
        if name in approved:
            copy_approved_voice(path, approved[name])
        else:
            write_wave(path, x)
        meta(path, 'stream' if name == 'sea_loop' else 'clip')
        row = metrics(path, name == 'sea_loop')
        row['category'] = 'voice' if name.startswith('whisper') else ('sfx' if name.startswith('hook') else 'ambience')
        if name in transcripts:
            row['transcript'], row['source_voice'] = transcripts[name]
        if name in approved:
            row['transcript'] = approved[name].metadata['transcript']
            row['source_voice'] = approved[name].metadata['source_voice']
            row['approved_source'] = approved[name].metadata
        report['clips'][path.name] = row
    manifest = OUT / 'manifest.json'
    manifest.write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    meta(manifest, 'text')
    (EVIDENCE / 'signal-qa.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    preview(assets)
    print(json.dumps({name: {'seconds': r['duration_seconds'], 'peak_dbfs': r['peak_dbfs'], 'rms_dbfs': r['rms_dbfs']} for name, r in report['clips'].items()}, ensure_ascii=False, indent=2))
    print('Signal QA passed: generated audio PCM16 / 48 kHz; approved voices retain their original PCM format. Peak <= -3 dBFS, no clipped samples, DC < 0.0002, periodic loop boundary within normal steps.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.parse_args()
    main()
