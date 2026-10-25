"""Receive, decode, stage and screen the user-exported Sun archive; never publish to Unity."""
import argparse
import hashlib
import io
import json
import math
import os
from pathlib import Path
import re
import shutil
import zipfile

PROJECT = Path(__file__).resolve().parents[2]
BASE = PROJECT/'docs/evidence/current/eleven-deities-production-2026-10-25'
OUT = BASE/'sun-received'
SOURCE = Path('C:/Users/Lenovo/Desktop/ElevenLabs_Export_2026-10-25T04_32_22.zip')

def digest(data): return hashlib.sha256(data).hexdigest()
def load(path): return json.loads(path.read_text(encoding='utf-8'))
def write(path, data):
    temp=path.with_suffix(path.suffix+'.partial')
    temp.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    temp.replace(path)

def prepare():
    import numpy as np
    import soundfile as sf
    from scipy.signal import resample_poly
    entries=[e for e in load(BASE/'download-index.json')['entries'] if e['role']=='燧日']
    for sub in ('original','decoded','prepared','metadata','asr'): (OUT/sub).mkdir(parents=True,exist_ok=True)
    original_zip=OUT/SOURCE.name
    archive_sha=digest(SOURCE.read_bytes())
    if original_zip.exists(): assert digest(original_zip.read_bytes())==archive_sha
    else: shutil.copyfile(SOURCE,original_zip)
    manifest=PROJECT/'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
    protected={manifest.relative_to(PROJECT).as_posix():digest(manifest.read_bytes())}
    for path in (PROJECT/'Assets/_Project/Resources/Audio/Harbor').glob('whisper_*.wav'):
        protected[path.relative_to(PROJECT).as_posix()]=digest(path.read_bytes())
    records=[]
    with zipfile.ZipFile(original_zip) as z:
        assert z.testzip() is None, 'ZIP CRC failed'
        names=sorted(z.namelist())
        assert len(names)==len(set(names))==len(entries)==79
        assert all(Path(n).name==n and re.fullmatch(r'ElevenLabs_\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}_Audio_s50_v4\.mp3',n) for n in names)
        for entry,name in zip(entries,names):
            data=z.read(name); ident=entry['id']
            # Windows cannot represent the colons in the ZIP member names.
            original=OUT/'original'/(ident+'.mp3')
            if original.exists(): assert digest(original.read_bytes())==digest(data)
            else: original.write_bytes(data)
            wave,rate=sf.read(io.BytesIO(data),dtype='float64',always_2d=True)
            assert wave.shape[1]==1 and rate==44100, (ident,wave.shape,rate)
            audio=wave[:,0]
            assert len(audio)>rate*.3 and np.isfinite(audio).all()
            peak=float(np.abs(audio).max()); assert peak>.001
            decoded=OUT/'decoded'/(ident+'.wav'); sf.write(decoded,audio,rate,subtype='FLOAT')
            frame=round(rate*.02)
            padded=np.pad(audio,(0,(-len(audio))%frame))
            rms=np.sqrt(np.mean(padded.reshape(-1,frame)**2,axis=1))
            mask=np.repeat(rms>max(.001,float(rms.max())*.025),frame)[:len(audio)]
            assert mask.any()
            active_rms=float(np.sqrt(np.mean(audio[mask]**2)))
            true_peak=float(np.abs(resample_poly(audio,4,1)).max())
            # Constant gain only: native rate, no editing, resampling, effects or time changes.
            gain=min(10**(-22/20)/active_rms,10**(-3/20)/max(peak,true_peak))
            prepared=audio*gain
            target=OUT/'prepared'/(ident+'.wav');sf.write(target,prepared,rate,subtype='PCM_24')
            info={'id':ident,'number':entry['number'],'text':entry['subtitle'],'synthesis_text':entry['synthesis_text'],
                  'zip_member':name,'zip_member_sha256':digest(data),'archive_sha256':archive_sha,
                  'planned_history_id':entry['history_id'],'history_id_embedded_in_audio':False,
                  'binding_basis':'Chronological order is provisional until unprompted ASR confirms current text.',
                  'sample_rate':rate,'channels':1,'duration_seconds':len(audio)/rate,
                  'source_peak_dbfs':20*math.log10(peak),'source_true_peak_dbfs_4x':20*math.log10(true_peak),
                  'source_full_scale_samples':int((np.abs(audio)>=1).sum()),'source_active_rms_dbfs':20*math.log10(active_rms),
                  'gain_db':20*math.log10(gain),'prepared_peak_dbfs':20*math.log10(float(np.abs(prepared).max())),
                  'prepared_true_peak_dbfs_4x':20*math.log10(float(np.abs(resample_poly(prepared,4,1)).max())),
                  'prepared_active_rms_dbfs':20*math.log10(active_rms*gain),
                  'original_file':original.relative_to(PROJECT).as_posix(),'prepared_file':target.relative_to(PROJECT).as_posix(),
                  'prepared_sha256':digest(target.read_bytes()),'decoded_sha256':digest(decoded.read_bytes()),
                  'processing':{'constant_gain_only':True,'sample_rate_changed':False,'pitch_changed':False,
                                'speed_changed':False,'trimmed':False,'effects':[]},'listened':False}
            write(OUT/'metadata'/(ident+'.json'),info);records.append(info)
    assert len(set(r['zip_member_sha256'] for r in records))==79, 'Duplicate audio content'
    write(OUT/'receipt.json',{'source_archive':str(SOURCE),'archive_sha256':archive_sha,'zip_crc':'passed',
                             'files':79,'duration_seconds':sum(r['duration_seconds'] for r in records),
                             'binding':'provisional chronological; ASR pending','records':records})
    protection=OUT/'protected-runtime.json'
    if protection.exists(): assert load(protection)==protected, 'Runtime changed since receipt'
    else: write(protection,protected)
    print(json.dumps({'prepared':79,'duration_seconds':sum(r['duration_seconds'] for r in records),
                      'source_clipped_files':sum(r['source_full_scale_samples']>0 for r in records),
                      'prepared_max_true_peak_dbfs':max(r['prepared_true_peak_dbfs_4x'] for r in records)},ensure_ascii=False),flush=True)

def distance(a,b):
    row=list(range(len(b)+1))
    for i,x in enumerate(a,1):
        nxt=[i]
        for j,y in enumerate(b,1):nxt.append(min(row[j]+1,nxt[-1]+1,row[j-1]+(x!=y)))
        row=nxt
    return row[-1]

def verify(medium=False):
    os.environ['HF_HUB_OFFLINE']='1';os.environ['HF_HUB_DISABLE_TELEMETRY']='1'
    from opencc import OpenCC
    from pypinyin import lazy_pinyin
    import sherpa_onnx
    from faster_whisper.audio import decode_audio
    cc=OpenCC('t2s')
    def normalized(text): return ''.join(re.findall(r'[\u4e00-\u9fffA-Za-z0-9]',cc.convert(text))).lower()
    def phones(text): return lazy_pinyin(normalized(text))
    receipt=load(OUT/'receipt.json');sense=None;whisper=None;flags=[];checks=[]
    for meta in receipt['records']:
        ident=meta['id'];path=PROJECT/meta['original_file'];sha=digest(path.read_bytes())
        assert sha==meta['zip_member_sha256']
        result_path=OUT/'asr'/(ident+'.json')
        result=load(result_path) if result_path.exists() else {}
        if result.get('source_sha256')!=sha:
            if sense is None:
                model='E:/4122Game/tmp/qwen-voice-trial/asr-models/sensevoice-int8/'
                sense=sherpa_onnx.OfflineRecognizer.from_sense_voice(model=model+'model.int8.onnx',tokens=model+'tokens.txt',
                       num_threads=3,language='zh',use_itn=False,provider='cpu')
            stream=sense.create_stream();stream.accept_waveform(16000,decode_audio(str(path),sampling_rate=16000));sense.decode_stream(stream)
            actual=stream.result.text;expected=meta['text']
            errors=distance(phones(expected),phones(actual))
            ranked=sorted((distance(phones(r['text']),phones(actual)),r['id']) for r in receipt['records'])
            result={'id':ident,'expected':expected,'recognized':actual,'model':'sherpa-onnx-sensevoice-int8',
                    'source_sha256':sha,'text_prompt':None,'pinyin_edit_distance':errors,
                    'best_catalog_matches':[{'distance':d,'id':i} for d,i in ranked[:3]],
                    'status':'screen_pass' if errors==0 else 'review','listened':False}
        if medium and result['status']=='review' and 'independent_recheck' not in result:
            if whisper is None:
                from faster_whisper import WhisperModel
                whisper=WhisperModel('medium',device='cpu',compute_type='int8',cpu_threads=3,num_workers=1,
                                    download_root='E:/4122Game/tmp/qwen-voice-trial/asr-models',local_files_only=True)
            segs,_=whisper.transcribe(str(path),language='zh',beam_size=5,temperature=0,
                                    condition_on_previous_text=False,vad_filter=False)
            actual=''.join(s.text for s in segs);errors=distance(phones(result['expected']),phones(actual))
            result['independent_recheck']={'model':'Systran/faster-whisper-medium','recognized':actual,
                                           'pinyin_edit_distance':errors,'text_prompt':None}
            if errors==0:result['status']='screen_pass'
        write(result_path,result);checks.append(result)
        if result['status']!='screen_pass':flags.append(ident)
        print(json.dumps({'number':meta['number'],'expected':result['expected'],'recognized':result['recognized'],
                          'recheck':result.get('independent_recheck'),'status':result['status']},ensure_ascii=False),flush=True)
    for relative,sha in load(OUT/'protected-runtime.json').items():assert digest((PROJECT/relative).read_bytes())==sha
    write(OUT/'verification.json',{'screened':len(checks),'pass':len(checks)-len(flags),'review_ids':flags,
          'runtime_assets_unchanged':True,'all_files_decode':True,'zip_crc_passed':True,
          'chronological_mapping_asr_confirmed':not flags,'human_or_agent_listening':False,
          'status':'screen_pass' if not flags else 'review_required',
          'limits':'Unprompted ASR screens text binding and gross pronunciation only; no tone, voice identity or emotion approval. Export files contain no history ID.'})
    print(json.dumps({'screened':len(checks),'review':flags},ensure_ascii=False),flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('action',choices=['prepare','verify']);parser.add_argument('--medium',action='store_true')
    args=parser.parse_args();prepare() if args.action=='prepare' else verify(args.medium)
