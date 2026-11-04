using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Whisper.Levels;

namespace Whisper.Presentation
{
    public readonly struct NarrativeAction
    {
        public readonly string Id, Label;
        public readonly bool Enabled;
        public NarrativeAction(string id, string label, bool enabled = true)
        { Id = id; Label = label; Enabled = enabled; }
    }

    public readonly struct NarrativeArchiveView
    {
        public readonly string Id, Title, Category, Text;
        public readonly bool IsRead;
        public readonly string Filter;
        public readonly Sprite Icon;
        public readonly bool IsUtility;
        public NarrativeArchiveView(string id, string title, string category, string text, bool isRead,
            string filter = null, Sprite icon = null, bool isUtility = false)
        { Id = id; Title = title; Category = category; Text = text; IsRead = isRead;
            Filter = filter; Icon = icon; IsUtility = isUtility; }
    }

    public readonly struct HomeStationLabel
    {
        public readonly string Id, Name;
        public readonly Vector3 WorldPosition;
        public HomeStationLabel(string id, string name, Vector3 worldPosition)
        { Id = id; Name = name; WorldPosition = worldPosition; }
    }

    /// <summary>Canvas presentation of narrative data; the campaign owns pause and progression.</summary>
    public sealed partial class NarrativePresenter : MonoBehaviour
    {
        private DrownedPortCampaign _campaign;
        private CampaignHudController _campaignHud;
        private HomeCanvasPanel _panel;
        private ArchiveCanvasView _archives;
        public ArchiveCanvasView Archives => _archives;
        private Canvas _canvas;
        private UnityEngine.UI.GraphicRaycaster _raycaster;
        private RectTransform _root, _safeArea, _home, _subtitle, _stationRoot;
        private TextMeshProUGUI _homeSummary, _speaker, _subtitleText;
        private UnityEngine.UI.Button _archive, _return;
        private Camera _stationCamera;
        private readonly List<StationView> _stations = new();
        private readonly List<RectTransform> _reservedAreas = new();
        private readonly List<RaycastResult> _pointerHits = new();
        private PointerEventData _pointer;
        private EventSystem _pointerSystem;
        private bool _homeVisible, _ready, _returnAvailable, _reservedSubtitleSpace;
        private bool _panelHandoff;
        private int _lastCommandFrame = -1;
        private readonly Vector3[] _corners = new Vector3[4];

        private sealed class StationView
        {
            public HomeStationLabel Data;
            public RectTransform Root;
            public TextMeshProUGUI Text;
            public bool Nearby;
        }

        public event Action<string> ActionRequested;
        public event Action MenuVisibilityChanged;
        public bool MenuOpen { get; private set; }
        public bool MenuInteractionReady => _archives?.TargetVisible == true
            ? _archives.CanInteract : _panel?.TargetVisible == true && _panel.CanInteract;
        public bool SubtitleVisible { get; private set; }
        public RectTransform Root => _root;
        public IReadOnlyList<RectTransform> ReservedAreas => _reservedAreas;
        public UnityEngine.UI.Button ArchiveButton => _archive;
        public UnityEngine.UI.Button ReturnButton => _return;
        public UnityEngine.UI.Button CloseButton => _archives?.TargetVisible == true ? _archives.CloseButton : _panel?.CloseButton;
        public UnityEngine.UI.RawImage BossPortraitPlaceholder { get; private set; }
        public UnityEngine.UI.Button BossContinueButton { get; private set; }
        public DivineBlessingCanvasView BossDialogueView { get; private set; }
        public bool BossDialogueVisible => BossDialogueView != null && BossDialogueView.IsVisible;
        private bool _bossDialogueActive, _bossDialogueLastLine;
        private string _bossDialogueSpeaker, _bossDialogueText;

        public bool PointerOverUi
        {
            get
            {
                if (!_ready || !isActiveAndEnabled || !_canvas.enabled) return false;
                if (MenuOpen) return true;
                if (Mouse.current == null || EventSystem.current == null) return false;
                if (_pointerSystem != EventSystem.current)
                { _pointerSystem = EventSystem.current; _pointer = new PointerEventData(_pointerSystem); }
                _pointer.Reset();
                _pointer.position = Mouse.current.position.ReadValue();
                _pointerHits.Clear();
                _raycaster.Raycast(_pointer, _pointerHits);
                return _pointerHits.Count > 0;
            }
        }

        public static NarrativePresenter Install(GameObject owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            var existing = owner.GetComponentInChildren<NarrativePresenter>(true);
            if (existing != null) return existing;
            var view = new GameObject("Narrative Canvas", typeof(RectTransform));
            view.SetActive(false);
            view.transform.SetParent(owner.transform, false);
            var presenter = view.AddComponent<NarrativePresenter>();
            presenter._campaign = owner.GetComponentInParent<DrownedPortCampaign>();
            view.SetActive(true);
            presenter.Initialize();
            return presenter;
        }

        private void OnEnable() => Initialize();

        private void Initialize()
        {
            if (_ready) return;
            if (_panel == null) BuildView();
            _canvas.enabled = true;
            _ready = true;
            RefreshVisibility();
        }

        private void BuildView()
        {
            _root = (RectTransform)transform;
            _panel = gameObject.AddComponent<HomeCanvasPanel>();
            _panel.Initialize(() => Request("close"), 150);
            _panel.ExternalNavigation = true;
            _panel.Closed += PanelHidden;
            _panel.Shown += PanelShown;
            _panel.SetCloseLabel("Esc  /  返回");
            _canvas = GetComponent<Canvas>();
            _raycaster = GetComponent<UnityEngine.UI.GraphicRaycaster>();
            _safeArea = CanvasUi.Rect("NarrativeSafeArea", transform, Vector2.zero, Vector2.one,
                new Vector2(24, 24), new Vector2(-24, -24));
            var home = CanvasUi.Image("NarrativeHomeStatus", _safeArea, CanvasUi.Ink);
            _home = home.rectTransform;
            CanvasUi.Place(_home, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -166), new Vector2(600, 0));
            _homeSummary = CanvasUi.Text("HomeSummary", _home, "", 26, CanvasUi.Paper);
            _homeSummary.alignment = TextAlignmentOptions.TopLeft;
            CanvasUi.Place(_homeSummary.rectTransform, Vector2.zero, Vector2.one, new Vector2(22, 16), new Vector2(-22, -16));
            var subtitle = CanvasUi.Image("NarrativeSubtitle", _safeArea, new Color32(8, 14, 23, 244));
            _subtitle = subtitle.rectTransform;
            CanvasUi.Place(_subtitle, new Vector2(.1f, 0), new Vector2(.9f, 0),
                new Vector2(0, 220), new Vector2(0, 414));
            _speaker = CanvasUi.Text("Speaker", _subtitle, "", 26, CanvasUi.Brass, true);
            _speaker.alignment = TextAlignmentOptions.Top;
            CanvasUi.Place(_speaker.rectTransform, new Vector2(0, 1), Vector2.one, new Vector2(22, -48), new Vector2(-22, -12));
            _subtitleText = CanvasUi.Text("SubtitleText", _subtitle, "", 30, CanvasUi.Paper);
            _subtitleText.alignment = TextAlignmentOptions.Center;
            CanvasUi.Place(_subtitleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(26, 18), new Vector2(-26, -56));
            BossDialogueView = gameObject.AddComponent<DivineBlessingCanvasView>();
            BossDialogueView.Init(_root, null, null, () => Request("settings"), () => Request("boss_next"));
            BossDialogueView.Root.name = "BossDialogue";
            BossPortraitPlaceholder = BossDialogueView.ConversationPortrait;
            BossPortraitPlaceholder.enabled = false;
            BossContinueButton = BossDialogueView.AdvanceButton;
            _archive = CanvasUi.Button("NarrativeArchive", _safeArea, "Tab  /  档案", () => Request("archive"));
            CanvasUi.Place((RectTransform)_archive.transform, new Vector2(1, 1), Vector2.one,
                new Vector2(-212, -194), new Vector2(0, -132));
            _return = CanvasUi.Button("NarrativeReturn", _safeArea, "返回“家”", () => Request("return_home"));
            CanvasUi.Place((RectTransform)_return.transform, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-242, 220), new Vector2(0, 288));
            _stationRoot = CanvasUi.Rect("NarrativeStationLabels", _safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _reservedAreas.AddRange(new[] { _home, _subtitle, (RectTransform)_archive.transform, (RectTransform)_return.transform });
            Show(_home, false); Show(_subtitle, false); Show(_return.transform, false);
        }

        private void Request(string id)
        {
            if (!_ready || !isActiveAndEnabled || _lastCommandFrame == Time.frameCount || string.IsNullOrEmpty(id)) return;
            if (MenuOpen && !MenuInteractionReady && id != "close") return;
            _lastCommandFrame = Time.frameCount;
            _campaign?.ConsumePresentationInput();
            ActionRequested?.Invoke(id);
        }

        public void ShowHomeStatus(string summary, bool visible)
        {
            Initialize();
            _homeVisible = visible;
            _homeSummary.text = summary ?? "";
            RefreshVisibility();
        }

        public void SetSubtitle(string speaker, string text, bool visible)
        {
            Initialize();
            _bossDialogueActive = false;
            BossDialogueView?.Hide();
            _speaker.text = speaker ?? "";
            _subtitleText.text = text ?? "";
            Show(_speaker.transform, !string.IsNullOrEmpty(speaker));
            SubtitleVisible = visible && !string.IsNullOrEmpty(text);
            RefreshVisibility();
            if (!SubtitleVisible) RestoreHudLayout();
        }

        public void ShowBossDialogue(string speaker, string text, bool lastLine)
        {
            Initialize();
            _bossDialogueActive = true;
            _bossDialogueSpeaker = speaker ?? "";
            _bossDialogueText = text ?? "";
            _bossDialogueLastLine = lastLine;
            SubtitleVisible = !string.IsNullOrEmpty(text);
            RestoreHudLayout();
            RefreshVisibility();
        }

        public void OpenPanel(string title, string body, IReadOnlyList<NarrativeAction> actions)
        {
            Initialize();
            _panelHandoff = true;
            try
            {
                _archives?.Close();
                _panel.Begin(title ?? "", "", "", false);
            }
            finally { _panelHandoff = false; }
            if (!string.IsNullOrEmpty(body)) _panel.Section("", body);
            _menuCommands.Clear();
            if (actions != null)
                foreach (var action in actions)
                {
                    var captured = action;
                    _panel.Section("", "", new HomeFacilityAction(action.Label,
                        () => Request(captured.Id), action.Enabled));
                    _menuCommands[_panel.Buttons[_panel.Buttons.Count - 1]] = action.Id;
                }
            UpdateMenuVisibility();
            RestoreHudLayout();
            RefreshVisibility();
            ArmMenuNavigation();
        }

        public void ClosePanel() => ClosePanel(false);

        public void ClosePanel(bool immediate)
        {
            if (!_ready) return;
            _archives?.Close(immediate);
            _panel.Close(immediate);
            ClearMenuNavigation();
            UpdateMenuVisibility();
            RefreshVisibility();
        }

        public void ShowArchives(IReadOnlyList<NarrativeArchiveView> entries, string filter = null, string selectedId = null)
        {
            Initialize();
            _panelHandoff = true;
            try
            {
                _panel.Close();
                if (_archives == null)
                {
                    _archives = gameObject.AddComponent<ArchiveCanvasView>();
                    _archives.Initialize(Request);
                    _archives.ExternalNavigation = true;
                    _archives.Closed += PanelHidden;
                    _archives.Shown += PanelShown;
                }
                _archives.Show(entries, filter, selectedId);
            }
            finally { _panelHandoff = false; }
            UpdateMenuVisibility();
            RestoreHudLayout();
            RefreshVisibility();
            ArmArchiveNavigation();
        }

        public void SelectArchive(string id, bool isRead) => _archives?.Select(id, isRead);

        public void SetArchiveActions(params NarrativeAction[] actions)
        {
            _archives.SetActions(actions);
            ArmArchiveNavigation();
        }

        public void FilterArchives(string filter)
        {
            if (_archives?.TargetVisible != true) return;
            _archives.Filter(filter);
            ArmArchiveNavigation();
        }

        private void UpdateMenuVisibility()
        {
            bool open = (_panel?.IsOpen ?? false) || (_archives?.IsOpen ?? false);
            if (MenuOpen == open) return;
            MenuOpen = open;
            MenuVisibilityChanged?.Invoke();
        }

        private void PanelHidden()
        {
            if (_panelHandoff) { _campaign?.ConsumePresentationInput(); return; }
            UpdateMenuVisibility();
            if (!MenuOpen) ClearMenuNavigation();
            // This runs before player Update: the final closing frame cannot become a gameplay press.
            _campaign?.ConsumePresentationInput();
            _campaign?.RefreshNarrativeControls();
            RefreshVisibility();
        }

        private void PanelShown()
        {
            if (!_ready) return;
            // Controls were intentionally non-interactable during the intro. Re-arm only the latest page.
            if (_archives?.TargetVisible == true) ArmArchiveNavigation();
            else if (_panel?.TargetVisible == true) ArmMenuNavigation();
        }

        public void SetReturnAvailable(bool available)
        {
            Initialize();
            _returnAvailable = available;
            CanvasUi.Place(_subtitle, new Vector2(.1f, 0), new Vector2(.9f, 0),
                new Vector2(0, 220), new Vector2(available ? -264 : 0, 414));
            RefreshVisibility();
        }

        public void SetStationLabels(IReadOnlyList<HomeStationLabel> labels, Camera camera)
        {
            Initialize();
            _stationCamera = camera;
            var count = labels?.Count ?? 0;
            while (_stations.Count > count)
            {
                var last = _stations.Count - 1;
                var station = _stations[last];
                _reservedAreas.Remove(station.Root);
                station.Root.gameObject.SetActive(false);
                Destroy(station.Root.gameObject);
                _stations.RemoveAt(last);
            }
            for (var i = 0; i < count; i++)
            {
                if (i == _stations.Count)
                {
                    var root = CanvasUi.Rect("StationLabel", _stationRoot, Vector2.zero, Vector2.one,
                        Vector2.zero, Vector2.zero);
                    root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
                    var text = CanvasUi.Text("Label", root, "", 21, CanvasUi.Paper);
                    text.alignment = TextAlignmentOptions.Center;
                    text.outlineColor = new Color32(8, 14, 23, 240);
                    text.outlineWidth = .26f;
                    CanvasUi.Place(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(4, 2), new Vector2(-4, -2));
                    _stations.Add(new StationView { Root = root, Text = text });
                    _reservedAreas.Add(root);
                }
                _stations[i].Data = labels[i];
                _stations[i].Nearby = false;
                _stations[i].Text.text = labels[i].Name ?? "";
            }
            UpdateStationPositions();
        }

        private void LateUpdate()
        {
            if (!_ready) Initialize();
            if (!_ready) return;
            if (Screen.width > 0 && Screen.height > 0)
            {
                var safe = Screen.safeArea;
                _safeArea.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
                _safeArea.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            }
            RefreshVisibility();
            if (_homeVisible && !MenuOpen) UpdateStationPositions();
            ReserveHudSubtitleSpace();
        }

        private void RefreshVisibility()
        {
            if (_root == null) return;
            var blocked = MenuOpen || (_campaign != null && ((_campaign.StartMenu?.IsOpen ?? false) ||
                (_campaign.Narrative?.MenuOpen ?? false) || (_campaign.Narrative?.Travelling ?? false) ||
                _campaign.BlessingChoiceOpen || _campaign.BlessingPresentationActive || _campaign.RoomChoiceOpen ||
                _campaign.RoomSupplyOpen || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen));
            Show(_home, _homeVisible && !blocked);
            Show(_stationRoot, _homeVisible && !blocked);
            var subtitleBlocked = MenuOpen || (_campaign != null && ((_campaign.StartMenu?.IsOpen ?? false) ||
                (_campaign.Narrative?.Travelling ?? false) || _campaign.BlessingPresentationActive ||
                (_bossDialogueActive && (_campaign.PresentationMenuOpen || _campaign.DebugPanelOpen))));
            Show(_subtitle, SubtitleVisible && !_bossDialogueActive && !subtitleBlocked);
            if (_bossDialogueActive && SubtitleVisible && !blocked && !subtitleBlocked)
            {
                BossDialogueView.ShowConversation(_bossDialogueSpeaker,
                    _bossDialogueSpeaker == "潮蚀主教" ? "潮 蚀 主 教" : "传 奇 调 查 员",
                    _bossDialogueText, _bossDialogueLastLine, _bossDialogueSpeaker != "潮蚀主教");
                BossDialogueView.SetGamepadHints(Gamepad.current != null &&
                    (Keyboard.current == null || Gamepad.current.lastUpdateTime > Keyboard.current.lastUpdateTime));
            }
            else BossDialogueView?.Hide();
            Show(_return.transform, _returnAvailable && !blocked);
            Show(_archive.transform, !blocked && !_bossDialogueActive && (_campaign == null || _campaign.InHome ||
                (!_campaign.PlayerHealth.IsDead && !_campaign.Victory)));
        }

        private void ReserveHudSubtitleSpace()
        {
            if (!_subtitle.gameObject.activeInHierarchy || _campaignHud == null || !_campaignHud.Ready)
            {
                if (_campaignHud == null && _campaign != null) _campaignHud = _campaign.GetComponentInChildren<CampaignHudController>(true);
                RestoreHudLayout(); return;
            }
            _subtitle.GetWorldCorners(_corners);
            if (Screen.height <= 0 || _campaignHud.Root == null) return;
            _campaignHud.SetModalBottomReserve(_campaignHud.Root.rect.height * (_corners[1].y / Screen.height) + 20);
            _reservedSubtitleSpace = true;
        }

        private void RestoreHudLayout()
        {
            if (!_reservedSubtitleSpace) return;
            if (_campaignHud != null) _campaignHud.SetModalBottomReserve(0);
            _reservedSubtitleSpace = false;
        }

        private void UpdateStationPositions()
        {
            if (_stationCamera == null) return;
            var player = _campaign != null ? _campaign.PlayerObject : null;
            foreach (var station in _stations)
            {
                // A small leave margin prevents flickering when walking along the reveal boundary.
                var radius = station.Nearby ? 3.8f : 3.5f;
                station.Nearby = player != null && Vector2.Distance(player.transform.position, station.Data.WorldPosition) <= radius;
                var screen = _stationCamera.WorldToScreenPoint(station.Data.WorldPosition + Vector3.up * 2.6f);
                var visible = station.Nearby && screen.z > 0 && screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height;
                Show(station.Root, visible);
                if (!visible) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_safeArea, screen, null, out var point);
                var translated = GameLocalization.Translate(station.Text.text);
                var maxWidth = GameLocalization.IsEnglish ? Mathf.Min(460, _safeArea.rect.width * .45f) : 280;
                var width = Mathf.Clamp(station.Text.GetPreferredValues(translated).x + 12, 120, maxWidth);
                var height = Mathf.Max(36, station.Text.GetPreferredValues(translated, width - 12, 0).y + 8);
                var bounds = new Rect(point.x - width * .5f, point.y + 8, width, height);
                if (_home.gameObject.activeInHierarchy && bounds.Overlaps(LocalRect(_home))) bounds.y = LocalRect(_home).yMin - height - 10;
                if (_subtitle.gameObject.activeInHierarchy && bounds.Overlaps(LocalRect(_subtitle))) bounds.y = LocalRect(_subtitle).yMax + 10;
                var area = _safeArea.rect;
                bounds.x = Mathf.Clamp(bounds.x, area.xMin, Mathf.Max(area.xMin, area.xMax - width));
                bounds.y = Mathf.Clamp(bounds.y, area.yMin, Mathf.Max(area.yMin, area.yMax - height));
                station.Root.sizeDelta = new Vector2(width, height);
                station.Root.anchoredPosition = bounds.center;
            }
        }

        private Rect LocalRect(RectTransform rect)
        {
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_safeArea, rect);
            return new Rect(bounds.min, bounds.size);
        }

        private void OnDisable()
        {
            _panelHandoff = false;
            RestoreHudLayout();
            ClearMenuNavigation();
            _archives?.Close(immediate: true);
            if (_panel != null) _panel.Close(immediate: true);
            if (_canvas != null) _canvas.enabled = false;
            MenuOpen = false; SubtitleVisible = false; _ready = false;
        }

        private static void Show(Transform element, bool visible)
        { if (element != null && element.gameObject.activeSelf != visible) element.gameObject.SetActive(visible); }
    }
}
