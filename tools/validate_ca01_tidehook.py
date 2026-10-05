"""Validate native alpha precision, import canvas, strike samples and weapon assets."""
from pathlib import Path
import io,json,zipfile,hashlib
import numpy as np
from PIL import Image,ImageDraw

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'gdd/design/art/source/chr_hushed_ca01'
OUT=ROOT/'docs/evidence/current/ca01-tidehook-2026-10-05'

def validate():
    OUT.mkdir(parents=True,exist_ok=True)
    report=dict(views=[],runtimeFrames=0,clips=0,weaponViews=0,alphaBinary=True,unclipped=True)
    old=zipfile.ZipFile(SOURCE/'alpha_repair_2026-10-05/legacy_before_recut.zip')
    reference=np.array(Image.open(ROOT/'gdd/design/art/concepts/pixel_art_character_sprite_she_2026-09-26T12-28-54.png').convert('RGBA'))
    rects={'f':(32,30,320,488),'b':(363,30,675,488),'s':(704,30,995,488)}
    preview=Image.new('RGB',(1152,1100),(230,230,217));draw=ImageDraw.Draw(preview)
    for col,d in enumerate('fbs'):
        native=Image.open(SOURCE/f'alpha_repair_2026-10-05/native_{d}.png').convert('RGBA');a=np.array(native)
        assert set(np.unique(a[:,:,3]))=={0,255}
        x,y,x2,y2=rects[d];raw=reference[y:y2,x:x2]
        assert np.array_equal(raw[:,:,:3][a[:,:,3]>0],a[:,:,:3][a[:,:,3]>0]),'Native RGB must match the original'
        assert np.count_nonzero(a[:,:,3])>65000
        before=Image.open(io.BytesIO(old.read(f'chr_hushed_idle_{d}_96x128.png'))).convert('RGBA')
        after=Image.open(SOURCE/f'chr_hushed_idle_{d}_96x128.png').convert('RGBA')
        b=np.array(before)[:,:,3];c=np.array(after)[:,:,3]
        restored=int(np.count_nonzero((b==0)&(c==255)))
        restored_hat=int(np.count_nonzero((b[8:45]==0)&(c[8:45]==255)))
        assert restored_hat>40,(d,'Hat silhouette was not restored',restored_hat)
        assert after.size==(96,128)
        report['views'].append(dict(direction=d,nativeCanvas=list(native.size),nativeOpaquePixels=int(np.count_nonzero(a[:,:,3])),restoredIdentityPixels=restored,restoredHatPixels=restored_hat,nativeRGBUnchanged=True))
        for row,im,label in [(0,before,'BEFORE / holes in dark cloth'),(1,after,'AFTER / solid hat and cloak')]:
            im=im.resize((384,512),Image.Resampling.NEAREST)
            yy=row*550;draw.text((col*384+12,yy+10),d+' / '+label,fill=(38,44,49));preview.paste(im,(col*384,yy+35),im)
    preview.save(OUT/'alpha-before-after.png')
    manifest=json.loads((ROOT/'Assets/_Project/Resources/FreeVisuals/ca01-motion.json').read_text(encoding='utf8'))
    assert manifest['ppu']==48 and manifest['strikeFrame']==6
    assert manifest['weapon']=='brass_mechanical_tide_hook'
    for clip in manifest['clips']:
        assert (clip['width'],clip['height'],clip['pivotX'],clip['pivotY'])==(256,160,.5,.175)
        atlas=Image.open(ROOT/('Assets/_Project/Resources/'+clip['resource']+'.png')).convert('RGBA')
        assert set(np.unique(np.array(atlas)[:,:,3]))=={0,255}
        frames=[]
        for i in range(clip['count']):
            x=(i%clip['columns'])*256;y=(i//clip['columns'])*160
            frame=atlas.crop((x,y,x+256,y+160));bbox=frame.getbbox()
            assert bbox and 0<bbox[0] and 0<bbox[1] and bbox[2]<256 and bbox[3]<160,(clip['name'],i,bbox)
            frames.append(frame)
        if clip['name'].startswith('attack'):
            assert frames[6].tobytes()!=frames[0].tobytes(),'Strike must be a distinct articulated pose'
        report['runtimeFrames']+=clip['count'];report['clips']+=1
    for f in (ROOT/'gdd/design/art/source/weapon_tidehook').glob('*_?.png'):
        a=np.array(Image.open(f).convert('RGBA'));assert a.shape==(96,64,4) and set(np.unique(a[:,:,3]))=={0,255}
        report['weaponViews']+=1
    assert (report['clips'],report['runtimeFrames'],report['weaponViews'])==(30,339,6)
    report['referenceSHA256']=hashlib.sha256((ROOT/'gdd/design/art/concepts/pixel_art_character_sprite_she_2026-09-26T12-28-54.png').read_bytes()).hexdigest()
    (OUT/'asset-qa.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report,ensure_ascii=False))

if __name__=='__main__':validate()
