"""Export edited LibreSprite ASE timelines to the established Unity slots without re-generating artwork."""
from pathlib import Path
import argparse, json, subprocess
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[4]
SRC=ROOT/'gdd/design/art/source/chr_hushed_ca01'
DST=ROOT/'Assets/_Project/Art/Sprites/chr_hushed_ca01'

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--exe',default=r'D:\LibreSprite\libresprite.exe');parser.add_argument('--verify-only',action='store_true');args=parser.parse_args()
    spec=json.loads((SRC/'manifest.json').read_text(encoding='utf8'))
    w,h=spec['canvasWidth'],spec['canvasHeight'];report=[]
    for direction in spec['directions']:
        out=SRC/'previews'/f'libresprite_{direction}_export.png';meta=out.with_suffix('.json')
        run=subprocess.run([args.exe,'--batch',str(SRC/f'chr_hushed_{direction}.ase'),'--sheet',str(out),'--sheet-type','rows','--sheet-width',str(w*8),'--data',str(meta)],capture_output=True,text=True)
        if run.returncode or not out.exists() or not meta.exists():raise RuntimeError(run.stdout+run.stderr)
        data=json.loads(meta.read_text(encoding='utf8'));native=Image.open(out).convert('RGBA')
        items=list(data['frames'].values()) if isinstance(data['frames'],dict) else data['frames']
        clips=[c for c in spec['clips'] if c['direction']==direction]
        if len(items)!=sum(c['count'] for c in clips):raise ValueError('Timeline frame count changed; update manifest before exporting')
        sheet=Image.new('RGBA',(w*8,h*len(clips)));offset=0
        for c in clips:
            previews=[]
            for i in range(c['count']):
                item=items[offset+i];r=item['frame'];xy=item['spriteSourceSize'];im=Image.new('RGBA',(w,h))
                im.alpha_composite(native.crop((r['x'],r['y'],r['x']+r['w'],r['y']+r['h'])),(xy['x'],xy['y']))
                bbox=im.getbbox();assert bbox and 0<bbox[0] and 0<bbox[1] and bbox[2]<w and bbox[3]<h,(c['name'],i,bbox)
                assert set(np.unique(np.array(im)[:,:,3]))<={0,255}
                path=SRC/'frames'/(c['frames'][i]+'.png')
                if args.verify_only:
                    a=np.array(im);b=np.array(Image.open(path).convert('RGBA'))
                    # RGB under transparent pixels has no visible meaning.
                    assert np.array_equal(a[:,:,3],b[:,:,3]) and np.array_equal(a[a[:,:,3]>0],b[b[:,:,3]>0]),(c['name'],i,'ASE round-trip mismatch')
                else:im.save(path)
                sheet.alpha_composite(im,(i*w,c['row']*h))
                bg=Image.new('RGB',(w,h),(22,29,40));bg.paste(im,(0,0),im);previews.append(bg.resize((w*3,h*3),Image.Resampling.NEAREST))
            offset+=c['count']
            if not args.verify_only:
                if not c['loop']:previews += [previews[-1]]*3
                previews[0].save(SRC/'gifs'/('chr_hushed_'+c['name']+'.gif'),save_all=True,append_images=previews[1:],loop=0,duration=round(1000/c['fps']/10)*10,disposal=2,optimize=False)
        if not args.verify_only:sheet.save(DST/f'chr_hushed_{direction}.png')
        report.append({'direction':direction,'frames':offset,'nativeAseRoundtrip':'pass','alpha':'binary','clipping':'none'})
    (SRC/'ase_roundtrip_validation.json').write_text(json.dumps(report,indent=2),encoding='utf8');print(json.dumps(report,indent=2))

if __name__=='__main__':main()
