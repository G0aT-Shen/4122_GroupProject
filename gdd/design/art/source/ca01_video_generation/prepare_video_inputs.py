"""Prepare video-model references and prompts from current CA-01 runtime artwork.

Only writes this handoff directory; does not modify Unity assets.
"""
from pathlib import Path
import json
from PIL import Image

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[4]
RESOURCES = ROOT / 'Assets/_Project/Resources'
BACKGROUND = (232, 230, 222, 255)

DIRECTIONS = {
    's': ('右侧', '严格保持参考图的右侧面，人物面朝画面右方，所有动作朝右完成；不转身，不展示正面或背面。'),
    'f': ('正面', '严格保持参考图的正面，是俯视动作游戏中角色朝画面下方的方向；所有攻击朝画面下方完成，不改为侧面，不向镜头走近或放大。'),
    'b': ('背面', '严格保持参考图的背面，人物面朝画面上方，始终看见帽子和长衣背部；所有攻击朝画面上方完成，不回头，不展示脸部，不改为侧面。'),
}

COMMON = '''以输入的单人角色图片为严格外观参考，制作可供二维游戏抽帧使用的单一动作动画。只出现同一个完整角色。保留原图的高精度像素画风、硬边像素块、暗灰破宽檐帽、青灰高领围巾、破损长衣、分段黄铜机械左臂和黄铜靴尖。人物的头身比例、帽檐轮廓、衣服破口、机械臂结构和配色始终一致，手臂归属按参考图保持，手始终牢握武器，不换手。
武器是参考图中的黄铜机械潮钩杖：刚性的黑钢长杆、铜绿握带、黄铜铰轴、可折叠钩爪。长杆长度和形状恒定，仅钩爪铰链可在指定动作中开合。武器随手臂和手腕运动，不漂浮、不弯曲、不穿过手掌。
固定游戏视角和正交镜头，镜头完全静止，人物大小恒定，保持参考图的构图与地面高度。人物脚底对应的地面锚点锁定；允许抬脚、屈膝、躯干转动和衣摆跟随，角色根节点不在画面中移动，移动距离由游戏程序负责。全程完整呈现帽子、靴子和武器的运动范围，边缘保留空白。
背景全程保持与输入图片相同的纯色浅灰，不出现地面线、阴影、场景、敌人、道具、文字或界面。保持清楚的像素轮廓，光照恒定。只生成下述一个动作。'''

ACTIONS = {
    'idle': ('静止待机', '维持输入图的待机姿势，钩爪折叠，角色和武器完全静止；不添加呼吸、摇晃、衣摆摆动或周期闪光。该状态直接使用参考静帧即可，无需消耗视频生成次数。'),
    'walk': ('原地行走', '钩爪保持折叠。角色沿既定朝向原地行走，左右脚交替迈步、抬脚、落脚，骨盆小幅起伏，膝盖自然弯曲，衣摆有轻微滞后，持杖手稳住潮钩杖。脚步具有明确的接触、承重、抬腿阶段，不滑步。连续展示相同的完整步态循环，视频起止姿势和运动相位匹配；人物不在画面中平移。'),
    'run': ('原地跑步', '钩爪保持折叠。角色沿既定朝向原地跑步，身体小幅前倾，交替抬膝与蹬地，步幅和步频比行走更大，具有清晰的短暂腾空与落地缓冲，衣摆向运动后方扬起。帽子牢固，持杖手稳住武器，不把杖当拐杖逐步点地。连续展示相同的完整跑步循环，起止运动相位匹配；人物不在画面中平移。'),
    'attack': ('第一段：潮扫', '先保持待机约0.5秒。随后完成一次横扫：屈膝降低重心，躯干轻微反拧，持杖手把折叠钩爪的潮钩杖带到身体后侧蓄势，再由腰肩带动沿面朝方向的前方区域快速横扫。杖杆绕握点转动，钩头划出清晰的横向弧线；身体随挥击转动，末端有轻微过冲，然后减速收杖回到输入图的待机姿势。动作约1秒，余下时间静止。只挥一次，钩爪全程折叠，保留清楚的蓄势、挥击、收招，不接第二段。'),
    'attack2': ('第二段：回钩', '先保持待机约0.5秒。随后完成一次回钩：屈膝，向面朝方向的前方送出潮钩杖，黄铜铰链带动外钩爪机械展开；伸出的钩头形成可读的抓钩轮廓。躯干反向转动，屈肘将钩头沿前方弧线向身体拉回，表现出有阻力的钩拉力量和短暂回弹。最后钩爪折叠，收杖回到输入图的待机姿势。动作约1秒，余下时间静止。只做一次回钩，画面没有敌人或被拉物体，不接重砸。'),
    'attack3': ('第三段：落锚', '先保持待机约0.5秒。随后完成一次重砸：双脚稳住，屈膝蓄势，持杖手将潮钩杖举到头顶上方，黄铜机械钩爪展开。利用肩部、腰部和腿部发力，将刚性杖杆连同展开钩头沿前下方弧线迅速砸向面朝方向前方的地面高度。冲击瞬间身体明显下沉，杖头短暂停住；随后小幅回弹，身体起身，钩爪折叠，回到输入图的待机姿势。动作约1.2秒，余下时间静止。只砸一次，无裂地、尘土、光环或镜头震动。'),
    'charge_release': ('Q技能：蓄力与释放', '先保持待机约0.5秒。随后缓慢屈膝，将潮钩杖举到头顶上方，钩爪通过黄铜铰链展开，身体绷紧并维持清楚的举杖蓄力姿势约1秒。接着沿面朝方向前下方快速重砸，身体下沉，钩头触及前方地面高度后短暂停住，出现小幅机械回弹。最后起身收杖、折叠钩爪并恢复输入图的待机姿势，剩余时间保持静止。只蓄力释放一次；蓄力阶段保持稳定，便于后期截取并延长持姿。无能量球、进度条、发光、冲击环或尘土。'),
    'dash': ('闪避：短冲刺', '先保持待机约0.5秒。随后完成一次短冲刺闪避的原地动作：迅速屈膝压低重心，躯干朝面朝方向倾斜，后脚有力蹬地，双腿短暂收拢再伸展，长衣衣摆向后拉起，持杖手将折叠潮钩杖收紧靠近身体，保持钩头不擦过地面。随后前脚落地、屈膝缓冲、恢复输入图的站立姿势。动作约0.8秒，余下时间静止。角色根节点固定；只展示蹬地、低姿掠行和落地动作，由游戏代码添加位移。只闪避一次，头部始终朝原方向，不翻滚、不翻筋斗、不瞬移，不添加残影。'),
    'hit': ('受击', '先保持待机约0.5秒。随后表现一次来自面朝方向前方的撞击：肩部和胸口迅速向后缩，膝盖弯曲，头部和帽子小幅后仰，机械臂短暂绷紧，持杖手始终握住折叠潮钩杖。躯干出现一次短促后坐与回弹，随后重新稳住身体并恢复输入图的待机姿势。动作约0.7秒，余下时间静止。根节点不后退，只受击一次，不倒地，不出现攻击者、血液、闪白或红色覆盖。'),
    'death': ('死亡倒地', '先保持待机约0.5秒。随后完成一次失去支撑的倒地：膝盖逐渐弯曲，头和肩垂下，机械臂放松，身体向既定视角可见的一侧缓慢失衡，屈膝跪落后倒伏。折叠潮钩杖随持杖手降低，最终随身体停在地面高度，不飞出画面。倒地约1.5秒，剩余时间一直保持同一倒地姿势，身体和武器彻底静止。完整身体和武器不能裁切；不站起、不复活、不回到待机，不溶解、不血腥、不淡出。此动作允许倒地轮廓离开站立脚底位置，整个过程仍不产生游戏世界的平移。'),
    'interact': ('交互', '先保持待机约0.5秒。随后完成一次短交互：双脚保持稳定，身体小幅前倾，空闲手朝面朝方向前方伸出，手指做一次短促触碰或确认动作；持杖手仍握住折叠潮钩杖并把它稳定在身体一侧，不换手。空闲手收回，躯干起身，恢复输入图的待机姿势。动作约1秒，余下时间静止。只交互一次，不生成门、箱子、按钮或其他物体，不改成攻击。'),
}

NEGATIVE = '镜头移动，推拉，摇镜，震屏，透视变化，旋转视角，角色转身，角色平移，缩放漂移，多角色，多动作串联，多余肢体，多余手指，左右手互换，机械臂消失，换衣服，换帽子，五官重绘，武器替换，长杆弯曲，武器漂浮，手掌穿模，画面裁切，3D渲染，写实皮肤，平滑矢量画，模糊，运动模糊，景深，抗锯齿软边，像素纹理闪烁，发光，粒子，特效，阴影，场景，文字，水印，界面，棋盘格背景'


def main():
    (OUT / 'references').mkdir(parents=True, exist_ok=True)
    (OUT / 'prompts').mkdir(parents=True, exist_ok=True)
    records = []
    manifest = json.loads((RESOURCES / 'CA01VideoTrial/manifest.json').read_text(encoding='utf-8-sig'))
    clips = {clip['name']: clip for clip in manifest['clips']}
    preview = Image.new('RGBA', (1536, 864), BACKGROUND)
    for index, (direction, (label, view)) in enumerate(DIRECTIONS.items()):
        clip = clips[f'idle_{direction}']
        source = RESOURCES / (clip['resource'] + '.png')
        sprite = Image.open(source).convert('RGBA').crop((0, 0, clip['width'], clip['height']))
        assert sprite.size == (256, 160)
        canvas = Image.new('RGBA', (1536, 864), BACKGROUND)
        canvas.alpha_composite(sprite.resize((1280, 800), Image.Resampling.NEAREST), (128, 32))
        target = OUT / 'references' / f'ca01_tidehook_{direction}_input.png'
        canvas.convert('RGB').save(target)
        preview.alpha_composite(sprite.resize((512, 320), Image.Resampling.NEAREST), (index * 512, 272))
        records.append({'file': str(target.relative_to(OUT)), 'source': str(source.relative_to(ROOT)), 'direction': direction, 'size': [1536, 864], 'method': 'nearest-neighbor 5x on solid background, no generated edits'})
        for action, (title, motion) in ACTIONS.items():
            prompt = f'{COMMON}\n\n方向要求：{view}\n\n本次动作：{title}\n{motion}\n'
            (OUT / 'prompts' / f'{action}_{direction}.txt').write_text(prompt, encoding='utf-8')
    preview.convert('RGB').save(OUT / 'references' / 'three_views_preview_only.png')
    for direction in DIRECTIONS:
        for state in ('folded', 'deployed'):
            source = ROOT / f'gdd/design/art/source/weapon_tidehook/{state}_{direction}.png'
            sprite = Image.open(source).convert('RGBA')
            canvas = Image.new('RGBA', (768, 768), BACKGROUND)
            enlarged = sprite.resize((sprite.width * 6, sprite.height * 6), Image.Resampling.NEAREST)
            canvas.alpha_composite(enlarged, ((768 - enlarged.width) // 2, (768 - enlarged.height) // 2))
            target = OUT / 'references' / f'weapon_{state}_{direction}_reference.png'
            canvas.convert('RGB').save(target)
            records.append({'file': str(target.relative_to(OUT)), 'source': str(source.relative_to(ROOT)), 'method': 'nearest-neighbor 6x on solid background, no generated edits'})
    (OUT / 'negative_prompt.txt').write_text(NEGATIVE + '\n', encoding='utf-8')
    (OUT / 'reference_manifest.json').write_text(json.dumps(records, ensure_ascii=False, indent=2), encoding='utf-8')
    lines = [
        '# 缄默者：视频模型动作生成包', '',
        '按当前黄铜机械潮钩杖版本整理。参考图均从项目已有素材确定性提取，未调用生成模型。', '',
        '## 直接使用', '',
        '1. 先做右侧版本：上传 `references/ca01_tidehook_s_input.png`，复制 `prompts/attack_s.txt` 的全文，先验证一次横扫。',
        '2. 一条视频只做一个动作、一个方向。每个 txt 都已包含公共外观约束、视角和动作，无需拼接。',
        '3. 建议在模型界面选择 16:9、24fps（如支持）、约5秒、最高可用清晰度；如仅支持4秒或6秒，仍只做一次单次动作，余下时间保持结尾姿势。关闭自动运镜及音效。',
        '4. 步行和跑步生成循环；其他动作先待机、做一次动作、保持结尾。视频里的动作时间用于生成展示，抽帧后按游戏参数重新定时。',
        '5. 支持负面提示词时填 `negative_prompt.txt`；不支持时只用主提示词也可。', '',
        '## 上传素材与方向', '',
        '| 文件 | 用途 |', '|---|---|',
    ]
    for direction, (label, _) in DIRECTIONS.items():
        lines.append(f'| [ca01_tidehook_{direction}_input.png](references/ca01_tidehook_{direction}_input.png) | {label}所有动作的首帧/主要角色参考 |')
    lines += ['', '侧面只生成面朝右版本，左侧沿用项目现有水平镜像方案；镜像也会翻转机械臂和武器的视觉左右关系。', '',
              '单图模型只上传相应的角色图。支持额外参考图的模型：对应方向的 `weapon_folded_{f,b,s}_reference.png` 用于行走、跑步、横扫、闪避；回钩、重砸、蓄力再附 `weapon_deployed_{f,b,s}_reference.png`。附图仅说明武器结构，主画面仍然只有一个持武器角色。', '',
              '`three_views_preview_only.png` 仅供人工查看，避免作为视频首帧上传。原始概念三视图、旧手杖和旧动作表不作为本轮的动作首帧。', '',
              '## 动作列表', '', '| 动作 | 右侧提示词 | 正面提示词 | 背面提示词 |', '|---|---|---|---|']
    for action, (title, _) in ACTIONS.items():
        links = ' | '.join(f'[{action}_{d}.txt](prompts/{action}_{d}.txt)' for d in DIRECTIONS)
        lines.append(f'| {title} | {links} |')
    lines += ['', '待机采用项目静帧，不必生成视频。共30条实际视频任务，另附3条待机约束文本。Q视频中可抽出举杖持姿作为蓄力状态，释放部分单独使用；Q范围特效由游戏系统添加。', '',
              '## 抽帧接入约束', '',
              '常规生成视频不提供可靠透明通道。浅灰底是用于后期分割的工作底色，不是透明成品；需要去背景并检查深灰衣料与边缘，不能把浅灰底直接导入游戏。', '',
              '抽帧后裁切、去背景、统一调色并检查外观漂移，最终整理为256×160 RGBA动作帧、二值透明、PPU48、站姿脚底锚点(128,132)，Unity归一化Pivot(0.5,0.175)。人物原地播放，位移、无敌帧、命中判定和技能特效由玩法代码负责。死亡最后一帧保持倒地，其余单次动作收回待机；检查武器不被裁切。', '',
              '视频输出的精确像素网格、循环接缝和帧间一致性需要后期检查，提示词无法保证。帧数以当前 `Assets/_Project/Resources/CA01VideoTrial/manifest.json` 为参考。', '',
              '## 公共外观约束', '', '```text', COMMON, '```', '', '## 各动作内容', '']
    for action, (title, motion) in ACTIONS.items():
        lines += [f'### {title} / {action}', '', motion, '']
    (OUT / 'README.md').write_text('\n'.join(lines) + '\n', encoding='utf-8')
    print(json.dumps({'references': len(records), 'promptFiles': len(DIRECTIONS) * len(ACTIONS), 'actualVideoTasks': 30, 'output': str(OUT)}, ensure_ascii=False))


if __name__ == '__main__':
    main()
