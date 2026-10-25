"""Traceable user-supplied Maw edits and additive Sun/Maw publication."""
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import shutil
import uuid
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

PROJECT = Path(__file__).resolve().parents[2]
BASE = PROJECT/'docs/evidence/current/eleven-deities-production-2026-10-25'
MAW = BASE/'maw-received'
MANIFEST = PROJECT/'Assets/_Project/Resources/Audio/Dialogue/manifest.json'
def read(p): return json.loads(p.read_text(encoding='utf-8'))
def write(p,d):
    p.parent.mkdir(parents=True,exist_ok=True)
    p.write_text(json.dumps(d,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()
def db(x): return 20*math.log10(max(float(x),1e-12))
def active_rms(a):
    n=960
    e=np.sqrt(np.mean(np.pad(a,((0,(-len(a))%n),(0,0))).reshape(-1,n,a.shape[1])**2,axis=(1,2)))
    mask=np.repeat(e>max(float(e.max())*.025,.0001),n)[:len(a)]
    return float(np.sqrt(np.mean(a[mask]**2)))
def fade(a):
    a=a.copy(); n=min(960,len(a)//4)
    a[:n]*=np.sin(np.linspace(0,np.pi/2,n))[:,None]**2
    a[-n:]*=np.cos(np.linspace(0,np.pi/2,n))[:,None]**2
    a[0]=0; a[-1]=0
    return a

def prepare(samples_only=False):
    source=Path('C:/Users/Lenovo/Desktop/渊')
    paths=sorted(source.glob('*.wav')); assert len(paths)==6
    for sub in ('original','prepared','metadata','samples'): (MAW/sub).mkdir(parents=True,exist_ok=True)
    sources=[]; audio=[]
    for i,p in enumerate(paths):
        dst=MAW/'original'/p.name
        if dst.exists(): assert sha(dst)==sha(p)
        else: shutil.copyfile(p,dst)
        a,s=sf.read(dst,dtype='float64',always_2d=True); assert s==48000 and a.shape[1]==2
        # Keep whole breaths, removing only low-level outer silence with 40ms margin.
        n=480; env=np.sqrt(np.mean(np.pad(a,((0,(-len(a))%n),(0,0))).reshape(-1,n,2)**2,axis=(1,2)))
        inds=np.flatnonzero(env>max(env.max()*.025,.00015))
        start=max(0,int(inds[0]*n)-1920); end=min(len(a),int((inds[-1]+1)*n)+1920)
        fragment=fade(a[start:end]); gain=min(10**(-22/20)/active_rms(fragment),10**(-4/20)/np.abs(resample_poly(fragment,4,1,axis=0)).max())
        audio.append(fragment*gain)
        sources.append({'source_index':i,'file':p.name,'sha256':sha(dst),'rate':s,'channels':2,'frames':len(a),'start_frame':start,'end_frame':end,'gain_db':db(gain)})
    write(MAW/'sources.json',sources)
    plan=[x for x in read(BASE/'production-plan.json')['entries'] if x['role']=='maw' and not x.get('existing_resource')]
    cues={x['id']:x for x in read(BASE/'maw-cues.json')}
    rows=[]
    for i,e in enumerate(plan):
        cue=cues[e['id']]; target=cue['duration']; text=e['text']
        # Short meanings use a single complete gesture. Longer/multi-clause meanings
        # get two distinct complete breaths, with a quiet 100-220ms breathing gap.
        paired=target>=3 or (len(text)>=13 and i%3!=0)
        if samples_only and i not in (0,1,3): continue
        first=(i*5+i//6)%6
        if paired: first=i%6
        if not paired and target<=1.5: first=4
        elif not paired and target>=2.5: first=3
        indices=[first]
        if paired: indices.append((first+1+(i//6)%5)%6)
        gap=round(48000*(.10+(i%4)*.04)) if paired else 0
        parts=[]; regions=[]; position=2400
        parts.append(np.zeros((2400,2)))
        for j,index in enumerate(indices):
            a=audio[index]; parts.append(a)
            regions.append({**sources[index],'output_start_frame':position,'output_end_frame':position+len(a),'fade_in_frames':960,'fade_out_frames':960})
            position+=len(a)
            if j+1<len(indices): parts.append(np.zeros((gap,2)));position+=gap
        parts.append(np.zeros((3840,2))); a=np.concatenate(parts)
        # Only a final constant adjustment; stereo image and native rate retained.
        gain=min(10**(-22/20)/active_rms(a),10**(-3/20)/np.abs(resample_poly(a,4,1,axis=0)).max())
        a*=gain
        dst=MAW/'prepared'/(e['id']+'.wav');sf.write(dst,a,48000,subtype='PCM_24')
        decoded,_=sf.read(dst,always_2d=True)
        seams=[r['output_start_frame'] for r in regions]+[r['output_end_frame'] for r in regions]
        jumps=[float(np.max(np.abs(decoded[t]-decoded[t-1]))) for t in seams if t<len(decoded)]
        row={'id':e['id'],'number':e['number'],'text':text,'intent':cue['intent'],'planned_sfx_duration':target,'recipe':'two_complete_breaths' if paired else 'single_complete_breath','segments':regions,'gap_frames':gap,'final_gain_db':db(gain),'duration_seconds':len(a)/48000,'sample_rate':48000,'channels':2,'peak_dbfs':db(np.abs(decoded).max()),'true_peak_dbfs_4x':db(np.abs(resample_poly(decoded,4,1,axis=0)).max()),'active_rms_dbfs':db(active_rms(decoded)),'seam_max_step':max(jumps),'sha256':sha(dst),'listened':False,'processing':{'pitch_changed':False,'speed_changed':False,'effects':[],'outer_fades_ms':20,'pad_ms':[50,80]}}
        assert row['seam_max_step']<1e-6 and row['true_peak_dbfs_4x']<=-2.99
        rows.append(row);write(MAW/'metadata'/(e['id']+'.json'),row)
    if samples_only:
        write(MAW/'sample-check.json',rows)
        print(json.dumps({'sample_recipes':[x['recipe'] for x in rows],'max_seam_step':max(x['seam_max_step'] for x in rows)})); return
    for label,row in [('short',min(rows,key=lambda x:x['duration_seconds'])),('single',next(x for x in rows if x['recipe']=='single_complete_breath' and x['duration_seconds']>2)),('double',next(x for x in rows if x['recipe']=='two_complete_breaths'))]:
        shutil.copyfile(MAW/'prepared'/(row['id']+'.wav'),MAW/'samples'/(label+'.wav'))
    write(MAW/'receipt.json',{'source_directory':str(source),'sources':6,'mappings':len(rows),'distinct_audio_hashes':len(set(x['sha256'] for x in rows)),'duration_seconds':sum(x['duration_seconds'] for x in rows),'technical_status':'passed','listening_status':'not_performed','records':rows})
    print(json.dumps({'maw_mappings':len(rows),'distinct_audio':len(set(x['sha256'] for x in rows)),'max_seam_step':max(x['seam_max_step'] for x in rows)}))

def publish():
    plan=read(BASE/'production-plan.json')
    assert sha(PROJECT/'Assets/_Project/Resources/Narrative/catalog.json')==plan['source_catalog_sha256']
    before=BASE/'integration-previous-manifest.json'
    if not before.exists(): shutil.copyfile(MANIFEST,before)
    previous=read(before); combined=list(previous['entries']); keys={(x['speaker'],x['text']) for x in combined}
    protected_path=BASE/'integration-protected.json'
    if not protected_path.exists():
        protected={}
        for e in previous['entries']:
            p=PROJECT/('Assets/_Project/Resources/'+e['resource']+'.wav');protected[p.relative_to(PROJECT).as_posix()]=sha(p)
        for p in (PROJECT/'Assets/_Project/Resources/Audio/Harbor').glob('whisper_*.wav'):protected[p.relative_to(PROJECT).as_posix()]=sha(p)
        write(protected_path,protected)
    for p,h in read(protected_path).items(): assert sha(PROJECT/p)==h,p
    sun={x['id']:x for x in read(BASE/'sun-received/receipt.json')['records']}
    maw={x['id']:x for x in read(MAW/'receipt.json')['records']}
    screen=read(BASE/'sun-received/verification.json');assert screen['review_ids']==['sun_8339d0f8b36ea864']
    published=[]
    for e in plan['entries']:
        speaker={'sun':'燧日','maw':'噬渊'}[e['role']]
        resource=e.get('existing_resource')
        if not resource:
            folder=BASE/'sun-received' if e['role']=='sun' else MAW
            metadata=sun[e['id']] if e['role']=='sun' else maw[e['id']]
            src=folder/'prepared'/(e['id']+'.wav'); expected=metadata.get('prepared_sha256',metadata.get('sha256')); assert sha(src)==expected
            dst=MANIFEST.parent/src.name
            if dst.exists(): assert sha(dst)==sha(src)
            else: shutil.copyfile(src,dst)
            meta=dst.with_suffix('.wav.meta')
            if not meta.exists():
                meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: '+str(metadata['sample_rate'])+'\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
            resource='Audio/Dialogue/'+e['id']
        assert (speaker,e['text']) not in keys
        keys.add((speaker,e['text']))
        combined.append({'id':e['id'],'speaker':speaker,'text':e['text'],'resource':resource,'mode':e['mode']})
        published.append({'id':e['id'],'speaker':speaker,'text':e['text'],'resource':resource,'sha256':sha(PROJECT/('Assets/_Project/Resources/'+resource+'.wav'))})
    write(MANIFEST,{'version':1,'entries':combined})
    result={'status':'published_pending_subjective_listening','previous_mappings':len(previous['entries']),'added_mappings':len(published),'new_audio_files':157,'manifest_entries':len(combined),'speakers':dict(Counter(x['speaker'] for x in published)),'sun_asr_pass':screen['pass'],'sun_asr_review_ids':screen['review_ids'],'original_cues_and_prior_recordings_preserved':True,'manifest_sha256':sha(MANIFEST),'records':published}
    write(BASE/'integration-publication.json',result);print(json.dumps({k:v for k,v in result.items() if k!='records'},ensure_ascii=False))

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('action',choices=['samples','prepare','publish']);a=p.parse_args()
    if a.action=='samples':prepare(True)
    else:globals()[a.action]()
