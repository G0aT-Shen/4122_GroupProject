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

    /// <summary>Canvas presentation of narrative data; the campaign owns pause and progression.</summary>
    public sealed partial class NarrativePresenter : MonoBehaviour
    {
        private const int NormalSortingOrder = 150, ArchiveSortingOrder = 250;
        private DrownedPortCampaign _campaign;
        private CampaignHudController _campaignHud;
        private HomeCanvasPanel _panel;
        private ArchiveCanvasView _archives;
        public ArchiveCanvasView Archives => _archives;
        private Canvas _canvas;
        private UnityEngine.UI.GraphicRaycaster _raycaster;
        private RectTransform _root, _safeArea, _home, _subtitle, _prompt;
        private TextMeshProUGUI _homeLabel, _promptText, _speaker, _subtitleText;
        private UnityEngine.UI.Button _archive, _return;
        private readonly List<RectTransform> _reservedAreas = new();
        private readonly List<RaycastResult> _pointerHits = new();
        private PointerEventData _pointer;
        private EventSystem _pointerSystem;
        private bool _homeVisible, _ready, _returnAvailable, _reservedSubtitleSpace;
        private int _lastCommandFrame = -1;
        private readonly Vector3[] _corners = new Vector3[4];

        private string _nearbyHint;

        public event Action<string> ActionRequested;
        public bool MenuOpen { get; private set; }
        public bool SubtitleVisible { get; private set; }
        public RectTransform Root => _root;
        public IReadOnlyList<RectTransform> ReservedAreas => _reservedAreas;
        public UnityEngine.UI.Button ArchiveButton => _archive;
        public UnityEngine.UI.Button ReturnButton => _return;
        public UnityEngine.UI.Button CloseButton => _archives?.IsOpen == true ? _archives.CloseButton : _panel?.CloseButton;
        public UnityEngine.UI.RawImage BossPortraitPlaceholder { get; private set; }
        public UnityEngine.UI.Button BossContinueButton { get; private set; }
        public DivineBlessingCanvasView BossDialogueView { get; private set; }
        public bool BossDialogueVisible => BossDialogueView != null && BossDialogueView.IsVisible;
        private bool _bossDialogueActive, _bossDialogueLastLine;
        private string _bossDialogueSpeaker, _bossDialogueText;
        private const string BishopSpeaker = "潮蚀主教";
        private Texture2D _bossDialoguePortrait;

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
            _panel.Initialize(() => Request("close"), NormalSortingOrder);
            _panel.ExternalNavigation = true;
            _panel.SetCloseLabel("Esc  /  返回");
            _canvas = GetComponent<Canvas>();
            _raycaster = GetComponent<UnityEngine.UI.GraphicRaycaster>();
            _safeArea = CanvasUi.Rect("NarrativeSafeArea", transform, Vector2.zero, Vector2.one,
                new Vector2(24, 24), new Vector2(-24, -24));
            var home = CanvasUi.Button("HomeMenuButton", _safeArea, "", () => Request("home_menu"));
            _home = (RectTransform)home.transform;
            HarborBrass.Frame(home.image);
            CanvasUi.Place(_home, Vector2.one, Vector2.one, new Vector2(-282, -68), Vector2.zero);
            var compass = HarborBrass.Compass(_home);
            CanvasUi.Place(compass.rectTransform, Vector2.zero, Vector2.up, new Vector2(16, 12), new Vector2(51, -12));
            _homeLabel = home.GetComponentInChildren<TextMeshProUGUI>();
            _homeLabel.font = CanvasUi.Font(true);
            HarborBrass.Size(_homeLabel, 29, 24);
            CanvasUi.Place(_homeLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(54, 5), new Vector2(-14, -5));
            var prompt = CanvasUi.Image("HomeInteraction", _safeArea, Color.white);
            _prompt = prompt.rectTransform;
            HarborBrass.Frame(prompt);
            _prompt.anchorMin = _prompt.anchorMax = _prompt.pivot = Vector2.one * .5f;
            _promptText = CanvasUi.Text("Interaction", _prompt, "", 26, HarborBrass.Ivory);
            _promptText.alignment = TextAlignmentOptions.Center;
            CanvasUi.Place(_promptText.rectTransform, Vector2.zero, Vector2.one, new Vector2(14, 3), new Vector2(-14, -3));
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
                new Vector2(-215, 26), new Vector2(-26, 80));
            _reservedAreas.AddRange(new[] { _home, _prompt, _subtitle, (RectTransform)_archive.transform, (RectTransform)_return.transform });
            Show(_home, false); Show(_subtitle, false); Show(_return.transform, false);
        }

        private void Request(string id)
        {
            if (!_ready || !isActiveAndEnabled || _lastCommandFrame == Time.frameCount || string.IsNullOrEmpty(id)) return;
            _lastCommandFrame = Time.frameCount;
            _campaign?.ConsumePresentationInput();
            ActionRequested?.Invoke(id);
        }

        public void ShowHomeStatus(string interactionHint, bool visible)
        {
            Initialize();
            _homeVisible = visible;
            _nearbyHint = _campaign?.PlayerInput?.PresentHint(interactionHint) ?? interactionHint ?? "";
            RefreshVisibility();
        }

        public void SetSubtitle(string speaker, string text, bool visible)
        {
            Initialize();
            _bossDialogueActive = false;
            _bossDialoguePortrait = null;
            BossDialogueView?.Hide();
            _speaker.text = speaker ?? "";
            _subtitleText.text = text ?? "";
            Show(_speaker.transform, !string.IsNullOrEmpty(speaker));
            SubtitleVisible = visible && !string.IsNullOrEmpty(text);
            RefreshVisibility();
            if (!SubtitleVisible) RestoreHudLayout();
        }

        public void ShowBossDialogue(string speaker, string text, bool lastLine, int phase)
        {
            Initialize();
            _bossDialogueActive = true;
            _bossDialogueSpeaker = speaker ?? "";
            _bossDialogueText = text ?? "";
            _bossDialogueLastLine = lastLine;
            _bossDialoguePortrait = speaker == BishopSpeaker
                ? Resources.Load<Texture2D>($"UI/Dialogue/bishop-phase-{Mathf.Clamp(phase, 1, 3)}")
                : null;
            SubtitleVisible = !string.IsNullOrEmpty(text);
            RestoreHudLayout();
            RefreshVisibility();
        }

        public void OpenHomeDirectory(int pages, int residue, int sanity)
        {
            Initialize();
            _archives?.Close();
            _panel.BeginSide("家中菜单", "海员检疫站");
            _menuCommands.Clear();
            foreach (var action in new[] { new NarrativeAction("archive", "调查档案"),
                         new NarrativeAction("settings", "设置"), new NarrativeAction("saves", "存档管理") })
            {
                var button = _panel.AddSideAction(action.Label, () => Request(action.Id));
                _menuCommands[button] = action.Id;
            }
            _panel.AddRule();
            _panel.AddStat("神谕残页", pages.ToString());
            _panel.AddStat("深潜残渣", residue.ToString());
            _panel.AddStat("下次出发理智", $"{sanity} / {sanity}");
            MenuOpen = true;
            RestoreHudLayout();
            RefreshVisibility();
            ArmMenuNavigation();
        }

        public void OpenPanel(string title, string body, IReadOnlyList<NarrativeAction> actions)
        {
            Initialize();
            _archives?.Close();
            _panel.Begin(title ?? "", "", "", false);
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
            MenuOpen = true;
            RestoreHudLayout();
            RefreshVisibility();
            ArmMenuNavigation();
        }

        public void ClosePanel()
        {
            if (!_ready) return;
            MenuOpen = false;
            _archives?.Close();
            _panel.Close();
            ClearMenuNavigation();
            RefreshVisibility();
        }

        public void ShowArchives(IReadOnlyList<NarrativeArchiveView> entries, string filter = null, string selectedId = null)
        {
            Initialize();
            _panel.Close();
            if (_archives == null)
            {
                _archives = gameObject.AddComponent<ArchiveCanvasView>();
                _archives.Initialize(Request);
            }
            _archives.Show(entries, filter, selectedId);
            MenuOpen = true;
            RestoreHudLayout();
            RefreshVisibility();
            ArmArchiveNavigation();
        }

        public void SelectArchive(string id, bool isRead, bool focus = false)
        {
            if (_archives == null) return;
            _archives.Select(id, isRead);
            if (!focus) return;
            var row = _archives.RecordButton(id);
            var index = _menuButtons.IndexOf(row);
            if (index < 0) return;
            _menuFocusIndex = index;
            PaintMenuFocus();
        }

        public void SetArchiveActions(params NarrativeAction[] actions)
        {
            _archives.SetActions(actions);
            ArmArchiveNavigation();
        }

        public void FilterArchives(string filter)
        {
            if (_archives?.IsOpen != true) return;
            _archives.Filter(filter);
            ArmArchiveNavigation();
        }

        public void SetReturnAvailable(bool available)
        {
            Initialize();
            _returnAvailable = available;
            bool investigation = _campaign?.PostVictoryInvestigation == true;
            CanvasUi.Place(_subtitle, new Vector2(.14f, 0), new Vector2(.86f, 0),
                new Vector2(0, investigation ? 98 : 220), new Vector2(0, investigation ? 220 : 414));
            CanvasUi.Place(_subtitleText.rectTransform, Vector2.zero, Vector2.one, new Vector2(26, 12),
                new Vector2(-26, investigation && string.IsNullOrEmpty(_speaker.text) ? -12 : -48));
            RefreshVisibility();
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
            if (_home.gameObject.activeInHierarchy) UpdateHomePrompt();
            ReserveHudSubtitleSpace();
        }

        internal bool DefeatRecordActive => _campaignHud != null && _campaignHud.Ready && _campaignHud.isActiveAndEnabled &&
            _campaign != null && !_campaign.InHome && _campaign.PlayerHealth != null && _campaign.PlayerHealth.IsDead;

        private void RefreshVisibility()
        {
            if (_root == null) return;
            // A seated ferry film is held at 200; interactive archives must render and raycast above it.
            var order = _archives?.IsOpen == true ? ArchiveSortingOrder : NormalSortingOrder;
            if (_canvas.sortingOrder != order) _canvas.sortingOrder = order;
            var blocked = MenuOpen || (_campaign != null && ((_campaign.StartMenu?.IsOpen ?? false) ||
                (_campaign.Narrative?.MenuOpen ?? false) || (_campaign.Narrative?.Travelling ?? false) ||
                _campaign.BlessingChoiceOpen || _campaign.BlessingPresentationActive || _campaign.RoomChoiceOpen ||
                _campaign.RoomSupplyOpen || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen));
            Show(_home, _homeVisible && !blocked);
            Show(_prompt, _homeVisible && !blocked && !string.IsNullOrEmpty(_nearbyHint));
            var subtitleBlocked = DefeatRecordActive || MenuOpen || (_campaign != null && ((_campaign.StartMenu?.IsOpen ?? false) ||
                (_campaign.Narrative?.Travelling ?? false) || _campaign.BlessingPresentationActive ||
                (_campaign.PresentationMenuOpen || _campaign.DebugPanelOpen)));
            Show(_subtitle, SubtitleVisible && !_bossDialogueActive && !subtitleBlocked);
            if (_bossDialogueActive && SubtitleVisible && !blocked && !subtitleBlocked)
            {
                var bishopSpeaking = _bossDialogueSpeaker == BishopSpeaker;
                BossDialogueView.ShowConversation(_bossDialogueSpeaker,
                    bishopSpeaking ? "潮 蚀 主 教" : "传 奇 调 查 员",
                    _bossDialogueText, _bossDialogueLastLine, !bishopSpeaking, _bossDialoguePortrait);
                BossDialogueView.SetGamepadHints(Gamepad.current != null &&
                    (Keyboard.current == null || Gamepad.current.lastUpdateTime > Keyboard.current.lastUpdateTime));
            }
            else BossDialogueView?.Hide();
            bool victoryModal = _campaign != null && _campaign.Victory && !_campaign.PostVictoryInvestigation;
            Show(_return.transform, _returnAvailable && !blocked && !victoryModal && !DefeatRecordActive);
            Show(_archive.transform, !blocked && !_bossDialogueActive && (_campaign == null || (!_campaign.InHome &&
                !_campaign.PlayerHealth.IsDead && !_campaign.Victory && !_campaign.InBossFight && !_campaign.UsesCompactRoomHud)));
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

        private void UpdateHomePrompt()
        {
            var pad = _campaignHud != null && _campaignHud.UsingGamepad;
            _homeLabel.text = pad ? "家中菜单  /  Start" : "家中菜单  /  Esc";
            if (!_prompt.gameObject.activeSelf || _campaign == null) return;
            var displayed = GameLocalization.Translate(_nearbyHint);
            if (pad && displayed.StartsWith("E", StringComparison.Ordinal)) displayed = "X" + displayed.Substring(1);
            _promptText.text = displayed;
            var area = _safeArea.rect;
            var width = Mathf.Min(area.width, _promptText.GetPreferredValues(displayed).x + 42);
            var height = Mathf.Max(52, _promptText.GetPreferredValues(displayed, width - 28, 0).y + 12);
            var world = _campaign.PlayerObject.transform.position + Vector3.up * 1.95f;
            var screen = _campaign.RoomCamera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_safeArea, screen, null, out var point);
            var bounds = new Rect(point.x - width / 2, point.y + 8, width, height);
            if (_subtitle.gameObject.activeInHierarchy && bounds.Overlaps(LocalRect(_subtitle)))
                bounds.y = LocalRect(_subtitle).yMax + 8;
            bounds.x = Mathf.Clamp(bounds.x, area.xMin, area.xMax - width);
            bounds.y = Mathf.Clamp(bounds.y, area.yMin, area.yMax - height);
            if (bounds.Overlaps(LocalRect(_home))) bounds.y = LocalRect(_home).yMin - height - 8;
            _prompt.sizeDelta = bounds.size;
            _prompt.anchoredPosition = bounds.center;
        }

        private Rect LocalRect(RectTransform rect)
        {
            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(_safeArea, rect);
            return new Rect(bounds.min, bounds.size);
        }

        private void OnDisable()
        {
            RestoreHudLayout();
            ClearMenuNavigation();
            _archives?.Close();
            if (_panel != null) _panel.Close();
            if (_canvas != null) _canvas.enabled = false;
            MenuOpen = false; SubtitleVisible = false; _ready = false;
        }

        private static void Show(Transform element, bool visible)
        { if (element != null && element.gameObject.activeSelf != visible) element.gameObject.SetActive(visible); }
    }
}
