using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Independent Canvas for one committed purchase or mutually exclusive chest reward.</summary>
    [DefaultExecutionOrder(-210)]
    public sealed class RoomSupplyCanvas : MonoBehaviour
    {
        private DrownedPortCampaign _campaign;
        private HomeCanvasPanel _view;
        private int _openedFrame, _lastCommandFrame = -1;
        private bool _confirmReleased, _stickHeld;
        public HomeCanvasPanel View => _view;

        public static RoomSupplyCanvas Install(DrownedPortCampaign campaign)
        {
            var root = new GameObject("Room Supplies Canvas", typeof(RectTransform));
            root.transform.SetParent(campaign.transform, false);
            var surface = root.AddComponent<RoomSupplyCanvas>();
            surface._campaign = campaign;
            surface._view = root.AddComponent<HomeCanvasPanel>();
            surface._view.Initialize(surface.Cancel);
            foreach (var label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.transform.parent.name == "CloseFacility") label.text = "Esc / B · 稍后再看";
                if (label.name == "NavigationHint") label.text = "↑ ↓ / 摇杆选择 · Enter / A 确认";
            }
            campaign.RoomSupplyChanged += surface.Refresh;
            return surface;
        }

        private void Refresh()
        {
            if (!_campaign.RoomSupplyOpen) { _view.Close(); return; }
            _openedFrame = Time.frameCount;
            _confirmReleased = false;
            _stickHeld = true;
            var health = _campaign.PlayerHealth;
            var san = _campaign.PlayerSan;
            _view.Begin(_campaign.CurrentRoom == "shop" ? "雾港交易所" : "封存遗箱",
                $"打捞铜币 {_campaign.RunCoins} · 生命 {health.Current}/{health.Max} · 理智 {san.Current}/{san.Maximum}",
                "本房限选一项 · 铜币归家清空；确认前可离开查看，确认后出口开启。", false);
            foreach (var offer in _campaign.SupplyOptions)
            {
                var selected = offer;
                var detail = offer.Description;
                if ((offer.CoinCost > 0 || offer.CoinGain > 0) && offer.CoinCost <= _campaign.RunCoins)
                    detail += $"\n铜币：{_campaign.RunCoins} → {_campaign.RunCoins - offer.CoinCost + offer.CoinGain}";
                if ((offer.SanCost > 0 || offer.SanGain > 0) && offer.SanCost <= san.Current)
                    detail += $"\n理智：{san.Current} → {Mathf.Clamp(san.Current - offer.SanCost + offer.SanGain, 0, san.Maximum)}";
                if (offer.HealthGain > 0)
                    detail += $"\n生命：{health.Current} → {Mathf.Min(health.Max, health.Current + offer.HealthGain)}";
                var available = _campaign.CanChooseSupply(offer.Id);
                if (!available) detail += offer.CoinCost > _campaign.RunCoins ? "\n铜币不足。" :
                    offer.SanCost > san.Current ? "\n理智不足，无法承担代价。" : "\n当前状态已满，无需消耗物资。";
                _view.Section(offer.Title, detail,
                    new HomeFacilityAction("确认 · " + offer.Title, () => Choose(selected.Id), available));
            }
            _view.MoveFocus(1);
        }

        private bool Command() => _campaign != null && _campaign.RoomSupplyOpen && _confirmReleased &&
            Time.frameCount > _openedFrame && Time.frameCount != _lastCommandFrame;

        private void Choose(string id)
        {
            if (!Command()) return;
            _lastCommandFrame = Time.frameCount;
            _campaign.ConsumePresentationInput();
            if (!_campaign.TryChooseSupply(id)) Refresh();
        }

        private void Cancel()
        {
            if (_campaign == null || Time.frameCount <= _openedFrame) return;
            _campaign.CancelSupply();
        }

        private void Update()
        {
            if (_campaign == null || !_campaign.RoomSupplyOpen) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            var held = (keyboard?.enterKey.isPressed ?? false) || (keyboard?.eKey.isPressed ?? false) ||
                (keyboard?.numpadEnterKey.isPressed ?? false) || (pad?.buttonSouth.isPressed ?? false);
            if (!held && Time.frameCount > _openedFrame) _confirmReleased = true;
            _campaign.ConsumePresentationInput();
            if (Time.frameCount <= _openedFrame) return;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false))
            { Cancel(); return; }
            var direction = 0;
            if ((keyboard?.upArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false)) direction = -1;
            if ((keyboard?.downArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false)) direction = 1;
            var stick = pad?.leftStick.y.ReadValue() ?? 0;
            if (Mathf.Abs(stick) < .3f) _stickHeld = false;
            else if (Mathf.Abs(stick) > .6f && !_stickHeld)
            { direction = stick > 0 ? -1 : 1; _stickHeld = true; }
            if (direction != 0) _view.MoveFocus(direction);
            if (_confirmReleased && ((keyboard?.enterKey.wasPressedThisFrame ?? false) ||
                (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)))
                _view.SubmitFocused();
        }

        private void OnDisable()
        {
            if (_campaign != null) _campaign.CancelSupply();
        }

        private void OnDestroy()
        {
            if (_campaign != null) _campaign.RoomSupplyChanged -= Refresh;
        }
    }
}
