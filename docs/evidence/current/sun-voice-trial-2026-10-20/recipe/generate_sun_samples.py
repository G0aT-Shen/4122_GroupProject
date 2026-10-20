"""Two original Sun deity auditions; selecting a voice requires user listening."""
from pathlib import Path
import importlib.util


def main():
    spec = importlib.util.spec_from_file_location("sun_generator_common", Path(__file__).with_name("generate_samples_common.py"))
    base = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(base)
    base.TEXT = "余火未熄，向光而行。"
    base.TAKES = {
        "a": {
            "label": "圣光神谕·温厚庄严",
            "seed": 412230,
            "instruct": (
                "中文光明神的声音，成熟男性，宏大、正义、光明，宽厚饱满的金色男中音。"
                "声线明亮温暖，胸腔共鸣开阔深厚，高位共鸣澄澈，实声稳定有力量，字音清楚。"
                "仿佛太阳之神从高处向眼前的人降下神谕，庄严、仁厚、无畏，对正义有不可动摇的确信。"
                "宏大的存在感来自开阔的发声与从容的权威，不靠喊叫。"
                "用自然普通话完整说出这句台词：前半句温暖坚定，余火有温度，未熄落得稳；"
                "停顿后向光而行更明亮有力，像给予勇气和指引的神圣允诺，结尾庄重落稳。"
                "自然的重音与呼吸，单一演员完整干声，无背景声音。"
                "不要主持人播报、广告宣传、新闻朗读、夸张口号或机械节拍。不要沙哑兽吼、邪恶阴森感、配乐、合唱或额外台词。"
            ),
        },
        "b": {
            "label": "烈日裁决·恢宏威严",
            "seed": 412231,
            "instruct": (
                "A majestic god of sunlight and righteous judgement speaking natural Mandarin Chinese. "
                "A mature masculine voice, immense, noble, radiant and resolute. "
                "A full, clear heroic bass-baritone with broad chest resonance and bright ringing upper resonance. "
                "Open, powerful supported phonation, luminous and clean, with calm divine authority. "
                "The speaker stands above mortal fear, certain that light and justice will prevail, "
                "addressing one person with a solemn divine proclamation. "
                "Deliver the first clause with great weight and unwavering confidence, "
                "pause naturally, then open into a brighter, stronger second clause, "
                "an irrevocable command to walk toward the light. "
                "Convey grand scale through resonance and deliberate phrasing, without yelling. "
                "Clear Mandarin syllables and organic emphasis, one complete dry character performance. "
                "No announcer or commercial narration, no slogan chanting, no synthetic monotone, "
                "no bestial growl, no sinister whisper, no background music, no choir, no effects, no additional words."
            ),
        },
    }
    base.main()


if __name__ == "__main__":
    main()
