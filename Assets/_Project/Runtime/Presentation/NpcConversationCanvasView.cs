using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Whisper.Presentation
{
    /// <summary>A portrait and a single spoken line before an existing home information page.</summary>
    public sealed class NpcConversationCanvasView : MonoBehaviour
    {
        public const float InputHandoffDuration = .18f;
        private RectTransform _root, _safeArea;
        private UnityEngine.UI.Image _portrait;
        private TextMeshProUGUI _speaker, _dialogue;
        private UnityEngine.UI.Button _continue, _back, _topic;
        private UnityEngine.UI.Outline[] _focus;
        private Action _advance, _cancel, _ask;
        private int _openedFrame, _lastCommandFrame = -1, _focused;
        private bool _confirmReleased, _directionHeld;
        private float _acceptAt;

        public bool IsOpen => _root != null && _root.gameObject.activeSelf;
        public RectTransform Root => _root;
        public UnityEngine.UI.Image Portrait => _portrait;
        public TMP_Text SpeakerText => _speaker;
        public TMP_Text DialogueText => _dialogue;
        public UnityEngine.UI.Button ContinueButton => _continue;
        public UnityEngine.UI.Button BackButton => _back;
        public UnityEngine.UI.Button TopicButton => _topic;

        public static NpcConversationCanvasView Create(Transform canvas)
        {
            var root = CanvasUi.Rect("NpcConversation", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var view = root.gameObject.AddComponent<NpcConversationCanvasView>();
            view.Build(root);
            return view;
        }

        private void Build(RectTransform root)
        {
            _root = root;
            var shade = root.gameObject.AddComponent<UnityEngine.UI.Image>();
            shade.color = new Color(.01f, .02f, .03f, .72f);
            shade.raycastTarget = true;
            _safeArea = CanvasUi.Rect("NpcSafeArea", root, Vector2.zero, Vector2.one,
                new Vector2(32, 28), new Vector2(-32, -28));
            _portrait = CanvasUi.Image("NpcPortrait", _safeArea, Color.white);
            _portrait.preserveAspect = true;
            CanvasUi.Place(_portrait.rectTransform, new Vector2(.025f, .025f), new Vector2(.47f, .96f), Vector2.zero, Vector2.zero);
            var panel = CanvasUi.Image("NpcDialoguePanel", _safeArea, CanvasUi.Ink);
            CanvasUi.Place(panel.rectTransform, new Vector2(.47f, .13f), new Vector2(.97f, .56f), Vector2.zero, Vector2.zero);
            var rule = CanvasUi.Image("NpcDialogueRule", panel.transform, CanvasUi.Brass);
            CanvasUi.Place(rule.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -3), Vector2.zero);
            _speaker = CanvasUi.Text("NpcSpeaker", panel.transform, "", 39, CanvasUi.Brass, true);
            CanvasUi.Place(_speaker.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(34, -88), new Vector2(-34, -20));
            _dialogue = CanvasUi.Text("NpcDialogue", panel.transform, "", 31, CanvasUi.Paper);
            _dialogue.alignment = TextAlignmentOptions.TopLeft;
            _dialogue.lineSpacing = 8;
            CanvasUi.Place(_dialogue.rectTransform, Vector2.zero, Vector2.one, new Vector2(34, 126), new Vector2(-34, -100));
            _continue = CanvasUi.Button("NpcContinue", panel.transform, "查看详情", TryAdvance);
            CanvasUi.Place((RectTransform)_continue.transform, Vector2.zero, new Vector2(.65f, 0), new Vector2(34, 30), new Vector2(-8, 96));
            _back = CanvasUi.Button("NpcBack", panel.transform, "返回", TryCancel);
            CanvasUi.Place((RectTransform)_back.transform, new Vector2(.65f, 0), new Vector2(1, 0), new Vector2(8, 30), new Vector2(-34, 96));
            _topic = CanvasUi.Button("NpcEvidenceTopic", panel.transform, "询问医师记录", TryAsk);
            CanvasUi.Place((RectTransform)_topic.transform, Vector2.zero, new Vector2(1, 0), new Vector2(34, 108), new Vector2(-34, 170));
            var hint = CanvasUi.Text("NpcInputHint", _safeArea, "Enter / E / A 继续  ·  Esc / B 返回", 23, CanvasUi.Muted);
            hint.alignment = TextAlignmentOptions.Right;
            CanvasUi.Place(hint.rectTransform, new Vector2(.47f, .045f), new Vector2(.97f, .115f), Vector2.zero, Vector2.zero);
            _focus = new[] { Outline(_continue), Outline(_back), Outline(_topic) };
            Dismiss();
        }

        private static UnityEngine.UI.Outline Outline(UnityEngine.UI.Button button)
        {
            var outline = button.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = CanvasUi.Brass;
            outline.effectDistance = new Vector2(3, -3);
            outline.useGraphicAlpha = false;
            return outline;
        }

        public void Show(Sprite portrait, string speaker, string dialogue, string continueLabel, Action advance, Action cancel, Action ask = null)
        {
            _portrait.sprite = portrait;
            _speaker.text = speaker ?? "";
            _dialogue.text = dialogue ?? "";
            _continue.GetComponentInChildren<TMP_Text>().text = continueLabel ?? "查看详情";
            _advance = advance; _cancel = cancel;
            _ask = ask;
            _topic.gameObject.SetActive(ask != null);
            _dialogue.rectTransform.offsetMin = new Vector2(34, ask != null ? 188 : 126);
            _openedFrame = Time.frameCount;
            _acceptAt = Time.unscaledTime + InputHandoffDuration;
            _confirmReleased = false;
            _directionHeld = true;
            _focused = 0;
            _root.gameObject.SetActive(true);
            EventSystem.current?.SetSelectedGameObject(null);
            PaintFocus();
            ApplySafeArea();
        }

        public bool HandleInput(Keyboard keyboard)
        {
            if (!IsOpen) return false;
            EventSystem.current?.SetSelectedGameObject(null);
            var pad = Gamepad.current;
            var held = (keyboard?.enterKey.isPressed ?? false) || (keyboard?.numpadEnterKey.isPressed ?? false) ||
                (keyboard?.eKey.isPressed ?? false) || (keyboard?.spaceKey.isPressed ?? false) || (pad?.buttonSouth.isPressed ?? false);
            if (!held && Time.frameCount > _openedFrame) _confirmReleased = true;
            if (Time.frameCount <= _openedFrame) return true;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false))
            { TryCancel(); return true; }
            var direction = pad?.dpad.ReadValue() ?? Vector2.zero;
            if (direction.sqrMagnitude < .1f && pad != null) direction = pad.leftStick.ReadValue();
            if (keyboard?.upArrowKey.isPressed == true) direction = Vector2.up;
            if (keyboard?.downArrowKey.isPressed == true) direction = Vector2.down;
            if (keyboard?.leftArrowKey.isPressed == true) direction = Vector2.left;
            if (keyboard?.rightArrowKey.isPressed == true) direction = Vector2.right;
            if (direction.sqrMagnitude < .1f) _directionHeld = false;
            else if (!_directionHeld && direction.sqrMagnitude > .36f)
            {
                _directionHeld = true;
                if (_topic.gameObject.activeSelf)
                {
                    if (Mathf.Abs(direction.y) >= Mathf.Abs(direction.x)) _focused = direction.y > 0 ? 2 : 0;
                    else _focused = direction.x > 0 ? 1 : 0;
                }
                else _focused = (_focused + 1) % 2;
                PaintFocus();
            }
            var submit = (keyboard?.enterKey.wasPressedThisFrame ?? false) || (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) ||
                (keyboard?.eKey.wasPressedThisFrame ?? false) || (keyboard?.spaceKey.wasPressedThisFrame ?? false) ||
                (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (submit && _confirmReleased)
            { if (_focused == 0) TryAdvance(); else if (_focused == 1) TryCancel(); else TryAsk(); }
            return true;
        }

        private bool CanCommand() => IsOpen && Time.frameCount > _openedFrame &&
            _lastCommandFrame != Time.frameCount && Time.unscaledTime >= _acceptAt;

        private void TryAdvance()
        {
            if (!CanCommand() || !_confirmReleased) return;
            _lastCommandFrame = Time.frameCount;
            var callback = _advance;
            Dismiss();
            callback?.Invoke();
        }

        private void TryCancel()
        {
            if (!CanCommand()) return;
            _lastCommandFrame = Time.frameCount;
            var callback = _cancel;
            Dismiss();
            callback?.Invoke();
        }

        private void TryAsk()
        {
            if (!CanCommand() || !_confirmReleased || _ask == null) return;
            _lastCommandFrame = Time.frameCount;
            var callback = _ask;
            Dismiss();
            callback.Invoke();
        }

        public void Dismiss()
        {
            _advance = _cancel = _ask = null;
            _confirmReleased = false;
            EventSystem.current?.SetSelectedGameObject(null);
            if (_root != null) _root.gameObject.SetActive(false);
        }

        private void PaintFocus()
        {
            for (var i = 0; i < _focus.Length; i++) _focus[i].enabled = i == _focused;
        }

        private void LateUpdate() { if (IsOpen) ApplySafeArea(); }
        private void ApplySafeArea()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var safe = Screen.safeArea;
            _safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            _safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        }
    }
}
