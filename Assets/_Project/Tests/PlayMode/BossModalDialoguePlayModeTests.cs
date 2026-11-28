using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class BossModalDialoguePlayModeTests
    {
        [Serializable] private sealed class PortraitSettings { public PortraitUv uvRect; public float aspectRatio; }
        [Serializable] private sealed class PortraitUv { public float x, y, width, height; }
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private CampaignHudController _hud;
        private Scene _scene;
        private Keyboard _keyboard;
        private Gamepad _pad;
        private bool _oldEnabled, _oldStart;
        private string _oldProfile, _directory;
        private float _oldTime;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _oldEnabled = NarrativeRuntimeOptions.Enabled;
            _oldStart = NarrativeRuntimeOptions.ShowStartMenu;
            _oldProfile = NarrativeRuntimeOptions.ProfilePathOverride;
            _oldTime = Time.timeScale;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperBossModalTests", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "progress.json");
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _pad = InputSystem.AddDevice<Gamepad>();
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null; yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            _hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(_bridge, Is.Not.Null);
            Assert.That(_hud, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Boss dialogue cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_pad != null) InputSystem.RemoveDevice(_pad);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
            NarrativeRuntimeOptions.Enabled = _oldEnabled;
            NarrativeRuntimeOptions.ShowStartMenu = _oldStart;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldProfile;
            var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "WhisperBossModalTests")) + Path.DirectorySeparatorChar;
            if (!string.IsNullOrEmpty(_directory) && Path.GetFullPath(_directory).StartsWith(root, StringComparison.OrdinalIgnoreCase) && Directory.Exists(_directory))
                Directory.Delete(_directory, true);
            Time.timeScale = _oldTime;
        }

        private IEnumerator EnterBoss(string expectedLine = "boss_arrival_01")
        {
            _campaign.StartSeededRun(5);
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { RoomGraph.BossId });
            _campaign.PlayerHealth.GrantInvulnerability(999);
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(expectedLine));
        }

        private IEnumerator Advance()
        {
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.ChoiceTransitionDuration + .03f);
            Assert.That(_bridge.Presenter.BossContinueButton.interactable, Is.True);
            _bridge.Presenter.BossContinueButton.onClick.Invoke();
            yield return null; yield return null;
        }

        private IEnumerator Press(Key key)
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
        }

        private static void Capture(string name)
        {
            var directory = Path.GetFullPath("Temp/CSharpConsole/AgentScratch");
            Directory.CreateDirectory(directory);
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, name + ".png"));
        }

        [UnityTest]
        public IEnumerator BossAndPlayerRecordingsSwitchWithTheVisibleSentenceAndStopOnDeath()
        {
            yield return EnterBoss();
            var sound = _campaign.Soundscape;
            var voice = sound.VoiceSource;
            var sources = sound.GetComponentsInChildren<AudioSource>().Length;
            var catalog = NarrativeCatalog.LoadDefault();
            var voices = DialogueVoiceCatalog.LoadDefault();
            var first = catalog.GetLine("boss_arrival_01");
            Assert.That(voice.clip, Is.SameAs(voices.Resolve(first.Speaker, first.Text)));
            yield return Advance();
            var player = catalog.GetLine("boss_arrival_02");
            Assert.That(voice.clip, Is.SameAs(voices.Resolve(player.Speaker, player.Text)));
            yield return Advance();
            var next = catalog.GetLine("boss_arrival_03");
            Assert.That(voice.clip, Is.SameAs(voices.Resolve(next.Speaker, next.Text)));
            Assert.That(sound.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(sources));
            _campaign.PlayerHealth.Initialize(1);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null; yield return null;
            Assert.That(voice.isPlaying, Is.False);
            Assert.That(_bridge.BossDialogueActive, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AnExchangeUsesTheDivineLayoutAndFreezesCombatUntilTheLastManualConfirmation()
        {
            yield return EnterBoss();
            var presenter = _bridge.Presenter;
            Assert.That(presenter.BossDialogueView, Is.InstanceOf<DivineBlessingCanvasView>());
            Assert.That(presenter.BossDialogueVisible, Is.True);
            Assert.That(presenter.BossDialogueView.Root.Find("BlessingChoices").gameObject.activeSelf, Is.False);
            Assert.That(_hud.Root.Find("safeHud").gameObject.activeInHierarchy, Is.False, "Boss dialogue keeps the same uncluttered composition as the divine dialogue.");
            AssertBossPortrait(1);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False);
            var gameTime = Time.time;
            var health = _campaign.PlayerHealth.Current;
            var bossPosition = _campaign.ActiveBoss.transform.position;
            yield return new WaitForSecondsRealtime(4.25f);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_01"), "The old subtitle timeout must not advance this exchange.");
            Assert.That(Time.time, Is.EqualTo(gameTime).Within(.001f));
            Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(health));
            Assert.That(_campaign.ActiveBoss.transform.position, Is.EqualTo(bossPosition));
            Capture("boss-modal-counterpart");
            yield return Advance();
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_02"));
            Assert.That(Time.timeScale, Is.Zero);
            yield return new WaitForSecondsRealtime(.2f);
            Capture("boss-modal-player");
            yield return new WaitForSecondsRealtime(.15f);
            yield return BlessingFlowTestSupport.FinishBossDialogue(_campaign);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            Assert.That(presenter.BossDialogueVisible, Is.False);
            Assert.That(_hud.Root.Find("safeHud").gameObject.activeInHierarchy, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SettingsAndArchivesCoverTheSamePausedSentenceAndLeavingTheRoomReleasesTheBossPause()
        {
            yield return EnterBoss();
            yield return Advance();
            var id = _bridge.CurrentLineId;
            yield return Press(Key.Escape);
            Assert.That(_campaign.PresentationMenuOpen, Is.True, "Escape opens the existing settings flow during Boss dialogue.");
            Assert.That(_bridge.BossDialogueActive, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_bridge.Presenter.BossDialogueVisible, Is.False);
            Assert.That(_bridge.AdvanceBossDialogue(), Is.False, "An obscured callback cannot skip dialogue.");
            _hud.Root.GetComponentsInChildren<Button>(true).First(button => button.name == "modalCancel").onClick.Invoke();
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(id));
            Assert.That(_bridge.Presenter.BossDialogueVisible, Is.True);
            Assert.That(Time.timeScale, Is.Zero, "Closing settings releases only its own pause reason.");
            yield return Press(Key.Tab);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_bridge.Presenter.MenuOpen, Is.True, "Tab reaches the archive before the Boss input gate consumes it.");
            Assert.That(_bridge.Presenter.BossDialogueVisible, Is.False);
            Assert.That(_bridge.AdvanceBossDialogue(), Is.False);
            yield return Press(Key.Escape);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(id));
            Assert.That(Time.timeScale, Is.Zero);
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { RoomGraph.EntranceId });
            yield return null; yield return null;
            Assert.That(_bridge.BossDialogueActive, Is.False);
            Assert.That(_bridge.Presenter.BossDialogueVisible, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EveryPhaseCanSupersedeThePreviousExchangeAndDeathOrRestartNeverLeavesAPauseLock()
        {
            yield return EnterBoss();
            var health = _campaign.ActiveBoss.GetComponent<Health>();
            health.ApplyDamage(health.Max / 3 + 1);
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_phase2_01"));
            AssertBossPortrait(2);
            yield return new WaitForSecondsRealtime(.25f);
            Capture("boss-modal-phase2");
            Assert.That(Time.timeScale, Is.Zero);
            health.ApplyDamage(int.MaxValue);
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_trueform_01"));
            AssertBossPortrait(3);
            yield return new WaitForSecondsRealtime(.25f);
            Capture("boss-modal-trueform");
            Assert.That(Time.timeScale, Is.Zero);
            health.ApplyDamage(int.MaxValue);
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_defeated_01"));
            AssertBossPortrait(3);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.OpenBlessingReward(), Is.False, "The reward cannot open a competing divine UI over the unfinished Boss exchange.");
            yield return BlessingFlowTestSupport.FinishBossDialogue(_campaign);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            _campaign.RestartRun();
            var returnDeadline = Time.realtimeSinceStartup + 5;
            while ((!_bridge.InHome || _bridge.Travelling) && Time.realtimeSinceStartup < returnDeadline) yield return null;
            yield return null; yield return null;
            Assert.That(_bridge.BossDialogueActive, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            yield return EnterBoss("boss_multirun_repeatarrival_01");
            AssertBossPortrait(1);
            _campaign.PlayerHealth.Initialize(_campaign.PlayerHealth.Max);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null; yield return null;
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            Assert.That(_bridge.BossDialogueActive, Is.False);
            Assert.That(_bridge.Presenter.BossDialogueVisible, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator KeyboardAndGamepadRequireAReleasedConfirmationForEachSentence()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return EnterBoss();
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_01"));
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_02"));
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_02"), "Holding confirm cannot drain an exchange.");
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null; yield return null;
            InputSystem.QueueStateEvent(_pad, new GamepadState().WithButton(GamepadButton.South));
            yield return null; yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_03"));
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo("boss_arrival_03"));
            InputSystem.QueueStateEvent(_pad, new GamepadState());
            yield return null; yield return null;
            yield return BlessingFlowTestSupport.FinishBossDialogue(_campaign);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PlayerAndCounterpartReuseOneLeftPortraitSlotForBothDivinePhasesAndTheBoss()
        {
            _campaign.StartSeededRun(5);
            BlessingFlowTestSupport.OpenReward(_campaign);
            yield return null; yield return null;
            var view = _hud.BlessingView;
            var slot = view.ConversationPortrait;
            var god = slot.texture;
            Assert.That(god, Is.Not.Null);
            var expectedPlayer = Resources.Load<Texture2D>(DivineBlessingCanvasView.PlayerPortraitResource);
            view.SetDialogueSpeaker("奈特·沃德", true, false);
            Assert.That(view.ConversationPortrait, Is.SameAs(slot));
            Assert.That(slot.texture, Is.SameAs(expectedPlayer));
            if (expectedPlayer != null)
            {
                var config = Resources.Load<TextAsset>(DivineBlessingCanvasView.PlayerPortraitSettingsResource);
                Assert.That(config, Is.Not.Null);
                var settings = JsonUtility.FromJson<PortraitSettings>(config.text);
                Assert.That(slot.uvRect, Is.EqualTo(new Rect(settings.uvRect.x, settings.uvRect.y, settings.uvRect.width, settings.uvRect.height)));
                Assert.That(slot.rectTransform.rect.width / slot.rectTransform.rect.height, Is.EqualTo(settings.aspectRatio).Within(.001f));
                Assert.That(RectTransformUtility.CalculateRelativeRectTransformBounds(view.Root, slot.rectTransform).center.x, Is.LessThan(0));
            }
            view.SetDialogueSpeaker(_campaign.DisplayGodName(_campaign.Blessings.PendingOffer.God), false, true);
            Assert.That(slot.texture, Is.SameAs(god));
            Assert.That(slot.uvRect, Is.EqualTo(new Rect(0, 0, 1, 1)), "God artwork must never inherit the player's sprite-sheet crop.");
            yield return new WaitForSecondsRealtime(DivineBlessingCanvasView.ChoiceTransitionDuration + .03f);
            _hud.BlessingView.AdvanceButton.onClick.Invoke();
            yield return null; yield return null;
            Assert.That(_hud.CurrentGodDialogueLine.IsPlayer, Is.True);
            yield return new WaitForSecondsRealtime(.2f);
            Capture("god-modal-player");
            yield return new WaitForSecondsRealtime(.15f);
            var offer = _campaign.Blessings.PendingOffer;
            var layoutSample = new string('测', 31);
            view.Show(offer, 0, 100, 100, "神明", true, layoutSample, true);
            view.SetDialogueSpeaker("奈特·沃德", true, true);
            Assert.That(view.ConversationPortrait, Is.SameAs(slot));
            Assert.That(slot.texture, Is.SameAs(expectedPlayer));
            Canvas.ForceUpdateCanvases();
            var body = view.Root.Find("DivineIntroduction/Words/Introduction").GetComponent<TMP_Text>();
            body.ForceMeshUpdate();
            Assert.That(body.preferredHeight, Is.LessThanOrEqualTo(body.rectTransform.rect.height), "The 31-character protagonist draft must fit the shared dialogue panel.");
            _campaign.Blessings.CancelPending();
            yield return EnterBoss();
            var bossSlot = _bridge.Presenter.BossPortraitPlaceholder;
            AssertBossPortrait(1);
            Assert.That(bossSlot.uvRect, Is.EqualTo(new Rect(0, 0, 1, 1)));
            yield return Advance();
            Assert.That(_bridge.Presenter.BossPortraitPlaceholder, Is.SameAs(bossSlot));
            Assert.That(bossSlot.texture, Is.SameAs(expectedPlayer));
            yield return Advance();
            AssertBossPortrait(1);
            Assert.That(bossSlot.uvRect, Is.EqualTo(new Rect(0, 0, 1, 1)));
            LogAssert.NoUnexpectedReceived();
        }

        private void AssertBossPortrait(int phase)
        {
            var portrait = _bridge.Presenter.BossPortraitPlaceholder;
            var expected = Resources.Load<Texture2D>($"UI/Dialogue/bishop-phase-{phase}");
            Assert.That(expected, Is.Not.Null);
            Assert.That(portrait.texture, Is.SameAs(expected));
            Assert.That(portrait.isActiveAndEnabled, Is.True);
        }
    }
}
