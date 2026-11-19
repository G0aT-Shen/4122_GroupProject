"""Package current-palette P1 references and concise three-direction attack prompts.

Developer record: Shen Hanyang, 2026-11-19. No generation calls or Unity writes.
"""
from pathlib import Path
import hashlib
import json
import sys
import zipfile

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT / 'gdd/design/art/source/bishop_p1_attacks_2026_11_19'
DELIVERY = DEST / 'delivery'
DIRECTIONS = [('n', '上／背面'), ('s', '下／正面'), ('e', '右／侧面')]
PREFIX = (
    '用上传三图制作同一P1主教的三向原地攻击：图1背面朝上，图2正面朝下，图3右侧朝右。'
    '10秒、1:1；0–3秒上、3–6秒下、6–10秒右，段间硬切，段内锁向，每帧仅一只。'
    '保持灰青皮肤、暗紫冠袍、胸骨琥珀心脏、瘦高直立双腿；右手始终握同一刚性贝骨弯杖，'
    '不换手、不伸缩，肩肘手腕连接自然。'
)
SUFFIX = (
    '固定斜俯视正交镜头、比例与脚下定位，全身整杖留边；允许肩臂自然转动，不整体平移或转身。'
    '上向不露正脸或心脏，右向保持侧面遮挡。保留像素硬边；纯品红#FF00FF底，'
    '无地面投影、刀光弹体、残影模糊、字幕水印或声音，不缩放、不变身。'
)
ACTIONS = [
    ('01_sweep', '潮蚀横扫',
     '每段只横扫一次：短停→右臂将杖拉向身后蓄力约0.7秒→沿当前朝向的前方快速横扫约150°'
     '→完整收杖回参考站姿停住。上身小幅拧转，双脚原地承重；必须有清楚的挥杖弧线，'
     '不改成举杖静止、砸地或连击。'),
    ('02_thrust', '贝骨突刺',
     '每段只直刺一次：短停→右肘后收、杖身朝攻击方向压平蓄力约0.6秒→快速前刺'
     '→短暂停住→沿原路收杖回参考站姿停住。杖端沿当前朝向直进直退，双脚原地承重；'
     '不是横扫、砸地或持续抖杖，不新增枪刃。'),
    ('03_brine_cast', '溺祷判词',
     '每段只施法一次：短停→左掌抬至胸前蓄力约0.8秒→向当前朝向推掌，指掌展开、胸口有限前倾'
     '→短暂停顿→收掌回参考站姿停住。右手持杖稳定，右向左掌遵循自然遮挡；'
     '仅本体施法动作，三枚祷弹后续另加。'),
]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    DELIVERY.mkdir(parents=True, exist_ok=True)
    palette_path = ROOT / 'gdd/design/art/source/bishop_color_cohesion_2026_11_18/application-manifest.json'
    approved = {record['asset']: record for record in json.loads(palette_path.read_text(encoding='utf-8'))['assets']}
    manifest = {
        'developer_record': 'Shen Hanyang', 'date': '2026-11-19',
        'status': 'reference_and_prompt_handoff_only_user_generates_videos',
        'palette': 'Current user-approved gray-teal skin, dark-purple vestments, amber heart; no new grading.',
        'provenance': 'Deterministic nearest-neighbor composition of current user-video/original-art runtime idle assets.',
        'settings': {'duration_seconds': 10, 'aspect_ratio': '1:1', 'audio': False,
                     'mode': 'three reference images, not start/end frames'},
        'timeline': [{'seconds': [0, 3], 'direction': 'N', 'reference': 1},
                     {'seconds': [3, 6], 'direction': 'S', 'reference': 2},
                     {'seconds': [6, 10], 'direction': 'E', 'reference': 3}],
        'left_direction': 'Runtime mirror of E; do not generate an additional W clip.',
        'reference_canvas': [1024, 1024], 'reference_root_top_left': [512, 728],
        'reference_transform': '256x256 RGBA nearest 2x to 512x512; paste at (256,256) over exact #FF00FF.',
        'inputs': [], 'prompts': [],
    }
    preview = Image.new('RGB', (960, 360), '#17222c')
    draw = ImageDraw.Draw(preview)
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 21)
    small = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 17)
    for index, (direction, label) in enumerate(DIRECTIONS, 1):
        source = ROOT / f'Assets/_Project/Resources/BishopP1Movement/idle_{direction}.png'
        original_sha = sha(source)
        assert approved[source.relative_to(ROOT).as_posix()]['applied_sha256'] == original_sha
        sprite = Image.open(source).convert('RGBA')
        assert sprite.size == (256, 256)
        reference = Image.new('RGB', (1024, 1024), (255, 0, 255))
        scaled = sprite.resize((512, 512), Image.Resampling.NEAREST)
        reference.paste(scaled, (256, 256), scaled)
        filename = f'0{index}_bishop_p1_{direction}_input.png'
        target = DELIVERY / filename
        reference.save(target)
        bbox = sprite.getbbox()
        assert bbox and bbox[0] > 0 and bbox[1] > 0 and bbox[2] < 256 and bbox[3] < 256
        assert reference.getpixel((0, 0)) == (255, 0, 255)
        assert sha(source) == original_sha
        manifest['inputs'].append({'direction': direction.upper(), 'upload_order': index,
                                   'input': filename, 'input_sha256': sha(target),
                                   'source': source.relative_to(ROOT).as_posix(), 'source_sha256': original_sha,
                                   'matches_approved_palette_manifest': True, 'native_alpha_bbox': list(bbox)})
        x = (index - 1) * 320
        draw.text((x + 16, 12), f'图{index}  {label}', font=font, fill='#e0cda4')
        preview.paste(sprite, (x + 32, 55), sprite)
    draw.text((16, 324), '当前实机配色｜三招共用三张独立上传图；本预览不用于上传', font=small, fill='#b8c5cd')
    preview.save(DELIVERY / 'references-preview.png')
    for key, name, action in ACTIONS:
        prompt = PREFIX + '\n' + action + '\n' + SUFFIX
        assert len(prompt) <= 450
        filename = f'{key}_prompt.txt'
        (DELIVERY / filename).write_text(prompt + '\n', encoding='utf-8')
        manifest['prompts'].append({'attack': key, 'name': name, 'file': filename,
                                    'characters': len(prompt), 'prompt_sha256': sha(DELIVERY / filename)})
    (DELIVERY / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    readme = '''# 潮蚀主教P1：三招攻击参考图与精简提示词

> 开发记录署名：Shen Hanyang · 2026-11-19

本包交付参考图和提示词，由用户生成视频。当前只有静态参考和动作要求，没有生成攻击动画，也未修改Unity资源。

三招共用01／02／03三张input图，按上N、下S、右E的顺序上传；使用多张参考图模式，不设为首尾帧，不上传带字预览图。每招独立生成一段10秒、1:1视频，开启最高可用分辨率，关闭音频；若有提示词自动改写则关闭。

| 招式 | 完整提示词 | 内容 |
|---|---|---|
| 潮蚀横扫 | [01_sweep_prompt.txt](01_sweep_prompt.txt) | 拉杖蓄力，快速横扫一次，完整收势 |
| 贝骨突刺 | [02_thrust_prompt.txt](02_thrust_prompt.txt) | 收肘压平骨杖，直刺一次，原路收回 |
| 溺祷判词 | [03_brine_cast_prompt.txt](03_brine_cast_prompt.txt) | 左掌蓄力、向前推掌一次，右手稳定持杖 |

每段视频0–3秒上、3–6秒下、6–10秒右，各方向一次完整攻击，首尾回参考站姿。方向之间硬切，不用转身衔接，不分屏。左向由右向镜像，不额外生成。

先生成横扫，重点查看正面段是否真的挥过完整弧线、手臂连接与杖长是否稳定、收势是否完整，再扩展突刺和施法。视频中的蓄力秒数是动作目标；接入游戏时按实际动作切分前摇、有效帧和后摇，不把整段3–4秒直接当作一次技能时长。

祷弹、刀光与命中效果由游戏独立添加：这批视频只做本体动作，避免把背景、弹体轨迹与伤害范围烘进角色帧。

三张1024²无字品红图取自当前实机三向待机，已经匹配2026-11-18用户认可的统一配色清单。只用最近邻等比放大并统一放置，没有重新生成、重新调色或修改姿态；源文件与SHA见manifest。图内保留完整脚底和骨杖，背景为#FF00FF。

保留原始MP4，不加字幕、水印、插帧、二次剪辑或重新压缩。成片需检查三段方向、完整动作、固定根位、刚性骨杖、手臂连接、配色与背景稳定性；提示词不能保证生成模型一定遵守。后续去背、动作事件标定和Unity实战检查尚未进行。
'''
    (DELIVERY / 'README.md').write_text(readme, encoding='utf-8')
    archive = DEST / 'bishop_p1_attack_inputs_and_prompts.zip'
    with zipfile.ZipFile(archive, 'w', compression=zipfile.ZIP_DEFLATED) as output:
        for path in sorted(DELIVERY.iterdir()):
            if path.is_file():
                output.write(path, path.name)
    with zipfile.ZipFile(archive) as output:
        assert output.testzip() is None
        assert len(output.namelist()) == 9
    print(json.dumps({'archive': str(archive), 'bytes': archive.stat().st_size,
                      'preview': str(DELIVERY / 'references-preview.png'),
                      'prompts': manifest['prompts']}, ensure_ascii=False))


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    main()
