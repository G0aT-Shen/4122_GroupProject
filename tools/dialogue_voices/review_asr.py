"""Re-score Chinese orthographic variants and independently recheck flagged speech."""
import argparse
import hashlib
import json
import os
import time
os.environ['HF_HUB_OFFLINE']='1'
from prepare import EVIDENCE
from verify_text import norm,distance

def main():
    from pypinyin import lazy_pinyin
    p=argparse.ArgumentParser();p.add_argument('--medium',action='store_true');p.add_argument('--sensevoice',action='store_true');p.add_argument('--limit',type=int);args=p.parse_args()
    model=None;sense=None;checked=0
    for path in sorted((EVIDENCE/'asr').glob('*.json')):
        if path.name.startswith('reference'):continue
        record=json.loads(path.read_text(encoding='utf-8'))
        a=lazy_pinyin(norm(record['expected']));b=lazy_pinyin(norm(record['recognized']))
        errors=distance(a,b)
        record['pinyin_edit_distance']=errors;record['pinyin_error_rate']=round(errors/max(1,len(a)),4)
        record['status']='review' if errors else 'screen_pass'
        previous=record.get('independent_recheck')
        if errors and previous and previous['pinyin_edit_distance']==0:record['status']='screen_pass'
        third=record.get('sensevoice_recheck')
        if errors and third and third['pinyin_edit_distance']==0:record['status']='screen_pass'
        if errors and args.medium and previous is None:
            if model is None:
                from faster_whisper import WhisperModel
                model=WhisperModel('medium',device='cpu',compute_type='int8',cpu_threads=3,num_workers=1,download_root='E:/4122Game/tmp/qwen-voice-trial/asr-models',local_files_only=True)
            audio=EVIDENCE/'prepared'/(record['id']+'.wav')
            assert hashlib.sha256(audio.read_bytes()).hexdigest()==record['sha256']
            segments,_=model.transcribe(str(audio),language='zh',beam_size=5,temperature=0,condition_on_previous_text=False,vad_filter=False)
            actual=''.join(s.text for s in segments);err=distance(a,lazy_pinyin(norm(actual)))
            record['independent_recheck']={'model':'Systran/faster-whisper-medium','recognized':actual,'pinyin_edit_distance':err}
            if err==0:record['status']='screen_pass'
            checked+=1
            print(json.dumps({'id':record['id'],'expected':record['expected'],'medium':actual,'errors':err,'status':record['status']},ensure_ascii=False),flush=True)
        if errors and args.sensevoice and record['status']=='review' and third is None:
            if sense is None:
                import sherpa_onnx
                base='E:/4122Game/tmp/qwen-voice-trial/asr-models/sensevoice-int8/'
                sense=sherpa_onnx.OfflineRecognizer.from_sense_voice(model=base+'model.int8.onnx',tokens=base+'tokens.txt',num_threads=3,language='zh',use_itn=False,provider='cpu')
            from faster_whisper.audio import decode_audio
            audio=EVIDENCE/'prepared'/(record['id']+'.wav')
            assert hashlib.sha256(audio.read_bytes()).hexdigest()==record['sha256']
            stream=sense.create_stream();stream.accept_waveform(16000,decode_audio(str(audio),sampling_rate=16000));sense.decode_stream(stream)
            actual=stream.result.text;err=distance(a,lazy_pinyin(norm(actual)))
            record['sensevoice_recheck']={'model':'sherpa-onnx-sense-voice-zh-en-ja-ko-yue-2024-07-17-int8','recognized':actual,'pinyin_edit_distance':err,'text_prompt':None}
            if err==0:record['status']='screen_pass'
            checked+=1
            print(json.dumps({'id':record['id'],'expected':record['expected'],'sensevoice':actual,'errors':err,'status':record['status']},ensure_ascii=False),flush=True)
        temp=path.with_suffix('.json.partial');temp.write_text(json.dumps(record,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');temp.replace(path)
        if args.limit and checked>=args.limit:break

if __name__=='__main__':main()
