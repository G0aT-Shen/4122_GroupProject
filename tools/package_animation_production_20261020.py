"""Build animation tasks and complete prompts with existing reference art.

Per user instruction, deity sigils are prompt-only; no new badges are generated.
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont
from collections import Counter
import hashlib
import html
import json
import math
import re
import shutil
import subprocess
import textwrap
import zipfile
from html.parser import HTMLParser
from urllib.parse import unquote
from split_animation_production_20261020 import build_deliveries

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'gdd/design/art/source/animation_production_2026_10_20'
REF = OUT / 'references'
PROMPTS = OUT / 'prompts'
SIGILS = OUT / 'sigils'
for directory in (OUT, REF, PROMPTS, SIGILS):
    directory.mkdir(parents=True, exist_ok=True)

sources = []
refs = {}


def register(name, source, role, crop=None, scale=None):
    src = ROOT / source
    im = Image.open(src).convert('RGBA')
    if crop:
        im = im.crop(crop)
    if scale:
        im = im.resize((im.width * scale, im.height * scale), Image.Resampling.NEAREST)
    dst = REF / name
    im.save(dst)
    refs[name] = role
    sources.append(dict(file=f'references/{name}', source=source, role=role,
                        method='first-frame crop, nearest-neighbor only' if crop else 'existing image copied as RGBA',
                        sourceSha256=hashlib.sha256(src.read_bytes()).hexdigest(), size=list(im.size)))
    return name


for suffix, label in [('f', '正面，屏幕下'), ('b', '背面，屏幕上'), ('s', '右侧，屏幕右')]:
    name = register(f'hero-{suffix}-current.png', f'Assets/_Project/Resources/CA01VideoTrial/idle_{suffix}.png',
                    f'当前已接入角色首帧：{label}；仅有三套方向，不能冒充八向完成', (0, 0, 256, 160))
    sprite = Image.open(REF / name).convert('RGBA')
    background = Image.new('RGBA', (1536, 864), '#B8BBBD')
    sprite = sprite.resize((1280, 800), Image.Resampling.NEAREST)
    background.alpha_composite(sprite, (128, 32))
    background.convert('RGB').save(REF / f'hero-{suffix}-upload.png')
    refs[f'hero-{suffix}-upload.png'] = f'由当前{label}首帧最近邻放大到纯灰底；可上传的身份参考，不是新方向定帧'
    sources.append(dict(file=f'references/hero-{suffix}-upload.png',
                        source=f'references/{name}', method='nearest-neighbor 5x, solid work background', size=[1536, 864]))

register('weapon-folded.png', 'gdd/design/art/source/ca01_video_generation/references/weapon_folded_s_reference.png', '现用潮钩杖折叠结构，仅作武器辅助参考')
register('weapon-deployed.png', 'gdd/design/art/source/ca01_video_generation/references/weapon_deployed_s_reference.png', '潮钩杖钩爪展开结构，只有铰链开合，长杆不伸缩')
register('home-environment.png', 'gdd/design/art/source/home_2026_10_20/home-square-furnished.png', '现行家图环境，不含角色；三房分隔和家具体量不重设计')
register('home-current.png', 'docs/evidence/current/home-integration-2026-10-20/home-overview.png', '已有实机总览；UI和标签仅用于位置说明，不烘焙进过场')
register('boarding-current.png', 'docs/evidence/current/home-integration-2026-10-20/ferry-final-frames/004.png', '现行程序登船阶段记录，沿用场景和人物比例；不是完整逐帧新动画')
register('sailing-current.png', 'docs/evidence/current/home-integration-2026-10-20/ferry-final-frames/018.png', '现行程序渡海运行记录，船夫身体与桨为分件摆动')
register('doctor-current.png', 'gdd/design/art/source/home_2026_10_20/exports/plague-doctor-idle-sw.png', '当前鸟嘴医生单方向Sprite；身份与体量参考')
register('ferryman-current.png', 'gdd/design/art/source/home_2026_10_20/exports/skeleton-ferryman-idle-sw.png', '当前骷髅船夫单方向Sprite；木桨与握持参考')
register('sun-portrait.png', 'gdd/design/art/source/deity_blessing_canvas_2026_10_20/sun-portrait-v1.png', '当前采用燧日立绘：日轮、灯杖、炽白遮面、金色垂饰')
register('night-portrait.png', 'gdd/design/art/source/deity_blessing_canvas_2026_10_20/night-portrait-v2.png', '用户认可缄夜v2：空白面纱、明确女性体态、深蓝垂幕；禁止退回老年男性轮廓')
register('maw-portrait.png', 'gdd/design/art/source/deity_blessing_canvas_2026_10_20/maw-portrait-v2.png', '当前采用噬渊立绘：暗腔遮面、非对称利齿、潮纹、覆鳞手臂')
register('blessing-current.png', 'docs/evidence/current/canvas-ui-2026-10-20/maw-choice-1920x1080.png', '现行赐福三卡构图：选择与接受分开，布局继续保持')
register('hud-current.png', 'docs/evidence/current/canvas-ui-2026-10-20/hud-1920x1080.png', '当前HUD版式；用于动画挂点、信息层级和遮挡检查')
register('navigation-current.png', 'docs/evidence/current/canvas-ui-2026-10-20/room-choice-1920x1080.png', '现行选房页面；只向前，不增加回访')
register('courtyard-current.png', 'docs/evidence/current/home-integration-2026-10-20/courtyard-arrival-final.png', '入口当前画面；角色/场景比例与到达位置参考')
register('combat-room.png', 'gdd/design/art/source/room_expansion_2026_10_20/previews/unity/combat_01_drydock.png', '现有干船坞环境，出生预告/战斗封门/清场/换房的代表房间')
register('boss-room.png', 'gdd/design/art/source/room_expansion_2026_10_20/previews/unity/boss_01_drowned_cathedral.png', '已接入主教座堂环境；不含正式Boss造型')
register('rest-room.png', 'gdd/design/art/source/room_expansion_2026_10_20/previews/unity/rest_01_lamplit_basin.png', '现行休整水盆间')
register('shop-room.png', 'gdd/design/art/source/room_expansion_2026_10_20/previews/unity/shop_01_manifest_exchange.png', '现行商店环境；购买机制仍待补')
register('treasure-room.png', 'gdd/design/art/source/room_expansion_2026_10_20/previews/unity/treasure_01_sealed_reliquary.png', '现行封存宝箱房；独特奖励选择仍待补')
register('boss-placeholder.png', 'Assets/_Project/Art/Sprites/drowned_port/bishop.png', '仅旧Boss占位图/当前比例证据，不是正式P1/P3造型参考')


runtime = Path.home() / '.cache/codex-runtimes/codex-primary-runtime/dependencies/node'
node = runtime / 'bin/node.exe'

tasks = []


def task(id, category, title, priority, status, refs_used, output, prompt, acceptance, dependency='', mode='video'):
    refs_used = list(refs_used)
    filename = f'{id}.txt'
    (PROMPTS / filename).write_text(textwrap.dedent(prompt).strip() + '\n', encoding='utf-8')
    tasks.append(dict(id=id, category=category, title=title, priority=priority, current=status,
                      references=refs_used, output=output, prompt=f'prompts/{filename}',
                      acceptance=acceptance, dependency=dependency, mode=mode))


STYLE = '沿用《雾港低语》现有暗调高精度像素风、清楚的硬边像素块和斜俯视游戏视角。靛蓝、青灰、骨白与旧黄铜为主，危险只少量用崩坏品红；没有Bloom、镜头光斑或周期性闪光。'
HERO = '主角是参考中的同一位缄默者：破宽檐帽、青灰高领围巾、破损长衣、分段黄铜机械左臂、黄铜靴尖，持黄铜机械潮钩杖。头身比例、衣物破口和手臂连接自然且连续；机械左臂属于角色解剖学左侧，换朝向不能换成另一只手。按参考保持同一只持杖手，不换手。黑钢杖杆、铜绿握带和黄铜铰轴长度恒定，仅钩爪铰链可开合。'
LOCK = '一条片只包含一个角色、一个方向、一个动作；正交镜头完全静止，不旋转、不推拉、不自动跟踪。全身、帽子、脚与武器完整留在安全框内，角色比例恒定。原地动作，角色根节点固定，世界位移由游戏控制。纯色浅灰工作背景，光照恒定，没有地面线、投影、文字、UI、敌人、道具和音效。源视频是抽帧素材，不把预览时长当作攻击判定时长。'
POST = '整理交付目标：256×160 RGBA单帧、二值透明、PPU48、左上坐标脚底锚点(128,132)、Unity Pivot(0.5,0.175)，Point、无压缩、无Mip。纯灰源视频需要另行去背；没有真正alpha不能冒充透明成品。'
DIRECTIONS = [('e', '右', '屏幕右，角色完整右侧面', 's'), ('ne', '右上', '屏幕右上，背面与右侧之间的45度背三分之四姿态', 'b'),
              ('n', '上', '屏幕上，完整背面', 'b'), ('nw', '左上', '屏幕左上，背面与左侧之间的45度背三分之四姿态', 'b'),
              ('w', '左', '屏幕左，角色完整左侧面', 's'), ('sw', '左下', '屏幕左下，正面与左侧之间的45度前三分之四姿态', 'f'),
              ('s', '下', '屏幕下，完整正面', 'f'), ('se', '右下', '屏幕右下，正面与右侧之间的45度前三分之四姿态', 'f')]

MOVES = {
    'walk': ('行走循环', '左右脚交替迈步，明确落脚、承重、抬腿，膝盖与骨盆自然衔接；衣摆小幅滞后，持杖稳定、钩爪折叠。连续完成相同完整步态，起止相位匹配，不滑步。目标抽取12帧、18fps，可重定时。'),
    'run': ('跑步循环', '身体适度前倾，交替蹬地抬膝，有短暂腾空和落地缓冲；衣摆随运动方向后扬，帽子牢固，武器靠身稳定、钩爪折叠，不把杖当拐杖。连续完整跑步循环，首尾相位匹配。目标16帧、24fps，可重定时。'),
    'dash': ('冲刺闪避', '静止0.4秒后迅速压低重心、后脚蹬地、躯干低姿掠行、前脚落地缓冲，再回到同方向待机，只做一次；根节点固定，不翻滚或翻筋斗。钩爪折叠，无残影和拖尾，位移/无敌由游戏负责。目标10帧，映射现有冲刺时长。'),
    'attack': ('第一击横扫', '静止0.4秒，屈膝与腰肩反拧，折叠潮钩杖沿面朝方向前方完成一次横扫；武器绕稳定握点划弧，发力、接触、收势清楚，再回待机。只有一次横扫，不接后两招；无特效、目标或打击火花。'),
    'attack2': ('第二击回钩', '静止0.4秒，向朝向前方送杖，黄铜钩爪机械展开，肩腰反向发力将钩头沿前方弧线拉回，明确拉拽阻力；折钩收回同方向待机。只做一次回钩，杆长不变，无敌人或被拉物体。'),
    'attack3': ('第三击重砸', '静止0.4秒，屈膝举杖，钩爪展开，肩腰腿共同将钩头砸向本朝向前下方地面高度；接触瞬间下沉与短停、轻回弹、起身折钩回待机。只重砸一次，不做回旋，不生成裂地/尘土/光环。'),
    'charge': ('蓄力举杖持姿', '静止0.4秒，屈膝举杖、展开钩爪，进入稳定蓄力姿势后保持至少1秒，停在该姿势结束，不释放、不回待机。手、肩、肘、杖连接稳定，不抖动，方便游戏维持末帧。'),
    'charge_release': ('蓄力释放', '首帧严格从同方向已定的举杖蓄力末姿开始，只做一次沿前下方的强力重砸、接触短停、回弹、折钩回待机；不能再重复举杖蓄力。武器接触帧需要可明确定位，无能量球/冲击环/镜头震动。'),
    'hit': ('受击', '静止0.4秒，来自前方的一次短促撞击使胸肩后缩、膝盖缓冲，机械臂绷紧；握杖不断开，随后稳住回同方向待机。角色根节点不后退，不倒地，无血液、闪白、红色覆盖或攻击者。'),
    'death': ('倒地死亡', '静止0.4秒后失去支撑，膝盖弯曲、头肩垂下，跪落并向本视角可读一侧倒伏；潮钩杖随持杖手降至地面，最后保持倒地静止到结束，不站起、不复活、不淡出。躯干轮廓可离开站立脚点，根节点不产生世界位移。'),
    'interact': ('短交互', '静止0.4秒，双脚稳住，身体小幅前倾，空闲手向面朝方向做一次短促触碰确认，再收手回待机；持杖手保持握住折钩武器，不换手、不做攻击，不生成交互对象。'),
    'whirl': ('义肢回旋终结', '静止0.4秒后以脚底根点为中心，腰肩带动潮钩杖完成一整周清楚的回旋横扫，覆盖前后左右，末端收回原朝向待机。手、臂和杖完整连接；转身过程保持机械左臂归属，不只挥前方，不加特效。只做一次回旋，根节点固定。'),
    'rend': ('义肢撕裂', '静止0.4秒，机械臂关节蓄紧，朝向前方送出展开的钩爪，以短促有力的斜向回拉做一次撕裂，明确伸、钩、拉、收四阶段，再折钩回待机。不同于第三击下砸；不生成敌人和血液，杖杆不变形。')
}

for direction, cn, facing, old in DIRECTIONS:
    current = '现有正面/背面/右侧可作身份参考，缺独立八向映射；不能沿用水平镜像冒充机械左臂正确的左向动作'
    task(f'H01-{direction}', '主角八向', f'{cn}向定帧', 'P0', current,
         [f'hero-{old}-upload.png', 'weapon-folded.png'], f'keyframe_{direction}.png；256×160',
         f'{STYLE}\n{HERO}\n制作同一角色的一张独立待机定帧。目标朝向：{facing}。保持游戏斜俯视摄影高度，不能通过旋转相机形成朝向。不要把右向图直接水平翻转制造左向；真实换身体朝向，机械左臂与持杖手归属保持。钩爪折叠，待机静止，不添加呼吸动画。输出单人全身、纯灰底工作参考，不拼图、不写方向文字。\n{POST}',
         '八向一圈轮廓连贯；45°斜向不是正/背/侧图替代；脚底、身高、握持和机械左臂一致。', mode='image')
    for action, (label, movement) in MOVES.items():
        base = action in ('walk', 'run', 'dash')
        cat = '主角八向' if base else '战斗与交互动作'
        prio = 'P0' if base else 'P1'
        task(f'H-{action}-{direction}', cat, f'{cn}向{label}', prio,
             '当前仅f/b/s三方向动作，左向镜像；义肢专用动作未独立制作' if action in ('whirl','rend') else '有旧三方向动作可复用节奏，但八向独立素材与接入尚未完成',
             [f'hero-{old}-upload.png', 'weapon-deployed.png' if action in ('attack2','attack3','charge','charge_release','whirl','rend') else 'weapon-folded.png'],
             f'{action}_{direction}独立RGBA序列；最终时长服从玩法',
             f'{STYLE}\n{HERO}\n主首帧使用已经认可的keyframe_{direction}.png，保持目标朝向：{facing}。{movement}\n{LOCK}\n建议模型源视频约4–5秒，24fps或最高可用清晰度；只做规定动作，不重复增加动作。{POST}',
             '八向同速、无滑步/跳脚；帽檐/衣摆/武器不漂移，进入、循环、停止、受击与攻击衔接自然；攻击有效帧对齐真实判定。',
             f'先完成并认可H01-{direction}的keyframe_{direction}.png；包内是当前身份参考，尚无该新方向定帧。')

SCENE_LOCK = STYLE + '保持参考场景建筑、家具、门位、角色身份和比例；不增加剧情人物或改写情节。镜头仅做克制的短移动，不做旋转、景深模糊、写实电影质感或快速闪切。字幕、台词、按键和游戏UI由Unity叠加，不烘焙在视频里，不生成音效或配音。每条是独立镜头小样，最终游戏内演出由分层场景、角色序列和Unity时序组成。'

CUTSCENES = [
 ('C01', '归家苏醒', ['home-environment.png','hero-f-upload.png'], '已可归家，缺专门苏醒/起身镜头', '4–6秒', '从家中回潮台附近的静止画面开始。主角先垂首/单膝支撑，手指收拢，双脚重新站稳，最后回到可操作待机。环境灯光稳定，镜头短暂停留后交还控制。只表达雾中归来，不发明溺水、复活术或他人施救。'),
 ('C02', '调查桌与钟楼草图', ['home-environment.png','hero-f-upload.png'], '已有调查与档案文字，缺短调查演出', '3–4秒', '主角在当前调查桌前停步，空闲手展开旧草图，视线落在页上，轻压纸角后收手。只用笔迹、纸和主角反应制造悬念，不生成可读文字、不展示未知真相。'),
 ('C03', '走向船舷并登船', ['boarding-current.png','hero-s-upload.png','ferryman-current.png'], '有程序位移，主角仍复用行走/交互', '3–4秒', '角色从当前栈桥走到船沿，减速停步，空闲手扶住船舷，先一脚试踏再转移重心，另一脚跟入船，站稳后回身。船只作细小受力摆动；脚准确落在船板，衣摆不穿船体，武器靠身，船夫保持已有位置。'),
 ('C04', '落座与船上回应', ['boarding-current.png','hero-s-upload.png','ferryman-current.png'], '船上交谈已存在，缺专用落座与回应动作', '3秒', '主角在船内转向船夫，屈膝落座，持杖贴身，空闲手扶船沿。船夫转头并短促点头回应，木桨保持握持。留出自然对话停顿，不自行生成台词。'),
 ('C05', '撑离码头并驶入雾中', ['sailing-current.png','home-environment.png','ferryman-current.png'], '已有3.6秒程序离岸，桨为分件绕握点摆动', '4–5秒', '船夫将木桨先探入水中，肩、肘、躯干共同发力，完成两次有限撑桨，收桨时水纹向后扩散；船体、乘客、船夫一起缓慢离岸。镜头克制跟随，末段由潮雾遮住船身，作为场景切换遮罩。主角保持落座，不滑出船。'),
 ('C06', '抵达潮蚀庭院并交还控制', ['courtyard-current.png','hero-b-upload.png'], '已有黑场抵达，缺抵达动作与入场节奏', '2–3秒', '雾层从脚边退开，主角在现有入口落脚位置站稳，抬头看向庭院中央，握杖回待机。镜头先显出脚下可走地面再稳定到当前游戏构图，最后明确交还控制，不在交还前生成危险敌人。'),
 ('C07-sun', '燧日首次显现', ['sun-portrait.png','blessing-current.png'], '已有立绘会面和文字，缺徽记至立绘的完整显现演出', '3–4秒', '以已设计的燧日徽记为起点，日轮轮辐分段显现，中央炽白遮面轮廓凝定，立绘由金色布幕般的硬边遮罩展开。保留现有日轮、灯杖、衣袍与无五官遮面，庄严、神性、克制。结束停在当前会面构图。'),
 ('C07-night', '缄夜首次显现', ['night-portrait.png','blessing-current.png'], '已有认可女性立绘与文字，缺垂幕式显现演出', '3–4秒', '先出现缄夜徽记的覆面帘形，冷色垂幕缓慢分开，露出认可v2立绘的修长女性肩颈、腰身与长裙，面纱始终完全空白、不显眼鼻口。只做一次有限展幕，安静、神秘、压迫而非惊吓。结束稳定，不循环呼吸。'),
 ('C07-maw', '噬渊首次显现', ['maw-portrait.png','blessing-current.png'], '已有立绘会面和声音，缺暗腔/潮纹式显现演出', '3–4秒', '从噬渊徽记的非对称齿弧开始，一层暗潮形遮罩向外退去，出现现有覆鳞、暗腔遮面、利齿与下摆潮纹立绘；空腔保持纯暗，不补眼珠或人脸。压迫感来自体量与停顿，不用放大弹跳或连续闪光。'),
 ('C08', 'Boss入场', ['boss-room.png','boss-placeholder.png'], '有出场文字，正式Boss造型与登场镜头未完成', '4–5秒', '镜头稳定在现有主教座堂，正式P1主教在祭坛前停止布道，权杖轻落地，胸口静态暖色心核露出，随后朝玩家方向进入战斗待机。保持固定心核位置、半人半鱼法袍轮廓；不使用旧40×56占位图当正式造型。结束后血条出现并交还操作。'),
 ('C09', 'Boss真身转化', ['boss-room.png','boss-placeholder.png'], '已有一次240→480回血、P3锁定和音乐切换，缺正式形态转化', '2–3秒', '严格从已认可P2末姿转入已认可P3：主教口型停止、法袍沿已有裂口分开，鱼首、多眼和蹼状长臂在原身体连接点展开，心核原位置不变而可见面积扩大约两倍，最后定住真身战斗姿态。不换成另一种怪、不液化、不靠闪白隐藏变形。'),
 ('C10', '死亡至归家', ['hero-f-upload.png','home-environment.png'], '死亡帧与回家流程存在，缺连续镜头连接', '两个镜头各2–3秒', '第一镜：主角失去支撑倒地后保持静止，潮雾由低处覆盖；第二镜：相同雾纹从家中回潮台退开，接归家苏醒动作。两镜分别输出，靠雾遮罩衔接；不把死亡世界坐标与家坐标放在同一连续运动镜头，不自行解释复生原因。'),
 ('C11', 'Boss落幕与胜利归程', ['boss-room.png','home-environment.png'], '已有胜利文字和回家，缺落幕视觉', '4–5秒', '正式Boss失去支撑，心核的静态暖色块逐渐被裂袍遮住，浅潮退下露出石地；主角收杖站稳。结尾短停留接归家转场，奖励先由玩法结算，不生成额外战利品或结局真相。'),
 ('C12', '医生装配义肢', ['doctor-current.png','home-environment.png','hero-f-upload.png'], '装配功能已接，医生为单方向静态', '3–4秒', '在既有手术椅与工作台之间，医生俯身检查主角机械左臂，用工具做一次短调整，关节锁合后收手；主角抬臂屈伸一次，回待机。保持鸟嘴面具、完整长袍与现有体量；不血腥，不拆卸人体组织，不改造型。')
]
for id, title, r, status, duration, motion in CUTSCENES:
    dependency = '先完成并认可正式P1/P2/P3造型与关键姿态；现有占位图仅作尺寸证据，不能当正式Boss首帧。' if id in ('C08','C09','C11') else '主角方向定帧、相应交互动作和NPC动作完成后，再做最终镜头；可先做镜头节奏小样。'
    if id.startswith('C07-'):
        dependency = '先根据对应I系列提示词制作并认可神明徽记，再做显现镜头；现有立绘沿用，本包不生成徽记。'
    task(id, '剧情与据点过场', title, 'P1', status, r,
         duration+'；16:9镜头小样＋分层/角色序列交付', SCENE_LOCK+'\n'+HERO+'\n'+motion+'\n拍摄范围只包含本镜头，禁止自动剪辑到其他剧情。',
         '可跳过、可重入、首次与重复播放有区别；退出/死亡/载入中断后恢复正确控制、相机、音量与碰撞；不重复结算或提前暴露神名。', dependency)

for phase, detail in [('p1','半人半鱼的主教，破裂法袍、潮蚀权杖、胸口静态暖色心核；教条肃穆。'),
                      ('p2','同一主教法袍浸湿加深，权杖抬起，独立触须层有限展开；心核位置和尺寸与P1一致。'),
                      ('p3','同一主教完全暴露鱼首、多眼、蹼状长臂，去人格化比例；心核原位置不变，面积扩大两倍，仍为静态色块。')]:
    task(f'BOSS-{phase}', '正式Boss前置', f'正式Boss {phase.upper()}定帧', 'P1', '旧bishop仅40×56/PPU24占位；正式分层造型未完成', ['boss-room.png','boss-placeholder.png'],
         '每层256×256 RGBA，PPU48，共用Pivot(0.5,0.08)',
         STYLE+'\n制作潮蚀主教的正式单帧造型：'+detail+'\n本体约192×224，严格按躯干、肢体、触须、心核overlay拆层设计；共享256×256画布及根锚。紫黑法袍、铜绿鱼皮、骨白硬边高光，心核用神性金/煤气焰橙静态色块。旧占位图只说明当前体量，不照抄其低细节；场景只作材质和摄影参考。单只完整Boss，透明背景，不含UI、文字或背景。',
         '三形态一眼可分而身份连续；心核不漂移，肢体连接自然，待机无无限触须摆动/辉光。',
         'P1先作为造型样本，确认后做同身份P2、P3。', mode='image')

DEITIES = [
 ('sun','燧日','日轮＋灯杖','从现有立绘的背后日轮提取八枚轮辐，中心采用炽白遮面形，向下延伸短灯杖和灯笼坠。圆形、纵轴、金色层级保持庄严；不使用普通太阳笑脸或火球。','#E6B85E'),
 ('night','缄夜','空白面纱＋垂幕','从认可v2立绘提取尖拱兜帽、完全空白面纱和两侧下垂帘带；用长而窄的轮廓区别于燧日圆轮，少量黄铜扣呼应衣饰。不画眼睛、鼻、嘴，不泛化成普通月牙；立绘女性身份保持。','#9EB9CB'),
 ('maw','噬渊','暗腔＋不对称齿弧＋潮纹','提取立绘的大暗腔、下缘长短不齐的六枚齿与底部暗潮卷边；左侧留一处黄铜扣。暗腔留空，拒绝补眼；轮廓有意不对称，不画通用骷髅、眼球或圆形怪脸。','#78AFA1')
]
for key, name, shape, desc, accent in DEITIES:
    task(f'I-{key}', '神明徽记与UI', f'{name}徽记设计', 'P0', '立绘已有；目前卡面神徽主要用文字符号，本包仅提供设计提示词与立绘参考，不生成徽记', [f'{key}-portrait.png'],
         '后续制作目标：分层SVG/透明PNG；静态/显现/选中/确认状态，本包仅交付提示词',
         f'为《雾港低语》的{name}设计独立可读的神明徽记，严格参考上传的当前采用立绘。{desc}\n三神共用128×128正方形安全框、约8像素边距和相近线条重量；只用主体色{accent}、骨白、少量黄铜与透明负形，轮廓适合24/48/96像素UI。高对比、平面硬边，不做立绘缩略图，不加文字、字母、泛光、脉动或背景。输出静态徽记与可拆的外轮廓/核心/挂饰三层，供显现、选中与确认动画使用。',
         '单色剪影可区分三神；小尺寸不糊成一团；标志和立绘母题对应；不同状态不改变身份轮廓。', mode='image')
    for state, duration, movement in [
        ('reveal','0.45–0.70秒','外轮廓由分段遮罩显现，中心核心随后凝定，最后挂饰落定。结束保持静态，不持续呼吸。'),
        ('focus','0.10–0.16秒','在原位置给外边框一次克制的线条加重/内缩反馈，核心保持稳定；高亮只发生在当前选中项，移走恢复。'),
        ('accept','0.40–0.60秒','确认成功后标志向内收束一次，契约边框闭合，徽记沿短路径汇入HUD已持有槽，槽位落定；不重复爆闪、不把选择当接受。')]:
        task(f'I-{key}-{state}', '神明徽记与UI', f'{name}徽记{dict(reveal="显现",focus="选中",accept="接受确认")[state]}', 'P0',
             '现有基础按钮变色/静态选中条，不等于专属徽记过渡动画', [f'{key}-portrait.png','blessing-current.png'],
             duration+'；分层遮罩/短序列＋Unity时序',
             f'{STYLE}\n以当前{name}立绘为身份参考，待按I-{key}提示词制作并认可{name}徽记后，再以该徽记为形状参考，保留{shape}轮廓。展示一次{state}状态：{movement}\n建议目标时长{duration}。保持现有左立绘、中三卡、右详情和底部独立接受按钮构图；只表现当前动画，不改写文字/卡牌信息。背景/文字不要烘焙入透明效果，底图另供预览；不用镜头震动、周期发光或全屏闪白。',
             '选择只改候选，不扣San不领取；仅事务成功后播接受并更新HUD；失败保留可操作状态，取消恢复上层。',
             f'先按I-{key}提示词完成并认可静态徽记；本包仅有提示词和已有立绘，没有生成徽记图。')

TRANSITIONS = [
 ('T01','出口提示与目的地预览','P0','现有出口标志/文字和选房页；缺统一靠近/可用/拒绝动效',['navigation-current.png','combat-room.png'],'靠近出口时，门上目的房型印记分两段显现，地面短方向线指向实际出口；离开范围恢复静态。可用与封锁靠轮廓和颜色双重区分，不只靠闪光。','0.12–0.25秒','世界Sprite＋Canvas焦点','门的位置、图标与实际目的地一致；不挡玩家与门口敌人。'),
 ('T02','房间离场→遮罩→下一房入场','P0','TryTravelTo直接EnterRoom，缺完整换房过渡',['combat-room.png','courtyard-current.png'],'玩家确认目的地后走入门口，门框内的潮雾/墨潮遮罩从入口方向合拢；完全遮住瞬间切换场景，再沿新房入口方向打开。新房地面先出现，玩家落脚，镜头落定后恢复控制。','离场0.18秒＋遮罩0.12秒＋入场0.22秒；可随加载延长中间持帧','方向遮罩/实机时序','快慢加载都无闪出旧房、重复输入、镜头瞬移露馅；世界坐标在全遮罩处切换。'),
 ('T03','入场短停与战斗封门','P0','新房立即生成敌人；没有统一安全入场拍点',['combat-room.png','hero-b-upload.png'],'新房打开后给玩家0.25秒看清可走地面，门上锁链/封印从两侧收拢，封锁落定；战斗预告随即接出生标记。只封真实出口，不凭空增加墙。','0.25–0.50秒','门体分层Sprite＋事件时序','镜头/输入恢复与战斗开始点明确；初生敌人不在玩家身体上。'),
 ('T04','普通敌人刷新预告→实体显现','P0','SpawnWave同帧实例化并启用；缺专属预告阶段',['combat-room.png','hero-f-upload.png'],'在将生成敌人的真实脚底点先出现破裂潮纹与向内聚拢的浅水硬边块，提示0.60–0.80秒；敌人脚下轮廓由下向上出现，随后预告收束，最后进入可攻击状态。标记铺地，角色位于其上层；不开场伤害。','预告0.65秒＋实体0.18秒','128×64地面透视VFX＋透明Sprite显现遮罩','预告位置=最终出生脚点；不遮红色攻击警告；出生完成前无碰撞伤害，玩家有反应时间。'),
 ('T05','精英/召唤/屏外刷怪提示','P1','精英换图放大，缺独立出生强度和屏外提醒',['combat-room.png','boss-room.png'],'沿用普通出生语言，精英使用双层断裂潮纹与一枚钟裂形记号，有限扩张一次后出现；召唤怪用更短但可读的标记。若点在镜头外，屏幕边缘先显示朝向该点的威胁记号，目标进屏后转回脚下标记。','精英0.9秒；召唤0.5秒','地面VFX＋边缘Canvas','强度可区分，屏外不无声突袭；不靠高频闪烁提示。'),
 ('T06','波次清理→下一波刷新','P0','最后敌人死亡时立刻SpawnWave下一波',['combat-room.png','hud-current.png'],'本波最后敌人倒下，击杀反馈先结束，短暂留白0.30秒，画面角落的波次标识干净切换，再在下一波真实点位接刷怪预告。不同时弹满屏大字和多个提示。','留白0.30秒＋出生预告0.65秒','事件编排＋HUD过渡','波次计数与出生一一对应；死亡/暂停/切房可取消队列，不产生幽灵敌人。'),
 ('T07','最终清场与安全感建立','P0','清场后直接进入赐福奖励；缺专属清场拍点',['combat-room.png','hud-current.png'],'最后敌人倒下后，战斗封印从中心裂开并收回门位，地面危险预告一起消失，环境恢复探索状态；只保留一条短清场记号，随后引向奖励位置。','0.35–0.60秒','封印退场＋短VFX＋音乐过渡','确认所有伤害源已结束再表现安全；不在敌人仍存活时播清场。'),
 ('T08','门解锁与出口开放','P0','已有静态开门图，缺开门/解锁过程',['combat-room.png','navigation-current.png'],'封锁门的链节逐段松开，门内侧出现稳定可通行的潮光边缘或暖灯，门体在真实铰点打开/封印收回，最终停在已有开门状态。','0.25–0.45秒','门体序列/遮罩','最终状态和碰撞/交互同步，重复触发不再开一次；无发光循环。'),
 ('T09','战后奖励出现与领取引导','P0','目前清敌直接弹赐福选择；奖励世界过渡薄弱',['combat-room.png','blessing-current.png'],'奖励点先出现一枚从地面聚起的神明徽记，徽记悬停一次后静止，短光路指示可交互；玩家接近并确认才衔接神明显现和选卡。镜头轻提示奖励位置但不强制长期夺走控制。','0.4–0.7秒','世界徽记＋一次性VFX＋UI衔接','不要让特效暗示额外领取次数；自动/手动打开方式先按当前产品选择统一，不在素材中擅改规则。'),
 ('T10','赐福卡入场与逐张展开','P0','已有三卡和静态状态，无完整逐卡展开',['blessing-current.png'],'沿用现有三卡位置，立绘先稳定，三张卡按0.06秒错峰由低位进入并展开边框，详情区随后出现；全部落定后进入可选择状态，文字保持清楚，不做翻卡背面大旋转。','0.25–0.40秒','Canvas位移/透明度/Mask','候选不足三张按实际数量；输入可提前排队但不误接受；ReducedMotion直接给最终布局。'),
 ('T11','选卡焦点→接受成功→回到战场','P0','已有静态选中条及按钮色淡变，缺完整确认衔接',['blessing-current.png','hud-current.png'],'切换候选时仅当前卡边框一次收紧，右侧详情短淡换；按独立接受后，先等待真实扣费/领取成功，再让徽记收束入HUD，面板退场，镜头与控制恢复。取消则面板收起回原场景，不播放获得动画。','焦点0.12秒；确认0.45秒','Canvas＋事务回调','选中≠领取；一次确认只扣一次San，只加入一次HUD；快速双击/返回不穿透战斗。'),
 ('T12','选房页面打开/选中/确认/退回','P1','已有静态选房页，缺目的地反馈时序',['navigation-current.png'],'房型徽记先出现，再展开可走路径；焦点移动用短边框位移标示，确认目的地时收拢其他分支并指向真实出口，接换房遮罩；取消恢复房间。不可用Boss选项不伪装成可点击。','0.15–0.30秒','Canvas路径/徽记','只显示合法后继，无空白导航，无动画导致的旧节点重入。'),
 ('T13','宝箱/商店/休整交互反馈','P1','休整/宝箱已有基础结算，缺对应视觉拍点；商店购买机制待实现，成交动画依赖其完成',['treasure-room.png','shop-room.png','rest-room.png'],'分别展示一次：宝箱封条断开、箱盖沿铰链开启、奖励徽记上浮；商店成交后物件/票据短移动；休整时主角扶水盆、冷雾短收束、HP/San条随后变化。每种单独成片，不在一条视频中蒙太奇混合。','每种0.4–1.0秒','物件序列＋Canvas数值','先核对真实交易/恢复成功再表现，不能无条件播放购买成功；多次交互不重复结算。'),
 ('T14','HUD获得/冷却完成/数值变化','P1','已有HP/San条、伤害数与赐福特效，缺统一状态动效及部分HUD信息',['hud-current.png'],'新赐福图标短滑入后停住；冲刺储备逐格回充，技能就绪用一次边框落定；San变化显示短方向性增减，不持续抖动。已有打击效果保留，不把所有事件都升级为强震动或爆闪。','0.12–0.35秒','Canvas材质/补间','冷却、充能与真实状态同源；低San动画不遮数值、不频闪；降低动态效果后仍清楚可读。'),
 ('T15','暂停/档案/设施页面与输入焦点','P1','菜单能开关，有基础按钮色变，缺跨页面一致的进入退出',['hud-current.png','navigation-current.png'],'面板以0.12秒短位移与透明度进入，焦点落在当前有效选项；返回按层级退出，最后交还游戏。设施/档案长列表不做大幅全屏推拉；鼠标、键盘和手柄状态使用同一焦点语言。','0.10–0.18秒','Canvas/UI Toolkit统一时序','在暂停时用unscaled时钟；关界面不意外确认别的内容；真实手柄可完整导航。')
]
for id, title, priority, status, ref_used, movement, duration, output, acceptance in TRANSITIONS:
    task(id, '关卡与系统过渡', title, priority, status, ref_used,
         duration+'；'+output,
         f'{STYLE}\n这是游戏过渡动画制作，不是宣传片。借鉴《哈迪斯》的信息先后、危险预告、完成反馈和短促节奏；视觉使用本项目潮纹、雾、钟裂、黄铜与三神徽记，不使用其角色、标志或装饰。\n{movement}\n建议节奏：{duration}。固定游戏斜俯视镜头，地面效果按2:1透视铺地，角色和地面层分开；UI文字和数值由游戏渲染。输出效果小样时以附图说明摆放；正式交付把透明特效、遮罩与底图分开，不烘焙底图/UI，不加音效。{acceptance}',
         acceptance+'；运行时中断、重复调用和ReducedMotion均有明确最终状态。')

# Dedicated reusable actor motions used by the cinematic shots.
ACTORS = [
 ('N01','医生转头回应','doctor-current.png','维持鸟嘴面具医师同一身份与长袍体量，先小幅转头对准来者，再轻点头一次，回到原待机；不露真脸、不凭空改变鸟嘴长度。'),
 ('N02','医生检查与装配','doctor-current.png','面朝既定工作方向，躯干俯下，双手完成一次检查、拧紧、锁合、收手；肩肘腕连接自然，工具由单独层提供，角色不走位。'),
 ('N03','船夫招呼与让位','ferryman-current.png','保持骷髅船夫与木桨的现有身份和比例，空闲手做一次短招呼，再侧身让出上船空间，回到握桨姿态；不换成摆渡神、不加头冠。'),
 ('N04','船夫撑桨完整循环','ferryman-current.png','木桨探入水面高度、躯干肩肘共同压桨发力、向后推撑、抬桨收回；桨杆刚性，双手握点连续。只做一完整循环，起止姿势匹配，船与水纹另层。'),
 ('N05','主角扶船登船','hero-s-upload.png','主角先扶船沿、单脚试踏、重心转移、另一脚跟入，再站稳；按既定侧向，只出原地角色动作，船舷接触物体另层，由Unity做路径与高度对齐。'),
 ('N06','主角落座与起身','hero-s-upload.png','分别输出两条独立动作：屈膝扶船沿落座并停住；从同一座姿撑起站稳并停住。保持持杖手和机械左臂，不以普通行走片段代替。')
]
for id,title,ref_used,movement in ACTORS:
    task(id, '过场角色动作', title, 'P1', '当前医生静态、船夫分件摆动、主角复用行走/交互；这些专用片段未完成', [ref_used],
         '透明角色序列，NPC沿160×192/PPU48基准，主角256×160/PPU48',
         STYLE+'\n'+(HERO+'\n' if ref_used.startswith('hero') else '')+movement+'\n'+LOCK,
         '接触点、脚底和握点稳定；原地角色帧与世界路径分开；动作结束定住，不能无限重复手势。')


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')


write_json(OUT/'tasks.json', tasks)
write_json(OUT/'reference-manifest.json', dict(author='Shen Hanyang', date='2026-10-20',
    note='All character, deity and scene references are existing repository assets/evidence. No sigils, new diagonal poses or cinematic art have been generated.', references=sources))
write_json(SIGILS/'design.json', dict(author='Shen Hanyang', status='prompts_only_no_generated_badges',
    method='Design directions derived from current adopted portraits. User requested prompts only.',
    sources={key:f'../references/{key}-portrait.png' for key in ('sun','night','maw')},
    designs={key:dict(title=name, extraction=shape, rationale=desc, accent=accent) for key,name,shape,desc,accent in DEITIES},
    states=['idle','reveal','focus','accept'], targetSizes=[24,48,64,96,128,256]))

counts = Counter(t['category'] for t in tasks)
md = ['# 《雾港低语》动画制作清单、提示词与参考图', '', '> 开发记录署名：Shen Hanyang。2026-10-20。当前代码与资源核对，不把制作规划写成已完成。', '',
      '## 当前结论与本轮追加要求', '',
      '- 主角能自由斜向移动，移动向量已限幅；视觉仍只有f/b/s三套，左侧镜像，45°斜向会套正/背/侧图。**八向移动功能存在，真正八向动作没有完成。**',
      '- 现有12动作×3实画方向＝36 clips / 387帧。新方案以E/NE/N/NW/W/SW/S/SE独立方向定帧接入，保持机械左臂归属；先做右下行走样本，不把旧镜像当最终八向。',
      '- 过场已有“登船→船上交谈→3.6秒离岸→黑场抵达”，并非完全没有；但专用登船/落座/撑桨动作、镜头连接和Boss形态转化还欠缺。',
      '- 用户追加的关间过渡、神明徽记和选取、新怪刷新预告列入P0制作清单。现有静态标志、按钮变色、基础赐福VFX不等于这些完整演出。',
      '- 借鉴《哈迪斯》的可读节奏：离场收束→遮罩切房→入场留白→预告开战，清场→奖励→选择→回场。视觉沿用雾港的潮雾、黄铜、垂幕与暗潮；本包参考图均来自本项目，未附《哈迪斯》原作截图。',
      '- 三神立绘已存在并采用，**本包不重做立绘**。徽记以当前燧日v1、缄夜v2、噬渊v2为母题设计；缄夜v2的女性身份和空白面纱持续有效。', '',
      '## 使用入口', '',
      '- [分装交付入口](delivery/index.html)：Boss独立3条视频，其余分四份37／36／36／36条，每份包含提示词与所需参考图；静态前置不计视频数。',
      '- [图文预览与可复制提示词](index.html)：按类别筛选，每条同时显示参考图、现状、交付、前置与验收。',
      '- [机器可读完整任务表](tasks.json)、[参考图来源](reference-manifest.json)、[徽记设计说明](sigils/design.json)。',
      '- 每条txt均有完整外观、动作、镜头与交付约束；不需要拼接公共提示。角色动作先上传已认可的目标方向定帧，当前正/背/侧图只作身份参考。',
      '- 本包只交付制作清单、完整提示词和现有参考图；没有生成徽记、主角新八向视频、过场视频或正式特效，也没有接入Unity。', '',
      '## 建议先做的完整体验样本', '',
      '右下定帧→右下行走/跑步/冲刺→出口确认→潮雾遮罩换房→入场封门→真实点位预告刷怪→战斗→清场解锁→奖励徽记→神明显现→选卡→接受后徽记入HUD。先把一个房间往返拍完整，再扩展其他方向/房间/神系。', '',
      'P0/P1表示制作先后，不等于软件缺陷等级。所有时长是建议起点；按真实试玩调整，不能把更长动画当作更高质量。', '',
      '## 三神徽记：基于立绘的设计提示词', '']
for key,name,shape,desc,accent in DEITIES:
    md += [f'### {name}｜{shape}', '', desc, '', f'![{name}当前立绘](references/{key}-portrait.png)', '',
           f'[静态设计提示词](prompts/I-{key}.txt) · [显现](prompts/I-{key}-reveal.txt) · [选中](prompts/I-{key}-focus.txt) · [确认](prompts/I-{key}-accept.txt)', '']
md += ['按用户最新要求，徽记仅提供静态设计与显现/选中/确认动画提示词，参考图使用已有立绘，不生成徽记图。设计方向分别为轮辐凝定、帘幕展开、暗潮齿弧收束；后续制作者须先完成静态形状再扩展动画。', '',
       '## 八向定义与参考', '',
       '方向以屏幕为准，不用地图菱形网格的世界轴命名：E右、NE右上、N上、NW左上、W左、SW左下、S下、SE右下。保持现有摄影高度，只转角色；镜头不旋转。移动方向与鼠标瞄准方向需分别处理：八向移动不应强迫主角永远朝移动方向，必要时需要侧移/后退片段。现阶段先完成与朝向一致的移动，另将侧移/后退列为玩法评估项。', '',
       '![现有三方向与八向缺口示意](references/direction-audit.png)', '',
       '八向定帧和动作使用同一256×160画布、PPU48、Pivot(0.5,0.175)。8张定帧＋walk/run/dash各8条是首批；攻击/受击/死亡/交互/义肢动作按表继续补，不把仅能八向走路写成全套八向战斗完成。', '',
       '## 全部制作任务', '']
for cat in counts:
    md += [f'### {cat}（{counts[cat]}条）', '', '| 编号 | 任务 | 先后 | 现状 | 交付与提示词 |', '| --- | --- | --- | --- | --- |']
    for t in tasks:
        if t['category'] == cat:
            md.append(f"| {t['id']} | {t['title']} | {t['priority']} | {t['current']} | [{t['output']}]({t['prompt']}) |")
    md.append('')
md += ['## 系统接入和统一验收', '',
       '- 八向映射需要同时修改当前动画manifest的固定36段校验、方向采样、Animator预览、武器轨迹、攻击特效和轮廓遮挡；只加PNG不算接入完成。新方向与现有特效方向序一致性也须核对。',
       '- 刷怪状态建议分为预告→显现→可战斗；预告期间不能造成接触伤害，出生点避开主角，精英与屏外威胁有独立识别。波次队列可取消，不因切房后残留协程生成敌人。',
       '- 换房为离场→完全遮罩→加载/定位→入场→恢复；用真实加载完成事件，不用固定延迟猜完成。不能露出相机复位或旧房销毁；连按确认只执行一次。',
       '- 选中只改变候选，接受成功才扣费/领取并播获得动画；失败不播成功，取消不留下卡牌/徽记残影。三神未知名讳不被标志文本和字幕提前泄露。',
       '- 菜单/过场使用非缩放时钟；暂停、死亡、场景停用、读档、跳过时恢复输入、相机、碰撞、音频和正确事务状态。重复入场走短版，首见才播完整版本。',
       '- ReducedMotion直接呈现关键最终状态或短淡变；无周期闪光、无常驻辉光、无强制长震动。与攻击预警、受击反馈使用不同层级和色形，不能互相遮挡。',
       '- 世界VFX输出透明RGBA，地面效果按2:1斜俯视；UI按屏幕像素尺寸制作，不把所有素材一律设PPU48。透明帧、Mask、场景底图与文字分开。',
       '- 音频清单：门封锁/解锁、潮雾换房、普通/精英出生、波次、清场、神徽显现、焦点、接受、取消、徽记落槽各一条事件；沿用现有音色体系，音效和音乐/台词不互相盖住。提示词只准备画面，音频后续独立制作与试听。',
       '- 主角手臂连接自然、武器不伸缩；特效贴合武器轨迹。家与船上主角保持当前0.8倍可见比例，NPC维持既定尺寸，战斗回原比例。', '',
       '## 当前实现依据', '',
       '- `PlayerController.Update / MovementMath.Normalize`：允许斜向移动并限制输入长度。',
       '- `CA01VideoMotionTrial.GetDirection`与`CA01CharacterVisual.SetLocomotion`：仅f/b/s与左右翻转；manifest硬校验36段。',
       '- `HomeDepartureSequence`：既有登船、船上交谈、3.6秒离岸、黑场抵达；主角复用walk/interact/idle。',
       '- `DrownedPortCampaign.EnterRoom / SpawnWave / OnEnemyDied / TryTravelTo`：同步换房/启用敌人；下一波可在死亡回调中直接生成。',
       '- `DivineBlessingCanvasView.Show / Button`：已有静态卡边框、选中条与0.08秒按钮色淡变；神徽目前用文本符号。',
       '- 三神当前采用立绘及缄夜v2用户反馈见原目录README，来源逐张记录在本包reference-manifest.json。', '',
       '本轮未进行Unity新接入、人工整局、声音试听或新增游戏构建；此处列的是当前缺口、具体制作指令与后续验收标准。']
(OUT/'README.md').write_text('\n'.join(md)+'\n', encoding='utf-8')

# Explanatory contact sheet only; no diagonal artwork is fabricated.
font_path = Path('C:/Windows/Fonts/msyh.ttc')
font = ImageFont.truetype(str(font_path), 20)
small = ImageFont.truetype(str(font_path), 16)
sheet = Image.new('RGB',(900,780),'#101923')
draw=ImageDraw.Draw(sheet)
positions={'nw':(0,0),'n':(1,0),'ne':(2,0),'w':(0,1),'e':(2,1),'sw':(0,2),'s':(1,2),'se':(2,2)}
for direction,cn,facing,old in DIRECTIONS:
    x,y=positions[direction]; x=x*300; y=y*250+30
    draw.rounded_rectangle((x+10,y+5,x+290,y+240),12,outline='#657781',width=2)
    draw.text((x+22,y+15),f'{direction.upper()} · {cn}',font=font,fill='#E1DAC6')
    if direction in ('n','s','e'):
        frame=Image.open(REF/f'hero-{old}-current.png').convert('RGBA')
        sheet.paste(frame,(x+22,y+43),frame)
        draw.text((x+22,y+213),'现有方向：仍需八向接入核对',font=small,fill='#9EB9CB')
    else:
        draw.text((x+44,y+105),'独立朝向待制作',font=font,fill='#E6B85E')
        draw.text((x+22,y+213),'不旋转画面，不用镜像冒充',font=small,fill='#9EB9CB')
draw.text((327,352),'屏幕方向',font=font,fill='#E6B85E')
draw.text((319,393),'现有三套 ≠ 真正八向',font=small,fill='#E1DAC6')
sheet.save(REF/'direction-audit.png')

css = '''
:root{--bg:#0b1119;--panel:#111d29;--ink:#e1dac6;--muted:#9caeb9;--gold:#e6b85e}*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:15px/1.7 "Microsoft YaHei",sans-serif}header,main{max-width:1280px;margin:auto;padding:28px}h1{font:34px/1.4 Georgia,"SimSun",serif;margin:4px 0 12px}h2{margin-top:44px;font-size:25px}p{max-width:1000px}a{color:#e6b85e}nav{display:flex;gap:9px;flex-wrap:wrap}button,select,input{font:inherit;border:1px solid #53636a;background:#182631;color:var(--ink);border-radius:5px;padding:7px 12px}button{cursor:pointer}button:hover{border-color:var(--gold)}.callout{background:#172531;border-left:3px solid var(--gold);padding:16px}.grid{display:grid;grid-template-columns:repeat(3,1fr);gap:18px}.card,.task{background:var(--panel);border:1px solid #344754;border-radius:9px;padding:20px}.portrait{width:100%;height:330px;object-fit:contain;background:#0a1018}.row{display:flex;gap:8px;flex-wrap:wrap;margin-top:10px}.meta{color:var(--muted);font-size:13px}.task{margin:15px 0}.task h3{margin:0 0 8px}.tag{display:inline-block;background:#263945;padding:2px 8px;margin-right:8px;border-radius:3px;font-size:12px}.thumbs{display:flex;gap:12px;overflow:auto;margin:14px 0}.thumbs figure{min-width:160px;width:220px;margin:0}.thumbs img{display:block;width:100%;height:150px;object-fit:contain;background:#0a1018;image-rendering:pixelated}.thumbs figcaption{font-size:11px;color:var(--muted)}pre{white-space:pre-wrap;overflow-wrap:anywhere;line-height:1.75;background:#0a121b;padding:18px;max-height:540px;overflow:auto;font-family:inherit}.filters{position:sticky;top:0;z-index:5;background:#0b1119f5;padding:12px 0;display:flex;gap:10px;flex-wrap:wrap}#q{flex:1;min-width:220px}.hidden{display:none}.directions{max-width:900px;width:100%}footer{color:var(--muted);padding:30px 0}@media(max-width:850px){.grid{grid-template-columns:1fr}.portrait{height:300px}header,main{padding:18px}h1{font-size:27px}}
'''
parts = ['<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">',
         '<title>雾港低语｜动画清单与提示词</title><style>'+css+'</style><body>',
         '<header><div class="meta">制作基准 · 2026-10-20 · Shen Hanyang</div><h1>把动作与场面连接完整</h1>',
         '<p>主角八向 · 关间过渡 · 刷怪预告 · 清场奖励 · 神明徽记与选取 · 剧情过场。每项附当前参考、完整提示词、交付和验收。</p>',
         '<nav><a href="#sigils">三神徽记提示词</a><a href="#directions">八向缺口</a><a href="#tasks">完整任务表</a><a href="README.md">Markdown清单</a><a href="tasks.json">JSON</a></nav>',
         '<p class="callout"><a href="delivery/index.html">分装交付：Boss单独一份，其余四份37／36／36／36条视频任务</a>。每份都附完整提示词和参考图；静态定帧另作前置配套。</p>',
         '<p class="callout">先做一段完整体验：右下移动 → 出门换房 → 预告刷怪 → 清场开门 → 奖励徽记 → 神明显现 → 选卡确认 → 徽记入HUD。立绘沿用当前采用稿。这里仅有制作清单、提示词和已有参考图；徽记不生成，动画尚未制作或接入Unity。</p></header><main>',
         '<section id="sigils"><h2>三神徽记：参考现有立绘的设计提示词</h2><p>三神立绘直接沿用当前采用稿。下方只列设计母题及静态、显现、选中、确认提示词，不生成徽记图或动画。</p><div class="grid">']
for key,name,shape,desc,accent in DEITIES:
    parts += [f'<article class="card"><h3>{name} · {shape}</h3><img class="portrait" src="references/{key}-portrait.png" alt="{name}当前采用立绘"><p>{desc}</p>',
              f'<p><a href="prompts/I-{key}.txt">静态设计提示词</a> · <a href="prompts/I-{key}-reveal.txt">显现</a> · <a href="prompts/I-{key}-focus.txt">选中</a> · <a href="prompts/I-{key}-accept.txt">确认</a></p></article>']
parts += ['</div><p class="meta">初版母题：燧日用圆轮/灯坠；缄夜用狭长帘形/空白面纱；噬渊用不对称齿弧/潮纹。小尺寸可读性是后续制作验收要求，本轮不提供徽记成图。</p></section>',
          '<section id="directions"><h2>八向移动：能斜走，动作还没有八向</h2><img class="directions" src="references/direction-audit.png" alt="当前三方向与八向缺口说明"><p>方向按屏幕定义；主角始终保持机械左臂和持杖手归属。先生成并认可右下方向定帧，再做一次行走；包中没有虚构的斜向新画稿。八向脚步还需处理鼠标瞄准时的侧移/后退，不能只改方向采样。</p></section>',
          f'<section id="tasks"><h2>完整制作任务 · {len(tasks)}条可复制提示词</h2><p>完整任务拆到方向/动作级，按筛选器查看本次制作阶段；先P0样本，再成组扩展。所有时长是制作建议，不代表现有实现。</p>',
          '<div class="filters"><input id="q" placeholder="搜索：换房 / 刷怪 / 神明 / 右下 / 过场"><select id="category"><option value="">所有类别</option>']
for cat in counts:
    parts.append(f'<option>{html.escape(cat)}</option>')
parts += ['</select><select id="priority"><option value="">所有先后</option><option>P0</option><option>P1</option></select><span id="count"></span></div>']
for t in tasks:
    text=(OUT/t['prompt']).read_text(encoding='utf-8')
    aliases = '刷怪 出生 spawn' if t['id'] in ('T04','T05','T06') else ''
    parts += [f'<article class="task" data-search="{aliases}" data-category="{html.escape(t["category"])}" data-priority="{t["priority"]}"><h3><span class="tag">{t["id"]}</span>{html.escape(t["title"])}</h3>',
              f'<div class="meta">{t["category"]} · {t["priority"]} · {html.escape(t["output"])}</div><p><strong>当前：</strong>{html.escape(t["current"])}</p>']
    if t['dependency']:
        parts.append(f'<p class="callout"><strong>前置：</strong>{html.escape(t["dependency"])}</p>')
    parts.append('<div class="thumbs">')
    for ref_used in t['references']:
        parts.append(f'<figure><a href="references/{ref_used}"><img loading="lazy" src="references/{ref_used}" alt="{html.escape(refs[ref_used])}"></a><figcaption>{html.escape(refs[ref_used])}</figcaption></figure>')
    parts += ['</div>', f'<p><strong>验收：</strong>{html.escape(t["acceptance"])}</p>',
              f'<details><summary>展开完整提示词</summary><div class="row"><button onclick="copyPrompt(this)">复制全文</button><a href="{t["prompt"]}">打开txt</a></div><pre>{html.escape(text)}</pre></details></article>']
parts += ['</section><footer>全部参考来源见reference-manifest.json。新方向和正式Boss关键帧仍待制作；不得把当前正/背/侧或旧Boss占位图当成正式新素材。无外部字体、脚本或网络依赖。</footer></main>',
          '''<script>
function filter(){const q=document.getElementById('q').value.trim().toLowerCase(),c=document.getElementById('category').value,p=document.getElementById('priority').value;let n=0;for(const el of document.querySelectorAll('.task')){const ok=(!q||(el.textContent+' '+el.dataset.search).toLowerCase().includes(q))&&(!c||el.dataset.category===c)&&(!p||el.dataset.priority===p);el.classList.toggle('hidden',!ok);if(ok)n++;}document.getElementById('count').textContent=n+' 条';}
for(const id of ['q','category','priority'])document.getElementById(id).addEventListener('input',filter);filter();
async function copyPrompt(button){const text=button.closest('details').querySelector('pre').textContent;let ok=false;try{await navigator.clipboard.writeText(text);ok=true;}catch(e){const area=document.createElement('textarea');area.value=text;document.body.append(area);area.select();try{ok=document.execCommand('copy');}finally{area.remove();}}button.textContent=ok?'已复制':'请打开txt手动复制';setTimeout(()=>button.textContent='复制全文',1800);}
</script></body></html>''']
(OUT/'index.html').write_text('\n'.join(parts),encoding='utf-8')
deliveries = build_deliveries(ROOT, OUT, tasks)

# Check the delivered assets, including paths that Markdown-only tooling cannot see.
class LocalLinks(HTMLParser):
    def __init__(self):
        super().__init__()
        self.targets=[]
    def handle_starttag(self, tag, attrs):
        self.targets.extend(v for k,v in attrs if k in ('src','href') and v and not v.startswith('#'))

page=(OUT/'index.html').read_text(encoding='utf-8')
link_count = 0
for html_file in OUT.rglob('*.html'):
    links=LocalLinks()
    links.feed(html_file.read_text(encoding='utf-8'))
    for target in links.targets:
        assert not re.match(r'^[a-z]+:',target), f'Unexpected external dependency: {target}'
        assert (html_file.parent/unquote(target.split('#')[0])).is_file(), (html_file,target)
    link_count += len(links.targets)
    for script in re.findall(r'<script>(.*?)</script>',html_file.read_text(encoding='utf-8'),re.S):
        subprocess.run([str(node),'--check'],input=script,text=True,encoding='utf-8',check=True,capture_output=True)
assert len({t['id'] for t in tasks}) == len(tasks)
assert len(list(PROMPTS.glob('*.txt'))) == len(tasks)
for t in tasks:
    assert (OUT/t['prompt']).stat().st_size > 100
    assert t['references'] and all((REF/r).is_file() for r in t['references'])
assert not list(SIGILS.glob('*.svg')) and not list(SIGILS.glob('*.png')), 'User requested prompts only'
write_json(OUT/'validation.json',dict(date='2026-10-20', tasks=len(tasks),
    prompts=len(list(PROMPTS.glob('*.txt'))), localHtmlLinksChecked=link_count,
    deliveryVideos=deliveries['videosTotal'], deliveryParts=deliveries['parts'],
    generatedBadges=0, javascriptSyntax='passed',
    visualInspection='Existing portrait references and current direction audit inspected. No badge generated.',
    unityIntegration='not performed', userArtApproval='pending'))
archive=ROOT/'tmp/animation-production-2026-10-20.zip'
archive.parent.mkdir(exist_ok=True)
with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as package:
    for file in sorted(OUT.rglob('*')):
        if file.is_file():
            package.write(file,Path(OUT.name)/file.relative_to(OUT))
with zipfile.ZipFile(archive) as package:
    assert package.testzip() is None
print(json.dumps(dict(output=str(OUT), taskCount=len(tasks), categories=dict(counts),
                     references=len(sources), archive=str(archive), archiveBytes=archive.stat().st_size),ensure_ascii=False))
