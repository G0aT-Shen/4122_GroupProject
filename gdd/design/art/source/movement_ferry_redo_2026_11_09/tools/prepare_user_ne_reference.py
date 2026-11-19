from pathlib import Path
from collections import deque
import numpy as np
from PIL import Image
import json,shutil
root=Path.cwd();base=root/'gdd/design/art/source/movement_ferry_redo_2026_11_09'
ref=base/'references';src=ref/'18-ne-user-single-original.png'
a=np.array(Image.open(src).convert('RGB'));r,g,b=[a[:,:,k].astype(np.int16) for k in range(3)]
candidate=(r>180)&(g<125)&(b>45)&((r-g)>95)&((r-b)>65)
h,w=candidate.shape;mask=np.zeros((h,w),bool);q=deque()
for x in range(w):
    for y in (0,h-1):
        if candidate[y,x]:mask[y,x]=True;q.append((y,x))
for y in range(h):
    for x in (0,w-1):
        if candidate[y,x] and not mask[y,x]:mask[y,x]=True;q.append((y,x))
while q:
    y,x=q.popleft()
    for ny,nx in ((y-1,x),(y+1,x),(y,x-1),(y,x+1)):
        if 0<=ny<h and 0<=nx<w and candidate[ny,nx] and not mask[ny,nx]:mask[ny,nx]=True;q.append((ny,nx))
a[mask]=[255,0,255]
# Matching enclosed background gaps receive the same replacement; character colours remain untouched.
a[candidate]=[255,0,255]
Image.fromarray(a).save(ref/'18-ne-user-single-magenta.png')
prompt='''仅使用上传的这一张参考图，制作同一角色的一次低身冲刺。参考图同时约束动作起点与终点的角色身份、身体朝向、人物比例、机械臂连接、持杖手和武器形状。整段完全锁定参考图已有的右后四分之三朝向，面向画面右上；背部为主、右侧轮廓为辅。头、肩、躯干、髋与双脚共同沿同一右上方向，绝不转为纯侧面或正背面，不转身，不换视角。
固定斜俯视正交相机，全身与整把手杖留在画内，原版暗调硬边像素风，帽子、围巾、灰蓝破长衣、黄铜机械臂和鞋尖保持原样。机械臂保持自然肩肘腕连接，位于身体侧前方，不背到身后；手杖始终由参考图同一只手握同一位置，杆长、钩头和折叠结构不变，不加第二把武器，不挥杖攻击。
4秒只发生一次冲刺动作：0–0.6秒保持参考姿态；0.6–0.85秒轻微屈膝压低重心；0.85–1.25秒沿右上方向低身发力，躯干前倾、后脚蹬地、前腿折收后踏稳，衣摆围巾短促后掠，双臂紧凑自然；1.25–1.5秒利落收势回到参考姿态；1.5–4秒保持该姿态。动作要有一次清楚的起、冲、止，不循环跑步、不跳跃、不翻滚、不趴地。源片的动作段随后会重定时为游戏约0.22秒。
身体始终保持实体，轮廓、厚度和大小稳定，不闪现、不消隐、不瞬移、不长高缩小、不全身拉伸。画面内角色根部位置稳定，游戏控制实际位移。不要生成残影、拖尾、烟雾、能量团或任何特效。
背景每帧都必须是上传图同样的纯品红#FF00FF，不能变红、变黑或渐变。单角色、1:1、768P，无地面、投影、场景、文字、UI、水印、配乐或音效。'''
(base/'prompts/18-H-dash-ne-user-single.txt').write_text(prompt,encoding='utf-8')
# Handoff copy reproduces the saved reference/prompt, without rewinding task or approval state.
print('Prepared sole user-selected reference; background replacement pixels',int(candidate.sum()))
