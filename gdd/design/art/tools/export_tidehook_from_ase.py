"""Export edited current tide-hook ASE timelines without regenerating source artwork."""
from pathlib import Path
import argparse,json,subprocess,os,math
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[4]
SOURCE=ROOT/'gdd/design/art/source/chr_hushed_ca01'
MANIFEST=ROOT/'Assets/_Project/Resources/FreeVisuals/ca01-motion.json'

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--exe',default='D:/LibreSprite/libresprite.exe')
    parser.add_argument('--verify-only',action='store_true')
    args=parser.parse_args()
    spec=json.loads(MANIFEST.read_text(encoding='utf8'))
    assert spec['weapon']=='brass_mechanical_tide_hook'
    temp=ROOT/'Temp/CSharpConsole/AgentScratch/tidehook-native-export';temp.mkdir(parents=True,exist_ok=True)
    report=[]
    for direction in 'fbs':
        output=temp/f'{direction}.png';metadata=temp/f'{direction}.json'
        command=[args.exe,'--batch','--list-tags',str(SOURCE/f'ca01_tidehook_{direction}.ase'),'--sheet',str(output),'--sheet-type','rows','--sheet-width','2048','--data',str(metadata)]
        result=subprocess.run(command,capture_output=True,text=True,creationflags=subprocess.CREATE_NO_WINDOW if os.name=='nt' else 0)
        if result.returncode or not output.exists() or not metadata.exists():raise RuntimeError(result.stdout+result.stderr)
        data=json.loads(metadata.read_text(encoding='utf8'))
        items=list(data['frames'].values()) if isinstance(data['frames'],dict) else data['frames']
        clips=[c for c in spec['clips'] if c['name'].endswith('_'+direction)]
        assert len(items)==sum(c['count'] for c in clips),'Timeline changed; update the manifest before exporting'
        tags={t['name']:t for t in data['meta']['frameTags']}
        native=Image.open(output).convert('RGBA');offset=0
        for clip in clips:
            assert tags[clip['name']]['from']==offset and tags[clip['name']]['to']==offset+clip['count']-1,'Keep tag ranges aligned with manifest'
            w,h=clip['width'],clip['height'];columns=clip['columns']
            atlas=Image.new('RGBA',(w*columns,h*math.ceil(clip['count']/columns)))
            target=ROOT/('Assets/_Project/Resources/'+clip['resource']+'.png')
            before=Image.open(target).convert('RGBA') if args.verify_only else None
            for i in range(clip['count']):
                item=items[offset+i];r=item['frame'];xy=item['spriteSourceSize']
                frame=Image.new('RGBA',(w,h));frame.alpha_composite(native.crop((r['x'],r['y'],r['x']+r['w'],r['y']+r['h'])),(xy['x'],xy['y']))
                a=np.array(frame);bbox=frame.getbbox()
                assert bbox and 0<bbox[0] and 0<bbox[1] and bbox[2]<w and bbox[3]<h,(clip['name'],i,'clipped')
                assert set(np.unique(a[:,:,3]))<={0,255},(clip['name'],i,'soft alpha')
                x=(i%columns)*w;y=(i//columns)*h
                if before is not None:
                    b=np.array(before.crop((x,y,x+w,y+h)))
                    assert np.array_equal(a[:,:,3],b[:,:,3]) and np.array_equal(a[a[:,:,3]>0],b[b[:,:,3]>0]),(clip['name'],i,'native roundtrip mismatch')
                atlas.alpha_composite(frame,(x,y))
            offset+=clip['count']
            if not args.verify_only:atlas.save(target)
        report.append(dict(direction=direction,frames=offset,nativeAseRoundtrip='pass',alpha='binary',clipping='none'))
    destination=ROOT/'docs/evidence/current/ca01-tidehook-2026-10-05/native-all-directions-export-qa.json'
    destination.parent.mkdir(parents=True,exist_ok=True);destination.write_text(json.dumps(report,indent=2),encoding='utf8')
    print(json.dumps(report))

if __name__=='__main__':main()
