"""Register and package generated low-noise art; no semantic artwork is painted here."""
from pathlib import Path
import json
import hashlib
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/combat_tilemap48'
OUT = ROOT / 'Assets/_Project/Art/Environment/CombatTilemap48'
SIZE = (1920, 1344)
HEX = ['0E1420','1C2637','2E3B4E','4A6070','3E6B5E','D9D2C0',
       'C9A86A','E8933C','8C3B3B','F2C879','6B4A78','C4306B',
       '16232D','253747','394E58','62717B','899093','A9A899',
       '6B6849','8D754F','AB875A','735F47','284C4B','4A5140']
COLORS = [tuple(bytes.fromhex(c)) for c in HEX]
PALETTE = Image.new('P', (1, 1))
PALETTE.putpalette([v for c in COLORS for v in c]+list(COLORS[0])*(256-len(COLORS)))

def limited(im):
    alpha = im.getchannel('A').point(lambda v: 255 if v >= 160 else 0)
    out = im.convert('RGB').quantize(palette=PALETTE, dither=Image.Dither.NONE).convert('RGBA')
    out.putalpha(alpha)
    return out

def affine(source, target):
    a = np.column_stack([np.array(source, dtype=float), np.ones(len(source))])
    m = np.linalg.lstsq(a, np.array(target, dtype=float), rcond=None)[0].T
    return np.vstack([m, [0,0,1]])

def registered(im, matrix, opaque=False):
    inverse = np.linalg.inv(matrix)
    return im.transform(SIZE, Image.Transform.AFFINE, tuple(inverse[:2].ravel()),
                        resample=Image.Resampling.NEAREST, fillcolor=(14,20,32,255) if opaque else (0,0,0,0))

def registered_walls(im, spec):
    out = Image.new('RGBA', SIZE)
    anchors = list(zip(spec['sourcePoints'],spec['targetPoints']))
    matrices = []
    hs = spec['heightScale']
    for index, ((s0,t0),(s1,t1)) in enumerate(zip(anchors,anchors[1:])):
        xs = (t1[0]-t0[0])/(s1[0]-s0[0])
        source_slope = (s1[1]-s0[1])/(s1[0]-s0[0])
        target_slope = (t1[1]-t0[1])/(t1[0]-t0[0])
        shear = target_slope*xs - hs*source_slope
        matrix = np.array([[xs,0,t0[0]-xs*s0[0]],
                           [shear,hs,t0[1]-shear*s0[0]-hs*s0[1]], [0,0,1]])
        left = 0 if index == 0 else round(t0[0])
        right = SIZE[0] if index == len(anchors)-2 else round(t1[0])
        piece = registered(im,matrix).crop((left,0,right,SIZE[1]))
        out.alpha_composite(piece,(left,0));matrices.append(matrix[:2].tolist())
    spec['piecewiseMatrices'] = matrices
    return out

def main():
    OUT.mkdir(parents=True, exist_ok=True)
    config = json.loads((SOURCE/'registration.json').read_text(encoding='utf-8'))
    layers = {}
    for name in ['ground', 'architecture', 'foreground']:
        spec = config[name]
        im = Image.open(SOURCE/'generated'/spec['file']).convert('RGBA')
        if 'heightScale' in spec:
            layers[name] = limited(registered_walls(im,spec))
        else:
            matrix = affine(spec['sourcePoints'], spec['targetPoints'])
            spec['matrix'] = matrix[:2].tolist()
            layers[name] = limited(registered(im, matrix, name == 'ground'))
    layers['props'] = Image.new('RGBA', SIZE)
    base_layers = {name: layers[name].copy() for name in ['architecture','props']}
    cuts = []
    placed = {}
    for part in config['parts']:
        im = limited(Image.open(SOURCE/'generated'/part['file']).convert('RGBA').crop(tuple(part['sourceRect'])))
        bbox = im.getchannel('A').getbbox()
        assert bbox, part['asset']
        im = im.crop(bbox)
        im = im.resize((round(im.width*part['height']/im.height), part['height']), Image.Resampling.NEAREST)
        # Foot is a measured point within the component's base, not its transparent canvas.
        point = part['foot']
        foot = part.get('footRatio', [0.5, 0.88])
        origin = [round(point[0]*3-im.width*foot[0]), round(point[1]*3-im.height*foot[1])]
        full = Image.new('RGBA', SIZE)
        full.alpha_composite(im, tuple(origin))
        layers[part['layer']] = Image.alpha_composite(layers[part['layer']], full)
        if not part.get('occluder', True):
            base_layers[part['layer']] = Image.alpha_composite(base_layers[part['layer']], full)
        if part.get('occluder', True):
            rect = [origin[0], origin[1], origin[0]+im.width, origin[1]+im.height]
            im.save(OUT/(part['asset']+'.png'))
            cuts.append({'asset':part['asset'], 'pixelRect':rect, 'footY':point[1], 'fixed':False, 'sourceLayer':part['layer']})
            placed[part['asset']] = full
    # Partition the foreground without omitting or overlapping a single source pixel.
    for index, (left, right) in enumerate([(0,720),(720,1200),(1200,1920)]):
        box = (left,0,right,SIZE[1]); name = f'front_{index}'
        im = layers['foreground'].crop(box); im.save(OUT/(name+'.png'))
        cuts.append({'asset':name,'pixelRect':list(box),'footY':352,'fixed':True,'sourceLayer':'foreground'})
    for name, im in layers.items():
        im.save(OUT/(name+'.png'))
    for name in ['architecture','props']:
        # Clean wall-only artwork remains behind pillars; the pillars themselves have no duplicate.
        base_layers[name].save(OUT/(name+'_base.png'))
    composite = layers['ground'].copy()
    for name in ['architecture','props','foreground']: composite = Image.alpha_composite(composite,layers[name])
    composite.save(OUT/'composite.png')
    layers['ground'].save(OUT/'ground_tiles.png')
    # Gate states retain a shared canvas, pivot and extent; alpha spaces between bars remain clear.
    sheet = limited(Image.open(SOURCE/'generated/gates.png').convert('RGBA'))
    for index, name in enumerate(['gate_closed','gate_open']):
        rect = config['gates']['sourceRects'][index]
        cell = sheet.crop(tuple(rect))
        cell = cell.crop(cell.getchannel('A').getbbox())
        cell = cell.resize((112,176), Image.Resampling.NEAREST)
        out = Image.new('RGBA',(128,192)); out.alpha_composite(cell,(8,0));out.save(OUT/(name+'.png'))
    manifest = {'canvasPx':list(SIZE),'logicalCanvasPx':[640,448],'pixelsPerUnit':48,
        'palette':['#'+c for c in HEX],'groundGrid':{'columns':40,'rows':28,'tileSizePx':48,'cellSizeWorld':1},
        'source':'built-in image_gen; low-noise redesign requested by user; original drafts and prompts retained',
        'normalization':'measured affine registration and per-component foot alignment; nearest sampling,24 shared colors,no dither,binary alpha',
        'terrainLibrary':'Assets/_Project/Art/Environment/EntranceTilemap48/Tiles; stone/water/timber47-rules and6states shared',
        'occluders':cuts,'gate':{'doorLogicalPixel':[448,160],'states':['gate_closed','gate_open'],'opens':'after combat reward confirmed'},
        'layoutAuthority':{},'status':'Playable combat artwork rebuild; formal ENV acceptance pending'}
    for name in ['combat_room.json','combat_collision.csv']:
        path = ROOT/'Assets/_Project/Art/Levels/DrownedPortL01_25D/rooms'/name
        manifest['layoutAuthority'][name] = hashlib.sha256(path.read_bytes()).hexdigest()
    (OUT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    (SOURCE/'registration.json').write_text(json.dumps(config,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'canvas':SIZE,'tiles':1120,'occluders':len(cuts),'palette':len(HEX)}))

def finalize():
    """Package the native LibreSprite cleanup into the atlas and current review composite."""
    ground = Image.open(OUT/'ground.png').convert('RGBA')
    ground.save(OUT/'ground_tiles.png'); ground.save(SOURCE/'native_ground.png')
    composite = ground.copy()
    manifest=json.loads((OUT/'manifest.json').read_text(encoding='utf-8'))
    if manifest.get('surfaceStamps'):
        composite=Image.alpha_composite(composite,Image.open(OUT/'surface_details.png').convert('RGBA'))
    for name in ['architecture','props','foreground']:
        composite = Image.alpha_composite(composite,Image.open(OUT/(name+'.png')).convert('RGBA'))
    composite.save(OUT/'composite.png')
    raw=ROOT/'docs/evidence/current/combat-tilemap-2026-10-05/native-floor-cleanup.json'
    response=json.loads(raw.read_text(encoding='utf-8'))
    payload=json.loads(response['content'][0]['text'])
    manifest['nativePixelCleanup']=json.loads(payload['stdout'].splitlines()[-1])
    (OUT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps(manifest['nativePixelCleanup']))

if __name__ == '__main__':
    import sys
    finalize() if '--finalize' in sys.argv else main()
