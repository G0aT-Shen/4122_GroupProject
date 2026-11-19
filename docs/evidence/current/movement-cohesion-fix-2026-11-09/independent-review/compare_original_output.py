"""Audit source pixels against pre-cohesion output; evidence writes only. Shen Hanyang."""
from pathlib import Path
import importlib.util
import json
import hashlib
import subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT=Path('E:/4122Game/4122_GroupProject')
OUT=Path(__file__).resolve().parent
PROD=ROOT/'gdd/design/art/source/movement_ferry_redo_2026_11_09'
IDENT=PROD/'identity_correction_2026_11_09'
FF=ROOT/'tmp/movement-ferry-review-20261108/deps/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
records=[]
samples=[]


def sha(p): return hashlib.sha256(p.read_bytes()).hexdigest()


def place(im,scale,anchor):
    scaled=im.resize((round(im.width*scale),round(im.height*scale)),Image.Resampling.NEAREST)
    canvas=Image.new('RGBA',(256,160))
    canvas.alpha_composite(scaled,(round(128-anchor[0]*scale),round(132-anchor[1]*scale)))
    return canvas


def audit(label,rawpath,normalized,scale,anchor,kind):
    rgb=np.array(Image.open(rawpath).convert('RGB'))
    source=rgb.copy()
    r,g,b=[rgb[:,:,k].astype(float) for k in range(3)]
    if kind=='white':
        bg=np.min(rgb,axis=2)>210
        alpha=np.where(bg,0,255).astype('uint8')
        row=int(np.argmax(np.count_nonzero(alpha,axis=1)))
        cols=np.flatnonzero(alpha[row])
        component=Image.fromarray(alpha).filter(ImageFilter.MaxFilter(3))
        ImageDraw.floodfill(component,(int(cols[len(cols)//2]),row),128)
        alpha[(np.array(component)!=128)&(alpha>0)]=0
    else:
        bg=(r>145)&(r-g>85)&(b-g>30) if kind=='ne-dash' else (r>140)&(r-g>75)&(b-g>30)
        alpha=np.where(bg,0,255).astype('uint8')
        spill=(r-g>(35 if kind=='ne-dash' else 30))&(b-g>8)&~bg
        spill_limit=np.maximum(rgb[:,:,1][spill],rgb[:,:,2][spill])+15 if kind=='ne-dash' else rgb[:,:,1][spill]+12
        rgb[:,:,0][spill]=np.minimum(rgb[:,:,0][spill],spill_limit)
        if kind=='ne-run':
            gs=(g-r>20)&(g-b>15)&~bg
            rgb[:,:,1][gs]=np.minimum(rgb[:,:,1][gs],np.maximum(rgb[:,:,0][gs],rgb[:,:,2][gs])+8)
    rgb[alpha==0]=0
    source[alpha==0]=0
    expected=place(Image.fromarray(np.dstack([rgb,alpha])),scale,anchor)
    rawrgb=place(Image.fromarray(np.dstack([source,alpha])),scale,anchor)
    actual=Image.open(normalized).convert('RGBA')
    ea,aa,ra=map(np.array,[expected,actual,rawrgb])
    visible=aa[:,:,3]>0
    altered=visible&np.any(aa[:,:,:3]!=ra[:,:,:3],axis=2)
    records.append({'label':label,'raw':str(rawpath.relative_to(ROOT)).replace('\\','/'),
        'normalized':str(normalized.relative_to(ROOT)).replace('\\','/'),
        'rawSha256':sha(rawpath),'normalizedSha256':sha(normalized),
        'reproducedRGBAExactly':bool(np.array_equal(ea,aa)),
        'outputOpaquePixels':int(visible.sum()),'despillChangedVisiblePixels':int(altered.sum()),
        'outputBbox':actual.getbbox(),'scale':scale,'sourceAnchor':anchor,
        'explanation':'Only alpha/nearest registration' if kind=='white' else 'Alpha/nearest registration plus eligible chroma-spill channel suppression; no global grading'})
    samples.append((label,rawrgb,actual))


for name,index in [('run-sw',30),('dash-sw',15),('run-se',51),('dash-se',24),('dash-nw',21)]:
    f=IDENT/'results'/name/'attempt-1'
    p=json.loads((f/'processing.json').read_text())
    audit(name,f/'frames'/f'{index:04d}.png',f/'normalized'/f'{index:04d}.png',p['fixedScale'],p['sourceAnchor'],'white')

f=IDENT/'results/run-ne-repair'
p=json.loads((f/'processing.json').read_text())
audit('run-ne',f/'frames/0054.png',f/'normalized/0054.png',p['fixedScale'],p['sourceAnchor'],'ne-run')
f=PROD/'results/18-H-dash-ne/attempt-2'
p=json.loads((f/'normalized-sampling.json').read_text())
audit('dash-ne',f/'frames/0024.png',f/'normalized/0024.png',p['scale'],p['sourceAnchor'],'ne-dash')

# Decode three real CA01 representative source frames; use its existing read-only render function.
spec=importlib.util.spec_from_file_location('legacy_source_renderer',ROOT/'tools/prepare_ca01_video_trial.py')
legacy=importlib.util.module_from_spec(spec)
spec.loader.exec_module(legacy)
manifest=json.loads((ROOT/'Assets/_Project/Resources/CA01VideoTrial/manifest.json').read_text())
for name in ['walk_f','attack_s','charge_release_b']:
    c=next(c for c in manifest['clips'] if c['name']==name)
    source_index=c['sourceFrames'][0]
    rawpath=OUT/f'legacy-{name}-source-{source_index:04d}.png'
    subprocess.run([str(FF),'-hide_banner','-loglevel','error','-y','-i',str(ROOT/c['source']),'-vf',f'select=eq(n\\,{source_index})','-frames:v','1',str(rawpath)],check=True)
    rgb=np.array(Image.open(rawpath).convert('RGB'))
    expected=legacy.render(rgb,c['registration'],name)
    atlas=Image.open(ROOT/'Assets/_Project/Resources'/(c['resource']+'.png')).convert('RGBA')
    actual=atlas.crop((0,0,256,160))
    records.append({'label':name,'raw':str(rawpath.relative_to(ROOT)).replace('\\','/'),
        'sourceVideo':c['source'],'sourceFrame':source_index,'rawSha256':sha(rawpath),
        'reproducedRGBAExactly':bool(np.array_equal(np.array(expected),np.array(actual))),
        'outputOpaquePixels':int((np.array(actual)[:,:,3]>0).sum()),'despillChangedVisiblePixels':0,
        'explanation':'Original decoded RGB with alpha mask and one nearest affine; no global grading'})
    samples.append((name,expected,actual))

# Present RGB with identical mask/registration so background and scale cannot hide colour causes.
sheet=Image.new('RGB',(2*1024,((len(samples)+1)//2)*360),(31,41,49))
d=ImageDraw.Draw(sheet)
for i,(name,source,actual) in enumerate(samples):
    x=i%2*1024;y=i//2*360
    for j,(label,im) in enumerate([('source RGB / same mask',source),('pre-cohesion output',actual)]):
        im=im.resize((512,320),Image.Resampling.NEAREST)
        sheet.paste(im,(x+j*512,y+28),im)
        d.text((x+j*512+4,y+5),name+' '+label,fill='white')
sheet.save(OUT/'source-rgb-vs-output.png')
(OUT/'source-output-audit.json').write_text(json.dumps({'author':'Shen Hanyang','records':records,
    'actionPack04RawSourceAvailable':False,'actionPack04SourceLimit':'Historical source root was G:/Learnings/COMP4122/Project/04_死亡交互义肢与选取; G drive is absent. Historical import copied already normalized PNGs byte-for-byte; original video not inspected.'},indent=2,ensure_ascii=False)+'\n',encoding='utf-8')
print(json.dumps([{'label':r['label'],'exact':r['reproducedRGBAExactly'],'changedRGB':r['despillChangedVisiblePixels'],'pixels':r['outputOpaquePixels']} for r in records]))
