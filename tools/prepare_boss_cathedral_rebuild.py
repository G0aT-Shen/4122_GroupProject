"""Package image_gen cathedral layers; only resize, alpha masks, crops and registration.
Development record: Shen Hanyang, 2026-10-25.
"""
from pathlib import Path
import hashlib
import json
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/boss_cathedral_rebuild_2026_10_25'
ART = ROOT / 'Assets/_Project/Art/Environment/RoomExpansion48'
ROOM = 'boss_01_drowned_cathedral'
SIZE = (2496, 1632)

def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def polygon(points):
    mask = Image.new('L', SIZE)
    ImageDraw.Draw(mask).polygon([(round(x*SIZE[0]/1551),round(y*SIZE[1]/1014)) for x,y in points], fill=255)
    return mask

def package():
    # Latest user direction: retain the selected NEW plate, including its existing pipes.
    # Source pixels form every visible layer; generated hidden floor is exposed only by fades.
    plate=Image.open(SOURCE/'plate-v2.png').convert('RGBA').resize(SIZE,Image.Resampling.NEAREST)
    scene=plate.copy()
    patch=Image.open(SOURCE/'wall-window-patch.png').convert('RGBA').resize(SIZE,Image.Resampling.NEAREST)
    patch_mask=polygon([(1041,309),(1116,309),(1116,364),(1041,364)])
    scene=Image.composite(patch,scene,patch_mask)
    scene.putalpha(255)
    lamp_points=[(1076,264),(1082,264),(1083,274),(1090,276),(1090,299),(1085,304),(1082,313),(1076,314),(1074,306),(1069,300),(1068,276),(1074,273)]
    lamp_mask=polygon(lamp_points)
    scene=Image.composite(plate,scene,lamp_mask)
    hidden=Image.open(SOURCE/'ground-clean-v2.png').convert('RGBA').resize(SIZE,Image.Resampling.NEAREST)
    shape=Image.open(SOURCE/'objects-v2.png').convert('RGBA').getchannel('A')
    shape=shape.point(lambda v:255 if v>=128 else 0).filter(ImageFilter.MaxFilter(5)).resize(SIZE,Image.Resampling.NEAREST)
    shape=ImageChops.lighter(shape,lamp_mask)
    ground=Image.composite(hidden,scene,shape)
    ground=Image.composite(patch,ground,lamp_mask); ground.putalpha(255)
    overlay=scene.copy(); overlay.putalpha(shape)
    pixels=np.array(overlay); pixels[pixels[:,:,3]==0]=0
    overlay=Image.fromarray(pixels)
    regions = [
        ('north_column', [(671,248),(735,248),(735,375),(671,375)], 193),
        ('west_column', [(348,366),(375,380),(376,460),(388,468),(384,486),(354,498),(315,480),(319,461),(325,455),(324,382)], 259),
        ('south_west_column', [(453,472),(527,472),(527,602),(453,602)], 317),
        ('south_column', [(721,559),(794,559),(794,705),(721,705)], 371),
        ('east_column', [(1108,412),(1185,412),(1185,551),(1108,551)], 289),
        ('west_listening_pews', [(258,294),(566,294),(566,434),(258,434)], 231),
        ('east_listening_pews', [(1220,430),(1470,430),(1470,566),(1220,566)], 300),
        ('listening_lamp',lamp_points,222),
    ]
    folder = ART/ROOM
    out = ART/'GameplaySprites'/ROOM
    out.mkdir(parents=True, exist_ok=True)
    claimed = Image.new('L',SIZE)
    pieces=[]
    for i,(name,points,foot) in enumerate(regions):
        mask=ImageChops.subtract(polygon(points),claimed)
        part=overlay.copy()
        part.putalpha(ImageChops.multiply(overlay.getchannel('A'),mask))
        box=part.getbbox()
        if box:
            file=f'object_{i:02d}.png'
            part.crop(box).save(out/file)
            pieces.append(dict(file=file,name=name,rect=list(box),footYPx=foot*3))
        claimed=ImageChops.lighter(claimed,mask)
    front=polygon([(15,355),(821,785),(1550,453),(1551,1014),(0,1014)])
    front=ImageChops.subtract(front,claimed)
    rear=ImageChops.invert(ImageChops.lighter(front,claimed))
    layers={}
    for name,mask in [('architecture',rear),('foreground',front),('props',Image.new('L',SIZE))]:
        part=overlay.copy()
        part.putalpha(ImageChops.multiply(part.getchannel('A'),mask))
        part.save(out/(name+'.png'))
        part.save(folder/(name+'.png'))
        layers[name]=part
    source_props=overlay.copy()
    source_props.putalpha(ImageChops.multiply(overlay.getchannel('A'),claimed))
    source_props.save(folder/'props.png')
    ground.save(folder/'ground.png')
    rebuilt=Image.new('RGBA',SIZE)
    for layer in layers.values(): rebuilt.alpha_composite(layer)
    for piece in pieces:
        rebuilt.alpha_composite(Image.open(out/piece['file']),(piece['rect'][0],piece['rect'][1]))
    if rebuilt.tobytes()!=overlay.tobytes():
        raise ValueError('Overlay masks do not reconstruct exact generated artwork')
    composite=ground.copy(); composite.alpha_composite(overlay)
    if composite.tobytes()!=scene.tobytes(): raise ValueError('Selected source plate changed during layer reconstruction')
    composite.save(folder/'composite.png'); composite.save(SOURCE/'composite-v2.png')
    from prepare_room_expansion48 import save_ora
    save_ora(SOURCE/'boss-cathedral.ora',dict(ground=ground,architecture=layers['architecture'],props=source_props,foreground=layers['foreground']))
    Image.open(SOURCE/'plate-v2.png').resize(SIZE,Image.Resampling.NEAREST).save(folder/'plate_reference.png')
    write(out/'slices.json',dict(id=ROOM,canvasPx=list(SIZE),pieces=pieces,exactOverlayReconstruction=True))
    room=json.loads((folder/'room.json').read_text(encoding='utf-8-sig'))
    room['walkablePolygonPx']=[dict(x=x,y=y) for x,y in [(405,137),(803,285),(803,301),(744,337),(744,371),(709,390),(687,367),(440,451),(48,248)]]
    def obstacle(name,points): return dict(name=name,points=[dict(x=x,y=y) for x,y in points])
    bases=[('north_column',378,188,16,9),('west_column',189,254,18,10),('south_west_column',263,312,18,10),('south_column',407,366,19,11),('east_column',615,284,19,11)]
    room['obstaclePolygonsPx']=[obstacle(n,[(x,y-dy),(x+dx,y),(x,y+dy),(x-dx,y)]) for n,x,y,dx,dy in bases]
    room['obstaclePolygonsPx'] += [
        obstacle('west_listening_pews',[(142,211),(258,166),(303,185),(303,212),(224,240),(176,226)]),
        obstacle('east_listening_pews',[(658,251),(708,239),(781,270),(778,293),(743,306),(664,276)]),
        obstacle('rear_apse_and_service_wall',[(397,113),(806,249),(806,280),(593,208),(508,181),(405,147),(357,139)])]
    room['visualOccluders']=[dict(name=p['name'],rectPx=[round(p['rect'][0]/3,2),round(p['rect'][1]/3,2),round((p['rect'][2]-p['rect'][0])/3,2),round((p['rect'][3]-p['rect'][1])/3,2)],footYPx=p['footYPx']/3,layer='all') for p in pieces]
    room['layoutAuthoring'].update(date='2026-10-25',notes='Rebuilt listening cathedral. Five independent cover columns, two acoustic pew banks and solid rear wall. Flush copper pipes are passable; permanent bell, sealed human door and moving window are runtime fixtures.',requiredLocalRoutes={})
    write(folder/'room.json',room)
    write(SOURCE/'layout.json',room)
    # The generated six-part kit uses the existing runtime API and resource identities.
    atlas=Image.open(SOURCE/'mechanism-atlas-v2.png').convert('RGBA')
    kit=ROOT/'Assets/_Project/Resources/Investigation/Mechanism'
    manifest=[]
    for i,name in enumerate(['frame','door','plate','weight','pin','chain']):
        col,row=i%3,i//3
        cell_box=(col*512,row*512+(88 if name=='pin' else 0),(col+1)*512,(row+1)*512+(12 if name=='door' else 0))
        cell=atlas.crop(cell_box)
        cell.putalpha(cell.getchannel('A').point(lambda v:255 if v>=128 else 0))
        box=cell.getbbox()
        sprite=cell.crop(box)
        width={'frame':72,'door':72,'plate':64,'weight':24,'pin':24,'chain':8}[name]
        height=round(sprite.height*width/sprite.width)
        sprite=sprite.resize((width,height),Image.Resampling.NEAREST)
        dest=kit/(name+'.png'); sprite.save(dest)
        manifest.append(dict(name=name,cell=[col,row],sourceCell=list(cell_box),crop=list(box),size=[width,height],sha256=sha(dest)))
    bell_atlas=Image.open(SOURCE/'bell-junction-atlas.png').convert('RGBA')
    bell_parts=[]
    for name,box,width in [('bell',(0,0,round(bell_atlas.width*.54),bell_atlas.height),112),('manifold',(round(bell_atlas.width*.56),0,bell_atlas.width,bell_atlas.height),48)]:
        cell=bell_atlas.crop(box); cell.putalpha(cell.getchannel('A').point(lambda v:255 if v>=128 else 0))
        crop=cell.getbbox(); sprite=cell.crop(crop)
        sprite=sprite.resize((width,round(sprite.height*width/sprite.width)),Image.Resampling.NEAREST)
        dest=ROOT/'Assets/_Project/Resources/Investigation/Pipes'/(name+'.png'); sprite.save(dest)
        bell_parts.append(dict(name=name,cell=list(box),crop=list(crop),size=list(sprite.size),sha256=sha(dest)))
    outside_patch=np.asarray(ImageChops.difference(plate,composite))[:,:,:3].max(axis=2)
    assert not np.any(outside_patch[np.asarray(patch_mask)==0])
    write(SOURCE/'normalization.json',dict(canvasPx=list(SIZE),sourceSizes={p.name:list(Image.open(p).size) for p in SOURCE.glob('*.png') if p.name!='composite-v2.png'},exactOverlayReconstruction=True,exactSelectedPlateOutsideWindowPatch=True,windowPatchOnly=[1041,309,1116,364],mechanism=manifest,bellParts=bell_parts,files={str(p.relative_to(ROOT)):sha(p) for p in [folder/'ground.png',folder/'room.json',out/'slices.json']}))
    record=next(r.copy() for r in json.loads((ART/'manifest.json').read_text(encoding='utf-8-sig'))['rooms'] if r['id']==ROOM)
    record.update(revision='2026-10-25-selected-plate-accessories',date='2026-10-25',canvasPx=list(SIZE),logicalCanvasPx=[832,544],pixelsPerUnit=48,source=str(SOURCE.relative_to(ROOT)),generationTool='built-in image_gen',exactOverlayReconstruction=True,normalization='nearest-neighbor scaling, binary alpha, exact source pixel cropping; selected new plate and its baked pipework preserved per latest user direction',sourceSizes={p.name:list(Image.open(p).size) for p in SOURCE.glob('*.png') if p.name!='composite-v2.png'},editableSource=str(SOURCE.relative_to(ROOT)),layoutStatus='Registered five-column cathedral, independently moving listening hardware; runtime checks recorded in current evidence.',runtimeIntegrated=True,approval='User selected existing generated new plate; accessory appearance review pending')
    record.pop('palette',None)
    record['editableSource']=str((SOURCE/'boss-cathedral.ora').relative_to(ROOT))
    write(folder/'manifest.json',record)
    catalog=json.loads((ART/'manifest.json').read_text(encoding='utf-8-sig'))
    catalog['rooms']=[record if r['id']==ROOM else r for r in catalog['rooms']]
    write(ART/'manifest.json',catalog)
    print(json.dumps(dict(room=ROOM,pieces=len(pieces),exactOverlayReconstruction=True,mechanismParts=len(manifest)),ensure_ascii=False))

if __name__=='__main__': package()
