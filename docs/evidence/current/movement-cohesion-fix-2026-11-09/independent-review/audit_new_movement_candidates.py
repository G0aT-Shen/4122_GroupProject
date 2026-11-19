"""Independent source-to-candidate checks for final NE/NW drafts. Shen Hanyang."""
from pathlib import Path
import json,hashlib
import numpy as np
from PIL import Image,ImageDraw,ImageFilter

ROOT=Path('E:/4122Game/4122_GroupProject')
HERE=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09'
OUT=Path(__file__).resolve().parent
mb=(HERE/'candidate-manifest.json').read_bytes();m=json.loads(mb);records=[]
Y=np.array([.2126,.7152,.0722])


def grade(im,sp):
    a=np.array(im);v=a[:,:,:3].astype(float);l=v@Y;cool=np.clip((v[:,:,2]-v[:,:,0]+3)/10,0,1);result=v.copy()
    for kind,w in [('cloth',cool),('warm',1-cool)]:
        delta=np.array(sp[kind]['rgbDelta'])
        for c in range(3):result[:,:,c]+=np.interp(l,sp[kind]['luma'],delta[:,c])*w
    a[:,:,:3]=np.clip(np.rint(result),0,255).astype('uint8');a[a[:,:,3]==0,:3]=0
    return Image.fromarray(a)


for name in ['run_ne','dash_ne','run_nw']:
    spec=m['clips']['MovementFerry/'+name];folder=ROOT/spec['source'];p=json.loads((folder/'processing.json').read_text())
    files=sorted((HERE/'candidates/MovementFerry'/name).glob('frame_*.png'));rows=[]
    board=Image.new('RGB',(1280,((len(files)+3)//4)*350),(31,41,49));draw=ImageDraw.Draw(board)
    for j,(path,i) in enumerate(zip(files,spec['sourceFrames'])):
        rgb=np.array(Image.open(folder/'frames'/f'{i:04d}.png').convert('RGB'))
        alpha=np.where(np.min(rgb,axis=2)>210,0,255).astype('uint8')
        row=int(np.argmax(np.count_nonzero(alpha,axis=1)));cols=np.flatnonzero(alpha[row])
        component=Image.fromarray(alpha).filter(ImageFilter.MaxFilter(3));ImageDraw.floodfill(component,(int(cols[len(cols)//2]),row),128)
        alpha[(np.array(component)!=128)&(alpha>0)]=0;rgb[alpha==0]=0
        raw=Image.fromarray(np.dstack([rgb,alpha]));s=p['fixedScale'];ax,ay=p['sourceAnchor']
        scaled=raw.resize((round(raw.width*s),round(raw.height*s)),Image.Resampling.NEAREST)
        expected=Image.new('RGBA',(256,160));expected.alpha_composite(scaled,(round(128-ax*s),round(132-ay*s)))
        normalized=Image.open(folder/'normalized'/f'{i:04d}.png').convert('RGBA')
        actual=Image.open(path).convert('RGBA');graded=grade(normalized,spec['colourTransform'])
        ea,na,aa,ga=map(np.array,[expected,normalized,actual,graded]);before=int((np.array(scaled)[:,:,3]>0).sum());after=int((ea[:,:,3]>0).sum())
        bbox=actual.getbbox();rows.append({'candidateFrame':j,'sourceFrame':i,
            'sourceRegistrationReproducedExactly':bool(np.array_equal(ea,na)),
            'fixedClipColourMappingReproducedExactly':bool(np.array_equal(aa,ga)),
            'alphaIdenticalToNormalized':bool(np.array_equal(aa[:,:,3],na[:,:,3])),
            'clippedOpaquePixels':before-after,'bbox':bbox,'sha256':hashlib.sha256(path.read_bytes()).hexdigest()})
        crop=actual.crop((48,0,208,160)).resize((320,320),Image.Resampling.NEAREST);x=j%4*320;y=j//4*350
        board.paste(crop,(x,y+25),crop);draw.text((x+4,y+5),f'{name} out{j} / raw{i}',fill='white')
    board.save(OUT/f'final-{name}-all-candidate-frames.png')
    records.append({'clip':name,'source':spec['source'],'sourceVideoSha256':p['sourceSha256'],
        'actualSourceVideoSha256':hashlib.sha256((folder/'source.mp4').read_bytes()).hexdigest(),
        'sourceFrameCount':p['nativeFrameCount'],'candidateFrameCount':len(files),'declaredFrameCount':spec['count'],
        'sourceIndices':spec['sourceFrames'],'sourceFixedScale':p['fixedScale'],'sourceAnchor':p['sourceAnchor'],
        'candidateScale':spec['scale'],'fixedFoot':spec['fixedFoot'],'frameSize':spec['frameSize'],'fps':spec['fps'],
        'rows':rows})
result={'author':'Shen Hanyang','formalAssetsModified':False,'continuousPlaybackWatched':False,
    'manifestSha256':hashlib.sha256(mb).hexdigest(),'manifestStable':mb==(HERE/'candidate-manifest.json').read_bytes(),
    'clips':records,'framesAudited':sum(r['candidateFrameCount'] for r in records)}
(OUT/'final-new-movement-candidate-audit.json').write_text(json.dumps(result,indent=2)+'\n',encoding='utf-8')
print(json.dumps({'manifestStable':result['manifestStable'],'framesAudited':result['framesAudited'],
    'clips':[{'clip':r['clip'],'count':r['candidateFrameCount'],'allRegistrationExact':all(x['sourceRegistrationReproducedExactly'] for x in r['rows']),
       'allColourExact':all(x['fixedClipColourMappingReproducedExactly'] for x in r['rows']),
       'allAlphaEqual':all(x['alphaIdenticalToNormalized'] for x in r['rows']),
       'clippedOpaquePixels':sum(x['clippedOpaquePixels'] for x in r['rows'])} for r in records]}))
