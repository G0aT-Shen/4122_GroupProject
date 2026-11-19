"""Read-only verification of declared per-clip candidate mapping. Shen Hanyang."""
from pathlib import Path
import json,hashlib
import numpy as np
from PIL import Image,ImageDraw

ROOT=Path('E:/4122Game/4122_GroupProject')
HERE=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09'
OUT=Path(__file__).resolve().parent
manifest_path=HERE/'candidate-manifest.json'
manifest_bytes=manifest_path.read_bytes()
manifest=json.loads(manifest_bytes)
Y=np.array([.2126,.7152,.0722])


def resized(im,ratio):
    scaled=im.resize((round(im.width*ratio),round(im.height*ratio)),Image.Resampling.NEAREST)
    canvas=Image.new('RGBA',(256,160))
    canvas.alpha_composite(scaled,(round(128-128*ratio),round(132-132*ratio)))
    return canvas,int((np.array(scaled)[:,:,3]>0).sum())


def mapping(im,sp):
    a=np.array(im);v=a[:,:,:3].astype(float);l=v@Y
    cool=np.minimum(1,np.maximum(0,(v[:,:,2]-v[:,:,0]+3)/10))
    result=v.copy()
    for kind,weight in [('cloth',cool),('warm',1-cool)]:
        delta=np.array(sp[kind]['rgbDelta']);knots=sp[kind]['luma']
        for c in range(3):result[:,:,c]+=np.interp(l,knots,delta[:,c])*weight
    a[:,:,:3]=np.clip(np.rint(result),0,255).astype('uint8');a[a[:,:,3]==0,:3]=0
    return a


def materials(im):
    a=np.array(im);v=a[:,:,:3].astype(float);r,g,b=[v[:,:,k] for k in range(3)];l=v@Y
    blue=(a[:,:,3]>128)&(b>=r+2)&(b>=g)&(g>=r)&(b-r<70)&(l>15)&(l<160)
    warm=(a[:,:,3]>128)&(r>b+2)&(r>g+.5)&(l>25)&(l<205)
    return {k:{'pixels':int(m.sum()),'medianRGB':np.median(v[m],axis=0).tolist() if m.any() else None,'medianY':float(np.median(l[m])) if m.any() else None} for k,m in [('bluegray',blue),('warm',warm)]}


records=[];all_errors=[]
for resource,spec in manifest['clips'].items():
    # NE is being replaced; it uses a separate high-resolution reduction pipeline.
    if resource.endswith('_ne') and resource.startswith('MovementFerry'):continue
    ap=resource.startswith('ActionPack04/')
    files=sorted((HERE/'candidates'/resource).glob('frame_*.png'))
    errors=[];clipped=0;changed_alpha=0;stats=[];frame_hashes=[]
    if len(files)!=spec['count']:errors.append('count mismatch')
    for i,p in enumerate(files):
        if ap or resource!='MovementFerry/run_nw':source=HERE/'before-runtime'/resource/p.name
        else:source=ROOT/spec['source']/'normalized'/f"{spec['sourceFrames'][i]:04d}.png"
        original=Image.open(source).convert('RGBA')
        placed,before=resized(original,116/128) if ap else (original,int((np.array(original)[:,:,3]>0).sum()))
        expected=mapping(placed,spec['colourTransform'])
        actual=Image.open(p).convert('RGBA');aa=np.array(actual)
        if actual.size!=(256,160):errors.append(p.name+' dimensions')
        if not np.array_equal(expected,aa):errors.append(p.name+' per-clip mapping mismatch')
        if not np.array_equal(np.array(placed)[:,:,3],aa[:,:,3]):changed_alpha+=1
        clipped+=before-int((np.array(placed)[:,:,3]>0).sum())
        frame_hashes.append(hashlib.sha256(p.read_bytes()).hexdigest())
        if i<3:stats.append({'frame':i,'beforeBbox':original.getbbox(),'scaledBbox':placed.getbbox(),'candidateBbox':actual.getbbox(),'beforeMaterials':materials(original),'candidateMaterials':materials(actual)})
    row={'resource':resource,'count':len(files),'declaredCount':spec['count'],'fixedScale':116/128 if ap else 1,
        'sameColourTransformVerifiedAllFrames':not errors,'alphaChangedBeyondFixedTransformFrames':changed_alpha,
        'opaquePixelsClippedByFixedScale':clipped,'errors':errors,'firstThree':stats,
        'candidateFrameSetSha256':hashlib.sha256(''.join(frame_hashes).encode()).hexdigest()}
    records.append(row);all_errors.extend(resource+': '+e for e in errors)

result={'author':'Shen Hanyang','candidateManifestSha256':hashlib.sha256(manifest_bytes).hexdigest(),
    'candidateManifestUnchangedDuringAudit':manifest_bytes==manifest_path.read_bytes(),
    'formalAssetsModified':False,'neMovementExcludedInProgress':True,
    'verifiedClips':len(records),'verifiedFrames':sum(r['count'] for r in records),'errors':all_errors,
    'records':records,
    'limit':'Exact fixed mapping verifies no per-frame parameter fitting or frame reordering; it does not prove perceptually flicker-free playback or semantic metal/cloth separation.'}
(OUT/'per-clip-candidate-audit.json').write_text(json.dumps(result,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
print(json.dumps({k:v for k,v in result.items() if k not in ['records','limit']}))

# Three time samples per AP clip, preserving native scale, for manual material/pose review.
apmanifest=json.loads((HERE/'before-runtime/ActionPack04/manifest.json').read_text())
for action in ['interact','death','rend','whirl']:
    clips=[c for c in apmanifest['clips'] if c['action']==action]
    sheet=Image.new('RGB',(4*256,2*540),(31,41,49));draw=ImageDraw.Draw(sheet)
    for i,c in enumerate(clips):
        start=c['startFrame'];middle=c['contactFrame'] if c['contactFrame']>=0 else (60 if action=='death' else 48)
        end=c['count']-1
        for j,f in enumerate([start,middle,end]):
            im=Image.open(HERE/'candidates'/c['resource']/f'frame_{f:04d}.png').convert('RGBA')
            x=i%4*256;y=i//4*540+j*180
            draw.text((x+4,y+3),f"{action}_{c['direction']} frame {f}",fill='white')
            sheet.paste(im,(x,y+20),im)
    sheet.save(OUT/f'candidate-{action}-three-samples.png')
