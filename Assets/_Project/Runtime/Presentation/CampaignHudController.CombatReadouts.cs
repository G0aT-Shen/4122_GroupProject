using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Player;

namespace Whisper.Presentation
{
    public sealed partial class CampaignHudController
    {
        private PlayerController _readoutPlayer;
        private PlayerAttack _readoutAttack;
        private TextMeshProUGUI _dashState, _skillState, _prostheticState, _bossName;
        private RectTransform _bossPanel, _dashMeter;
        private CanvasGroup _roomHeadingFade;
        private Image _bossHealthBar, _bossChip, _bossShade;
        private readonly List<Image> _dashTicks = new();
        private GameObject _headingRoom;
        private DrownedPortBoss _trackedBoss;
        private Health _bossHealth;
        private float _lastFraction, _chipFraction, _chipHoldUntil, _roomIntroAge;
        private int _lastPhase;
        private bool _dashWasEmpty;

        private void BuildCombatReadouts()
        {
            _dashState = ActionReadout("dashState", 16, 367, CanvasUi.Brass);
            _skillState = ActionReadout("skillState", 380, 644, CanvasUi.Paper);
            _prostheticState = ActionReadout("prostheticState", 658, 973, CanvasUi.Paper);
            _dashMeter = CanvasUi.Rect("dashRecovery", _statsPanel, Vector2.up, Vector2.up,
                new Vector2(146, -140), new Vector2(226, -134));
            _roomHeadingFade = _room.transform.parent.gameObject.AddComponent<CanvasGroup>();

            _bossPanel = CanvasUi.Rect("bossProgress", _safeArea, new Vector2(.215f, .075f), new Vector2(.785f, .075f),
                new Vector2(0, -12), new Vector2(0, 68));
            var wash = CanvasUi.Image("LowerVignette", _safeArea, Color.white);
            wash.sprite = Resources.Load<Sprite>("UI/BossHudShade");
            Place(wash.rectTransform, Vector2.zero, new Vector2(1, .20f), Vector2.zero, Vector2.zero);
            wash.transform.SetAsFirstSibling();
            _bossShade = wash;
            _bossName = CanvasUi.Text("bossName", _bossPanel, "", 38, HarborBrass.Ivory, true);
            Place(_bossName.rectTransform, Vector2.zero, Vector2.one, new Vector2(0, 24), Vector2.zero);
            _bossName.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(1, -2);
            var rail = CanvasUi.Image("bossRail", _bossPanel, Color.white);
            rail.sprite = Resources.Load<Sprite>("UI/BossHealthRail");
            rail.type = Image.Type.Sliced;
            Place(rail.rectTransform, Vector2.zero, Vector2.right, new Vector2(-25, 0), new Vector2(25, 24));
            var track = CanvasUi.Rect("bossHealthBar", _bossPanel, Vector2.zero, Vector2.right,
                new Vector2(3, 8), new Vector2(-3, 16));
            _bossChip = CanvasUi.Image("DamageTrail", track, new Color32(202, 153, 119, 255));
            _bossHealthBar = CanvasUi.Image("Fill", track, new Color32(159, 61, 56, 255));
            var lip = CanvasUi.Image("Highlight", _bossHealthBar.transform, new Color32(191, 96, 83, 255));
            Place(lip.rectTransform, Vector2.up, Vector2.one, new Vector2(0, -1.5f), Vector2.zero);
            Show(_bossPanel, false);
            Show(_bossShade, false);
        }

        private TextMeshProUGUI ActionReadout(string name, float left, float right, Color color)
        {
            var label = CanvasUi.Text(name, _actions, "", 22, color);
            Place(label.rectTransform, Vector2.zero, Vector2.up, new Vector2(left, 4), new Vector2(right, -4));
            HarborBrass.Size(label, 22, 18);
            return label;
        }

        private void RefreshCombatReadouts(bool combat, bool bossFight)
        {
            if (_campaign.PlayerObject != null && (_readoutPlayer == null || _readoutPlayer.gameObject != _campaign.PlayerObject))
            {
                _readoutPlayer = _campaign.PlayerObject.GetComponent<PlayerController>();
                _readoutAttack = _campaign.PlayerObject.GetComponent<PlayerAttack>();
                _dashWasEmpty = false;
            }
            RefreshDashMeter(combat);
            if (_actions.gameObject.activeInHierarchy) RefreshActionLabels();
            RefreshBossBar(bossFight);
        }

        private void RefreshDashMeter(bool combat)
        {
            if (!combat || _readoutPlayer == null) _dashWasEmpty = false;
            else
            {
                var charges = _readoutPlayer.DashCharges;
                var max = _readoutPlayer.MaxDashCharges;
                if (charges == 0) _dashWasEmpty = true;
                if (charges >= max) _dashWasEmpty = false;
                if (_dashWasEmpty)
                {
                    while (_dashTicks.Count < max)
                        _dashTicks.Add(CanvasUi.Image("Charge", _dashMeter, Color.white));
                    for (var i = 0; i < _dashTicks.Count; i++)
                    {
                        var tick = _dashTicks[i];
                        Show(tick, i < max);
                        if (i >= max) continue;
                        Place(tick.rectTransform, new Vector2((float)i / max, 0), new Vector2((i + 1f) / max, 1),
                            Vector2.zero, new Vector2(-3, 0));
                        tick.color = i < charges ? HarborBrass.Gold : new Color32(99, 98, 92, 255);
                    }
                }
            }
            Show(_dashMeter, _dashWasEmpty);
        }

        private void RefreshActionLabels()
        {
            var hasRend = _campaign.Prosthetics?.HasRend == true;
            _actions.offsetMax = new Vector2(hasRend ? 1020 : 700, 77);
            Show(_prostheticState, hasRend);
            if (_readoutPlayer != null)
            {
                var refill = _readoutPlayer.DashRechargeRemaining;
                SetText(_dashState, (BindingHint("Dash", _usingGamepad) + "  ") + $"冲刺  {_readoutPlayer.DashCharges} / {_readoutPlayer.MaxDashCharges}" +
                    (refill > 0 ? $"   ·   回充 {refill:0.0}s" : "   ·   就绪"));
            }
            if (_readoutAttack == null) return;
            var key = BindingHint("Skill", _usingGamepad);
            SetText(_skillState, _readoutAttack.IsCharging ? $"{key} 蓄力  {_readoutAttack.ChargeProgress:P0}" :
                _readoutAttack.SkillCooldownRemaining > 0 ? $"{key} 蓄力   ·   冷却 {_readoutAttack.SkillCooldownRemaining:0.0}s" : $"{key} 蓄力   ·   就绪");
            var rendKey = BindingHint("Prosthetic", _usingGamepad);
            SetText(_prostheticState, _readoutAttack.ProstheticCooldownRemaining > 0
                ? $"{rendKey} 撕裂   ·   冷却 {_readoutAttack.ProstheticCooldownRemaining:0.0}s" : $"{rendKey} 撕裂   ·   就绪");
        }

        private void RefreshRoomHeading(bool temporary)
        {
            var room = _campaign.CurrentRoomObject;
            if (room != _headingRoom)
            {
                _headingRoom = room;
                _roomIntroAge = 0;
            }
            if (temporary && _safeArea.gameObject.activeInHierarchy) _roomIntroAge += Time.deltaTime;
            _roomHeadingFade.alpha = temporary ? Mathf.Clamp01((2.4f - _roomIntroAge) / .4f) : 1;
            Show(_roomHeadingFade, _roomHeadingFade.alpha > 0);
        }

        private void RefreshBossBar(bool bossFight)
        {
            var boss = bossFight ? _campaign.ActiveBoss : null;
            if (_trackedBoss != boss || _bossHealth == null && boss != null)
            {
                _trackedBoss = boss;
                _bossHealth = boss != null ? boss.GetComponent<Health>() : null;
                _lastPhase = 0;
            }
            var visible = boss != null && _bossHealth != null && !_bossHealth.IsDead;
            Show(_bossPanel, visible);
            Show(_bossShade, visible);
            if (!visible) return;
            SetText(_bossName, boss.Phase == 3 ? "潮蚀主教·真身" : "潮蚀主教");


            var fraction = _bossHealth.Max > 0 ? Mathf.Clamp01(_bossHealth.ExactCurrent / _bossHealth.Max) : 0;
            if (_lastPhase == 0 || (boss.Phase == 3 && _lastPhase != 3) || fraction > _lastFraction || CombatEffects.ReducedMotion)
                _chipFraction = fraction;
            else if (fraction < _lastFraction)
                _chipHoldUntil = Time.time + .32f;
            else if (Time.time >= _chipHoldUntil)
                _chipFraction = Mathf.MoveTowards(_chipFraction, fraction, Time.deltaTime * 1.2f);
            SetBar(_bossHealthBar, fraction);
            SetBar(_bossChip, _chipFraction);
            _lastFraction = fraction;
            _lastPhase = boss.Phase;
        }
    }
}
