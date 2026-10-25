"""Extract selected Charon sounds from the user's installed Hades 1 VO bank.

Uses the installed game's native FMOD decoder, without downloading an extractor,
changing the installation, or publishing these reference recordings to a game.
"""
import argparse
import ctypes as c
import hashlib
import json
from pathlib import Path
import struct
import wave

GAME = Path('D:/steam/steamapps/common/Hades')
BANK = GAME / 'Content/Audio/FMOD/Build/Desktop/VO.fsb'
DLL = GAME / 'x64/fmod.dll'
OUT = Path('E:/4122Game/ReferenceAudio/Hades1_Charon_2026-10-25')


def digest(path):
    h = hashlib.sha256()
    with path.open('rb') as source:
        for block in iter(lambda: source.read(2**20), b''):
            h.update(block)
    return h.hexdigest()


def write(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def bank_index():
    with BANK.open('rb') as stream:
        header = stream.read(60)
        magic, version, count, header_size, name_size, data_size, mode = struct.unpack('<4s6I', header[:28])
        assert magic == b'FSB5' and version == 1
        assert 60 + header_size + name_size + data_size == BANK.stat().st_size
        stream.seek(60 + header_size)
        names = stream.read(name_size)
    selected = []
    for i in range(count):
        offset = struct.unpack_from('<I', names, i * 4)[0]
        assert count * 4 <= offset < len(names)
        name = names[offset:names.index(b'\0', offset)].decode('utf-8')
        if name.lower().startswith('charon_'):
            selected.append({'subsound_index': i, 'name': name})
    assert selected
    return {'source_bank': str(BANK), 'source_bank_sha256': digest(BANK),
            'source_game': 'Hades 1, locally installed Steam app 1145360',
            'bank_total_subsounds': count, 'bank_codec': mode,
            'decoder_path': str(DLL), 'decoder_sha256': digest(DLL),
            'selected': selected}


class Decoder:
    def __init__(self):
        self.dll = c.WinDLL(str(DLL))
        p, i, u, f = c.c_void_p, c.c_int, c.c_uint, c.c_float
        signatures = {
            'System_Create': [c.POINTER(p), u], 'System_GetVersion': [p, c.POINTER(u)],
            'System_SetOutput': [p, i], 'System_Init': [p, i, u, p],
            'System_CreateSound': [p, c.c_char_p, u, p, c.POINTER(p)],
            'System_Release': [p], 'Sound_Release': [p],
            'Sound_GetNumSubSounds': [p, c.POINTER(i)],
            'Sound_GetSubSound': [p, i, c.POINTER(p)],
            'Sound_GetName': [p, c.POINTER(c.c_char), i],
            'Sound_GetLength': [p, c.POINTER(u), u],
            'Sound_GetFormat': [p, c.POINTER(i), c.POINTER(i), c.POINTER(i), c.POINTER(i)],
            'Sound_GetDefaults': [p, c.POINTER(f), c.POINTER(i)],
            'Sound_ReadData': [p, p, u, c.POINTER(u)],
            'Sound_SeekData': [p, u],
        }
        for name, args in signatures.items():
            fn = getattr(self.dll, 'FMOD_' + name)
            fn.argtypes, fn.restype = args, i
        self.system, self.parent = p(), p()
        self.call('System_Create', c.byref(self.system), 0x00020107)
        self.call('System_SetOutput', self.system, 2)  # FMOD_OUTPUTTYPE_NOSOUND
        self.call('System_Init', self.system, 1, 0, None)
        # CREATESTREAM | OPENONLY: decode on explicit ReadData; never play audio.
        self.call('System_CreateSound', self.system, str(BANK).encode('utf-8'), 0x2080, None, c.byref(self.parent))
        version, count = u(), i()
        self.call('System_GetVersion', self.system, c.byref(version))
        self.call('Sound_GetNumSubSounds', self.parent, c.byref(count))
        self.version, self.count = version.value, count.value

    def call(self, name, *args):
        result = getattr(self.dll, 'FMOD_' + name)(*args)
        if result:
            raise RuntimeError(f'FMOD {name} failed: result {result}')

    def sound(self, row):
        sound = c.c_void_p()
        self.call('Sound_GetSubSound', self.parent, row['subsound_index'], c.byref(sound))
        name = c.create_string_buffer(512)
        self.call('Sound_GetName', sound, name, len(name))
        actual_name = name.value.decode('utf-8')
        assert actual_name == row['name'], (actual_name, row['name'])
        length, frames = c.c_uint(), c.c_uint()
        kind, fmt, channels, bits = (c.c_int() for _ in range(4))
        rate, priority = c.c_float(), c.c_int()
        self.call('Sound_GetFormat', sound, c.byref(kind), c.byref(fmt), c.byref(channels), c.byref(bits))
        self.call('Sound_GetDefaults', sound, c.byref(rate), c.byref(priority))
        self.call('Sound_GetLength', sound, c.byref(length), 4)  # PCMBYTES
        self.call('Sound_GetLength', sound, c.byref(frames), 2)  # PCM frames
        info = {**row, 'sample_rate': round(rate.value), 'channels': channels.value,
                'bits': bits.value, 'fmod_format': fmt.value, 'fmod_type': kind.value,
                'pcm_bytes': length.value, 'frames': frames.value,
                'duration_seconds': frames.value / rate.value}
        return sound, info

    def extract(self, row):
        sound, info = self.sound(row)
        path = OUT / 'originals' / (row['name'] + '.wav')
        assert not path.exists(), f'Refusing to overwrite {path}'
        assert info['fmod_format'] in (1, 2, 3, 4, 5), info
        assert info['pcm_bytes'] == info['frames'] * info['channels'] * info['bits'] // 8
        self.call('Sound_SeekData', sound, 0)
        pcm = bytearray()
        buffer = c.create_string_buffer(65536)
        while len(pcm) < info['pcm_bytes']:
            wanted = min(len(buffer), info['pcm_bytes'] - len(pcm))
            read = c.c_uint()
            result = self.dll.FMOD_Sound_ReadData(sound, buffer, wanted, c.byref(read))
            # FMOD_ERR_FILE_EOF can accompany the final decoded bytes.
            if result not in (0, 16) or not read.value:
                raise RuntimeError(f'{row["name"]}: decode result={result}, read={read.value}')
            pcm.extend(buffer.raw[:read.value])
        assert len(pcm) == info['pcm_bytes']
        if info['fmod_format'] == 5:
            import numpy as np
            import soundfile as sf
            samples = np.frombuffer(pcm, dtype='<f4').reshape(-1, info['channels'])
            assert np.isfinite(samples).all()
            sf.write(path, samples, info['sample_rate'], subtype='FLOAT')
            decoded, reread_rate = sf.read(path, dtype='float32', always_2d=True)
            assert reread_rate == info['sample_rate'] and np.array_equal(samples, decoded)
        else:
            with wave.open(str(path), 'wb') as target:
                target.setnchannels(info['channels'])
                target.setsampwidth(info['bits'] // 8)
                target.setframerate(info['sample_rate'])
                target.writeframes(pcm)
        info.update({'file': str(path), 'sha256': digest(path),
                     'processing': 'native FMOD decode to original PCM; no trim, gain, pitch, rate, layers or effects',
                     'origin': 'Hades 1 / Supergiant Games, extracted from local installed bank',
                     'scope': 'local reference and audition; not an original generated asset',
                     'published_to_game': False, 'listened_by_assistant': False})
        write(path.with_suffix('.json'), info)
        return info

    def close(self):
        if self.parent:
            self.call('Sound_Release', self.parent)
        if self.system:
            self.call('System_Release', self.system)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('action', choices=['inventory', 'extract'])
    parser.add_argument('--name', help='Extract one exact cue before the full set.')
    args = parser.parse_args()
    OUT.mkdir(parents=True, exist_ok=True)
    (OUT / 'originals').mkdir(exist_ok=True)
    index = bank_index()
    decoder = Decoder()
    try:
        assert decoder.count == index['bank_total_subsounds']
        entries = [decoder.sound(row)[1] for row in index['selected']]
        index.update({'fmod_version': hex(decoder.version), 'selected': entries})
        write(OUT / 'inventory.json', index)
        print(json.dumps({'count': len(entries), 'shortest': min(x['duration_seconds'] for x in entries),
                          'longest': max(x['duration_seconds'] for x in entries),
                          'longest_cues': sorted(entries, key=lambda x: x['duration_seconds'], reverse=True)[:12]}, ensure_ascii=False), flush=True)
        if args.action == 'extract':
            extracted = []
            for row in entries:
                if args.name and row['name'] != args.name:
                    continue
                metadata = OUT / 'originals' / (row['name'] + '.json')
                if metadata.exists():
                    info = json.loads(metadata.read_text(encoding='utf-8'))
                    assert digest(Path(info['file'])) == info['sha256']
                else:
                    info = decoder.extract(row)
                extracted.append(info)
            assert extracted, args.name
            write(OUT / ('extraction-' + args.name + '.json' if args.name else 'extraction.json'), extracted)
            print(f'Extracted {len(extracted)} original Charon WAVs into {OUT}', flush=True)
    finally:
        decoder.close()


if __name__ == '__main__':
    main()
