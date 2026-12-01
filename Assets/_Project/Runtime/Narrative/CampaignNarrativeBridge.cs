using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Presentation;
using Whisper.Core;

namespace Whisper.Narrative
{
    // Explicit overrides let automated fixtures use disposable profiles without touching player progress.
    public static class NarrativeRuntimeOptions
    {
        public static bool Enabled = true;
        public static bool ShowStartMenu = true;
        public static bool ShowOpeningFilm = true;
        public static string ProfilePathOverride;
        public static string SaveRootOverride;
    }

    [DefaultExecutionOrder(-190)]
    public sealed partial class CampaignNarrativeBridge : MonoBehaviour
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
        private NarrativeProgressService _debugGodProgress;

        private sealed class SessionProgressStore : INarrativeProgressStore
        {
            private NarrativeProgress _state;
            public SessionProgressStore(NarrativeProgress state) => _state = state;
            public NarrativeProgress Load() => _state;
            public bool TrySave(NarrativeProgress progress, out string error)
            { _state = progress; error = ""; return true; }
        }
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
        private string _archiveReturnPage;
        private bool _bossPhaseSeen;
        private bool _debugRun;
        private NarrativeRunEndReason? _pendingEndReason;
        private bool _pendingCombatClear, _pendingBossDefeat;
        private readonly Dictionary<string, int> _pendingResidue = new();
        private readonly Queue<int> _pendingSanCollapseLosses = new();
        private Transform[] _playerVisuals;
        private Vector3[] _playerVisualScales;
        public const float HomePlayerVisualScale = .8f;

        public DrownedPortCampaign Campaign => _campaign;
        public NarrativeCatalog Catalog => _catalog;
        public NarrativeProgressService Progress { get; private set; }
        public NarrativeProgressService CurrentGodProgress => _debugRun ?
            (_debugGodProgress ??= new NarrativeProgressService(new SessionProgressStore(Progress.State))) : Progress;
        public NarrativePresenter Presenter { get; private set; }
        public HomeFacilityController Facilities { get; private set; }
        public SaveManagementController Saves { get; private set; }
        public HomeDepartureSequence Departure { get; private set; }
        public HomeWhitebox Home { get; private set; }
        public bool InHome { get; private set; }
        public bool MenuOpen => isActiveAndEnabled && gameObject.activeInHierarchy && ((Presenter?.MenuOpen ?? false) || (Facilities?.MenuOpen ?? false) || (Saves?.IsOpen ?? false));
        public bool Travelling => MovieSequenceActive || (Movies != null && Movies.Busy) || (Departure != null && Departure.Busy);
        public bool StoryOccupiesVoice => _current != null || MenuOpen || InHome || _campaign.BlessingChoiceOpen ||
            _campaign.BlessingPresentationActive;
        public string CurrentLineId => _current?.Entry.Id;
        public float CurrentLineRemainingSeconds => _current != null ? UnityEngine.Mathf.Max(0, _remaining) : 0;
        public bool IsDebugRun => _debugRun;
        public bool HasRoomClue => !_campaign.SanRecoveryVisit && !string.IsNullOrEmpty(_roomClue);
        public Vector3 CluePosition => _cluePoint;
        public string ClueInteractionHint => !string.IsNullOrEmpty(_roomClue) &&
            Vector2.Distance(_campaign.PlayerObject.transform.position, _cluePoint) <= 1.9f ? "E · 调查遗留记录" : InvestigationInteractionHint;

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
            Saves = SaveManagementController.Install(this);
            Saves.MenuChanged += MenuChanged;
            Movies = MovementMoviePlayer.Install(gameObject);
            Departure = gameObject.AddComponent<HomeDepartureSequence>();
            Departure.Initialize(this);
            RefreshHome();
            if (!string.IsNullOrEmpty(Progress.LastError)) _campaign.ShowNotice("进度暂未写入，稍后可重试。", 5);
        }

        private void OnEnable() => GameLocalization.Changed += RefreshCaptionLanguage;

        private void RefreshCaptionLanguage()
        {
            if (_current == null || IsBossLine(_current)) return;
            _remaining = Mathf.Max(4, GameLocalization.Translate(_current.Entry.Text).Length *
                (GameLocalization.IsEnglish ? .055f : .12f));
        }

        public bool BeginRun(bool debugRun = false)
        {
            if (!SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted)) return false;
            if (!debugRun && !Progress.BeginRun()) { ShowSaveError(); return false; }
            CancelMoviesForWorldChange();
            _defeatRunId = null;
            NewDefeatArchive = null;
            _debugRun = debugRun;
            _debugGodProgress = debugRun ? new NarrativeProgressService(new SessionProgressStore(Progress.State)) : null;
            Facilities?.Close();
            InHome = false; Home = null;
            SetHomePlayerScale(false);
            _seenThisRun.Clear(); _bossPhaseSeen = false; _bossDialoguePhase = 0;
            ClearLines();
            Presenter?.ClosePanel();
            Presenter?.ShowHomeStatus("", false);
            Presenter?.SetReturnAvailable(false);
            return true;
        }

        // Debug kills and boundary jumps invalidate all subsequent permanent triggers in that run.
        public void SuppressDebugProgress()
        {
            SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted);
            _debugGodProgress ??= new NarrativeProgressService(new SessionProgressStore(Progress.State));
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
            while (_pendingSanCollapseLosses.Count > 0)
            {
                if (!Progress.ApplySanCollapseLoss(_pendingSanCollapseLosses.Peek())) { ShowSaveError(); return false; }
                _pendingSanCollapseLosses.Dequeue();
            }
            return true;
        }

        public void ApplySanCollapseLoss()
        {
            if (_debugRun || string.IsNullOrEmpty(Progress.State.ActiveRunId)) return;
            var available = (long)Progress.State.ActiveRunDeepResidue;
            foreach (var entry in _pendingResidue)
                if (!Progress.State.ActiveRunResidueSources.Contains(entry.Key)) available += entry.Value;
            foreach (var loss in _pendingSanCollapseLosses) available = Math.Max(0, available - loss);
            var snapshot = (int)Math.Min(int.MaxValue, available);
            _pendingSanCollapseLosses.Enqueue(snapshot - SanGameplayRules.ResourcesAfterCollapse(snapshot));
            // Snapshot loss now so a failed write cannot tax a reward earned after this collapse.
            FlushEarnedProgress();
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

        public GodConversation NextGodConversation(BlessingGod god)
        {
            return _catalog.NextGodConversation(god, CurrentGodProgress.State);
        }

        public bool CompleteGodConversation(GodConversation conversation)
        {
            var service = CurrentGodProgress;
            if (service.CompleteGodConversation(conversation)) return true;
            if (!string.IsNullOrEmpty(service.LastError)) ShowSaveError();
            return false;
        }

        public void CompleteGodIntroduction(BlessingGod god)
        {
            if (_debugRun || Progress.IsGodKnown(god)) return;
            _pendingGods.Add(god);
            FlushEarnedProgress();
        }

        public string DisplayGodName(BlessingGod god) => CurrentGodProgress.IsGodKnown(god) ? NarrativeCatalog.GodName(god) : "？？？";

        public bool HandleInput(Keyboard keyboard)
        {
            if (Presenter == null) return InHome;
            if (_campaign.PresentationInputConsumed) return true;
            if (_campaign.RoomSupplyOpen) return false;
            if (Saves?.IsOpen == true) return true;
            if (_campaign.BossTransitionActive || MovieSequenceActive || Movies?.Busy == true) return true;
            if (Facilities?.MenuOpen == true) { Facilities.HandleInput(keyboard); return true; }
            if (Travelling) return true;
            if (Presenter.MenuOpen)
            {
                Presenter.HandleMenuInput(keyboard);
                return true;
            }
            if (Presenter.DefeatRecordActive || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen) return false;
            if (_campaign.BlessingChoiceOpen || _campaign.BlessingPresentationActive) return false;
            if (_campaign.PlayerInput.ArchivesPressed)
            {
                OpenArchives(); return true;
            }
            if (BossDialogueActive) { HandleBossDialogueInput(keyboard); return true; }
            if (!InHome) return false;
            if (_campaign.PlayerInput.PausePressed) { OpenHomeMenu(); return true; }
            if (_campaign.PlayerInput.InteractPressed) { Home?.TryInteract(); _campaign.ConsumePresentationInput(); }
            return true;
        }

        private void Update()
        {
            if (_campaign == null || Presenter == null) return;
            UpdateInvestigationAvailability();
            UpdateBossExchange();
            if (InHome) RefreshHome();
            if (!InHome && _campaign.ActiveBoss != null && _campaign.ActiveBoss.Phase >= 3 && !_bossPhaseSeen)
            {
                _bossPhaseSeen = true;
            }
            var ended = !InHome && (_campaign.PlayerHealth.IsDead || _campaign.Victory);
            Presenter.SetReturnAvailable(ended && !Presenter.MenuOpen);
            var hidden = (_campaign.BossTransitionActive && !_campaign.BossTransitions.RevealingWorld) || _campaign.SanRecoveryVisit || _campaign.BlessingChoiceOpen || _campaign.BlessingPresentationActive ||
                (InHome && (MenuOpen || Travelling));
            var frozen = _campaign.SanCollapseActive || Presenter.MenuOpen || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen;
            _campaign.Soundscape?.SetStoryDialoguePaused(hidden || frozen || (_campaign.RoomChoiceOpen && _current?.Important != true));
            if (hidden)
            {
                Presenter.SetSubtitle("", "", false);
                return;
            }
            if (_current != null && !Presenter.SubtitleVisible)
                PresentStoryLine(_current);
            if (_current != null && !IsBossLine(_current) && !frozen && (_current.Important || (!_campaign.BlessingChoiceOpen && !_campaign.RoomChoiceOpen)))
                _remaining -= Time.unscaledDeltaTime;
            var voiceRemaining = _campaign.Soundscape?.StoryDialogueRemainingSeconds ?? 0;
            if (_current != null && voiceRemaining > 0)
                _remaining = Mathf.Max(_remaining, voiceRemaining + .05f);
            if (_current != null && _remaining <= 0)
            {
                ClearCurrent();
            }
            if (_current == null && !frozen)
            {
                while (_queue.Count > 0)
                {
                    var next = _queue[0];
                    if (!next.Important && (_campaign.BlessingChoiceOpen || _campaign.RoomChoiceOpen)) break;
                    _queue.RemoveAt(0);
                    if (!next.Important && next.Node != _campaign.CurrentNodeId) continue;
                    _current = next; _remaining = Mathf.Max(4, GameLocalization.Translate(next.Entry.Text).Length * (GameLocalization.IsEnglish ? .055f : .12f));
                    PresentStoryLine(next);
                    StartStoryVoice(next);
                    if (!_debugRun && next.Introduction.HasValue)
                    { _pendingGods.Add(next.Introduction.Value); FlushEarnedProgress(); }
                    break;
                }
            }
            if (IsBossLine(_current) && Presenter.BossDialogueVisible)
                Presenter.BossDialogueView.SetInteractionEnabled(Time.unscaledTime >= _bossReadyAt);
            RefreshBossDialoguePause();
        }

        private void LateUpdate()
        {
            if (Presenter == null) return;
            _campaign.PlayerInput.PointerBlocked |= Presenter.PointerOverUi || MenuOpen || Travelling;
            if (!InHome || Home == null) return;
            if (Travelling && Departure.ControlsCamera) return;
            var camera = _campaign.RoomCamera;
            var bounds = Home.WorldBounds;
            camera.rect = new Rect(0, 0, 1, 1);
            var aspect = Mathf.Max(.1f, camera.aspect);
            var overview = Mathf.Max(bounds.extents.y + .8f, (bounds.extents.x + .8f) / aspect);
            // The ferry's boarding and conversation share a wider frame with both actors in view.
            var halfHeight = overview / (Departure?.Busy == true ? 1f : 1.36f);
            camera.orthographicSize = halfHeight;
            var target = bounds.center;
            if (Departure?.Busy != true)
            {
                var player = _campaign.PlayerObject.transform.position;
                var travelX = Mathf.Max(0, bounds.extents.x + .8f - halfHeight * aspect);
                var travelY = Mathf.Max(0, bounds.extents.y + .8f - halfHeight);
                target.x += Mathf.Clamp(player.x - target.x, -travelX, travelX);
                target.y += Mathf.Clamp(player.y - target.y, -travelY, travelY);
            }
            camera.transform.position = new Vector3(target.x, target.y, camera.transform.position.z);
        }

        public void RoomEntered(string kind, string node)
        {
            CancelMoviesForWorldChange();
            ClearRoomClue();
            ResetInvestigationRoom();
            ClearBossWords();
            // Ambient lines belong to their scene; important queued lines survive modal screens only.
            _queue.RemoveAll(line => !line.Important && line.Node != node);
            if (_current != null && !_current.Important && _current.Node != node) ClearCurrent();
            if (kind == "boss")
            {
                var firstVisit = !Progress.HasArchive(NarrativeCatalog.ChapelMargin);
                Collect(NarrativeCatalog.ChapelMargin);
                if (firstVisit) SetRoomClue(NarrativeCatalog.ChapelMargin);
                _bossDialoguePhase = System.Math.Max(1, _bossDialoguePhase);
                _bossExchangeStage = Progress.State.StoryStage;
                QueueBossBeat("Arrival");
            }
            else if (kind == "rest" && !Progress.HasArchive(NarrativeCatalog.MedicalNotes))
                SetRoomClue(NarrativeCatalog.MedicalNotes);
            RefreshInvestigationClues();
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
            RefreshInvestigationClues();
        }

        public void RoomCleared(string kind, string node)
        {
            if (kind == "rest" && !Progress.HasArchive(NarrativeCatalog.MedicalNotes))
                ExamineEvidence(NarrativeCatalog.MedicalNotes);
            if (kind == "boss")
            {
                if (!_debugRun) SettleRun(NarrativeRunEndReason.Victory);
                Queue(_bossExchangeStage == NarrativeStoryStage.Sealed ? "boss_victory_sealed" :
                    _bossExchangeStage == NarrativeStoryStage.FatherDeath ? "boss_victory_father_death" :
                    _bossExchangeStage == NarrativeStoryStage.FirstVictory ? "boss_victory_repeat" : "boss_victory", true);
            }
            RefreshInvestigationClues();
        }

        public void BossDefeated()
        {
            QueueBossBeat("Defeated");
            if (_debugRun) return;
            var first = !Progress.State.BossDefeated;
            _pendingBossDefeat = true;
            _pendingResidue[_campaign.CurrentNodeId] = 5;
            FlushEarnedProgress();
            if (first && Progress.State.BossDefeated) Queue("fragment_03", true);
        }

        private string _defeatRunId;
        public bool HasDefeatReceipt => !string.IsNullOrEmpty(_defeatRunId) && Progress.State.LastRunId == _defeatRunId &&
            Progress.State.LastRunEndReason == NarrativeRunEndReason.Death.ToString();
        public string NewDefeatArchive { get; private set; }

        public void PlayerDied()
        {
            if (InHome) return;
            _defeatRunId = _debugRun ? null : Progress.State.ActiveRunId;
            NewDefeatArchive = null;
            var before = Progress.State.DeathCount;
            string fragment = before == 0 ? NarrativeCatalog.Fragment01 : before == 1 ? NarrativeCatalog.Fragment02 : null;
            bool previouslyOwned = fragment != null && Progress.HasArchive(fragment);
            if (!_debugRun) SettleRun(NarrativeRunEndReason.Death);
            if (HasDefeatReceipt && fragment != null && !previouslyOwned && Progress.HasArchive(fragment)) NewDefeatArchive = fragment;
            ClearLines(); Queue("run_death", true);
            if (Progress.State.DeathCount > before && Progress.State.DeathCount <= 2)
                Queue(Progress.State.DeathCount == 1 ? "fragment_01" : "fragment_02", true);
        }

        private bool Collect(string id)
        {
            if (_debugRun) return false;
            if (Progress.HasArchive(id)) return false;
            var added = Progress.CollectArchive(id);
            if (added) _pendingArchives.Remove(id);
            // The final entry is a receipt for a physical action. A failed attempt must
            // be retried at the mechanism, never silently granted by a later flush.
            else if (id != InvestigationCatalog.FinalSeal) _pendingArchives.Add(id);
            if (!added && !string.IsNullOrEmpty(Progress.LastError)) ShowSaveError();
            return added;
        }

        public void ReportAcquisitionSaveError() => ShowSaveError();

        public bool ExamineEvidence(string id)
        {
            // The closing entry describes a completed physical action. Only its world
            // interaction can commit it; ordinary evidence callbacks cannot pre-collect it.
            if (id == InvestigationCatalog.FinalSeal || (_investigations?.Get(id)?.RequiresPreparedInvestigation ?? false)) return false;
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
            InvestigationArtifactView.Install(_clueMarker, "paper", false, _campaign, id);
        }

        private void ClearRoomClue()
        {
            _roomClue = null;
            if (_clueMarker != null)
            {
                _clueMarker.SetActive(false);
                Destroy(_clueMarker);
            }
            _clueMarker = null;
        }

        public bool TryRoomClueInteraction()
        {
            if (Travelling) return false;
            if (string.IsNullOrEmpty(_roomClue) || Vector2.Distance(_campaign.PlayerObject.transform.position, _cluePoint) > 1.9f)
                return TryInvestigationInteraction();
            var archiveId = _roomClue;
            ExamineEvidence(archiveId);
            if (Progress.HasArchive(archiveId))
            {
                ClearRoomClue();
                PresentInvestigation(() => OpenArchive(archiveId));
            }
            return true;
        }

        public void ReturnHome()
        {
            CancelMoviesForWorldChange();
            Departure?.Cancel();
            Facilities?.Close();
            var starting = _campaign.CurrentRoomObject == null && Home == null;
            var previousEndReason = _pendingEndReason;
            if (!SettleRun(previousEndReason ?? NarrativeRunEndReason.Interrupted) && !starting)
            {
                // A failed voluntary exit can be cancelled; the live run can still end in victory or death.
                _pendingEndReason = previousEndReason;
                return;
            }
            _debugRun = false;
            InHome = true;
            ResetInvestigationRoom();
            ClearLines();
            Presenter?.ClosePanel();
            var parent = _campaign.PrepareHomeWorld();
            SetHomePlayerScale(true);
            Home = HomeWhitebox.Create(parent, _campaign.PlayerObject.transform);
            Home.Interacted += OnHomeInteracted;
            _campaign.PlayerObject.transform.position = Home.ArrivalPoint;
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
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
            Presenter.ShowHomeStatus(Home.InteractionHint, !MenuOpen && !Travelling);
        }

        private void HomeMenuChanged()
        {
            if (!isActiveAndEnabled || !gameObject.activeInHierarchy) return;
            MenuChanged();
            if (InHome && Departure != null && Departure.AwaitingDeparture && Facilities?.MenuOpen == false && Presenter?.MenuOpen != true)
                Departure.Disembark();
            RefreshHome();
        }

        private void OnHomeInteracted(string id)
        {
            if (Travelling || MenuOpen || !InHome) return;
            if (id == "study" || id == "pier") Collect("home_clocktower_sketch");
            if (id == "pier")
            {
                Departure?.Board(() => Facilities.OpenNpc("ferryman"));
                return;
            }
            if (id == "clinic" || id == "doctor") { Facilities?.OpenNpc("doctor"); return; }
            Facilities?.Open(id);
        }

        private void OpenHomeMenu()
        {
            Presenter.OpenHomeDirectory(Progress.State.OraclePages, Progress.State.DeepResidue, Progress.NextRunSanMaximum);
            MenuChanged();
        }

        private void OpenLamp()
        {
            var level = Progress.State.SanUpgrade;
            var cost = Progress.NextSanUpgradeCost;
            OpenPanel("潮灯", $"灯芯等级：{level}\n下次出发理智上限：{Progress.NextRunSanMaximum}\n现有残页：{Progress.State.OraclePages}",
                new NarrativeAction("buy_san", $"添灯芯 · {cost} 残页", Progress.State.OraclePages >= cost));
        }

        private void OpenDeparture()
        {
            if (Collect("home_clocktower_sketch")) Queue("home_arrival", true);
            OpenPanel("鸦的渡口", (_catalog.GetLine("home_arrival")?.Text ?? "") + "\n\n" +
                $"奈特·沃德 · 传奇调查员\n下次出发：生命 {_campaign.PlayerHealth.Max} · 理智 {Progress.NextRunSanMaximum}\n路线：潮蚀庭院 → 潮蚀教区",
                new NarrativeAction("depart", "出发"), new NarrativeAction("read:home_clocktower_sketch", "查看钟楼草图"));
        }

        public void OpenArchives(string filter = null, string selectedId = null)
        {
            if (Presenter.Archives?.IsOpen != true)
            {
                _routeReadingPaid = false;
                _archiveReturnPage = Facilities?.MenuOpen == true ? Facilities.CurrentPage : null;
                _archiveMessage = null;
            }
            var views = _catalog.Archives.Where(entry => Progress.HasArchive(entry.Id))
                .Select(entry => new NarrativeArchiveView(entry.Id, entry.Title, entry.Category, entry.Text,
                    Progress.IsRead(entry.Id))).ToList();
            AddHomeArchiveEntries(views);
            Presenter.ShowArchives(views, filter, selectedId);
            Facilities?.Close();
            if (selectedId != null) OpenArchive(selectedId);
            else RefreshArchiveActions();
            MenuChanged();
        }

        private void OpenArchive(string id)
        {
            if (id.StartsWith(BestiaryCatalog.IdPrefix, StringComparison.Ordinal))
            {
                if (InHome && Presenter.Archives?.IsOpen == true && Presenter.Archives.CurrentFilter == BestiaryCatalog.Filter)
                    Presenter.SelectArchive(id, true, focus: true);
                return;
            }
            if (id == RouteArchiveId || id == ReviewArchiveId)
            {
                if (!InHome || (id == ReviewArchiveId && !Progress.State.BossDefeated)) return;
                if (Presenter.Archives?.IsOpen != true) { OpenArchives(id == RouteArchiveId ? "route" : "evidence", id); return; }
                Presenter.SelectArchive(id, true); RefreshArchiveActions(); return;
            }
            var entry = _catalog.GetArchive(id);
            if (entry == null || !Progress.HasArchive(id)) return;
            if (Presenter.Archives?.IsOpen != true) { OpenArchives(null, id); return; }
            if (!_debugRun && !Progress.IsRead(id) && !Progress.MarkRead(id) && !string.IsNullOrEmpty(Progress.LastError)) ShowSaveError();
            if (id == _roomClue && Progress.IsRead(id)) ClearRoomClue();
            Presenter.SelectArchive(id, Progress.IsRead(id));
            RefreshArchiveActions();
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
            if (action.StartsWith("archive_filter:", StringComparison.Ordinal))
            {
                var filter = action.Substring(15);
                if (Presenter.Archives?.IsOpen == true) Presenter.FilterArchives(filter);
                else OpenArchives(filter);
                if (filter == "route" && InHome) OpenArchive(RouteArchiveId);
                else RefreshArchiveActions();
                return;
            }
            switch (action)
            {
                case "archive_route":
                    if (InHome && HasRouteIntelFor(_campaign.NextDepartureSeed)) OpenArchives("route", RouteArchiveId);
                    break;
                case "research_route": ResearchRoute(); break;
                case "review_investigation": ReviewInvestigationInArchives(); break;
                case "boss_next":
                    AdvanceBossDialogue();
                    break;
                case "close":
                    var returnPage = Presenter.Archives?.IsOpen == true ? _archiveReturnPage : null;
                    _archiveReturnPage = null;
                    Presenter.ClosePanel();
                    if (returnPage != null && InHome) Facilities.Open(returnPage);
                    MenuChanged(); break;
                case "home_menu": if (InHome && !MenuOpen && !Travelling) OpenHomeMenu(); break;
                case "archive": OpenArchives(); break;
                case "saves": Saves.Open(); break;
                case "depart":
                    if (!InHome) break;
                    Presenter.ClosePanel();
                    if (Departure != null && Departure.AwaitingDeparture)
                    {
                        Departure.Depart();
                    }
                    else Departure?.Board(() => Facilities.OpenNpc("ferryman"));
                    MenuChanged(); break;
                case "buy_san":
                    if (!InHome) break;
                    if (!Progress.TryPurchaseSanUpgrade() && !string.IsNullOrEmpty(Progress.LastError)) ShowSaveError();
                    RefreshHome(); OpenLamp(); break;
                case "return_home": RequestReturnHome(); break;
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
            if (important)
            {
                var index = _queue.FindIndex(line => line.Entry.Category != BossDialogueCategory);
                _queue.Insert(index < 0 ? _queue.Count : index, pending);
            }
            else _queue.Add(pending);
        }

        private void ClearCurrent()
        {
            _current = null;
            _campaign?.Soundscape?.EndStoryDialogue();
            Presenter?.SetSubtitle("", "", false);
            RefreshBossDialoguePause();
        }
        private void ClearLines() { _queue.Clear(); ClearCurrent(); }
        private void ShowSaveError() => _campaign.ShowNotice("进度暂未写入，请保留游戏并稍后重试。", 5);

        private void OnApplicationQuit()
        {
            _quitting = true;
            if (Progress != null) SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted);
        }

        private void OnDestroy()
        {
            _campaign?.Soundscape?.EndStoryDialogue();
            SetHomePlayerScale(false);
            if (_blessings != null) _blessings.OfferChanged -= OfferChanged;
            if (Presenter != null) Presenter.ActionRequested -= OnAction;
            if (Facilities != null) { Facilities.MenuChanged -= HomeMenuChanged; Facilities.ActionRequested -= OnAction; }
            if (!_quitting && Progress != null) SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Interrupted);
        }

        private void OnDisable()
        {
            CancelMovies();
            GameLocalization.Changed -= RefreshCaptionLanguage;
            ClearBossWords();
            _campaign?.Soundscape?.EndStoryDialogue();
            _campaign?.RefreshNarrativeControls();
        }
    }
}
