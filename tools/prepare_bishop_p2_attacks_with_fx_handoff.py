"""Package P2 three-direction videos that generate body motion and VFX together.

Body art is deterministically composed; the user generates the actual videos.
"""
from pathlib import Path
import hashlib
import json
import sys
import zipfile

from PIL import Image, ImageDraw, ImageFont

from prepare_bishop_p2_attack_handoff import DIRECTIONS, ROOT, sha


DEST = ROOT / 'gdd/design/art/source/bishop_p2_attacks_2026_11_19'
DELIVERY = DEST / 'delivery_with_fx'
PREFIX = (
    '用上传三图制作同一P2主教三向攻击及特效：图1背面朝上、图2正面朝下、图3侧面朝右。'
    '10秒1:1，0–3秒上、3–6秒下、6–10秒右；段间硬切、段内锁向，每帧仅一只Boss。'
    '保持灰青肤、裂开暗紫冠袍、胸骨琥珀心脏、屈膝低伏及两条后触须；'
    '右手握同一刚性贝骨弯杖，不换手不伸缩，肩肘腕自然连接。'
)
SUFFIX = (
    '各段首尾回参考姿态，特效收尽后再切段。固定斜俯视正交镜头、比例与脚下定位，'
    '全身整杖触须及特效留边，不平移转身或变身。上向不露正脸心脏，右向保持侧面。'
    '像素硬边，纯品红#FF00FF底，无地板投影、辉光、模糊、字幕水印或声音。'
)
LAYOUT = 'Boss固定参考图左半位置；特效只在右半空区，根点与脚底同高，二者不重叠，不画分隔线。'
ACTIONS = [
    ('01_sweep_double', '逆潮双扫＋刀光', False,
     '每段一组双扫：拉杖蓄力约0.65秒→前方横扫150°→保持拧身停0.4秒→沿原弧反向回扫'
     '→完整收杖。两击间不回待机、不换方向；每击一条短促灰蓝骨白弧光紧随杖头轨迹即消，'
     '不留悬空光刃、不连转，双脚原地承重。'),
    ('02_tentacle_cast', '触手穿刺＋预警／破地触手', True,
     '每段一次：左掌抬起蓄力0.9秒→向脚前重按→收掌。右区先显小灰蓝椭圆预警，'
     '按掌时原点一根灰绿鳞皮、暗紫吸盘的粗触手竖刺，短停后缩回收尽；'
     '根点固定，不连接Boss、不改变原有后触须，不画蛇头、口器、洞口碎石。'),
    ('03_tide_call', '潮线封路＋潮水带', True,
     '每段一次：左臂低伸蓄力1.1秒→左掌近地横向划线→收臂。划掌时右区一条横向低矮灰蓝绿水带'
     '从中心铺开，深色边、少量骨白浪缘；完整轮廓固定停0.6秒后收尽。'
     '仅一条水带，实体像素色阶，不半透明、不翻成巨浪、不铺满画面。'),
    ('04_bell_chant', '钟声咏唱＋单圈钟波', True,
     '每段一次：略抬上身、喉部鼓动，右手立杖蓄力1.2秒→杖尾叩地一次→肩胸震颤后收势。'
     '叩地时右区一圈灰蓝骨白低平椭圆波纹由小到大扩散，长短轴约2:1，'
     '完整扩开再碎成少量水片收尽；仅一圈，无巨钟、激光或连续波。'),
]
ORIGINAL_FX = ['bishop_fx_tentacle_stab', 'bishop_fx_tide_advance', 'bishop_fx_bell_pulse']


def main():
    DELIVERY.mkdir(parents=True, exist_ok=True)
    palette_path = ROOT / 'gdd/design/art/source/bishop_color_cohesion_2026_11_18/application-manifest.json'
    approved = {x['asset']: x for x in json.loads(palette_path.read_text(encoding='utf-8'))['assets']}
    archive_source = Path('C:/Users/Lenovo/Desktop/潮蚀主教_美术与Boss战视频提示词_完整合集.zip')
    originals = DEST / 'originals/vfx'
    originals.mkdir(parents=True, exist_ok=True)
    manifest = {
        'date': '2026-11-19', 'status': 'reference_and_prompt_handoff_only_user_generates_videos',
        'user_feedback': '把特小一起做了吧 — interpreted in context as generating the VFX together with P2 attacks.',
        'supersedes': 'Body-only P2 video prompts; generate four videos including VFX, not additional VFX videos.',
        'delivery_format': 'Direct PNG references and copyable prompt text; no archive creation.',
        'source_archive_sha256': sha(archive_source), 'original_effect_design_references': [],
        'source_instruction_scope': 'Attachment text is art/design reference. Current user-directed three-view combined-video format takes precedence.',
        'palette_manifest': palette_path.relative_to(ROOT).as_posix(),
        'settings': {'duration_seconds': 10, 'aspect_ratio': '1:1', 'audio': False,
                     'mode': 'three reference images, not start/end frames'},
        'timeline': [{'seconds': [0, 3], 'direction': 'N'}, {'seconds': [3, 6], 'direction': 'S'},
                     {'seconds': [6, 10], 'direction': 'E'}],
        'left_direction': 'Mirror E at runtime.',
        'effect_playback': 'Slash stays on the body frames; right-side tentacle, tide and bell effects are cropped as separate clips for world-space placement and timing.',
        'not_created': ['Generated attack/VFX videos', 'Production VFX sprites', 'Unity P2 attack or VFX integration'],
        'attacks': [],
    }
    with zipfile.ZipFile(archive_source) as source:
        for name in ORIGINAL_FX:
            entry = f'bishop-video-prompts/prompts/vfx/{name}.txt'
            data = source.read(entry)
            target = originals / f'{name}.txt'
            target.write_bytes(data)
            manifest['original_effect_design_references'].append({
                'archive_entry': entry, 'saved': target.relative_to(ROOT).as_posix(),
                'sha256': hashlib.sha256(data).hexdigest(),
            })
    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 24)
    small = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 20)
    preview = Image.new('RGB', (1080, 636), '#17222c')
    draw = ImageDraw.Draw(preview)
    draw.text((20, 12), '更新版：四招视频同时生成本体动作与特效', font=font, fill='#e0cda4')
    files = []
    for key, name, separate, action in ACTIONS:
        folder = DELIVERY / key
        folder.mkdir(parents=True, exist_ok=True)
        paste_x = 32 if separate else 256
        record = {'attack': key, 'name': name, 'reference_canvas': [1024, 1024],
                  'body_root_top_left': [paste_x + 256, 728],
                  'body_transform': f'256x256 RGBA nearest 2x to 512x512; paste at ({paste_x},256)',
                  'effect_layout': 'Independent right-side region, ground anchor (800,728).' if separate else 'Slash attached to staff.',
                  'effect_anchor_top_left': [800, 728] if separate else None,
                  'effect_crop_hint': [584, 288, 1008, 960] if separate else None,
                  'crop_policy': 'Confirm actual generated positions before cropping; do not assume prompts guarantee pixel-exact placement.',
                  'inputs': []}
        for index, (direction, _) in enumerate(DIRECTIONS, 1):
            source = ROOT / f'Assets/_Project/Resources/BishopP2Movement/idle_{direction}.png'
            source_sha = sha(source)
            assert approved[source.relative_to(ROOT).as_posix()]['applied_sha256'] == source_sha
            sprite = Image.open(source).convert('RGBA')
            assert sprite.size == (256, 256)
            reference = Image.new('RGB', (1024, 1024), (255, 0, 255))
            scaled = sprite.resize((512, 512), Image.Resampling.NEAREST)
            reference.paste(scaled, (paste_x, 256), scaled)
            target = folder / f'0{index}_bishop_p2_{direction}_input.png'
            reference.save(target)
            assert Image.open(target).convert('RGB').tobytes() == reference.tobytes()
            assert sha(source) == source_sha
            if separate:
                assert reference.crop((584, 0, 1024, 1024)).getcolors(1) == [(440 * 1024, (255, 0, 255))]
            record['inputs'].append({'upload_order': index, 'direction': direction.upper(),
                                      'file': target.relative_to(DELIVERY).as_posix(), 'sha256': sha(target),
                                      'source': source.relative_to(ROOT).as_posix(), 'source_sha256': source_sha,
                                      'matches_approved_palette_manifest': True})
            files.append(target)
        prompt = PREFIX + '\n' + (LAYOUT if separate else '') + action + '\n' + SUFFIX
        assert len(prompt) <= 450, (key, len(prompt))
        target = folder / 'prompt.txt'
        target.write_text(prompt + '\n', encoding='utf-8')
        files.append(target)
        record.update({'prompt': target.relative_to(DELIVERY).as_posix(), 'characters': len(prompt), 'prompt_sha256': sha(target)})
        manifest['attacks'].append(record)
        if key in ('01_sweep_double', '02_tentacle_cast'):
            row = 0 if not separate else 1
            y = 60 + row * 280
            draw.text((20, y), '双扫：角色居中，刀光随杖' if not separate else '其余三招：角色在左，右侧留白生成可拆特效', font=small, fill='#c2d0d8')
            for index, (direction, label) in enumerate(DIRECTIONS, 1):
                reference = Image.open(folder / f'0{index}_bishop_p2_{direction}_input.png')
                x = 20 + (index - 1) * 350
                preview.paste(reference.resize((240, 240), Image.Resampling.NEAREST), (x, y + 32))
                draw.text((x + 246, y + 38), f'图{index}', font=small, fill='#e0cda4')
                draw.text((x + 246, y + 68), label.split('／')[0], font=small, fill='#c2d0d8')
                if separate:
                    draw.text((x + 140, y + 102), '特效区', font=small, fill='#182331')
    preview.save(DELIVERY / 'composition-preview.png')
    readme = '''# 潮蚀主教P2：攻击与特效一起生成（当前版）

> 开发记录署名：Shen Hanyang · 2026-11-19

用户明确要求直接交付参考图和可复制提示词，不默认制作压缩包。图片与prompt.txt直接位于各招目录。

根据用户“把特小一起做了吧”的上下文，将其理解为特效也一起做，更新为每招同一视频产出本体动作和特效。此版替代先前仅本体的生成提示词。仍只生成四段视频，没有额外的特效生成任务。

每招使用自己目录中的01／02／03三张图，按上N、下S、右E上传为参考图；复制同目录prompt.txt。10秒、1:1、最高可用分辨率、无声音，关闭提示词自动改写（若有），不使用首尾帧模式。

| 目录 | 同片产出 | 特效位置 |
|---|---|---|
| 01_sweep_double | 逆潮双扫＋两次贴杖刀光 | Boss居中，刀光随骨杖 |
| 02_tentacle_cast | 按掌＋椭圆预警＋一根触手刺出收回 | Boss在左，触手在右侧空白区 |
| 03_tide_call | 低位划掌＋水带铺开／稳定保持／收尽 | Boss在左，水带在右侧空白区 |
| 04_bell_chant | 立杖叩地＋单圈低平钟波 | Boss在左，钟波在右侧空白区 |

各片0–3秒上、3–6秒下、6–10秒右；方向间硬切，段内锁向。左向继续镜像右向。先生成双扫，观察去程／回扫、间隔拧身、手臂连接、刚性骨杖与刀光同步，再扩展其余三招。

后三招的右侧空白用于同片制作独立特效：无需玩家、场景或标靶，不把特效接到Boss身体上，也不画分屏边框。三张输入图只含既有Boss和纯品红留白；带字composition-preview.png只是布局说明，不上传给生成器。两种布局均保留同一角色缩放、Y根位和当前配色，仅改变X摆放。

成片交回后，刀光沿用本体帧；右侧特效由Codex按实际画面裁出，单独在玩家锁定落点、潮线位置或Boss脚下播放。预警与命中仍按游戏有效时间控制，潮线持有帧可延长为5秒，钟波视觉不替代真实柱墙遮挡。这些是后续接入方案，当前未生成动画、最终特效Sprite或新增Unity玩法。

首尾特效均收尽，保持纯品红、清楚像素边缘、完整留边，不加入地板、投影、半透明辉光或画面缩放。触手只一根且材质匹配Boss原有触须；潮线只一条低平灰蓝绿水带；钟波仅一圈、椭圆长短轴约2:1。角色原有两条后触须不增减。

保留原始MP4，不二次剪辑、重压、插帧、加字或水印。提示词位置与时间是制作目标，须看片检查；不得在收到视频前声称已经完成特效质量或实战验证。原稿特效文字仅作材质／形状参考，其旧单片规则不覆盖用户当前三向同片要求。来源、配色SHA、布局根位与文件校验见manifest.json。
'''
    (DELIVERY / 'README.md').write_text(readme, encoding='utf-8')
    (DELIVERY / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    files += [DELIVERY / 'README.md', DELIVERY / 'manifest.json', DELIVERY / 'composition-preview.png']
    assert len(files) == 19 and all(path.is_file() for path in files)
    for record in manifest['attacks']:
        assert sha(DELIVERY / record['prompt']) == record['prompt_sha256']
        for item in record['inputs']:
            assert sha(DELIVERY / item['file']) == item['sha256']
    print(json.dumps({'directory': str(DELIVERY),
                      'prompts': [{'attack': x['name'], 'characters': x['characters']} for x in manifest['attacks']],
                      'files': len(files), 'sources_unchanged': True}, ensure_ascii=False))


if __name__ == '__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    main()
