"""Fresh exports; never reuse old recordings or overwrite historical reports. Shen Hanyang."""
from pathlib import Path
H=Path(__file__).resolve().parent
OLD=H.parent/'identity_correction_2026_11_09'
for filename in ['export_eight_directions.py','export_delivery_evidence.py','inspect_runtime.py','build_review_page.py']:
    text=(OLD/filename).read_text(encoding='utf-8').replace('movement-identity-correction-2026-11-09','movement-cohesion-fix-2026-11-09')
    if filename=='export_eight_directions.py':
        text=text.replace('当前四斜向冲刺为独立素材；NE跑步复用原片修正尺度，SW／SE跑步按旧主角重做；S恢复旧版。四斜向行走仍用正背／正面，NW跑步仍用正背。左右沿用旧侧向与镜像。','四斜向跑步和冲刺均有独立素材。NE跑步／冲刺重新以旧主角纹理母版生成；NW补独立跑步。SW／SE沿用重做动作并固定校色；S跑步保留旧版。斜向行走仍复用旧正面／背面，左右沿用旧侧向与镜像。')
    elif filename=='export_delivery_evidence.py':
        text=text.replace("[('run-ne','右上跑步'),", "[('run-ne','右上跑步'),('dash-ne','右上冲刺'),('run-nw','左上跑步'),")
        text=text.replace('Six action previews','Eight action previews')
    elif filename=='inspect_runtime.py':
        text=text[:text.index('# Source-to-current identity comparison')]+text[text.index('summary=dict(actualGameViewFrames'):]
    else:
        text=text.replace('右上跑步沿用原片修正固定尺度。向下跑步保留旧版，右上冲刺保留已认可版。','本轮右上跑步与冲刺以旧主角纹理母版重新生成，左上补独立跑步，左下等现有动作固定校色。向下跑步保留旧版。')
        text=text.replace('斜向行走及左上跑步仍沿用旧正面／背面素材。','斜向行走仍沿用旧正面／背面素材；四斜向跑步与冲刺已有独立素材。32条AP动作统一尺寸与衣料色，部分机械臂银灰差异仍单独列为待修，不作为整体一致已获认可。')
        text=text.replace('<article><h2>右上／左上 · 空地切换补录</h2><video controls muted playsinline preload="metadata" src="northern-runtime-review.mp4"></video></article>', '<article><h2>动作族 · 游戏内渲染对照</h2><p>旧站姿、攻击与32条技能／交互／死亡按固定时间采样；用于比较人物大小和材质，不作为战斗输入录像。</p><a href="action-family-game-contact.jpg"><img style="width:100%" src="action-family-game-contact.jpg"></a></article>')
        text=text.replace('choose(5,false)','choose(1,false)')
    (H/filename).write_text(text,encoding='utf-8')
print('Fresh export scripts prepared.')
