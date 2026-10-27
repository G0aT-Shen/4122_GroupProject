"""Cut the approved home plate into runtime layers; never generate replacement art.

Foreground pixels are exact source pixels. Hidden surfaces use nearby texture
from the same image, because the flattened source contains no hidden geometry.
Development record: Shen Hanyang, 2026-10-20.
"""
import hashlib
import io
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/home_2026_10_20'
OUT = ROOT / 'Assets/_Project/Resources/Home'
PROOF = SOURCE / 'exports/runtime'
SIZE = (1536, 1024)
ORIGIN = (768, 512)
PPU = 48


def point(p):
    return dict(x=p[0], y=p[1])


def polygon(points):
    return dict(points=[point(p) for p in points])


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


# These footprints describe contact with the floor, not the visible height of furniture.
OBSTACLES = [
    ('surgery_chair', [(310, 341), (331, 329), (400, 365), (373, 387)]),
    ('workbench', [(340, 284), (405, 253), (438, 272), (437, 305), (376, 331), (347, 311)]),
    ('parts_cabinet', [(446, 252), (487, 233), (511, 247), (505, 282), (467, 299), (445, 284)]),
    ('sealed_niches', [(635, 176), (680, 154), (739, 171), (769, 151), (808, 172), (852, 156), (891, 185), (849, 219), (769, 193), (685, 220)]),
    ('bookshelf', [(1033, 248), (1077, 227), (1112, 244), (1109, 282), (1063, 304), (1032, 284)]),
    ('study_desk', [(1060, 301), (1129, 273), (1214, 315), (1211, 366), (1152, 391), (1080, 356), (1065, 341)]),
    ('study_globe_cabinet', [(1210, 324), (1230, 313), (1257, 327), (1255, 364), (1233, 376), (1209, 361)]),
    ('study_chest', [(1245, 377), (1274, 363), (1295, 377), (1290, 398), (1266, 410), (1244, 395)]),
    ('lamp', [(741, 444), (766, 429), (797, 444), (769, 468)]),
    ('arrival_rack', [(333, 603), (365, 585), (391, 600), (384, 630), (355, 642), (334, 623)]),
    ('clinic_front_west', [(265, 374), (385, 435), (397, 430), (277, 367)]),
    ('clinic_front_east', [(546, 376), (649, 324), (649, 309), (545, 362)]),
    ('shrine_west', [(540, 249), (646, 302), (657, 296), (551, 243)]),
    ('shrine_east', [(883, 302), (1002, 245), (991, 239), (874, 293)]),
    ('study_front_west', [(883, 324), (980, 374), (991, 369), (894, 317)]),
    ('study_front_east', [(1147, 436), (1241, 389), (1240, 376), (1138, 427)]),
    ('pier_lantern', [(1354, 707), (1370, 699), (1382, 708), (1379, 725), (1365, 731), (1354, 723)]),
]

STATIONS = [
    ('arrival', '回潮台', (406, 641), 'E · 查看归来记录'),
    ('clinic', '骸的改造室', (520, 370), 'E · 与骸交谈'),
    ('surgery_chair', '手术椅', (414, 384), 'E · 查看义肢装配'),
    ('workbench', '改造工作台', (440, 345), 'E · 查看改造研究'),
    ('parts_cabinet', '黄铜零件柜', (518, 315), 'E · 查看零件与升级'),
    ('shrine', '封帘祷室', (768, 255), 'E · 查看祷室'),
    ('study', '奈特的调查桌', (1105, 398), 'E · 阅读调查手记'),
    ('bookshelf', '调查档案书架', (1006, 310), 'E · 查看调查档案'),
    ('lamp', '潮灯庭院', (768, 500), 'E · 查看潮灯成长'),
    ('pier', '鸦的渡口', (1259, 705), 'E · 准备出发'),
]

# The boundary follows the inner quay and includes both the arrival landing and the pier.
# At the narrow diagonal pier the EdgeCollider's .08-unit (3.84px) thickness
# must sit beyond the authored plank edge, rather than consume the footpath.
# The ~4px outward compensation preserves the visible pier and a swept .48 body.
WALKABLE = [(83, 441), (768, 119), (1459, 442), (1393, 486), (1307, 538),
            (1190, 606), (1192, 624), (1374, 719), (1376, 753), (1322, 779),
            (1110, 665), (1095, 685), (991, 738), (891, 791), (787, 845),
            (715, 806), (610, 751), (510, 697), (486, 713), (297, 620),
            (318, 604), (238, 562), (151, 516), (81, 476)]

# Polygon cutouts retain the source silhouettes, including their authored contact shadows.
SHAPES = [
    ('surgery_chair', (360, 380), [(281, 281), (313, 268), (334, 275), (343, 297), (356, 318), (385, 331), (401, 349), (408, 367), (393, 382), (371, 390), (333, 373), (316, 359), (304, 339), (293, 314)], 'floor'),
    ('workbench', (389, 326), [(337, 232), (350, 226), (353, 214), (361, 215), (366, 236), (380, 229), (382, 218), (389, 217), (394, 239), (418, 241), (440, 254), (441, 301), (424, 309), (411, 304), (411, 316), (381, 332), (369, 326), (366, 312), (344, 307), (338, 281)], 'floor'),
    ('parts_cabinet', (480, 287), [(441, 195), (476, 182), (509, 197), (510, 242), (529, 242), (533, 264), (511, 275), (496, 286), (467, 300), (446, 289), (443, 245)], 'floor'),
    ('sealed_niches', (768, 211), [(638, 183), (648, 157), (649, 112), (662, 104), (680, 89), (712, 106), (721, 164), (732, 151), (732, 82), (750, 77), (770, 66), (797, 80), (805, 155), (816, 169), (819, 112), (846, 93), (870, 107), (881, 162), (893, 177), (887, 201), (852, 221), (811, 204), (771, 191), (727, 205), (687, 223), (651, 207)], 'floor'),
    ('bookshelf', (1069, 295), [(1036, 188), (1053, 186), (1108, 210), (1112, 259), (1107, 279), (1077, 295), (1060, 303), (1034, 287), (1015, 274), (1001, 269), (1002, 240), (1009, 223), (1034, 230)], 'floor'),
    ('study_desk', (1141, 382), [(1058, 288), (1074, 283), (1080, 292), (1097, 283), (1110, 281), (1114, 239), (1123, 239), (1128, 275), (1145, 279), (1153, 264), (1164, 268), (1171, 289), (1182, 299), (1188, 279), (1198, 286), (1196, 312), (1219, 319), (1217, 365), (1189, 380), (1152, 391), (1100, 367), (1082, 354), (1065, 342)], 'floor'),
    ('study_globe_cabinet', (1234, 371), [(1214, 309), (1219, 290), (1228, 281), (1238, 283), (1250, 297), (1248, 314), (1258, 324), (1257, 362), (1235, 377), (1207, 362), (1208, 330)], 'floor'),
    ('study_chest', (1267, 406), [(1245, 375), (1275, 359), (1297, 374), (1294, 398), (1267, 411), (1243, 397)], 'floor'),
    ('lamp', (768, 465), [(747, 441), (752, 432), (754, 412), (750, 409), (758, 394), (763, 389), (764, 381), (770, 381), (773, 391), (780, 396), (783, 410), (779, 416), (781, 433), (795, 440), (799, 450), (770, 469), (741, 454), (741, 446)], 'floor'),
    ('arrival_rack', (361, 633), [(340, 568), (354, 555), (368, 555), (378, 570), (389, 567), (405, 577), (405, 597), (393, 606), (396, 618), (384, 634), (359, 645), (335, 628), (329, 615), (335, 591)], 'floor'),
    ('pier_lantern', (1367, 726), [(1356, 686), (1361, 677), (1363, 665), (1368, 665), (1372, 678), (1376, 686), (1375, 707), (1382, 714), (1380, 724), (1366, 732), (1353, 724), (1354, 711)], 'dock'),
]

WALL_SHAPES = [
    ('clinic_front_west', [(262, 340), (277, 335), (380, 395), (397, 405), (397, 435), (383, 447), (264, 385)], (268, 385), (390, 447)),
    ('clinic_front_east', [(537, 331), (551, 325), (638, 280), (650, 288), (652, 324), (552, 389), (537, 380)], (540, 387), (650, 331)),
    ('shrine_west', [(533, 192), (549, 193), (638, 238), (650, 243), (660, 253), (658, 306), (643, 313), (532, 257)], (538, 260), (652, 315)),
    ('shrine_east', [(873, 245), (988, 190), (1006, 198), (1008, 255), (888, 315), (872, 307)], (877, 316), (1004, 254)),
    ('study_front_west', [(877, 280), (891, 282), (975, 324), (989, 331), (994, 339), (990, 385), (978, 391), (875, 334)], (879, 337), (990, 393)),
    ('study_front_east', [(1133, 399), (1147, 395), (1238, 352), (1246, 363), (1245, 397), (1150, 448), (1134, 439)], (1136, 449), (1245, 395)),
]

FRONT_WALLS = [
    ('quay_west_1', [(29, 416), (52, 414), (148, 465), (162, 482), (161, 550), (137, 570), (25, 493)], (98, 505)),
    ('quay_west_2', [(145, 471), (168, 479), (246, 521), (262, 535), (259, 603), (240, 620), (142, 565)], (211, 565)),
    ('quay_west_3', [(243, 529), (269, 540), (327, 573), (343, 590), (335, 642), (302, 657), (242, 616)], (292, 615)),
    ('quay_southwest', [(482, 671), (518, 666), (627, 728), (728, 784), (785, 822), (802, 851), (797, 930), (775, 947), (702, 886), (602, 825), (498, 769), (482, 726)], (660, 828)),
    ('quay_southeast', [(784, 836), (890, 778), (996, 722), (1097, 658), (1115, 646), (1127, 660), (1127, 729), (1107, 758), (1006, 809), (903, 863), (803, 928), (780, 930)], (970, 818)),
    ('quay_east', [(1190, 594), (1210, 591), (1290, 543), (1374, 472), (1480, 421), (1504, 426), (1505, 493), (1487, 518), (1387, 571), (1304, 625), (1212, 679), (1185, 659)], (1360, 591)),
]

# Ground contact follows the existing collision boundary. Runtime slices these
# diagonal walls without altering the authored cutout PNGs or physical geometry.
QUAY_DEPTH_LINES = {
    'quay_west_1': [(81, 476), (151, 516)],
    'quay_west_2': [(151, 516), (238, 562)],
    'quay_west_3': [(238, 562), (318, 604)],
    'quay_southwest': [(510, 697), (610, 751), (715, 806), (787, 845)],
    'quay_southeast': [(787, 845), (891, 791), (991, 738), (1095, 685), (1110, 665)],
    'quay_east': [(1190, 606), (1307, 538), (1393, 486), (1459, 442)],
}


def mask_polygon(vertices):
    mask = Image.new('L', SIZE)
    ImageDraw.Draw(mask).polygon(vertices, fill=255)
    return mask


def texture_fill(source, region, kind):
    """Deterministic hidden-surface repair using only unmodified same-image samples."""
    if kind == 'water':
        sample = sea_tile(source)
    elif kind == 'dock':
        sample = source.crop((1210, 655, 1310, 708))
    else:
        sample = source.crop((660, 530, 980, 690))
    patch = Image.new('RGBA', SIZE)
    for y in range(0, SIZE[1], sample.height):
        for x in range(0, SIZE[0], sample.width):
            patch.paste(sample, (x, y))
    return patch


def sea_tile(source):
    # This quiet water sample contains neither pier highlights nor isolated bright
    # crests that turn into conspicuous repeating dots after mirrored tiling.
    sample = source.crop((1198, 960, 1338, 1010))
    tile = Image.new('RGBA', (sample.width * 2, sample.height * 2))
    tile.paste(sample, (0, 0))
    tile.paste(sample.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (sample.width, 0))
    tile.paste(sample.transpose(Image.Transpose.FLIP_TOP_BOTTOM), (0, sample.height))
    tile.paste(sample.transpose(Image.Transpose.ROTATE_180), (sample.width, sample.height))
    return tile


def save_image(image, path):
    data = io.BytesIO()
    image.save(data, format='PNG')
    encoded = data.getvalue()
    if not path.exists() or path.read_bytes() != encoded:
        path.write_bytes(encoded)


def feather_sea_border(image):
    # Every walkable island point is >64px from the source edges. The walls and
    # furniture are independent opaque layers, so only the outer sea fades.
    yy, xx = np.mgrid[0:SIZE[1], 0:SIZE[0]]
    distance = np.minimum.reduce([xx, yy, SIZE[0]-1-xx, SIZE[1]-1-yy])
    blend = np.clip(distance / 64.0, 0, 1)
    blend = blend * blend * (3-2*blend)
    image.putalpha(Image.fromarray(np.rint(blend*255).astype(np.uint8)))
    return image


def main():
    (OUT / 'layers').mkdir(parents=True, exist_ok=True)
    (OUT / 'npcs').mkdir(parents=True, exist_ok=True)
    PROOF.mkdir(parents=True, exist_ok=True)
    source = Image.open(SOURCE / 'home-square-furnished.png').convert('RGBA')
    assert source.size == SIZE
    save_image(sea_tile(source), OUT / 'sea-tile.png')
    base = source.copy()
    occupied = np.zeros((SIZE[1], SIZE[0]), dtype=bool)
    layers = []
    exports = []

    def cut(identifier, raw_mask, foot, kind='floor', sorting='y', order=0, group='environment'):
        nonlocal occupied
        pixels = np.asarray(raw_mask) > 0
        pixels &= ~occupied
        occupied |= pixels
        mask = Image.fromarray((pixels * 255).astype(np.uint8))
        bounds = mask.getbbox()
        if bounds is None:
            return
        # The shared feet may lie beyond a layer silhouette (boat halves/back wall).
        # Transparent padding keeps Unity's custom pivot in the normalized sprite rect.
        bounds = (min(bounds[0], int(np.floor(foot[0]))), min(bounds[1], int(np.floor(foot[1]))),
                  max(bounds[2], int(np.ceil(foot[0])) + 1), max(bounds[3], int(np.ceil(foot[1])) + 1))
        rendered = source.copy()
        rendered.putalpha(mask)
        rendered = rendered.crop(bounds)
        path = OUT / 'layers' / (identifier + '.png')
        save_image(rendered, path)
        fill = texture_fill(source, bounds, kind)
        base.paste(fill, (0, 0), mask)
        entry = dict(id=identifier, resource='Home/layers/' + identifier,
                     rectPx=[bounds[0], bounds[1], bounds[2] - bounds[0], bounds[3] - bounds[1]],
                     footPx=point(foot), sorting=sorting, order=order, group=group)
        layers.append(entry)
        exports.append((entry, rendered))
        return entry

    boat = [(1372, 752), (1387, 738), (1405, 736), (1419, 728), (1429, 727), (1435, 733), (1434, 739),
            (1462, 752), (1493, 773), (1494, 789), (1486, 805), (1462, 821), (1445, 827),
            (1429, 820), (1400, 806), (1373, 786), (1370, 768)]
    boat_front = [(1372, 762), (1397, 782), (1446, 801), (1493, 776), (1490, 798), (1462, 821),
                  (1445, 827), (1407, 808), (1373, 788)]
    foot = (1434, 785)
    cut('boat_front', mask_polygon(boat_front), foot, 'water', 'fixed', 20, 'boat')
    cut('boat_rear', mask_polygon(boat), foot, 'water', 'fixed', 0, 'boat')
    rope = Image.new('L', SIZE)
    ImageDraw.Draw(rope).line([(1344, 754), (1349, 773), (1360, 792), (1367, 795), (1373, 788), (1377, 765)], fill=255, width=5)
    cut('mooring_rope', rope, (1363, 795), 'water', 'y', 0, 'mooring')

    for identifier, foot, vertices, kind in SHAPES:
        cut(identifier, mask_polygon(vertices), foot, kind)
    # Thin vertical strips follow the sloping wall footline, so a single pivot cannot sort an entire diagonal wrongly.
    for identifier, vertices, start, end in WALL_SHAPES:
        raw = mask_polygon(vertices)
        bounds = raw.getbbox()
        for index, x in enumerate(range(bounds[0], bounds[2], 32)):
            strip = Image.new('L', SIZE)
            strip.paste(raw.crop((x, 0, min(x + 32, bounds[2]), SIZE[1])), (x, 0))
            mid = min(x + 16, bounds[2])
            foot_y = start[1] + (end[1] - start[1]) * (mid - start[0]) / (end[0] - start[0])
            cut(identifier + '_' + str(index), strip, (mid, round(foot_y, 2)))
    for identifier, vertices, foot in FRONT_WALLS:
        entry = cut(identifier, mask_polygon(vertices), foot, 'water', 'wall')
        if entry is not None:
            entry['depthLinePx'] = [point(p) for p in QUAY_DEPTH_LINES[identifier]]

    back = Image.new('L', SIZE)
    draw = ImageDraw.Draw(back)
    draw.polygon([(27, 379), (768, 17), (773, 119), (50, 475)], fill=255)
    draw.polygon([(768, 17), (1506, 380), (1509, 484), (768, 119)], fill=255)
    cut('back_walls', back, (768, 512), 'water', 'fixed', -500)

    # Once the boat moves its old water reflection should not remain as a duplicate hull.
    reflection = mask_polygon([(1368, 792), (1431, 826), (1485, 812), (1508, 831), (1460, 861), (1409, 839), (1360, 817)])
    # Repair the whole vacated water area with a soft transition beyond the hull.
    # A narrow silhouette-only clone leaves a clearly visible ghost of the boat.
    repair = Image.fromarray(np.maximum(np.asarray(mask_polygon(boat)), np.asarray(reflection)))
    repair = repair.filter(ImageFilter.MaxFilter(41)).filter(ImageFilter.GaussianBlur(9))
    keep_dock = mask_polygon([(1190, 604), (1378, 719), (1379, 752), (1366, 768),
                              (1345, 776), (1332, 805), (1300, 826), (1240, 801), (1190, 762)])
    repair_alpha = np.asarray(repair).copy()
    repair_alpha[np.asarray(keep_dock) > 0] = 0
    base.paste(texture_fill(source, None, 'water'), (0, 0), Image.fromarray(repair_alpha))
    base = feather_sea_border(base)
    save_image(base, OUT / 'layers/ground.png')
    layers.insert(0, dict(id='ground', resource='Home/layers/ground', rectPx=[0, 0, *SIZE],
                         footPx=point(ORIGIN), sorting='ground', order=-1000, group='environment'))

    npc_specs = []
    for identifier, filename, position in [('doctor', 'plague-doctor-idle-sw.png', (474, 345)),
                                            ('ferryman', 'skeleton-ferryman-idle-sw.png', (1302, 710))]:
        sprite = Image.open(SOURCE / 'exports' / filename).convert('RGBA')
        save_image(sprite, OUT / 'npcs' / (identifier + '.png'))
        npc_specs.append(dict(id=identifier, resource='Home/npcs/' + identifier, footPx=point(position),
                              scale=.78, spriteSizePx=[160, 192], spritePivotPx=point((80, 20))))
        if identifier == 'ferryman':
            oar_mask = Image.new('L', sprite.size)
            draw = ImageDraw.Draw(oar_mask)
            # Exclude the gripping hand; it remains attached to the body while the shaft pivots behind it.
            draw.polygon([(58, 20), (66, 20), (60, 57), (55, 57), (56, 32)], fill=255)
            draw.polygon([(54, 66), (59, 67), (54, 112), (57, 122), (54, 147), (49, 169),
                          (43, 171), (36, 161), (39, 147), (41, 133), (44, 119), (49, 109)], fill=255)
            original = np.array(sprite)
            selected = np.asarray(oar_mask) > 0
            oar = original.copy(); oar[~selected, 3] = 0
            body = original.copy(); body[selected, 3] = 0
            save_image(Image.fromarray(oar), OUT / 'npcs/ferryman-oar.png')
            save_image(Image.fromarray(body), OUT / 'npcs/ferryman-body.png')
            merged = Image.alpha_composite(Image.fromarray(body), Image.fromarray(oar))
            assert np.array_equal(np.array(merged), original), 'NPC split must reconstruct original exactly.'

    layout = dict(author='Shen Hanyang', date='2026-10-20', canvasPx=list(SIZE), pixelsPerUnit=PPU,
                  originPx=point(ORIGIN), source='gdd/design/art/source/home_2026_10_20/home-square-furnished.png',
                  arrivalPx=point((406, 641)), walkablePolygonPx=polygon(WALKABLE),
                  obstacles=[dict(id=identifier, **polygon(vertices)) for identifier, vertices in OBSTACLES],
                  layers=layers,
                  stations=[dict(id=i, name=n, pointPx=point(p), hint=h) for i, n, p, h in STATIONS],
                  npcs=npc_specs,
                  boat=dict(footPx=point((1434, 785)), boardingPx=point((1330, 736)),
                            seatPx=point((1450, 796)), ferrymanSeatPx=point((1395, 768)),
                            departureDirectionPx=point((360, 180)), exitPx=point((1815, 976)),
                            layers=['Home/layers/boat_rear', 'Home/layers/boat_front'],
                            mooringResource='Home/layers/mooring_rope',
                            ferrymanBodyResource='Home/npcs/ferryman-body', ferrymanOarResource='Home/npcs/ferryman-oar',
                            oarGripPx=point((56, 62))),
                  limitations=['Flattened source has no hidden furniture floor; only same-image texture clones repair hidden pixels.',
                               'NPCs have one static southwest facing; body/oar separation enables modest rigid posing, not a supplied animation.',
                               'Polygon cutouts include authored contact shadows; room furniture is not intended to be freely repositioned.',
                               'Source resolution is 1536x1024; no upscaling or newly invented detail.',
                               'In-game camera, path traversal, occlusion and embarkation need runtime verification.'])
    (OUT / 'layout.json').write_text(json.dumps(layout, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')

    recomposed = base.copy()
    for entry, sprite in exports:
        recomposed.alpha_composite(sprite, tuple(entry['rectPx'][:2]))
    recomposed.save(PROOF / 'runtime-composite.png')
    guide = recomposed.convert('RGB')
    draw = ImageDraw.Draw(guide)
    draw.line(WALKABLE + [WALKABLE[0]], fill='#48E6C2', width=3)
    for identifier, vertices in OBSTACLES:
        draw.line(vertices + [vertices[0]], fill='#FA7E71', width=2)
    for identifier, name, p, hint in STATIONS:
        draw.ellipse((p[0]-6, p[1]-6, p[0]+6, p[1]+6), fill='#F5DB7F')
        draw.text((p[0]+9, p[1]-6), identifier, fill='white')
    guide.save(PROOF / 'layout-guide.png')
    for entry in npc_specs:
        sprite = Image.open(OUT / (entry['resource'][5:] + '.png')).convert('RGBA')
        sprite = sprite.resize((125, 150), Image.Resampling.NEAREST)
        feet = entry['footPx']
        recomposed.alpha_composite(sprite, (round(feet['x']-62.5), round(feet['y']-134.4)))
    recomposed.save(PROOF / 'npc-scale-in-home.png')
    report = dict(sourceSha256=digest(SOURCE / 'home-square-furnished.png'), generatedLayers=len(layers),
                  sourcePixelExtraction=True, hiddenSurfaceRepair='same-image texture clone',
                  originalSize=list(SIZE), pixelsPerUnit=PPU, noUpscaling=True,
                  npcSplitExact=True, runtimeVerified=False,
                  files=[dict(path=str(p.relative_to(ROOT)).replace('\\', '/'), sha256=digest(p))
                         for p in sorted(OUT.rglob('*.png'))])
    (OUT / 'manifest.json').write_text(json.dumps(report, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(layers=len(layers), obstacles=len(OBSTACLES), stations=len(STATIONS), output=str(OUT)), indent=2))


if __name__ == '__main__':
    main()
