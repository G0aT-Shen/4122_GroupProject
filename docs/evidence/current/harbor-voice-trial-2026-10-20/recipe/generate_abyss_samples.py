"""New Maw auditions following the user's 2026-10-20 abyss/beast direction.

Uses an archived copy of the already verified local Qwen generator. This only
creates candidates; it does not approve a voice or write into game Assets.
"""
from pathlib import Path
import importlib.util


def main():
    generator = Path(__file__).with_name("generate_samples_base.py")
    spec = importlib.util.spec_from_file_location("maw_audition_base", generator)
    base = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(base)
    base.TAKES = {
        "c": {
            "label": "深渊嘶哑·受控兽性",
            "seed": 412220,
            "instruct": (
                "黑暗奇幻游戏中的深渊神明，极低、宽厚、非人的雄性声线。"
                "声音有明显持续的干裂嘶哑和粗砂颗粒，喉腔深处有大型猛兽低吟般的震动，"
                "仿佛无底深渊通过巨大的喉咙说话。低音沉重，气息粗粝，兽性直接来自发声本身。"
                "这位古老而饥饿的神仍有清楚意志，正俯身对眼前的人低声开出交易。"
                "用清楚自然的普通话，慢而克制地说出前半句，停顿后用更沉的喉音说出后半句。"
                "献出带轻微威胁，力量收得低沉笃定；每个字保留清晰辅音和完整元音。"
                "单一演员完整干声，近讲，安静背景。无配乐和环境音。"
                "不要主持人或老人讲故事的感觉，不要机械节拍、乱吼、尖叫或额外台词。"
            ),
        },
        "d": {
            "label": "兽喉深渊·强兽性",
            "seed": 412221,
            "instruct": (
                "A sentient abyssal beast god speaking clear Mandarin Chinese. "
                "An immense, inhuman masculine bass with pronounced harsh rasp, "
                "coarse cracked vocal texture and a powerful resonant bestial throat growl "
                "woven continuously through the spoken words. "
                "A huge hungry predator with intelligence and ancient authority, "
                "speaking from the depths of a bottomless cavern. "
                "Heavy chest and throat vibration, dark guttural resonance, "
                "rough breath and restrained menace, more creature than an elderly human man. "
                "Speak rather than shout. Deliberately offer the first clause as the price, "
                "pause, then speak the reward with a stronger growling undertone. "
                "Keep every Mandarin syllable and consonant intelligible, with organic phrasing. "
                "One centered dry voice, no music, no added animal sound effects, "
                "no electronic distortion, no extra words, no announcer delivery."
            ),
        },
    }
    base.main()


if __name__ == "__main__":
    main()
