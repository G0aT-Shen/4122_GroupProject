"""Three real conservative LUT specimens; writes only this evidence directory. Shen Hanyang."""
from pathlib import Path
import json,hashlib
import numpy as np
from PIL import Image,ImageDraw
from fixed_material_lut import make_lut,apply_lut

ROOT=Path('E:/4122Game/4122_GroupProject')
HERE=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/cohesion_fix_2026_11_09'
OUT=Path(__file__).resolve().parent
REFERENCE=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09/identity_correction_2026_11_09/references'
SPECS={
 'interact_s':{'metal':[(153,75,165,105)],'cloth':[(114,78,147,113),(113,23,150,42),(115,64,141,74)],'target':'legacy-walk_f-frame-0.png','targetROI':[(143,66,158,116)],'samples':[0,48,120]},
 'death_n':{'metal':[(98,74,108,96)],'cloth':[(112,79,143,110),(110,23,148,43),(113,54,142,65)],'target':'legacy-walk_b-frame-0.png','targetROI':[(96,74,109,106)],'samples':[0,60,120]},
 'whirl_sw':{'metal':[(148,75,160,106)],'cloth':[(111,79,141,110),(108,24,145,41),(116,62,139,74)],'target':'legacy-walk_f-frame-0.png','targetROI':[(143,66,158,116)],'samples':[41,46,120]},
}

records=[]
for name,sp in SPECS.items():
    folder=HERE/'candidates/ActionPack04'/name
    standing=[Image.open(folder/f'frame_{i:04d}.png').convert('RGBA') for i in range(3)]
    target=Image.open(REFERENCE/sp['target']).convert('RGBA')
    lut=make_lut(standing,sp['metal'],sp['cloth'],target,sp['targetROI'])
    lut['inputStage']='cohesion per-clip colour/scale candidate; not the original AP source'
    lut['targetReference']=sp['target']
    (OUT/f'{name}-fixed-metal-lut.json').write_text(json.dumps(lut,indent=2)+'\n',encoding='utf-8')
    results=[]
    # All frames are checked with the same LUT; only three representatives are saved.
    for p in sorted(folder.glob('frame_*.png')):
        before=Image.open(p).convert('RGBA');after=apply_lut(before,lut)
        b,a=np.array(before),np.array(after);changed=np.any(b[:,:,:3]!=a[:,:,:3],axis=2)&(b[:,:,3]>0)
        alpha_equal=bool(np.array_equal(b[:,:,3],a[:,:,3]))
        results.append({'frame':int(p.stem.split('_')[1]),'changedPixels':int(changed.sum()),'alphaIdentical':alpha_equal})
        if int(p.stem.split('_')[1]) in sp['samples']:
            after.save(OUT/f'lut-trial-{name}-{p.name}')
    sheet=Image.new('RGB',(1536,3*500),(31,41,49));draw=ImageDraw.Draw(sheet)
    for row,f in enumerate(sp['samples']):
        before=Image.open(folder/f'frame_{f:04d}.png').convert('RGBA');after=apply_lut(before,lut)
        a,b=np.array(after),np.array(before);change=np.any(a[:,:,:3]!=b[:,:,:3],axis=2)&(b[:,:,3]>0)
        marker=b.copy();marker[change,:3]=[255,60,150]
        for col,(label,im) in enumerate([('before fixed fit',before),('after fixed material LUT',after),('changed pixels / pink',Image.fromarray(marker))]):
            crop=im.crop((64,8,192,160)).resize((384,456),Image.Resampling.NEAREST)
            sheet.paste(crop,(col*512+64,row*500+28),crop);draw.text((col*512+5,row*500+5),f'{name} {f} / '+label,fill='white')
    sheet.save(OUT/f'{name}-fixed-metal-lut-trial.png')
    # Explicitly show standing training ROIs; these do not become runtime masks.
    im=standing[0].copy();board=Image.new('RGB',(768,480),(31,41,49));large=im.resize((768,480),Image.Resampling.NEAREST);board.paste(large,(0,0),large);d=ImageDraw.Draw(board)
    for label,rects,color in [('metal',sp['metal'],'orange'),('protected cloth',sp['cloth'],'cyan')]:
        for rect in rects:
            d.rectangle(tuple(v*3 for v in rect),outline=color,width=2);d.text((rect[0]*3,rect[1]*3-12),label,fill=color)
    board.save(OUT/f'{name}-lut-standing-rois.png')
    records.append({'clip':name,'lutFile':f'{name}-fixed-metal-lut.json','mappedBins':lut['mappedBinCount'],
        'overlapFraction':lut['metalSampleClothOverlapFraction'],'framesChecked':len(results),
        'allAlphaIdentical':all(r['alphaIdentical'] for r in results),
        'changedPixelRange':[min(r['changedPixels'] for r in results),max(r['changedPixels'] for r in results)],
        'sampleFramesSaved':sp['samples'],'frames':results})
(OUT/'fixed-metal-lut-experiment.json').write_text(json.dumps({'author':'Shen Hanyang','formalAssetsModified':False,
    'trialOnly':True,'records':records},indent=2)+'\n',encoding='utf-8')
print(json.dumps([{k:v for k,v in r.items() if k!='frames'} for r in records]))
