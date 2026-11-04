using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Whisper.Presentation
{
    public readonly struct HomeFacilityAction
    {
        public readonly string Label;
        public readonly Action Execute;
        public readonly bool Enabled;
        public HomeFacilityAction(string label, Action execute, bool enabled = true)
        { Label = label; Execute = execute; Enabled = enabled; }
    }

    /// <summary>Shared, scrollable Canvas surface for real home facilities.</summary>
    public sealed class HomeCanvasPanel : MonoBehaviour
    {
        private RectTransform _shade, _panel, _content;
        private UnityEngine.UI.Image _backdrop, _headerIcon;
        private TextMeshProUGUI _title, _summary, _message;
        private UnityEngine.UI.ScrollRect _scroll;
        private readonly List<UnityEngine.UI.Button> _buttons = new();
        private UnityEngine.UI.Button _close;
        private int _generation, _focused;
        private bool _built;
        private CanvasPanelTransition _transition;
        public bool IsOpen => _shade != null && _shade.gameObject.activeSelf;
        public bool TargetVisible => _transition != null && _transition.TargetVisible;
        public bool IsTransitioning => _transition != null && _transition.IsTransitioning;
        public bool IsClosing => _transition != null && _transition.IsClosing;
        public bool CanInteract => _transition != null && _transition.CanInteract;
        public event Action Closed;
        public event Action Shown;
        public RectTransform Root => _shade;
        public IReadOnlyList<UnityEngine.UI.Button> Buttons => _buttons;
        public UnityEngine.UI.Button CloseButton => _close;
        public bool ExternalNavigation { get; set; }

        public void Initialize(Action close, int sortingOrder = 250)
        {
            if (_built) return;
            _built = true;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var shade = CanvasUi.Image("HomeFacilityShade", transform, new Color(.01f, .02f, .03f, .78f));
            shade.raycastTarget = true;
            _backdrop = shade;
            _shade = shade.rectTransform;
            var panel = CanvasUi.Image("HomeFacilityPanel", _shade, CanvasUi.Ink);
            _panel = panel.rectTransform;
            CanvasUi.Place(_panel, new Vector2(.12f, .08f), new Vector2(.88f, .92f), Vector2.zero, Vector2.zero);
            var rule = CanvasUi.Image("TopRule", panel.transform, CanvasUi.Brass);
            CanvasUi.Place(rule.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -3), Vector2.zero);
            _title = CanvasUi.Text("Title", panel.transform, "", 39, CanvasUi.Paper, true);
            TopRect(_title.rectTransform, new Vector2(36, -86), new Vector2(-36, -20));
            _headerIcon = CanvasUi.Image("HeaderIcon", panel.transform, Color.white);
            CanvasUi.Place(_headerIcon.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(36, -84), new Vector2(100, -20));
            _headerIcon.enabled = false;
            _summary = CanvasUi.Text("Summary", panel.transform, "", 23, CanvasUi.Muted);
            _summary.alignment = TextAlignmentOptions.TopLeft;
            TopRect(_summary.rectTransform, new Vector2(36, -165), new Vector2(-36, -91));
            _message = CanvasUi.Text("Result", panel.transform, "", 22, CanvasUi.Brass);
            TopRect(_message.rectTransform, new Vector2(36, -208), new Vector2(-36, -165));

            var scrollRoot = CanvasUi.Rect("FacilityScroll", panel.transform, Vector2.zero, Vector2.one,
                new Vector2(36, 105), new Vector2(-36, -218));
            var viewport = CanvasUi.Image("Viewport", scrollRoot, Color.white);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            _content = CanvasUi.Rect("Content", viewport.transform, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
            _content.pivot = new Vector2(.5f, 1);
            var layout = _content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 16;
            layout.padding = new RectOffset(0, 8, 2, 10);
            layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            _content.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>().verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            _scroll = scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            _scroll.viewport = viewport.rectTransform; _scroll.content = _content;
            _scroll.horizontal = false; _scroll.scrollSensitivity = 40;
            _scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            _close = CanvasUi.Button("CloseFacility", panel.transform, "Esc  /  返回“家”", close);
            CanvasUi.Place((RectTransform)_close.transform, Vector2.zero, new Vector2(.31f, 0), new Vector2(36, 28), new Vector2(0, 82));
            var hint = CanvasUi.Text("NavigationHint", panel.transform, "滚轮翻阅 · ↑ ↓ 切换 · Enter 确认", 21, CanvasUi.Muted);
            hint.alignment = TextAlignmentOptions.Right;
            CanvasUi.Place(hint.rectTransform, new Vector2(.35f, 0), new Vector2(1, 0), new Vector2(10, 28), new Vector2(-36, 82));
            _transition = CanvasPanelTransition.Attach(_shade, _panel);
            _transition.SetVisible(false, immediate: true);
            _transition.Hidden += () => Closed?.Invoke();
            _transition.Shown += () => Shown?.Invoke();
            CanvasPanelFocusRelay.Bind(_close, () => FocusButton(_close));
        }

        public void Begin(string title, string summary, string message, bool preserveScroll, bool dockside = false)
        {
            CanvasUi.Place(_panel, new Vector2(dockside ? .025f : .12f, .08f),
                new Vector2(dockside ? .43f : .88f, .92f), Vector2.zero, Vector2.zero);
            _transition.RebaseLayout();
            var shadeColor = _backdrop.color;
            shadeColor.a = dockside ? .15f : .78f;
            _backdrop.color = shadeColor;
            _generation++;
            _buttons.Clear();
            if (!preserveScroll) _focused = -1;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            for (var i = _content.childCount - 1; i >= 0; i--)
            {
                var child = _content.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            _title.text = title;
            SetHeaderIcon(null);
            _summary.text = summary;
            _message.text = message ?? "";
            _transition.SetVisible(true);
            if (!preserveScroll) { _scroll.StopMovement(); _content.anchoredPosition = Vector2.zero; }
        }

        public void Section(string title, string body, params HomeFacilityAction[] actions)
            => SectionWithIcon(null, title, body, actions);

        public void SetHeaderIcon(Sprite icon)
        {
            ContentIconCatalog.Apply(_headerIcon, icon);
            if (_title != null)
                TopRect(_title.rectTransform, new Vector2(icon != null ? 116 : 36, -86), new Vector2(-36, -20));
        }

        public void SectionWithIcon(Sprite icon, string title, string body, params HomeFacilityAction[] actions)
        {
            var panel = CanvasUi.Image("FacilityEntry", _content, new Color32(27, 38, 44, 255));
            var layout = panel.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 20, 20); layout.spacing = 13;
            layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            if (!string.IsNullOrEmpty(title))
            {
                Transform headingParent = panel.transform;
                if (icon != null)
                {
                    var headingRow = CanvasUi.Rect("EntryHeading", panel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    headingRow.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 72;
                    var headingLayout = headingRow.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                    headingLayout.spacing = 18;
                    headingLayout.childControlWidth = headingLayout.childControlHeight = true;
                    headingLayout.childForceExpandWidth = false;
                    headingLayout.childForceExpandHeight = true;
                    var image = CanvasUi.Image("EntryIcon", headingRow, Color.white);
                    ContentIconCatalog.Apply(image, icon);
                    var imageLayout = image.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
                    imageLayout.minWidth = imageLayout.preferredWidth = 72;
                    imageLayout.minHeight = imageLayout.preferredHeight = 72;
                    headingParent = headingRow;
                }
                var heading = CanvasUi.Text("EntryTitle", headingParent, title, 29, CanvasUi.Paper, true);
                heading.alignment = icon != null ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.TopLeft;
                if (icon != null) heading.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
            }
            if (!string.IsNullOrEmpty(body))
            {
                var text = CanvasUi.Text("EntryBody", panel.transform, body, 24, CanvasUi.Muted);
                text.alignment = TextAlignmentOptions.TopLeft;
                text.lineSpacing = 7;
            }
            if (actions == null || actions.Length == 0) return;
            var row = CanvasUi.Rect("Actions", panel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 58;
            var horizontal = row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            horizontal.spacing = 14; horizontal.childControlWidth = horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = horizontal.childForceExpandHeight = true;
            var generation = _generation;
            foreach (var action in actions)
            {
                var captured = action;
                var button = CanvasUi.Button("FacilityAction", row, action.Label, () =>
                { if (generation == _generation && CanInteract && captured.Enabled) captured.Execute?.Invoke(); });
                button.interactable = action.Enabled;
                _buttons.Add(button);
                if (!ExternalNavigation) CanvasPanelFocusRelay.Bind(button, () => FocusButton(button));
            }
        }

        public void MoveFocus(int direction)
        {
            if (!CanInteract) return;
            var count = _buttons.Count + 1;
            for (var step = 0; step < count; step++)
            {
                if (_focused < 0 && direction < 0) _focused = 0;
                _focused = (_focused + direction + count) % count;
                var button = FocusControl(_focused);
                if (!button.interactable) continue;
                EventSystem.current?.SetSelectedGameObject(button.gameObject);
                Canvas.ForceUpdateCanvases();
                var target = (RectTransform)button.transform;
                if (!target.IsChildOf(_content)) return;
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_scroll.viewport, target);
                var viewport = _scroll.viewport.rect;
                var delta = bounds.min.y < viewport.yMin ? viewport.yMin - bounds.min.y :
                    bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y : 0;
                _content.anchoredPosition += new Vector2(0, delta);
                return;
            }
        }

        private void LateUpdate()
        {
            if (ExternalNavigation || !CanInteract) return;
            if (_focused < 0 || _focused > _buttons.Count) MoveFocus(1);
            else if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                if (FocusControl(_focused).interactable) EventSystem.current.SetSelectedGameObject(FocusControl(_focused).gameObject);
                else MoveFocus(1);
            }
            PaintFocus();
        }

        public void SubmitFocused()
        {
            if (CanInteract && _focused >= 0 && _focused <= _buttons.Count && FocusControl(_focused).interactable)
                FocusControl(_focused).onClick.Invoke();
        }

        public void Close() => Close(false);

        public void Close(bool immediate)
        {
            _generation++;
            _transition?.SetVisible(false, immediate);
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private UnityEngine.UI.Button FocusControl(int index) => index == _buttons.Count ? _close : _buttons[index];

        private void FocusButton(UnityEngine.UI.Button button)
        {
            if (ExternalNavigation || !CanInteract || !button.IsInteractable()) return;
            int index = button == _close ? _buttons.Count : _buttons.IndexOf(button);
            if (index < 0) return;
            _focused = index;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != button.gameObject)
                EventSystem.current.SetSelectedGameObject(button.gameObject);
            PaintFocus();
        }

        private void PaintFocus()
        {
            if (ExternalNavigation) return;
            for (int i = 0; i <= _buttons.Count; i++)
            {
                var button = FocusControl(i);
                var outline = button.GetComponent<UnityEngine.UI.Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = CanvasUi.Brass; outline.effectDistance = new Vector2(3, -3);
                outline.useGraphicAlpha = false; outline.enabled = CanInteract && i == _focused;
            }
        }

        public void SetCloseLabel(string value)
        { if (_close != null) _close.GetComponentInChildren<TMP_Text>().text = value ?? ""; }

        public void ScrollTo(RectTransform target)
        {
            if (!IsOpen || target == null || !target.IsChildOf(_content)) return;
            Canvas.ForceUpdateCanvases();
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_scroll.viewport, target);
            var viewport = _scroll.viewport.rect;
            var delta = bounds.min.y < viewport.yMin ? viewport.yMin - bounds.min.y :
                bounds.max.y > viewport.yMax ? viewport.yMax - bounds.max.y : 0;
            _content.anchoredPosition += new Vector2(0, delta);
        }

        public void ScrollBy(float delta)
        {
            if (!IsOpen) return;
            Canvas.ForceUpdateCanvases();
            var maximum = Mathf.Max(0, _content.rect.height - _scroll.viewport.rect.height);
            var point = _content.anchoredPosition;
            point.y = Mathf.Clamp(point.y + delta, 0, maximum);
            _content.anchoredPosition = point;
        }

        private static void TopRect(RectTransform rect, Vector2 lower, Vector2 upper)
            => CanvasUi.Place(rect, new Vector2(0, 1), Vector2.one, lower, upper);
    }
}
