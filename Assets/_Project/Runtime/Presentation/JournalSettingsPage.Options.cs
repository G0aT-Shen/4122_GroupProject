using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Whisper.Player;

namespace Whisper.Presentation
{
    public sealed partial class JournalSettingsPage
    {
        private readonly List<Action> _optionRefresh = new();
        private readonly List<Button> _tabs = new();
        private RectTransform _displayOptions, _bindingOptions;
        private PlayerBindings _bindings;
        private Button _modeButton, _sizeButton, _keepButton, _revertButton;
        private TextMeshProUGUI _previewLabel, _bindingStatus;
        private bool _padBindings, _preview, _pendingWindow;
        private int _optionPage, _pendingWidth, _pendingHeight, _oldWidth, _oldHeight;
        private FullScreenMode _oldMode;
        private float _previewDeadline;
        public event Action ControlsChanged;
        public int OptionPage => _optionPage;
        public bool Listening => _bindings?.Listening == true;
        public bool PreviewActive => _preview;

        public void AddOptions(PlayerBindings bindings)
        {
            _bindings = bindings;
            _displayOptions = CanvasUi.Rect("DisplayOptions", _spread, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _bindingOptions = CanvasUi.Rect("BindingOptions", _spread, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            foreach (var (caption, page) in new[] { ("声音与辅助", 0), ("显示与文字", 1), ("操作", 2) })
            {
                int target = page;
                var tab = CanvasUi.Button("SettingsTab" + page, _spread, caption, () => SelectOptions(target));
                Box((RectTransform)tab.transform, 842 + page * 172, 122, 160, 42);
                tab.image.color = Burgundy;
                var tabLabel = tab.GetComponentInChildren<TMP_Text>();
                tabLabel.fontSize = 22; tabLabel.enableAutoSizing = true; tabLabel.fontSizeMin = 14; tabLabel.fontSizeMax = 22;
                _tabs.Add(tab);
            }
            _modeButton = Option(_displayOptions, "WindowMode", "窗口模式", 0, () =>
            { _pendingWindow = !DisplayPreferences.Windowed; BeginDisplayPreview(); });
            _sizeButton = Option(_displayOptions, "Resolution", "分辨率", 1, () =>
            {
                var display = Screen.mainWindowDisplayInfo;
                var sizes = DisplayPreferences.AvailableSizes(display.width, display.height);
                int current = Array.FindIndex(sizes, s => s.x == DisplayPreferences.Width && s.y == DisplayPreferences.Height);
                var next = sizes[(current + 1) % sizes.Length];
                _pendingWidth = next.x; _pendingHeight = next.y; _pendingWindow = DisplayPreferences.Windowed; BeginDisplayPreview();
            });
            var cap = Option(_displayOptions, "FrameCap", "帧率上限", 2, () =>
            { int i = Array.IndexOf(DisplayPreferences.FrameCaps, DisplayPreferences.FrameCap); DisplayPreferences.SetFrameCap(DisplayPreferences.FrameCaps[(i + 1) % DisplayPreferences.FrameCaps.Length]); RefreshOptions(); });
            var text = Option(_displayOptions, "TextSize", "正文与字幕", 3, () =>
            { PresentationSettings.SetLargeText(!PresentationSettings.LargeText); RefreshOptions(); });
            _optionRefresh.Add(() => Set(cap, DisplayPreferences.FrameCap < 0 ? "不限" : DisplayPreferences.FrameCap + " FPS"));
            _optionRefresh.Add(() => Set(text, PresentationSettings.LargeText ? "大 · 120%" : "标准 · 100%"));
            _previewLabel = Label("DisplayPreviewStatus", "", 842, 270, 510, 170, 25, Ink);
            _keepButton = CanvasUi.Button("KeepDisplay", _displayOptions, "保留更改", KeepDisplay);
            Box((RectTransform)_keepButton.transform, 842, 460, 240, 60);
            _revertButton = CanvasUi.Button("RevertDisplay", _displayOptions, "还原", RevertDisplay);
            Box((RectTransform)_revertButton.transform, 1100, 460, 240, 60);
            _bindingStatus = Label("BindingStatus", "", 205, 642, 610, 52, 22, Ink);
            var device = CanvasUi.Button("BindingDevice", _bindingOptions, "", () => { _bindings?.Cancel(); _padBindings = !_padBindings; RefreshOptions(); });
            Box((RectTransform)device.transform, 842, 642, 240, 48);
            var reset = CanvasUi.Button("ResetBindings", _bindingOptions, "恢复默认按键", () => _bindings?.ResetDefaults());
            Box((RectTransform)reset.transform, 1100, 642, 250, 48);
            _optionRefresh.Add(() => Set(device, _padBindings ? "手柄" : "键盘"));
            for (int i = 0; i < PlayerBindings.Commands.Length; i++)
            {
                var command = PlayerBindings.Commands[i];
                var button = Option(_bindingOptions, "Rebind-" + command.Replace('/', '-'), PlayerBindings.Captions[i], i, () => _bindings?.Begin(command, _padBindings), true);
                _optionRefresh.Add(() => { Set(button, _bindings?.Display(command, _padBindings) ?? "—"); button.interactable = _bindings?.CanBind(command, _padBindings) == true && !Listening; });
            }
            if (_bindings != null) _bindings.Changed += RefreshOptions;
            PresentationSettings.Changed += RefreshOptions;
            SelectOptions(0);
        }

        private Button Option(RectTransform parent, string name, string caption, int index, Action action, bool compact = false)
        {
            int column = compact ? index / 7 : 0, row = compact ? index % 7 : index;
            float x = column == 0 ? 205 : 842, y = (compact ? 242 : 260) + row * (compact ? 55 : 86);
            var label = CanvasUi.Text(name + "Caption", parent, caption, compact ? 23 : 27, Ink, true);
            Box(label.rectTransform, x, y, 280, compact ? 48 : 70);
            label.enableAutoSizing = true; label.fontSizeMin = 18; label.fontSizeMax = compact ? 23 : 27;
            var button = CanvasUi.Button(name, parent, "", () => { if (!Listening) action(); });
            Box((RectTransform)button.transform, x + 282, y + 6, 225, compact ? 40 : 52);
            button.image.color = new Color32(211, 193, 154, 255);
            var value = button.GetComponentInChildren<TMP_Text>(); value.color = Burgundy;
            value.enableAutoSizing = true; value.fontSizeMin = 17; value.fontSizeMax = 23;
            return button;
        }
        private static void Set(Button button, string text) { var label = button.GetComponentInChildren<TMP_Text>(); if (label.text != text) label.text = text; }
        public void SelectOptions(int page)
        {
            if (Listening) return;
            if (_preview) RevertDisplay();
            _optionPage = page;
            Body.gameObject.SetActive(page == 0);
            _displayOptions.gameObject.SetActive(page == 1); _bindingOptions.gameObject.SetActive(page == 2);
            _spread.Find("SoundHeading").gameObject.SetActive(page == 0);
            _spread.Find("DisplayHeading").gameObject.SetActive(page == 0);
            RefreshOptions(); ControlsChanged?.Invoke();
        }
        private void RefreshOptions()
        {
            if (_modeButton == null) return;
            for (int i = 0; i < _tabs.Count; i++)
            {
                _tabs[i].image.color = i == _optionPage ? Burgundy : new Color32(211,193,154,255);
                _tabs[i].GetComponentInChildren<TMP_Text>().color = i == _optionPage ? CanvasUi.Paper : Ink;
            }
            Set(_modeButton, (_preview ? _pendingWindow : DisplayPreferences.Windowed) ? "窗口" : "无边框全屏");
            Set(_sizeButton, (_preview ? _pendingWidth : DisplayPreferences.Width) + " × " + (_preview ? _pendingHeight : DisplayPreferences.Height));
            _modeButton.interactable = _sizeButton.interactable = !_preview;
            _keepButton.gameObject.SetActive(_preview); _revertButton.gameObject.SetActive(_preview);
            _previewLabel.gameObject.SetActive(_optionPage == 1);
            _bindingStatus.gameObject.SetActive(_optionPage == 2);
            _bindingStatus.text = _bindings?.Status ?? "";
            if (!_preview) _previewLabel.text = "更改画面后请确认，12 秒未确认将自动还原。";
            foreach (var refresh in _optionRefresh) refresh();
        }
        private void BeginDisplayPreview()
        {
            _oldMode = Screen.fullScreenMode; _oldWidth = Screen.width; _oldHeight = Screen.height;
            if (_pendingWidth == 0) { _pendingWidth = DisplayPreferences.Width; _pendingHeight = DisplayPreferences.Height; }
            _preview = true; _previewDeadline = Time.unscaledTime + 12;
            DisplayPreferences.Preview(_pendingWindow, _pendingWidth, _pendingHeight); RefreshOptions(); ControlsChanged?.Invoke();
        }
        public void KeepDisplay()
        {
            if (!_preview) return;
            DisplayPreferences.Commit(_pendingWindow, _pendingWidth, _pendingHeight); _preview = false; _pendingWidth = 0;
            RefreshOptions(); ControlsChanged?.Invoke();
        }
        public void RevertDisplay()
        {
            if (!_preview) return;
            _preview = false; _pendingWidth = 0;
            if (!Application.isEditor) Screen.SetResolution(_oldWidth, _oldHeight, _oldMode);
            RefreshOptions(); ControlsChanged?.Invoke();
        }
        public bool BackWithinOptions()
        {
            if (Listening) { _bindings.Cancel(); return true; }
            if (_preview) { RevertDisplay(); return true; }
            if (_optionPage != 0) { SelectOptions(0); return true; }
            return false;
        }
        private void Update()
        {
            if (_preview && Time.unscaledTime >= _previewDeadline) RevertDisplay();
            else if (_preview) _previewLabel.text = "保留画面更改？" + Mathf.CeilToInt(_previewDeadline - Time.unscaledTime) + " 秒后还原";
        }
        private void OnDisable() { _bindings?.Cancel(); RevertDisplay(); }
        private void OnDestroy() { if (_bindings != null) _bindings.Changed -= RefreshOptions; PresentationSettings.Changed -= RefreshOptions; }
    }
}
