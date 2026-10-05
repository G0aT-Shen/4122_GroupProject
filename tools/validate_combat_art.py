"""Validate output pixel constraints and agreement between layer cuts and authored gameplay feet."""
from pathlib import Path
import hashlib
import json
import numpy as np
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
ART=ROOT/'Assets/_Project/Art/Environment/CombatTilemap48'
SOURCE=ROOT/'gdd/design/art/source/combat_tilemap48'
EVIDENCE=ROOT/'docs/evidence/current/combat-tilemap-2026-10-05'

def main():
    manifest=json.loads((ART/'manifest.json').read_text(encoding='utf-8'))
    allowed={tuple(bytes.fromhex(h.lstrip('#'))) for h in manifest['palette']}
    files=list(ART.rglob('*.png'))
    for path in files:
        a=np.array(Image.open(path).convert('RGBA'))
        assert set(np.unique(a[:,:,3])) <= {0,255},path.name
        colors={tuple(c) for c in np.unique(a[a[:,:,3]>0,:3],axis=0)}
        assert colors <= allowed,path.name
    for name in ['ground','ground_tiles','architecture','architecture_base','props','props_base','foreground','composite']:
        assert Image.open(ART/(name+'.png')).size == (1920,1344),name
    config=json.loads((SOURCE/'registration.json').read_text(encoding='utf-8'))
    room=json.loads((ROOT/'Assets/_Project/Art/Levels/DrownedPortL01_25D/rooms/combat_room.json').read_text(encoding='utf-8-sig'))
    feet={(320+16*(u-v),96+8*(u+v+1)) for u,v in room['blockedCells']}
    parts={tuple(p['foot']) for p in config['parts'] if p['asset'].startswith(('pillar_','cargo_','salvage_'))}
    assert parts == feet,(parts,feet)
    foreground=Image.new('RGBA',(1920,1344))
    for part in manifest['occluders']:
        if part['sourceLayer']=='foreground':
            foreground.paste(Image.open(ART/(part['asset']+'.png')),(part['pixelRect'][0],part['pixelRect'][1]))
    assert foreground.tobytes()==Image.open(ART/'foreground.png').convert('RGBA').tobytes()
    # Recompose the exact independent runtime cuts, rather than testing only an already flattened image.
    reconstructed=Image.open(ART/'ground.png').convert('RGBA')
    if manifest.get('surfaceStamps'):
        details=Image.new('RGBA',(1920,1344))
        assert len({tuple(p['cell']) for p in manifest['surfaceStamps']})==len(manifest['surfaceStamps']), 'Overlapping cell stamps'
        for stamp in manifest['surfaceStamps']:
            image=Image.open(ART/'Decals'/(stamp['asset']+'.png')).convert('RGBA')
            x,y=stamp['cell']
            center=((x+.5)*48,1344-(y+.5)*48)
            assert stamp['centerPx']==list(center),stamp
            origin=(int(center[0]-image.width/2),int(center[1]-image.height/2))
            details.alpha_composite(image,origin)
        assert details.tobytes()==Image.open(ART/'surface_details.png').convert('RGBA').tobytes()
        occupied=np.array(details)[:,:,3]>0
        yy,xx=np.indices(occupied.shape)
        arena=np.abs(xx-960)/768+np.abs(yy-672)/384<=1
        assert not np.any(occupied & ~arena),'Decals outside arena'
        assert occupied.sum()/arena.sum()<.15, f'Surface detail coverage {occupied.sum()/arena.sum():.4f} exceeds .15 budget'
        reconstructed=Image.alpha_composite(reconstructed,details)
    for layer in ['architecture','props']:
        plane=Image.open(ART/(layer+'_base.png')).convert('RGBA')
        for part in manifest['occluders']:
            if part['sourceLayer']==layer: plane.alpha_composite(Image.open(ART/(part['asset']+'.png')).convert('RGBA'),tuple(part['pixelRect'][:2]))
        assert plane.tobytes()==Image.open(ART/(layer+'.png')).convert('RGBA').tobytes(),layer
        reconstructed=Image.alpha_composite(reconstructed,plane)
    reconstructed=Image.alpha_composite(reconstructed,foreground)
    assert reconstructed.tobytes()==Image.open(ART/'composite.png').convert('RGBA').tobytes()
    for name,expected in manifest['layoutAuthority'].items():
        path=ROOT/'Assets/_Project/Art/Levels/DrownedPortL01_25D/rooms'/name
        assert hashlib.sha256(path.read_bytes()).hexdigest()==expected,name
    closed=np.array(Image.open(ART/'gate_closed.png'))[:,:,3]
    opened=np.array(Image.open(ART/'gate_open.png'))[:,:,3]
    assert closed.sum()>opened.sum()*1.25,'gate silhouettes must differ structurally'
    result={'pngFiles':len(files),'canvas':[1920,1344],'tileCells':1120,'paletteColors':len(allowed),
        'alphaBinary':True,'sixCollisionFeetAligned':True,'foregroundCutsExact':True,
        'independentCutsRecomposeExactly':True,'layoutHashesUnchanged':True,
        'gateStateSilhouettesDistinct':True,'occluders':len(manifest['occluders'])}
    if manifest.get('surfaceStamps'):
        result['surfaceStamps']=len(manifest['surfaceStamps'])
        result['surfaceDecalFamilies']=len({p['asset'] for p in manifest['surfaceStamps']})
        result['floorDetailCoverage']=round(float(occupied.sum()/arena.sum()),4)
        result['surfaceTileCompositionExact']=True
    EVIDENCE.mkdir(parents=True,exist_ok=True)
    (EVIDENCE/'pixel-qa.json').write_text(json.dumps(result,indent=2),encoding='utf-8')
    print(json.dumps(result))

if __name__=='__main__':main()
