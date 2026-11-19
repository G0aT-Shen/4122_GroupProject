"""Package three references and one concise multi-direction walk prompt per phase.

Developer record: Shen Hanyang, 2026-11-17. No model calls.
"""
from pathlib import Path
import hashlib
import json
import sys
import zipfile
from PIL import Image, ImageDraw, ImageFont

ROOT=Path(__file__).resolve().parents[1]
SOURCE=ROOT/'gdd/design/art/source/bishop_p2_p3_movement_2026_11_17'
ARCHIVE=Path('C:/Users/Lenovo/Desktop/潮蚀主教_美术与Boss战视频提示词_完整合集.zip')
IDENTITY={
    2:'潮蚀主教二阶段「潮涌」：灰蓝人脸、紫冠、裂开的紫靛祭袍、小琥珀心脏；宽低屈膝、上身前倾，双腿双蹼足交替蹚行，骨盆不拔高。右手斜举贝骨弯杖，左手维持前伸戒备；小腿后两条触须仅随落脚有限收放，不替代双腿，不变一阶段直立体态或三阶段巨兽。',
    3:'潮蚀主教三阶段「深海真身」：宽扁鱼蛙头、横裂密齿巨口、肩部附眼、粗壮鳃裂躯干、巨大蹼掌、两条粗壮后腿和腰后四条触肢；破裂倾斜紫冠、残袍披带、较大琥珀心脏。保持低伏前倾，后腿交替重步，左巨掌间歇撑地；右手全程握贝骨弯杖，触肢有限拖随。保持非人巨兽，禁正常人脸、鸟喙、羽毛和翅膀。',
}


def prompt(phase):
    return (
        '用上传三图制作同一Boss的三向原地行走素材：图1背面朝上N，图2正面朝下S，图3右侧面朝右E。10秒、1:1，固定斜俯视正交镜头。'
        '0–3秒只按图1走，3–6秒只按图2走，6–10秒只按图3走；切段直接硬切到对应参考姿态，段内锁向，不旋转过渡、交叉溶解或分屏；每帧只有一只完整Boss。\n'
        +IDENTITY[phase]+'\n'
        '每段至少完成一个均匀的完整步态循环，短暂保持起止姿，循环起止脚步、触肢和权杖相位一致。抬脚、落脚、承重要清楚，关节自然；只原地迈步，不整体平移。'
        '各段角色基础比例、脚下定位、留白及光色严格对应参考图，动作有余量，全身整杖和触肢不出框，不推拉镜头、不漂移、不忽大忽小。\n'
        '按各向参考保持同一造型、肢体数量、像素硬边和材质；右手始终持同一刚性杖，不换手、不镜像、不伸缩。上向只见背部，背上无脸无心脏；下向心脏固定在上中央胸骨；右向保持侧面自然遮挡，不扭成正面。'
        '纯品红#FF00FF背景，禁止地面、投影、攻击、特效、残影、模糊、发光、字幕、数字、方向标签、水印和声音。'
    )


def main():
    SOURCE.mkdir(parents=True,exist_ok=True)
    manifest={'developer_record':'Shen Hanyang','date':'2026-11-17',
        'status':'references_and_prompts_only_user_generates_videos',
        'archive_sha256':hashlib.sha256(ARCHIVE.read_bytes()).hexdigest(),
        'video_settings':{'duration_seconds':10,'aspect_ratio':'1:1','resolution':'highest available','audio':False},
        'timeline':[{'seconds':[0,3],'reference':1,'direction':'N'},{'seconds':[3,6],'reference':2,'direction':'S'},
                    {'seconds':[6,10],'reference':3,'direction':'E'}],
        'reference_canvas':[1024,1024],'reference_root_top_left':[512,728],
        'reference_transform':'256 sprite nearest x2 then paste at (256,256), magenta exterior; no coordinate annotations',
        'phases':[]}
    font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',21)
    preview=Image.new('RGB',(960,650),'#17222c')
    draw=ImageDraw.Draw(preview)
    with zipfile.ZipFile(ARCHIVE) as source:
        for row,phase in enumerate([2,3]):
            folder=SOURCE/f'delivery/p{phase}'
            originals=SOURCE/f'originals/p{phase}'
            folder.mkdir(parents=True,exist_ok=True);originals.mkdir(parents=True,exist_ok=True)
            records=[]
            for col,(direction,label) in enumerate([('n','上／背面'),('s','下／正面'),('e','右／侧面')]):
                name=f'bishop_p{phase}_{direction}.png'
                data=source.read(f'bishop-art/sprites/p{phase}/{name}')
                original=originals/name;original.write_bytes(data)
                sprite=Image.open(original).convert('RGBA');assert sprite.size==(256,256)
                reference=Image.new('RGB',(1024,1024),(255,0,255))
                scaled=sprite.resize((512,512),Image.Resampling.NEAREST)
                reference.paste(scaled,(256,256),scaled)
                target=folder/f'0{col+1}_bishop_p{phase}_{direction}_input.png'
                reference.save(target)
                assert reference.getpixel((0,0))==(255,0,255)
                draw.text((col*320+16,row*325+12),f'P{phase}  图{col+1}  {label}',font=font,fill='#e0cda4')
                preview.paste(sprite,(col*320+32,row*325+50),sprite)
                records.append({'direction':direction.upper(),'upload_order':col+1,'file':str(target.relative_to(SOURCE/'delivery')),
                    'source_sha256':hashlib.sha256(data).hexdigest(),'input_sha256':hashlib.sha256(target.read_bytes()).hexdigest()})
            text=prompt(phase)
            (folder/f'bishop_p{phase}_walk_n_s_e_prompt.txt').write_text(text+'\n',encoding='utf-8')
            (originals/'original-walk-e-prompt.txt').write_bytes(source.read(f'bishop-video-prompts/prompts/p{phase}/bishop_p{phase}_walk_e.txt'))
            manifest['phases'].append({'phase':phase,'prompt_characters':len(text),'inputs':records})
    preview.save(SOURCE/'delivery/directions-preview.png')
    (SOURCE/'delivery/manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (SOURCE/'delivery/README.md').write_text(
        '# 主教P2／P3：一片三向行走\n\n> 开发记录署名：Shen Hanyang · 2026-11-17\n\n'
        '每个阶段单独生成一次，每次上传该阶段目录下的01／02／03三张input图，分别为上N／下S／右E；复制同目录完整提示词。'
        '使用支持多张参考图的模式，三张都作为参考图，不指定为首尾帧。设置10秒、1:1、最高可用分辨率，关闭声音及提示词自动改写（若有）。\n\n'
        '成片顺序为0–3秒上、3–6秒下、6–10秒右，方向之间硬切；每段独立固定朝向，保留循环首尾。'
        '只上传对应阶段的三张input图，不上传两个阶段混合预览，也不同时放入两个阶段的六张图。\n\n'
        '输入图由原稿透明单帧按统一比例确定性合成，1024²品红底，没有坐标或文字标记。'
        '提示词用“对应参考图的脚下定位”代替数值根点，减少模型把定位数字画成字幕的风险。'
        '原始来源与SHA见manifest；原包提示词只是造型参考，本交付的三段硬切规则取代原单向“不剪镜头”规则。\n\n'
        '由用户生成视频，本包只含三向参考与提示词；多参考和时间约束仍需看片确认。保留原始MP4，不插帧、加字幕或二次剪辑。'
        '当前游戏P1左向按用户最新要求镜像右向，后续阶段可沿用同一显示策略。\n',encoding='utf-8')
    archive=SOURCE/'bishop_p2_p3_three_direction_walk_inputs_and_prompts.zip'
    with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED) as output:
        for p in sorted((SOURCE/'delivery').rglob('*')):
            if p.is_file():output.write(p,p.relative_to(SOURCE/'delivery').as_posix())
    with zipfile.ZipFile(archive) as output:assert output.testzip() is None
    print(json.dumps({'archive':str(archive),'bytes':archive.stat().st_size,
        'prompt_characters':{f'p{x["phase"]}':x['prompt_characters'] for x in manifest['phases']}},ensure_ascii=False))


if __name__=='__main__':
    sys.stdout.reconfigure(encoding='utf-8')
    main()
