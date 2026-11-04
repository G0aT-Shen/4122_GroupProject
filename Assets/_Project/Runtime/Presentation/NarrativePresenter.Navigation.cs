using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Whisper.Presentation
{
    public sealed partial class NarrativePresenter
    {
        private readonly List<UnityEngine.UI.Button> _menuButtons = new();
        private readonly Dictionary<UnityEngine.UI.Button, string> _menuCommands = new();
        private readonly List<UnityEngine.UI.Outline> _menuOutlines = new();
        private int _menuFocusIndex, _menuOpenedFrame, _menuHeldDirection;
        private bool _menuConfirmReleased;
        private float _menuRepeatAt;
        public string FocusedMenuCommand => _menuButtons.Count > 0 && _menuFocusIndex < _menuButtons.Count &&
            _menuCommands.TryGetValue(_menuButtons[_menuFocusIndex], out var command) ? command : null;

        private void ArmMenuNavigation()
        {
            _menuButtons.Clear(); _menuOutlines.Clear();
            foreach (var button in _panel.Buttons)
                if (button.interactable && button.gameObject.activeInHierarchy) _menuButtons.Add(button);
            _menuCommands[_panel.CloseButton] = "close";
            _menuButtons.Add(_panel.CloseButton);
            FinishMenuNavigation();
        }

        private void ArmArchiveNavigation()
        {
            _menuButtons.Clear(); _menuOutlines.Clear(); _menuCommands.Clear();
            foreach (var button in _archives.Buttons)
            {
                if (!button.interactable || !button.gameObject.activeInHierarchy) continue;
                _menuButtons.Add(button);
                _menuCommands[button] = _archives.Command(button);
            }
            FinishMenuNavigation();
        }

        private void FinishMenuNavigation()
        {
            foreach (var button in _menuButtons)
            {
                var outline = button.GetComponent<UnityEngine.UI.Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = CanvasUi.Brass;
                outline.effectDistance = new Vector2(3, -3);
                outline.useGraphicAlpha = false;
                _menuOutlines.Add(outline);
                var captured = button;
                CanvasPanelFocusRelay.Bind(button, () =>
                {
                    if (!MenuInteractionReady) return;
                    int index = _menuButtons.IndexOf(captured);
                    if (index < 0) return;
                    _menuFocusIndex = index;
                    PaintMenuFocus();
                });
            }
            _menuFocusIndex = 0;
            _menuOpenedFrame = Time.frameCount;
            _menuConfirmReleased = false;
            _menuHeldDirection = 0;
            EventSystem.current?.SetSelectedGameObject(null);
            PaintMenuFocus();
        }

        private void ClearMenuNavigation()
        {
            foreach (var outline in _menuOutlines) if (outline != null) outline.enabled = false;
            _menuButtons.Clear(); _menuOutlines.Clear(); _menuCommands.Clear();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void PaintMenuFocus()
        {
            for (var i = 0; i < _menuOutlines.Count; i++)
                if (_menuOutlines[i] != null) _menuOutlines[i].enabled = i == _menuFocusIndex;
        }

        public void HandleMenuInput(Keyboard keyboard)
        {
            if (!MenuOpen || !_ready || (_campaign?.RoomSupplyOpen ?? false)) return;
            // This presenter owns navigation and submit; prevent a second native UI submission.
            EventSystem.current?.SetSelectedGameObject(null);
            var pad = Gamepad.current;
            var held = (keyboard?.enterKey.isPressed ?? false) || (keyboard?.numpadEnterKey.isPressed ?? false) ||
                (keyboard?.eKey.isPressed ?? false) || (keyboard?.spaceKey.isPressed ?? false) || (pad?.buttonSouth.isPressed ?? false);
            if (!held && Time.frameCount > _menuOpenedFrame) _menuConfirmReleased = true;
            if (Time.frameCount <= _menuOpenedFrame) { _campaign?.ConsumePresentationInput(); return; }
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false) ||
                (pad?.startButton.wasPressedThisFrame ?? false))
            { Request("close"); return; }
            if (!MenuInteractionReady) { _campaign?.ConsumePresentationInput(); return; }
            var direction = MenuNavigationDirection(keyboard, pad);
            if (direction != 0 && _menuButtons.Count > 0)
            {
                _menuFocusIndex = (_menuFocusIndex + direction + _menuButtons.Count) % _menuButtons.Count;
                PaintMenuFocus();
                if (_archives?.TargetVisible == true) _archives.ScrollTo((RectTransform)_menuButtons[_menuFocusIndex].transform);
                else _panel.ScrollTo((RectTransform)_menuButtons[_menuFocusIndex].transform);
            }
            var scroll = pad?.rightStick.y.ReadValue() ?? 0;
            if (Mathf.Abs(scroll) > .2f)
            {
                if (_archives?.TargetVisible == true) _archives.ScrollReading(-scroll * 500 * Time.unscaledDeltaTime);
                else _panel.ScrollBy(-scroll * 500 * Time.unscaledDeltaTime);
            }
            var submit = (keyboard?.enterKey.wasPressedThisFrame ?? false) || (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) ||
                (keyboard?.eKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (submit && _menuConfirmReleased && _menuButtons.Count > 0)
            {
                _menuConfirmReleased = false;
                var button = _menuButtons[_menuFocusIndex];
                if (button.IsInteractable()) Request(_menuCommands[button]);
            }
            _campaign?.ConsumePresentationInput();
        }

        private int MenuNavigationDirection(Keyboard keyboard, Gamepad pad)
        {
            var vector = pad?.dpad.ReadValue() ?? Vector2.zero;
            if (vector.sqrMagnitude < .1f && pad != null) vector = pad.leftStick.ReadValue();
            if (keyboard?.upArrowKey.isPressed == true || keyboard?.leftArrowKey.isPressed == true) vector = Vector2.up;
            if (keyboard?.downArrowKey.isPressed == true || keyboard?.rightArrowKey.isPressed == true) vector = Vector2.down;
            var direction = Mathf.Max(Mathf.Abs(vector.x), Mathf.Abs(vector.y)) < .55f ? 0 :
                Mathf.Abs(vector.x) > Mathf.Abs(vector.y) ? (vector.x > 0 ? 1 : -1) : (vector.y > 0 ? -1 : 1);
            if (direction == 0) { _menuHeldDirection = 0; return 0; }
            if (_menuHeldDirection != direction)
            { _menuHeldDirection = direction; _menuRepeatAt = Time.unscaledTime + .38f; return direction; }
            if (Time.unscaledTime < _menuRepeatAt) return 0;
            _menuRepeatAt = Time.unscaledTime + .11f;
            return direction;
        }
    }
}
