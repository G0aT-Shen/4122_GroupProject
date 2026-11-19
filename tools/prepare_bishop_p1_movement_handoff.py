"""Package the user's P1 N/S/E references and concise standalone video prompts.

No model calls or game-resource changes. Developer record: Shen Hanyang.
"""
from pathlib import Path
import hashlib
import json
import shutil
import zipfile

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[1]
SOURCE = ROOT / 'gdd/design/art/source/bishop_p1_movement_2026_11_17'
DELIVERY = SOURCE / 'delivery'
DIRECTIONS = {
    'n': ('上', '固定背面朝屏幕上方，只见后脑、后冠和背部，不露正脸，不在背上画脸或心脏。'),
    's': ('下', '固定正面朝屏幕下方，保持原图脸和胸口朝向；小琥珀心脏固定在上中央胸骨，不滑向腹部。'),
    'e': ('右', '固定右侧面朝屏幕右方，保持原图侧面轮廓和遮挡，不转正面，不为露出心脏扭转胸口。'),
}


def prompt(direction):
    return (
        '仅用上传的单方向图，制作同一只P1潮蚀主教的原地行走循环。保留瘦高直立体型、紫色尖冠、破旧紫靛祭袍、灰蓝皮肤和贝骨弯头权杖；正常双腿，不变巨兽、不增触肢。'
        + DIRECTIONS[direction][1]
        + '\n'
        '5秒，1:1，固定斜俯视正交镜头；全程保持输入图比例、光色和构图，身高约占画面44%，虚拟接地根固定在(50%,71.1%)。不平移、不缩放、不转身；全身整杖始终留边。'
        '\n'
        '0–0.5秒保持原姿；0.5–4.5秒做两个完整、均匀的2秒步态循环：双腿交替小步抬脚、落脚、承重，沉重缓慢但持续前行感，上身直立、起伏小，袍摆有限随动。右手始终握同一把刚性权杖，小幅随步移动，不换手、不挥杖、不镜像；关节自然，体量和杖长稳定。每周期起止姿态及脚步、武器相位一致；4.5–5秒保持原姿。只原地迈步，游戏添加位移，不跑跳、不攻击。'
        '\n'
        '保持原图细密硬边像素簇和材质。全片均匀纯品红#FF00FF背景，无地面、投影、场景、特效、残影、模糊、文字、水印或声音；背景不变色、不渐隐。'
    )


def main():
    DELIVERY.mkdir(parents=True, exist_ok=True)
    manifest = {
        'developer_record': 'Shen Hanyang', 'date': '2026-11-17',
        'request': 'P1 N/S/E movement reference and concise prompts; user generates videos',
        'status': 'references_and_prompts_only_not_animation',
        'source_archive': json.loads((SOURCE / 'source-archive.json').read_text(encoding='utf-8')),
        'recommended_settings': {'duration_seconds': 5, 'aspect_ratio': '1:1', 'camera': 'fixed',
                                 'resolution': 'highest available; input is 1024x1024', 'audio': False},
        'directions': [],
    }
    for direction, (label, _) in DIRECTIONS.items():
        src = SOURCE / f'originals/bishop-video-prompts/references/magenta/bishop_p1_{direction}.png'
        dst = DELIVERY / f'bishop_p1_walk_{direction}_input.png'
        shutil.copyfile(src, dst)
        text = prompt(direction)
        prompt_path = DELIVERY / f'bishop_p1_walk_{direction}_prompt.txt'
        prompt_path.write_text(text + '\n', encoding='utf-8')
        with Image.open(dst) as image:
            assert image.size == (1024, 1024)
            assert image.convert('RGB').getpixel((0, 0)) == (255, 0, 255)
        source_sha = hashlib.sha256(src.read_bytes()).hexdigest()
        assert source_sha == hashlib.sha256(dst.read_bytes()).hexdigest()
        manifest['directions'].append({'direction': direction.upper(), 'label': label,
                                      'input': dst.name, 'prompt': prompt_path.name,
                                      'input_sha256': source_sha, 'prompt_characters': len(text)})

    font = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 21)
    small = ImageFont.truetype('C:/Windows/Fonts/msyh.ttc', 16)
    preview = Image.new('RGB', (960, 370), '#111a25')
    draw = ImageDraw.Draw(preview)
    for col, (direction, (label, _)) in enumerate(DIRECTIONS.items()):
        draw.text((col*320+18, 12), f'{label}  {direction.upper()}', font=font, fill='#ddcba2')
        sprite = Image.open(SOURCE / f'originals/bishop-art/sprites/p1/bishop_p1_{direction}.png').convert('RGBA')
        preview.paste(sprite, (col*320+32, 53), sprite)
        draw.text((col*320+18, 330), '上传对应的品红底原图', font=small, fill='#9caebb')
    preview.save(DELIVERY / 'directions-preview.png')
    (DELIVERY / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    (DELIVERY / 'README.md').write_text(
        '# 潮蚀主教P1：上／下／右移动视频制作包\n\n'
        '> 开发记录署名：Shen Hanyang\n\n'
        '2026-11-17。按用户要求交付上传图和精简提示词，由用户生成视频。本包没有移动动画，也未修改Unity资源。\n\n'
        '| 方向 | 上传图 | 对应独立提示词 |\n| --- | --- | --- |\n'
        '| 上／背面 N | [品红图](bishop_p1_walk_n_input.png) | [提示词](bishop_p1_walk_n_prompt.txt) |\n'
        '| 下／正面 S | [品红图](bishop_p1_walk_s_input.png) | [提示词](bishop_p1_walk_s_prompt.txt) |\n'
        '| 右／侧面 E | [品红图](bishop_p1_walk_e_input.png) | [提示词](bishop_p1_walk_e_prompt.txt) |\n\n'
        '每次只上传一张对应的`_input.png`，粘贴同方向完整提示词；不要上传三向预览图。'
        '建议1:1、5秒、最高可用分辨率并关闭声音。若平台有提示词自动改写，关闭以保留锁向和构图约束。'
        '先生成右向样例，检查确实有双腿交替、持杖手不换、体型稳定，再生成上／下。\n\n'
        '原图为1024×1024纯品红输入，直接从用户原稿包复制，SHA256未改变。精简提示词保留角色身份、各向遮挡、'
        '固定镜头／比例／根点、两段循环和起止静止、脚步／权杖相位、刚性道具与自然关节、像素材质、去背和禁止项。'
        '压缩包中的其它招式及操作说明仅作为参考，本次仅制作P1 N/S/E移动。\n\n'
        '视频生成后保留原始文件，不加插帧、转码、剪辑、配乐或压缩，以便完整检查并抽取闭环。'
        '提示词约束不保证模型一定遵守；需查看整段视频，特别检查上下方向不转身、侧面不换手、无体型漂移和明显脚滑。\n',
        encoding='utf-8')
    archive = SOURCE / 'bishop_p1_movement_inputs_and_prompts.zip'
    with zipfile.ZipFile(archive, 'w', compression=zipfile.ZIP_DEFLATED) as out:
        for item in sorted(DELIVERY.iterdir()):
            if item.is_file():
                out.write(item, arcname=item.name)
    print(json.dumps({'archive': str(archive), 'bytes': archive.stat().st_size,
                      'prompt_characters': {x['direction']: x['prompt_characters'] for x in manifest['directions']}},
                     ensure_ascii=False))


if __name__ == '__main__':
    main()
