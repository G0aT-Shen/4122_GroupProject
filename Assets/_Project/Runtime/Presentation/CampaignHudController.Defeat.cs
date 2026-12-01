using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Whisper.Core;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    public sealed partial class CampaignHudController
    {
        private RenderTexture _defeatImage;

        private RectTransform _defeatRecord;
        private Button _defeatReturn;

        private void BuildDefeatRecord()
        {
            var narrative = _campaign.Narrative;
            bool settled = narrative != null && narrative.HasDefeatReceipt;
            bool first = settled && narrative.Progress.State.DeathCount == 1;
            var plate = CanvasUi.Image("DefeatRecord", _shade, Color.white);
            HarborBrass.Frame(plate);
            _defeatRecord = plate.rectTransform;
            Place(_defeatRecord, new Vector2(.075f,.06f), new Vector2(.925f,.94f), Vector2.zero, Vector2.zero);
            var compass = HarborBrass.Compass(_defeatRecord);
            Place(compass.rectTransform, new Vector2(.04f,.84f), new Vector2(.095f,.95f), Vector2.zero, Vector2.zero);
            DefeatLabel(_defeatRecord, "Title", first ? "回潮台  /  首次归岸" : "回潮台  /  归来记录",
                .105f,.84f,.94f,.95f,36,HarborBrass.Gold);
            var rule = CanvasUi.Image("Rule", _defeatRecord, new Color32(113,104,85,255));
            Place(rule.rectTransform, new Vector2(.045f,.826f), new Vector2(.955f,.826f), Vector2.zero, Vector2.up*2);
            var left = CanvasUi.Rect("Encounter", _defeatRecord, new Vector2(.045f,.11f), new Vector2(.49f,.80f), Vector2.zero, Vector2.zero);
            var right = CanvasUi.Rect("Account", _defeatRecord, new Vector2(.535f,.16f), new Vector2(.955f,.80f), Vector2.zero, Vector2.zero);
            DefeatLabel(left, "Headline", "缄默者倒下了", 0,.76f,1,1,58,HarborBrass.Ivory);
            DefeatLabel(left, "Location", _campaign.RoomTitle, 0,.64f,1,.77f,29,HarborBrass.Quiet);
            var picture = CanvasUi.Rect("EncounterFrame", left, Vector2.zero, new Vector2(1,.60f), Vector2.zero, Vector2.zero);
            var imageRect = CanvasUi.Rect("LastEncounter", picture, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var image = imageRect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            CaptureDefeatImage();
            image.texture = _defeatImage;
            image.enabled = _defeatImage != null;
            if (image.enabled)
            {
                var fit = imageRect.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fit.aspectRatio = (float)_defeatImage.width / _defeatImage.height;
            }

            var (name, advice) = DefeatAdvice(_campaign.PlayerHealth.LastFatalAttack);
            DefeatLabel(right, "CauseHeading", "致命一击", 0,.89f,1,1,26,HarborBrass.Gold);
            DefeatLabel(right, "Cause", name, 0,.70f,1,.90f,38,HarborBrass.Ivory);
            if (advice != null)
            {
                DefeatLabel(right, "AdviceHeading", "下次遇见它", 0,.57f,1,.69f,26,HarborBrass.Gold);
                DefeatLabel(right, "Advice", advice, 0,.345f,1,.575f,29,HarborBrass.Ivory);
            }
            if (settled)
            {
                var state = narrative.Progress.State;
                var divider = CanvasUi.Image("ReceiptRule", right, new Color32(113,104,85,255));
                Place(divider.rectTransform, new Vector2(0,.333f), new Vector2(1,.333f), Vector2.zero, Vector2.up*2);
                DefeatLabel(right, "LootHeading", "本次带回", 0,.22f,1,.32f,25,HarborBrass.Gold);
                var loot = GameLocalization.IsEnglish ? $"Oracle pages  +{state.LastRunSettledPages}     Deep residue  +{state.LastRunDeepResidue}" :
                    $"神谕残页  +{state.LastRunSettledPages}     深潜残渣  +{state.LastRunDeepResidue}";
                DefeatLabel(right, "Loot", loot, 0,.095f,1,.22f,28,HarborBrass.Ivory);
                if (narrative.NewDefeatArchive != null)
                    DefeatLabel(right, "Journal", narrative.NewDefeatArchive == NarrativeCatalog.Fragment01 ?
                        "手记新收录 · 低语残章 01" : "手记新收录 · 低语残章 02", 0,-.06f,1,.085f,25,HarborBrass.Quiet);
            }
            _defeatReturn = CanvasUi.Button("Choice", _defeatRecord, "", () => { if (Command()) _campaign.RestartRun(); });
            HarborBrass.ButtonFace(_defeatReturn, true);
            Place((RectTransform)_defeatReturn.transform, new Vector2(.697f,.035f), new Vector2(.955f,.11f), Vector2.zero, Vector2.zero);
            RefreshDefeatShortcut();
        }

        private void RefreshDefeatShortcut()
        {
            if (_defeatReturn == null) return;
            var key = _usingGamepad ? "A" : BindingHint("Restart", false);
            ButtonText(_defeatReturn, key + (_campaign.Narrative != null ? "  /  返回家中" : "  /  重新开始"));
        }

        private static void DefeatLabel(RectTransform parent, string id, string value,
            float left, float bottom, float right, float top, int size, Color color)
        {
            var label = CanvasUi.Text(id, parent, value, size, color);
            Place(label.rectTransform, new Vector2(left,bottom), new Vector2(right,top), Vector2.zero, Vector2.zero);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            HarborBrass.Size(label, size, size*.65f);
        }

        private void CaptureDefeatImage()
        {
            var camera = Camera.main;
            if (_defeatImage != null || camera == null) return;
            int width = 640, height = Mathf.Clamp(Mathf.RoundToInt(width / camera.aspect), 200, 640);
            _defeatImage = new RenderTexture(width, height, 24) { filterMode = FilterMode.Point, name = "Last encounter" };
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            try { camera.targetTexture = _defeatImage; camera.Render(); }
            finally { camera.targetTexture = previous; RenderTexture.active = active; }
        }

        private void ReleaseDefeatImage()
        {
            if (_defeatImage == null) return;
            _defeatImage.Release();
            Destroy(_defeatImage);
            _defeatImage = null;
        }

        private static (string, string) DefeatAdvice(FatalAttack attack) => attack switch
        {
            FatalAttack.JuvenileClaw => ("蹼裔幼体 · 单爪抓击", "它提肩收爪时，向挥爪一侧的外缘移动。"),
            FatalAttack.DrownedStrike => ("溺名者 · 重击", "它沉肩蓄力时绕向身侧。受击也不会打断这次重击。"),
            FatalAttack.DreamBite => ("拉莱耶梦蛆 · 撕咬", "它压低身体时拉开一步，等它扑空再靠近。"),
            FatalAttack.EchoWave => ("雾礁应声者 · 声波", "它张口时向侧面移动。声波沿出手方向直行，石柱能挡住它。"),
            FatalAttack.EchoOrb => ("雾礁应声者 · 术弹", "嘴边聚成光珠时横移，或绕到石柱后。"),
            FatalAttack.GoldFirst => ("金冠执事 · 一阶段斩击", "它起手后仍朝原方向出刀。绕至身侧再还击。"),
            FatalAttack.GoldSecond => ("金冠执事 · 二阶段斩击", "贴近时留一次冲刺，等它锁向后从侧面脱身。"),
            FatalAttack.BishopSweep => ("潮蚀主教 · 横扫", "向后退出挥击范围，等武器收回再靠近。"),
            FatalAttack.BishopThrust => ("潮蚀主教 · 直刺", "枪尖锁定方向后横移，避开正前方。"),
            FatalAttack.BishopBrine => ("潮蚀主教 · 盐祷术弹", "留意三枚术弹之间的空隙，也可让柱体挡下它们。"),
            FatalAttack.BishopDoubleSweep => ("潮蚀主教 · 双重横扫", "第二次挥击会折返。两次都结束再进身。"),
            FatalAttack.BishopTentacle => ("潮蚀主教 · 触手", "地面出现预兆时，离开被锁定的位置。"),
            FatalAttack.BishopClaw => ("潮蚀主教 · 裂爪", "它会来回出爪。绕开正面，等第二爪收回。"),
            FatalAttack.BishopPounce => ("潮蚀主教 · 扑击", "它起跳后离开落点，在落地后的破绽还击。"),
            FatalAttack.Contact => ("与敌人相撞", "留出身位，避免被挤在墙边。"),
            _ => ("致命来源未明", null)
        };
    }
}
