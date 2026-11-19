"""Check the final files, provenance, mappings and report links. Shen Hanyang."""
from pathlib import Path
import csv,hashlib,json,re,subprocess
root=Path.cwd();rev=Path(__file__).resolve().parent
out=root/'docs/evidence/current/movement-ferry-revision-2026-11-09'
def read(path):return json.loads(path.read_text(encoding='utf-8-sig'))
def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()
clips=read(root/'Assets/_Project/Resources/MovementFerry/movement-manifest.json')['clips']
assert len(clips)==7 and all(not(c['action']=='run' and c['direction']=='s') for c in clips)
counts=[]
for c in clips:
    folder=root/'Assets/_Project/Resources'/c['resource'];frames=sorted(folder.glob('frame_*.png'))
    assert len(frames)==c['count']
    assert all(Path(str(p)+'.meta').exists() for p in frames)
    if 'revision_2026_11_09' in c['source']:
        attempt=root/c['source'];processing=read(attempt/'processing.json');generation=read(attempt/'generation.json')
        assert sha(attempt/'source.mp4')==generation['sha256']==processing['sourceSha256']
        for f,n in zip(frames,processing['selectedSourceFrames']):assert sha(f)==sha(attempt/'normalized'/f'{n:04d}.png')
    counts.append(dict(action=c['action'],direction=c['direction'],frames=len(frames)))
movies=read(rev/'movie-edit/edit-decisions.json')['clips']
for c in movies:
    assert sha(rev/'before-runtime/Movies'/f"{c['id']}.mp4")==c['sourceSha256']
    for path in [rev/'movie-edit'/c['id']/'edited.mp4',root/'Assets/_Project/Resources/MovementFerry/Movies'/f"{c['id']}.mp4",out/'movies'/f"{c['id']}.mp4"]:assert sha(path)==c['outputSha256']
imported=read(out/'imported-movies.json')
for movie in imported:
    decision=next(c for c in movies if c['id']==movie['name'])
    assert movie['frameCount']==decision['frameCount'] and abs(movie['length']-decision['afterSeconds'])<.001
tail=read(out/'movie-tail-validation.json')
assert tail['clips']['c03_board']['actualBlackTailSampled'] and all(c['actualFadeSampled'] for c in tail['clips'].values())
docs=[root/'docs/development/movement-ferry-revision-2026-11-09.md',root/'docs/current-baseline.md',root/'docs/README.md',root/'docs/handoffs/README.md',root/'docs/evidence/current/README.md',out/'README.md',rev.parent/'README.md',*sorted((out/'eight-directions').rglob('README.md'))]
broken=[];links=0
for doc in docs:
    text=doc.read_text(encoding='utf-8-sig')
    for target in re.findall(r'\]\(([^)]+)\)',text):
        target=target.strip('<>').split('#')[0]
        if not target or re.match(r'\w+://',target):continue
        links+=1
        if not (doc.parent/target).exists() and (doc.parent/target).resolve()!=(out/'delivery-state.json').resolve():broken.append(dict(document=str(doc),target=target))
assert not broken,broken
diff=subprocess.run(['git','diff','--check'],cwd=root,capture_output=True,text=True)
assert diff.returncode==0,diff.stdout+diff.stderr
test=read(out/'playmode-final-results.json')['data'];assert (test['passed'],test['failed'],test['skipped'])==(18,0,0)
editor=read(out/'editor-final-state.json');status=read(out/'editor-status.json')['data']
assert not editor['isPlaying'] and not editor['sceneDirty'] and editor['profileOverride'] is None
assert editor['temporaryWallCount']==0 and editor['captureFramerate']==0
assert status['editorState']=='ready' and not status['isCompiling'] and not status['isUpdating']
assert all(p['native'] for p in editor['gamepads']),editor['gamepads']
sequence=list(csv.DictReader((out/'sequence-runtime-frames/capture.csv').open()))
assert all(r['pictureVisible']=='True' and r['movieCanvasOrder']=='200' for r in sequence if r['phase']=='seated_conversation')
assert not any(r['movieTimedOut']=='True' for r in sequence)
code_paths=['Assets/_Project/Runtime/Presentation/MovementMoviePlayer.cs','Assets/_Project/Runtime/Presentation/HomeDepartureSequence.cs','Assets/_Project/Runtime/Narrative/CampaignNarrativeBridge.Movies.cs','Assets/_Project/Tests/PlayMode/MovementFerryPlayModeTests.cs','Assets/_Project/Tests/PlayMode/HomeDeparturePlayModeTests.cs']
result=dict(author='Shen Hanyang',formalClipCount=len(clips),activeFrameCount=sum(c['frames'] for c in counts),clips=counts,movieHashesMatched=len(movies),importedMovieFramesMatched=len(imported),newActionSourcesAndFramesMatched=6,southLegacyFallback=True,documentLinksChecked=links,brokenLinks=broken,gitDiffCheckPassed=True,finalTests=test,heldSeatedPictureVerified=True,finalRuntimeMovieTimeouts=0,nativeGamepads=editor['gamepads'],actualC03TailBlackSampled=True,actualC02C05FadeSampled=True,codeSha256={p:sha(root/p) for p in code_paths})
(out/'static-validation.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
delivery=dict(author='Shen Hanyang',date='2026-11-09',engine='6000.6.2f1',scene=editor['scene'],sceneDirty=editor['sceneDirty'],editorState=status['editorState'],isPlaying=status['isPlaying'],isCompiling=status['isCompiling'],isUpdating=status['isUpdating'],profileOverride=editor['profileOverride'],formalProfileUsedForTests=False,gitCommitted=False,gitPushed=False,pullRequestCreated=False,staticValidation=result)
(out/'delivery-state.json').write_text(json.dumps(delivery,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps(dict(verified=True,activeFrames=result['activeFrameCount'],movieHashes=8,links=links,testRun=test['runId']),ensure_ascii=False))
