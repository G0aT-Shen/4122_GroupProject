"""Prepare three source facings and a local, static-sprite facing-rule preview."""
from pathlib import Path
import base64
import hashlib
import json

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps

from prepare_enemy_boss_pilots import remove_small_components


PROJECT = Path(__file__).resolve().parents[1]
SOURCE = PROJECT / "gdd/design/art/source/enemy_boss_pilots_2026_11_09"
OUT = SOURCE / "three_direction_pilot"
RECTS = {
    "s": (0, 0, 396, 496),
    "n": (0, 496, 396, 992),
    "e": (793, 496, 1190, 992),
}
LABELS = {"n": "上 · 原制", "s": "下 · 原制", "e": "右 · 原制", "w": "左 · 右向镜像"}


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def make_seed(original, rect):
    rgba = np.array(original.crop(rect))
    mask = remove_small_components(rgba[:, :, 3] >= 192)
    rgba[:, :, 3] = np.where(mask, 255, 0)
    rgba[~mask, :3] = 0
    cleaned = Image.fromarray(rgba)
    bbox = cleaned.getbbox()
    cut = cleaned.crop(bbox)
    # Shared source scale; do not equalize the different silhouettes by resizing.
    cut = cut.resize((round(cut.width * .25), round(cut.height * .25)), Image.Resampling.NEAREST)
    seed = Image.new("RGBA", (256, 256))
    offset = (128 - cut.width // 2, 208 - cut.height)
    seed.alpha_composite(cut, offset)
    return seed, {"source_rect": list(rect), "clean_bbox_in_cell": list(bbox),
                  "visible_size": list(cut.size), "paste_offset": list(offset)}


def prompt(direction):
    facing, stroke, support = {
        "e": ("正右侧视图E，面朝屏幕右边",
              "近镜侧同一只前爪先收向肩旁，再快速向屏幕右侧伸出并向下撕落，随后落掌回到低蹲",
              "远镜侧前掌保持承重，不能同时抬起两只手"),
        "s": ("正面S，面朝屏幕下方",
              "画面右边同一只前爪先收向同侧肩旁，再快速朝屏幕下方伸出并撕落，随后落掌回到低蹲",
              "画面左边前掌保持承重，不能同时抬起两只手"),
        "n": ("背面N，面朝屏幕上方，始终看到后脑和背部",
              "画面右边同一只前爪先收回同侧，再快速朝屏幕上方伸出并撕落，爪尖要越过起始轮廓，随后落掌回到低蹲",
              "画面左边前掌保持承重，不能同时抬起两只手，也不能转头露正脸"),
    }[direction]
    return f"""使用上传图片中的同一只蹼裔幼体，制作一次明确的单爪攻击，固定{facing}，全程不转向。

最重要的动作：{stroke}。{support}。先明显收爪，再迅速出爪，最后落掌；三个姿态必须有明显轮廓区别。不能只是把双臂举起来停住，不能只有呼吸或身体上下摆动。

4秒视频：开头短暂停留；约第1秒完成收爪；接下来用约0.3秒快速撕出；短暂显出攻击末端后收回；最后约1秒保持原姿态。只攻击一次，不连击、不跳、不咬、不扑向镜头。

保持输入图的灰绿皮肤、橙黄眼、红褐鳃裂、背部斑点、浅色腹部和深色破短裙。始终两臂两腿，肩肘腕自然连接，蹼掌与蹼指完整。保持原头身比、四肢长度、硬边与配色，不增添尾巴、触手、武器或其他生物，不改变造型。

固定斜俯视正交相机。1:1、768P；角色原地，脚底根锚在画面(50%,81.25%)，严格保持输入图比例和构图；全身与伸出的爪始终在画内。背景始终均匀纯品红#FF00FF。无地面、阴影、场景、目标、文字、UI、残影、粒子、刀光或音轨。
"""


def make_contact_sheet(seeds):
    font = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 21)
    small = ImageFont.truetype("C:/Windows/Fonts/msyh.ttc", 15)
    sheet = Image.new("RGB", (1040, 500), "#101d24")
    draw = ImageDraw.Draw(sheet)
    draw.text((20, 15), "蹼裔幼体：三份原制方向 + 左向镜像候选", font=font, fill="#e8ede6")
    draw.text((20, 48), "仅原图裁切与透明清理；固定0.25倍。不是攻击动画，也尚未通过实机验收。", font=small, fill="#a8bec5")
    for index, direction in enumerate(("n", "s", "e", "w")):
        x = 20 + index * 255
        draw.rounded_rectangle((x, 86, x + 240, 478), radius=12, fill="#182b32")
        draw.text((x + 10, 98), LABELS[direction], font=small, fill="#e8ede6")
        seed = seeds[direction]
        # Preview at 2x then 1x, without cropping or fitting each pose separately.
        for scale, root_y in ((2, 333), (1, 458)):
            enlarged = seed.resize((256 * scale, 256 * scale), Image.Resampling.NEAREST)
            sheet.paste(enlarged, (x + 120 - 128 * scale, root_y - 208 * scale), enlarged)
            draw.line((x + 20, root_y + 1, x + 220, root_y + 1), fill="#45606b")
        draw.text((x + 10, 350), "上：2倍 / 下：1倍", font=small, fill="#a8bec5")
    sheet.save(OUT / "three-direction-review.png")


def main():
    for folder in ("references", "prompts"):
        (OUT / folder).mkdir(parents=True, exist_ok=True)
    original_path = SOURCE / "originals/webbed_juvenile_eight_views.png"
    original = Image.open(original_path).convert("RGBA")
    seeds, details = {}, {}
    for direction, rect in RECTS.items():
        seed, details[direction] = make_seed(original, rect)
        seeds[direction] = seed
        seed.save(OUT / f"references/webbed_juvenile_idle_{direction}.png")
        bg = Image.new("RGBA", seed.size, (255, 0, 255, 255))
        bg.alpha_composite(seed)
        bg.convert("RGB").resize((1024, 1024), Image.Resampling.NEAREST).save(
            OUT / f"references/webbed_juvenile_{direction}_magenta.png")
        (OUT / f"prompts/webbed_juvenile_attack_{direction}.txt").write_text(prompt(direction), encoding="utf-8")
    seeds["w"] = ImageOps.mirror(seeds["e"])
    seeds["w"].save(OUT / "references/webbed_juvenile_idle_w_mirrored.png")
    make_contact_sheet(seeds)
    images = {}
    for direction in RECTS:
        data = (OUT / f"references/webbed_juvenile_idle_{direction}.png").read_bytes()
        images[direction] = "data:image/png;base64," + base64.b64encode(data).decode("ascii")
    template = (PROJECT / "tools/templates/enemy_direction_preview.html").read_text(encoding="utf-8")
    (OUT / "facing-preview.html").write_text(template.replace("__SPRITES_JSON__", json.dumps(images)), encoding="utf-8")
    manifest = {
        "date": "2026-11-13", "status": "three_direction_rule_and_seed_candidates_only",
        "user_request": "continue_in_separate_browser_window_and_explore_up_down_right_to_reduce_work",
        "source_sha256": hashlib.sha256(original_path.read_bytes()).hexdigest(),
        "source_size": list(original.size), "canvas": [256, 256], "root_top_left": [128, 208],
        "pixels_per_unit_target": 48, "fixed_source_scale": .25, "alpha_threshold": 192,
        "minimum_component_source_pixels": 12, "source_facings": details,
        "derived_facings": {"w": {"source": "e", "transform": "horizontal_mirror"}},
        "rule_candidate": {
            "follow_target_before_attack": True, "quantization": "4_cardinal_largest_axis",
            "diagonal_tie": "horizontal", "hysteresis_degrees": 8,
            "lock_from": "start_of_windup", "unlock_after": "recovery",
            "retarget_during_attack": False, "damage_direction": "must_agree_with_visible_attack",
            "prototype_timing_ms": {"windup": 450, "active": 120, "recovery": 330},
            "timing_note": "UI rule demonstration only; not observed animation events or tuned game timings",
        },
        "generation": {"new_videos_submitted": 0, "next_pilot": "e_single_foreclaw_attack"},
        "limitations": ["No browser-control tools exposed this turn",
                        "Shell request to open separate Edge window rejected: blocked by policy",
                        "Static original artwork only; HTML is a facing-rule demonstration",
                        "No new animation or Unity integration; no actual gameplay validation",
                        "Mirror suitability and diagonal appearance require visual acceptance",
                        "Boss direction count and asymmetric equipment require separate review"],
    }
    write_json(OUT / "manifest.json", manifest)
    # Checks concern output integrity only, not artistic acceptance or actual browser rendering.
    checks = {}
    for direction, seed in seeds.items():
        alpha = np.array(seed)[:, :, 3]
        bbox = seed.getbbox()
        checks[direction] = {"canvas": list(seed.size), "mode": seed.mode,
                             "binary_alpha": bool(np.isin(alpha, (0, 255)).all()),
                             "bbox": list(bbox), "ground_bottom_exclusive": bbox[3]}
        assert seed.size == (256, 256) and bbox[3] == 208
        assert checks[direction]["binary_alpha"]
    assert np.array_equal(np.array(seeds["w"]), np.array(seeds["e"])[:, ::-1])
    write_json(OUT / "verification.json", {"checks": checks, "mirror_pixels_match": True,
                                         "art_approved": False, "unity_tested": False})
    print(json.dumps({"output": str(OUT), "directions": details, "integrity": "passed"}, ensure_ascii=False))


if __name__ == "__main__":
    main()
