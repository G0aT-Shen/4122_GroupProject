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
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>The real title, existing home, ferry conversation and entrance share one disposable profile.</summary>
    public sealed class CampaignStartMenuPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private Scene _scene;
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private string _profileDirectory, _profilePath, _previousPath;
        private bool _previousEnabled, _previousShowStartMenu, _previousShowOpeningFilm;
        private int _runStarts;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        private CampaignStartMenu Menu => _campaign.StartMenu;
        private HomeDepartureSequence Departure => _bridge.Departure;
        private Rigidbody2D Body => _campaign.PlayerObject.GetComponent<Rigidbody2D>();
        private PlayerController Controller => _campaign.PlayerObject.GetComponent<PlayerController>();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _previousEnabled = NarrativeRuntimeOptions.Enabled;
            _previousShowStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _previousShowOpeningFilm = NarrativeRuntimeOptions.ShowOpeningFilm;
            _previousPath = NarrativeRuntimeOptions.ProfilePathOverride;
            _profileDirectory = Path.Combine(Path.GetTempPath(), "WhisperStartMenuTests", Guid.NewGuid().ToString("N"));
            _profilePath = Path.Combine(_profileDirectory, "progress.json");
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = true;
            NarrativeRuntimeOptions.ShowOpeningFilm = false; // This fixture exercises the menu independently of the opening film.
            NarrativeRuntimeOptions.ProfilePathOverride = _profilePath;
            Time.timeScale = 1;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            // Keep both submit devices held across scene installation. No test starts with an
            // accidental neutral frame that could arm the title menu before this check.
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            var load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return Until(() => load.isDone, 30, "Playable scene loading");
            _scene = SceneManager.GetActiveScene();
            yield return Until(() =>
            {
                _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
                return _campaign != null && _campaign.Narrative?.Departure != null && _campaign.StartMenu != null;
            }, 8, "Title menu and existing home installation");
            _bridge = _campaign.Narrative;
            _campaign.RunStarted += CountRun;
            _runStarts = 0;
            yield return null;
            Assert.That(Menu.IsOpen, Is.True, "Held startup confirmation must leave the title menu open.");
            AssertNoRun();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            try
            {
                Time.timeScale = 1;
                if (_keyboard != null) InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                if (_gamepad != null) InputSystem.QueueStateEvent(_gamepad, new GamepadState());
                if (_campaign != null) _campaign.RunStarted -= CountRun;
                if (_scene.IsValid() && _scene.isLoaded)
                {
                    SceneManager.SetActiveScene(SceneManager.CreateScene("Start menu test cleanup"));
                    var unload = SceneManager.UnloadSceneAsync(_scene);
                    if (unload != null) yield return Until(() => unload.isDone, 20, "Start menu scene cleanup");
                }
            }
            finally
            {
                NarrativeRuntimeOptions.Enabled = _previousEnabled;
                NarrativeRuntimeOptions.ShowStartMenu = _previousShowStartMenu;
                NarrativeRuntimeOptions.ShowOpeningFilm = _previousShowOpeningFilm;
                NarrativeRuntimeOptions.ProfilePathOverride = _previousPath;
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
        }

        private void CountRun() => _runStarts++;

        [UnityTest]
        public IEnumerator StartupCanvasAndSettingsKeepThePreparedHomeLockedWithoutCreatingRun()
        {
            Canvas.ForceUpdateCanvases();
            var canvas = Menu.Root.GetComponentInParent<Canvas>();
            Assert.That(canvas, Is.Not.Null);
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>(), Is.Not.Null);
            Assert.That(Menu.Root.rect.width, Is.GreaterThan(0));
            Assert.That(Menu.Root.rect.height, Is.GreaterThan(0));
            AssertTitleLock();
            yield return ReleaseInputs();
            var state = _bridge.Progress.State;
            var home = _bridge.Home;
            var saved = ProfileContents();
            Menu.SettingsButton.onClick.Invoke();
            Assert.That(Menu.SettingsOpen, Is.True);
            AssertTitleLock();
            yield return ReleaseInputs();
            var back = Menu.Root.GetComponentsInChildren<UnityEngine.UI.Button>()
                .Single(button => button.name == "BackToTitle");
            back.onClick.Invoke();
            yield return null;
            Assert.That(Menu.SettingsOpen, Is.False);
            AssertTitleLock();
            Assert.That(_bridge.Home, Is.SameAs(home));
            Assert.That(_bridge.Progress.State, Is.SameAs(state), "Presentation settings must not publish a new progression snapshot.");
            Assert.That(ProfileContents(), Is.EqualTo(saved), "Opening and closing settings must not rewrite player progression.");
            AssertNoRun();
        }

        [UnityTest]
        public IEnumerator DoubleClickingStartOnlyRevealsTheExistingHomeAndPreservesProgress()
        {
            yield return ReleaseInputs();
            var home = _bridge.Home;
            var state = _bridge.Progress.State;
            var saved = ProfileContents();
            Menu.StartButton.onClick.Invoke();
            Menu.StartButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Menu.IsOpen, Is.False);
            Assert.That(_bridge.Home, Is.SameAs(home), "Start reveals the prepared home instead of constructing a second home.");
            Assert.That(_bridge.Progress.State, Is.SameAs(state));
            Assert.That(ProfileContents(), Is.EqualTo(saved));
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            AssertNoRun();
        }

        [UnityTest]
        public IEnumerator PauseCanCancelThenBankOneExpeditionAndReturnToTheTitle()
        {
            yield return ReleaseInputs();
            Menu.StartButton.onClick.Invoke();
            yield return null;
            _campaign.StartSeededRun(473);
            yield return null;
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            var earned = _bridge.Progress.State.OraclePages;
            Assert.That(_bridge.Progress.RecordFirstCombatClear(), Is.True);
            var id = _bridge.Progress.State.ActiveRunId;
            UnityEngine.UI.Button Control(string name) =>
                hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == name);

            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return ReleaseInputs();
            Control("ReturnToTitle").onClick.Invoke();
            yield return null;
            Assert.That(hud.FocusedControlName, Is.EqualTo("modalCancel"));
            Control("modalCancel").onClick.Invoke();
            yield return null;
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.EqualTo(id));
            Assert.That(_campaign.PresentationMenuOpen, Is.False, "Keep playing resumes the current expedition.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            yield return ReleaseInputs();
            Control("ReturnToTitle").onClick.Invoke();
            yield return null;
            var confirm = Control("Choice");
            confirm.onClick.Invoke();
            confirm.onClick.Invoke();
            yield return null;
            AssertTitleLock();
            Assert.That(_bridge.InHome, Is.True);
            var saved = new NarrativeProgressStore(_profilePath).Load();
            Assert.That(saved.ActiveRunId, Is.Empty);
            Assert.That(saved.LastRunEndReason, Is.EqualTo("Interrupted"));
            Assert.That(saved.SettledRunIds.Count(x => x == id), Is.EqualTo(1));
            Assert.That(saved.OraclePages, Is.EqualTo(earned + 1));
            yield return ReleaseInputs();
            Menu.StartButton.onClick.Invoke();
            yield return null;
            Assert.That(Menu.IsOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_campaign.StartNextDeparture(), Is.True);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Not.EqualTo(id));
        }

        [UnityTest]
        public IEnumerator TitleToHomeThenActualPierConversationDepartsOnceToWorldBlessing()
        {
            yield return ReleaseInputs();
            Menu.StartButton.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(Menu.IsOpen, Is.False);
            AssertNoRun();

            _campaign.PlayerObject.transform.position = _bridge.Home.FindStation("pier");
            Body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            Assert.That(_bridge.Home.TryInteract(), Is.True, "The production pier interaction starts boarding.");
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Boarding));
            Assert.That(_bridge.Home.TryInteract(), Is.False);
            Assert.That(Controller.ControlsEnabled, Is.False);
            Assert.That(Body.simulated, Is.False);
            AssertNoRun();

            yield return Until(() => Departure.AwaitingDeparture && _bridge.Facilities.MenuOpen, 8,
                "Boarding and ferryman conversation");
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Conversation));
            Assert.That(_bridge.Facilities.ConversationOpen, Is.True);
            AssertNoRun();
            yield return ReleaseInputs();
            yield return new WaitForSecondsRealtime(.21f);
            _bridge.Facilities.ConversationView.ContinueButton.onClick.Invoke();
            yield return Until(() => _bridge.Facilities.View.IsOpen, 3, "Ferryman departure details after dialogue");
            yield return new WaitForSecondsRealtime(.21f);
            Assert.That(_bridge.Facilities.View.Root.GetComponentInParent<Canvas>(), Is.Not.Null);
            AssertNoRun();
            yield return null;
            yield return null;
            var depart = _bridge.Facilities.View.Buttons.Single(button =>
                button.GetComponentInChildren<TextMeshProUGUI>().text == "请鸦启程");
            Assert.That(depart.interactable, Is.True);
            depart.onClick.Invoke();
            depart.onClick.Invoke();
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Sailing));
            Assert.That(_runStarts, Is.Zero, "The facility command must wait for ferry arrival before committing the run.");
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(new NarrativeProgressStore(_profilePath).Load().ActiveRunId, Is.Empty);

            yield return Until(() => !_bridge.InHome && !Departure.Busy, 8, "Ferry arrival in the combat entrance");
            yield return new WaitForSecondsRealtime(.65f);
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(RoomGraph.EntranceId));
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.PreparedBlessingReward, Is.Not.Null);
            Assert.That(_campaign.Blessings.PendingOffer, Is.Null, "Arrival leaves the first blessing in the world until the player interacts.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_runStarts, Is.EqualTo(1));
            Assert.That(Departure.CompletedCrossings, Is.EqualTo(1));
            Assert.That(Body.simulated, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            var runId = _bridge.Progress.State.ActiveRunId;
            Assert.That(runId, Is.Not.Empty);
            Assert.That(new NarrativeProgressStore(_profilePath).Load().ActiveRunId, Is.EqualTo(runId));
        }

        [UnityTest]
        public IEnumerator HeldEnterAtStartupNeedsReleaseBeforeAFreshKeyboardConfirmation()
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_keyboard.enterKey.isPressed, Is.True);
            AssertTitleLock();
            AssertNoRun();
            yield return ReleaseInputs();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return null;
            yield return null;
            Assert.That(Menu.IsOpen, Is.False, "A fresh keyboard press after release starts the home experience.");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(_bridge.Facilities.MenuOpen, Is.False, "The held submit must not carry through to a home facility.");
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            AssertNoRun();
        }

        [UnityTest]
        public IEnumerator HeldGamepadSubmitAtStartupNeedsReleaseBeforeAFreshGamepadConfirmation()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_gamepad.buttonSouth.isPressed, Is.True);
            AssertTitleLock();
            AssertNoRun();
            yield return ReleaseInputs();
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            Assert.That(Menu.IsOpen, Is.False, "A fresh gamepad press after release starts the home experience.");
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(_bridge.Facilities.MenuOpen, Is.False);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            AssertNoRun();
        }

        private void AssertTitleLock()
        {
            Assert.That(Menu.IsOpen, Is.True);
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.False);
            Assert.That(_campaign.PlayerInput.UiActive, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0));
        }

        private void AssertNoRun()
        {
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.Graph, Is.Null);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(_runStarts, Is.Zero);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
        }

        private string ProfileContents() => File.Exists(_profilePath) ? File.ReadAllText(_profilePath) : "";

        private IEnumerator ReleaseInputs()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            yield return null;
        }

        private static IEnumerator Until(Func<bool> predicate, float timeout, string operation)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return new WaitForSecondsRealtime(.02f);
            Assert.That(predicate(), Is.True, operation + " exceeded its realtime timeout.");
        }
    }
}
