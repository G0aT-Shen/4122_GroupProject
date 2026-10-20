using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Whisper.Levels;

namespace Whisper.Presentation
{
    public readonly struct NarrativeAction
    {
        public readonly string Id;
        public readonly string Label;
        public readonly bool Enabled;

        public NarrativeAction(string id, string label, bool enabled = true)
        { Id = id; Label = label; Enabled = enabled; }
    }

    public readonly struct NarrativeArchiveView
    {
        public readonly string Id;
        public readonly string Title;
        public readonly string Summary;

        public NarrativeArchiveView(string id, string title, string summary)
        { Id = id; Title = title; Summary = summary; }
    }

    public readonly struct HomeStationLabel
    {
        public readonly string Id;
        public readonly string Name;
        public readonly Vector3 WorldPosition;

        public HomeStationLabel(string id, string name, Vector3 worldPosition)
        { Id = id; Name = name; WorldPosition = worldPosition; }
    }

    /// <summary>Displays narrative data; the campaign owns interaction, pause, and progression.</summary>
    public sealed class NarrativePresenter : MonoBehaviour
    {
        private const string ResourcePath = "UI/Narrative";
        private static PanelSettings _sharedPanel;
        private UIDocument _document;
        private DrownedPortCampaign _campaign;
        private CampaignHudController _campaignHud;
        private bool _reservedSubtitleSpace;
        private VisualElement _root, _safeArea, _home, _subtitle, _shade, _entries, _actions, _stationRoot;
        private Label _homeSummary, _speaker, _subtitleText, _panelTitle, _panelText;
        private Button _archive, _return, _close;
        private ScrollView _body;
        private Camera _stationCamera;
        private readonly List<StationView> _stations = new();
        private bool _homeVisible;
        private bool _ready;
        private bool _returnAvailable;
        private int _lastCommandFrame = -1;
        private int _screenWidth = -1, _screenHeight = -1;
        private Rect _safeRect;
        private bool _layoutDirty = true;

        private sealed class StationView
        {
            public HomeStationLabel Data;
            public Label Label;
        }

        public event Action<string> ActionRequested;
        public bool MenuOpen { get; private set; }
        public bool SubtitleVisible { get; private set; }

        public bool PointerOverUi
        {
            get
            {
                if (!_ready || !isActiveAndEnabled) return false;
                if (MenuOpen) return true;
                if (Mouse.current == null || _root.panel == null) return false;
                var pointer = Mouse.current.position.ReadValue();
                pointer.y = Screen.height - pointer.y;
                var hit = _root.panel.Pick(RuntimePanelUtils.ScreenToPanel(_root.panel, pointer));
                return hit != null && hit != _root && _root.Contains(hit);
            }
        }

        public static NarrativePresenter Install(GameObject owner)
        {
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            var existing = owner.GetComponentInChildren<NarrativePresenter>(true);
            if (existing != null) return existing;
            var tree = Resources.Load<VisualTreeAsset>(ResourcePath);
            var theme = Resources.Load<ThemeStyleSheet>("UI/CampaignTheme");
            if (tree == null || theme == null)
            {
                Debug.LogError("Narrative UI resources are unavailable.", owner);
                return null;
            }
            if (_sharedPanel == null)
            {
                _sharedPanel = ScriptableObject.CreateInstance<PanelSettings>();
                _sharedPanel.name = "Whisper narrative panel";
                _sharedPanel.themeStyleSheet = theme;
                _sharedPanel.sortingOrder = 150;
                _sharedPanel.scaleMode = PanelScaleMode.ConstantPixelSize;
                _sharedPanel.scale = Mathf.Clamp(Screen.height / 900f, .85f, 2f);
            }
            var view = new GameObject("Narrative UI Toolkit");
            view.SetActive(false);
            view.transform.SetParent(owner.transform, false);
            var document = view.AddComponent<UIDocument>();
            document.panelSettings = _sharedPanel;
            document.sortingOrder = 150;
            document.visualTreeAsset = tree;
            var presenter = view.AddComponent<NarrativePresenter>();
            presenter._document = document;
            presenter._campaign = owner.GetComponentInParent<DrownedPortCampaign>();
            presenter._campaignHud = owner.GetComponentInChildren<CampaignHudController>(true);
            if (presenter._campaignHud == null && owner.transform.parent != null)
                presenter._campaignHud = owner.transform.parent.GetComponentInChildren<CampaignHudController>(true);
            view.SetActive(true);
            presenter.Initialize();
            return presenter;
        }

        private void OnEnable()
        {
            if (_document != null) Initialize();
        }

        private void Initialize()
        {
            if (_ready || _document == null) return;
            var documentRoot = _document.rootVisualElement;
            _root = documentRoot?.Q("narrativeRoot");
            if (_root == null) return;
            documentRoot.pickingMode = PickingMode.Ignore;
            _root.style.display = DisplayStyle.Flex;
            if (CrispHud.Font != null) _root.style.unityFont = CrispHud.Font;
            _safeArea = _root.Q("narrativeSafeArea");
            _home = _root.Q("narrativeHomeStatus");
            _homeSummary = _root.Q<Label>("narrativeHomeSummary");
            _subtitle = _root.Q("narrativeSubtitle");
            _speaker = _root.Q<Label>("narrativeSpeaker");
            _subtitleText = _root.Q<Label>("narrativeSubtitleText");
            _shade = _root.Q("narrativeShade");
            _panelTitle = _root.Q<Label>("narrativePanelTitle");
            _panelText = _root.Q<Label>("narrativePanelText");
            _entries = _root.Q("narrativePanelEntries");
            _actions = _root.Q("narrativePanelActions");
            _body = _root.Q<ScrollView>("narrativePanelBody");
            _stationRoot = _root.Q("narrativeStationLabels");
            _archive = _root.Q<Button>("narrativeArchive");
            _return = _root.Q<Button>("narrativeReturn");
            _close = _root.Q<Button>("narrativePanelClose");
            _archive.clicked += ArchiveRequested;
            _return.clicked += ReturnRequested;
            _close.clicked += CloseRequested;
            _shade.RegisterCallback<PointerDownEvent>(StopPointer);
            _shade.RegisterCallback<PointerUpEvent>(StopPointer);
            _shade.RegisterCallback<ClickEvent>(StopPointer);
            _shade.RegisterCallback<WheelEvent>(StopPointer);
            _ready = true;
            _layoutDirty = true;
            RefreshArchiveVisibility();
        }

        private static void StopPointer<T>(T evt) where T : EventBase<T>, new() => evt.StopPropagation();
        private void ArchiveRequested() => Request("archive");
        private void ReturnRequested() => Request("return_home");
        private void CloseRequested() => Request("close");

        private void Request(string id)
        {
            if (_lastCommandFrame == Time.frameCount || string.IsNullOrEmpty(id)) return;
            _lastCommandFrame = Time.frameCount;
            ActionRequested?.Invoke(id);
        }

        public void ShowHomeStatus(string summary, bool visible)
        {
            Initialize();
            if (!_ready) return;
            _homeVisible = visible;
            _homeSummary.text = summary ?? "";
            Show(_home, visible);
            Show(_stationRoot, visible && !MenuOpen);
        }

        public void SetSubtitle(string speaker, string text, bool visible)
        {
            Initialize();
            if (!_ready) return;
            _speaker.text = speaker ?? "";
            _subtitleText.text = text ?? "";
            Show(_speaker, !string.IsNullOrEmpty(speaker));
            SubtitleVisible = visible && !string.IsNullOrEmpty(text);
            Show(_subtitle, SubtitleVisible && !MenuOpen);
            if (!SubtitleVisible) RestoreHudLayout();
        }

        public void OpenPanel(string title, string body, IReadOnlyList<NarrativeAction> actions)
        {
            Initialize();
            if (!_ready) return;
            _panelTitle.text = title ?? "";
            _panelText.text = body ?? "";
            Show(_panelText, !string.IsNullOrEmpty(body));
            _entries.Clear();
            _actions.Clear();
            Button first = null;
            if (actions != null)
                for (var i = 0; i < actions.Count; i++)
                {
                    var action = actions[i];
                    var button = MakeButton(action.Label, action.Id, action.Enabled);
                    if (first == null && action.Enabled) first = button;
                    _actions.Add(button);
                }
            Open(first);
        }

        public void ClosePanel()
        {
            if (!_ready) return;
            MenuOpen = false;
            Show(_shade, false);
            Show(_stationRoot, _homeVisible);
            Show(_subtitle, SubtitleVisible);
            Show(_return, _returnAvailable);
            _archive.SetEnabled(true);
            if (RefreshArchiveVisibility()) _archive.Focus();
        }

        public void ShowArchives(IReadOnlyList<NarrativeArchiveView> entries)
        {
            OpenPanel("档案", entries == null || entries.Count == 0
                ? "还没有带回证据。港口留下的残章与神名，会收在这里。"
                : "已收录的见闻。即使错过了当时的低语，也可以在这里重读。", null);
            if (!_ready || entries == null) return;
            Button first = null;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var card = new VisualElement();
                card.AddToClassList("narrative-archive-entry");
                var title = new Label(entry.Title ?? "");
                title.AddToClassList("narrative-title");
                card.Add(title);
                if (!string.IsNullOrEmpty(entry.Summary))
                {
                    var summary = new Label(entry.Summary);
                    summary.AddToClassList("narrative-muted");
                    card.Add(summary);
                }
                var button = MakeButton("阅读", "read:" + entry.Id, true);
                if (first == null) first = button;
                card.Add(button);
                _entries.Add(card);
            }
            FocusSoon(first ?? _close);
        }

        private Button MakeButton(string label, string command, bool enabled)
        {
            var button = new Button(() => Request(command)) { text = label ?? "", focusable = true };
            button.AddToClassList("narrative-button");
            button.SetEnabled(enabled);
            return button;
        }

        private void Open(Button first)
        {
            MenuOpen = true;
            Show(_shade, true);
            Show(_stationRoot, false);
            Show(_subtitle, false);
            Show(_return, false);
            RestoreHudLayout();
            _archive.SetEnabled(false);
            RefreshArchiveVisibility();
            _body.scrollOffset = Vector2.zero;
            FocusSoon(first ?? _close);
        }

        private void FocusSoon(Button button)
        {
            _root.schedule.Execute(() =>
            {
                if (MenuOpen && button.panel != null && button.enabledInHierarchy) button.Focus();
            });
        }

        public void SetReturnAvailable(bool available)
        {
            Initialize();
            if (!_ready) return;
            _returnAvailable = available;
            Show(_return, available && !MenuOpen);
            _root.EnableInClassList("narrative-return-available", available);
        }

        public void SetStationLabels(IReadOnlyList<HomeStationLabel> labels, Camera camera)
        {
            Initialize();
            if (!_ready) return;
            _stationCamera = camera;
            var count = labels?.Count ?? 0;
            while (_stations.Count > count)
            {
                var last = _stations.Count - 1;
                _stations[last].Label.RemoveFromHierarchy();
                _stations.RemoveAt(last);
            }
            for (var i = 0; i < count; i++)
            {
                if (i >= _stations.Count)
                {
                    var label = new Label { pickingMode = PickingMode.Ignore };
                    label.AddToClassList("narrative-station-label");
                    _stationRoot.Add(label);
                    _stations.Add(new StationView { Label = label });
                }
                _stations[i].Data = labels[i];
                _stations[i].Label.text = labels[i].Name ?? "";
            }
            UpdateStationPositions();
        }

        private void LateUpdate()
        {
            if (!_ready) Initialize();
            if (!_ready) return;
            if (_layoutDirty || Screen.width != _screenWidth || Screen.height != _screenHeight || Screen.safeArea != _safeRect)
                RefreshLayout();
            if (_homeVisible && !MenuOpen) UpdateStationPositions();
            RefreshArchiveVisibility();
            ReserveHudSubtitleSpace();
        }

        private bool RefreshArchiveVisibility()
        {
            var blocked = MenuOpen;
            if (_campaign != null)
                blocked |= (_campaign.Narrative?.MenuOpen ?? false) || (_campaign.Narrative?.Travelling ?? false) || _campaign.BlessingChoiceOpen || _campaign.RoomChoiceOpen || _campaign.PresentationMenuOpen ||
                    _campaign.DebugPanelOpen || (!_campaign.InHome && (_campaign.PlayerHealth.IsDead || _campaign.Victory));
            Show(_archive, !blocked);
            return !blocked;
        }

        private void RefreshLayout()
        {
            if (_root.panel == null) return;
            _sharedPanel.scale = Mathf.Clamp(Screen.height / 900f, .85f, 2f);
            _screenWidth = Screen.width;
            _screenHeight = Screen.height;
            _safeRect = Screen.safeArea;
            _root.EnableInClassList("narrative-compact", Screen.width < 1100);
            var topLeft = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(_safeRect.xMin, Screen.height - _safeRect.yMax));
            var bottomRight = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(_safeRect.xMax, Screen.height - _safeRect.yMin));
            var screenBottomRight = RuntimePanelUtils.ScreenToPanel(_root.panel, new Vector2(Screen.width, Screen.height));
            _safeArea.style.left = topLeft.x + 16;
            _safeArea.style.top = topLeft.y + 16;
            _safeArea.style.right = Mathf.Max(16, screenBottomRight.x - bottomRight.x + 16);
            _safeArea.style.bottom = Mathf.Max(16, screenBottomRight.y - bottomRight.y + 16);
            _shade.style.paddingLeft = topLeft.x + 16;
            _shade.style.paddingTop = topLeft.y + 16;
            _shade.style.paddingRight = Mathf.Max(16, screenBottomRight.x - bottomRight.x + 16);
            _shade.style.paddingBottom = Mathf.Max(16, screenBottomRight.y - bottomRight.y + 16);
            _layoutDirty = false;
        }

        private void ReserveHudSubtitleSpace()
        {
            if (!SubtitleVisible || MenuOpen || _campaignHud == null || !_campaignHud.Ready)
            { RestoreHudLayout(); return; }
            if (_campaignHud.Root == null || _root.layout.height <= 0) return;
            var top = _subtitle.worldBound.yMin;
            if (float.IsNaN(top) || top <= 0) return;
            var hudHeight = _campaignHud.Root.rect.height;
            _campaignHud.SetModalBottomReserve(hudHeight * (1f - top / _root.layout.height) + 20);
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
            if (_stationCamera == null || _stationRoot.panel == null) return;
            for (var i = 0; i < _stations.Count; i++)
            {
                var station = _stations[i];
                var screen = _stationCamera.WorldToScreenPoint(station.Data.WorldPosition);
                var visible = screen.z > 0 && screen.x >= 0 && screen.x <= Screen.width && screen.y >= 0 && screen.y <= Screen.height;
                Show(station.Label, visible);
                if (!visible) continue;
                var point = RuntimePanelUtils.ScreenToPanel(_stationRoot.panel, new Vector2(screen.x, Screen.height - screen.y));
                var width = station.Label.layout.width;
                var height = station.Label.layout.height;
                if (float.IsNaN(width)) width = 0;
                if (float.IsNaN(height)) height = 0;
                var area = _safeArea.worldBound;
                var bounds = new Rect(point.x - width * .5f, point.y - height - 8, width, height);
                if (_homeVisible && bounds.Overlaps(_home.worldBound)) bounds.y = _home.worldBound.yMax + 8;
                if (SubtitleVisible && !MenuOpen && bounds.Overlaps(_subtitle.worldBound))
                    bounds.y = _subtitle.worldBound.yMin - height - 8;
                bounds.x = Mathf.Clamp(bounds.x, area.xMin, Mathf.Max(area.xMin, area.xMax - width));
                bounds.y = Mathf.Clamp(bounds.y, area.yMin, Mathf.Max(area.yMin, area.yMax - height));
                station.Label.style.left = bounds.x;
                station.Label.style.top = bounds.y;
            }
        }

        private void OnDisable()
        {
            if (!_ready) return;
            RestoreHudLayout();
            _archive.clicked -= ArchiveRequested;
            _return.clicked -= ReturnRequested;
            _close.clicked -= CloseRequested;
            _shade.UnregisterCallback<PointerDownEvent>(StopPointer);
            _shade.UnregisterCallback<PointerUpEvent>(StopPointer);
            _shade.UnregisterCallback<ClickEvent>(StopPointer);
            _shade.UnregisterCallback<WheelEvent>(StopPointer);
            _stationRoot.Clear();
            _stations.Clear();
            Show(_shade, false);
            Show(_subtitle, false);
            _archive.SetEnabled(true);
            _root.style.display = DisplayStyle.None;
            MenuOpen = false;
            SubtitleVisible = false;
            _ready = false;
        }

        private static void Show(VisualElement element, bool visible) =>
            element.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
