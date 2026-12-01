using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Whisper.Blessings;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Canvas presentation; campaign and blessing services continue to own gameplay state.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed partial class CampaignHudController : MonoBehaviour
    {
        public const string ResourcePath = "UI/CampaignHud";
        private enum Menu { None, Settings, Owned, ReturnToTitle }
        private DrownedPortCampaign _campaign;
        private Canvas _canvas;
        private CanvasGroup _visibility;
        private UnityEngine.UI.GraphicRaycaster _raycaster;
        private RectTransform _root, _safeArea, _shade, _modalPanel, _modalBody, _settings, _statsPanel;
        private UnityEngine.UI.Image _tint, _healthBar, _sanBar;
        private readonly List<UnityEngine.UI.Image> _sanEdges = new();
        private readonly List<UnityEngine.UI.Image> _heldGodIcons = new();
        private JournalSettingsPage _journalSettings;
        private UnityEngine.UI.Button _returnToTitle;
        private bool _returnSaveFailed;
        private RectTransform _returnDialog;
        private TextMeshProUGUI _returnRoom, _returnError;
        private RectTransform _actions, _guidePanel;
        private TextMeshProUGUI _combatNotice, _shieldStatus;
        private AbilityBadge _mistBadge, _sacrificeBadge;
        private TextMeshProUGUI _sanCaption;
        private readonly List<TextMeshProUGUI> _godNames = new();
        private TextMeshProUGUI _room, _health, _san, _held, _hint, _notice, _status, _modalTitle, _godWhisper, _controlsHint;
        private UnityEngine.UI.Button _cancel, _openOwned;
        private readonly BlessingUiBinding _binding = new();
        private readonly List<RaycastResult> _pointerHits = new();
        private readonly List<Action> _settingRefreshers = new();
        private PointerEventData _pointer;
        private EventSystem _pointerSystem;
        private CampaignAudio _audio;
        private SanDisplayModel _sanModel;
        private bool _statsDirty = true, _viewBuilt;
        private Menu _menu;
        private object _renderedOffer;
        private string _renderedNode;
        private bool _renderedChoice, _renderedEnd, _dirty = true;
        private int _lastCommandFrame = -1;
        private float _modalBottomReserve;
        public bool Ready { get; private set; }
        public RectTransform Root => _root;
        public BlessingUiBinding Binding => _binding;

        partial void InitializeBlessingView();
        partial void RefreshBlessingView(bool allowed);
        partial void HideBlessingView();
        partial void OnBlessingInput();

        public static CampaignHudController Install(DrownedPortCampaign campaign)
        {
            if (campaign == null) return null;
            var existing = campaign.GetComponentInChildren<CampaignHudController>(true);
            if (existing != null) return existing;
            var owner = new GameObject("Campaign Canvas", typeof(RectTransform));
            owner.SetActive(false);
            owner.transform.SetParent(campaign.transform, false);
            var controller = owner.AddComponent<CampaignHudController>();
            controller._campaign = campaign;
            controller._audio = owner.AddComponent<CampaignAudio>();
            owner.SetActive(true);
            return controller;
        }

        private void OnEnable() => TryInitialize();
        private void TryInitialize()
        {
            if (Ready || _campaign == null || _campaign.PlayerHealth == null || _campaign.PlayerSan == null) return;
            EnsureEventSystem();
            if (!_viewBuilt) BuildView();
            _canvas.enabled = true;
            _binding.Changed += MarkDirty;
            _campaign.RunStarted += RunStarted;
            if (_campaign.Narrative != null) _campaign.Narrative.Progress.Changed += MarkDirty;
            _sanModel = new SanDisplayModel(_campaign.PlayerSan);
            _sanModel.Changed += StatsChanged;
            _campaign.PlayerHealth.Changed += HealthChanged;
            PresentationSettings.Changed += SettingsChanged;
            _audio.enabled = true;
            _audio.Bind(_campaign.Blessings);
            PresentationSettings.Apply();
            _binding.Bind(_campaign.Blessings);
            Ready = true;
            _dirty = _statsDirty = true;
            Refresh();
        }

        private static void EnsureEventSystem()
        {
            var system = EventSystem.current;
            if (system == null) system = FindAnyObjectByType<EventSystem>();
            if (system == null)
            {
                new GameObject("Campaign EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                return;
            }
            if (system.GetComponent<InputSystemUIInputModule>() != null) return;
            foreach (var legacy in system.GetComponents<StandaloneInputModule>()) legacy.enabled = false;
            system.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        private void BuildView()
        {
            _root = (RectTransform)transform;
            _canvas = gameObject.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            _raycaster = gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            _visibility = gameObject.AddComponent<CanvasGroup>();
            _tint = CanvasUi.Image("sanTint", _root, Color.clear);
            AddSanEdge(new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(26, 0));
            AddSanEdge(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-26, 0), Vector2.zero);
            AddSanEdge(new Vector2(0, 1), Vector2.one, new Vector2(0, -22), Vector2.zero);
            AddSanEdge(Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, 22));
            _safeArea = CanvasUi.Rect("safeHud", _root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var wash = new Color32(9, 19, 24, 230);
            _statsPanel = CanvasUi.Artwork("statsPanel", _safeArea, "HudWash", wash).rectTransform;
            Place(_statsPanel, Vector2.up, Vector2.up, new Vector2(18, -164), new Vector2(526, -16));
            var portrait = CanvasUi.Artwork("InvestigatorMedallion", _statsPanel, "HudMedallion", Color.white);
            Place(portrait.rectTransform, Vector2.up, Vector2.up, new Vector2(10, -132), new Vector2(134, -8));
            LabelAt("healthCaption", _statsPanel, "生命", 24, CanvasUi.Paper, new Vector2(146, -51), new Vector2(-165, -10), true);
            _health = LabelAt("healthValue", _statsPanel, "", 23, CanvasUi.Paper, new Vector2(271, -51), new Vector2(-53, -10));
            _health.alignment = TextAlignmentOptions.MidlineRight;
            _healthBar = Bar("healthBar", _statsPanel, new Vector2(146, -64), new Vector2(-53, -54), new Color32(195, 100, 85, 255));
            _sanCaption = LabelAt("sanCaption", _statsPanel, "", 21, CanvasUi.Paper, new Vector2(146, -106), new Vector2(-155, -72), true);
            _san = LabelAt("sanValue", _statsPanel, "", 22, CanvasUi.Paper, new Vector2(290, -106), new Vector2(-53, -72));
            _san.alignment = TextAlignmentOptions.MidlineRight;
            _sanBar = Bar("sanBar", _statsPanel, new Vector2(146, -120), new Vector2(-53, -111), new Color32(111, 169, 169, 255));

            var heading = CanvasUi.Image("RoomHeading", _safeArea, new Color32(10, 19, 25, 201)).rectTransform;
            Place(heading, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-230, -125), new Vector2(230, -16));
            _room = LabelAt("roomName", heading, "", 33, CanvasUi.Paper, new Vector2(6, -58), new Vector2(-6, 0), true);
            _room.alignment = TextAlignmentOptions.Center;
            _status = LabelAt("combatStatus", heading, "", 20, CanvasUi.Muted, new Vector2(6, -106), new Vector2(-6, -52));
            _status.alignment = TextAlignmentOptions.Center;
            _status.enableAutoSizing = true;
            _status.fontSizeMin = 16;
            _status.fontSizeMax = 20;
            var settingsButton = CanvasUi.Button("openSettings", _safeArea, "Esc  /  设置", OpenSettings);
            _settingsButton = settingsButton;
            Place((RectTransform)settingsButton.transform, Vector2.one, Vector2.one, new Vector2(-238, -82), new Vector2(-28, -28));
            _openOwned = CanvasUi.Button("openOwned", _safeArea, "已获赐福", OpenOwned);
            Place((RectTransform)_openOwned.transform, Vector2.one, Vector2.one, new Vector2(-464, -82), new Vector2(-254, -28));
            _held = CanvasUi.Text("heldGods", _safeArea, "", 21, CanvasUi.Paper);
            _held.alignment = TextAlignmentOptions.TopRight;
            Place(_held.rectTransform, Vector2.one, Vector2.one, new Vector2(-420, -142), new Vector2(-28, -86));
            for (var i = 0; i < 3; i++)
            {
                // Leave the archive shortcut its own column at the far right.
                var mount = CanvasUi.Image("EmblemMount" + i, _held.transform, new Color32(10, 21, 28, 238));
                var icon = CanvasUi.Image("HeldDeity" + i, mount.transform, Color.white);
                Place(icon.rectTransform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(-45, -91), new Vector2(45, -1));
                var name = CanvasUi.Text("GodName", mount.transform, "", 19, CanvasUi.Paper, true);
                name.alignment = TextAlignmentOptions.Center;
                name.enableAutoSizing = true;
                name.fontSizeMin = 14;
                name.fontSizeMax = 19;
                mount.gameObject.SetActive(false);
                _heldGodIcons.Add(icon);
                _godNames.Add(name);
            }
            LayoutEmblems();
            _actions = CanvasUi.Artwork("CombatActions", _safeArea, "HudWash", wash).rectTransform;
            Place(_actions, Vector2.zero, Vector2.zero, new Vector2(25, 20), new Vector2(1020, 77));
            BuildCombatReadouts();
            _guidePanel = CanvasUi.Artwork("bottomPanel", _safeArea, "HudWash", wash).rectTransform;
            Place(_guidePanel, Vector2.zero, new Vector2(.73f, 0), new Vector2(25, 83), new Vector2(0, 177));
            _hint = LabelAt("interactionHint", _guidePanel, "", 24, CanvasUi.Paper, new Vector2(18, -45), new Vector2(-16, -5));
            _notice = LabelAt("notice", _guidePanel, "", 21, CanvasUi.Brass, new Vector2(18, -90), new Vector2(-16, -44));
            _controlsHint = LabelAt("controlsHint", _guidePanel, "", 19, CanvasUi.Muted, new Vector2(18, -132), new Vector2(-16, -87));
            _godWhisper = CanvasUi.Text("godWhisper", _safeArea, "", 25, CanvasUi.Paper, true);
            _godWhisper.alignment = TextAlignmentOptions.BottomLeft;
            Place(_godWhisper.rectTransform, Vector2.zero, new Vector2(.73f, 0), new Vector2(43, 203), new Vector2(-16, 277));
            _combatNotice = CanvasUi.Text("combatNotice", _safeArea, "", 24, HarborBrass.Ivory);
            _combatNotice.alignment = TextAlignmentOptions.Center;
            Place(_combatNotice.rectTransform, new Vector2(.2f, .82f), new Vector2(.8f, .82f), new Vector2(0, -36), new Vector2(0, 12));
            _shieldStatus = CanvasUi.Text("shieldStatus", _statsPanel, "", 19, HarborBrass.Gold);
            Place(_shieldStatus.rectTransform, Vector2.up, Vector2.one, new Vector2(239, -148), new Vector2(-28, -121));
            _mistBadge = new AbilityBadge(_safeArea, "mistAction", "sun_break_mist", "破雾", ActivateMist);
            _sacrificeBadge = new AbilityBadge(_safeArea, "sacrificeAction", "maw_sacrifice", "献祭", ActivateSacrifice);
            BuildModal();
            InitializeBlessingView();
            _viewBuilt = true;
        }

        private void LayoutEmblems()
        {
            var english = GameLocalization.IsEnglish;
            for (var i = 0; i < _godNames.Count; i++)
            {
                var name = _godNames[i].rectTransform;
                var right = -206 - i * 117;
                Place((RectTransform)name.parent, Vector2.one, Vector2.one,
                    new Vector2(right - 111, english ? -175 : -147), new Vector2(right, -22));
                Place(name, Vector2.zero, new Vector2(1, 0), new Vector2(2, 1), new Vector2(-2, english ? 60 : 34));
            }
        }

        private void AddSanEdge(Vector2 min, Vector2 max, Vector2 lower, Vector2 upper)
        {
            var edge = CanvasUi.Image("SanEdge", _tint.transform, Color.clear);
            Place(edge.rectTransform, min, max, lower, upper);
            _sanEdges.Add(edge);
        }
        private static void Place(RectTransform rect, Vector2 min, Vector2 max, Vector2 lower, Vector2 upper)
            => CanvasUi.Place(rect, min, max, lower, upper);
        private static TextMeshProUGUI LabelAt(string name, Transform parent, string text, float size, Color color, Vector2 lower, Vector2 upper, bool title = false)
        {
            var label = CanvasUi.Text(name, parent, text, size, color, title);
            Place(label.rectTransform, new Vector2(0, 1), Vector2.one, lower, upper);
            return label;
        }
        private static UnityEngine.UI.Image Bar(string name, Transform parent, Vector2 lower, Vector2 upper, Color color)
        {
            var back = CanvasUi.Image(name, parent, new Color32(5, 11, 15, 255));
            Place(back.rectTransform, new Vector2(0, 1), Vector2.one, lower, upper);
            return CanvasUi.Image("Fill", back.transform, color);
        }

        private void BuildModal()
        {
            var shade = CanvasUi.Image("modalShade", _root, new Color(.01f, .025f, .04f, .76f));
            shade.raycastTarget = true;
            _shade = shade.rectTransform;
            var panel = CanvasUi.Image("modalPanel", _shade, CanvasUi.Ink);
            _modalPanel = panel.rectTransform;
            Place(_modalPanel, new Vector2(.18f, .12f), new Vector2(.82f, .88f), Vector2.zero, Vector2.zero);
            var trim = CanvasUi.Image("TopTrim", _modalPanel, CanvasUi.Brass);
            Place(trim.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(0, -3), Vector2.zero);
            _modalTitle = LabelAt("modalTitle", _modalPanel, "", 38, CanvasUi.Paper, new Vector2(38, -95), new Vector2(-38, -21), true);
            var scrollRoot = CanvasUi.Rect("modalScroll", _modalPanel, Vector2.zero, Vector2.one, new Vector2(38, 104), new Vector2(-38, -112));
            var viewport = CanvasUi.Image("Viewport", scrollRoot, Color.white);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
            _modalBody = CanvasUi.Rect("modalBody", viewport.transform, new Vector2(0, 1), Vector2.one, Vector2.zero, Vector2.zero);
            _modalBody.pivot = new Vector2(.5f, 1);
            var layout = _modalBody.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.spacing = 14;
            layout.padding = new RectOffset(0, 10, 2, 12);
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fitter = _modalBody.gameObject.AddComponent<UnityEngine.UI.ContentSizeFitter>();
            fitter.verticalFit = UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            _modalScroll = scroll;
            scroll.viewport = viewport.rectTransform;
            scroll.content = _modalBody;
            scroll.horizontal = false;
            scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
            _journalSettings = JournalSettingsPage.Create("settingsBody", _shade, "暂停与设置");
            _settings = (RectTransform)_journalSettings.transform;
            SetupSettings();
            _journalSettings.StyleRows();
            _journalSettings.AddOptions(_campaign.PlayerInput?.Bindings);
            _journalSettings.ControlsChanged += () => { ClearModalFocus(); _dirty = true; };
            _returnToTitle = _journalSettings.AddReturnToTitle(() =>
            {
                if (_menu != Menu.Settings || _campaign.StartMenu == null || !Command()) return;
                if (_campaign.InHome) { ReturnToTitle(); return; }
                _returnSaveFailed = false;
                _menu = Menu.ReturnToTitle;
                _dirty = true;
            });
            BuildReturnDialog();
            _cancel = CanvasUi.Button("modalCancel", _modalPanel, "Esc  /  返回", CancelModal);
            Place((RectTransform)_cancel.transform, Vector2.zero, new Vector2(1, 0), new Vector2(38, 28), new Vector2(-38, 82));
            Show(_shade, false);
        }

        private void BuildReturnDialog()
        {
            var plate = CanvasUi.Image("ReturnConfirmation", _shade, Color.white);
            HarborBrass.Frame(plate);
            _returnDialog = plate.rectTransform;
            var compass = HarborBrass.Compass(_returnDialog);
            Place(compass.rectTransform, Vector2.one, Vector2.one, new Vector2(-90, -85), new Vector2(-37, -32));
            _returnRoom = LabelAt("Location", _returnDialog, "", 25, HarborBrass.Gold,
                new Vector2(48, -86), new Vector2(-111, -34), true);
            var heading = LabelAt("Title", _returnDialog, "返回主菜单？", 47, HarborBrass.Ivory,
                new Vector2(46, -173), new Vector2(-38, -93), true);
            HarborBrass.Size(heading, 47, 34);
            var rule = CanvasUi.Image("BrassRule", _returnDialog, CanvasUi.Brass);
            Place(rule.rectTransform, Vector2.up, Vector2.one, new Vector2(48, -182), new Vector2(-48, -180));
            var body = CanvasUi.Text("Consequences", _returnDialog,
                "已获得的神谕残页与深潜残渣将入账。\n本局的房间进度和赐福将清除。", 29, HarborBrass.Ivory);
            body.alignment = TextAlignmentOptions.TopLeft;
            Place(body.rectTransform, Vector2.up, Vector2.one, new Vector2(48, -314), new Vector2(-48, -207));
            HarborBrass.Size(body, 29, 24);
            _returnError = LabelAt("SaveError", _returnDialog, "进度暂未写入，请保留游戏并稍后重试。", 25,
                HarborBrass.Gold, new Vector2(48, -397), new Vector2(-48, -310));
            HarborBrass.Size(_returnError, 25, 22);
            var stay = CanvasUi.Button("modalCancel", _returnDialog, "继续本局", () =>
            {
                if (_menu != Menu.ReturnToTitle || !Command()) return;
                _menu = Menu.None;
                _campaign.SetPresentationMenu(false);
                PresentationSettings.Save();
                _dirty = true;
            });
            HarborBrass.ButtonFace(stay, true);
            Place((RectTransform)stay.transform, Vector2.zero, new Vector2(.5f, 0), new Vector2(48, 35), new Vector2(-10, 107));
            var leave = CanvasUi.Button("Choice", _returnDialog, "结束并返回", () =>
            { if (_menu == Menu.ReturnToTitle && Command()) ReturnToTitle(); });
            HarborBrass.ButtonFace(leave);
            Place((RectTransform)leave.transform, new Vector2(.5f, 0), Vector2.right, new Vector2(10, 35), new Vector2(-48, 107));
            Show(_returnDialog, false);
        }

        private void OnDisable()
        {
            Ready = false;
            ReleaseDefeatImage();
            if (_canvas != null) _canvas.enabled = false;
            HideBlessingView();
            if (_campaign != null)
            {
                _campaign.RunStarted -= RunStarted;
                if (_campaign.Narrative != null) _campaign.Narrative.Progress.Changed -= MarkDirty;
                _campaign.SetPresentationMenu(false);
                if (_campaign.PlayerInput != null) _campaign.PlayerInput.PointerBlocked = false;
                if (_campaign.PlayerHealth != null) _campaign.PlayerHealth.Changed -= HealthChanged;
            }
            _binding.Changed -= MarkDirty;
            _binding.Dispose();
            if (_sanModel != null) { _sanModel.Changed -= StatsChanged; _sanModel.Dispose(); _sanModel = null; }
            if (_audio != null) _audio.enabled = false;
            PresentationSettings.Changed -= SettingsChanged;
            _menu = Menu.None;
            ClearModalFocus();
            PresentationSettings.Save();
        }
        private void MarkDirty() => _dirty = true;
        private void RunStarted()
        {
            _menu = Menu.None;
            ClearModalFocus();
            HideBlessingView();
            _binding.Bind(_campaign.Blessings);
            _audio.Bind(_campaign.Blessings);
            _statsDirty = _dirty = true;
        }
        private void StatsChanged() => _statsDirty = true;
        private void HealthChanged(int current, int maximum) => _statsDirty = true;
        private void SettingsChanged() { _dirty = true; _statsDirty = true; LayoutEmblems(); }

        private void Update()
        {
            if (!Ready) TryInitialize();
            if (!Ready || _campaign == null) return;
            if (_campaign.SanCollapseActive) { _campaign.ConsumePresentationInput(); return; }
            if (_campaign.StartMenu?.IsOpen == true)
            {
                _campaign.ConsumePresentationInput();
                if (_campaign.PlayerInput != null) _campaign.PlayerInput.PointerBlocked = true;
                return;
            }
            UpdateInputHints();
            RefreshDefeatShortcut();
            if (_campaign.RoomSupplyOpen) return;
            // Query before player Update, including the first pointer-down frame.
            var blocked = _campaign.DebugPanelOpen || (_campaign.Narrative?.Presenter?.PointerOverUi ?? false) ||
                _menu != Menu.None || _binding.Offer != null || BlessingTransitionBusy || AcquisitionDialogue || _campaign.RoomChoiceOpen;
            if (!blocked && Mouse.current != null && EventSystem.current != null)
            {
                if (_pointerSystem != EventSystem.current)
                { _pointerSystem = EventSystem.current; _pointer = new PointerEventData(_pointerSystem); }
                _pointer.Reset();
                _pointer.position = Mouse.current.position.ReadValue();
                _pointerHits.Clear();
                _raycaster.Raycast(_pointer, _pointerHits);
                blocked = _pointerHits.Count > 0;
            }
            if (_campaign.PlayerInput != null) _campaign.PlayerInput.PointerBlocked = blocked;
            if (!HandleModalInput()) OnBlessingInput();
        }
        private void LateUpdate() { if (Ready && _campaign != null) Refresh(); }

        private (int, int) _heldSnapshot = (-1, -1);
        private (float, bool, bool, bool, int, int, int, bool, bool, bool) _statusSnapshot;
        private bool _statusInitialized;
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<UnityEngine.UI.Button, TMP_Text> _buttonCaptions = new();

        private void Refresh()
        {
            if (_menu == Menu.ReturnToTitle) LayoutReturnDialog();
            var safe = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                _safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
                _safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            }
            var titleOpen = _campaign.StartMenu?.IsOpen == true;
            _visibility.alpha = _campaign.DebugPanelOpen || titleOpen ? 0 : 1;
            _visibility.blocksRaycasts = _visibility.interactable = !_campaign.DebugPanelOpen && !titleOpen;
            var san = _campaign.PlayerSan;
            var health = _campaign.PlayerHealth;
            var home = _campaign.InHome;
            var bossFight = _campaign.InBossFight;
            var regularCombatRoom = _campaign.InRegularCombatRoom;
            var compactHud = bossFight || _campaign.UsesCompactRoomHud;
            var inCombat = bossFight || (regularCombatRoom && !_campaign.RoomCleared);
            var narrativeMenu = _campaign.Narrative?.MenuOpen ?? false;
            // The encounter has its own information hierarchy; avoid HUD text behind the portrait/cards.
            Show(_safeArea, !home && !health.IsDead && !_campaign.RoomSupplyOpen && !_campaign.BossDialogueActive && !_campaign.BlessingChoiceOpen && !BlessingTransitionBusy && !AcquisitionDialogue && !(_campaign.Narrative?.Travelling ?? false) && !(_campaign.Narrative?.Facilities?.MenuOpen ?? false));
            Show(_statsPanel, !home); Show(_tint, !home); Show(_openOwned, !home && !compactHud); Show(_held, !home && !compactHud);
            Show(_settingsButton, !compactHud);
            SetText(_controlsHint, ControlsHint(home));
            ButtonText(_settingsButton, _usingGamepad ? "Start  /  设置" : "Esc  /  设置");
            ButtonText(_openOwned, OwnedShortcut());
            SetText(_room, _campaign.RoomTitle);
            if (_statsDirty)
            {
                _statsDirty = false;
                SetText(_health, $"{health.Current} / {health.Max}");
                SetBar(_healthBar, health.Max > 0 ? health.ExactCurrent / health.Max : 0);
                SetText(_sanCaption, "理智 · " + SanFeedbackModel.Name(SanFeedbackModel.Band(_sanModel.Current)));
                SetText(_san, $"{_sanModel.Current} / {_sanModel.Maximum}");
                SetBar(_sanBar, _sanModel.Percent * .01f);
                ApplySanAppearance(_sanModel.Current);
            }
            SetText(_hint, _campaign.PlayerInput?.PresentHint(_campaign.InteractionHint) ?? _campaign.InteractionHint);
            SetText(_notice, _campaign.Notice);
            var showGuide = home;
            Show(_controlsHint, showGuide);
            Show(_actions, !home && !inCombat && !compactHud);
            Show(_guidePanel, !compactHud && (showGuide || !string.IsNullOrEmpty(_hint.text) || !string.IsNullOrEmpty(_notice.text)));
            var notice = _campaign.Notice;
            Show(_combatNotice, compactHud && !_campaign.Victory && !string.IsNullOrEmpty(notice) && !_campaign.NoticeDuplicatesRoomHud);
            if (_combatNotice.gameObject.activeSelf) SetText(_combatNotice, notice);
            var guideBottom = home ? 22 : 83;
            _guidePanel.offsetMin = new Vector2(25, guideBottom);
            _guidePanel.offsetMax = new Vector2(0, guideBottom + (showGuide ? 135 : 92));
            var whisperBottom = bossFight ? _safeArea.rect.height * .075f + 76 :
                _guidePanel.gameObject.activeSelf ? _guidePanel.offsetMax.y + 8 : 83;
            Place(_godWhisper.rectTransform, Vector2.zero, new Vector2(.73f, 0),
                new Vector2(43, whisperBottom), new Vector2(-16, whisperBottom + 72));
            SetText(_godWhisper, _campaign.Soundscape != null && !(_campaign.Narrative?.StoryOccupiesVoice ?? false) ? _campaign.Soundscape.Subtitle : "");
            Show(_godWhisper, !string.IsNullOrEmpty(_godWhisper.text));
            var heldSnapshot = (_campaign.RunCoins, _binding.Owned.Count);
            if (_heldSnapshot != heldSnapshot)
            { _heldSnapshot = heldSnapshot; SetText(_held, $"打捞铜币 {heldSnapshot.Item1}   ·   赐福 {heldSnapshot.Item2}"); }
            for (var i = 0; i < _heldGodIcons.Count; i++)
            {
                var visible = i < _binding.HeldGods.Count;
                var icon = _heldGodIcons[i];
                Show(icon.transform.parent, visible);
                if (!visible) continue;
                var god = _binding.HeldGods[i];
                var sprite = ContentIconCatalog.Deity(god);
                if (icon.sprite != sprite) ContentIconCatalog.Apply(icon, sprite);
                SetText(_godNames[i], _campaign.DisplayGodName(god));
            }
            var runtime = _campaign.BlessingRuntime;
            var statusSnapshot = (runtime?.Shield ?? 0, runtime?.IsHidden == true, runtime?.NextCriticalReady == true,
                runtime?.DashDefenseActive == true, _campaign.Wave, _campaign.ActiveEnemyCount, _campaign.TotalWaves,
                _campaign.RoomCleared, compactHud, regularCombatRoom);
            if (!_statusInitialized || _statusSnapshot != statusSnapshot)
            {
                _statusInitialized = true; _statusSnapshot = statusSnapshot;
                var status = runtime == null ? "" : (runtime.Shield > 0 ? $"护盾 {runtime.Shield:0.#}" : "") + (runtime.IsHidden ? " · 潜行" : "") +
                    (runtime.NextCriticalReady ? " · 下击必暴击" : "") + (runtime.DashDefenseActive ? " · 闪避减伤" : "");
                status = status.TrimStart(' ', '·');
                if (!compactHud && _campaign.Wave > 0 && !_campaign.RoomCleared)
                    status = $"第 {_campaign.Wave} 波 · 敌人 {_campaign.ActiveEnemyCount}" + (string.IsNullOrEmpty(status) ? "" : " · " + status);
                if (compactHud)
                    status = regularCombatRoom && _campaign.Wave > 0 && !_campaign.RoomCleared ? $"第 {_campaign.Wave}/{_campaign.TotalWaves} 波" : "";
                SetText(_status, status);
                Show(_shieldStatus, compactHud && runtime != null && runtime.Shield > 0);
                if (_shieldStatus.gameObject.activeSelf) SetText(_shieldStatus, $"护盾 {runtime.Shield:0.#}");
            }
            var headingHeight = string.IsNullOrEmpty(_status.text) ? 63 : 112;
            ((RectTransform)_room.transform.parent).offsetMin = new Vector2(-230, -16 - headingHeight);
            RefreshRoomHeading(compactHud);
            RefreshCombatReadouts(inCombat, bossFight);
            var active = !_campaign.SanCollapseActive && !_campaign.BossDialogueActive && !home && !narrativeMenu && !_campaign.PresentationMenuOpen && !_campaign.BlessingChoiceOpen && !_campaign.RoomChoiceOpen &&
                !_campaign.DebugPanelOpen && !health.IsDead && !_campaign.Victory;
            var hasSacrifice = runtime != null && runtime.Has("maw_sacrifice");
            _mistBadge.Refresh(runtime != null && runtime.Has("sun_break_mist"), active, runtime != null && !runtime.RoomRevealed,
                BindingHint("Mist", _usingGamepad), hasSacrifice ? 1 : 0);
            _sacrificeBadge.Refresh(hasSacrifice, active, runtime != null && san.Current >= 10 && runtime.SacrificeStacks < 3,
                BindingHint("Sacrifice", _usingGamepad), 0);
            _audio.Refresh(san.Current, home || Time.timeScale == 0 || health.IsDead || _campaign.Victory);
            var end = !home && (health.IsDead || (_campaign.Victory && !_campaign.PostVictoryInvestigation && !BlessingAcquisitionActive));
            if (_dirty || !ReferenceEquals(_renderedOffer, _binding.Offer) || _renderedNode != _campaign.CurrentNodeId ||
                _renderedChoice != _campaign.RoomChoiceOpen || _renderedEnd != end)
            {
                _dirty = false; _renderedOffer = _binding.Offer; _renderedNode = _campaign.CurrentNodeId;
                _renderedChoice = _campaign.RoomChoiceOpen; _renderedEnd = end;
                RenderModal(end);
            }
            RefreshBlessingView(!_campaign.SanCollapseActive && _menu == Menu.None && !home && !end && !narrativeMenu && !_campaign.DebugPanelOpen && !_campaign.RoomSupplyOpen);
        }

        private void ApplySanAppearance(int san)
        {
            var strength = SanFeedbackModel.Strength(san, PresentationSettings.SanIntensity);
            _tint.color = new Color(.24f, .05f, .16f, strength * .1f);
            foreach (var edge in _sanEdges) edge.color = new Color(.04f, .03f, .08f, strength * .45f);
            _sanBar.color = SanFeedbackModel.Band(san) switch
            {
                SanBand.Clear => new Color32(96, 158, 162, 255), SanBand.Anxious => new Color32(163, 154, 114, 255),
                SanBand.Hallucinating => new Color32(174, 125, 116, 255), _ => new Color32(177, 79, 114, 255)
            };
        }
        private static void SetBar(UnityEngine.UI.Image fill, float fraction) => fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1);
        private static void SetText(TMP_Text label, string text) { if (label.text != text) label.text = text; }
        private void ButtonText(UnityEngine.UI.Button button, string text)
        {
            var label = _buttonCaptions.GetValue(button, b => b.GetComponentInChildren<TMP_Text>(true));
            SetText(label, text);
        }
        private static void Show(Component element, bool visible)
        { if (element != null && element.gameObject.activeSelf != visible) element.gameObject.SetActive(visible); }
        private bool Command()
        {
            if (_campaign.SanCollapseActive) return false;
            if (_lastCommandFrame == Time.frameCount) return false;
            _lastCommandFrame = Time.frameCount;
            _campaign.ConsumePresentationInput();
            return true;
        }
        public void OpenSettings()
        {
            if (!Ready || _campaign.StartMenu?.IsOpen == true || BlessingTransitionBusy || AcquisitionDialogue || _campaign.DebugPanelOpen || !Command()) return;
            _menu = Menu.Settings;
            foreach (var refresh in _settingRefreshers) refresh();
            _campaign.SetPresentationMenu(true); _dirty = true;
        }
        public void OpenOwned()
        {
            if (!Ready || _campaign.StartMenu?.IsOpen == true || BlessingTransitionBusy || AcquisitionDialogue || !Command()) return;
            _menu = Menu.Owned; _campaign.SetPresentationMenu(true); _dirty = true;
        }
        private void ReturnToTitle()
        {
            if (_campaign.StartMenu?.ReturnFromGameplay() != true)
            {
                _returnSaveFailed = true;
                _dirty = true;
                return;
            }
            _menu = Menu.None;
            ClearModalFocus();
            _dirty = true;
        }

        private void CancelModal()
        {
            if (_menu == Menu.Settings && _journalSettings.BackWithinOptions()) return;
            if (!Command()) return;
            if (_menu == Menu.ReturnToTitle) _menu = Menu.Settings;
            else if (_menu != Menu.None)
            { _menu = Menu.None; _campaign.SetPresentationMenu(false); PresentationSettings.Save(); }
            else if (_binding.Offer != null) _binding.Cancel();
            else if (_campaign.RoomChoiceOpen) _campaign.CancelRoomChoice();
            _audio.Cancel(); _dirty = true;
        }
        private void ActivateMist() { if (Command()) _campaign.TryActivateBlessing("sun_break_mist"); }
        private void ActivateSacrifice() { if (Command()) _campaign.TryActivateBlessing("maw_sacrifice"); }

        /// <summary>Reserve reference units at the bottom for a separate narrative subtitle.</summary>
        public void SetModalBottomReserve(float referenceUnits)
        {
            _modalBottomReserve = Mathf.Max(0, referenceUnits);
            if (_settings != null && _root != null)
                _settings.offsetMin = new Vector2(0, Mathf.Min(_modalBottomReserve, _root.rect.height * .55f));
            if (_modalPanel != null && _root != null)
                _modalPanel.offsetMin = new Vector2(0, Mathf.Clamp(_modalBottomReserve - _root.rect.height * .12f, 0, _root.rect.height * .35f));
        }
        private void RenderModal(bool end)
        {
            if (_defeatRecord != null)
            {
                _defeatRecord.gameObject.SetActive(false);
                Destroy(_defeatRecord.gameObject);
                _defeatRecord = null;
                _defeatReturn = null;
            }
            ClearModalBody();
            if (!end) ReleaseDefeatImage();
            var visible = !_campaign.RoomSupplyOpen && (_menu != Menu.None || (!_campaign.InHome && (end || (_binding.Offer == null && _campaign.RoomChoiceOpen))));
            var settingsOpen = _menu == Menu.Settings;
            Show(_returnToTitle, settingsOpen && _campaign.StartMenu != null);
            if (settingsOpen && _cancel.transform.parent == _modalPanel)
                _journalSettings.PlaceBack(_cancel);
            else if (!settingsOpen && _cancel.transform.parent != _modalPanel)
            {
                _cancel.transform.SetParent(_modalPanel, false);
                _cancel.image.color = new Color32(40, 48, 50, 255);
                Place((RectTransform)_cancel.transform, Vector2.zero, new Vector2(1, 0), new Vector2(38, 28), new Vector2(-38, 82));
            }
            Show(_shade, visible);
            var returning = _menu == Menu.ReturnToTitle;
            Show(_returnDialog, returning);
            bool defeat = end && _menu == Menu.None && _campaign.PlayerHealth.IsDead;
            Show(_modalPanel, !settingsOpen && !returning && !defeat);
            Show(_settings, settingsOpen);
            Show(_modalBody.parent.parent, _menu != Menu.Settings); Show(_cancel, !end || _menu != Menu.None);
            if (!visible) { ClearModalFocus(); return; }
            SetModalBottomReserve(_modalBottomReserve);
            ButtonText(_cancel, _menu != Menu.None ? "Esc  /  返回" : "Esc  /  返回房间");
            if (_menu == Menu.Settings) { SetText(_modalTitle, "暂停与设置"); RefreshModalFocus("settings"); return; }
            if (_menu == Menu.ReturnToTitle)
            {
                SetText(_returnRoom, _campaign.RoomTitle);
                Show(_returnError, _returnSaveFailed);
                LayoutReturnDialog();
                RefreshModalFocus("return-to-title");
                return;
            }
            if (_menu == Menu.Owned)
            {
                SetText(_modalTitle, "已获得的赐福");
                AddParagraph($"打捞铜币 {_campaign.RunCoins}   ·   赐福 {_binding.Owned.Count}", 24, CanvasUi.Paper);
                if (_binding.HeldGods.Count > 0) AddOwnedEmblems();
                foreach (var card in _binding.Owned) AddDescription(card);
                if (_binding.Owned.Count == 0) AddParagraph("尚未获得赐福。", 26, CanvasUi.Muted);
                RefreshModalFocus("owned");
                return;
            }
            if (end)
            {
                if (_campaign.PlayerHealth.IsDead)
                {
                    BuildDefeatRecord();
                    RefreshModalFocus("defeat");
                    return;
                }
                SetText(_modalTitle, "潮蚀主教已被击败");
                AddButton((_usingGamepad ? "A" : BindingHint("Restart", false)) +
                    (_campaign.Narrative != null ? "  /  回“家”" : "  /  重新开始"), () => { if (Command()) _campaign.RestartRun(); });
                if (_campaign.Victory && !_campaign.PlayerHealth.IsDead)
                    AddButton("调查遗留物", () => { if (Command() && _campaign.BeginPostVictoryInvestigation()) _dirty = true; });
                RefreshModalFocus("end");
                return;
            }
            SetText(_modalTitle, "选择下一间房");
            var node = _campaign.CurrentNodeId;
            var index = 0;
            foreach (var id in _campaign.RoomChoices)
            {
                var destination = id;
                AddButton($"{++index}  /  {_campaign.ChoiceName(id)}", () =>
                { if (Command() && node == _campaign.CurrentNodeId && _campaign.RequestTravelTo(destination)) _audio.Confirm(); });
            }
            RefreshModalFocus("rooms:" + node);
        }
        private void LayoutReturnDialog()
        {
            var halfW = Mathf.Min(454, _root.rect.width * .46f);
            var halfH = Mathf.Min(_returnSaveFailed ? 259 : 219, _root.rect.height * .48f);
            Place(_returnDialog, Vector2.one * .5f, Vector2.one * .5f,
                new Vector2(-halfW, -halfH), new Vector2(halfW, halfH));
        }

        private void ClearModalBody()
        {
            for (var i = _modalBody.childCount - 1; i >= 0; i--)
            { var child = _modalBody.GetChild(i).gameObject; child.SetActive(false); Destroy(child); }
            _modalBody.anchoredPosition = Vector2.zero;
        }
        private UnityEngine.UI.Button AddButton(string text, Action action)
        {
            var button = CanvasUi.Button("Choice", _modalBody, text, action);
            var layout = button.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            layout.minHeight = layout.preferredHeight = 78;
            return button;
        }
        private static string Rarity(BlessingRarity rarity) => rarity == BlessingRarity.Common ? "普通" : rarity == BlessingRarity.Rare ? "稀有" : "传说";
        private void AddDescription(BlessingDefinition card)
        {
            var panel = CanvasUi.Image("Owned-" + card.Id, _modalBody, new Color32(28, 39, 45, 255));
            var layout = panel.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 20, 20); layout.spacing = 12;
            layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var heading = CanvasUi.Rect("Heading", panel.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            heading.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 72;
            var horizontal = heading.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            horizontal.spacing = 18;
            horizontal.childControlWidth = horizontal.childControlHeight = true;
            horizontal.childForceExpandWidth = false; horizontal.childForceExpandHeight = true;
            var icon = CanvasUi.Image("BlessingIcon", heading, Color.white);
            ContentIconCatalog.Apply(icon, ContentIconCatalog.Blessing(card.Id));
            var iconLayout = icon.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            iconLayout.minWidth = iconLayout.preferredWidth = 72;
            iconLayout.minHeight = iconLayout.preferredHeight = 72;
            var title = CanvasUi.Text("Name", heading, $"{_campaign.DisplayGodName(card.God)}  /  {card.Name}  ·  {Rarity(card.Rarity)}", 27, CanvasUi.Paper, true);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().flexibleWidth = 1;
            var body = CanvasUi.Text("Description", panel.transform, card.Description + (card.IsActive ? $"\n主动消耗：{card.ActiveSanCost} 理智 / 次" : ""), 23, CanvasUi.Muted);
            body.alignment = TextAlignmentOptions.TopLeft;
        }
        private void AddParagraph(string text, float size, Color color)
        {
            var label = CanvasUi.Text("Paragraph", _modalBody, text, size, color);
            label.alignment = TextAlignmentOptions.TopLeft;
            label.gameObject.AddComponent<UnityEngine.UI.LayoutElement>().minHeight = 64;
        }

        private void SetupSettings()
        {
            AddVolumeSetting(0, "masterVolume", "主音量", () => PresentationSettings.MasterVolume, PresentationSettings.SetMasterVolume);
            AddVolumeSetting(1, "musicVolume", "音乐", () => PresentationSettings.MusicVolume, PresentationSettings.SetMusicVolume);
            AddVolumeSetting(2, "effectsVolume", "音效", () => PresentationSettings.EffectsVolume, PresentationSettings.SetEffectsVolume);
            AddVolumeSetting(3, "ambienceVolume", "环境", () => PresentationSettings.AmbienceVolume, PresentationSettings.SetAmbienceVolume);
            AddVolumeSetting(4, "voiceVolume", "神明与对白", () => PresentationSettings.VoiceVolume, PresentationSettings.SetVoiceVolume);
            AddBooleanSetting(5, "screenShake", "镜头震动", () => PresentationSettings.ScreenShake, PresentationSettings.SetScreenShake);
            AddBooleanSetting(6, "reducedMotion", "减少动态效果", () => CombatEffects.ReducedMotion, CombatEffects.SetReducedMotion);
            var row = SettingsRow(7, "sanIntensityRow", "理智干扰强度");
            UnityEngine.UI.Button intensity = null;
            Action refresh = () => ButtonText(intensity, PresentationSettings.SanIntensity switch
            { SanEffectIntensity.Off => "关闭", SanEffectIntensity.Low => "低", _ => "中" });
            intensity = CanvasUi.Button("sanIntensity", row, "", () =>
            { PresentationSettings.SetSanIntensity((SanEffectIntensity)(((int)PresentationSettings.SanIntensity + 1) % 3)); refresh(); });
            Place((RectTransform)intensity.transform, new Vector2(.52f, 0), Vector2.one, new Vector2(0, 7), new Vector2(0, -7));
            _settingRefreshers.Add(refresh); refresh();
            var languageRow = SettingsRow(8, "languageRow", "语言 / Language");
            UnityEngine.UI.Button language = null;
            Action refreshLanguage = () => ButtonText(language, GameLocalization.LanguageName);
            language = CanvasUi.Button("language", languageRow, "", () =>
            {
                PresentationSettings.SetLanguage(GameLocalization.IsEnglish ? GameLanguage.SimplifiedChinese : GameLanguage.English);
                refreshLanguage();
            });
            Place((RectTransform)language.transform, new Vector2(.52f, 0), Vector2.one, new Vector2(0, 7), new Vector2(0, -7));
            _settingRefreshers.Add(refreshLanguage); refreshLanguage();
        }
        private RectTransform SettingsRow(int index, string name, string label)
        {
            var row = CanvasUi.Rect(name, _journalSettings.Body, new Vector2(0, 1 - (index + 1) / 9f), new Vector2(1, 1 - index / 9f), Vector2.zero, Vector2.zero);
            var title = CanvasUi.Text("Title", row, label, 24, CanvasUi.Paper);
            Place(title.rectTransform, Vector2.zero, new Vector2(.48f, 1), new Vector2(0, 4), new Vector2(-16, -4));
            return row;
        }
        private void AddVolumeSetting(int index, string name, string label, Func<float> read, Action<float> write)
        {
            var row = SettingsRow(index, name + "Row", label);
            var value = CanvasUi.Text("Value", row, "", 23, CanvasUi.Brass);
            value.alignment = TextAlignmentOptions.Right;
            Place(value.rectTransform, new Vector2(.9f, 0), Vector2.one, Vector2.zero, Vector2.zero);
            var track = CanvasUi.Image("Track", row, new Color32(47, 62, 67, 255));
            Place(track.rectTransform, new Vector2(.52f, .5f), new Vector2(.85f, .5f), new Vector2(0, -4), new Vector2(0, 4));
            var hitArea = CanvasUi.Image(name, row, Color.clear);
            hitArea.raycastTarget = true;
            Place(hitArea.rectTransform, new Vector2(.5f, 0), new Vector2(.88f, 1), Vector2.zero, Vector2.zero);
            var slider = hitArea.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var fill = CanvasUi.Image("Fill", track.transform, CanvasUi.Brass);
            var handle = CanvasUi.Image("Handle", track.transform, CanvasUi.Paper);
            handle.rectTransform.sizeDelta = new Vector2(16, 28);
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.targetGraphic = handle;
            slider.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
            slider.minValue = 0; slider.maxValue = 1;
            slider.onValueChanged.AddListener(v => { write(v); SetText(value, Mathf.RoundToInt(v * 100) + "%"); });
            Action refresh = () => { slider.SetValueWithoutNotify(read()); SetText(value, Mathf.RoundToInt(read() * 100) + "%"); };
            _settingRefreshers.Add(refresh); refresh();
        }
        private void AddBooleanSetting(int index, string name, string label, Func<bool> read, Action<bool> write)
        {
            var row = SettingsRow(index, name + "Row", label);
            UnityEngine.UI.Button button = null;
            Action refresh = () => ButtonText(button, read() ? "开启" : "关闭");
            button = CanvasUi.Button(name, row, "", () => { write(!read()); refresh(); });
            Place((RectTransform)button.transform, new Vector2(.52f, 0), Vector2.one, new Vector2(0, 7), new Vector2(0, -7));
            _settingRefreshers.Add(refresh); refresh();
        }
    }
}
