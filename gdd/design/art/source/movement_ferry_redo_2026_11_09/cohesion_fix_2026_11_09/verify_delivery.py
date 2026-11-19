"""Independent cross-file delivery invariants; no production mutations. Shen Hanyang."""
from pathlib import Path
import csv,hashlib,json,re,urllib.parse,math
from PIL import Image
H=Path(__file__).resolve().parent;R=H.parents[5];RES=R/'Assets/_Project/Resources';E=R/'docs/evidence/current/movement-cohesion-fix-2026-11-09'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
integration=read(H/'integration.json');snapshot=read(H/'before-runtime/snapshot.json');candidate=read(H/'candidate-manifest.json')
assert len(integration['changes'])==40 and len(candidate['clips'])==40
frames=0
for change in integration['changes']:
    resource=change['resource'];folder=RES/resource;spec=candidate['clips'][resource]
    assert len(list(folder.glob('frame_*.png')))==spec['count']==len(change['frames'])
    for item in change['frames']:
        p=folder/item['name'];assert sha(p)==item['sha256']==sha(H/'candidates'/resource/item['name']),p
        im=Image.open(p);assert im.mode=='RGBA' and im.size==(256,160) and im.getbbox(),p
        frames+=1
assert frames==3985
legacy=snapshot['unchangedLegacyFiles'];assert len(legacy)==76
for path,digest in legacy.items():assert sha(R/path)==digest,path
for path,digest in integration['preservedMovies'].items():assert sha(R/path)==digest,path
metas=0
for item in snapshot['resourceFiles']:
    if item['path'].endswith('.meta') and (RES/item['path']).exists():
        assert sha(RES/item['path'])==item['sha256'],item['path'];metas+=1
assert metas==integration['preservedExistingMetas']==3968
ap=read(RES/'ActionPack04/manifest.json');old=read(H/'before-runtime/ActionPack04/manifest.json');assert ap['clips']==old['clips']
mf=read(RES/'MovementFerry/movement-manifest.json');assert len(mf['clips'])==8
assert set((c['action'],c['direction']) for c in mf['clips'])==set((a,d) for a in ['run','dash'] for d in ['ne','nw','sw','se'])
for clip in mf['clips']:
    spec=candidate['clips'][clip['resource']];assert clip['count']==spec['count'] and abs(clip['fps']-spec['fps'])<1e-6
audit=read(E/'import-audit.json');assert len(audit['clips'])==8 and audit['oldDownRunPreserved'] and audit['cardinalDashesPreserved']
tests=read(E/'playmode-results.json')['data'];assert tests['passed']==2 and tests['failed']==0 and tests['skipped']==0 and tests['phase']=='finished'
runtime=read(E/'movement-runtime-validation.json');assert runtime['actualFrames']==1631 and len(runtime['phases'])==21
for d in ['e','ne','n','nw','w','sw','s','se']:assert abs(runtime['phases']['dash_'+d]['actualDisplacement']-2.8)<.001
wall=runtime['phases']['wall'];assert wall['start']==wall['end'] and wall['peakEchoes']==0
for d in ['ne','nw','sw','se']:
    assert 'movement/run_'+d in runtime['phases']['transition_'+d]['clips']
family=read(E/'action-family-validation.json');assert family['actualGameViewSamples']==240 and family['groups']==48 and family['scaleAlwaysOne'] and family['spriteTintAlwaysWhite'] and family['poseOverrideCleared']
state=read(E/'editor-final-state.json');assert not state['sceneDirty'] and not state['isPlaying'] and state['profileOverride'] is None and state['captureFramerate']==0 and state['timeScale']==1 and state['temporaryWallCount']==0 and not state['gamepads']
directions=read(E/'eight-directions/mapping.json')['directions'];assert len(directions)==8
media=0
for d in directions:
    folder=E/'eight-directions'/f"{d['number']:02d}-{d['direction']}"
    assert Image.open(folder/'preview.gif').n_frames>30
    for n in ['preview.mp4','dash-gameplay-repeat3.mp4']:assert (folder/n).stat().st_size>1000;media+=1
    if d['direction'] in ['ne','nw','sw','se']:
        assert all(c['independentDirection'] for c in d['clips'] if c['action'] in ['run','dash'])
    if d['direction']=='s':assert next(c for c in d['clips'] if c['action']=='run')['resource']=='CA01VideoTrial/run_f'
review=read(E/'independent-review/final-new-movement-candidate-audit.json');assert (E/'independent-review/final-runtime-review.md').is_file()
links=0
docs=[R/'docs/development/movement-cohesion-fix-2026-11-09.md',E/'README.md',H/'README.md',H.parent/'README.md',*list((E/'eight-directions').rglob('README.md'))]
for doc in docs:
    for target in re.findall(r'!?\[[^\]]*\]\(([^\n)]+)\)',doc.read_text(encoding='utf-8')):
        if target.startswith(('http:','https:','codex:','#')):continue
        p=(doc.parent/urllib.parse.unquote(target.split('#')[0].strip('<>'))).resolve()
        if p==E/'delivery-audit.json':continue
        assert p.exists(),(doc,target,p);links+=1
html=(E/'review.html').read_text(encoding='utf-8')
for target in re.findall(r'(?:src|href)="([^"]+)"',html):
    if target.startswith(('http:','https:','#')):continue
    assert (E/target).exists(),target;links+=1
cost=read(H/'generation-cost.json');assert abs(cost['openingBalanceUSD']-cost['closingBalanceUSD']-cost['balanceDifferenceUSD'])<1e-8
result=dict(author='Shen Hanyang',technicalStatus='passed',artStatus='known_AP_material_gaps_pending_user_review',runtimeFramesVerified=frames,movementClips=8,APClips=32,APPlaybackAndEventMarkersUnchanged=True,legacyFilesSHAUnchanged=len(legacy),existingMetasSHAUnchanged=metas,movieFilesSHAUnchanged=len(integration['preservedMovies']),playModePassed=2,playModeFailed=0,actualMovementGameViewFrames=1631,actualFamilyGameViewSamples=240,independentDirectionEntries=8,previewMoviesChecked=media,localLinksChecked=links,sourceVideosGenerated=6,sourceVideosSelected=3,balanceUSD=cost['closingBalanceUSD'],userArtApproved=False,fullMaterialCohesionComplete=False)
(E/'delivery-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8');print(json.dumps(result))
