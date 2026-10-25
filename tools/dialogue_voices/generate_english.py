"""Resume local English dialogue from approved voice references; retain raw takes and hashes."""
import argparse
import gc
import hashlib
import importlib.metadata
import json
import math
import os
from pathlib import Path
import shutil
import time

os.environ['HF_HUB_OFFLINE']='1'
os.environ['TRANSFORMERS_OFFLINE']='1'
os.environ['HF_HUB_DISABLE_TELEMETRY']='1'
from prepare import PROJECT
EVIDENCE = PROJECT / "docs/evidence/current/english-voices-2026-10-25"

def dump(path,data):
    tmp=path.with_suffix(path.suffix+'.partial')
    tmp.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');tmp.replace(path)

def main():
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--batch',type=int,default=2)
    p.add_argument('--pilot',action='store_true')
    p.add_argument('--ids',nargs='+')
    p.add_argument('--attempt',type=int,default=0)
    p.add_argument('--exclude-speaker', action='append', default=[])
    args=p.parse_args()
    plan=json.loads((EVIDENCE/'production-plan.json').read_text(encoding='utf-8'))
    overrides_path=Path(__file__).with_name('english-synthesis-overrides.json')
    overrides=json.loads(overrides_path.read_text(encoding='utf-8')) if overrides_path.exists() else {}
    entries=[e for e in plan['entries'] if 'existing_resource' not in e and e.get('mode') == 'speech']
    entries=[e for e in entries if e['speaker'] not in args.exclude_speaker and e['speaker'] not in plan.get('held_speakers', [])]
    if args.ids:entries=[e for e in entries if e['id'] in args.ids]
    if args.pilot:
        selected=[]
        for speaker in plan['scope']:
            own=[e for e in entries if e['speaker']==speaker]
            if not own:continue
            if len(own)==1:
                selected.extend(own);continue
            selected.extend([own[1],max(own,key=lambda e:len(e['text']))])
        entries=selected
    rawdir=EVIDENCE/'raw'; outdir=EVIDENCE/'prepared'; meta=EVIDENCE/'metadata'
    for directory in (rawdir,outdir,meta):directory.mkdir(exist_ok=True)
    pending=[]
    for e in entries:
        record=meta/(e['id']+'.json');audio=outdir/(e['id']+'.wav')
        if record.is_file() and audio.is_file():
            previous=json.loads(record.read_text(encoding='utf-8'))
            if previous['reference_sha256']==plan['references'][e['speaker']]['sha256'] and previous['output_sha256']==hashlib.sha256(audio.read_bytes()).hexdigest() and previous['text']==e['text']:
                if args.attempt<=previous.get('attempt',0):continue
                history=EVIDENCE/'history'/e['id']/('attempt-'+str(previous.get('attempt',0)))
                history.mkdir(parents=True,exist_ok=True)
                for old in (record,audio,rawdir/(e['id']+'.wav'),EVIDENCE/'asr'/(e['id']+'.json')):
                    if old.is_file():shutil.copyfile(old,history/(('raw-' if old.parent==rawdir else 'asr-' if old.parent.name=='asr' else '')+old.name))
                # Metadata is the commit marker. Remove it before replacing either WAV;
                # a crash in any following step leaves a resumable uncommitted take.
                record.unlink()
                pending.append(e);continue
            raise ValueError('Existing output changed: '+e['id'])
        pending.append(e)
    print(json.dumps({'event':'pending','count':len(pending),'pilot':args.pilot}),flush=True)
    if not pending:return
    import numpy as np
    import soundfile as sf
    import torch
    from qwen_tts import Qwen3TTSModel
    from transformers import set_seed
    torch.set_num_threads(4)
    if not torch.cuda.is_available():raise RuntimeError('CUDA unavailable')
    # Keep room for the live Unity editor; WDDM spill into shared memory can stall inference.
    torch.cuda.set_per_process_memory_fraction(.63,0)
    torch.cuda.reset_peak_memory_stats()
    modelpath='E:/4122Game/tmp/qwen-voice-trial/models/Qwen3-TTS-12Hz-1.7B-Base'
    model=Qwen3TTSModel.from_pretrained(modelpath,device_map='cuda:0',dtype=torch.bfloat16,attn_implementation='sdpa',low_cpu_mem_usage=True)
    versions={name:importlib.metadata.version(name) for name in ('qwen-tts','torch','transformers')}
    count=0
    for speaker in plan['scope']:
        own=[e for e in pending if e['speaker']==speaker]
        if not own:continue
        ref=plan['references'][speaker]
        refpath=PROJECT/ref['audio']
        assert hashlib.sha256(refpath.read_bytes()).hexdigest()==ref['sha256']
        prompt=model.create_voice_clone_prompt(ref_audio=str(refpath),ref_text=ref['text'],x_vector_only_mode=False)
        reference_embedding=prompt[0].ref_spk_embedding.float()
        contrast_embedding=None
        if ref.get('contrast_audio'):
            contrast_wave,contrast_rate=sf.read(PROJECT/ref['contrast_audio'],dtype='float32')
            with torch.inference_mode():
                contrast_embedding=model.model.extract_speaker_embedding(contrast_wave,contrast_rate).float()
        for start in range(0,len(own),args.batch):
            batch=own[start:start+args.batch]
            synthesis_texts=[]
            for entry in batch:
                spoken=entry['text']
                # English text is synthesized exactly as translated; no Chinese pronunciation substitutions.
                if entry['id'] in overrides:
                    override=overrides[entry['id']]
                    assert override['text']==entry['text'], 'Stale English synthesis override: '+entry['id']
                    spoken=override['synthesis_text']
                synthesis_texts.append(spoken)
            seed=41222410+args.attempt*100000000+int(hashlib.sha256('|'.join(e['id'] for e in batch).encode()).hexdigest()[:6],16)
            set_seed(seed)
            tokens=max(140,min(720,int((max(len(e['text'].split()) for e in batch)*.65+5)*12)))
            settings={'non_streaming_mode':True,'max_new_tokens':tokens,'do_sample':True,'top_k':50,'top_p':1.0,'temperature':.8,'repetition_penalty':1.08,'subtalker_dosample':True,'subtalker_top_k':50,'subtalker_top_p':1.0,'subtalker_temperature':.9}
            begun=time.monotonic()
            serial_fallback=False
            try:
                with torch.inference_mode():
                    waves,rate=model.generate_voice_clone(text=synthesis_texts,language=['English']*len(batch),voice_clone_prompt=prompt*len(batch),**settings)
            except torch.OutOfMemoryError:
                if len(batch)==1:raise
                serial_fallback=True
            if serial_fallback:
                gc.collect();torch.cuda.empty_cache();set_seed(seed)
                print(json.dumps({'event':'serial_fallback','batch_ids':[e['id'] for e in batch]}),flush=True)
                waves=[]
                for spoken in synthesis_texts:
                    with torch.inference_mode():
                        single,rate=model.generate_voice_clone(text=spoken,language='English',voice_clone_prompt=prompt,**settings)
                    waves.append(single[0]);torch.cuda.empty_cache()
            if len(waves)!=len(batch):raise ValueError('Batch output mismatch')
            for e,wave,spoken in zip(batch,waves,synthesis_texts):
                wave=np.asarray(wave,dtype=np.float32).reshape(-1)
                duration=len(wave)/rate
                if not np.isfinite(wave).all() or not len(wave):raise ValueError('Invalid wave '+e['id'])
                peak=float(np.max(np.abs(wave)))
                if peak<.001 or peak>=1 or not .3<=duration<tokens/12-.1:raise ValueError('Suspicious peak/duration '+e['id'])
                rawpath=rawdir/(e['id']+'.wav');tempraw=rawpath.with_suffix('.partial.wav');sf.write(tempraw,wave,rate,subtype='FLOAT');tempraw.replace(rawpath)
                frame=int(rate*.02);padded=np.pad(wave,(0,(-len(wave))%frame))
                rms=np.sqrt(np.mean(padded.astype(np.float64).reshape(-1,frame)**2,axis=1))
                active=np.flatnonzero(rms>max(.001,float(rms.max())*.025))
                if not len(active):raise ValueError('No speech '+e['id'])
                left=max(0,int(active[0]*frame-.12*rate));right=min(len(wave),int((active[-1]+1)*frame+.18*rate))
                audio=wave[left:right].copy()
                sample_mask=np.repeat(rms>max(.001,float(rms.max())*.025),frame)[:len(wave)][left:right]
                active_rms=float(np.sqrt(np.mean(audio[sample_mask].astype(np.float64)**2)))
                effects={'room_wet_share':0,'pitch_shift':0,'speed_change':False}
                if speaker=='缄夜':
                    from night_room import apply
                    audio,active_rms=apply(audio,sample_mask,rate)
                    effects={'room_wet_share':.12,'rt60':.60,'ir_seed':4122400,'pitch_shift':0,'speed_change':False}
                gain=min(10**(-22/20)/active_rms,10**(-3/20)/float(np.max(np.abs(audio))))
                audio=np.pad(audio*gain,(int(rate*.12),int(rate*.2)))
                path=outdir/(e['id']+'.wav');tempout=path.with_suffix('.partial.wav');sf.write(tempout,audio,rate,subtype='PCM_24');tempout.replace(path)
                with torch.inference_mode():
                    embedding=model.model.extract_speaker_embedding(wave,rate).float()
                    similarity=float(torch.nn.functional.cosine_similarity(embedding.unsqueeze(0),reference_embedding.unsqueeze(0)))
                    contrast_similarity=None if contrast_embedding is None else float(torch.nn.functional.cosine_similarity(embedding.unsqueeze(0),contrast_embedding.unsqueeze(0)))
                data={**e,'synthesis_text':spoken,'model':'Qwen/Qwen3-TTS-12Hz-1.7B-Base','language':'English','reference_audio':ref['audio'],'reference_sha256':ref['sha256'],
                      'synthesis_override_reason':overrides.get(e['id'],{}).get('reason'),
                      'seed':seed,'attempt':args.attempt,'batch_ids':[x['id'] for x in batch],'serial_fallback':serial_fallback,'settings':settings,'effects':effects,'versions':versions,
                      'device':torch.cuda.get_device_name(0),'dtype':'bfloat16','attention':'sdpa','sample_rate':rate,
                      'duration_seconds':round(len(audio)/rate,4),'raw_duration_seconds':round(duration,4),
                      'peak_dbfs':round(20*math.log10(float(np.max(np.abs(audio)))),3),'active_rms_dbfs':round(20*math.log10(active_rms*gain),3),
                      'speaker_reference_cosine':round(similarity,5),'gain_db':round(20*math.log10(gain),3),
                      'contrast_speaker':ref.get('contrast_speaker'),'contrast_reference_cosine':None if contrast_similarity is None else round(contrast_similarity,5),
                      'batch_generation_seconds':round(time.monotonic()-begun,3),'peak_cuda_mib':round(torch.cuda.max_memory_allocated()/2**20,1),
                      'output_sha256':hashlib.sha256(path.read_bytes()).hexdigest(),'raw_sha256':hashlib.sha256(rawpath.read_bytes()).hexdigest(),
                      'subjective_review':'Original voice approved; cross-language timbre and individual English performance require subjective review.'}
                dump(meta/(e['id']+'.json'),data);count+=1
                print(json.dumps({'event':'saved','id':e['id'],'speaker':speaker,'done':count,'total':len(pending),'duration':round(len(audio)/rate,2),'similarity':round(similarity,3)},ensure_ascii=False),flush=True)
            torch.cuda.empty_cache()
    print(json.dumps({'event':'complete','count':count}),flush=True)

if __name__=='__main__':main()
