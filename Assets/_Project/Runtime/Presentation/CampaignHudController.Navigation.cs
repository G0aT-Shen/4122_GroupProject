using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Whisper.Presentation
{
    public sealed partial class CampaignHudController
    {
        private readonly List<Selectable> _modalFocus = new();
        private readonly List<Outline> _focusOutlines = new();
        private ScrollRect _modalScroll;
        private Button _settingsButton;
        private string _focusContext;
        private int _focusIndex, _modalOpenedFrame, _heldNavigation;
        private float _nextNavigationAt;
        private bool _modalConfirmReleased, _focusVisible;
        private readonly Dictionary<(string, bool), string> _bindingCaptions = new();
        private int _bindingRevision = -1;
        private (bool, bool, bool, int) _controlHintState;
        private string _controlHint;
        private (bool, int) _ownedHintState;
        private string _ownedHint;
        private string OwnedShortcut()
        {
            var state = (_usingGamepad, _campaign.PlayerInput?.Bindings?.Revision ?? 0);
            if (_ownedHint == null || state != _ownedHintState)
            {
                _ownedHintState = state;
                _ownedHint = BindingHint("Owned", _usingGamepad) + "  /  已获赐福";
            }
            return _ownedHint;
        }
        private string BindingHint(string command, bool pad)
        {
            var bindings = _campaign.PlayerInput?.Bindings;
            if (bindings == null) return command;
            if (_bindingRevision != bindings.Revision) { _bindingRevision = bindings.Revision; _bindingCaptions.Clear(); }
            var key = (command, pad);
            if (!_bindingCaptions.TryGetValue(key, out var text)) _bindingCaptions[key] = text = bindings.Display(command, pad);
            return text;
        }
        public string FocusedControlName => _modalFocus.Count > 0 && _focusIndex < _modalFocus.Count ? _modalFocus[_focusIndex].name : null;

        internal bool UsingGamepad => _usingGamepad;

        private void UpdateInputHints()
        {
            var pad = Gamepad.current;
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > .16f || pad.rightStick.ReadValue().sqrMagnitude > .16f ||
                pad.dpad.ReadValue().sqrMagnitude > .1f || pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                pad.buttonWest.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
                pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame || pad.leftTrigger.wasPressedThisFrame))
                _usingGamepad = true;
            if ((Keyboard.current?.anyKey.wasPressedThisFrame ?? false) || (Mouse.current?.delta.ReadValue().sqrMagnitude ?? 0) > 1 ||
                (Mouse.current?.leftButton.wasPressedThisFrame ?? false)) _usingGamepad = false;
        }

        private string ControlsHint(bool home)
        {
            var state = (home, _usingGamepad, _campaign.Prosthetics?.HasRend == true, _campaign.PlayerInput?.Bindings?.Revision ?? 0);
            if (_controlHint != null && state == _controlHintState) return _controlHint;
            _controlHintState = state;
            var interact = BindingHint("Interact", _usingGamepad);
            var dash = BindingHint("Dash", _usingGamepad);
            var attack = BindingHint("Attack", _usingGamepad);
            var skill = BindingHint("Skill", _usingGamepad);
            var rend = BindingHint("Prosthetic", _usingGamepad);
            _controlHint = (home ? (_usingGamepad ? "左摇杆" : BindingHint("Move/up", false) + "/" + BindingHint("Move/left", false) + "/" + BindingHint("Move/down", false) + "/" + BindingHint("Move/right", false)) + " 移动 · " + interact + " 调查 / 交谈 · " + BindingHint("Archives", _usingGamepad) + " 档案"
                : attack + " 普攻 · " + dash + " 冲刺 · " + skill + " 蓄力斩" + (state.Item3 ? " · " + rend + " 撕裂" : "")) + (_usingGamepad ? " · Start 设置" : " · Esc 设置");
            return _controlHint;
        }

        private void RefreshModalFocus(string context)
        {
            var changed = _focusContext != context;
            _focusContext = context;
            _modalFocus.Clear();
            _focusOutlines.Clear();
            var container = _menu == Menu.Settings ? _settings : _menu == Menu.ReturnToTitle ? _returnDialog :
                context == "defeat" ? _defeatRecord : _modalBody;
            foreach (var control in container.GetComponentsInChildren<Selectable>())
                if (control != _cancel && control.IsInteractable() && control.gameObject.activeInHierarchy) AddModalFocus(control);
            if (_cancel.gameObject.activeInHierarchy) AddModalFocus(_cancel);
            _focusIndex = changed ? 0 : Mathf.Clamp(_focusIndex, 0, Mathf.Max(0, _modalFocus.Count - 1));
            if (changed)
            {
                _modalOpenedFrame = Time.frameCount;
                _modalConfirmReleased = false;
                _heldNavigation = 0;
                _focusVisible = _usingGamepad;
                EventSystem.current?.SetSelectedGameObject(null);
                _campaign.ConsumePresentationInput();
            }
            PaintModalFocus();
        }

        private void AddModalFocus(Selectable control)
        {
            _modalFocus.Add(control);
            var graphic = control is Slider slider && slider.targetGraphic != null ? slider.targetGraphic.gameObject : control.gameObject;
            var outline = graphic.GetComponent<Outline>() ?? graphic.AddComponent<Outline>();
            outline.effectColor = CanvasUi.Brass;
            outline.effectDistance = new Vector2(3, -3);
            outline.useGraphicAlpha = false;
            _focusOutlines.Add(outline);
        }

        private void PaintModalFocus()
        {
            for (var i = 0; i < _focusOutlines.Count; i++)
                if (_focusOutlines[i] != null) _focusOutlines[i].enabled = _focusVisible && i == _focusIndex;
            if (_menu == Menu.Settings)
                SetText(_journalSettings.Hint, _usingGamepad ? "方向键 / 左摇杆 选择 · ← → 调整 · A 确认 · B 返回" : "↑ ↓ 选择 · ← → 调整 · Enter 确认 · Esc 返回");
            if (_cancel != null)
                ButtonText(_cancel, _usingGamepad ? "B  /  返回" : "Esc  /  返回");
        }

        private void ClearModalFocus()
        {
            foreach (var outline in _focusOutlines) if (outline != null) outline.enabled = false;
            if (_focusContext != null) EventSystem.current?.SetSelectedGameObject(null);
            _focusContext = null;
            _modalFocus.Clear(); _focusOutlines.Clear();
        }

        private bool HandleModalInput()
        {
            if (_campaign.Narrative?.Travelling == true)
            { EventSystem.current?.SetSelectedGameObject(null); return true; }
            if (_shade == null || !_shade.gameObject.activeInHierarchy || _campaign.RoomSupplyOpen || _campaign.DebugPanelOpen) return false;
            if (_campaign.PlayerInput?.Bindings?.CapturingInput == true) { _campaign.ConsumePresentationInput(); return true; }
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            // This modal owns submit/navigation. Clear native selection to prevent InputSystemUIInputModule
            // from submitting the same button a second time after the explicit controller below.
            EventSystem.current?.SetSelectedGameObject(null);
            var confirmHeld = (keyboard?.enterKey.isPressed ?? false) || (keyboard?.numpadEnterKey.isPressed ?? false) ||
                (keyboard?.eKey.isPressed ?? false) || (pad?.buttonSouth.isPressed ?? false);
            if (!confirmHeld && Time.frameCount > _modalOpenedFrame) _modalConfirmReleased = true;
            if (Time.frameCount <= _modalOpenedFrame) { _campaign.ConsumePresentationInput(); return true; }
            var cancel = (keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false) ||
                (_menu == Menu.Settings && (pad?.startButton.wasPressedThisFrame ?? false));
            if (cancel && (_menu == Menu.ReturnToTitle || _cancel.gameObject.activeInHierarchy)) { CancelModal(); return true; }
            var direction = ReadModalDirection(keyboard, pad);
            if (direction != 0)
            {
                _focusVisible = true;
                if (_menu == Menu.Owned && Mathf.Abs(direction) == 1)
                    _modalScroll.verticalNormalizedPosition = Mathf.Clamp01(_modalScroll.verticalNormalizedPosition - direction * .13f);
                else if (Mathf.Abs(direction) == 2 && _modalFocus.Count > 0 && _modalFocus[_focusIndex] is Slider slider)
                    slider.value = Mathf.Clamp01(slider.value + (direction > 0 ? .05f : -.05f));
                else if (_modalFocus.Count > 0)
                {
                    _focusIndex = (_focusIndex + (direction > 0 ? 1 : -1) + _modalFocus.Count) % _modalFocus.Count;
                    ScrollFocusedControlIntoView();
                }
            }
            PaintModalFocus();
            var confirm = (keyboard?.enterKey.wasPressedThisFrame ?? false) || (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) ||
                (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (confirm && _modalConfirmReleased && _modalFocus.Count > 0)
            {
                _modalConfirmReleased = false;
                if (_modalFocus[_focusIndex] is Button button && button.IsInteractable()) button.onClick.Invoke();
            }
            // Existing numeric room shortcuts and R remain valid, while all other modal input is consumed.
            var shortcut = _menu == Menu.None && ((_campaign.PlayerInput?.RestartPressed ?? false) ||
                (keyboard != null && (keyboard.digit1Key.wasPressedThisFrame || keyboard.digit2Key.wasPressedThisFrame || keyboard.digit3Key.wasPressedThisFrame)));
            if (!shortcut) _campaign.ConsumePresentationInput();
            return true;
        }

        private int ReadModalDirection(Keyboard keyboard, Gamepad pad)
        {
            var vector = pad == null ? Vector2.zero : pad.dpad.ReadValue();
            if (vector.sqrMagnitude < .1f && pad != null) vector = pad.leftStick.ReadValue();
            if (keyboard?.upArrowKey.isPressed == true) vector = Vector2.up;
            if (keyboard?.downArrowKey.isPressed == true) vector = Vector2.down;
            if (keyboard?.leftArrowKey.isPressed == true) vector = Vector2.left;
            if (keyboard?.rightArrowKey.isPressed == true) vector = Vector2.right;
            var direction = Mathf.Max(Mathf.Abs(vector.x), Mathf.Abs(vector.y)) < .55f ? 0 :
                Mathf.Abs(vector.x) > Mathf.Abs(vector.y) ? (vector.x > 0 ? 2 : -2) : (vector.y > 0 ? -1 : 1);
            if (direction == 0) { _heldNavigation = 0; return 0; }
            if (direction != _heldNavigation)
            { _heldNavigation = direction; _nextNavigationAt = Time.unscaledTime + .38f; return direction; }
            if (Time.unscaledTime < _nextNavigationAt) return 0;
            _nextNavigationAt = Time.unscaledTime + .11f;
            return direction;
        }

        private void ScrollFocusedControlIntoView()
        {
            var target = _modalFocus[_focusIndex].transform as RectTransform;
            if (target == null || !target.IsChildOf(_modalBody)) return;
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_modalScroll.viewport, target);
            var viewport = _modalScroll.viewport.rect;
            var delta = bounds.min.y < viewport.yMin ? viewport.yMin - bounds.min.y :
                bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y : 0;
            _modalBody.anchoredPosition += new Vector2(0, delta);
        }
    }
}
