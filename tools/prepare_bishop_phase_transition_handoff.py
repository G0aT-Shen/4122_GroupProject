"""Prepare matched cutscene endpoints and concise prompts. No generation calls.

Developer record: Shen Hanyang, 2026-11-18.
"""
from pathlib import Path
import hashlib
import json
import zipfile
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT/'gdd/design/art/source/bishop_phase_transitions_2026_11_18'
BACKGROUND = ROOT/'Assets/_Project/Art/Environment/RoomExpansion48/boss_01_drowned_cathedral/composite.png'
CROP = (864,520,1632,952)
CANVAS = (1536,864)
ROOT_POINT = (768,668)

PROMPTS = {
    'p1_to_p2': '以首帧P1、尾帧P2制作5秒Boss变身过场，首尾各停0.5秒。同一主教正面原地：低头收身、琥珀心脏搏动；继而屈膝下沉、双腿外撑，祭袍沿裂口撕开，显露灰蓝蹼足，小腿后伸出两条触须；左臂展开，右手将贝骨弯杖斜举，沉重落定尾帧。保持人脸与二阶段体型，不提前变巨兽。同教堂、固定机位与接地点，保留像素硬边；少量贴地潮雾，不遮变身。骨杖刚性不换手，形体连续变化，禁叠化换图、转身、额外肢体、出框、字幕、水印和音频。',
    'p2_to_p3': '以首帧P2、尾帧P3制作5秒Boss变身过场，首尾各停0.5秒。主教痉挛前伏，躯干横向膨胀，头部压宽为鱼蛙形、横口裂开露密齿；肩部附眼与躯干鳃裂显露，双掌变成巨蹼掌、后腿变粗，两条后触须增至四条。紫冠开裂倾斜、祭袍撑裂，胸骨琥珀心脏扩大；左掌撑地、右手始终握同一骨杖，重重落定尾帧。同教堂、固定机位与接地点，保留像素硬边；少量潮雾，不遮变身。连续形变，禁叠化换图、转身、鸟喙羽翼、额外肢体、出框、字幕、水印和音频。',
}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    delivery = DEST/'delivery'
    delivery.mkdir(parents=True,exist_ok=True)
    background=Image.open(BACKGROUND).convert('RGB').crop(CROP).resize(CANVAS,Image.Resampling.NEAREST)
    endpoints={}
    phases=[]
    masks=[]
    for phase in [1,2,3]:
        source=ROOT/f'Assets/_Project/Resources/BishopP{phase}Movement/idle_s.png'
        sprite=Image.open(source).convert('RGBA')
        assert sprite.size==(256,256)
        scaled=sprite.resize((512,512),Image.Resampling.NEAREST)
        point=(ROOT_POINT[0]-256,ROOT_POINT[1]-472)
        box=scaled.getbbox()
        assert box and point[0]+box[0]>0 and point[1]+box[1]>0
        assert point[0]+box[2]<CANVAS[0] and point[1]+box[3]<CANVAS[1]
        frame=background.copy()
        frame.paste(scaled,point,scaled)
        endpoints[phase]=frame
        mask=Image.new('L',CANVAS,0)
        mask.paste(scaled.getchannel('A'),point)
        masks.append(mask)
        phases.append({'phase':phase,'source':str(source.relative_to(ROOT)),'source_sha256':sha(source),
                       'view':'S/front','transform':'nearest 2x, paste at (512,196); no pose edits or independent fitting'})
    # Verify every pixel outside the three silhouettes is exactly the same backdrop.
    import numpy as np
    outside=~np.any(np.stack([np.array(m)>0 for m in masks]),axis=0)
    for phase in [1,2,3]:
        assert np.array_equal(np.array(endpoints[phase])[outside],np.array(background)[outside])
    records=[]
    for name,start,end in [('p1_to_p2',1,2),('p2_to_p3',2,3)]:
        assert len(PROMPTS[name])<=230
        folder=delivery/name
        folder.mkdir(parents=True,exist_ok=True)
        first=folder/f'01_start_p{start}.png'
        last=folder/f'02_end_p{end}.png'
        endpoints[start].save(first)
        endpoints[end].save(last)
        (folder/'prompt.txt').write_text(PROMPTS[name]+'\n',encoding='utf-8')
        records.append({'transition':name,'start':str(first.relative_to(delivery)),'end':str(last.relative_to(delivery)),
                        'start_sha256':sha(first),'end_sha256':sha(last),'prompt_characters':len(PROMPTS[name])})
    assert sha(delivery/'p1_to_p2/02_end_p2.png')==sha(delivery/'p2_to_p3/01_start_p2.png')
    font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',22)
    preview=Image.new('RGB',(1536,2*468),'#17222c')
    draw=ImageDraw.Draw(preview)
    for row,(name,start,end) in enumerate([('P1 → P2',1,2),('P2 → P3',2,3)]):
        for col,phase in enumerate([start,end]):
            draw.text((col*768+16,row*468+8),f'{name}  |  '+('首帧' if col==0 else '尾帧'),font=font,fill='white')
            im=endpoints[phase].resize((768,432),Image.Resampling.NEAREST)
            preview.paste(im,(col*768,row*468+36))
    preview.save(delivery/'preview.jpg',quality=94)
    manifest={'developer_record':'Shen Hanyang','date':'2026-11-18','status':'user_generation_handoff_only',
              'format':'Two independent single-shot phase-transition cutscenes, start/end-frame mode',
              'canvas':list(CANVAS),'aspect':'16:9','duration_seconds_each':5,'start_hold_seconds':0.5,'end_hold_seconds':0.5,
              'background_source':str(BACKGROUND.relative_to(ROOT)),'background_sha256':sha(BACKGROUND),'background_crop':list(CROP),
              'reference_root':list(ROOT_POINT),'camera':'fixed front-facing whole-body shot using existing 2.5D cathedral backdrop',
              'phase_inputs':phases,'transitions':records,'shared_p2_frame_identical':True,
              'provenance':'Existing project cathedral artwork plus current imported user-video idle poses; deterministic Pillow composition. No model call, no video generation, no Unity runtime change.'}
    (delivery/'manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    (delivery/'README.md').write_text(
        '# 主教转阶段过场：首尾帧制作包\n\n开发记录署名：Shen Hanyang · 2026-11-18\n\n'
        '每段独立生成：选择首尾帧模式，将01_start设为首帧、02_end设为尾帧，粘贴同目录prompt.txt。'
        '16:9、5秒，关闭音频及自动提示词扩写（若有）。不要将两图都当普通多图参考，不要上传preview.jpg。\n\n'
        'P1→P2：收身蓄力→屈膝裂袍、蹼足及两条后触须显露→低伏站稳。'
        'P2→P3：躯干膨胀、鱼蛙头与巨掌显现→四触肢／破冠残袍→巨掌撑地。'
        '首尾各保留0.5秒，过渡只发生一次，不循环、不硬切换形态；变身中保持全身与权杖可见。\n\n'
        '使用当前已导入游戏的三个阶段S向待机图，与现有主教堂背景确定性合成，未生成新角色或重绘场景。'
        '四张图同背景、固定镜头与脚下定位；P1→P2尾帧和P2→P3首帧逐字节相同。'
        '这是带场景的过场首尾图，不是纯色底Sprite动画，也不是已经生成的视频；不包含Unity过场播放、锁输入或阶段触发改动。'
        '已检查静态构图、无主体裁切与背景一致性，实际变身质量仍需生成后看片。\n',encoding='utf-8')
    archive=DEST/'bishop_phase_transition_endpoints_and_prompts.zip'
    with zipfile.ZipFile(archive,'w',compression=zipfile.ZIP_DEFLATED) as out:
        for path in sorted(delivery.rglob('*')):
            if path.is_file():out.write(path,path.relative_to(delivery).as_posix())
    with zipfile.ZipFile(archive) as out:assert out.testzip() is None
    print(json.dumps({'archive':str(archive),'prompt_characters':{k:len(v) for k,v in PROMPTS.items()},'shared_p2_identical':True},ensure_ascii=False))


if __name__=='__main__':
    main()
