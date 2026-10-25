using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Narrative
{
    // Explicit overrides let automated fixtures use disposable profiles without touching player progress.
    public static class NarrativeRuntimeOptions
    {
        public static bool Enabled = true;
        public static string ProfilePathOverride;
    }

    [DefaultExecutionOrder(-190)]
    public sealed class CampaignNarrativeBridge : MonoBehaviour
    {
        private sealed class PendingLine
        {
            public StoryEntry Entry;
            public string Node;
            public BlessingGod? Introduction;
            public bool Important;
        }

        private readonly List<PendingLine> _queue = new();
        private readonly HashSet<string> _seenThisRun = new();
        private readonly HashSet<string> _pendingArchives = new();
        private readonly HashSet<BlessingGod> _pendingGods = new();
        private readonly List<HomeStationLabel> _labels = new();
        private DrownedPortCampaign _campaign;
        private NarrativeCatalog _catalog;
        private BlessingService _blessings;
        private PendingLine _current;
        private float _remaining;
        private int _lastInputFrame = -1;
        private string _roomClue;
        private GameObject _clueMarker;
        private Vector3 _cluePoint;
        private bool _quitting;
        private bool _bossPhaseSeen;
        private bool _debugRun;
        private NarrativeRunEndReason? _pendingEndReason;
        private bool _pendingCombatClear, _pendingBossDefeat;
        private readonly Dictionary<string, int> _pendingResidue = new();
        private Transform[] _playerVisuals;
        private Vector3[] _playerVisualScales;
        public const float HomePlayerVisualScale = .8f;

        public DrownedPortCampaign Campaign => _campaign;
        public NarrativeCatalog Catalog => _catalog;
        public NarrativeProgressService Progress { get; private set; }
        public NarrativePresenter Presenter { get; private set; }
        public HomeFacilityController Facilities { get; private set; }
        public HomeDepartureSequence Departure { get; private set; }
        public HomeWhitebox Home { get; private set; }
        public bool InHome { get; private set; }
        public bool MenuOpen => isActiveAndEnabled && gameObject.activeInHierarchy && ((Presenter?.MenuOpen ?? false) || (Facilities?.MenuOpen ?? false));
        public bool Travelling => Departure != null && Departure.Busy;
        public bool StoryOccupiesVoice => _current != null || MenuOpen || InHome || _campaign.BlessingChoiceOpen;
        public string CurrentLineId => _current?.Entry.Id;
        public bool IsDebugRun => _debugRun;
        public string ClueInteractionHint => !string.IsNullOrEmpty(_roomClue) &&
            Vector2.Distance(_campaign.PlayerObject.transform.position, _cluePoint) <= 1.9f ? "E · 调查遗留记录" : "";

        public static CampaignNarrativeBridge Install(DrownedPortCampaign campaign)
        {
            var owner = new GameObject("Narrative and home");
            owner.SetActive(false);
            owner.transform.SetParent(campaign.transform, false);
            var bridge = owner.AddComponent<CampaignNarrativeBridge>();
            bridge._campaign = campaign;
            bridge._playerVisuals = campaign.PlayerObject.GetComponentsInChildren<CA01VideoMotionTrial>(true)
                .Select(visual => visual.transform).ToArray();
            bridge._playerVisualScales = bridge._playerVisuals.Select(visual => visual.localScale).ToArray();
            bridge._catalog = NarrativeCatalog.LoadDefault();
            bridge.Progress = new NarrativeProgressService(new NarrativeProgressStore(NarrativeRuntimeOptions.ProfilePathOverride));
            if (!string.IsNullOrEmpty(bridge.Progress.State.ActiveRunId))
                bridge.Progress.EndRun(NarrativeRunEndReason.Interrupted);
            owner.SetActive(true);
            return bridge;
        }

        public void PresentationReady()
        {
            Presenter = NarrativePresenter.Install(gameObject);
            Presenter.ActionRequested += OnAction;
            Facilities = HomeFacilityController.Install(this);
            Facilities.MenuChanged += HomeMenuChanged;
            Facilities.ActionRequested += OnAction;
            Departure = gameObject.AddComponent<HomeDepartureSequence>();
            Departure.Initialize(this);
            if (InHome) Presenter.SetStationLabels(_labels, _campaign.RoomCamera);
            RefreshHome();
            if (!string.IsNullOrEmpty(Progress.LastError)) _campaign.ShowNotice("进度暂未写入，稍后可重试。", 5);
        }

        public bool BeginRun(bool debugRun = false)
        {
            if (!SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted)) return false;
            if (!debugRun && !Progress.BeginRun()) { ShowSaveError(); return false; }
            _debugRun = debugRun;
            Facilities?.Close();
            InHome = false; Home = null;
            SetHomePlayerScale(false);
            _seenThisRun.Clear(); _bossPhaseSeen = false;
            ClearLines();
            Presenter?.ClosePanel();
            Presenter?.ShowHomeStatus("", false);
            Presenter?.SetStationLabels(Array.Empty<HomeStationLabel>(), _campaign.RoomCamera);
            Presenter?.SetReturnAvailable(false);
            return true;
        }

        // Debug kills and boundary jumps invalidate all subsequent permanent triggers in that run.
        public void SuppressDebugProgress()
        {
            SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted);
            _debugRun = true;
        }

        private bool SettleRun(NarrativeRunEndReason reason)
        {
            if (!string.IsNullOrEmpty(Progress.State.ActiveRunId)) _pendingEndReason ??= reason;
            if (!FlushEarnedProgress()) return false;
            if (string.IsNullOrEmpty(Progress.State.ActiveRunId)) { _pendingEndReason = null; return true; }
            if (!Progress.EndRun(_pendingEndReason.Value)) { ShowSaveError(); return false; }
            _pendingEndReason = null;
            return true;
        }

        private bool FlushEarnedProgress()
        {
            foreach (var id in _pendingArchives.ToArray())
            {
                if (!Progress.HasArchive(id) && !Progress.CollectArchive(id)) { ShowSaveError(); return false; }
                _pendingArchives.Remove(id);
            }
            foreach (var god in _pendingGods.ToArray())
            {
                if (!Progress.IsGodKnown(god) && !Progress.RevealGod(god)) { ShowSaveError(); return false; }
                _pendingGods.Remove(god);
            }
            if (_pendingCombatClear)
            {
                if (Progress.State.ActiveRunEarnedPages == 0 && !Progress.RecordFirstCombatClear()) { ShowSaveError(); return false; }
                _pendingCombatClear = false;
            }
            if (_pendingBossDefeat)
            {
                if (!Progress.State.ActiveRunBossDefeated && !Progress.RecordBossDefeated()) { ShowSaveError(); return false; }
                _pendingBossDefeat = false;
            }
            foreach (var entry in _pendingResidue.ToArray())
            {
                if (!Progress.State.ActiveRunResidueSources.Contains(entry.Key) &&
                    !Progress.RecordDeepResidue(entry.Value, entry.Key)) { ShowSaveError(); return false; }
                _pendingResidue.Remove(entry.Key);
            }
            return true;
        }

        public void BindBlessings(BlessingService service)
        {
            if (_blessings != null) _blessings.OfferChanged -= OfferChanged;
            _blessings = service;
            if (_blessings != null) _blessings.OfferChanged += OfferChanged;
        }

        private void OfferChanged(BlessingOffer offer)
        {
            // The Canvas encounter owns introductions and reveals the name only after advancing.
        }

        public string GodIntroductionText(BlessingGod god) => _catalog.GodIntroduction(god)?.Text ?? "";

        public void CompleteGodIntroduction(BlessingGod god)
        {
            if (_debugRun || Progress.IsGodKnown(god)) return;
            _pendingGods.Add(god);
            FlushEarnedProgress();
        }

        public string DisplayGodName(BlessingGod god) => Progress.IsGodKnown(god) ? NarrativeCatalog.GodName(god) : "？？？";

        public bool HandleInput(Keyboard keyboard)
        {
            if (Presenter == null) return InHome;
            if (_campaign.PresentationInputConsumed) return true;
            if (Facilities?.MenuOpen == true) { Facilities.HandleInput(keyboard); return true; }
            if (Travelling) return true;
            if (Presenter.MenuOpen)
            {
                if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false)) OnAction("close");
                return true;
            }
            if (_campaign.PresentationMenuOpen || _campaign.DebugPanelOpen) return false;
            if (_campaign.BlessingChoiceOpen) return false;
            if ((keyboard?.tabKey.wasPressedThisFrame ?? false) || (Gamepad.current?.selectButton.wasPressedThisFrame ?? false))
            {
                OpenArchives(); return true;
            }
            if (!InHome) return false;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (Gamepad.current?.startButton.wasPressedThisFrame ?? false)) { OpenHomeMenu(); return true; }
            if ((keyboard?.eKey.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonWest.wasPressedThisFrame ?? false)) { Home?.TryInteract(); _campaign.ConsumePresentationInput(); }
            return true;
        }

        private void Update()
        {
            if (_campaign == null || Presenter == null) return;
            if (InHome) RefreshHome();
            if (!InHome && _campaign.ActiveBoss != null && _campaign.ActiveBoss.Phase >= 3 && !_bossPhaseSeen)
            {
                _bossPhaseSeen = true; Queue("boss_phase3", true);
            }
            var ended = !InHome && (_campaign.PlayerHealth.IsDead || _campaign.Victory);
            Presenter.SetReturnAvailable(ended && !Presenter.MenuOpen);
            if (_campaign.BlessingChoiceOpen || (InHome && (MenuOpen || Travelling)))
            {
                Presenter.SetSubtitle("", "", false);
                return;
            }
            if (_current != null && !Presenter.SubtitleVisible)
                Presenter.SetSubtitle(_current.Entry.Speaker, _current.Entry.Text, true);
            var frozen = Presenter.MenuOpen || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen;
            if (_current != null && !frozen && (_current.Important || (!_campaign.BlessingChoiceOpen && !_campaign.RoomChoiceOpen)))
                _remaining -= Time.unscaledDeltaTime;
            if (_current != null && _remaining <= 0)
            {
                _current = null;
                Presenter.SetSubtitle("", "", false);
            }
            if (_current == null && !frozen)
            {
                while (_queue.Count > 0)
                {
                    var next = _queue[0];
                    if (!next.Important && (_campaign.BlessingChoiceOpen || _campaign.RoomChoiceOpen)) break;
                    _queue.RemoveAt(0);
                    if (!next.Important && next.Node != _campaign.CurrentNodeId) continue;
                    _current = next; _remaining = Mathf.Max(4, next.Entry.Text.Length * .12f);
                    Presenter.SetSubtitle(next.Introduction.HasValue ? "？？？" : next.Entry.Speaker, next.Entry.Text, true);
                    if (!_debugRun && next.Introduction.HasValue)
                    { _pendingGods.Add(next.Introduction.Value); FlushEarnedProgress(); }
                    break;
                }
            }
        }

        private void LateUpdate()
        {
            if (Presenter == null) return;
            _campaign.PlayerInput.PointerBlocked |= Presenter.PointerOverUi || MenuOpen || Travelling;
            if (!InHome || Home == null) return;
            if (Travelling && Departure.ControlsCamera) return;
            if (Facilities != null && Facilities.Assembly != null && Facilities.Assembly.ControlsCamera) return;
            var camera = _campaign.RoomCamera;
            var bounds = Home.WorldBounds;
            camera.rect = new Rect(0, 0, 1, 1);
            camera.orthographicSize = Mathf.Max(bounds.extents.y + .8f, (bounds.extents.x + .8f) / Mathf.Max(.1f, camera.aspect));
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, camera.transform.position.z);
        }

        public void RoomEntered(string kind, string node)
        {
            _roomClue = null; _clueMarker = null;
            // Ambient lines belong to their scene; important queued lines survive modal screens only.
            _queue.RemoveAll(line => !line.Important && line.Node != node);
            if (_current != null && !_current.Important && _current.Node != node) ClearCurrent();
            if (kind == "boss")
            {
                Collect("evidence_chapel_margin");
                SetRoomClue("evidence_chapel_margin");
                Queue("boss_arrival", true);
            }
            else if (kind == "rest") SetRoomClue("evidence_medical_notes");
        }

        public void CombatCleared(string kind)
        {
            if (kind == "elite" && !_debugRun)
            { _pendingResidue[_campaign.CurrentNodeId] = 3; FlushEarnedProgress(); }
            if (kind == "combat")
            {
                if (!_debugRun) { _pendingCombatClear = true; FlushEarnedProgress(); }
                if (!Progress.HasArchive("evidence_missing_register"))
                {
                    ExamineEvidence("evidence_missing_register");
                    SetRoomClue("evidence_missing_register");
                }
            }
        }

        public void RoomCleared(string kind, string node)
        {
            if (kind == "rest") ExamineEvidence("evidence_medical_notes");
            if (kind == "boss")
            {
                if (!_debugRun) SettleRun(NarrativeRunEndReason.Victory);
                Queue("boss_victory", true);
            }
        }

        public void BossDefeated()
        {
            if (_debugRun) return;
            var first = !Progress.State.BossDefeated;
            _pendingBossDefeat = true;
            _pendingResidue[_campaign.CurrentNodeId] = 5;
            FlushEarnedProgress();
            if (first && Progress.State.BossDefeated) Queue("fragment_03", true);
        }

        public void PlayerDied()
        {
            if (InHome) return;
            var before = Progress.State.DeathCount;
            if (!_debugRun) SettleRun(NarrativeRunEndReason.Death);
            ClearLines(); Queue("run_death", true);
            if (Progress.State.DeathCount > before && Progress.State.DeathCount <= 2)
                Queue(Progress.State.DeathCount == 1 ? "fragment_01" : "fragment_02", true);
        }

        private bool Collect(string id)
        {
            if (_debugRun) return false;
            if (Progress.HasArchive(id)) return false;
            var added = Progress.CollectArchive(id);
            if (added) _pendingArchives.Remove(id); else _pendingArchives.Add(id);
            if (!added && !string.IsNullOrEmpty(Progress.LastError)) ShowSaveError();
            return added;
        }

        public bool ExamineEvidence(string id)
        {
            var entry = _catalog.GetArchive(id);
            if (entry == null) return false;
            var added = Collect(id);
            if (added || _seenThisRun.Add("examine:" + id)) Queue(id, false);
            return true;
        }

        private void SetRoomClue(string id)
        {
            _roomClue = id;
            _cluePoint = _campaign.RoomCluePosition;
            if (_campaign.CurrentRoomObject == null) return;
            _clueMarker = new GameObject("调查物 · " + id);
            _clueMarker.transform.SetParent(_campaign.CurrentRoomObject.transform, false);
            _clueMarker.transform.position = _cluePoint;
            var renderer = _clueMarker.AddComponent<SpriteRenderer>();
            renderer.sprite = Resources.Load<Sprite>("Courtyard/interact");
            renderer.color = new Color(.9f, .83f, .62f);
            renderer.sortingOrder = 1800;
            _clueMarker.transform.localScale = Vector3.one * .7f;
        }

        public bool TryRoomClueInteraction()
        {
            if (string.IsNullOrEmpty(_roomClue) || Vector2.Distance(_campaign.PlayerObject.transform.position, _cluePoint) > 1.9f) return false;
            ExamineEvidence(_roomClue);
            OpenArchive(_roomClue);
            if (Progress.HasArchive(_roomClue))
            {
                _roomClue = null;
                if (_clueMarker != null) Destroy(_clueMarker);
            }
            return true;
        }

        public void ReturnHome()
        {
            Departure?.Cancel();
            Facilities?.Close();
            var starting = _campaign.CurrentRoomObject == null && Home == null;
            if (!SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted) && !starting) return;
            _debugRun = false;
            InHome = true;
            ClearLines();
            Presenter?.ClosePanel();
            var parent = _campaign.PrepareHomeWorld();
            SetHomePlayerScale(true);
            Home = HomeWhitebox.Create(parent, _campaign.PlayerObject.transform);
            Home.Interacted += OnHomeInteracted;
            _campaign.PlayerObject.transform.position = Home.ArrivalPoint;
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            _labels.Clear();
            foreach (var station in Home.Stations)
                if (station.Id == "clinic" || station.Id == "shrine" || station.Id == "study" || station.Id == "pier")
                    _labels.Add(new HomeStationLabel(station.Id, station.Name, station.Position));
            Presenter?.SetStationLabels(_labels, _campaign.RoomCamera);
            Collect("profile_nate_ward");
            RefreshHome();
            _campaign.RefreshNarrativeControls();
            _campaign.ConsumePresentationInput();
        }

        private void SetHomePlayerScale(bool inHome)
        {
            if (_playerVisuals == null) return;
            // Scale the foot-pivot artwork, leaving body clearance independent of presentation.
            for (var i = 0; i < _playerVisuals.Length; i++)
                if (_playerVisuals[i] != null)
                    _playerVisuals[i].localScale = _playerVisualScales[i] * (inHome ? HomePlayerVisualScale : 1f);
        }

        private void RefreshHome()
        {
            if (!InHome || Home == null) return;
            Home.SetProgress(Progress.State.SanUpgrade > 0, Progress.State.Archives.Count, Progress.State.BossDefeated);
            if (Presenter == null) return;
            Presenter.ShowHomeStatus($"神谕残页 {Progress.State.OraclePages} · 深潜残渣 {Progress.State.DeepResidue} · 下次出发理智 {Progress.NextRunSanMaximum}/{Progress.NextRunSanMaximum}\n{Home.InteractionHint}", !MenuOpen && !Travelling);
        }

        private void HomeMenuChanged()
        {
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;
            MenuChanged();
            if (InHome && Departure != null && Departure.AwaitingDeparture && Facilities?.MenuOpen == false)
                Departure.Disembark();
            RefreshHome();
        }

        private void OnHomeInteracted(string id)
        {
            if (Travelling || MenuOpen || !InHome) return;
            if (id == "study" || id == "pier") Collect("home_clocktower_sketch");
            if (id == "pier")
            {
                Departure?.Board(() => Facilities.Open("pier"));
                return;
            }
            Facilities?.Open(id);
        }

        private void OpenHomeMenu() => OpenPanel("家", "灯还亮着。船系在原来的地方。",
            new NarrativeAction("archive", "调查档案"), new NarrativeAction("settings", "设置"));

        private void OpenLamp()
        {
            var upgraded = Progress.State.SanUpgrade > 0;
            OpenPanel("潮灯", upgraded ? "灯架上的新铜线已经固定。\n\n理智上限成长 +5，下一局生效。" :
                $"一截干燥的灯芯放在灯罩旁。\n\n添灯芯：1 张神谕残页，永久理智上限 +5。\n现有残页：{Progress.State.OraclePages}",
                new NarrativeAction("buy_san", upgraded ? "灯芯已添" : "添灯芯 · 1 残页", !upgraded && Progress.State.OraclePages >= 1));
        }

        private void OpenDeparture()
        {
            if (Collect("home_clocktower_sketch")) Queue("home_arrival", true);
            OpenPanel("鸦的渡口", "是他的笔迹。最后一页，停在钟楼下。\n\n" +
                $"奈特·沃德 · 传奇调查员\n下次出发：生命 {_campaign.PlayerHealth.Max} · 理智 {Progress.NextRunSanMaximum}\n路线：潮蚀庭院 → 潮蚀教区",
                new NarrativeAction("depart", "出发"), new NarrativeAction("read:home_clocktower_sketch", "查看钟楼草图"));
        }

        public void OpenArchives()
        {
            var views = _catalog.Archives.Where(entry => Progress.HasArchive(entry.Id))
                .Select(entry => new NarrativeArchiveView(entry.Id, entry.Title,
                    Progress.State.ReadArchives.Contains(entry.Id) ? entry.Category : entry.Category + " · 未读")).ToList();
            Presenter.ShowArchives(views);
            MenuChanged();
        }

        private void OpenArchive(string id)
        {
            var entry = _catalog.GetArchive(id);
            if (entry == null || !Progress.HasArchive(id)) return;
            if (!_debugRun && !Progress.MarkRead(id) && !string.IsNullOrEmpty(Progress.LastError)) ShowSaveError();
            OpenPanel(entry.Title, entry.Text, new NarrativeAction("archive", "返回档案"));
        }

        private void OpenPanel(string title, string body, params NarrativeAction[] actions)
        {
            Presenter?.OpenPanel(title, body, actions);
            MenuChanged();
        }

        private void MenuChanged()
        {
            _campaign.ConsumePresentationInput();
            _campaign.RefreshNarrativeControls();
        }

        private void OnAction(string action)
        {
            if (_lastInputFrame == Time.frameCount) return;
            _lastInputFrame = Time.frameCount;
            if (action.StartsWith("read:", StringComparison.Ordinal)) { OpenArchive(action.Substring(5)); return; }
            switch (action)
            {
                case "close": Presenter.ClosePanel(); MenuChanged(); break;
                case "archive": OpenArchives(); break;
                case "depart":
                    if (!InHome) break;
                    Presenter.ClosePanel();
                    if (Departure != null && Departure.AwaitingDeparture)
                    {
                        Departure.Depart();
                        Facilities?.Close();
                    }
                    else Departure?.Board(() => Facilities.Open("pier"));
                    MenuChanged(); break;
                case "buy_san":
                    if (!InHome) break;
                    if (!Progress.TryPurchaseSanUpgrade() && !string.IsNullOrEmpty(Progress.LastError)) ShowSaveError();
                    RefreshHome(); OpenLamp(); break;
                case "return_home": ReturnHome(); break;
                case "settings":
                    Facilities?.Close(); Presenter.ClosePanel(); MenuChanged();
                    _campaign.GetComponentInChildren<CampaignHudController>()?.OpenSettings(); break;
            }
        }

        private void Queue(string id, bool important)
        {
            var entry = _catalog.GetLine(id);
            if (entry == null || !_seenThisRun.Add("line:" + id)) return;
            var pending = new PendingLine { Entry = entry, Node = _campaign.CurrentNodeId, Important = important };
            if (important) _queue.Insert(0, pending); else _queue.Add(pending);
        }

        private void ClearCurrent() { _current = null; Presenter?.SetSubtitle("", "", false); }
        private void ClearLines() { _queue.Clear(); ClearCurrent(); }
        private void ShowSaveError() => _campaign.ShowNotice("进度暂未写入，请保留游戏并稍后重试。", 5);

        private void OnApplicationQuit()
        {
            _quitting = true;
            if (Progress != null) SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted);
        }

        private void OnDestroy()
        {
            SetHomePlayerScale(false);
            if (_blessings != null) _blessings.OfferChanged -= OfferChanged;
            if (Presenter != null) Presenter.ActionRequested -= OnAction;
            if (Facilities != null) { Facilities.MenuChanged -= HomeMenuChanged; Facilities.ActionRequested -= OnAction; }
            if (!_quitting && Progress != null) SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted);
        }
    }
}
