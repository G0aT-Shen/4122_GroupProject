"""Package current-palette P2 references and four concise attack prompts.

Deterministic reference composition only; the user generates the videos.
"""
from pathlib import Path
import hashlib
import json
import sys

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'gdd/design/art/source/bishop_p2_attacks_2026_11_19'
DELIVERY = DEST / 'delivery'
DIRECTIONS = [('n', '上／背面'), ('s', '下／正面'), ('e', '右／侧面')]
PREFIX = (
    '用上传三图制作同一P2主教的三向原地攻击：图1背面朝上，图2正面朝下，图3侧面朝右。'
    '10秒、1:1；0–3秒上、3–6秒下、6–10秒右，段间硬切，段内锁向，每帧仅一只。'
    '保持灰青皮肤、裂开暗紫冠袍、胸骨琥珀心脏、双腿屈膝低伏及两条后触须；'
    '右手始终握同一刚性贝骨弯杖，不换手不伸缩，肩肘腕连接自然。'
)
SUFFIX = (
    '各段首尾回参考姿态停住。固定斜俯视正交镜头、比例与脚下定位，全身整杖触须留边，'
    '不整体平移、转身或变身。上向不露正脸心脏，右向保持侧面遮挡。'
    '像素硬边，纯品红#FF00FF底，无地面投影、拖影模糊、字幕水印或声音。'
)
ACTIONS = [
    ('01_sweep_double', '逆潮双扫',
     '每段只做一组双扫：右臂向后拉杖蓄力约0.65秒→前方横扫约150°→保持拧身停0.4秒'
     '→沿原弧反向回扫→完整收杖恢复。两击间不回待机、不换朝向，刀光紧随杖头即消；'
     '双脚原地承重，不能只扫一次或连续转圈。'),
    ('02_tentacle_cast', '触手穿刺',
     '每段只施法一次：左掌抬起、五指张开蓄力约0.9秒→上身下压，左掌向脚前地面重按'
     '→短暂停住→收掌恢复低伏戒备。右手持杖稳定，两条原有后触须仅轻微随动；'
     '只做本体按掌，远处破地触手与落点预警由游戏另加。'),
    ('03_tide_call', '潮线封路',
     '每段只施法一次：左臂向侧前伸出蓄力约1.1秒→左掌贴近地面，从身体一侧缓慢划向另一侧'
     '→停顿→收臂恢复。动作是清楚的低位横向划线，与按掌刺地、向前推掌区分；'
     '右手持杖稳定，只做本体动作，地面潮水带由游戏另加。'),
    ('04_bell_chant', '钟声咏唱',
     '每段只咏唱一次：上身略抬，喉部鼓动，右手将骨杖立起蓄力约1.2秒→杖尾向脚旁重叩一次'
     '→肩胸震颤、停顿→恢复低伏戒备。双脚不挪位，左手张掌；'
     '只做本体动作，钟鸣波纹由游戏另加，不新增巨钟或把骨杖变成钟。'),
]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    DELIVERY.mkdir(parents=True, exist_ok=True)
    palette_path = ROOT / 'gdd/design/art/source/bishop_color_cohesion_2026_11_18/application-manifest.json'
    palette = json.loads(palette_path.read_text(encoding='utf-8'))
    approved = {record['asset']: record for record in palette['assets']}
    manifest = {
        'date': '2026-11-19',
        'status': 'reference_and_prompt_handoff_only_user_generates_videos',
        'delivery_format': 'Direct PNG references and copyable prompt text; no archive creation.',
        'first_sample': '01_sweep_double: inspect S for two separate swings, retained twist, staff and arm continuity.',
        'provenance': 'Nearest-neighbor composition of existing user-supplied Boss art, using current palette-applied runtime idle assets.',
        'palette': 'Existing gray-teal skin, dark-purple vestments and amber heart; no new grading.',
        'palette_manifest': palette_path.relative_to(ROOT).as_posix(),
        'palette_manifest_sha256': sha(palette_path),
        'settings': {'duration_seconds': 10, 'aspect_ratio': '1:1', 'audio': False,
                     'resolution': 'highest available', 'mode': 'three reference images, not start/end frames'},
        'timeline': [{'seconds': [0, 3], 'reference': 1, 'direction': 'N'},
                     {'seconds': [3, 6], 'reference': 2, 'direction': 'S'},
                     {'seconds': [6, 10], 'reference': 3, 'direction': 'E'}],
        'left_direction': 'Mirror E at runtime; no additional W video.',
        'reference_canvas': [1024, 1024], 'reference_root_top_left': [512, 728],
        'reference_transform': '256x256 RGBA nearest 2x to 512x512; paste at (256,256) over #FF00FF.',
        'effects': 'Retain suitable video slash arcs; do not overlay a duplicate slash. World-space tentacles, tide strip and bell wave are separate game effects.',
        'inputs': [], 'prompts': [],
    }
    preview = Image.new('RGB', (960, 360), '#17222c')
    draw = ImageDraw.Draw(preview)
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 21)
    small = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 17)
    for index, (direction, label) in enumerate(DIRECTIONS, 1):
        source = ROOT / f'Assets/_Project/Resources/BishopP2Movement/idle_{direction}.png'
        source_sha = sha(source)
        assert approved[source.relative_to(ROOT).as_posix()]['applied_sha256'] == source_sha
        sprite = Image.open(source).convert('RGBA')
        assert sprite.size == (256, 256)
        bbox = sprite.getbbox()
        assert bbox and 0 < bbox[0] < bbox[2] < 256 and 0 < bbox[1] < bbox[3] < 256
        reference = Image.new('RGB', (1024, 1024), (255, 0, 255))
        scaled = sprite.resize((512, 512), Image.Resampling.NEAREST)
        reference.paste(scaled, (256, 256), scaled)
        target = DELIVERY / f'0{index}_bishop_p2_{direction}_input.png'
        reference.save(target)
        readback = Image.open(target).convert('RGB')
        assert readback.size == (1024, 1024) and readback.tobytes() == reference.tobytes()
        assert all(readback.getpixel(point) == (255, 0, 255)
                   for point in [(0, 0), (1023, 0), (0, 1023), (1023, 1023)])
        assert sha(source) == source_sha
        manifest['inputs'].append({
            'direction': direction.upper(), 'upload_order': index,
            'input': target.name, 'input_sha256': sha(target),
            'source': source.relative_to(ROOT).as_posix(), 'source_sha256': source_sha,
            'matches_approved_palette_manifest': True, 'native_alpha_bbox': list(bbox),
            'saved_pixels_match_composite': True,
        })
        x = (index - 1) * 320
        draw.text((x + 16, 12), f'图{index}  {label}', font=font, fill='#e0cda4')
        preview.paste(sprite, (x + 32, 55), sprite)
    draw.text((16, 324), 'P2当前实机配色｜四招共用三张独立上传图；本预览不用于上传', font=small, fill='#b8c5cd')
    preview.save(DELIVERY / 'references-preview.png')
    for key, name, action in ACTIONS:
        prompt = PREFIX + '\n' + action + '\n' + SUFFIX
        assert len(prompt) <= 450, (key, len(prompt))
        target = DELIVERY / f'{key}_prompt.txt'
        target.write_text(prompt + '\n', encoding='utf-8')
        manifest['prompts'].append({'attack': key, 'name': name, 'file': target.name,
                                    'characters': len(prompt), 'prompt_sha256': sha(target)})
    (DELIVERY / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    readme = '''# 潮蚀主教P2：四招攻击参考图与精简提示词

> 开发记录署名：Shen Hanyang · 2026-11-19

历史仅本体版本。用户随后要求特效一起做，当前直接使用[动作＋特效同片版](../delivery_with_fx/README.md)目录中的图片与文本；本页保留最初方案，避免与后续来源混淆。

2026-11-19。接续用户认可的P1攻击制作流程；本包为参考图与视频提示词，四招P2攻击动画尚未生成或接入。

四招共用01／02／03三张input图，按上N、下S、右E上传；三张都用参考图模式，不指定为首尾帧，不上传带字预览图。每招独立生成一段10秒、1:1视频，最高可用分辨率，关闭声音与提示词自动改写（若有）。

| 招式 | 完整可复制提示词 | 动作重点 |
|---|---|---|
| 逆潮双扫 | [01_sweep_double_prompt.txt](01_sweep_double_prompt.txt) | 去程横扫→保持拧身停0.4秒→沿原弧回扫，两击不换朝向 |
| 触手穿刺 | [02_tentacle_cast_prompt.txt](02_tentacle_cast_prompt.txt) | 左掌蓄力→向脚前地面按下→收势 |
| 潮线封路 | [03_tide_call_prompt.txt](03_tide_call_prompt.txt) | 左掌低位横向划线→收势，区别于按掌与推掌 |
| 钟声咏唱 | [04_bell_chant_prompt.txt](04_bell_chant_prompt.txt) | 举起现有骨杖→杖尾叩地一次→收势，无新钟道具 |

每段视频0–3秒上、3–6秒下、6–10秒右，各段独立完成动作并回参考姿态，方向之间硬切，不分屏、不旋转过渡。左向镜像右向。视频蓄力长度是动作目标；接入时按真实动作切分有效帧，不将3–4秒素材等速当作游戏技能。

先生成逆潮双扫，重点看正面段是否确有两击、两击间是否保持拧身、杖长与手臂连接是否稳定、收势是否完整，再扩展其他三招。已有P1质量标准直接沿用，常规素材技术处理由Codex完成。

保留成片里贴合杖头的刀光，后续不重复叠加自制刀光。触手穿刺的远处触手与预警、潮线水带、钟声波纹需要独立定位，由游戏另加；本批只生成本体动作。角色原有两条后触须保持原样，不能当作脚下破地触手新增或拉长。

三张1024²无字品红参考取自当前P2三向待机，已逐文件核对统一配色清单SHA。最近邻等比放大与统一放置，未重新调色、生成或改姿态；源图、根位、尺寸、校验记录见manifest.json。该根位沿用现有256²母版，不将身体包围盒单独居中或放大。

保留原始MP4，不加字幕、水印、插帧、二次剪辑或重新压缩。成片需检查三向、完整动作、稳定根位、低伏体态、骨杖刚性、肢体数量和手臂连接。提示词不是生成质量保证；后续去背、有效帧标注、命中和场地可达性仍须接入验证。

二阶段战斗设计以docs/development/bishop-attack-design-2026-11-19.md为依据：双扫两击共用锁向；触手落点锁定；潮线首版只减速且保留通路；钟声由真实柱墙遮挡。当前包不代表这些玩法已经实装。
'''
    (DELIVERY / 'README.md').write_text(readme, encoding='utf-8')
    for record in manifest['prompts']:
        assert sha(DELIVERY / record['file']) == record['prompt_sha256']
    print(json.dumps({'directory': str(DELIVERY),
                      'preview': str(DELIVERY / 'references-preview.png'),
                      'prompts': manifest['prompts'], 'source_files_unchanged': True}, ensure_ascii=False))


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    main()
