"""Fetch the official local clone model, reusing verified identical tokenizer files."""
import concurrent.futures
import hashlib
import json
from pathlib import Path
import shutil
import time
import urllib.parse
import urllib.request

ROOT = Path('E:/4122Game/tmp/qwen-voice-trial')
REPO = 'Qwen/Qwen3-TTS-12Hz-1.7B-Base'
TARGET = ROOT / 'models' / REPO.split('/')[-1]
SOURCE = ROOT / 'models/Qwen3-TTS-12Hz-1.7B-VoiceDesign'

def digest(path):
    h=hashlib.sha256()
    with path.open('rb') as stream:
        for chunk in iter(lambda:stream.read(8*1024*1024),b''): h.update(chunk)
    return h.hexdigest()

def fetch(item):
    name=item['Path']; target=TARGET/name; target.parent.mkdir(parents=True,exist_ok=True)
    total=item['Size']; sha=item['Sha256']
    if target.is_file() and target.stat().st_size==total and digest(target)==sha:
        print('VERIFIED '+name,flush=True); return
    source=SOURCE/name
    if source.is_file() and source.stat().st_size==total and digest(source)==sha:
        shutil.copyfile(source,target); print('REUSED '+name,flush=True); return
    partial=target.with_name(target.name+'.partial')
    query=urllib.parse.urlencode({'Revision':item['Revision'],'FilePath':name})
    url=f'https://modelscope.cn/api/v1/models/{REPO}/repo?{query}'
    for attempt in range(4):
        try:
            offset=partial.stat().st_size if partial.exists() else 0
            headers={'User-Agent':'WhisperHarbor-local-dialogue/1.0'}
            if offset: headers['Range']=f'bytes={offset}-'
            with urllib.request.urlopen(urllib.request.Request(url,headers=headers),timeout=60) as response:
                if offset and response.status!=206: offset=0
                last=time.monotonic(); count=offset
                with partial.open('ab' if offset else 'wb') as out:
                    while chunk:=response.read(4*1024*1024):
                        out.write(chunk); count+=len(chunk)
                        if time.monotonic()-last>15:
                            print(f'PROGRESS {name} {count/1e6:.1f}/{total/1e6:.1f} MB',flush=True);last=time.monotonic()
            if partial.stat().st_size!=total or digest(partial)!=sha: raise ValueError('Size or SHA256 mismatch')
            partial.replace(target);print('VERIFIED '+name,flush=True);return
        except Exception as exc:
            print(f'RETRY {name} {attempt+1} {exc}',flush=True)
            if attempt==3: raise
            time.sleep(2)

if __name__=='__main__':
    TARGET.mkdir(parents=True,exist_ok=True)
    api=f'https://modelscope.cn/api/v1/models/{REPO}/repo/files?Revision=master&Recursive=true'
    with urllib.request.urlopen(api,timeout=30) as response: manifest=json.load(response)
    (ROOT/'base-model-download-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    files=[f for f in manifest['Data']['Files'] if f['Type']=='blob' and f['Path']!='.gitattributes']
    print(f'DOWNLOAD {REPO} {sum(f["Size"] for f in files)/1e9:.3f} GB',flush=True)
    with concurrent.futures.ThreadPoolExecutor(max_workers=3) as pool:list(pool.map(fetch,files))
    print('COMPLETE '+str(TARGET),flush=True)
