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
        private Gamepad _gamepad;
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

        private RectTransform Root => _bridge.Presenter.Root;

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
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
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
            Assert.That(Root, Is.Not.Null);
            Assert.That(_bridge.Presenter.GetComponent<Canvas>().sortingOrder, Is.EqualTo(150));
            Assert.That(_bridge.Presenter.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Not.Null);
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
            yield return PresentationFlowTestSupport.WaitForSettled();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return null;
            yield return PresentationFlowTestSupport.WaitForSettled();
        }

        private IEnumerator PressPad(GamepadButton button)
        {
            yield return PresentationFlowTestSupport.WaitForSettled();
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(button));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null; yield return null;
            yield return PresentationFlowTestSupport.WaitForSettled();
        }

        [UnityTest]
        public IEnumerator GamepadHomeMenuSelectsSettingsAndReturnsWithoutKeyboard()
        {
            var settingsHud = _campaign.GetComponentInChildren<CampaignHudController>(true);
            Assert.That(settingsHud, Is.Not.Null);
            _gamepad = InputSystem.AddDevice<Gamepad>();
            yield return PressPad(GamepadButton.Start);
            yield return Until(() => _bridge.Presenter.MenuInteractionReady, 2, "Home menu entry transition");
            Assert.That(_bridge.Presenter.MenuOpen, Is.True);
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Is.EqualTo("archive"));
            yield return PressPad(GamepadButton.DpadDown);
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Is.EqualTo("settings"));
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null; yield return null; yield return null;
            yield return Until(() => _campaign.PresentationMenuOpen &&
                !settingsHud.Root.GetComponentsInChildren<CanvasPanelTransition>(true).Any(panel => panel.IsTransitioning),
                2, "Settings entry transition");
            Assert.That(_bridge.Presenter.MenuOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            yield return PressPad(GamepadButton.East);
            yield return Until(() => !_campaign.PresentationMenuOpen && _bridge.Presenter.MenuOpen &&
                _bridge.Presenter.MenuInteractionReady, 2, "Settings return to parent home menu");
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_bridge.Presenter.MenuOpen, Is.True, "First back returns to the parent menu.");
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False,
                "Gameplay stays blocked while its parent menu owns focus.");
            yield return PressPad(GamepadButton.East);
            yield return Until(() => !_bridge.Presenter.MenuOpen &&
                _campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, 2, "Parent menu exit transition");
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            yield return PressPad(GamepadButton.South);
            Assert.That(_bridge.Presenter.MenuOpen, Is.False, "A gameplay South press must not submit stale archive focus.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator GamepadArchiveReadNeedsReleaseBeforeReturningToTheList()
        {
            _gamepad = InputSystem.AddDevice<Gamepad>();
            Assert.That(_bridge.Progress.CollectArchive(NarrativeCatalog.ClocktowerSketch), Is.True);
            yield return PressPad(GamepadButton.Select);
            Assert.That(_bridge.Presenter.MenuOpen, Is.True);
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Does.StartWith("read:"));
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null; yield return null; yield return null; yield return null;
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Does.StartWith("read:"), "Reading stays in the same browser while confirm is held.");
            Assert.That(_bridge.Progress.IsRead(NarrativeCatalog.ClocktowerSketch), Is.True);
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null; yield return null;
            yield return PressPad(GamepadButton.South);
            Assert.That(_bridge.Presenter.FocusedMenuCommand, Does.StartWith("read:"));
            yield return PressPad(GamepadButton.East);
            Assert.That(_bridge.Presenter.MenuOpen, Is.False);
            LogAssert.NoUnexpectedReceived();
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
            yield return PresentationFlowTestSupport.WaitForSettled();
            Assert.That(_bridge.InHome, Is.True);
            At(_bridge.Home.Stations.First(station => station.Id == id).Position);
            yield return Press(Key.E);
            if (id == "pier")
                yield return Until(() => _bridge.Departure.AwaitingDeparture && _bridge.Facilities.MenuOpen, 8, "Boarding before the departure conversation");
            if (id == "clinic" || id == "pier")
            {
                Assert.That(_bridge.Facilities.ConversationOpen, Is.True);
                yield return null;
                yield return new WaitForSecondsRealtime(.21f);
                Submit(_bridge.Facilities.ConversationView.ContinueButton);
                yield return Until(() => id == "clinic" ? _bridge.Facilities.ClinicView.IsOpen : _bridge.Facilities.View.IsOpen, 3, "NPC information after conversation");
                yield return new WaitForSecondsRealtime(.21f);
            }
            yield return PresentationFlowTestSupport.WaitForSettled();
            Assert.That(_bridge.Facilities.MenuOpen || _bridge.Presenter.Archives?.IsOpen == true, Is.True, "The fixture opens its shared Canvas view.");
        }

        private IEnumerator CloseNarrativePanel()
        {
            yield return PresentationFlowTestSupport.WaitForSettled();
            for (int pass = 0; pass < 3 && (_bridge.Facilities.MenuOpen || _bridge.Presenter.MenuOpen); pass++)
            {
                if (_bridge.Facilities.MenuOpen) _bridge.Facilities.Close();
                else Submit(_bridge.Presenter.CloseButton);
                yield return PresentationFlowTestSupport.WaitForSettled();
            }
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
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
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
            yield return BlessingFlowTestSupport.FinishBossDialogue(_campaign);
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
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
        private IEnumerator DefeatLiveEncounter()
        {
            yield return EncounterFlowTestSupport.DefeatLiveEncounter(_campaign);
        }

        private IEnumerator ReachFirstCombatAndEarnPage()
        {
            _campaign.StartSeededRun(5);
            yield return ClaimPendingReward();
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("combat"));
            yield return DefeatLiveEncounter();
            yield return null;
            Assert.That(_bridge.Progress.State.ActiveRunEarnedPages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero, "Income is pending until the run ends.");
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.MissingRegister), Is.True);
        }

        private IEnumerator CompleteCurrentRoom()
        {
            if (_campaign.ActiveEnemyCount > 0 || _campaign.EncounterPending) yield return DefeatLiveEncounter();
            if (_campaign.BlessingChoiceOpen || _campaign.BlessingRewardReady)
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
                if (_campaign.CurrentRoom == "shop" || _campaign.CurrentRoom == "treasure")
                {
                    Assert.That(_campaign.RoomSupplyOpen, Is.True,
                        "The world interaction must open the real supply choice before this persistence fixture can leave.");
                    Assert.That(_campaign.TryChooseSupply("leave"), Is.True,
                        "Continue through the production no-purchase option without changing this persistence test's San budget.");
                    Assert.That(_campaign.RoomSupplyOpen, Is.False);
                    yield return null;
                }
                if (_campaign.BlessingChoiceOpen) yield return ClaimPendingReward();
            }
            Assert.That(_campaign.RoomCleared, Is.True, "Failed to finish " + _campaign.CurrentRoom + " at " + _campaign.CurrentNodeId);
        }

        [UnityTest]
        public IEnumerator NewProfileStartsInWalkableHomeAndRealPanelsDepartExactlyOnce()
        {
            Assert.That(_campaign.RoomTitle, Is.EqualTo("“家”"));
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False, "The starting offer belongs to the courtyard after departure.");
            Assert.That(_campaign.Graph, Is.Null);
            Assert.That(_bridge.Home.Stations.Count, Is.EqualTo(8));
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
            Submit(_bridge.Presenter.Archives.RecordButton(NarrativeCatalog.ClocktowerSketch));
            yield return null;
            Assert.That(_bridge.Progress.IsRead(NarrativeCatalog.ClocktowerSketch), Is.True);
            Assert.That(_bridge.Presenter.Archives.ReadingBody.text,
                Is.EqualTo(NarrativeCatalog.LoadDefault().GetArchive(NarrativeCatalog.ClocktowerSketch).Text));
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
        public IEnumerator CompletedConversationsRevealNamesOnTheSecondMeetingWithoutChangingSeededRewards()
        {
            const int seed = 415;
            _campaign.StartSeededRun(seed);
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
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
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.ChoiceTransitionDuration + .02f);
            Assert.That(hud.BlessingDialogue, Is.True);
            var firstConversation = hud.CurrentGodConversation;
            Assert.That(firstConversation, Is.Not.Null);
            Assert.That(firstConversation.Lines.Count, Is.GreaterThan(1), "A god and the protagonist exchange distinct lines.");
            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.False);
            yield return BlessingFlowTestSupport.AdvanceDialogueLine(hud);
            Assert.That(hud.BlessingDialogue, Is.True, "One confirmation cannot skip a whole conversation.");
            Assert.That(_bridge.Progress.State.HasCompletedGodConversation(firstConversation.Id), Is.False,
                "A partially heard exchange must not become a completed meeting.");
            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.False);
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);

            Assert.That(_bridge.Progress.State.HasCompletedGodConversation(firstConversation.Id), Is.True);
            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.False, "The first meeting preserves the god's anonymity.");
            Assert.That(_campaign.DisplayGodName(offer.God), Is.EqualTo("？？？"));
            Assert.That(hud.BlessingDialogue, Is.False);
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.False, "The Canvas owns the encounter subtitle.");
            Assert.That(_bridge.Presenter.ArchiveButton.gameObject.activeInHierarchy, Is.False,
                "The archive shortcut must leave the blessing candidates unobstructed while its modal is open.");
            Assert.That(_campaign.Blessings.Owned, Is.Empty, "Knowing a name is independent of selecting a card.");
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(100));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                if (god != offer.God) Assert.That(_campaign.DisplayGodName(god), Is.EqualTo("？？？"));

            _campaign.Blessings.CancelPending();
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            yield return null;
            CollectionAssert.AreEqual(offer.Candidates.Select(card => card.Id), _campaign.Blessings.PendingOffer.Candidates.Select(card => card.Id));
            Assert.That(hud.BlessingDialogue, Is.False, "Reopening the same fully heard gift must go to its candidates.");
            Assert.That(_bridge.Progress.State.CompletedGodConversations.Count, Is.EqualTo(1));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);

            yield return OpenNextGodOffer(offer.God, "narrative-second-meeting");
            var secondConversation = hud.CurrentGodConversation;
            Assert.That(secondConversation.Id, Is.Not.EqualTo(firstConversation.Id));
            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.False);
            while (hud.CurrentGodDialogueIndex < secondConversation.Lines.Count - 1)
            {
                yield return BlessingFlowTestSupport.AdvanceDialogueLine(hud);
                Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.False,
                    "The second encounter must finish before its naming is committed.");
            }
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.True);
            Assert.That(_campaign.DisplayGodName(offer.God), Is.EqualTo(NarrativeCatalog.GodName(offer.God)));
            Assert.That(_bridge.Progress.State.KnownGodNames.Count, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.CompletedGodConversations.Count, Is.EqualTo(2));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);

            yield return LoadPlayable();
            Assert.That(_bridge.Progress.State.HasCompletedGodConversation(firstConversation.Id), Is.True);
            Assert.That(_bridge.Progress.State.HasCompletedGodConversation(secondConversation.Id), Is.True);
            Assert.That(_bridge.Progress.IsGodKnown(offer.God), Is.True);
            _campaign.StartSeededRun(seed);
            yield return OpenNextGodOffer(offer.God, "narrative-third-meeting-after-reload");
            hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(hud.CurrentGodConversation.Id, Is.Not.EqualTo(firstConversation.Id).And.Not.EqualTo(secondConversation.Id),
                "Reloading must continue after the exchanges already completed on disk.");
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator OpenNextGodOffer(BlessingGod god, string rewardId)
        {
            _campaign.Blessings.CancelPending();
            yield return null;
            _campaign.Blessings.OpenOffer(rewardId, 20261021, god);
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            yield return Until(() => hud.BlessingDialogue, 3, "Opening a new divine conversation");
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.ChoiceTransitionDuration + .02f);
        }

        [UnityTest]
        public IEnumerator CancelledConversationResumesItsLineAndOtherGodsKeepTheirOwnFirstMeeting()
        {
            _campaign.StartSeededRun(415);
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
            yield return null;
            yield return null;
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            var firstConversation = hud.CurrentGodConversation;
            yield return BlessingFlowTestSupport.AdvanceDialogueLine(hud);
            var line = hud.CurrentGodDialogueLine;
            var index = hud.CurrentGodDialogueIndex;
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.ChoiceTransitionDuration + .02f);
            hud.BlessingView.DialogueCancelButton.onClick.Invoke();
            yield return null;
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_bridge.Progress.State.CompletedGodConversations, Is.Empty);
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            yield return null;
            yield return null;
            Assert.That(hud.CurrentGodConversation.Id, Is.EqualTo(firstConversation.Id));
            Assert.That(hud.CurrentGodDialogueIndex, Is.EqualTo(index));
            Assert.That(hud.CurrentGodDialogueLine.Text, Is.EqualTo(line.Text));
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(_bridge.Progress.State.CompletedGodConversations.Count, Is.EqualTo(1));
            var otherGod = Enum.GetValues(typeof(BlessingGod)).Cast<BlessingGod>().First(god => god != offer.God);
            yield return OpenNextGodOffer(otherGod, "narrative-other-god-first-meeting");
            Assert.That(hud.CurrentGodConversation.God, Is.EqualTo(otherGod));
            Assert.That(hud.CurrentGodDialogueIndex, Is.Zero);
            Assert.That(_bridge.Progress.IsGodKnown(otherGod), Is.False);
            Assert.That(_bridge.Progress.State.HasCompletedGodConversation(hud.CurrentGodConversation.Id), Is.False,
                "Completing one god's meeting must not advance another god's history.");
            yield return LoadPlayable();
            Assert.That(_bridge.Progress.State.CompletedGodConversations.Count, Is.EqualTo(1),
                "Closing the scene during the other god's exchange must not commit a partial meeting.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ReopeningAnOlderGiftRefreshesItsConversationAfterAnotherGiftCompletedThatMeeting()
        {
            _campaign.StartSeededRun(415);
            var firstOffer = BlessingFlowTestSupport.OpenReward(_campaign);
            yield return null;
            yield return null;
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            var firstConversation = hud.CurrentGodConversation;
            while (hud.CurrentGodDialogueIndex < firstConversation.Lines.Count - 1)
                yield return BlessingFlowTestSupport.AdvanceDialogueLine(hud);
            yield return null;
            hud.BlessingView.DialogueCancelButton.onClick.Invoke();
            yield return null;
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_bridge.Progress.State.CompletedGodConversations, Is.Empty);

            yield return OpenNextGodOffer(firstOffer.God, "same-god-newer-gift-before-cached-offer");
            Assert.That(hud.CurrentGodConversation.Id, Is.EqualTo(firstConversation.Id),
                "The newer gift still offers the meeting that was never completed on the older gift.");
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(_bridge.Progress.State.CompletedGodConversations.Count, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.HasCompletedGodConversation(firstConversation.Id), Is.True);

            _campaign.Blessings.CancelPending();
            yield return null;
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            yield return null;
            yield return null;
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(firstOffer),
                "The original world reward must keep its cached candidates while refreshing stale dialogue.");
            Assert.That(hud.BlessingDialogue, Is.True);
            Assert.That(hud.CurrentGodConversation.Id, Is.Not.EqualTo(firstConversation.Id));
            Assert.That(hud.CurrentGodDialogueIndex, Is.Zero,
                "An outdated final-line cursor must not trap a refreshed conversation at its old ending.");
            var refreshedConversation = hud.CurrentGodConversation;
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(hud.BlessingPhase, Is.EqualTo(BlessingEncounterPhase.Choosing));
            Assert.That(_bridge.Progress.State.CompletedGodConversations.Count, Is.EqualTo(2));
            Assert.That(_bridge.Progress.State.CompletedGodConversations.Count(id => id == firstConversation.Id), Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.HasCompletedGodConversation(refreshedConversation.Id), Is.True);
            Assert.That(_bridge.Progress.IsGodKnown(firstOffer.God), Is.True);
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [UnityTest]
        public IEnumerator DebugDivineMeetingsAdvanceLocallyWithoutWritingPermanentProgress()
        {
            _campaign.StartSeededRun(415);
            _bridge.SuppressDebugProgress();
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
            yield return null;
            yield return null;
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            var firstId = hud.CurrentGodConversation.Id;
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(_bridge.IsDebugRun, Is.True);
            Assert.That(_bridge.Progress.State.CompletedGodConversations, Is.Empty);
            Assert.That(_bridge.Progress.State.KnownGodNames, Is.Empty);
            yield return OpenNextGodOffer(offer.God, "debug-second-divine-meeting");
            Assert.That(hud.CurrentGodConversation.Id, Is.Not.EqualTo(firstId), "The local debug session can still preview later exchanges.");
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            var disk = new NarrativeProgressStore(_profilePath).Load();
            Assert.That(disk.CompletedGodConversations, Is.Empty);
            Assert.That(disk.KnownGodNames, Is.Empty);
            yield return LoadPlayable();
            Assert.That(_bridge.Progress.State.CompletedGodConversations, Is.Empty);
            Assert.That(_bridge.Progress.State.KnownGodNames, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }
#endif

        [UnityTest]
        public IEnumerator ReturningHomeDuringDivineDialogueClearsTheVoiceModalAndWorldLock()
        {
            _campaign.StartSeededRun(415);
            BlessingFlowTestSupport.OpenReward(_campaign);
            yield return null;
            yield return null;
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(hud.BlessingDialogue, Is.True);
            Assert.That(_campaign.Soundscape.DivineEncounterSpeaking, Is.True);
            _bridge.ReturnHome();
            yield return null;
            yield return null;
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(hud.BlessingView.IsVisible, Is.False);
            Assert.That(_campaign.Soundscape.DivineEncounterSpeaking, Is.False);
            Assert.That(_campaign.Soundscape.VoiceSource.isPlaying, Is.False);
            Assert.That(_campaign.BlessingPresentationActive, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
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
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            var runId = _bridge.Progress.State.ActiveRunId;
            BlockProfileWrites();
            yield return DefeatLiveEncounter();
            Assert.That(_bridge.Progress.State.ActiveRunEarnedPages, Is.Zero);
            Assert.That(_bridge.Progress.LastError, Is.Not.Empty);
            Assert.That(_campaign.BlessingRewardReady, Is.True,
                "A failed income write must leave the production world reward available.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);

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
                yield return EncounterFlowTestSupport.WaitForExit(_campaign);
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[index]), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                yield return CompleteCurrentRoom();
            }
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            var runId = _bridge.Progress.State.ActiveRunId;
            Assert.That(_bridge.Progress.State.ActiveRunEarnedPages, Is.EqualTo(1));
            BlockProfileWrites();
            yield return DefeatLiveEncounter();
            Assert.That(_bridge.Progress.LastError, Is.Not.Empty);
            Assert.That(_bridge.Progress.State.BossDefeated, Is.False);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment03), Is.False);
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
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
                yield return EncounterFlowTestSupport.WaitForExit(_campaign);
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[index]), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                yield return CompleteCurrentRoom();
            }
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.MedicalNotes), Is.True,
                "The fourth-room rest clue must leave its recovery interaction usable after reading.");
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.ChapelMargin), Is.True);
            Assert.That(_campaign.ActiveBoss, Is.Not.Null);
            yield return DefeatLiveEncounter();
            yield return null;
            Assert.That(_bridge.Progress.State.BossDefeated, Is.True);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.Fragment03), Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Not.Empty);
            Assert.That(_campaign.Victory, Is.False, "The existing reward flow remains available after the kill.");
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            var diskAfterKill = new NarrativeProgressStore(_profilePath).Load();
            Assert.That(diskAfterKill.BossDefeated, Is.True);
            Assert.That(diskAfterKill.Archives, Does.Contain(NarrativeCatalog.Fragment03));

            yield return BlessingFlowTestSupport.FinishBossDialogue(_campaign);
            _campaign.Blessings.CancelPending();
            Assert.That(_campaign.Victory, Is.False);
            Assert.That(_campaign.OpenBlessingReward(), Is.True);
            yield return ClaimPendingReward();
            Assert.That(_campaign.Victory, Is.True);
            Assert.That(_bridge.Progress.State.LastRunEndReason, Is.EqualTo(NarrativeRunEndReason.Victory.ToString()));
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            yield return null;
            var returnButton = _bridge.Presenter.ReturnButton;
            Assert.That(returnButton.gameObject.activeInHierarchy, Is.True);
            yield return PresentationFlowTestSupport.WaitForSettled();
            Submit(returnButton);
            Submit(returnButton);
            yield return PresentationFlowTestSupport.WaitForSettled();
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
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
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
