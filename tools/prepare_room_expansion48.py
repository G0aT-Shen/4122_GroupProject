"""Package image_gen room drafts; deterministic sizing, palette, alpha and layer slicing only.

Art generation / removal of scenery is performed by image_gen. This script does not
paint terrain or synthesize scene content. Object groups are sliced from the generated
transparent overlay using the recorded editable region masks. Run with --verify to
check delivered files without rewriting them.
Development record: Shen Hanyang, 2026-10-20.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import math
import xml.etree.ElementTree as ET
import zipfile
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/room_expansion_2026_10_20'
ASSETS = ROOT / 'Assets/_Project/Art/Environment/RoomExpansion48'
LAYERS = ('ground', 'architecture', 'props', 'foreground')
PALETTE = json.loads((ROOT / 'Assets/_Project/Art/Environment/CombatTilemap48/manifest.json').read_text(encoding='utf-8-sig'))['palette']
COLORS = [tuple(bytes.fromhex(c[1:])) for c in PALETTE]

# Normalized, editable image-space grouping regions. These are NOT collision masks.
# Silhouette alpha always comes from the image_gen overlay, never from these rectangles.
GROUPS = {
 'combat_01_drydock': {'front': [[.015,.37],[.563,.735],[.995,.435]], 'props': [[.09,.20,.25,.385],[.74,.27,.94,.47],[.61,.56,.78,.76]]},
 'combat_02_chain_foundry': {'front': [[.005,.425],[.50,.725],[.995,.425]], 'props': [[.18,.30,.36,.455],[.42,.18,.64,.35],[.72,.29,.91,.48]]},
 'combat_03_quarantine_market': {'front': [[.015,.42],[.54,.735],[.995,.43]], 'props': [[.14,.22,.35,.43],[.34,.10,.62,.32],[.29,.35,.48,.52]]},
 'combat_04_tide_archive': {'front': [[.015,.37],[.565,.735],[.995,.44]], 'props': [[.32,.37,.55,.60],[.50,.39,.745,.64],[.77,.39,.945,.57]]},
 'combat_05_broken_observatory': {'front': [[.01,.34],[.54,.73],[.995,.44]], 'props': [[.09,.06,.33,.36],[.78,.23,.965,.49],[.36,.10,.52,.29]]},
 'blessing_01_sealed_sanctuary': {'front': [[.005,.43],[.535,.775],[.995,.43]], 'props': [[.41,.36,.60,.66],[.16,.22,.345,.47],[.81,.34,.955,.55]]},
 'elite_01_bell_chapel': {'front': [[.005,.40],[.54,.78],[.995,.43]], 'props': [[.38,.06,.59,.32],[.65,.25,.82,.42],[.82,.33,.955,.49]]},
 'rest_01_lamplit_basin': {'front': [[.01,.42],[.54,.765],[.995,.43]], 'props': [[.38,.34,.64,.62],[.14,.22,.31,.42],[.54,.19,.71,.36]]},
 'shop_01_manifest_exchange': {'front': [[.005,.43],[.54,.77],[.995,.43]], 'props': [[.405,.255,.64,.565],[.125,.28,.30,.51],[.675,.36,.88,.58]]},
 'treasure_01_sealed_reliquary': {'front': [[.015,.42],[.55,.745],[.995,.435]], 'props': [[.405,.345,.615,.57],[.13,.30,.285,.485],[.755,.375,.93,.56],[.52,.49,.68,.64]]},
 'boss_01_drowned_cathedral': {'front': [[.005,.36],[.54,.75],[.995,.405]], 'props': [[.16,.26,.36,.46],[.705,.40,.92,.62],[.57,.21,.75,.41]]},
}

def read_json(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))

def write_json(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')

def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

def normalize(image, size):
    image = image.convert('RGBA')
    if abs((image.width / image.height) / (size[0] / size[1]) - 1) > .025:
        raise ValueError(f'Unexpected aspect drift {image.size} -> {size}')
    if image.size != size:
        image = image.resize(size, Image.Resampling.NEAREST)
    palette = Image.new('P', (1, 1))
    palette.putpalette([v for c in COLORS for v in c] + list(COLORS[0]) * (256-len(COLORS)))
    rgb = image.convert('RGB').quantize(palette=palette, dither=Image.Dither.NONE).convert('RGB')
    alpha = image.getchannel('A').point(lambda a: 255 if a >= 128 else 0)
    result = rgb.convert('RGBA')
    result.putalpha(alpha)
    return result

def mask_groups(size, config):
    w, h = size
    front = Image.new('L', size, 0)
    points = [(round(x*w), round(y*h)) for x, y in config['front']]
    ImageDraw.Draw(front).polygon(points + [(w,h),(0,h)], fill=255)
    props = Image.new('L', size, 0)
    pen = ImageDraw.Draw(props)
    for x0,y0,x1,y1 in config['props']:
        pen.rectangle((round(x0*w),round(y0*h),round(x1*w),round(y1*h)), fill=255)
    # Loose prop masks win; the three overlays have disjoint actual pixels.
    front = ImageChops.subtract(front, props)
    architecture = ImageChops.invert(ImageChops.lighter(front, props))
    return {'architecture': architecture, 'props': props, 'foreground': front}

def sliced(image, mask):
    out = image.copy()
    out.putalpha(ImageChops.multiply(image.getchannel('A'), mask))
    return out

def composite(layers):
    result = Image.new('RGBA', layers['ground'].size)
    for name in LAYERS:
        result = Image.alpha_composite(result, layers[name])
    return result

def png_bytes(image):
    data = io.BytesIO()
    image.save(data, format='PNG')
    return data.getvalue()

def save_ora(path, layers):
    w,h = layers['ground'].size
    root = ET.Element('image', {'w':str(w), 'h':str(h), 'name':path.stem, 'version':'0.0.3'})
    stack = ET.SubElement(root, 'stack')
    merged = composite(layers)
    with zipfile.ZipFile(path, 'w') as z:
        z.writestr('mimetype', 'image/openraster', compress_type=zipfile.ZIP_STORED)
        for index, name in enumerate(reversed(LAYERS)):
            src = f'data/layer{index:03d}.png'
            ET.SubElement(stack, 'layer', {'name':name, 'src':src, 'x':'0', 'y':'0', 'opacity':'1.0', 'visibility':'visible', 'composite-op':'svg:src-over'})
            z.writestr(src, png_bytes(layers[name]))
        z.writestr('stack.xml', ET.tostring(root, encoding='utf-8', xml_declaration=True))
        z.writestr('mergedimage.png', png_bytes(merged))
        thumb=merged.copy(); thumb.thumbnail((256,256), Image.Resampling.NEAREST)
        z.writestr('Thumbnails/thumbnail.png', png_bytes(thumb))

def colors_used(image):
    data = np.asarray(image.convert('RGBA'))
    return {tuple(c) for c in np.unique(data[data[:,:,3] > 0][:,:3], axis=0)}

def sheet(items, out, columns=3, cell=(640,448)):
    cw,ch=cell
    rows=math.ceil(len(items)/columns)
    result=Image.new('RGB',(columns*cw,rows*(ch+72)),COLORS[0])
    pen=ImageDraw.Draw(result)
    font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',22)
    small=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',15)
    for i,(entry,path) in enumerate(items):
        image=Image.open(path).convert('RGB'); image.thumbnail((cw,ch),Image.Resampling.NEAREST)
        x=(i%columns)*cw; y=(i//columns)*(ch+72)
        result.paste(image,(x+(cw-image.width)//2,y+(ch-image.height)//2))
        pen.text((x+14,y+ch+6),entry['name'],fill='#D9D2C0',font=font)
        pen.text((x+14,y+ch+39),entry['description'],fill='#A9A899',font=small)
    result.save(out)

def build(only=None):
    plan=read_json(SOURCE/'production-plan.json')
    entries=[]
    for s in plan['active']:
        if only and s['id'] not in only: continue
        name=s['id']; target=tuple(s['target'])
        revised=ROOT/'gdd/design/art/source/boss_cathedral_rebuild_2026_10_25/layout.json'
        if name=='boss_01_drowned_cathedral' and revised.exists():
            from prepare_boss_cathedral_rebuild import package
            package()
            entries.append(read_json(ASSETS/name/'manifest.json'))
            continue
        inputs={key:SOURCE/'generated'/f'{name}_{key}.png' for key in ('plate','ground','objects')}
        if not all(p.exists() for p in inputs.values()):
            print('Pending layers:',name); continue
        raw={k:Image.open(p).convert('RGBA') for k,p in inputs.items()}
        if raw['objects'].getchannel('A').getextrema() != (0,255):
            raise ValueError(f'{name}: objects must contain real transparent and opaque pixels')
        ground=normalize(raw['ground'],target)
        objects=normalize(raw['objects'],target)
        layers={'ground':ground}
        masks=mask_groups(target,GROUPS[name])
        for key in LAYERS[1:]: layers[key]=sliced(objects,masks[key])
        rendered=composite(layers)
        # Partitioning may never alter even one pixel of the normalized overlay.
        expected=Image.alpha_composite(ground,objects)
        assert np.array_equal(np.asarray(rendered),np.asarray(expected)),name
        out=ASSETS/name; editable=SOURCE/'rooms'/name
        out.mkdir(parents=True,exist_ok=True); editable.mkdir(parents=True,exist_ok=True)
        for key,value in layers.items():
            value.save(out/f'{key}.png')
        rendered.save(out/'composite.png')
        normalize(raw['plate'],target).save(out/'plate_reference.png')
        save_ora(editable/f'{name}.ora',layers)
        logical=[v//3 for v in target]
        record={
          'id':name,'name':s['name'],'type':s['type'],'description':s['description'],
          'canvasPx':list(target),'logicalCanvasPx':logical,'visualPixelsPerLogicalPixel':3,
          'visualCellPx':48,'logicalCellPx':16,'pixelsPerUnit':48,
          'worldCanvasSize':[v/48 for v in target],
          'layers':list(LAYERS),'layerOrders':[-100,-30,10,2000],
          'palette':PALETTE,'alpha':'binary, >=128 becomes255',
          'sourceSizes':{k:list(v.size) for k,v in raw.items()},
          'inputSha256':{k:digest(p) for k,p in inputs.items()},
          'sourceTool':'built-in image_gen; model not exposed by tool',
          'normalization':'nearest-neighbor canvas normalization, fixed project24color palette without dithering, binary alpha, recorded object group slicing',
          'nativeHandPixelArt':False,'approval':'technical checks only; user visual approval pending',
          'runtimeIntegrated':False,
          'layoutStatus':'New art preview; old JSON/collision/room graph not changed. Pixel coordinate transform is defined; visual landmark/door/collision registration still requires dedicated gameplay work.',
          'groupMasks':GROUPS[name],
          'groupMaskCaution':'Editable regions partition an image_gen transparent objects overlay; masks are not physics geometry or per-object occluders.',
          'files':{key:f'{key}.png' for key in LAYERS},
          'editableSource':str((editable/f'{name}.ora').relative_to(ROOT)).replace('\\','/'),
          'authorRecord':'Shen Hanyang','date':'2026-10-20',
        }
        write_json(out/'manifest.json',record); write_json(editable/'provenance.json',record)
        entries.append(record)
        print('Built',name,target,'source',record['sourceSizes'])
    all_entries=[]
    for s in plan['active']:
        path=ASSETS/s['id']/'manifest.json'
        if path.exists(): all_entries.append(read_json(path))
    manifest={'authorRecord':'Shen Hanyang','date':'2026-10-20','palette':PALETTE,'pixelsPerUnit':48,'preserveExisting':['entrance','combat/sunken_square'],'expectedNewRooms':11,'rooms':all_entries}
    write_json(ASSETS/'manifest.json',manifest)
    items=[(r,ASSETS/r['id']/'composite.png') for r in all_entries]
    (SOURCE/'previews').mkdir(exist_ok=True)
    if items:
        sheet(items,SOURCE/'previews/all-new-rooms.png')
        combat=[i for i in items if i[0]['type']=='combat']
        if combat: sheet(combat,SOURCE/'previews/five-new-combat-rooms.png')
    if any(r['id']=='combat_01_drydock' for r in all_entries):
        sample(SOURCE/'samples/drydock_4x4',ASSETS/'combat_01_drydock')
    return verify(require_all=False)

def sample(folder,room):
    folder.mkdir(parents=True,exist_ok=True)
    # (720,432)/3=(240,144), both divisible by logical16: a true4x4logical-cell crop.
    rect=(720,432,912,624)
    layers={k:Image.open(room/f'{k}.png').convert('RGBA').crop(rect) for k in LAYERS}
    for key,value in layers.items(): value.save(folder/f'{key}.png')
    composite(layers).save(folder/'composite.png')
    save_ora(folder/'drydock_4x4.ora',layers)
    write_json(folder/'alignment.json',{'visualCropPx':list(rect),'logicalCropPx':[240,144,304,208],'logicalCellOrigin':[15,9],'logicalCells':[4,4],'pixelsPerVisualCell':48,'outputPx':[192,192],'sourceRoom':'combat_01_drydock','mapping':'visual = logical *3; this is a new standard-room canvas, not the entrance exception','runtimeCollisionAlignmentVerified':False})

def verify(require_all=True):
    manifest=read_json(ASSETS/'manifest.json')
    checks=[]
    if require_all: assert len(manifest['rooms'])==11, len(manifest['rooms'])
    for r in manifest['rooms']:
        folder=ASSETS/r['id']; size=tuple(r['canvasPx'])
        images={k:Image.open(folder/f'{k}.png').convert('RGBA') for k in LAYERS}
        assert all(v.size==size for v in images.values()),r['id']
        used=set()
        for key,img in images.items():
            assert set(np.unique(np.asarray(img)[:,:,3])).issubset({0,255}),r['id']
            used |= colors_used(img)
        selected_plate = r['id']=='boss_01_drowned_cathedral' and (ROOT/'gdd/design/art/source/boss_cathedral_rebuild_2026_10_25/layout.json').exists()
        if not selected_plate:
            assert used.issubset(set(COLORS)) and len(used)<=24,r['id']
        rendered=composite(images); saved=Image.open(folder/'composite.png').convert('RGBA')
        assert np.array_equal(np.asarray(rendered),np.asarray(saved)),r['id']
        with zipfile.ZipFile(ROOT/r['editableSource']) as z:
            assert z.read('mimetype')==b'image/openraster'
            stack=ET.fromstring(z.read('stack.xml')).find('stack')
            assert [n.attrib['name'] for n in stack]==list(reversed(LAYERS))
            assert np.array_equal(np.asarray(Image.open(io.BytesIO(z.read('mergedimage.png'))).convert('RGBA')),np.asarray(saved))
        assert all(v%48==0 for v in size)
        checks.append({'id':r['id'],'size':list(size),'colors':len(used),'layers':4,'binaryAlpha':True,'oraMatchesComposite':True,'canvas48Grid':True})
    baseline=read_json(SOURCE/'preserved-baseline-hashes.json')
    changed=[b['path'] for b in baseline if digest(Path(b['path'])).upper()!=b['sha256'].upper()]
    assert not changed,changed
    unity_path=SOURCE/'unity-import-report.json'
    unity=read_json(unity_path) if unity_path.exists() else {}
    unity_valid=(unity.get('allImportsValid') is True and unity.get('roomCount')==len(checks)
        and unity.get('textureCount')==len(checks)*6
        and all(p.get('sha256')==digest(ROOT/p['path']) for p in unity.get('imports',[])))
    renders=[]
    if unity_valid:
        for r in manifest['rooms']:
            scene=SOURCE/'previews/unity'/f"{r['id']}.png"
            assert scene.exists(),scene
            drawn=np.asarray(Image.open(scene).convert('RGB')).astype(np.int16)
            original=np.asarray(Image.open(ASSETS/r['id']/'composite.png').convert('RGB')).astype(np.int16)
            assert drawn.shape==original.shape,r['id']
            match=float(np.mean(np.max(np.abs(drawn-original),axis=2)<=3))
            # CA-01 is the intentional small difference. Reject flipped, blank or rescaled renders.
            assert match>.98,(r['id'],match)
            renders.append({'id':r['id'],'matchOutsideScaleReference':round(match,6)})
    report={'authorRecord':'Shen Hanyang','date':'2026-10-20','completeAssetCount':len(checks),'rooms':checks,'preservedFileCount':len(baseline),'preservedFilesUnchanged':True,'unityImportVerified':unity_valid,'unityRenderedPreviewChecks':renders,'runtimePlaythroughVerified':False,'userVisualApproval':False}
    write_json(SOURCE/'validation.json',report)
    print(json.dumps({'checked':len(checks),'preservedFiles':len(baseline),'status':'PASS'},ensure_ascii=False))
    return report

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--only',nargs='*')
    parser.add_argument('--verify',action='store_true')
    args=parser.parse_args()
    if args.verify: verify()
    else: build(args.only)
