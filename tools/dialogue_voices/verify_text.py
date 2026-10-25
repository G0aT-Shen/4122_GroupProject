"""Offline ASR screening; save hypotheses rather than claiming human listening."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import re
import time

os.environ['HF_HUB_OFFLINE']='1'
os.environ['HF_HUB_DISABLE_TELEMETRY']='1'
from prepare import EVIDENCE,PROJECT

def distance(a,b):
    row=list(range(len(b)+1))
    for i,x in enumerate(a,1):
        nxt=[i]
        for j,y in enumerate(b,1):nxt.append(min(row[j]+1,nxt[-1]+1,row[j-1]+(x!=y)))
        row=nxt
    return row[-1]

def norm(text):
    from opencc import OpenCC
    converted=OpenCC('t2s').convert(text).replace('著','着')
    # Sentence-final interrogative 么 may be voiced ma; 什么 retains its lexical me.
    converted=re.sub(r'(?<!什)么([？?。!！]?)$',r'吗\1',converted)
    return ''.join(re.findall(r'[\u4e00-\u9fffA-Za-z0-9]',converted)).lower()

def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--watch',action='store_true');p.add_argument('--references',action='store_true')
    args=p.parse_args()
    from faster_whisper import WhisperModel
    from pypinyin import lazy_pinyin
    model=WhisperModel('small',device='cpu',compute_type='int8',cpu_threads=4,num_workers=1,download_root='E:/4122Game/tmp/qwen-voice-trial/asr-models',local_files_only=True)
    plan=json.loads((EVIDENCE/'production-plan.json').read_text(encoding='utf-8'))
    out=EVIDENCE/'asr';out.mkdir(exist_ok=True)
    def transcribe(path,text,ident):
        sha=hashlib.sha256(path.read_bytes()).hexdigest()
        record=out/(ident+'.json')
        cached=json.loads(record.read_text(encoding='utf-8')) if record.exists() else {}
        if cached.get('sha256')==sha and cached.get('quality_policy')==2:return
        if cached.get('sha256')==sha:
            actual=cached['recognized']
        else:
            segments,_=model.transcribe(str(path),language='zh',beam_size=5,temperature=0,condition_on_previous_text=False,vad_filter=False)
            actual=''.join(s.text for s in segments)
        expected_n=norm(text);actual_n=norm(actual)
        a=lazy_pinyin(expected_n);b=lazy_pinyin(actual_n)
        char_errors=distance(expected_n,actual_n);sound_errors=distance(a,b)
        suspect=sound_errors>0 or not actual_n
        result={'id':ident,'expected':text,'recognized':actual,'character_error_rate':round(char_errors/max(1,len(expected_n)),4),'pinyin_error_rate':round(sound_errors/max(1,len(a)),4),'pinyin_edit_distance':sound_errors,'status':'review' if suspect else 'screen_pass','quality_policy':2,'sha256':sha,'model':'Systran/faster-whisper-small','device':'cpu/int8','human_listening':False}
        temp=record.with_suffix('.json.partial');temp.write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');temp.replace(record)
        print(json.dumps({'event':'asr','id':ident,'status':result['status'],'pinyin_error_rate':result['pinyin_error_rate'],'recognized':actual},ensure_ascii=False),flush=True)
    if args.references:
        for i,(speaker,ref) in enumerate(plan['references'].items()):transcribe(PROJECT/ref['audio'],ref['text'],'reference_'+str(i))
        return
    while True:
        for entry in plan['entries']:
            path=EVIDENCE/'prepared'/(entry['id']+'.wav')
            metadata=EVIDENCE/'metadata'/(entry['id']+'.json')
            if path.is_file() and metadata.is_file():transcribe(path,entry['text'],entry['id'])
        if not args.watch or (EVIDENCE/'generation-complete.json').is_file():break
        time.sleep(3)

if __name__=='__main__':main()
