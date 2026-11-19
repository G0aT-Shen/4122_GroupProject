"""Record the user's identity rejection without altering runtime assets. Shen Hanyang."""
from pathlib import Path
import json

HERE = Path(__file__).resolve().parent
ART = HERE.parent
PROJECT = HERE.parents[5]
EVIDENCE = PROJECT / "docs/evidence/current/movement-identity-correction-2026-11-09"
EVIDENCE.mkdir(parents=True, exist_ok=True)

feedback = {
    "date": "2026-11-09", "author": "Shen Hanyang",
    "userFeedback": "你发没发现你做的移动人物动作对了，人物素材却变了",
    "screenshot": "docs/evidence/current/movement-identity-correction-2026-11-09/user-rejected-sw.png",
    "status": "identity_rejected_correction_in_progress",
    "explicitlyRejected": ["run_sw", "dash_sw"],
    "requiresIdentityRecheck": ["run_ne", "run_se", "dash_se", "dash_nw"],
    "preserve": ["approved dash_ne", "legacy cardinal movement including run_f", "completed cinematic edits"],
    "findings": [
        "SW/SE reference identity was taken from ActionPack04/interact_* rather than the actual legacy CA01VideoTrial protagonist",
        "Revision registration targets 100px standing height; legacy front movement is 116-117px",
        "Equal-height comparison still shows changed scarf, coat/lapels and weapon; scaling alone is insufficient",
        "Previous technical and independent checks did not establish protagonist identity; withdraw that art conclusion"
    ],
    "sourceOfTruth": "Assets/_Project/Resources/CA01VideoTrial; see identity_correction_2026_11_09/identity-source.json",
    "runtimeMappingChangedByThisFeedbackRecord": False,
    "runtimeNote": "Rejected SW remains installed as a technical candidate pending correction; no silent rollback or claim of visual acceptance",
    "newVideoGenerationCount": 0,
    "sampleGate": "Compare one SW standing direction to actual original at native and equal height before generating action videos"
}
(HERE / "feedback.json").write_text(json.dumps(feedback, ensure_ascii=False, indent=2)+"\n",encoding="utf-8")

def save_json(path, value):
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2)+"\n",encoding="utf-8")

path = ART / "revision_2026_11_09/revision-manifest.json"
revision = json.loads(path.read_text(encoding="utf-8"))
revision["status"] = "runtime_technical_validation_complete_identity_rejected_correction_in_progress"
revision["latestUserFeedback"] = feedback
for action in revision["actions"]:
    action.setdefault("statusBeforeIdentityFeedback", action["status"])
    action["status"] = ("user_rejected_identity_pending_correction" if action["direction"] == "sw"
                        else "technical_candidate_identity_recheck_required")
    action["userArtApproval"] = False
for attempt in revision["attempts"]:
    if attempt["status"] == "integrated_runtime_validated_user_review_pending":
        attempt["statusBeforeIdentityFeedback"] = attempt["status"]
        attempt["status"] = ("user_rejected_identity_pending_correction" if attempt["action"].endswith("-sw")
                             else "technical_candidate_identity_recheck_required")
revision["identityCorrection"] = "identity_correction_2026_11_09/feedback.json"
save_json(path, revision)

path = ART / "manifest.json"
manifest = json.loads(path.read_text(encoding="utf-8"))
manifest["status"] = "runtime_technical_validation_complete_identity_rejected_correction_in_progress"
manifest["latestIdentityFeedback"] = feedback
manifest["revision"]["status"] = revision["status"]
manifest["revision"]["identityCorrection"] = "identity_correction_2026_11_09/feedback.json"
for ref in manifest["references"]:
    if ref["file"].startswith("references/hero-"):
        ref["identityAuthority"] = False
        ref["latestIdentityFeedback"] = "Derived ActionPack04 candidate, not the actual legacy protagonist. Do not use as correction identity authority."
for task in manifest["tasks"]:
    if task["id"] in ("H-run-sw", "H-dash-sw"):
        task["latestUserFeedback"] = feedback["userFeedback"]
        task["currentRevisionArtStatus"] = "user_rejected_identity_pending_correction"
save_json(path, manifest)

def prefix_after_title(relative, notice):
    path = PROJECT / relative
    text = path.read_text(encoding="utf-8")
    if notice not in text:
        title, rest = text.split("\n", 1)
        path.write_text(title+"\n\n"+notice+"\n"+rest,encoding="utf-8")

notice = "> **2026-11-09最新反馈：用户否决本轮移动人物一致性。** 附图中的左下跑步／冲刺动作方向虽对，人物已偏离真正旧主角；前文及独立复核的“无明显换人／人物一致性通过”结论撤销。六条新动作进入身份复核／修正，不能标作已完成美术。过场剪辑和18/18技术验证保留其原有范围。[偏差证据与修正记录](../evidence/current/movement-identity-correction-2026-11-09/README.md)。"
prefix_after_title("docs/development/movement-ferry-revision-2026-11-09.md",notice)
path = PROJECT / "docs/development/movement-ferry-revision-2026-11-09.md"
text = path.read_text(encoding="utf-8").replace("用户点名的六条动作已重新制作并接入；下跑步恢复旧版。", "六条动作已制作并技术接入，但最新用户反馈否决人物一致性，当前返工未完成；下跑步已恢复旧版。")
text = text.replace("上一批SW人物差异已被用户否决，本次按原主角身份重做，不再沿用旧结论。", "本轮SW再次被否决；追溯发现实际身份参考误用了ActionPack04衍生帧，不能声称已按真正旧主角重做。")
text = text.replace("人物一致性、方向、去背、脚点和过场边界已检查；最终美术观感、跑步力度与循环自然程度仍由用户体验判断。", "方向、去背、脚点和过场边界有技术检查记录；人物一致性检查失准，用户已明确否决，必须修正后重新审阅。")
path.write_text(text,encoding="utf-8")

prefix_after_title("docs/evidence/current/movement-ferry-revision-2026-11-09/README.md", "> **最新状态：移动人物一致性被用户否决，返工未完成。** 本目录仍是上一轮实际输出的技术证据；不能再把它当人物身份通过依据。见[身份修正记录](../movement-identity-correction-2026-11-09/README.md)。")
prefix_after_title("docs/evidence/current/movement-ferry-revision-2026-11-09/independent-review.md", "> **结论更新：用户最新附图否决本轮SW人物一致性。** 以下“未发现明显换人”“确认身份”和“可以结束本轮”是当时复核结论，已被新反馈推翻，不再作为美术通过依据。过场边界、代码和测试证据仍按各自范围保留。身份参考追溯及等高对比见[修正记录](../movement-identity-correction-2026-11-09/README.md)。")
prefix_after_title("docs/evidence/current/movement-ferry-revision-2026-11-09/eight-directions/README.md", "> **最新状态：本轮新移动人物一致性未通过。** 用户明确否决左下跑步／冲刺；这些预览保留供定位偏差，六条新动作需身份复核与修正。认可的NE冲刺及旧正向继续保留。见[修正记录](../../movement-identity-correction-2026-11-09/README.md)。")
prefix_after_title("docs/handoffs/movement-animation-handoff-2026-11-09.md", "> **更新：人物一致性返工中。** 用户最新指出新移动动作方向正确但已换人；本轮SW人物被否决，六条新动作需以真正CA01VideoTrial身份重新核对。此前“返工完成”只保留为技术接入历史。见[最新偏差证据](../evidence/current/movement-identity-correction-2026-11-09/README.md)。不得直接重跑旧finalize脚本覆盖该反馈。")

path = ART / "README.md"
text = path.read_text(encoding="utf-8")
text = text.replace("2026-11-09最新反馈返工已完成接入。", "2026-11-09最新反馈：移动人物一致性被用户否决，当前身份返工未完成。左下跑步／冲刺明确不合格，其余本轮新动作重新核对。技术接入与过场剪辑保留原记录。")
text = text.replace("保持原主角帽、围巾、窄肩、长衣、机械臂连接与钩杖；", "**人物身份只以真正旧CA01VideoTrial原帧为依据；ActionPack04/interact_*及其hero-*衍生图不是身份母版。** 先同原生尺度及等高对比帽形、头身比、蓝灰翻领、紧凑围巾、红褐内衣摆、机械左臂与原钩杖；单纯放大、调色不能算修好。旧主角站姿高约116px，禁止盲目统一100px。保持原主角帽、围巾、窄肩、长衣、机械臂连接与钩杖；")
text = text.replace("新SW仍须用户体验判断，不能恢复旧“仅轻微差异”结论。", "本轮SW已被用户否决，撤销主审及独立复核的身份通过结论。先完成一个真正旧主角的SW定帧校准，再扩展动作，不从失真的衍生图递归重绘。")
path.write_text(text,encoding="utf-8")

path = PROJECT / "docs/current-baseline.md"
text = path.read_text(encoding="utf-8")
text = text.replace("本批八向移动与渡船过场已接入；", "本批移动技术已接入但人物一致性被用户否决，身份返工未完成；渡船剪辑已接入；")
text = text.replace("2026-11-09最新返工已完成：", "2026-11-09六动作已技术接入，但**用户最新附图否决移动人物一致性**，当前身份返工未完成。真正旧人物来自CA01VideoTrial，SW/SE误用ActionPack04身份参考，等高后仍可见衣服／围巾／武器偏差；六条新动作需重新核对，SW跑步／冲刺明确不合格。认可NE冲刺及旧正向保留，过场剪辑的技术结果继续有效。原接入范围：")
path.write_text(text,encoding="utf-8")
print(json.dumps({"feedbackRecorded":True,"runtimeAssetsChanged":False,"manifestStatus":revision["status"]}))
