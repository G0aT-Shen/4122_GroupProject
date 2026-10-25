"""Unprompted local ASR screen for bishop/NPC lines; retain hypotheses and independent rechecks."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
os.environ['HF_HUB_OFFLINE'] = '1'
os.environ['HF_HUB_DISABLE_TELEMETRY'] = '1'
from boss_npc import EVIDENCE


def distance(a,b):
    row = list(range(len(b)+1))
    for i,x in enumerate(a,1):
        nxt = [i]
        for j,y in enumerate(b,1): nxt.append(min(row[j]+1,nxt[-1]+1,row[j-1]+(x!=y)))
        row = nxt
    return row[-1]


def main():
    from opencc import OpenCC
    from pypinyin import lazy_pinyin, load_phrases_dict
    import sherpa_onnx
    from faster_whisper.audio import decode_audio
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('--ids', nargs='+')
    p.add_argument('--medium', action='store_true')
    args = p.parse_args()
    cc = OpenCC('t2s')
    load_phrases_dict({'绳还系着': [['sheng2'],['hai2'],['ji4'],['zhe5']]})
    def normalized(text): return ''.join(re.findall(r'[\u4e00-\u9fffA-Za-z0-9]',cc.convert(text))).lower()
    def phonemes(text): return lazy_pinyin(normalized(text))
    plan = json.loads((EVIDENCE/'production-plan.json').read_text(encoding='utf-8'))
    out = EVIDENCE/'asr'; out.mkdir(exist_ok=True)
    sense = None; medium = None; count = 0; missing = []; flags = []
    for entry in plan['entries']:
        if args.ids and entry['id'] not in args.ids: continue
        path = EVIDENCE/'prepared'/(entry['id']+'.wav')
        meta_path = EVIDENCE/'metadata'/(entry['id']+'.json')
        if not path.is_file() or not meta_path.is_file():
            missing.append(entry['id']); continue
        sha = hashlib.sha256(path.read_bytes()).hexdigest()
        meta = json.loads(meta_path.read_text(encoding='utf-8'))
        assert sha == meta['output_sha256'] and meta['text'] == entry['text']
        record_path = out/(entry['id']+'.json')
        cached = json.loads(record_path.read_text(encoding='utf-8')) if record_path.exists() else {}
        if cached.get('sha256') == sha and cached.get('policy') == 1:
            record = cached
        else:
            if sense is None:
                base = 'E:/4122Game/tmp/qwen-voice-trial/asr-models/sensevoice-int8/'
                sense = sherpa_onnx.OfflineRecognizer.from_sense_voice(model=base+'model.int8.onnx',tokens=base+'tokens.txt',
                    num_threads=3,language='zh',use_itn=False,provider='cpu')
            stream = sense.create_stream(); stream.accept_waveform(16000,decode_audio(str(path),sampling_rate=16000)); sense.decode_stream(stream)
            actual = stream.result.text
            errors = distance(phonemes(entry['text']),phonemes(actual))
            record = {'id':entry['id'],'expected':entry['text'],'recognized':actual,'sha256':sha,
                      'model':'sherpa-onnx-sense-voice-int8','device':'cpu','text_prompt':None,'human_listening':False,
                      'pinyin_edit_distance':errors,'status':'screen_pass' if errors==0 else 'review','policy':1,
                      'pronunciation_policy':'Toneless pinyin screen; contextual 系 in 绳还系着 = ji4. ASR does not establish tone accuracy.'}
        if args.medium and record['status'] == 'review' and 'independent_recheck' not in record:
            if medium is None:
                from faster_whisper import WhisperModel
                medium = WhisperModel('medium',device='cpu',compute_type='int8',cpu_threads=3,num_workers=1,
                    download_root='E:/4122Game/tmp/qwen-voice-trial/asr-models',local_files_only=True)
            segments,_ = medium.transcribe(str(path),language='zh',beam_size=5,temperature=0,condition_on_previous_text=False,vad_filter=False)
            actual = ''.join(s.text for s in segments)
            errors = distance(phonemes(entry['text']),phonemes(actual))
            record['independent_recheck'] = {'model':'Systran/faster-whisper-medium','recognized':actual,'pinyin_edit_distance':errors,'text_prompt':None}
            if errors == 0: record['status'] = 'screen_pass'
        temp = record_path.with_suffix('.json.partial'); temp.write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8'); temp.replace(record_path)
        if record['status'] != 'screen_pass': flags.append(entry['id'])
        count += 1
        print(json.dumps({'id':entry['id'],'status':record['status'],'expected':entry['text'],'recognized':record['recognized'],
                          'independent_recheck':record.get('independent_recheck')},ensure_ascii=False),flush=True)
    print(json.dumps({'screened':count,'missing':len(missing),'review':flags},ensure_ascii=False),flush=True)


if __name__ == '__main__': main()
