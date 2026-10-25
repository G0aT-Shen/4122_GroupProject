"""Verify complete reference-conditioned output, then publish exact dialogue mappings."""
from collections import Counter
import argparse
import hashlib
import json
import math
from pathlib import Path
import shutil
import uuid
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly
from prepare import EVIDENCE,PROJECT

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
def write(path,data):path.write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--catalog',type=Path,help='Validate a staged catalog before committing its live copy.')
    parser.add_argument('--stage-manifest',type=Path,help='Write the validated manifest here before the live text/manifest commit.')
    args=parser.parse_args()
    plan=json.loads((EVIDENCE/'production-plan.json').read_text(encoding='utf-8'))
    catalog_source=args.catalog or PROJECT/'Assets/_Project/Resources/Narrative/catalog.json'
    assert sha(catalog_source)==plan['source_catalog_sha256'],'Dialogue changed during synthesis'
    destination=PROJECT/'Assets/_Project/Resources/Audio/Dialogue';destination.mkdir(exist_ok=True)
    results=[];manifest=[];problems=[]
    for entry in plan['entries']:
        resource=entry.get('existing_resource',entry['resource'])
        if 'existing_resource' in entry:
            assert sha(PROJECT/('Assets/_Project/Resources/'+resource+'.wav'))==entry['existing_sha256']
            results.append({'id':entry['id'],'status':'approved_original_preserved','sha256':entry['existing_sha256']})
        else:
            path=EVIDENCE/'prepared'/(entry['id']+'.wav')
            meta=json.loads((EVIDENCE/'metadata'/(entry['id']+'.json')).read_text(encoding='utf-8'))
            asr=json.loads((EVIDENCE/'asr'/(entry['id']+'.json')).read_text(encoding='utf-8'))
            assert sha(path)==meta['output_sha256']==asr['sha256'],entry['id']+' hash mismatch'
            assert sha(EVIDENCE/'raw'/(entry['id']+'.wav'))==meta['raw_sha256'],entry['id']+' raw hash mismatch'
            assert meta['reference_sha256']==plan['references'][entry['speaker']]['sha256'],entry['id']+' stale voice reference'
            audio,rate=sf.read(path,dtype='float64');info=sf.info(path)
            peak=float(np.max(np.abs(audio)));true_peak=float(np.max(np.abs(resample_poly(audio,4,1))))
            assert rate==24000 and info.channels==1 and info.subtype=='PCM_24'
            assert np.isfinite(audio).all() and peak<=10**(-3/20)+1e-6 and true_peak<10**(-1/20),entry['id']+' invalid audio'
            if asr['status']!='screen_pass':problems.append(entry['id']+' ASR requires review')
            if meta['speaker_reference_cosine']<.65:problems.append(entry['id']+' low voice similarity')
            results.append({'id':entry['id'],'speaker':entry['speaker'],'duration_seconds':round(len(audio)/rate,4),
                            'peak_dbfs':round(20*math.log10(peak),3),'estimated_true_peak_dbfs_4x':round(20*math.log10(true_peak),3),
                            'speaker_reference_cosine':meta['speaker_reference_cosine'],'asr_status':asr['status'],'sha256':sha(path)})
        manifest.append({key:entry[key] for key in ('id','speaker','text','mode')}|{'resource':resource})
    write(EVIDENCE/'technical-verification.json',{'status':'needs_review' if problems else 'passed','entries':len(results),'issues':problems,'results':results})
    if problems:raise RuntimeError('Unresolved quality flags: '+str(len(problems)))
    for entry in plan['entries']:
        if 'existing_resource' in entry:continue
        target=destination/(entry['id']+'.wav');shutil.copyfile(EVIDENCE/'prepared'/target.name,target)
        metadata=target.with_suffix('.wav.meta')
        if not metadata.exists():
            metadata.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 24000\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 0\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
    manifest_target=args.stage_manifest or destination/'manifest.json'
    write(manifest_target,{'version':1,'entries':manifest})
    generated_meta=[json.loads((EVIDENCE/'metadata'/(e['id']+'.json')).read_text(encoding='utf-8')) for e in plan['entries'] if 'existing_resource' not in e]
    summary={'status':'staged' if args.stage_manifest else 'published','speakers':dict(Counter(e['speaker'] for e in manifest)),
             'dialogue_locations':sum(len(e['locations']) for e in plan['entries']),
             'new_recordings':sum('reused_from_previous_production' not in e for e in generated_meta),
             'reused_recordings':sum('reused_from_previous_production' in e for e in generated_meta),
             'legacy_originals':sum('existing_resource' in e for e in plan['entries']),
             'total_generated_seconds':round(sum(e.get('duration_seconds',0) for e in results),2),
             'manifest_sha256':sha(manifest_target),'subjective_listening':'Representative original voice approved; generated lines still need human listening.'}
    write(EVIDENCE/'publication.json',summary);print(json.dumps(summary,ensure_ascii=False,indent=2))

if __name__=='__main__':main()
