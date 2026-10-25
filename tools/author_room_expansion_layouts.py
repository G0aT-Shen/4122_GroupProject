"""Author collision/interaction layouts for the delivered RoomExpansion48 art.

All coordinates below are image-space logical pixels, exactly visual pixels / 3.
This tool never rewrites artwork. Its images are labelled QA annotations only.
Run without arguments to rebuild JSON/evidence; --verify checks JSON/evidence.
Development record: Shen Hanyang, 2026-10-20.
"""
from __future__ import annotations

import argparse
from collections import deque
import hashlib
import json
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
ASSETS = ROOT / 'Assets/_Project/Art/Environment/RoomExpansion48'
EVIDENCE = ROOT / 'gdd/design/art/source/room_expansion_2026_10_20/layouts'
PLAYER_RADIUS = 8  # Conservative ceil of the runtime player's 0.48 world-unit radius * 16 logical px.


def obstacle(name, points):
    return {'name': name, 'points': [{'x': x, 'y': y} for x, y in points]}


def diamond(cx, cy, rx, ry):
    return [(cx, cy-ry), (cx+rx, cy), (cx, cy+ry), (cx-rx, cy)]


def door(x, y, exit=False, size=(28, 22)):
    return {'to' if exit else 'from': 'next' if exit else 'entry',
            'screenEdgePx': [x, y], 'triggerSizePx': list(size)}


def room(name, kind, floor, obstacles, entry, exit, markers, notes, probes=None, routes=None):
    return {'name': name, 'type': kind, 'floor': floor, 'obstacles': obstacles,
            'entry': entry, 'exit': exit, 'markers': markers, 'notes': notes,
            'probes': probes or {}, 'routes': routes or {}}


# Authored against composite.png, with ground / architecture / props inspected.
# Obstacle polygons follow bases, never the full height of a cabinet or column.
ROOMS = {
    'combat_01_drydock': room(
        '潮蚀干船坞', 'combat',
        [(280,82),(608,189),(613,210),(554,245),(542,253),(550,281),(520,297),(507,282),(373,348),(32,193)],
        [obstacle('water_back_of_upper_bridge',[(186,131),(254,101),(369,145),(333,162),(222,122)]),
         obstacle('water_between_two_bridges',[(181,149),(202,146),(311,186),(321,188),(347,205),(290,210),(213,244),(108,217)]),
         obstacle('water_front_of_lower_bridge',[(227,265),(307,228),(326,236),(264,292)]),
         obstacle('ship_ribs_and_cradle_base',[(81,132),(255,78),(264,83),(91,145)]),
         obstacle('left_capstan_base',[(72,151),(108,136),(138,144),(120,157),(90,163)]),
         obstacle('back_right_crates_barrel_base',[(481,167),(505,162),(563,180),(568,192),(551,198),(497,182)]),
         obstacle('front_anchor_crate_base',[(384,323),(404,307),(448,313),(460,319),(431,333),(401,336)])],
        (535,279), (440,145),
        {'arrival':(499,254),'player':(499,254),'reward':(430,247),
         'enemies':[(431,203),(522,218),(367,285),(304,110)]},
        'U-shaped dock, two individually open bridges across a three-part water basin. The upper basin contour follows the bridge deck edge at its western mouth. Ship cradle, capstan and cargo use their floor footprints.',
        {'upper_bridge_west':(214,138),'upper_bridge_middle':(267,159),
         'upper_bridge_east':(319,178),'lower_bridge_west':(220,253),
          'lower_bridge_middle':(255,237),'lower_bridge_east':(293,219)},
        routes={
            'upper_bridge': {'start':(180,139),'end':(360,181),'boundsPx':(165,118,375,198)},
            'lower_bridge': {'start':(200,255),'end':(340,220),'boundsPx':(185,213,350,276)}
        }),
    'combat_02_chain_foundry': room(
        '锚链铸造场', 'combat',
        [(320,103),(479,128),(601,204),(614,231),(431,325),(367,307),(367,349),(271,349),(271,307),(199,325),(36,246),(42,206),(137,150),(242,108)],
        [obstacle('left_furnace_floor_base',[(35,167),(90,156),(125,165),(124,180),(81,194),(35,181)]),
         obstacle('left_coal_cart',diamond(75,200,29,13)),
         obstacle('left_barrel_and_crank',[(122,164),(135,153),(159,161),(171,171),(161,178),(133,179)]),
         obstacle('right_furnace_floor_base',[(521,165),(558,155),(616,177),(616,194),(581,204),(544,190)]),
         obstacle('right_coal_cart',diamond(566,226,31,13)),
         obstacle('back_coal_cart',diamond(380,115,21,9)),
         obstacle('crane_left_pier',diamond(259,107,13,7)),
         obstacle('crane_right_pier',diamond(351,108,12,6))],
        (319,334), (479,138),
        {'arrival':(319,304),'player':(319,304),'reward':(320,207),
         'enemies':[(239,183),(403,180),(256,274),(389,272)]},
        'Broad radial arena. Flush turntable and chain grates remain walkable; only furnaces, coal carts and crane pier feet block. Exit trigger is just inside the arch threshold so the full player body can reach its centre.'),
    'combat_03_quarantine_market': room(
        '封疫鱼市','combat',
        [(250,97),(610,209),(574,234),(558,252),(556,281),(530,298),(519,283),(328,351),(282,334),(280,356),(219,338),(218,313),(160,291),(116,295),(98,271),(35,240),(34,226),(59,211),(59,178)],
        [obstacle('open_central_water',[(187,193),(251,177),(289,193),(312,186),(352,202),(267,244),(207,279),(204,263),(219,245),(201,232),(169,216)]),
         obstacle('rear_fish_stalls_footprint',[(145,125),(253,94),(271,103),(250,115),(204,139),(176,148)]),
         obstacle('rear_right_fish_stalls_footprint',[(275,109),(286,103),(376,132),(375,140),(361,143)]),
         obstacle('middle_fish_counter_feet',[(153,161),(174,151),(260,180),(277,176),(288,182),(258,197),(179,174)]),
         obstacle('left_net_winch_base',[(79,165),(96,158),(138,168),(135,177),(102,185),(78,176)]),
         obstacle('left_basket_stack',diamond(129,206,23,10)),
         obstacle('front_fish_counter_feet',[(118,218),(133,211),(224,240),(228,250),(211,256),(128,230)]),
         obstacle('front_right_anchor_and_nets',[(427,306),(443,294),(463,291),(477,296),(464,310),(442,315)]),
         obstacle('exit_crate_and_basket',diamond(548,201,22,10))],
        (253,338),(579,213),
        {'arrival':(294,314),'player':(294,314),'reward':(463,241),
         'enemies':[(472,189),(461,276),(343,159),(385,279)]},
        'Asymmetric market with a true central water opening. Boarded right quay remains the combat route. The narrow left browsing aisle admits the full player body but receives no enemy spawn; fish counters and basket stacks block only their lower floor bases.',
        {'wood_quay_north':(349,235),'wood_quay_south':(289,273),'left_aisle':(170,189)}),
    'combat_04_tide_archive': room(
        '潮汐档案馆','combat',
        [(286,103),(613,224),(565,255),(564,296),(540,311),(525,293),(362,357),(36,193)],
        [obstacle('rear_long_map_cabinet_base',[(137,164),(263,111),(269,120),(140,180)]),
         obstacle('left_scroll_cabinet_base',[(65,175),(94,164),(128,174),(98,192)]),
         obstacle('rear_scroll_cabinet_base',[(271,105),(286,99),(296,107),(288,115)]),
         obstacle('rear_short_cabinet_base',[(309,111),(321,106),(360,121),(353,130)]),
         obstacle('north_map_table_base',[(213,214),(240,232),(338,193),(336,182),(314,173)]),
         obstacle('south_map_table_base',[(332,252),(359,274),(456,250),(456,235),(430,224)]),
         obstacle('right_wall_cargo_base',[(521,205),(539,198),(583,216),(585,229),(569,234),(521,216)]),
         obstacle('front_anchor_cargo_base',[(418,335),(429,321),(469,325),(476,332),(451,341)])],
        (551,293),(451,175),
        {'arrival':(510,279),'player':(510,279),'reward':(305,269),
         'enemies':[(287,146),(410,188),(233,274),(472,267)]},
        'Remade archive v2. Two separate map cabinets form staggered aisles. Cabinet collision follows low floor footprints; scrolls, cabinet height and floor grates do not become tall rectangular blockers. Entry trigger is just inside the stair threshold for full player-body clearance.'),
    'combat_05_broken_observatory': room(
        '残月观测台','combat',
        [(221,102),(464,144),(608,213),(605,231),(557,260),(548,291),(536,307),(518,312),(505,300),(349,336),(298,309),(302,295),(282,278),(261,265),(276,246),(284,223),(282,201),(269,186),(247,176),(212,166),(196,159),(169,177),(132,187),(86,165),(87,155),(120,145),(169,139),(204,112)],
        [obstacle('armillary_stone_base',[(88,150),(125,131),(175,135),(202,151),(191,164),(150,180),(114,169)]),
         obstacle('telescope_and_cargo_base',[(519,195),(538,187),(577,202),(593,216),(585,224),(557,222)]),
         obstacle('front_rope_coil_base',[(378,322),(396,310),(436,315),(443,324),(420,334)])],
        (531,295),(463,160),
        {'arrival':(494,280),'player':(494,280),'reward':(393,245),
         'enemies':[(447,204),(510,243),(364,279),(285,128)]},
        'C-shaped terrace. The large open crescent is excluded by the concave outer floor contour, never invisible floor. Broken front bridge ends at the entry sill.',
        {'crescent_north_path':(249,140),'crescent_east_path':(309,211),'crescent_south_path':(309,276)}),
    'elite_01_bell_chapel': room(
        '沉钟礼拜堂','elite',
        [(351,127),(670,246),(556,311),(555,342),(469,386),(449,367),(353,386),(36,239)],
        [obstacle('bell_frame_feet',[(286,139),(304,130),(344,142),(379,146),(390,156),(378,161),(331,149),(305,147)]),
         obstacle('fallen_bell_clapper',[(381,162),(398,150),(425,157),(433,167),(414,172),(385,172)]),
         obstacle('north_west_column',diamond(237,205,21,10)),
         obstacle('north_east_column',diamond(474,206,22,10)),
         obstacle('south_west_column',diamond(234,299,22,11)),
         obstacle('south_east_column',diamond(475,300,23,11)),
         obstacle('rear_pew',[(496,185),(509,180),(554,196),(550,205),(530,204)]),
         obstacle('right_wall_barrel_and_crates',[(563,217),(579,208),(617,222),(625,229),(607,235),(575,230)])],
        (504,346),(504,346),
        {'arrival':(513,314),'player':(513,314),'reward':(351,277),'elite':(351,217),
         'enemies':[(351,217),(293,218),(411,216),(352,278)]},
        'Four column feet frame the bell arena. Its single visible stair opening advances to a fresh node after the encounter; it never returns to the source room.'),
    'boss_01_drowned_cathedral': room(
        '溺没主教座堂','boss',
        [(389,133),(802,255),(803,270),(737,313),(737,359),(699,384),(676,361),(450,434),(45,234)],
        [obstacle('altar_step_and_rear_rubble',[(361,137),(398,128),(469,143),(566,178),(617,198),(615,213),(590,220),(566,208),(446,168),(390,155)]),
         obstacle('left_fallen_column_rubble',[(343,133),(360,126),(405,141),(408,153),(393,159),(361,148)]),
         obstacle('north_column',diamond(378,181,14,8)),
         obstacle('west_column',diamond(188,244,15,9)),
         obstacle('south_west_column',diamond(264,300,16,9)),
         obstacle('south_column',diamond(405,357,17,10)),
         obstacle('east_column',diamond(620,278,17,10)),
         obstacle('left_pews_and_organ_base',[(143,187),(166,177),(209,184),(245,190),(284,179),(305,187),(300,199),(264,210),(211,198),(177,200)]),
         obstacle('left_candle_stand',diamond(150,225,8,5)),
         obstacle('right_candle_stand',diamond(677,235,8,5)),
         obstacle('right_pews_base',[(676,267),(695,258),(774,283),(777,295),(761,303),(705,289)]),
         obstacle('front_cargo_rope_base',[(513,414),(534,399),(551,396),(581,402),(582,411),(551,425)])],
        (716,356),None,
        {'arrival':(659,334),'player':(659,334),'reward':(430,294),'bishop':(425,253),
         'enemies':[(425,253)]},
        'Large cathedral climax arena. Four small pillars, pew feet, altar rubble and foreground cargo are solid. The central compass mosaic is entirely walkable; no navigation exit is presented before victory.'),
    'blessing_01_sealed_sanctuary': room(
        '封印圣所','blessing',
        [(319,104),(611,224),(524,274),(528,304),(469,337),(454,320),(328,365),(34,218)],
        [obstacle('north_column',diamond(320,144,24,12)),
         obstacle('west_column',diamond(173,226,27,14)),
         obstacle('east_column',diamond(479,242,27,14)),
         obstacle('south_column',diamond(326,313,28,15)),
         obstacle('sealed_altar_base',[(274,223),(326,204),(390,225),(391,240),(335,256),(273,237)]),
         obstacle('left_anchor_cargo',[(105,239),(123,229),(156,242),(178,247),(171,254),(135,256)]),
         obstacle('right_candle_bowls',[(539,233),(552,226),(565,230),(580,224),(587,229),(576,238),(559,244),(540,241)]),
         obstacle('back_left_cabinet',diamond(68,211,22,11))],
        (492,311),(473,181),
        {'arrival':(463,288),'player':(463,288),'reward':(355,271)},
        'Four column feet and the central altar stay solid. Blessing interaction is on the floor in front of the altar, with free circulation on both sides.'),
    'rest_01_lamplit_basin': room(
        '灯守休整池','rest',
        [(320,92),(603,233),(338,378),(204,296),(185,307),(136,278),(139,266),(34,213)],
        [obstacle('north_column',diamond(320,139,24,12)),
         obstacle('west_column',diamond(177,228,25,13)),
         obstacle('east_column',diamond(475,228,24,13)),
         obstacle('south_column',diamond(318,319,27,15)),
         obstacle('rest_basin_stone_rim',[(253,194),(302,169),(350,190),(350,210),(302,235),(254,212)]),
         obstacle('rest_table_base',[(320,233),(359,214),(376,220),(377,229),(334,248),(320,244)]),
         obstacle('back_left_supplies',[(145,157),(161,148),(213,137),(230,146),(213,157),(171,170)]),
         obstacle('back_right_supplies',[(356,128),(368,120),(421,141),(421,149),(407,153)])],
        (173,282),(460,177),
        {'arrival':(196,260),'player':(196,260),'sanRestore':(369,259)},
        'The central recovery basin is a solid stone rim; recovery interaction stands beside the lamp table. Left stair entry and back arch exit are separated.'),
    'shop_01_manifest_exchange': room(
        '舱单交易所','shop',
        [(260,112),(515,202),(453,236),(453,260),(402,292),(387,278),(291,307),(39,196)],
        [obstacle('central_trade_counter_base',[(229,157),(337,191),(338,207),(310,218),(229,184)]),
         obstacle('north_west_scale_column',diamond(253,143,13,7)),
         obstacle('north_east_scale_column',diamond(336,177,14,8)),
         obstacle('south_west_column',diamond(193,192,21,10)),
         obstacle('south_east_column',diamond(317,245,23,12)),
         obstacle('left_wall_cargo',[(81,176),(99,166),(151,174),(164,181),(159,190),(111,194)]),
         obstacle('back_shelf_base',[(194,142),(213,132),(244,125),(247,138),(213,152)]),
         obstacle('right_wall_goods',[(384,190),(398,181),(475,202),(479,211),(461,220),(419,211)])],
        (421,259),(394,174),
        {'arrival':(393,242),'player':(393,242),'vendor':(267,235)},
        'Trade counter and hanging-scale pillars are whole solid footprints. The vendor interaction is on the public side of the counter; both side aisles connect.'),
    'treasure_01_sealed_reliquary': room(
        '封缄圣遗库','treasure',
        [(276,113),(519,220),(319,307),(188,254),(166,277),(145,291),(104,276),(119,255),(137,234),(36,191)],
        [obstacle('north_column',diamond(277,139,26,13)),
         obstacle('west_column',diamond(183,195,28,14)),
         obstacle('east_column',diamond(397,229,29,14)),
         obstacle('reliquary_plinth',[(229,192),(283,169),(347,200),(347,217),(300,240),(229,211)]),
         obstacle('left_wall_cargo',[(76,175),(95,164),(151,156),(160,168),(139,181),(97,190)]),
         obstacle('right_wall_supplies',[(439,208),(450,198),(490,209),(495,219),(482,225),(452,220)])],
        (148,265),(148,265),
        {'arrival':(175,233),'player':(175,233),'chest':(284,256),'reward':(284,256)},
        'Single stair opening is both entry and forward exit after the chest. Chest interaction is in front of the solid reliquary plinth; it cannot return to an earlier graph node.'),
}


# Full-object rectangles in LOGICAL image pixels, not visual pixels. Every layer
# uses the same foot value; runtime may alpha-cut the composite through all four
# layers. Rectangles are ordered: the first claim owns any overlapping pixel.
OCCLUDERS = {
    'combat_01_drydock': [
        ('left_capstan',(66,105,80,59),157),('back_cargo',(479,142,92,57),194),
        ('front_anchor_cargo',(380,270,91,69),331),('ship_cradle',(68,10,202,133),137)],
    'combat_02_chain_foundry': [
        ('left_coal_cart',(42,166,70,47),210),('left_barrel_crank',(117,110,57,71),175),
        ('right_coal_cart',(534,187,66,54),235),('back_coal_cart',(359,95,44,29),121),
        ('left_furnace',(9,45,116,151),183),('right_furnace',(509,8,124,197),199),
        ('back_crane',(247,18,136,98),111)],
    'combat_03_quarantine_market': [
        ('middle_fish_counter',(152,131,147,68),192),('front_fish_counter',(116,199,119,60),251),
        ('left_baskets',(105,175,59,44),214),('left_net_winch',(74,117,70,69),177),
        ('rear_fish_stalls',(113,24,163,124),141),('rear_right_stalls',(266,68,122,77),139),
        ('front_anchor_nets',(424,271,54,44),309),('exit_cargo',(530,184,40,26),204)],
    'combat_04_tide_archive': [
        ('north_map_table',(210,149,131,85),228),('south_map_table',(330,195,130,82),271),
        ('left_scroll_cabinet',(61,117,69,76),187),('rear_long_map_cabinet',(133,80,136,99),173),
        ('rear_scroll_rack',(259,54,42,62),112),('rear_short_cabinet',(307,80,57,51),126),
        ('right_cargo',(516,175,76,62),228),('front_anchor_cargo',(415,288,62,57),335)],
    'combat_05_broken_observatory': [
        ('armillary',(70,28,140,153),171),('telescope_cargo',(514,131,88,96),219),
        ('front_rope_coil',(371,293,75,45),328)],
    'elite_01_bell_chapel': [
        ('north_west_column',(215,142,44,74),210),('north_east_column',(450,142,47,75),211),
        ('south_west_column',(211,234,48,78),305),('south_east_column',(449,232,51,82),306),
        ('bell_frame',(286,37,112,124),156),('clapper',(380,143,55,31),168),
        ('rear_pew',(492,161,67,47),201),('right_wall_cargo',(560,173,67,66),230)],
    'boss_01_drowned_cathedral': [
        ('north_column',(362,136,31,55),185),('west_column',(174,196,31,58),249),
        ('south_west_column',(248,256,32,55),304),('south_column',(387,309,38,60),362),
        ('east_column',(602,225,37,65),282),('west_pews',(187,152,120,60),204),
        ('organ_cargo',(124,95,124,109),197),('east_pews',(672,237,108,69),297),
        ('front_cargo',(509,355,79,72),418)],
    'blessing_01_sealed_sanctuary': [
        ('north_column',(293,59,54,98),150),('west_column',(146,134,58,107),234),
        ('east_column',(452,151,58,107),250),('south_column',(296,226,62,104),322),
        ('sealed_altar',(268,150,128,109),248),('left_anchor_cargo',(100,207,82,50),249),
        ('right_candle_bowls',(535,185,65,61),238),('left_wall_cabinet',(48,179,38,45),213)],
    'rest_01_lamplit_basin': [
        ('north_column',(293,66,53,88),146),('west_column',(152,156,54,88),235),
        ('east_column',(450,150,52,94),235),('south_column',(291,240,57,97),327),
        ('stone_basin',(249,170,105,66),226),('lamp_table',(319,175,72,75),241),
        ('back_left_supplies',(138,107,94,66),162),('back_right_supplies',(354,64,71,89),146)],
    'shop_01_manifest_exchange': [
        ('south_west_column',(174,117,40,83),196),('south_east_column',(293,202,49,56),251),
        ('north_west_scale_column',(239,59,29,93),147),('north_east_scale_column',(322,107,29,80),181),
        ('trade_counter',(224,112,120,110),213),('left_wall_cargo',(76,127,87,68),187),
        ('back_shelf',(191,80,61,77),147),('right_wall_goods',(380,144,102,79),215)],
    'treasure_01_sealed_reliquary': [
        ('north_column',(249,61,55,95),147),('west_column',(156,104,56,104),201),
        ('east_column',(369,141,59,103),235),('reliquary',(225,149,126,93),234),
        ('left_wall_cargo',(74,121,84,71),182),('right_wall_supplies',(435,162,65,64),221)],
}


def authored_metadata(room_id, spec):
    if room_id == 'boss_01_drowned_cathedral':
        revised = ROOT / 'gdd/design/art/source/boss_cathedral_rebuild_2026_10_25/layout.json'
        if revised.exists():
            return json.loads(revised.read_text(encoding='utf-8-sig'))
    visual = Image.open(ASSETS / room_id / 'composite.png').size
    assert visual[0] % 3 == visual[1] % 3 == 0
    w, h = (n // 3 for n in visual)
    metadata = {
        'id': room_id, 'name': spec['name'], 'type': spec['type'],
        'logicalSize': [max(1, round(w/32)), max(1, round(h/32))],
        'canvasPx': [w, h], 'originPx': [w//2, 0], 'artScale': 1.0,
        'visualPixelsPerLogicalPixel': 3,
        'visualOccluderCoordinateSpace': 'logicalPixels',
        'visualOccluders': [{'name':name,'rectPx':list(rect),'footYPx':foot,'layer':'all'}
                            for name,rect,foot in OCCLUDERS.get(room_id,[])],
        'walkablePolygonPx': [{'x':x,'y':y} for x,y in spec['floor']],
        'obstaclePolygonsPx': spec['obstacles'],
        'doors': [door(*spec['entry'])] if spec['entry'] else [],
        'markers': {key: [{'screenFootPx':list(p)} for p in value]
                    if key == 'enemies' else {'screenFootPx':list(value)}
                    for key, value in spec['markers'].items()},
        'layoutAuthoring': {
            'author': 'Shen Hanyang', 'date': '2026-10-20',
            'coordinateSpace': 'logical image pixels; visual pixels / 3; y down',
            'navigation': 'forward only; entry never returns to a visited node',
            'playerClearanceRadiusPx': PLAYER_RADIUS,
            'requiredLocalRoutes': {name:{key:list(value) for key,value in route.items()}
                                    for name,route in spec['routes'].items()},
            'notes': spec['notes'],
            'reviewScope': 'Authored art registration plus deterministic clearance/connectivity QA. Runtime playthrough is a separate check.'
        }
    }
    if spec['exit']:
        # Treasure uses one physical opening for arrival and onward navigation.
        if spec['entry'] == spec['exit']:
            metadata['doors'][0]['to'] = 'next'
        else:
            metadata['doors'].append(door(*spec['exit'], exit=True))
    return metadata


def xy(points):
    return [(p['x'],p['y']) for p in points]


def mask_for(meta, radius=PLAYER_RADIUS):
    mask = Image.new('L', tuple(meta['canvasPx']), 0)
    draw = ImageDraw.Draw(mask)
    draw.polygon(xy(meta['walkablePolygonPx']), fill=255)
    for ob in meta['obstaclePolygonsPx']:
        draw.polygon(xy(ob['points']), fill=0)
    # Disk erosion guarantees a player with the recorded logical radius stays on floor.
    safe = mask.copy()
    for dy in range(-math.ceil(radius), math.ceil(radius)+1):
        for dx in range(-math.ceil(radius), math.ceil(radius)+1):
            if dx*dx+dy*dy <= radius*radius:
                shifted = Image.new('L', mask.size, 0)
                shifted.paste(mask, (dx,dy))
                safe = ImageChops.darker(safe,shifted)
    return mask, safe


def flood(safe, origin):
    w,h=safe.size
    pixels=safe.tobytes()
    start=origin[1]*w+origin[0]
    seen=bytearray(w*h)
    queue=deque()
    if pixels[start]:
        seen[start]=1
        queue.append(start)
    while queue:
        p=queue.popleft()
        px,py=p%w,p//w
        for nx,ny in ((px-1,py),(px+1,py),(px,py-1),(px,py+1)):
            if 0<=nx<w and 0<=ny<h:
                q=ny*w+nx
                if pixels[q] and not seen[q]:
                    seen[q]=1
                    queue.append(q)
    return seen


def orientation(a,b,c):
    return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])


def is_simple(poly):
    n=len(poly)
    for i in range(n):
        a,b=poly[i],poly[(i+1)%n]
        for j in range(i+2,n):
            if (j+1)%n==i:continue
            c,d=poly[j],poly[(j+1)%n]
            if orientation(a,b,c)*orientation(a,b,d)<0 and orientation(c,d,a)*orientation(c,d,b)<0:
                return False
    return True


def validate(meta, spec):
    mask, safe = mask_for(meta)
    w,h = safe.size
    pixels = safe.tobytes()
    targets = {key:list(value) for key,value in spec['markers'].items() if key != 'enemies'}
    targets.update({f'enemy_{i+1}':list(p) for i,p in enumerate(spec['markers'].get('enemies',[]))})
    targets.update({f'probe_{k}':list(v) for k,v in spec['probes'].items()})
    for i,d in enumerate(meta['doors']):
        targets['exit_trigger' if d.get('to') else 'entry_sill'] = d['screenEdgePx']
    origin = targets.get('arrival',targets.get('player'))
    seen = flood(safe,origin)
    checks = {}
    for name,point in targets.items():
        x,y = point
        inside=0<=x<w and 0<=y<h
        checks[name]={'point':point, 'hasPlayerClearance':bool(inside and pixels[y*w+x]),
                      'reachableFromArrival':bool(inside and seen[y*w+x])}
    failures=[name for name,result in checks.items() if not result['hasPlayerClearance'] or not result['reachableFromArrival']]
    polygons=[('floor',xy(meta['walkablePolygonPx']))]+[(ob['name'],xy(ob['points'])) for ob in meta['obstaclePolygonsPx']]
    geometry_checks={name:is_simple(points) for name,points in polygons}
    failures.extend('self_intersection_'+name for name,result in geometry_checks.items() if not result)
    enemy_checks={}
    if spec['markers'].get('enemies'):
        radius={'combat':7.2,'elite':10.2,'boss':13.8}[spec['type']]
        _,actor_safe=mask_for(meta,radius)
        actor_pixels=actor_safe.tobytes()
        actor_seen=flood(actor_safe,origin)
        actor_targets={f'enemy_{i+1}':p for i,p in enumerate(spec['markers']['enemies'])}
        # Both drydock bridges must also admit ordinary enemy bodies, not only
        # a player capsule; elite/boss are used only in their own room types.
        actor_targets.update({f'probe_{k}':v for k,v in spec['probes'].items() if k!='left_aisle'})
        for name,(x,y) in actor_targets.items():
            enemy_checks[name]={'point':[x,y], 'radiusPx':radius,
                                'hasBodyClearance':bool(actor_pixels[y*w+x]),
                                'reachableToPlayer':bool(actor_seen[y*w+x])}
        failures.extend('enemy_body_'+name for name,r in enemy_checks.items() if not r['hasBodyClearance'] or not r['reachableToPlayer'])
    # A globally reachable bridge marker may be reached by circling around the
    # other bridge. Clip to each authored corridor to prove that bridge itself
    # admits the complete player body from one bank to the other.
    route_checks={}
    for name,route in spec['routes'].items():
        corridor=Image.new('L',safe.size,0)
        ImageDraw.Draw(corridor).rectangle(route['boundsPx'],fill=255)
        local_safe=ImageChops.darker(safe,corridor)
        local_seen=flood(local_safe,route['start'])
        x,y=route['end']
        passed=bool(local_safe.getpixel(route['start']) and local_seen[y*w+x])
        route_checks[name]={'start':list(route['start']),'end':list(route['end']),
                            'boundsPx':list(route['boundsPx']),'radiusPx':PLAYER_RADIUS,
                            'reachableWithinCorridor':passed}
        if not passed:failures.append('local_route_'+name)
    hazard_points={
        'combat_01_drydock':{'upper_water':(277,134),'middle_water':(240,207),'lower_water':(268,267)},
        'combat_03_quarantine_market':{'central_open_water':(255,220)},
        'combat_05_broken_observatory':{'open_crescent':(221,213)},
    }.get(meta['id'],{})
    hazard_checks={name:{'point':list(p),'blocked':not bool(mask.getpixel(p))} for name,p in hazard_points.items()}
    failures.extend('hazard_walkable_'+name for name,r in hazard_checks.items() if not r['blocked'])
    report={'id':meta['id'], 'status':'PASS' if not failures else 'FAIL',
            'logicalCanvasPx':[w,h], 'visualCanvasPx':[w*3,h*3],
            'coordinateScale':3, 'playerClearanceRadiusPx':PLAYER_RADIUS,
            'gridStepPx':1, 'reachableSafePixelCount':sum(seen),
            'totalSafePixelCount':sum(bool(v) for v in pixels),
            'obstacleCount':len(meta['obstaclePolygonsPx']), 'targets':checks,
            'simplePolygonChecks':geometry_checks,'enemyBodyChecks':enemy_checks,'hazardChecks':hazard_checks,
            'localRouteChecks':route_checks,
            'failures':failures,
            'artSha256':hashlib.sha256((ASSETS/meta['id']/'composite.png').read_bytes()).hexdigest()}
    return report, mask, safe


def annotate(meta, spec, report, mask, safe):
    image = Image.open(ASSETS/meta['id']/'composite.png').convert('RGBA')
    overlay = Image.new('RGBA',image.size,(0,0,0,0))
    draw = ImageDraw.Draw(overlay)
    def scale(points): return [(x*3,y*3) for x,y in points]
    floor=scale(xy(meta['walkablePolygonPx']))
    draw.polygon(floor,fill=(30,200,90,18),outline=(80,255,110,255),width=5)
    for i,ob in enumerate(meta['obstaclePolygonsPx']):
        p=scale(xy(ob['points']))
        draw.polygon(p,fill=(255,45,55,90),outline=(255,70,80,255),width=4)
        center=(sum(v[0] for v in p)/len(p),sum(v[1] for v in p)/len(p))
        draw.text(center,str(i+1),fill='white',stroke_width=2,stroke_fill='black')
    try: font=ImageFont.truetype('C:/Windows/Fonts/consola.ttf',20)
    except OSError: font=ImageFont.load_default()
    for label,result in report['targets'].items():
        x,y=scale([result['point']])[0]
        color=(255,220,60,255) if label.startswith('enemy') else (100,220,255,255)
        if label.startswith('probe'):color=(220,180,255,255)
        if not result['reachableFromArrival']: color=(255,0,255,255)
        draw.ellipse((x-15,y-15,x+15,y+15),outline=color,width=4)
        draw.text((x+18,y-20),label,fill=color,font=font,stroke_width=2,stroke_fill='black')
    for d in meta['doors']:
        x,y=scale([d['screenEdgePx']])[0]
        rx,ry=(s*1.5 for s in d['triggerSizePx'])
        draw.rectangle((x-rx,y-ry,x+rx,y+ry),outline=(50,255,255,255),width=5)
    draw.rectangle((0,0,image.width,50),fill=(0,0,0,220))
    draw.text((12,12),f"{meta['id']} | {report['status']} | GREEN floor / RED blockers / CYAN entry-exit / YELLOW enemies | visual=logical*3",font=font,fill='white')
    image=Image.alpha_composite(image,overlay)
    image.convert('RGB').save(EVIDENCE/f"{meta['id']}-layout.png")
    # Small binary evidence distinguishes floor pixels from radius-clear pixels.
    safe.convert('RGB').resize((safe.width*2,safe.height*2),Image.Resampling.NEAREST).save(EVIDENCE/f"{meta['id']}-clearance.png")


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--verify',action='store_true')
    parser.add_argument('--room',choices=sorted(ROOMS))
    args=parser.parse_args()
    EVIDENCE.mkdir(parents=True,exist_ok=True)
    reports=[]
    for room_id,spec in ROOMS.items():
        if args.room and args.room!=room_id:continue
        meta=authored_metadata(room_id,spec)
        target=ASSETS/room_id/'room.json'
        if args.verify:
            assert json.loads(target.read_text(encoding='utf-8-sig'))==meta, f'Stale metadata: {target}'
        else:
            target.write_text(json.dumps(meta,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
        report,mask,safe=validate(meta,spec)
        reports.append(report)
        if not args.verify:annotate(meta,spec,report,mask,safe)
        print(room_id,report['status'],', '.join(report['failures']))
    summary={'author':'Shen Hanyang','date':'2026-10-20','method':f'Hand-registered ground silhouettes and prop feet; one-pixel flood fill on radius-{PLAYER_RADIUS} disk-eroded walkable masks. Annotation only; original art unchanged.',
             'status':'PASS' if all(r['status']=='PASS' for r in reports) else 'FAIL',
             'runtimePlaytest':False,'rooms':reports}
    if not args.verify:
        suffix=f'-{args.room}' if args.room else ''
        (EVIDENCE/f'connectivity-report{suffix}.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    if any(r['status']!='PASS' for r in reports):raise SystemExit(1)


if __name__=='__main__':main()
