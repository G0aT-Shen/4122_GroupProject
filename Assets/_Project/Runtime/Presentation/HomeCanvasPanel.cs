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
        private RectTransform _shade, _panel, _content, _scrollRoot;
        private TextMeshProUGUI _eyebrow, _navigationHint;
        private UnityEngine.UI.Image _compass;
        private bool _sidePage, _compactPage;
        private Sprite _compassSprite;
        private UnityEngine.UI.Image _backdrop, _headerIcon;
        private TextMeshProUGUI _title, _summary, _message;
        private UnityEngine.UI.ScrollRect _scroll;
        private readonly List<UnityEngine.UI.Button> _buttons = new();
        private UnityEngine.UI.Button _close;
        private int _generation, _focused;
        private bool _built;
        public bool IsOpen => _shade != null && _shade.gameObject.activeSelf;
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
            HarborBrass.Frame(panel);
            _compass = HarborBrass.Compass(panel.transform);
            _compassSprite = _compass.sprite;
            CanvasUi.Place(_compass.rectTransform, Vector2.up, Vector2.up, new Vector2(38, -83), new Vector2(78, -43));
            _eyebrow = CanvasUi.Text("Location", panel.transform, "", 24, HarborBrass.Gold, true);
            TopRect(_eyebrow.rectTransform, new Vector2(96, -88), new Vector2(-34, -39));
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
            _scrollRoot = scrollRoot;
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
            _navigationHint = hint;
            hint.alignment = TextAlignmentOptions.Right;
            CanvasUi.Place(hint.rectTransform, new Vector2(.35f, 0), new Vector2(1, 0), new Vector2(10, 28), new Vector2(-36, 82));
            _shade.gameObject.SetActive(false);
        }

        public void Begin(string title, string summary, string message, bool preserveScroll, bool dockside = false)
        {
            _compactPage = false;
            _sidePage = !ExternalNavigation || dockside;
            _compass.gameObject.SetActive(false);
            _eyebrow.gameObject.SetActive(false);
            _navigationHint.gameObject.SetActive(!_sidePage);
            _summary.gameObject.SetActive(!string.IsNullOrEmpty(summary));
            _message.gameObject.SetActive(!string.IsNullOrEmpty(message));
            HarborBrass.Size(_title, 44, 32);
            HarborBrass.ButtonFace(_close);
            HarborBrass.Size(_close.GetComponentInChildren<TMP_Text>(), 29, 17);
            CanvasUi.Place((RectTransform)_close.transform, Vector2.zero, new Vector2(_sidePage ? .70f : .35f, 0), new Vector2(36, 25), new Vector2(0, 84));
            var contentTop = string.IsNullOrEmpty(summary) ? 99 : 180;
            if (!string.IsNullOrEmpty(message)) contentTop += 76;
            TopRect(_message.rectTransform, new Vector2(36, -contentTop + 4), new Vector2(-36, -contentTop + 76));
            CanvasUi.Place(_scrollRoot, Vector2.zero, Vector2.one, new Vector2(36, 102), new Vector2(-36, -contentTop));
            LayoutPanel();
            var shadeColor = _backdrop.color;
            shadeColor.a = _sidePage ? .27f : .68f;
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
            _shade.gameObject.SetActive(true);
            FitSummary();
            if (!preserveScroll) { _scroll.StopMovement(); _content.anchoredPosition = Vector2.zero; }
        }

        private void OnRectTransformDimensionsChange() { LayoutPanel(); FitSummary(); }

        private void FitSummary()
        {
            if (_summary == null || _scrollRoot == null || _compactPage || string.IsNullOrEmpty(_summary.text)) return;
            float width = Mathf.Max(1, _panel.rect.width - 72);
            float height = Mathf.Max(74, _summary.GetPreferredValues(GameLocalization.Translate(_summary.text), width, float.PositiveInfinity).y + 5);
            TopRect(_summary.rectTransform, new Vector2(36, -91 - height), new Vector2(-36, -91));
            float contentTop = 106 + height + (string.IsNullOrEmpty(_message.text) ? 0 : 76);
            TopRect(_message.rectTransform, new Vector2(36, -contentTop + 4), new Vector2(-36, -contentTop + 76));
            _scrollRoot.offsetMax = new Vector2(-36, -contentTop);
        }

        private void LayoutPanel()
        {
            if (_panel == null || _shade == null) return;
            if (!_sidePage)
            {
                CanvasUi.Place(_panel, new Vector2(.12f, .08f), new Vector2(.88f, .92f), Vector2.zero, Vector2.zero);
                return;
            }
            var size = _shade.rect.size;
            var inset = Mathf.Clamp(size.x * .027f, 24, 60);
            var width = Mathf.Clamp(size.x * (_compactPage ? .32f : .43f),
                _compactPage ? 535 : 680, _compactPage ? 640 : 860);
            width = Mathf.Min(width, size.x - inset * 2);
            var height = Mathf.Min(size.y * .90f, _compactPage ? 810 : 970);
            var bottom = (size.y - height) * .5f;
            CanvasUi.Place(_panel, Vector2.zero, Vector2.zero, new Vector2(inset, bottom),
                new Vector2(inset + width, bottom + height));
        }

        internal void BeginSide(string title, string location, string message = "", bool preserveScroll = false)
        {
            Begin(title, "", message, preserveScroll);
            _compactPage = _sidePage = true;
            LayoutPanel();
            _navigationHint.gameObject.SetActive(false);
            _compass.sprite = _compassSprite;
            CanvasUi.Place(_compass.rectTransform, Vector2.up, Vector2.up, new Vector2(38, -83), new Vector2(78, -43));
            TopRect(_eyebrow.rectTransform, new Vector2(96, -88), new Vector2(-34, -39));
            _compass.gameObject.SetActive(true);
            _eyebrow.gameObject.SetActive(true);
            _eyebrow.text = location;
            _backdrop.color = new Color(.025f, .055f, .063f, .28f);
            TopRect(_title.rectTransform, new Vector2(38, -187), new Vector2(-35, -102));
            HarborBrass.Size(_title, 56, 39);
            var hasMessage = !string.IsNullOrEmpty(message);
            TopRect(_message.rectTransform, new Vector2(38, -257), new Vector2(-35, -184));
            CanvasUi.Place(_scrollRoot, Vector2.zero, Vector2.one, new Vector2(38, 104),
                new Vector2(-36, hasMessage ? -264 : -210));
            CanvasUi.Place((RectTransform)_close.transform, Vector2.zero, Vector2.zero, new Vector2(38, 26), new Vector2(275, 80));
            HarborBrass.Size(_close.GetComponentInChildren<TMP_Text>(), 26, 17);
            _close.image.color = new Color32(36, 51, 52, 255);
        }

        internal void SetSideIcon(Sprite icon)
        {
            if (icon == null) return;
            _compass.sprite = icon;
            CanvasUi.Place(_compass.rectTransform, new Vector2(1, 1), Vector2.one,
                new Vector2(-139, -170), new Vector2(-42, -32));
            TopRect(_title.rectTransform, new Vector2(38, -187), new Vector2(-150, -102));
            TopRect(_eyebrow.rectTransform, new Vector2(38, -88), new Vector2(-155, -39));
        }

        internal UnityEngine.UI.Button AddSideAction(string label, Action execute, bool enabled = true)
        {
            var generation = _generation;
            var button = CanvasUi.Button("FacilityAction", _content, label, () =>
            {
                if (enabled && IsOpen && generation == _generation) execute();
            });
            HarborBrass.ButtonFace(button);
            button.interactable = enabled;
            var face = button.GetComponentInChildren<TMP_Text>();
            face.alignment = TextAlignmentOptions.MidlineLeft;
            CanvasUi.Place(face.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 4), new Vector2(-12, -4));
            button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 64;
            _buttons.Add(button);
            return button;
        }

        internal void AddRule()
        {
            var rule = CanvasUi.Image("BrassRule", _content, new Color32(115, 107, 85, 255));
            rule.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 2;
        }

        internal void AddStat(string label, string value)
        {
            var row = CanvasUi.Rect("LedgerRow", _content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 40;
            var name = CanvasUi.Text("Name", row, label, 26, HarborBrass.Quiet);
            HarborBrass.Size(name, 26, 22);
            CanvasUi.Place(name.rectTransform, Vector2.zero, new Vector2(.64f, 1), new Vector2(2, 0), Vector2.zero);
            var amount = CanvasUi.Text("Value", row, value, 28, HarborBrass.Ivory, true);
            amount.alignment = TextAlignmentOptions.MidlineRight;
            HarborBrass.Size(amount, 28, 22);
            CanvasUi.Place(amount.rectTransform, new Vector2(.64f, 0), Vector2.one, Vector2.zero, new Vector2(-3, 0));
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
            var stacked = _sidePage && actions.Length > 1;
            row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().preferredHeight = stacked ? actions.Length * 64 - 8 : 58;
            UnityEngine.UI.HorizontalOrVerticalLayoutGroup group = stacked
                ? row.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>()
                : row.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            group.spacing = 8;
            group.childControlWidth = group.childControlHeight = true;
            group.childForceExpandWidth = group.childForceExpandHeight = true;
            var generation = _generation;
            foreach (var action in actions)
            {
                var captured = action;
                var button = CanvasUi.Button("FacilityAction", row, action.Label, () =>
                { if (generation == _generation && IsOpen && captured.Enabled) captured.Execute?.Invoke(); });
                HarborBrass.ButtonFace(button);
                button.interactable = action.Enabled;
                _buttons.Add(button);
            }
        }

        public void MoveFocus(int direction)
        {
            if (!IsOpen) return;
            var count = _buttons.Count;
            if (count == 0) { EventSystem.current?.SetSelectedGameObject(_close.gameObject); return; }
            for (var step = 0; step < count; step++)
            {
                if (_focused < 0 && direction < 0) _focused = 0;
                _focused = (_focused + direction + count) % count;
                var button = _buttons[_focused];
                if (!button.interactable) continue;
                EventSystem.current?.SetSelectedGameObject(button.gameObject);
                Canvas.ForceUpdateCanvases();
                var target = (RectTransform)button.transform;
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
            if (ExternalNavigation) return;
            if (IsOpen && (_focused < 0 || _focused >= _buttons.Count)) MoveFocus(1);
            else if (IsOpen && _buttons.Count > 0 && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                if (_buttons[_focused].interactable) EventSystem.current.SetSelectedGameObject(_buttons[_focused].gameObject);
                else MoveFocus(1);
            }
        }

        public void SubmitFocused()
        {
            if (_focused >= 0 && _focused < _buttons.Count && _buttons[_focused].interactable)
                _buttons[_focused].onClick.Invoke();
        }

        public void Close()
        {
            _generation++;
            if (_shade != null) _shade.gameObject.SetActive(false);
            EventSystem.current?.SetSelectedGameObject(null);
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
