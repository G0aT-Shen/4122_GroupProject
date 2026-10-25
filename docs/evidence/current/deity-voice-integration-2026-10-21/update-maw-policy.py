"""Record the user's final nonverbal-only Maw direction after integration."""
from pathlib import Path
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
quote = "噬渊以后就别说话了，后续就按卡戎的模式laiba"


def load(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def save(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


path = ROOT / "tools/approved_harbor_voices.json"
manifest = load(path)
maw = manifest["voices"]["whisper_maw"]
maw["latest_direction_quote"] = quote
maw["approval_scope"] = "Approved nonverbal monster groan identity. All future Maw dialogue uses nonverbal vocalizations with Chinese subtitles, following the user's Charon-style direction."
maw["future_dialogue_mode"] = "nonverbal_vocalizations_with_chinese_subtitles"
maw["spoken_language"] = None
maw["vocalization"] = "Nonverbal monster groans for current and future dialogue; transcript is the Chinese subtitle only"
save(path, manifest)

path = HERE / "selection-and-integration.json"
record = load(path)
record.pop("future_maw_chinese_speech_identity_verified", None)
record["latest_maw_direction_quote"] = quote
record["maw_future_dialogue_policy"] = {
    "mode": "nonverbal_vocalizations_with_chinese_subtitles",
    "reference": "Hades 1 Charon communication style",
    "spoken_lines": False,
    "performance": "Use groan duration, pauses, intensity and restrained creature vocalization to express intent; Chinese subtitles carry the dialogue meaning",
    "supersedes": "Previous request to make Maw speak in later story scenes",
}
save(path, record)

path = ROOT / "docs/development/雾港低语_AI神明语音提示词.md"
text = path.read_text(encoding="utf-8-sig")
text = text.replace("## 噬渊：怪物低吟与后续说话", "## 噬渊：始终以非语言低吟交流")
text = text.replace("本轮以低吟配中文字幕表达含义。用户同时要求“保留声线参数，后续剧情它要说话”，所以保存原音和完整生成信息。音效素材 ID **cDwKXVmZPr5qJjfEj21L** 不是 TTS voice ID；同身份中文说话尚待代表性小样验证。", "用户最新明确：“噬渊以后就别说话了，后续就按卡戎的模式laiba”。此决定覆盖此前“后续剧情它要说话”的要求。噬渊今后所有剧情均以非语言怪物低吟交流，由中文字幕承载台词含义；用低吟长度、停顿和强弱变化表达意图，保留认可 #1 的干燥粗粝质感，不朗读中文或其他语言。原音和生成参数继续保留为非语言声线基准。音效素材 ID **cDwKXVmZPr5qJjfEj21L** 不是 TTS voice ID，不再推进中文说话验证。")
text = text.replace("- 新台词先做代表性小样，核对身份与表演后再扩展；seed 和提示词本身不保证跨句一致。", "- 新内容先做代表性小样，核对身份与表演后再扩展；燧日、缄夜制作口述台词，噬渊始终制作非语言低吟并配中文字幕。seed 和提示词本身不保证跨片段一致。")
path.write_text(text, encoding="utf-8")

path = HERE / "README.md"
text = path.read_text(encoding="utf-8-sig")
text = text.replace("该 ID 是音效素材 ID，后续同身份中文说话仍需小样验证。", "该 ID 是音效素材 ID。用户最新决定噬渊今后也始终以卡戎式非语言低吟交流，中文字幕表达含义，覆盖此前后续说话计划。")
text = text.replace("用户桌面下载的噬渊原音已保存，旧试音已移出当前制作目录。", "用户桌面下载的噬渊原音已保存，旧试音已移出当前制作目录。用户随后明确“噬渊以后就别说话了，后续就按卡戎的模式laiba”：今后所有噬渊剧情同样使用非语言低吟与中文字幕，不再推进说话版本。")
path.write_text(text, encoding="utf-8")

path = ROOT / "docs/current-baseline.md"
text = path.read_text(encoding="utf-8-sig").replace("噬渊后续同身份中文说话仍待小样验证。", "用户最新明确噬渊今后始终按卡戎模式用非语言低吟交流，由中文字幕表达含义，覆盖此前后续说话计划。")
path.write_text(text, encoding="utf-8")

path = ROOT / "docs/handoffs/DEVELOPMENT.md"
text = path.read_text(encoding="utf-8-sig").replace("噬渊后续中文说话身份尚未验证。", "用户最新决定噬渊今后始终按卡戎模式用非语言低吟交流、由中文字幕表达含义，取消后续说话计划。")
path.write_text(text, encoding="utf-8")
print("Maw future dialogue policy: nonverbal only, with Chinese subtitles.")
