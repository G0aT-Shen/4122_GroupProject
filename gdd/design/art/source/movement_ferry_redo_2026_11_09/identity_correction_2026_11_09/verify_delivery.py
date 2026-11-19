"""Final cross-file audit; never mutate production content. Shen Hanyang."""
from pathlib import Path
import json,hashlib,re,urllib.parse
from PIL import Image
here=Path(__file__).resolve().parent;root=here.parents[5];out=root/'docs/evidence/current/movement-identity-correction-2026-11-09'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
integration=read(here/'integration.json');assert integration['status']=='runtime_verified_pending_user_visual_acceptance' and not integration['userApproved']
manifest=read(root/'Assets/_Project/Resources/MovementFerry/movement-manifest.json');assert len(manifest['clips'])==7
checked=0
for change in integration['changes']:
 action,direction=change['name'].split('-');spec=next(c for c in manifest['clips'] if c['action']==action and c['direction']==direction)
 folder=root/'Assets/_Project/Resources'/spec['resource'];assert len(list(folder.glob('*.png')))==spec['count']==change['count']
 for mapping in change['mapping']:
  image=folder/f"frame_{mapping['runtimeFrame']:04d}.png";assert sha(image)==mapping['sha256']
  assert sha(root/change['source']/'normalized'/f"{mapping['sourceFrame']:04d}.png")==mapping['sha256']
  meta=Path(str(image)+'.meta');old=here/'before-runtime'/folder.name/meta.name;assert meta.read_bytes()==old.read_bytes()
  checked+=1
assert checked==82
preserved=read(here/'before-runtime/preserved-fingerprints.json')
for group in preserved.values():
 for path,digest in group.items():assert sha(root/path)==digest,path
assert not any(c['action']=='run' and c['direction']=='s' for c in manifest['clips'])
tests=read(out/'playmode-final-results.json')['data'];assert tests['passed']==18 and tests['failed']==0
runtime=read(out/'movement-runtime-validation.json');north=read(out/'northern-runtime-validation.json')
assert runtime['actualFrames']+north['actualFrames']==2088
for direction in ['e','ne','n','nw','w','sw','s','se']:assert abs(runtime['phases']['dash_'+direction]['actualDisplacement']-2.8)<.001
assert north['phases']['wall']['actualDisplacement']==0 and north['phases']['wall']['peakEchoes']==0
state=read(out/'editor-final-state.json');assert not state['sceneDirty'] and not state['isPlaying'] and state['profileOverride'] is None and state['temporaryWallCount']==0 and state['captureFramerate']==0
directions=read(out/'eight-directions/mapping.json')['directions'];assert len(directions)==8
for d in directions:
 folder=out/'eight-directions'/f"{d['number']:02d}-{d['direction']}"
 im=Image.open(folder/'preview.gif');assert im.n_frames>30
 for name in ['preview.mp4','dash-gameplay-repeat3.mp4']:assert (folder/name).stat().st_size>1000
documents=[root/'docs/development/movement-identity-correction-2026-11-09.md',out/'README.md',here.parent/'README.md',*sorted((out/'eight-directions').rglob('README.md'))]
links=0
for doc in documents:
 for target in re.findall(r'!?\[[^\]]*\]\(([^\n)]+)\)',doc.read_text(encoding='utf-8-sig')):
  if target.startswith(('http:','https:','codex:','#')):continue
  target=urllib.parse.unquote(target.split('#')[0].strip('<>'));path=(doc.parent/target).resolve()
  assert path.exists(),(doc,target,path);links+=1
source=read(here.parent/'manifest.json');assert source['identityCorrection']['runtimeAssetsChanged'] and source['identityCorrection']['newVideoCount']==5 and source['identityCorrection']['newImageCount']==6
result=dict(author='Shen Hanyang',status='passed',runtimeReplacementFrames=checked,playModePassed=18,playModeFailed=0,actualGameViewFrames=2088,independentDirectionEntries=8,localLinksChecked=links,preservedFileCount=sum(len(v) for v in preserved.values()),userVisualAcceptance=False)
(out/'delivery-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(result))
