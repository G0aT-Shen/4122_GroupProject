using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Real playable scene, world interactions, UI commands, death events and disk saves.</summary>
    public sealed class CampaignNarrativePlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private Scene _scene;
        private Keyboard _keyboard;
        private string _profileDirectory;
        private string _profilePath;
        private string _blockedProfileBackup;
        private bool _previousEnabled;
        private string _previousProfilePath;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif

        [Serializable] private sealed class Marker { public int[] screenFootPx; }
        [Serializable] private sealed class Markers { public Marker reward, sanRestore, vendor, chest; }
        [Serializable] private sealed class Room { public int[] canvasPx; public float artScale; public Markers markers; }

        private VisualElement Root => _bridge.Presenter.GetComponent<UIDocument>().rootVisualElement;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _previousEnabled = NarrativeRuntimeOptions.Enabled;
            _previousProfilePath = NarrativeRuntimeOptions.ProfilePathOverride;
            _profileDirectory = Path.Combine(Path.GetTempPath(), "WhisperNarrativePlayMode", Guid.NewGuid().ToString("N"));
            _profilePath = Path.Combine(_profileDirectory, "home-progress.json");
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ProfilePathOverride = _profilePath;
            Time.timeScale = 1;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return LoadPlayable();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            RestoreProfileWrites();
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Narrative integration cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            // Unload first: bridge destruction may need to settle the disposable active run.
            NarrativeRuntimeOptions.Enabled = _previousEnabled;
            NarrativeRuntimeOptions.ProfilePathOverride = _previousProfilePath;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
            if (!string.IsNullOrEmpty(_profileDirectory) && Directory.Exists(_profileDirectory))
                Directory.Delete(_profileDirectory, true);
            Time.timeScale = 1;
        }

        private IEnumerator LoadPlayable()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            Assert.That(_bridge, Is.Not.Null, "This fixture must load the actual narrative-enabled campaign.");
            Assert.That(_bridge.Presenter, Is.Not.Null);
            Assert.That(Root.Q("narrativeRoot"), Is.Not.Null);
        }

        private void BlockProfileWrites()
        {
            Assert.That(Directory.Exists(_profileDirectory), Is.True);
            _blockedProfileBackup = _profileDirectory + ".blocked-backup";
            Directory.Move(_profileDirectory, _blockedProfileBackup);
            // The store must fail its real Directory.CreateDirectory step, without touching a player save.
            File.WriteAllText(_profileDirectory, "Temporary narrative test write blocker");
        }

        private void RestoreProfileWrites()
        {
            if (string.IsNullOrEmpty(_blockedProfileBackup)) return;
            if (File.Exists(_profileDirectory)) File.Delete(_profileDirectory);
            if (Directory.Exists(_blockedProfileBackup)) Directory.Move(_blockedProfileBackup, _profileDirectory);
            _blockedProfileBackup = null;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
        }

        private static void Submit(Button button)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(button.enabledInHierarchy, Is.True);
            using (var evt = NavigationSubmitEvent.GetPooled())
            {
                evt.target = button;
                button.SendEvent(evt);
            }
        }

        private UnityEngine.UI.Button FacilityButton(string text) => _bridge.Facilities.View.Buttons
            .FirstOrDefault(button => button.GetComponentInChildren<TextMeshProUGUI>().text.Contains(text));

        private static void Submit(UnityEngine.UI.Button button)
        {
            Assert.That(button, Is.Not.Null);
            Assert.That(button.interactable, Is.True);
            Assert.That(button.gameObject.activeInHierarchy, Is.True);
            button.onClick.Invoke();
        }

        private void At(Vector3 point)
        {
            _campaign.PlayerObject.transform.position = point;
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
        }

        private IEnumerator InteractWithStation(string id)
        {
            Assert.That(_bridge.InHome, Is.True);
            At(_bridge.Home.Stations.First(station => station.Id == id).Position);
            yield return Press(Key.E);
            if (id == "pier")
                yield return Until(() => _bridge.Departure.AwaitingDeparture && _bridge.Facilities.MenuOpen, 8, "Boarding before the departure conversation");
            Assert.That(_bridge.Facilities.MenuOpen, Is.True, "The nearby home fixture should open its Canvas panel.");
        }

        private IEnumerator CloseNarrativePanel()
        {
            if (_bridge.Facilities.MenuOpen) _bridge.Facilities.Close();
            else Submit(Root.Q<Button>("narrativePanelClose"));
            yield return null;
            yield return null;
            Assert.That(_bridge.Presenter.MenuOpen, Is.False);
            Assert.That(_bridge.Facilities.MenuOpen, Is.False);
        }

        private IEnumerator DepartFromPier()
        {
            yield return InteractWithStation("pier");
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty, "Boarding alone must not begin the run.");
            yield return null;
            var depart = FacilityButton("请鸦启程");
            Submit(depart);
            depart.onClick.Invoke();
            yield return Until(() => !_bridge.InHome && !_bridge.Departure.Busy, 8, "Ferry arrival and run creation");
            // Finish the final unscaled fade before continuing gameplay or reloading this scene.
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(_bridge.InHome, Is.False);
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("entrance"));
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Not.Empty);
        }

        private static IEnumerator Until(Func<bool> predicate, float timeout, string operation)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return new WaitForSecondsRealtime(.02f);
            Assert.That(predicate(), Is.True, operation + " exceeded its realtime timeout.");
        }

        private IEnumerator ClaimPendingReward()
        {
            var offer = _campaign.Blessings.PendingOffer;
            Assert.That(offer, Is.Not.Null);
            // Keep lethal-hit tests independent of the one-time death-prevention blessing.
            var index = Enumerable.Range(0, offer.Candidates.Count)
                .Where(i => offer.Candidates[i].Id != "night_slumber")
                .OrderBy(i => offer.Candidates[i].SelectionSanCost).First();
            Assert.That(_campaign.TryChooseBlessing(index), Is.True);
            Assert.That(_campaign.TryChooseBlessing(index), Is.False, "The same reward must only commit once.");
            yield return null;
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
        }

        // Exercise production Health.Died callbacks, not the debug clear that suppresses progression.
        private void DefeatLiveEncounter()
        {
            for (var pass = 0; pass < 4 && _campaign.ActiveEnemyCount > 0; pass++)
            {
                var enemies = _campaign.CurrentRoomObject.GetComponentsInChildren<Health>()
                    .Where(health => health != _campaign.PlayerHealth && !health.IsDead).ToArray();
                Assert.That(enemies.Length, Is.GreaterThan(0));
                foreach (var enemy in enemies) enemy.ApplyDamage(int.MaxValue);
            }
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
        }

        private IEnumerator ReachFirstCombatAndEarnPage()
        {
            _campaign.StartSeededRun(5);
            yield return ClaimPendingReward();
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("combat"));
            DefeatLiveEncounter();
            yield return null;
            Assert.That(_bridge.Progress.State.ActiveRunEarnedPages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero, "Income is pending until the run ends.");
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.MissingRegister), Is.True);
        }

        private IEnumerator CompleteCurrentRoom()
        {
            if (_campaign.ActiveEnemyCount > 0) DefeatLiveEncounter();
            if (_campaign.BlessingChoiceOpen)
                yield return ClaimPendingReward();
            else if (!_campaign.RoomCleared)
            {
                var room = JsonUtility.FromJson<Room>(_campaign.CurrentRoomMetadata.text);
                var marker = _campaign.CurrentRoom switch
                {
                    "rest" => room.markers.sanRestore,
                    "shop" => room.markers.vendor,
                    "treasure" => room.markers.chest,
                    _ => room.markers.reward
                };
                Assert.That(marker?.screenFootPx, Is.Not.Null);
                var scale = room.artScale > 0 ? room.artScale : 1f;
                At(new Vector2((marker.screenFootPx[0] - room.canvasPx[0] * .5f) * scale / 16f,
                    (room.canvasPx[1] * .5f - marker.screenFootPx[1]) * scale / 16f));
                yield return Press(Key.E);
                if (_bridge.Presenter.MenuOpen)
                {
                    yield return CloseNarrativePanel();
                    yield return Press(Key.E);
                }
                if (_campaign.BlessingChoiceOpen) yield return ClaimPendingReward();
            }
            Assert.That(_campaign.RoomCleared, Is.True);
        }

        [UnityTest]
        public IEnumerator NewProfileStartsInWalkableHomeAndRealPanelsDepartExactlyOnce()
        {
            Assert.That(_campaign.RoomTitle, Is.EqualTo("家"));
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False, "The starting offer belongs to the courtyard after departure.");
            Assert.That(_campaign.Graph, Is.Null);
            Assert.That(_bridge.Home.Stations.Count, Is.EqualTo(10));
            Assert.That(Vector2.Distance(_campaign.PlayerObject.transform.position, _bridge.Home.ArrivalPoint), Is.LessThan(.1f));
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerAttack>().TryAttack(Time.time), Is.False,
                "Home is walkable without enabling combat attacks.");
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);

            yield return InteractWithStation("study");
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.ClocktowerSketch), Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False);
            Submit(FacilityButton("钟楼草图"));
            yield return null;
            Assert.That(_bridge.Progress.IsRead(NarrativeCatalog.ClocktowerSketch), Is.True);
            Assert.That(_bridge.Facilities.View.Root.GetComponentsInChildren<TextMeshProUGUI>()
                    .Select(label => label.text),
                Does.Contain(NarrativeCatalog.LoadDefault().GetArchive(NarrativeCatalog.ClocktowerSketch).Text));
            yield return CloseNarrativePanel();
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);

            var departures = 0;
            _campaign.RunStarted += () => departures++;
            yield return DepartFromPier();
            Assert.That(departures, Is.EqualTo(1), "Submitting departure twice in one frame must create one run.");
            Assert.That(UnityEngine.Object.FindObjectsByType<HomeWhitebox>(FindObjectsSortMode.None), Is.Empty);
            Assert.That(_campaign.PlayerSan.Maximum, Is.EqualTo(100));
            Assert.That(_bridge.Progress.State.SettledRunIds, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator GodIntroductionRevealsNameWithoutChoosingOrChangingTheSeededReward()
        {
            const int seed = 415;
            _campaign.StartSeededRun(seed);
            var offer = _campaign.Blessings.PendingOffer;
            Assert.That(offer, Is.Not.Null);
            Assert.That(_campaign.DisplayGodName(offer.God), Is.EqualTo("？？？"));
            var expectedGraph = RoomGraphGenerator.Generate(seed);
            var expectedRewards = new BlessingService(BlessingCatalog.LoadDefault(), _campaign.PlayerSan);
            var expected = expectedRewards.OpenOffer(RoomGraph.EntranceId, expectedGraph.GetNode(RoomGraph.EntranceId).RewardSeed);
            CollectionAssert.AreEqual(expected.Candidates.Select(card => card.Id), offer.Candidates.Select(card => card.Id));
            CollectionAssert.AreEqual(expectedGraph.MainPath, _campaign.Graph.MainPath);
            yield return null;
            yield return null;
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(hud.BlessingDialogue, Is.True);
            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.False, "Names are revealed after the introduction is advanced.");
            hud.BlessingView.AdvanceButton.onClick.Invoke();
            yield return null;

            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.True);
            Assert.That(_campaign.DisplayGodName(offer.God), Is.EqualTo(NarrativeCatalog.GodName(offer.God)));
            Assert.That(hud.BlessingDialogue, Is.False);
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.False, "The Canvas owns the encounter subtitle.");
            Assert.That(Root.Q<Button>("narrativeArchive").resolvedStyle.display, Is.EqualTo(DisplayStyle.None),
                "The archive shortcut must leave the blessing candidates unobstructed while its modal is open.");
            Assert.That(_campaign.Blessings.Owned, Is.Empty, "Knowing a name is independent of selecting a card.");
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(100));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                if (god != offer.God) Assert.That(_campaign.DisplayGodName(god), Is.EqualTo("？？？"));

            _campaign.Blessings.CancelPending();
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            yield return null;
            CollectionAssert.AreEqual(offer.Candidates.Select(card => card.Id), _campaign.Blessings.PendingOffer.Candidates.Select(card => card.Id));
            Assert.That(_bridge.Progress.State.KnownGodNames.Count, Is.EqualTo(1));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RealCombatDeathHomePurchaseAndReloadKeepOneSettlementAnd105San()
        {
            yield return ReachFirstCombatAndEarnPage();
            var earnedRun = _bridge.Progress.State.ActiveRunId;
            _campaign.PlayerHealth.Initialize(_campaign.PlayerHealth.Max);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null;
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            Assert.That(_bridge.Progress.State.DeathCount, Is.EqualTo(1));
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment01), Is.True);
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == earnedRun), Is.EqualTo(1));

            _campaign.RestartRun();
            yield return null;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.PlayerHealth.IsDead, Is.False);
            Assert.That(_bridge.Progress.State.DeathCount, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            yield return InteractWithStation("lamp");
            var purchase = FacilityButton("添灯芯 · 1 残页");
            Submit(purchase);
            purchase.onClick.Invoke();
            yield return null;
            Assert.That(_bridge.Progress.State.SanUpgrade, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            Assert.That(_bridge.Home.transform.Find("Repaired lamp bracket").gameObject.activeSelf, Is.True);
            yield return CloseNarrativePanel();
            yield return DepartFromPier();
            Assert.That(_campaign.PlayerSan.Maximum, Is.EqualTo(105));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(105));

            yield return LoadPlayable();
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(_bridge.Progress.State.SanUpgrade, Is.EqualTo(1));
            Assert.That(_bridge.Progress.NextRunSanMaximum, Is.EqualTo(105));
            Assert.That(_bridge.Progress.State.DeathCount, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.MissingRegister), Is.True);
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == earnedRun), Is.EqualTo(1));
            Assert.That(File.Exists(_profilePath), Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ReloadSettlesPersistedCombatIncomeOnceWithoutCountingADeath()
        {
            yield return ReachFirstCombatAndEarnPage();
            var runId = _bridge.Progress.State.ActiveRunId;
            yield return LoadPlayable();
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment01), Is.False);
            Assert.That(_bridge.Progress.State.LastRunEndReason, Is.EqualTo(NarrativeRunEndReason.Interrupted.ToString()));
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));
            yield return LoadPlayable();
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FailedCombatAndDeathWritesRetryAsDeathAndSettleEarnedPageOnce()
        {
            _campaign.StartSeededRun(5);
            yield return ClaimPendingReward();
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            var runId = _bridge.Progress.State.ActiveRunId;
            BlockProfileWrites();
            DefeatLiveEncounter();
            Assert.That(_bridge.Progress.State.ActiveRunEarnedPages, Is.Zero);
            Assert.That(_bridge.Progress.LastError, Is.Not.Empty);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True,
                "A failed income write must leave the production reward flow intact.");

            _campaign.PlayerHealth.Initialize(_campaign.PlayerHealth.Max);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null;
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.EqualTo(runId));
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            Assert.That(_bridge.Progress.State.SettledRunIds, Does.Not.Contain(runId));
            Assert.That(_bridge.Progress.LastError, Is.Not.Empty);
            _campaign.RestartRun();
            yield return null;
            Assert.That(_bridge.InHome, Is.False, "Failed settlement must keep the live pending death available for retry.");

            RestoreProfileWrites();
            _campaign.RestartRun();
            yield return null;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.PlayerHealth.IsDead, Is.False);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(_bridge.Progress.State.LastRunEndReason, Is.EqualTo(NarrativeRunEndReason.Death.ToString()),
                "Retrying via home must preserve the actual death, rather than reclassifying it as interruption.");
            Assert.That(_bridge.Progress.State.DeathCount, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.LastRunSettledPages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment01), Is.True);
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));
            _campaign.RestartRun();
            yield return null;
            yield return LoadPlayable();
            Assert.That(_bridge.Progress.State.DeathCount, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator FailedBossRecordAndVictoryWritesRetryBeforeHomeAndSurviveReload()
        {
            _campaign.StartSeededRun(5);
            yield return ClaimPendingReward();
            for (var index = 0; index < 4; index++)
            {
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[index]), Is.True);
                yield return CompleteCurrentRoom();
            }
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            var runId = _bridge.Progress.State.ActiveRunId;
            Assert.That(_bridge.Progress.State.ActiveRunEarnedPages, Is.EqualTo(1));
            BlockProfileWrites();
            DefeatLiveEncounter();
            Assert.That(_bridge.Progress.LastError, Is.Not.Empty);
            Assert.That(_bridge.Progress.State.BossDefeated, Is.False);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment03), Is.False);
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(_campaign.Victory, Is.False);

            // Resolve the real reward while writes still fail, so the pending end reason must retain Victory.
            yield return ClaimPendingReward();
            Assert.That(_campaign.Victory, Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.EqualTo(runId));
            Assert.That(_bridge.Progress.State.SettledRunIds, Does.Not.Contain(runId));
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            _campaign.RestartRun();
            yield return null;
            Assert.That(_bridge.InHome, Is.False);

            RestoreProfileWrites();
            _campaign.RestartRun();
            yield return null;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(_bridge.Progress.State.BossDefeated, Is.True);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment03), Is.True);
            Assert.That(_bridge.Progress.State.LastRunEndReason, Is.EqualTo(NarrativeRunEndReason.Victory.ToString()));
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));
            var disk = new NarrativeProgressStore(_profilePath).Load();
            Assert.That(disk.BossDefeated, Is.True);
            Assert.That(disk.Archives, Does.Contain(NarrativeCatalog.Fragment03));
            Assert.That(disk.LastRunEndReason, Is.EqualTo(NarrativeRunEndReason.Victory.ToString()));
            _campaign.RestartRun();
            yield return null;
            yield return LoadPlayable();
            Assert.That(_bridge.Progress.State.BossDefeated, Is.True);
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BossDeathIsDurableBeforeRewardAndVictoryReturnsThroughTheRealButton()
        {
            _campaign.StartSeededRun(5);
            yield return ClaimPendingReward();
            for (var index = 0; index < 4; index++)
            {
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[index]), Is.True);
                yield return CompleteCurrentRoom();
            }
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.MedicalNotes), Is.True,
                "The fourth-room rest clue must leave its recovery interaction usable after reading.");
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.ChapelMargin), Is.True);
            Assert.That(_campaign.ActiveBoss, Is.Not.Null);
            DefeatLiveEncounter();
            yield return null;
            Assert.That(_bridge.Progress.State.BossDefeated, Is.True);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment03), Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Not.Empty);
            Assert.That(_campaign.Victory, Is.False, "The existing reward flow remains available after the kill.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            var diskAfterKill = new NarrativeProgressStore(_profilePath).Load();
            Assert.That(diskAfterKill.BossDefeated, Is.True);
            Assert.That(diskAfterKill.Archives, Does.Contain(NarrativeCatalog.Fragment03));

            _campaign.Blessings.CancelPending();
            Assert.That(_campaign.Victory, Is.False);
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            yield return ClaimPendingReward();
            Assert.That(_campaign.Victory, Is.True);
            Assert.That(_bridge.Progress.State.LastRunEndReason, Is.EqualTo(NarrativeRunEndReason.Victory.ToString()));
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            yield return null;
            var returnButton = Root.Q<Button>("narrativeReturn");
            Assert.That(returnButton.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Submit(returnButton);
            Submit(returnButton);
            yield return null;
            yield return null;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.PlayerHealth.IsDead, Is.False);
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Home.transform.Find("Bishop relic").gameObject.activeSelf, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [UnityTest]
        public IEnumerator DebugDefeatCannotCreatePermanentIncomeOrADeathFragment()
        {
            _campaign.StartSeededRun(5);
            yield return ClaimPendingReward();
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            _campaign.DebugDefeatEncounter();
            yield return null;
            Assert.That(_bridge.Progress.State.ActiveRunEarnedPages, Is.Zero);
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            _campaign.PlayerHealth.Initialize(_campaign.PlayerHealth.Max);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null;
            _campaign.RestartRun();
            yield return null;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            Assert.That(_bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment01), Is.False);
            LogAssert.NoUnexpectedReceived();
        }
#endif
    }
}
