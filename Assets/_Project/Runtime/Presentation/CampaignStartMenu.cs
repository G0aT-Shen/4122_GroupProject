using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Whisper.Levels;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>A title menu over the already prepared home. It never creates or resets a profile.</summary>
    [DefaultExecutionOrder(-210)]
    public sealed class CampaignStartMenu : MonoBehaviour
    {
        private enum Page { Main, Settings, Quit }
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyWindowsStartupDisplay()
        {
            DisplayPreferences.ApplyFrameCap();
            // Unity restores the previous window size before loading the first scene.
            foreach (string argument in Environment.GetCommandLineArgs())
                if (argument.StartsWith("-screen-", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "-popupwindow", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(argument, "-batchmode", StringComparison.OrdinalIgnoreCase))
                    return;

            DisplayPreferences.Preview(DisplayPreferences.Windowed, DisplayPreferences.Width, DisplayPreferences.Height);
        }
#endif
        private DrownedPortCampaign _campaign;
        private RectTransform _root, _main, _settings, _quit;
        private JournalSettingsPage _journalSettings;
        private RectTransform _folio;
        private TextMeshProUGUI _journalHint, _panelHint, _englishByline;
        private readonly List<GameObject> _ribbons = new();
        private static readonly Color JournalInk = new Color32(47, 51, 45, 255);
        private static readonly Color SealInk = new Color32(129, 48, 40, 255);
        private CanvasGroup _inputGroup;
        private TextMeshProUGUI _hint, _quitMessage;
        private readonly List<UnityEngine.UI.Selectable> _focus = new();
        private readonly List<UnityEngine.UI.Outline> _outlines = new();
        private readonly List<Action> _settingsRefreshers = new();
        private Page _page;
        private int _focused, _openedFrame, _lastCommandFrame = -1;
        private bool _released, _navigationReleased, _focusVisible = true, _ownsLock, _openingInputBlocked;
        private int _heldDirection;
        private float _nextNavigationAt;

        public bool IsOpen => isActiveAndEnabled && _root != null && _root.gameObject.activeInHierarchy;
        public bool SettingsOpen => IsOpen && _page == Page.Settings;
        public bool ExitConfirmationOpen => IsOpen && _page == Page.Quit;
        public RectTransform Root => _root;
        public CampaignOpeningSequence Opening { get; private set; }
        public UnityEngine.UI.Button StartButton { get; private set; }
        public UnityEngine.UI.Button SettingsButton { get; private set; }
        public UnityEngine.UI.Button LanguageButton { get; private set; }
        public UnityEngine.UI.Button SavesButton { get; private set; }
        public UnityEngine.UI.Button QuitButton { get; private set; }

        public static CampaignStartMenu Install(DrownedPortCampaign campaign)
        {
            if (campaign == null || !NarrativeRuntimeOptions.Enabled || !NarrativeRuntimeOptions.ShowStartMenu ||
                campaign.Narrative == null || !campaign.InHome)
                return null;
            var existing = campaign.GetComponentInChildren<CampaignStartMenu>(true);
            if (existing != null) return existing;
            var owner = new GameObject("Campaign Start Menu Canvas", typeof(RectTransform));
            owner.SetActive(false);
            owner.transform.SetParent(campaign.transform, false);
            var menu = owner.AddComponent<CampaignStartMenu>();
            menu._campaign = campaign;
            menu.Build();
            owner.SetActive(true);
            menu.ShowPage(Page.Main);
            campaign.SetPresentationMenu(true);
            menu._ownsLock = true;
            campaign.ConsumePresentationInput();
            menu.Opening = CampaignOpeningSequence.Install(campaign, menu);
            return menu;
        }

        private void Build()
        {
            if (EventSystem.current == null && FindFirstObjectByType<EventSystem>() == null)
                new GameObject("Campaign Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var background = CanvasUi.Image("StartMenuBackdrop", transform, new Color32(8, 17, 24, 253));
            background.raycastTarget = true;
            _root = background.rectTransform;
            _inputGroup = _root.gameObject.AddComponent<CanvasGroup>();
            _main = CanvasUi.Rect("MainMenu", _root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _folio = CanvasUi.Rect("JournalSpread", _main, Vector2.one * .5f, Vector2.one * .5f,
                new Vector2(-800, -450), new Vector2(800, 450));
            CanvasUi.Artwork("InvestigatorDesk", _folio, "JournalDesk", Color.white);
            FitJournal();
            JournalText("Signature", "N. E. Ward", 210, 144, 350, 65, 24).fontStyle = FontStyles.Italic;
            JournalText("Title", "雾港低语", 207, 236, 518, 142, 80);
            _englishByline = JournalText("EnglishTitle", "Whisper of the Drowned Port", 215, 358, 500, 51, 24);
            _englishByline.fontStyle = FontStyles.Italic;
            var caption = JournalText("PhotoCaption", "雾港外 · 检疫站", 868, 465, 450, 65, 23);
            caption.rectTransform.localRotation = Quaternion.Euler(0, 0, -4);
            JournalText("SketchCaption", "父亲的钟楼手稿", 848, 618, 225, 50, 23);
            var state = _campaign.Narrative.Progress.State;
            var continuing = !string.IsNullOrEmpty(state.LastRunId) || state.SettledRunIds.Count > 0;
            StartButton = MainButton("EnterHome", continuing ? "继续" : "开始游戏", 465, EnterHome);
            SettingsButton = MainButton("Settings", "设置", 526, OpenSettings);
            SavesButton = MainButton("ManageSaves", "存档管理", 587, () => _campaign.Narrative.Saves.Open());
            QuitButton = MainButton("QuitGame", "退出游戏", 648, OpenExitConfirmation);
            _journalHint = JournalText("JournalInputHint", "↑ ↓ 选择 · Enter 确认", 215, 706, 507, 64, 21);
            _panelHint = CanvasUi.Text("InputHint", _root, "↑ ↓ 选择 · Enter 确认", 22, CanvasUi.Muted);
            CanvasUi.Place(_panelHint.rectTransform, new Vector2(.12f, .06f), new Vector2(.9f, .11f), Vector2.zero, Vector2.zero);

            _journalSettings = JournalSettingsPage.Create("SettingsPage", _root, "设置");
            _settings = (RectTransform)_journalSettings.transform;
            var body = _journalSettings.Body;
            AddVolume(body, 0, "MasterVolume", "主音量", () => PresentationSettings.MasterVolume, PresentationSettings.SetMasterVolume);
            AddVolume(body, 1, "MusicVolume", "音乐", () => PresentationSettings.MusicVolume, PresentationSettings.SetMusicVolume);
            AddVolume(body, 2, "EffectsVolume", "音效", () => PresentationSettings.EffectsVolume, PresentationSettings.SetEffectsVolume);
            AddVolume(body, 3, "AmbienceVolume", "环境", () => PresentationSettings.AmbienceVolume, PresentationSettings.SetAmbienceVolume);
            AddVolume(body, 4, "VoiceVolume", "神明与对白", () => PresentationSettings.VoiceVolume, PresentationSettings.SetVoiceVolume);
            AddBoolean(body, 5, "ScreenShake", "镜头震动", () => PresentationSettings.ScreenShake, PresentationSettings.SetScreenShake);
            AddBoolean(body, 6, "ReducedMotion", "减少动态效果", () => CombatEffects.ReducedMotion, CombatEffects.SetReducedMotion);
            var intensityRow = SettingsRow(body, 7, "SanIntensityRow", "理智干扰强度");
            var intensity = CanvasUi.Button("SanIntensity", intensityRow, "", () => Invoke(() =>
                PresentationSettings.SetSanIntensity((SanEffectIntensity)(((int)PresentationSettings.SanIntensity + 1) % 3))));
            CanvasUi.Place((RectTransform)intensity.transform, new Vector2(.52f, 0), Vector2.one, new Vector2(0, 7), new Vector2(0, -7));
            _settingsRefreshers.Add(() => intensity.GetComponentInChildren<TMP_Text>(true).text = PresentationSettings.SanIntensity switch
            { SanEffectIntensity.Off => "关闭", SanEffectIntensity.Low => "低", _ => "中" });
            var languageRow = SettingsRow(body, 8, "LanguageRow", "语言 / Language");
            LanguageButton = CanvasUi.Button("Language", languageRow, "", () => Invoke(() =>
                PresentationSettings.SetLanguage(GameLocalization.IsEnglish ? GameLanguage.SimplifiedChinese : GameLanguage.English)));
            CanvasUi.Place((RectTransform)LanguageButton.transform, new Vector2(.52f, 0), Vector2.one, new Vector2(0, 7), new Vector2(0, -7));
            _settingsRefreshers.Add(() => LanguageButton.GetComponentInChildren<TMP_Text>(true).text = GameLocalization.LanguageName);
            _journalSettings.StyleRows();
            _journalSettings.AddOptions(_campaign.PlayerInput?.Bindings);
            _journalSettings.ControlsChanged += () => { if (SettingsOpen) ShowPage(Page.Settings); };
            var back = CanvasUi.Button("BackToTitle", _settings, "返回", () => Invoke(ReturnToMain));
            _journalSettings.PlaceBack(back);

            _quit = Panel("QuitConfirmation", "退出游戏");
            _quitMessage = CanvasUi.Text("Question", _quit, "确定退出游戏？", 32, CanvasUi.Paper);
            CanvasUi.Place(_quitMessage.rectTransform, new Vector2(.08f, .45f), new Vector2(.92f, .7f), Vector2.zero, Vector2.zero);
            var stay = CanvasUi.Button("Stay", _quit, "返回", () => Invoke(ReturnToMain));
            CanvasUi.Place((RectTransform)stay.transform, new Vector2(.08f, .15f), new Vector2(.47f, .32f), Vector2.zero, Vector2.zero);
            var exit = CanvasUi.Button("ConfirmExit", _quit, "确定退出", () => Invoke(ConfirmExit));
            CanvasUi.Place((RectTransform)exit.transform, new Vector2(.53f, .15f), new Vector2(.92f, .32f), Vector2.zero, Vector2.zero);
            PresentationSettings.Changed += RefreshSettings;
            RefreshSettings();
        }

        private UnityEngine.UI.Button MainButton(string name, string label, float y, Action action)
        {
            var button = CanvasUi.Button(name, _folio, label, () => Invoke(action));
            JournalPlace((RectTransform)button.transform, 191, y - 28, 467, 56);
            var text = button.GetComponentInChildren<TMP_Text>();
            text.font = CanvasUi.Font(true);
            text.fontSize = 30;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            CanvasUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(48, 0), Vector2.zero);
            button.image.color = Color.clear;
            button.targetGraphic = text;
            var colors = button.colors;
            colors.normalColor = colors.disabledColor = JournalInk;
            colors.highlightedColor = colors.selectedColor = colors.pressedColor = SealInk;
            button.colors = colors;
            text.color = Color.white;
            var ribbon = CanvasUi.Image("Ribbon", button.transform, SealInk);
            CanvasUi.Place(ribbon.rectTransform, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(7, -17), new Vector2(20, 17));
            _ribbons.Add(ribbon.gameObject);
            return button;
        }

        private static void JournalPlace(RectTransform rect, float x, float y, float width, float height)
        {
            CanvasUi.Place(rect, Vector2.up, Vector2.up, new Vector2(x, -y-height), new Vector2(x+width, -y));
        }

        private TextMeshProUGUI JournalText(string name, string value, float x, float y, float width, float height, float size)
        {
            var label = CanvasUi.Text(name, _folio, value, size, JournalInk, true);
            JournalPlace(label.rectTransform, x, y, width, height);
            label.enableAutoSizing = true;
            label.fontSizeMin = size * .56f;
            label.fontSizeMax = size;
            return label;
        }

        private void FitJournal()
        {
            if (_folio == null) return;
            var bounds = ((RectTransform)transform).rect;
            _folio.localScale = Vector3.one * Mathf.Min(bounds.width / 1600f, bounds.height / 900f);
        }

        private void OnRectTransformDimensionsChange() => FitJournal();

        private RectTransform Panel(string name, string title)
        {
            var panel = CanvasUi.Image(name, _root, CanvasUi.Ink).rectTransform;
            var settings = name == "SettingsPage";
            CanvasUi.Place(panel, new Vector2(settings ? .2f : .3f, settings ? .12f : .3f),
                new Vector2(settings ? .8f : .7f, settings ? .9f : .72f), Vector2.zero, Vector2.zero);
            var heading = CanvasUi.Text("Title", panel, title, 42, CanvasUi.Paper, true);
            CanvasUi.Place(heading.rectTransform, new Vector2(0, .84f), Vector2.one, new Vector2(50, 0), new Vector2(-50, -20));
            var rule = CanvasUi.Image("HeadingRule", panel, CanvasUi.Brass);
            CanvasUi.Place(rule.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -3), Vector2.zero);
            return panel;
        }

        private static RectTransform SettingsRow(Transform parent, int index, string name, string title)
        {
            var row = CanvasUi.Rect(name, parent, new Vector2(0, 1 - (index + 1) / 9f), new Vector2(1, 1 - index / 9f), Vector2.zero, Vector2.zero);
            var label = CanvasUi.Text("Label", row, title, 25, CanvasUi.Paper);
            CanvasUi.Place(label.rectTransform, Vector2.zero, new Vector2(.48f, 1), Vector2.zero, new Vector2(-16, 0));
            return row;
        }

        private void AddVolume(Transform parent, int index, string name, string title, Func<float> read, Action<float> write)
        {
            var row = SettingsRow(parent, index, name + "Row", title);
            var value = CanvasUi.Text("Value", row, "", 23, CanvasUi.Brass);
            value.alignment = TextAlignmentOptions.Right;
            CanvasUi.Place(value.rectTransform, new Vector2(.9f, 0), Vector2.one, Vector2.zero, Vector2.zero);
            var track = CanvasUi.Image("Track", row, new Color32(47, 62, 67, 255));
            CanvasUi.Place(track.rectTransform, new Vector2(.52f, .5f), new Vector2(.85f, .5f), new Vector2(0, -4), new Vector2(0, 4));
            var hit = CanvasUi.Image(name, row, Color.clear);
            hit.raycastTarget = true;
            CanvasUi.Place(hit.rectTransform, new Vector2(.5f, 0), new Vector2(.88f, 1), Vector2.zero, Vector2.zero);
            var slider = hit.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var fill = CanvasUi.Image("Fill", track.transform, CanvasUi.Brass);
            var handle = CanvasUi.Image("Handle", track.transform, CanvasUi.Paper);
            handle.rectTransform.sizeDelta = new Vector2(16, 28);
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            slider.minValue = 0; slider.maxValue = 1;
            slider.onValueChanged.AddListener(v => { if (IsOpen && _released) write(v); });
            _settingsRefreshers.Add(() =>
            {
                slider.SetValueWithoutNotify(read());
                value.text = Mathf.RoundToInt(read() * 100) + "%";
            });
        }

        private void AddBoolean(Transform parent, int index, string name, string title, Func<bool> read, Action<bool> write)
        {
            var row = SettingsRow(parent, index, name + "Row", title);
            var button = CanvasUi.Button(name, row, "", () => Invoke(() => { write(!read()); RefreshSettings(); }));
            CanvasUi.Place((RectTransform)button.transform, new Vector2(.52f, 0), Vector2.one, new Vector2(0, 7), new Vector2(0, -7));
            _settingsRefreshers.Add(() => button.GetComponentInChildren<TMP_Text>(true).text = read() ? "开启" : "关闭");
        }

        private void RefreshSettings()
        {
            _englishByline.gameObject.SetActive(!GameLocalization.IsEnglish);
            foreach (var refresh in _settingsRefreshers) refresh();
        }

        public void EnterHome()
        {
            if (!IsOpen || _campaign == null || !_campaign.InHome) return;
            if (Opening != null && Opening.TryBeginGameplay()) return;
            CompleteEnterHome();
        }

        internal void CompleteEnterHome()
        {
            if (_campaign == null || !_campaign.InHome) return;
            PresentationSettings.Save();
            _root.gameObject.SetActive(false);
            ReleaseLock();
            EventSystem.current?.SetSelectedGameObject(null);
            _campaign.ConsumePresentationInput();
            _campaign.RefreshNarrativeControls();
        }

        internal void SetOpeningPresentation(bool visible, float alpha, bool allowInput)
        {
            var rearm = _openingInputBlocked && allowInput;
            _openingInputBlocked = !allowInput;
            _root.gameObject.SetActive(visible);
            _root.GetComponent<UnityEngine.UI.Image>().color = Color.black;
            _inputGroup.alpha = alpha;
            _inputGroup.blocksRaycasts = visible && allowInput;
            _inputGroup.interactable = false;
            if (rearm) { _released = false; _openedFrame = Time.frameCount; }
        }

        internal bool ReturnFromGameplay()
        {
            if (IsOpen || _campaign.Narrative == null) return false;
            if (!_campaign.InHome) _campaign.Narrative.ReturnHome();
            if (!_campaign.InHome) return false; // A failed settlement must keep the run available for retry.
            PresentationSettings.Save();
            _root.gameObject.SetActive(true);
            _inputGroup.alpha = 1;
            _inputGroup.blocksRaycasts = true;
            _openingInputBlocked = false;
            _focusVisible = true;
            StartButton.GetComponentInChildren<TMP_Text>().text = "继续";
            ShowPage(Page.Main);
            _ownsLock = true;
            _campaign.SetPresentationMenu(true);
            return true;
        }

        public void OpenSettings() { if (IsOpen) ShowPage(Page.Settings); }
        public void OpenExitConfirmation() { if (IsOpen) ShowPage(Page.Quit); }
        public void ReturnToMain() { if (IsOpen) { PresentationSettings.Save(); ShowPage(Page.Main); } }

        private void ConfirmExit()
        {
            PresentationSettings.Save();
            // Never terminate an editor play session from a runtime game menu.
            if (Application.isEditor) { ReturnToMain(); return; }
            Application.Quit();
        }

        private void ShowPage(Page page)
        {
            _page = page;
            _main.gameObject.SetActive(page == Page.Main);
            _settings.gameObject.SetActive(page == Page.Settings);
            _quit.gameObject.SetActive(page == Page.Quit);
            _panelHint.gameObject.SetActive(page == Page.Quit);
            _hint = page == Page.Settings ? _journalSettings.Hint : page == Page.Main ? _journalHint : _panelHint;
            _focus.Clear(); _outlines.Clear();
            var panel = page == Page.Main ? _main : page == Page.Settings ? _settings : _quit;
            foreach (var control in panel.GetComponentsInChildren<UnityEngine.UI.Selectable>())
            {
                if (!control.interactable) continue;
                _focus.Add(control);
                if (page == Page.Main) continue;
                var focusObject = control.targetGraphic != null ? control.targetGraphic.gameObject : control.gameObject;
                var outline = focusObject.GetComponent<UnityEngine.UI.Outline>() ?? focusObject.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = CanvasUi.Brass; outline.effectDistance = new Vector2(2, -2);
                outline.useGraphicAlpha = false;
                _outlines.Add(outline);
            }
            _focused = 0;
            _openedFrame = Time.frameCount;
            _released = _navigationReleased = false;
            _heldDirection = 0;
            _inputGroup.interactable = false;
            EventSystem.current?.SetSelectedGameObject(null);
            _campaign.ConsumePresentationInput();
            _hint.text = page == Page.Settings
                ? "↑ ↓ 选择 · ← → 调整 · Enter 确认 · Esc 返回" : "↑ ↓ 选择 · Enter 确认";
            PaintFocus();
        }

        private void Invoke(Action action)
        {
            if (!IsOpen || !_released || Time.frameCount <= _openedFrame || _lastCommandFrame == Time.frameCount) return;
            _lastCommandFrame = Time.frameCount;
            action?.Invoke();
            _campaign.ConsumePresentationInput();
        }

        private void Update()
        {
            if (!IsOpen || _campaign == null) return;
            if (_campaign.Narrative.Saves?.IsOpen == true) return;
            _campaign.ConsumePresentationInput();
            if (!_campaign.PresentationMenuOpen) _campaign.SetPresentationMenu(true);
            if (_campaign.PlayerInput?.Bindings?.CapturingInput == true) return;
            if (_openingInputBlocked) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            EventSystem.current?.SetSelectedGameObject(null);
            var held = (keyboard?.enterKey.isPressed ?? false) || (keyboard?.numpadEnterKey.isPressed ?? false) ||
                (keyboard?.spaceKey.isPressed ?? false) || (keyboard?.eKey.isPressed ?? false) ||
                (pad?.buttonSouth.isPressed ?? false) || (Mouse.current?.leftButton.isPressed ?? false);
            if (!held && Time.frameCount > _openedFrame) _released = true;
            _inputGroup.interactable = _released;
            var vector = pad == null ? Vector2.zero : pad.dpad.ReadValue();
            if (vector.sqrMagnitude < .1f && pad != null) vector = pad.leftStick.ReadValue();
            if (keyboard?.upArrowKey.isPressed == true || keyboard?.wKey.isPressed == true) vector = Vector2.up;
            if (keyboard?.downArrowKey.isPressed == true || keyboard?.sKey.isPressed == true) vector = Vector2.down;
            if (keyboard?.leftArrowKey.isPressed == true || keyboard?.aKey.isPressed == true) vector = Vector2.left;
            if (keyboard?.rightArrowKey.isPressed == true || keyboard?.dKey.isPressed == true) vector = Vector2.right;
            var direction = Mathf.Max(Mathf.Abs(vector.x), Mathf.Abs(vector.y)) < .55f ? 0 :
                Mathf.Abs(vector.x) > Mathf.Abs(vector.y) ? (vector.x > 0 ? 2 : -2) : (vector.y > 0 ? -1 : 1);
            if (direction == 0) { _navigationReleased = true; _heldDirection = 0; }
            if (_navigationReleased && direction != 0 && _focus.Count > 0 &&
                (direction != _heldDirection || Time.unscaledTime >= _nextNavigationAt))
            {
                _focusVisible = true;
                _nextNavigationAt = Time.unscaledTime + (direction != _heldDirection ? .38f : .11f);
                _heldDirection = direction;
                if (Mathf.Abs(direction) == 2 && _focus[_focused] is UnityEngine.UI.Slider slider)
                    slider.value = Mathf.Clamp01(slider.value + (direction > 0 ? .05f : -.05f));
                else _focused = (_focused + (direction > 0 ? 1 : -1) + _focus.Count) % _focus.Count;
            }
            var gamepad = pad != null && (vector.sqrMagnitude > .1f || pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame);
            if (gamepad) _hint.text = _page == Page.Settings ? "方向键 / 左摇杆 选择 · ← → 调整 · A 确认 · B 返回" : "方向键 / 左摇杆 选择 · A 确认";
            if ((keyboard?.anyKey.wasPressedThisFrame ?? false)) _hint.text = _page == Page.Settings
                ? "↑ ↓ 选择 · ← → 调整 · Enter 确认 · Esc 返回" : "↑ ↓ 选择 · Enter 确认";
            if ((Mouse.current?.delta.ReadValue().sqrMagnitude ?? 0) > 1) _focusVisible = false;
            PaintFocus();
            var confirm = (keyboard?.enterKey.wasPressedThisFrame ?? false) || (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) ||
                (keyboard?.spaceKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (_released && confirm && _focus.Count > 0 && _focus[_focused] is UnityEngine.UI.Button button && button.IsInteractable())
                button.onClick.Invoke();
            var cancel = (keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false);
            if (cancel && _page != Page.Main)
            { if (_page != Page.Settings || !_journalSettings.BackWithinOptions()) Invoke(ReturnToMain); }
        }

        private void PaintFocus()
        {
            if (_page == Page.Main)
            {
                for (var i = 0; i < _ribbons.Count; i++)
                {
                    var selected = _focusVisible ? i == _focused : Mouse.current != null &&
                        RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_focus[i].transform, Mouse.current.position.ReadValue());
                    if (selected && !_focusVisible) _focused = i;
                    if (_ribbons[i].activeSelf != selected) _ribbons[i].SetActive(selected);
                }
            }
            else for (var i = 0; i < _outlines.Count; i++) _outlines[i].enabled = _focusVisible && i == _focused;
        }

        private void LateUpdate()
        { if (IsOpen && _campaign?.PlayerInput != null) _campaign.PlayerInput.PointerBlocked = true; }

        private void ReleaseLock()
        {
            if (!_ownsLock || _campaign == null) return;
            _ownsLock = false;
            _campaign.SetPresentationMenu(false);
        }

        private void OnDisable()
        {
            if (_root != null) _root.gameObject.SetActive(false);
            ReleaseLock();
        }
        private void OnDestroy()
        { PresentationSettings.Changed -= RefreshSettings; ReleaseLock(); }
    }
}
