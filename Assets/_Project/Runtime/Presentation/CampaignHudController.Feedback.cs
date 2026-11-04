using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Whisper.Blessings;
using Whisper.Core;

namespace Whisper.Presentation
{
    public readonly struct HudFeedbackEdge
    {
        public readonly int RefilledCharges;
        public readonly bool SkillReady, ProstheticReady;
        public HudFeedbackEdge(int charges, bool skill, bool prosthetic)
        { RefilledCharges = charges; SkillReady = skill; ProstheticReady = prosthetic; }
    }

    /// <summary>Observes authoritative snapshots; this model never runs cooldown timers.</summary>
    public sealed class HudFeedbackEdges
    {
        private bool _initialized, _skillCooling, _prostheticCooling;
        private int _charges;
        public void Reset() { _initialized = false; }
        public HudFeedbackEdge Observe(int charges, bool skillCooling, bool prostheticCooling)
        {
            charges = Math.Max(0, charges);
            var result = _initialized
                ? new HudFeedbackEdge(Math.Max(0, charges - _charges), _skillCooling && !skillCooling,
                    _prostheticCooling && !prostheticCooling)
                : new HudFeedbackEdge();
            _initialized = true; _charges = charges;
            _skillCooling = skillCooling; _prostheticCooling = prostheticCooling;
            return result;
        }
    }

    public sealed partial class CampaignHudController
    {
        private sealed class AcquiredIcon
        {
            public string Id;
            public Image Image;
            public Vector2 Rest;
            public bool Pending;
            public float Started = -1;
        }

        private readonly HudFeedbackEdges _feedbackEdges = new();
        private readonly List<Image> _dashCells = new();
        private readonly List<float> _dashRefilledAt = new();
        private readonly List<Image> _skillReadyEdges = new(), _prostheticReadyEdges = new();
        private readonly List<AcquiredIcon> _acquiredIcons = new();
        private RectTransform _acquiredStrip;
        private TextMeshProUGUI _sanDelta;
        private Vector2 _sanDeltaRest;
        private BlessingService _feedbackService;
        private GameObject _feedbackActor;
        private float _skillReadyAt = -100, _prostheticReadyAt = -100, _sanDeltaStarted = -100;
        private int _sanDeltaAmount;
        public int SkillReadyFeedbackCount { get; private set; }
        public int DashRefillFeedbackCount { get; private set; }

        private void BuildHudFeedback()
        {
            _san.rectTransform.offsetMax = new Vector2(-128, -86);
            _sanDelta = CanvasUi.Text("sanChange", _statsPanel, "", 22, CanvasUi.Paper);
            CanvasUi.Place(_sanDelta.rectTransform, Vector2.one, Vector2.one,
                new Vector2(-122, -126), new Vector2(-22, -86));
            _sanDelta.alignment = TextAlignmentOptions.Right;
            _sanDeltaRest = _sanDelta.rectTransform.anchoredPosition;
            _sanDelta.gameObject.SetActive(false);
            BuildReadyFrame("skillReadyFrame", _skillReadyEdges, new Vector2(18, -302), new Vector2(-18, -264));
            BuildReadyFrame("prostheticReadyFrame", _prostheticReadyEdges, new Vector2(18, -336), new Vector2(-18, -298));
            _acquiredStrip = CanvasUi.Rect("acquiredBlessingIcons", _safeArea, Vector2.one, Vector2.one,
                new Vector2(-600, -202), new Vector2(-28, -168));
        }

        private void BuildReadyFrame(string name, List<Image> edges, Vector2 lower, Vector2 upper)
        {
            var frame = CanvasUi.Rect(name, _statsPanel, new Vector2(0, 1), Vector2.one, lower, upper);
            var positions = new[] {
                new[] { Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 1.5f) },
                new[] { new Vector2(0, 1), Vector2.one, new Vector2(0, -1.5f), Vector2.zero },
                new[] { Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(1.5f, 0) },
                new[] { new Vector2(1, 0), Vector2.one, new Vector2(-1.5f, 0), Vector2.zero }
            };
            foreach (var position in positions)
            {
                var edge = CanvasUi.Image("ReadyEdge", frame, CanvasUi.Brass);
                CanvasUi.Place(edge.rectTransform, position[0], position[1], position[2], position[3]);
                edges.Add(edge);
            }
        }

        private void BindHudFeedback()
        {
            UnbindHudFeedback();
            if (_sanModel != null) _sanModel.DetailedChanged += OnHudSanChanged;
            _feedbackService = _binding.Service;
            if (_feedbackService != null) _feedbackService.SelectionConfirmed += OnHudBlessingAcquired;
            _feedbackEdges.Reset(); _feedbackActor = null;
            _skillReadyAt = _prostheticReadyAt = _sanDeltaStarted = -100;
            _sanDeltaAmount = 0;
            SkillReadyFeedbackCount = DashRefillFeedbackCount = 0;
            foreach (var icon in _acquiredIcons) if (icon.Image != null) Destroy(icon.Image.gameObject);
            _acquiredIcons.Clear();
            foreach (var definition in _binding.Owned) AddAcquiredIcon(definition, false);
        }

        private void UnbindHudFeedback()
        {
            if (_sanModel != null) _sanModel.DetailedChanged -= OnHudSanChanged;
            if (_feedbackService != null) _feedbackService.SelectionConfirmed -= OnHudBlessingAcquired;
            _feedbackService = null;
        }

        private void OnHudSanChanged(SanChange change)
        {
            var delta = change.Current - change.Previous;
            if (delta == 0 || change.Reason == SanChangeReason.Initialization || _sanDelta == null) return;
            var now = Time.unscaledTime;
            if (now - _sanDeltaStarted >= .3f) { _sanDeltaStarted = now; _sanDeltaAmount = 0; }
            _sanDeltaAmount += delta;
            _sanDelta.text = _sanDeltaAmount > 0 ? "+" + _sanDeltaAmount : _sanDeltaAmount.ToString();
            _sanDelta.color = _sanDeltaAmount > 0 ? new Color32(139, 193, 181, 255) : new Color32(210, 151, 144, 255);
            _sanDelta.gameObject.SetActive(_sanDeltaAmount != 0);
        }

        private void OnHudBlessingAcquired(BlessingSelection selection) => AddAcquiredIcon(selection.Definition, true);

        private void AddAcquiredIcon(BlessingDefinition definition, bool animate)
        {
            if (definition == null || _acquiredStrip == null) return;
            foreach (var old in _acquiredIcons)
                if (old.Id == definition.Id) { old.Pending = animate; old.Started = -1; return; }
            var image = CanvasUi.Image("Owned-" + definition.Id, _acquiredStrip, Color.white);
            ContentIconCatalog.Apply(image, ContentIconCatalog.Blessing(definition.Id));
            int slot = _acquiredIcons.Count;
            CanvasUi.Place(image.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f),
                new Vector2(slot * 31, -14), new Vector2(slot * 31 + 28, 14));
            _acquiredIcons.Add(new AcquiredIcon { Id = definition.Id, Image = image,
                Rest = image.rectTransform.anchoredPosition, Pending = animate });
        }

        private void RefreshHudFeedback(bool home)
        {
            if (!ReferenceEquals(_feedbackService, _binding.Service)) BindHudFeedback();
            Show(_acquiredStrip, !home);
            var now = Time.unscaledTime;
            if (_feedbackActor != _campaign.PlayerObject)
            {
                _feedbackActor = _campaign.PlayerObject;
                _feedbackEdges.Reset();
            }
            if (_readoutPlayer != null && _readoutAttack != null)
            {
                int charges = _readoutPlayer.DashCharges;
                int maximum = _readoutPlayer.MaxDashCharges;
                bool skillCooling = _readoutAttack.SkillCooldownRemaining > 0;
                bool prostheticCooling = _readoutAttack.ProstheticCooldownRemaining > 0;
                var edge = _feedbackEdges.Observe(charges, skillCooling, prostheticCooling);
                while (_dashCells.Count < maximum)
                {
                    int index = _dashCells.Count;
                    var cell = CanvasUi.Image("DashReserve" + index, _statsPanel, CanvasUi.Brass);
                    CanvasUi.Place(cell.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                        new Vector2(22 + index * 27, -260), new Vector2(44 + index * 27, -252));
                    _dashCells.Add(cell); _dashRefilledAt.Add(-100);
                }
                if (edge.RefilledCharges > 0)
                {
                    DashRefillFeedbackCount += edge.RefilledCharges;
                    for (int i = Math.Max(0, charges - edge.RefilledCharges); i < charges && i < _dashRefilledAt.Count; i++)
                        _dashRefilledAt[i] = now;
                }
                for (int i = 0; i < _dashCells.Count; i++)
                {
                    Show(_dashCells[i], i < maximum);
                    float alpha = i < charges ? 1f : .18f;
                    if (i < charges && !CombatEffects.ReducedMotion)
                        alpha = Mathf.Lerp(.5f, 1f, Mathf.Clamp01((now - _dashRefilledAt[i]) / .2f));
                    var color = CanvasUi.Brass; color.a = alpha; _dashCells[i].color = color;
                }
                if (edge.SkillReady) { _skillReadyAt = now; SkillReadyFeedbackCount++; }
                if (edge.ProstheticReady) _prostheticReadyAt = now;
                PaintReadyEdges(_skillReadyEdges, skillCooling, now - _skillReadyAt);
                PaintReadyEdges(_prostheticReadyEdges, prostheticCooling, now - _prostheticReadyAt);
                foreach (var image in _prostheticReadyEdges) Show(image.transform.parent, _campaign.Prosthetics?.HasRend == true);
            }
            if (_sanDelta != null && _sanDelta.gameObject.activeSelf)
            {
                float age = now - _sanDeltaStarted;
                if (age >= .3f) _sanDelta.gameObject.SetActive(false);
                else
                {
                    float progress = Mathf.Clamp01(age / .3f);
                    _sanDelta.rectTransform.anchoredPosition = _sanDeltaRest + (CombatEffects.ReducedMotion
                        ? Vector2.zero : new Vector2(0, Math.Sign(_sanDeltaAmount) * 6 * progress));
                    var color = _sanDelta.color;
                    color.a = CombatEffects.ReducedMotion ? 1 : 1 - Mathf.Clamp01((progress - .65f) / .35f);
                    _sanDelta.color = color;
                }
            }
            bool visible = _safeArea.gameObject.activeInHierarchy && _visibility.alpha > 0;
            foreach (var icon in _acquiredIcons)
            {
                if (icon.Image == null || !icon.Pending || !visible) continue;
                if (icon.Started < 0) icon.Started = now;
                float progress = CombatEffects.ReducedMotion ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((now - icon.Started) / .2f));
                icon.Image.rectTransform.anchoredPosition = icon.Rest + new Vector2((1 - progress) * 10, 0);
                var color = icon.Image.color; color.a = progress; icon.Image.color = color;
                if (progress >= 1) icon.Pending = false;
            }
        }

        private static void PaintReadyEdges(List<Image> edges, bool cooling, float age)
        {
            float alpha = cooling ? .08f : CombatEffects.ReducedMotion ? .45f :
                Mathf.Lerp(.85f, .45f, Mathf.Clamp01(age / .2f));
            foreach (var edge in edges) { var color = CanvasUi.Brass; color.a = alpha; edge.color = color; }
        }
    }
}
