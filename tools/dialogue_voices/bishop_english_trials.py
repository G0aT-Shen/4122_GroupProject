"""Compare retained bishop B conditioning with an English performance design; no effects."""
import gc
import hashlib
import json
import math
import os
from pathlib import Path
import time

os.environ['HF_HUB_OFFLINE']='1'
os.environ['TRANSFORMERS_OFFLINE']='1'
os.environ['HF_HUB_DISABLE_TELEMETRY']='1'
ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'docs/evidence/current/english-voices-2026-10-25/bishop-revision'


def main():
    import numpy as np
    import soundfile as sf
    import torch
    from qwen_tts import Qwen3TTSModel
    from transformers import set_seed
    OUT.mkdir(parents=True,exist_ok=True)
    plan=json.loads((OUT.parent/'production-plan.json').read_text(encoding='utf-8'))
    catalog=json.loads((ROOT/'Assets/_Project/Resources/Narrative/catalog.json').read_text(encoding='utf-8'))
    lineids=['boss_arrival_01','boss_arrival_03','boss_trueform_01','boss_trueform_03']
    originals={line['id']:line['text'] for line in catalog['lines']}
    translations={entry['source_text']:entry['text'] for entry in plan['entries'] if entry['speaker']=='潮蚀主教'}
    text=' '.join(translations[originals[ident]] for ident in lineids)
    reference=plan['references']['潮蚀主教']
    settings={'non_streaming_mode':True,'max_new_tokens':480,'do_sample':True,'top_k':50,'top_p':1.0,
              'temperature':.9,'repetition_penalty':1.08,'subtalker_dosample':True,'subtalker_top_k':50,
              'subtalker_top_p':1.0,'subtalker_temperature':.9}
    torch.set_num_threads(4)
    torch.cuda.set_per_process_memory_fraction(.63,0)
    routes=[
      {'id':'bishop-a-original-b-vector','model':'Base','seed':41222591,
       'label':'Original approved B voice; speaker-vector conditioning without Chinese prosody tokens.',
       'instruct':None},
      {'id':'bishop-b-english-hollow-preacher','model':'VoiceDesign','seed':41222592,
       'label':'English performance based on the original hollow, physically decayed preacher direction.',
       'instruct':
       'An original mature male voice for a dying cathedral bishop. A thin, hollow, dry and distinctly raspy baritone, '
       'with a pale, reedy edge rather than a warm rounded chest resonance. The voice is physically worn and slightly '
       'breath-leaking, but the mind is intensely lucid. Cold, remote, severe, never kindly or reassuring. '
       'He speaks with precise English consonants and the measured, pointed stresses of an accustomed preacher. '
       'He is addressing one intruder nearby. The first two sentences are a detached final verdict. '
       'Those who sat here are no longer named is clipped and dismissive. Do not look at my mouth is more urgent, '
       'then the final question becomes unnervingly calm. Short natural breaths between sentences, fluent within each '
       'sentence. Human actor performance with intelligible full voice. No booming bass, no grandfather warmth, '
       'no friendly bedside tone, no announcer delivery, no singing, no growling, no whisper-only performance. '
       'One voice, close dry studio recording. No music, reverb, echo, doubling, water filter or electronic effects. '
       'Read exactly the supplied English text, adding no words.'}
    ]
    for route in routes:
        target=OUT/(route['id']+'-listen.wav')
        if target.exists():continue
        model=Qwen3TTSModel.from_pretrained('E:/4122Game/tmp/qwen-voice-trial/models/Qwen3-TTS-12Hz-1.7B-'+route['model'],
            device_map='cuda:0',dtype=torch.bfloat16,attn_implementation='sdpa',low_cpu_mem_usage=True)
        set_seed(route['seed']);begun=time.monotonic()
        with torch.inference_mode():
            if route['model']=='Base':
                waves,rate=model.generate_voice_clone(text=text,language='English',ref_audio=str(ROOT/reference['audio']),
                    ref_text=reference['text'],x_vector_only_mode=True,**settings)
            else:
                waves,rate=model.generate_voice_design(text=text,language='English',instruct=route['instruct'],**settings)
        wave=np.asarray(waves[0],dtype=np.float32).reshape(-1)
        assert np.isfinite(wave).all() and .001<float(np.abs(wave).max())<1 and 3<len(wave)/rate<39
        raw=OUT/(route['id']+'-raw.wav');sf.write(raw,wave,rate,subtype='FLOAT')
        block=int(.02*rate);padded=np.pad(wave,(0,(-len(wave))%block))
        rms=np.sqrt(np.mean(padded.astype(np.float64).reshape(-1,block)**2,axis=1))
        active=np.flatnonzero(rms>max(.001,float(rms.max())*.025))
        first=max(0,int(active[0]*block-.12*rate));last=min(len(wave),int((active[-1]+1)*block+.18*rate))
        prepared=wave[first:last].copy();level=float(np.sqrt(np.mean(rms[active]**2)))
        gain=min(10**(-22/20)/level,10**(-3/20)/float(np.abs(prepared).max()))
        prepared=np.pad(prepared*gain,(int(.12*rate),int(.20*rate)))
        sf.write(target,prepared,rate,subtype='PCM_24')
        metadata={**route,'text':text,'source_line_ids':lineids,'language':'English','settings':settings,
                  'reference':reference if route['model']=='Base' else None,'generation_seconds':round(time.monotonic()-begun,3),
                  'seconds':len(prepared)/rate,'sample_rate':rate,'raw_sha256':hashlib.sha256(raw.read_bytes()).hexdigest(),
                  'sha256':hashlib.sha256(target.read_bytes()).hexdigest(),'gain_db':20*math.log10(gain),
                  'processing':'Silence margins and constant gain only. No pitch, speed, EQ, reverb or layering.',
                  'status':'User audition required; unapproved English candidate.','human_listening':False}
        target.with_suffix('.json').write_text(json.dumps(metadata,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
        print(json.dumps({'id':route['id'],'seconds':len(prepared)/rate,'generation_seconds':metadata['generation_seconds']},ensure_ascii=False),flush=True)
        del model,waves;gc.collect();torch.cuda.empty_cache()


if __name__=='__main__':main()
