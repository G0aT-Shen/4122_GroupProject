"""Normalize generated layers, register their pixels, slice tiles and validate alpha/palette.

Semantic artwork is created with image_gen, never drawn or repainted here.
Registration is a measured affine transform; sampling is nearest-neighbour only.
"""
from pathlib import Path
import json, math
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/entrance_tilemap48'
OUT = ROOT / 'Assets/_Project/Art/Environment/EntranceTilemap48'
SIZE = (1648, 1056)
PPU = 48
HEX = ['0E1420','1C2637','2E3B4E','4A6070','3E6B5E','D9D2C0',
       'C9A86A','E8933C','8C3B3B','F2C879','6B4A78','C4306B',
       '16232D','253747','394E58','62717B','899093','A9A899',
       '6B6849','8D754F','AB875A','735F47','284C4B','4A5140']
COLORS = [tuple(bytes.fromhex(h)) for h in HEX]
palette = Image.new('P', (1,1))
palette.putpalette([v for c in COLORS for v in c] + list(COLORS[0]) * (256-len(COLORS)))

def limited(im):
    alpha = im.getchannel('A').point(lambda v: 255 if v >=128 else 0)
    im = im.convert('RGB').quantize(palette=palette,dither=Image.Dither.NONE).convert('RGBA')
    im.putalpha(alpha)
    return im

def registered(im, matrix):
    transform = np.eye(3); transform[:2] = matrix
    scale = np.diag([SIZE[0]/1280, SIZE[1]/820, 1])
    inverse = np.linalg.inv(scale @ transform)
    return im.transform(SIZE, Image.Transform.AFFINE, tuple(inverse[:2].ravel()),
                        resample=Image.Resampling.NEAREST, fillcolor=(0,0,0,0))

def blob_masks():
    # N,NE,E,SE,S,SW,W,NW. A diagonal exists only with both adjacent cardinals.
    return [m for m in range(256) if all(not(m&(1<<d)) or
            (m&(1<<a) and m&(1<<b)) for d,a,b in [(1,0,2),(3,2,4),(5,4,6),(7,6,0)])]

def main():
    OUT.mkdir(parents=True,exist_ok=True)
    registration=json.loads((SOURCE/'registration.json').read_text())
    base=np.vstack([registration['plate_to_logical']['matrix'],[0,0,1]])
    layers={}; manifest={'canvasPx':list(SIZE),'pixelsPerUnit':PPU,'logicalCanvasPx':[1280,820],
        'logicalArtScale':.4292683,'palette':['#'+h for h in HEX],
        'source':'built-in image_gen; original layers retained under gdd/design/art/source/entrance_tilemap48',
        'normalization':'measured affine registration, nearest sampling, 12 Art Bible anchors plus 12 material ramp colors (24 total), binary alpha',
        'layers':{},'occluders':[],'terrain':{},'status':'Entrance reconstruction; not a completion claim for the other seven rooms'}
    for name in ['ground','architecture','props','foreground']:
        source=Image.open(SOURCE/'generated'/f'{name}.png').convert('RGBA')
        relative=np.vstack([registration[name]['matrix'],[0,0,1]])
        im=limited(registered(source,(base@relative)[:2]));layers[name]=im
        im.save(OUT/f'{name}.png')
        manifest['layers'][name]={'sourceSize':list(source.size),'rgbaColors':len(im.getcolors(SIZE[0]*SIZE[1]))}
    composite=layers['ground'].copy()
    for name in ['architecture','props','foreground']: composite=Image.alpha_composite(composite,layers[name])
    composite.save(OUT/'composite.png')
    # Tilemap atlas: padding is transparent, and is excluded from artwork/camera bounds.
    cols=math.ceil(SIZE[0]/48);rows=math.ceil(SIZE[1]/48)
    atlas=Image.new('RGBA',(cols*48,rows*48));atlas.paste(layers['ground'],(0,0))
    atlas.save(OUT/'ground_tiles.png')
    manifest['groundGrid']={'columns':cols,'rows':rows,'tileSizePx':48,'cellSizeWorld':1,'paddingRightPx':cols*48-SIZE[0]}
    # Separate registered foreground into three chunks; cargo/statue/gate parts retain foot sorting.
    parts=[('front_west','foreground',(0,397,640,820),757,True),
           ('front_gate','foreground',(640,490,925,820),750,True),
           ('front_east','foreground',(925,400,1280,820),610,True),
           ('rear_gate_pier','architecture',(928,235,991,435),417,False),
           ('west_statue','architecture',(500,205,563,311),293,False),
           ('west_cargo','props',(190,400,305,505),480,False),
           ('east_cargo','props',(1020,449,1110,532),505,False)]
    for name,layer,rect,foot,fixed in parts:
        box=tuple(round(v*SIZE[i%2]/[1280,820][i%2]) for i,v in enumerate(rect))
        im=layers[layer].crop(box)
        im.save(OUT/(name+'.png'))
        manifest['occluders'].append({'asset':name,'logicalRect':list(rect),'pixelRect':list(box),'pixel':[(rect[0]+rect[2])/2,(rect[1]+rect[3])/2],
                                     'footY':foot,'fixed':fixed,'sourceLayer':layer})
    # Remove the opaque copies from behind the independently fading occluders.
    for name in ['architecture','props']:
        im=layers[name].copy();a=im.getchannel('A');draw=ImageDraw.Draw(a)
        for _,layer,rect,_,_ in parts:
            if layer!=name:continue
            box=tuple(round(v*SIZE[i%2]/[1280,820][i%2]) for i,v in enumerate(rect))
            draw.rectangle((box[0],box[1],box[2]-1,box[3]-1),fill=0)
        im.putalpha(a);im.save(OUT/(name+'_base.png'))
    # Independent generated flat material states; original full-resolution sheet is retained.
    state_sheet=Image.open(SOURCE/'generated/material_states.png').convert('RGBA')
    cell_w=state_sheet.width//3;cell_h=state_sheet.height//2
    state_preview=Image.new('RGBA',(144,96))
    masks=blob_masks();assert len(masks)==47
    terrain_dir=OUT/'Terrain';terrain_dir.mkdir(exist_ok=True)
    for column,family in enumerate(['stone','water','timber']):
        states={}
        for row,label in enumerate(['wet','broken']):
            box=(column*cell_w,row*cell_h,(column+1)*cell_w,(row+1)*cell_h)
            tile=limited(state_sheet.crop(box).resize((48,48),Image.Resampling.NEAREST))
            arr=np.array(tile);arr[-1]=arr[0];arr[:,-1]=arr[:,0];tile=Image.fromarray(arr)
            states[label]=tile;tile.save(terrain_dir/f'{family}_{label}.png')
            state_preview.paste(tile,(column*48,row*48))
        samples=[]
        for index in range(4):
            arr=np.roll(np.array(states['wet']),(index*5,index*7),axis=(0,1))
            # Equal outer rows/columns make seamless texture repeats. No interpolation.
            arr[-1]=arr[0];arr[:,-1]=arr[:,0];tile=Image.fromarray(arr)
            samples.append(tile);tile.save(terrain_dir/f'{family}_surface_{index}.png')
        for mask in masks:
            tile=samples[mask%4].copy();alpha=Image.new('L',(48,48),255);d=ImageDraw.Draw(alpha)
            n,e,s,w=[bool(mask&(1<<i)) for i in [0,2,4,6]]
            if not n:d.rectangle((0,0,47,5),fill=0)
            if not e:d.rectangle((42,0,47,47),fill=0)
            if not s:d.rectangle((0,42,47,47),fill=0)
            if not w:d.rectangle((0,0,5,47),fill=0)
            for diagonal,a,b,box in [(1,n,e,(42,0,47,5)),(3,e,s,(42,42,47,47)),(5,s,w,(0,42,5,47)),(7,w,n,(0,0,5,5))]:
                if a and b and not(mask&(1<<diagonal)):d.rectangle(box,fill=0)
            tile.putalpha(alpha);tile.save(terrain_dir/f'{family}_blob_{mask:03d}.png')
        repeat=Image.new('RGBA',(144,144))
        for yy in range(3):
            for xx in range(3):repeat.paste(samples[0],(xx*48,yy*48))
        repeat.save(terrain_dir/f'{family}_repeat_3x3.png')
        manifest['terrain'][family]={'blobMasks':masks,'surfaceVariants':4,'surfaceVariation':'Four deterministic phase offsets of the wet material',
            'damageStates':['wet','broken'],'stateStatus':'Distinct generated wet and broken artwork; human art acceptance pending',
            'sourceSheet':'generated/material_states.png','sourceColumn':column,'sourceTilePixels':[cell_w,cell_h]}
    state_preview.save(OUT/'material_states_preview.png')
    sample=SOURCE.parent/'entrance_ppu48_sample';sample.mkdir(exist_ok=True)
    sample_box=(1230,575,1422,767)
    for name,im in layers.items():im.crop(sample_box).save(sample/(name+'.png'))
    composite.crop(sample_box).save(sample/'composite.png')
    manifest['sample192']={'pixelRect':list(sample_box),'sourceFolder':'gdd/design/art/source/entrance_ppu48_sample'}
    (OUT/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
    print(json.dumps({'canvas':SIZE,'paletteColors':len(COLORS),'grid':[cols,rows], 'blobTilesPerFamily':len(masks),
                      'registrationInliers':registration['plate_to_logical']['inliers']},ensure_ascii=False))

if __name__=='__main__':main()
