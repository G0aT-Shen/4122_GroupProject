"""Prepare the user-supplied webbed juvenile and bishop pilot references."""
from pathlib import Path
import hashlib
import json
import shutil

import numpy as np
from PIL import Image


PROJECT = Path(__file__).resolve().parents[1]
REVIEW = Path(r"C:\Users\Lenovo\.codex\visualizations\2026\11\09\01a1bfab-a9cb-7f82-8241-a9a8b2ef2479\enemy-boss-review")
OUT = PROJECT / "gdd/design/art/source/enemy_boss_pilots_2026_11_09"


def save_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def remove_small_components(mask, minimum=12):
    visited = np.zeros_like(mask)
    result = np.zeros_like(mask)
    height, width = mask.shape
    for y, x in zip(*np.nonzero(mask)):
        if visited[y, x]:
            continue
        stack = [(int(y), int(x))]
        visited[y, x] = True
        component = []
        while stack:
            cy, cx = stack.pop()
            component.append((cy, cx))
            for ny, nx in ((cy-1, cx), (cy+1, cx), (cy, cx-1), (cy, cx+1)):
                if 0 <= ny < height and 0 <= nx < width and mask[ny, nx] and not visited[ny, nx]:
                    visited[ny, nx] = True
                    stack.append((ny, nx))
        if len(component) >= minimum:
            ys, xs = zip(*component)
            result[ys, xs] = True
    return result


def main():
    for folder in ("originals", "references", "prompts", "videos", "processing"):
        (OUT / folder).mkdir(parents=True, exist_ok=True)
    source = REVIEW / "enemies/新建文件夹/蹼裔幼体.png"
    shutil.copy2(source, OUT / "originals/webbed_juvenile_eight_views.png")
    original = Image.open(source).convert("RGBA")
    # Source order faces left after the front view. Bottom-right is the SE view.
    rect = (1190, 496, 1586, 992)
    rgba = np.array(original.crop(rect))
    mask = rgba[:, :, 3] >= 192
    mask = remove_small_components(mask)
    rgba[:, :, 3] = np.where(mask, 255, 0)
    rgba[~mask, :3] = 0
    cleaned = Image.fromarray(rgba)
    bbox = cleaned.getbbox()
    cut = cleaned.crop(bbox)
    scale = 0.25
    cut = cut.resize((round(cut.width * scale), round(cut.height * scale)), Image.Resampling.NEAREST)
    seed = Image.new("RGBA", (256, 256))
    seed.alpha_composite(cut, (128 - cut.width // 2, 208 - cut.height))
    seed.save(OUT / "references/webbed_juvenile_idle_se.png")
    magenta = Image.new("RGBA", seed.size, (255, 0, 255, 255))
    magenta.alpha_composite(seed)
    magenta.convert("RGB").resize((1024, 1024), Image.Resampling.NEAREST).save(OUT / "references/webbed_juvenile_se_magenta.png")

    for relative, target in [
        ("bishop-art/sprites/p1/bishop_p1_se.png", "bishop_p1_idle_se.png"),
        ("bishop-video-prompts/references/magenta/bishop_p1_se.png", "bishop_p1_se_magenta.png"),
    ]:
        shutil.copy2(REVIEW / "bishop" / relative, OUT / "references" / target)

    common = """只用上传的这一张蹼裔幼体作为角色身份、起始姿态与材质依据，制作同一只生物的2D游戏动作源视频。固定右前四分之三SE、面朝屏幕右下，头肩髋与脚尖共同保持参考朝向，全程不转身。保持灰绿鳞皮、背部斑点、橙黄眼、红褐鳃裂、浅色腹部、深靛破短裙、两条手臂、两条后腿和同样蹼掌。不能增加触手、尾巴、衣物、武器或第三条手臂。肩肘腕、髋膝踝自然相连，身体宽高、头身比与四肢长度不变，不改成其他怪物或光滑3D。
固定斜俯视正交相机，1:1、768P、4秒。角色原地表演，根锚为画面(50%,81.25%)；角色基础可见高度约33%，保留参考图尺度。世界位移由游戏控制；不改变构图、缩放或角色位置，动作允许真实的关节和重心变化，不拉伸压扁整张身体。全身与蹼指全程在画内。硬边像素簇与原配色保持，不重新打光。每帧背景必须是同样均匀纯品红#FF00FF，无地面、阴影、环境、文字、UI、水印、拖尾、残影、粒子、能量或音轨。"""
    actions = {
        "attack": """只做一次有清楚前摇的左蹼爪横撕，不做连击。0–0.5秒保持参考低蹲；0.5–1.3秒同一只解剖左前臂缓慢收向同侧胸旁，肩向后蓄力，双后脚与另一只手维持承重；1.3–1.65秒左爪向身体前方横向撕出一次，躯干以髋关节小幅前倾，爪掌与肘腕连续且蹼指完整；1.65–2.0秒保持清楚末端；2.0–2.8秒收手回原参考姿态；2.8–4秒完全保持参考低蹲。不能扑向镜头、起跳、转身、抬起两只前肢、咬击、二次攻击或伸长手臂，不画目标或命中特效。""",
        "walk": """原地低伏爬行循环：0–0.4秒保持参考，然后身体不升高，以一只手和对侧后脚交替前探、着地、后推，双侧交替承担重量。手掌完整接地，肘膝带动身体小幅前后重心转移；四肢节奏紧凑均匀，不直立走路、不双脚兔跳、不奔跑腾空、不挥爪攻击。至少三个完整步态循环，末尾继续爬行，供剪取中间一个闭环。根部原地，不能整只向画面外爬走。""",
        "hit": """只做一次轻受击：0–0.6秒保持低蹲；0.6–0.95秒肩胸短促向后收，头随胸略后撤，两后脚不挪位，双手保持原本的低姿承重；0.95–1.5秒恢复同一参考低蹲；1.5–4秒保持。不能跳起、翻滚、倒地死亡、转身、攻击或全身橡皮压缩，不画血、刀光、攻击者或闪白。""",
        "death": """只做一次沉重倒伏并保持尸体：0–0.5秒参考低蹲；0.5–1.5秒两臂失去承重，双肘自然弯曲，胸部与下颌降低，两后腿向两侧松开；1.5–2.1秒身体侧伏到虚拟地面，头、胸腹与四肢仍相连，不弹起；2.1–4秒完整保持同一具不动尸体，不回到起始姿态。无跳跃、翻滚、消失、溶解、爆炸、血浆或额外生物，不让模型为了闭环重新站起。""",
    }
    for action, text in actions.items():
        (OUT / "prompts" / f"webbed_juvenile_{action}_se.txt").write_text(common + "\n\n" + text + "\n", encoding="utf-8")

    bishop_prompt = (REVIEW / "bishop/bishop-video-prompts/prompts/p1/bishop_p1_sweep_se.txt").read_text(encoding="utf-8-sig")
    bishop_prompt = bishop_prompt.replace("时长5秒", "时长4秒").replace("建议1024×1024", "建议768×768")
    bishop_prompt = bishop_prompt.replace("0.0–0.6秒", "0.0–0.4秒").replace("0.6–1.8秒", "0.4–1.4秒").replace("1.8–2.3秒", "1.4–1.8秒").replace("2.3–2.9秒", "1.8–2.2秒").replace("2.9–4.3秒", "2.2–3.3秒").replace("4.3–5.0秒", "3.3–4.0秒")
    (OUT / "prompts/bishop_p1_sweep_se.txt").write_text(bishop_prompt + "\n平台实际设置为1:1、768P、4秒；文中1024画布坐标按相同比例映射，根锚百分比不变。\n", encoding="utf-8")
    save_json(OUT / "preparation.json", {
        "date": "2026-11-09", "status": "reference_prepared_not_animation_approved",
        "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "source_size": list(original.size), "source_rect": rect,
        "source_direction": "bottom_row_fourth_cell_SE_manually_verified",
        "alpha_threshold": 192, "remove_components_under_source_pixels": 12,
        "clean_bbox_in_cell": bbox, "fixed_source_scale": scale,
        "frog_canvas": [256, 256], "frog_root_top_left": [128, 208],
        "frog_ppu": 48, "frog_visible_size": list(cut.size),
        "bishop_canvas": [512, 512], "bishop_root_top_left": [256, 364],
        "approval": "single_direction_pilots_authorized; final_art_not_approved",
    })
    print(OUT)
    print("frog visible size", cut.size, "source bbox", bbox)


if __name__ == "__main__":
    main()
