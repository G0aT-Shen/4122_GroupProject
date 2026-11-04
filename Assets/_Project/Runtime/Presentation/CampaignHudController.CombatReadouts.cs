using TMPro;
using UnityEngine;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    public sealed partial class CampaignHudController
    {
        private PlayerController _readoutPlayer;
        private PlayerAttack _readoutAttack;
        private TextMeshProUGUI _dashState, _skillState, _prostheticState, _bossName, _bossState;
        private RectTransform _bossPanel;
        private UnityEngine.UI.Image _bossHealthBar;

        private void BuildCombatReadouts()
        {
            _dashState = LabelAt("dashState", _statsPanel, "", 21, CanvasUi.Brass, new Vector2(22, -246), new Vector2(-20, -212));
            _skillState = LabelAt("skillState", _statsPanel, "", 21, CanvasUi.Paper, new Vector2(22, -300), new Vector2(-20, -266));
            _prostheticState = LabelAt("prostheticState", _statsPanel, "", 21, CanvasUi.Paper, new Vector2(22, -334), new Vector2(-20, -300));
            var panel = CanvasUi.Image("bossProgress", _safeArea, CanvasUi.Ink);
            _bossPanel = panel.rectTransform;
            _bossName = LabelAt("bossName", _bossPanel, "潮蚀主教", 25, CanvasUi.Paper, new Vector2(20, -42), new Vector2(-20, -8), true);
            _bossState = LabelAt("bossState", _bossPanel, "", 20, CanvasUi.Muted, new Vector2(20, -77), new Vector2(-20, -43));
            _bossHealthBar = Bar("bossHealthBar", _bossPanel, new Vector2(20, -96), new Vector2(-20, -84), new Color32(170, 76, 71, 255));
            Show(_bossPanel, false);
        }

        private void RefreshCombatReadouts(bool home)
        {
            if (_campaign.PlayerObject != null && (_readoutPlayer == null || _readoutPlayer.gameObject != _campaign.PlayerObject))
            {
                _readoutPlayer = _campaign.PlayerObject.GetComponent<PlayerController>();
                _readoutAttack = _campaign.PlayerObject.GetComponent<PlayerAttack>();
            }
            var hasRend = _campaign.Prosthetics?.HasRend == true;
            _statsPanel.offsetMin = new Vector2(28, hasRend ? -374 : -340);
            Show(_prostheticState, hasRend);
            if (_readoutPlayer != null)
            {
                var charges = _readoutPlayer.DashCharges;
                var refill = _readoutPlayer.DashRechargeRemaining;
                SetText(_dashState, $"冲刺  {charges} / {_readoutPlayer.MaxDashCharges}" +
                    (refill > 0 ? $"   ·   回充 {refill:0.0}s" : "   ·   就绪"));
            }
            if (_readoutAttack != null)
            {
                var key = _usingGamepad ? "LT" : "Q";
                SetText(_skillState, _readoutAttack.IsCharging ? $"{key} 蓄力  {_readoutAttack.ChargeProgress:P0}" :
                    _readoutAttack.SkillCooldownRemaining > 0 ? $"{key} 蓄力   ·   冷却 {_readoutAttack.SkillCooldownRemaining:0.0}s" : $"{key} 蓄力   ·   就绪");
                var rendKey = _usingGamepad ? "LB" : "C";
                SetText(_prostheticState, _readoutAttack.ProstheticCooldownRemaining > 0
                    ? $"{rendKey} 撕裂   ·   冷却 {_readoutAttack.ProstheticCooldownRemaining:0.0}s" : $"{rendKey} 撕裂   ·   就绪");
            }
            var boss = _campaign.ActiveBoss;
            var health = boss != null ? boss.GetComponent<Health>() : null;
            var showBoss = !home && _campaign.CurrentRoom == "boss" && health != null && !health.IsDead && !_campaign.Victory;
            Show(_bossPanel, showBoss);
            if (!showBoss) return;
            var compact = _root.rect.width / Mathf.Max(1, _root.rect.height) < 1.5f;
            if (compact)
            {
                // The archive shortcut belongs to the separate UI Toolkit panel at the upper right.
                // Reserve that column in narrow viewports instead of covering it with boss progress.
                var archiveColumn = Mathf.Max(300, _root.rect.width * .18f);
                if (_root.rect.width - 554 - archiveColumn >= 450)
                    Place(_bossPanel, new Vector2(0, 1), Vector2.one, new Vector2(554, -310), new Vector2(-archiveColumn, -200));
                else
                    Place(_bossPanel, new Vector2(0, 1), Vector2.one, new Vector2(28, -510), new Vector2(-28, -400));
            }
            else
                Place(_bossPanel, new Vector2(.32f, 1), new Vector2(.68f, 1), new Vector2(0, -200), new Vector2(0, -90));
            var phase = boss.Phase == 3 ? "真身 · 回血已触发" : $"第 {boss.Phase} 阶段";
            SetText(_bossName, "潮蚀主教  /  " + phase);
            SetText(_bossState, $"生命  {health.Current} / {health.Max}" + (boss.IsGazing ? "  ·  真身凝视 · 背对或避开视线" : ""));
            SetBar(_bossHealthBar, health.Max > 0 ? health.ExactCurrent / health.Max : 0);
        }
    }
}
