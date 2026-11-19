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
    /// <summary>NPC encounters use the real home interaction, dedicated portrait and production facility commands.</summary>
    public sealed class HomeNpcConversationPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private Scene _scene;
        private Keyboard _keyboard;
        private Gamepad _gamepad;
        private string _directory, _path, _oldPath;
        private bool _oldEnabled, _oldShowStartMenu;
        private int _runStarts;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        private HomeFacilityController Facilities => _bridge.Facilities;
        private HomeDepartureSequence Departure => _bridge.Departure;
        private Rigidbody2D Body => _campaign.PlayerObject.GetComponent<Rigidbody2D>();
        private PlayerController Controller => _campaign.PlayerObject.GetComponent<PlayerController>();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _oldEnabled = NarrativeRuntimeOptions.Enabled;
            _oldShowStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _oldPath = NarrativeRuntimeOptions.ProfilePathOverride;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperNpcConversationTests", Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_directory, "progress.json");
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = _path;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            Assert.That(Facilities, Is.Not.Null);
            Assert.That(_bridge.InHome, Is.True);
            _runStarts = 0;
            _campaign.RunStarted += CountRun;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            try
            {
                Time.timeScale = 1;
                if (_keyboard != null) InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
                if (_gamepad != null) InputSystem.QueueStateEvent(_gamepad, new GamepadState());
                if (_campaign != null) _campaign.RunStarted -= CountRun;
                if (_scene.IsValid() && _scene.isLoaded)
                {
                    SceneManager.SetActiveScene(SceneManager.CreateScene("NPC conversation test cleanup"));
                    yield return SceneManager.UnloadSceneAsync(_scene);
                }
            }
            finally
            {
                NarrativeRuntimeOptions.Enabled = _oldEnabled;
                NarrativeRuntimeOptions.ShowStartMenu = _oldShowStartMenu;
                NarrativeRuntimeOptions.ProfilePathOverride = _oldPath;
                if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
                if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
                InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
                if (!string.IsNullOrEmpty(_directory) && Directory.Exists(_directory)) Directory.Delete(_directory, true);
                Time.timeScale = 1;
            }
        }

        private void CountRun() => _runStarts++;

        [UnityTest]
        public IEnumerator MedicalTopicUsesOnlyCollectedDocumentsAndSwitchesBothPortraitsAndExactVoices()
        {
            Facilities.OpenNpc("doctor"); yield return ReadyToClick();
            Assert.That(Facilities.ConversationView.TopicButton.gameObject.activeSelf, Is.False);
            Facilities.Close(); yield return ReadyToClick();
            _bridge.Progress.CollectArchive(NarrativeCatalog.MedicalNotes);
            Facilities.OpenNpc("doctor"); yield return ReadyToClick();
            var view = Facilities.ConversationView;
            Assert.That(view.TopicButton.gameObject.activeSelf, Is.True);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.RightArrow)); yield return null;
            yield return ReleaseInputs();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter)); yield return null;
            yield return ReleaseInputs();
            Assert.That(Facilities.ConversationOpen, Is.False, "Right selects the visible Return button.");
            Facilities.OpenNpc("doctor"); yield return ReadyToClick();
            var state = _bridge.Progress.State;
            var doctorPortrait = view.Portrait.sprite;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.UpArrow)); yield return null;
            yield return ReleaseInputs();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter)); yield return null;
            yield return ReleaseInputs();
            var lines = DoctorRecordConversationCatalog.LoadDefault().AvailableLines(state);
            Assert.That(lines.Count, Is.EqualTo(8));
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                Assert.That(view.DialogueText.text, Is.EqualTo(line.text));
                Assert.That(view.SpeakerText.text, Does.Contain(line.speaker == "骸" ? "骸" : "奈特"));
                Assert.That(view.Portrait.sprite, Is.Not.Null);
                Assert.That(view.Portrait.sprite == doctorPortrait, Is.EqualTo(line.speaker == "骸"));
                Assert.That(_campaign.Soundscape.VoiceSource.clip, Is.SameAs(DialogueVoiceCatalog.LoadDefault().Resolve(line.speaker, line.text)));
                Assert.That(_campaign.Soundscape.VoiceSource.isPlaying, Is.True, line.text);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(Facilities.ClinicView?.IsOpen == true, Is.False);
                view.ContinueButton.onClick.Invoke(); view.ContinueButton.onClick.Invoke(); yield return ReadyToClick();
            }
            Assert.That(view.ContinueButton.GetComponentInChildren<TMP_Text>().text, Is.EqualTo("义体改造"));
            Assert.That(_bridge.Progress.State, Is.SameAs(state));
            Assert.That(_bridge.Progress.HasArchive("evidence_bell_case_sheet"), Is.False);
            Facilities.Close(); yield return ReadyToClick();
            _bridge.Progress.CollectArchive("evidence_bell_case_sheet");
            Facilities.OpenNpc("doctor"); yield return ReadyToClick();
            view.TopicButton.onClick.Invoke(); yield return ReadyToClick();
            lines = DoctorRecordConversationCatalog.LoadDefault().AvailableLines(_bridge.Progress.State);
            Assert.That(lines.Count, Is.EqualTo(14));
            foreach (var line in lines)
            {
                Assert.That(view.DialogueText.text, Is.EqualTo(line.text));
                Assert.That(_campaign.Soundscape.VoiceSource.clip, Is.SameAs(DialogueVoiceCatalog.LoadDefault().Resolve(line.speaker, line.text)));
                view.ContinueButton.onClick.Invoke(); yield return ReadyToClick();
            }
            Assert.That(_bridge.Progress.HasArchive(InvestigationCatalog.FatherDeathRecord), Is.False);
            Facilities.Close(); yield return ReadyToClick();
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(Controller.ControlsEnabled, Is.True);
            AssertNoDeparture();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MedicalTopicAndAllLinesFitTwoAspectRatios()
        {
            _bridge.Progress.CollectArchive(NarrativeCatalog.MedicalNotes);
            _bridge.Progress.CollectArchive("evidence_bell_case_sheet");
            Facilities.OpenNpc("doctor"); yield return ReadyToClick();
            var view = Facilities.ConversationView;
            var canvas = view.GetComponentInParent<Canvas>();
            var cameraObject = new GameObject("Doctor topic layout camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            RenderTexture target = null;
            try
            {
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768) })
                {
                    target = new RenderTexture(size.x, size.y, 24); camera.targetTexture = target;
                    yield return ReadyToClick();
                    AssertConversationLayout(view, size);
                    CaptureConversation(camera, target, "doctor-topic-" + size.x);
                    view.TopicButton.onClick.Invoke(); yield return ReadyToClick();
                    var lines = DoctorRecordConversationCatalog.LoadDefault().AvailableLines(_bridge.Progress.State);
                    for (var i = 0; i < lines.Count; i++)
                    {
                        Assert.That(view.DialogueText.text, Is.EqualTo(lines[i].text));
                        AssertConversationLayout(view, size);
                        if (i < 2) CaptureConversation(camera, target, (i == 0 ? "nate-record-" : "doctor-record-") + size.x);
                        view.ContinueButton.onClick.Invoke(); yield return ReadyToClick();
                    }
                    Assert.That(view.TopicButton.gameObject.activeSelf, Is.True);
                    camera.targetTexture = null; UnityEngine.Object.Destroy(target); target = null;
                }
            }
            finally
            {
                camera.targetTexture = null; if (target != null) UnityEngine.Object.Destroy(target);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
                UnityEngine.Object.Destroy(cameraObject);
            }
            LogAssert.NoUnexpectedReceived();
        }

        private static void AssertConversationLayout(NpcConversationCanvasView view, Vector2Int size)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var text in view.Root.GetComponentsInChildren<TMP_Text>())
            {
                text.ForceMeshUpdate();
                Assert.That(text.isTextOverflowing, Is.False, text.name + " / " + size);
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(view.Root, text.transform);
                Assert.That(view.Root.rect.Contains(bounds.min) && view.Root.rect.Contains(bounds.max), Is.True, text.name);
            }
            var textBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(view.Root, view.DialogueText.transform);
            var button = view.TopicButton.gameObject.activeSelf ? view.TopicButton : view.ContinueButton;
            var buttonBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(view.Root, button.transform);
            Assert.That(textBounds.min.y, Is.GreaterThan(buttonBounds.max.y), "Reading body must stay above buttons.");
        }

        private static void CaptureConversation(Camera camera, RenderTexture target, string name)
        {
            var active = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
                var directory = Path.GetFullPath("docs/evidence/current/archive-documents-doctor-2026-10-25");
                Directory.CreateDirectory(directory); File.WriteAllBytes(Path.Combine(directory, name + ".png"), image.EncodeToPNG());
            }
            finally { RenderTexture.active = active; UnityEngine.Object.Destroy(image); }
        }

        [UnityTest]
        public IEnumerator DoctorInteractionShowsDedicatedPortraitAndDialogueBeforeProstheticDetails()
        {
            InteractWithStation("clinic");
            yield return null;
            AssertConversation("骸");
            var state = _bridge.Progress.State;
            yield return ReadyToClick();
            Facilities.ConversationView.ContinueButton.onClick.Invoke();
            yield return null;
            Assert.That(Facilities.ConversationOpen, Is.False);
            Assert.That(Facilities.ClinicView.IsOpen, Is.True);
            Assert.That(Facilities.View.IsOpen, Is.False);
            Assert.That(Facilities.MenuOpen, Is.True);
            var details = string.Join("\n", Facilities.ClinicView.Root.GetComponentsInChildren<TMP_Text>().Select(text => text.text));
            Assert.That(details, Does.Contain(HomeFacilityController.ProstheticName(ProstheticSlot.Arm)));
            Assert.That(details, Does.Contain("材料来源"));
            Assert.That(_bridge.Progress.State, Is.SameAs(state), "Reading an NPC and its information page must not purchase anything.");
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Controller.ControlsEnabled, Is.False);
            AssertNoDeparture();
        }

        [UnityTest]
        public IEnumerator FurnitureInteractionsOpenTheirInformationWithoutAnNpcConversation()
        {
            foreach (var id in new[] { "parts_cabinet", "study", "shrine", "lamp", "arrival" })
            {
                InteractWithStation(id);
                yield return null;
                if (id == "study")
                {
                    _bridge.Movies.Skip();
                    var deadline = Time.realtimeSinceStartup + 5;
                    while (_bridge.MovieSequenceActive && Time.realtimeSinceStartup < deadline) yield return null;
                    Assert.That(_bridge.MovieSequenceActive, Is.False);
                }
                Assert.That(Facilities.ConversationOpen, Is.False, id + " is a furniture interaction.");
                Assert.That(id == "study" ? _bridge.Presenter.Archives?.IsOpen == true : Facilities.View.IsOpen, Is.True, id + " opens its information view directly.");
                Assert.That(_bridge.MenuOpen, Is.True);
                if (id == "study") _bridge.Presenter.CloseButton.onClick.Invoke(); else Facilities.Close();
                yield return null;
                yield return null;
                Assert.That(Facilities.MenuOpen, Is.False);
                Assert.That(Controller.ControlsEnabled, Is.True);
            }
            AssertNoDeparture();
        }

        [UnityTest]
        public IEnumerator HeldEnterCannotSkipDoctorDialogueOrPurchaseFromTheFollowingDetails()
        {
            // Make the first genuine upgrade action affordable, so accidental submit-through
            // would be observable as a real ledger mutation rather than a disabled-button no-op.
            Assert.That(_bridge.Progress.BeginRun("npc-input-ledger"), Is.True);
            Assert.That(_bridge.Progress.RecordFirstCombatClear("npc-input-ledger"), Is.True);
            Assert.That(_bridge.Progress.EndRun(NarrativeRunEndReason.Interrupted, "npc-input-ledger"), Is.True);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return null;
            InteractWithStation("clinic");
            yield return new WaitForSecondsRealtime(.25f);
            AssertConversation("骸");
            var state = _bridge.Progress.State;
            Assert.That(state.OraclePages, Is.EqualTo(1));
            yield return ReleaseInputs();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return null;
            yield return null;
            Assert.That(Facilities.ConversationOpen, Is.False, "A fresh confirmation advances only to the NPC's information.");
            Assert.That(Facilities.ClinicView.IsOpen, Is.True);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(_bridge.Progress.State, Is.SameAs(state), "Keeping Enter held must not activate the newly revealed upgrade button.");
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.UnlockedProstheticTemplates, Is.Empty);
            AssertNoDeparture();
        }

        [UnityTest]
        public IEnumerator HeldGamepadSubmitCannotSkipFerrymanDialogueOrLaunchTheBoat()
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return BoardForConversation();
            yield return new WaitForSecondsRealtime(.2f);
            AssertConversation("鸦");
            Assert.That(Departure.AwaitingDeparture, Is.True);
            AssertNoDeparture();
            yield return ReleaseInputs();
            InputSystem.QueueStateEvent(_gamepad, new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return null;
            Assert.That(Facilities.ConversationOpen, Is.False);
            Assert.That(Facilities.View.IsOpen, Is.True);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Conversation),
                "Holding A after advancing must not activate the new departure button.");
            Assert.That(Body.simulated, Is.False);
            AssertNoDeparture();
        }

        [UnityTest]
        public IEnumerator CancellingAndDoubleSubmittingThenReturningHomeLeavesNoNpcLockOrDeparture()
        {
            InteractWithStation("clinic");
            yield return ReadyToClick();
            var back = Facilities.ConversationView.BackButton;
            back.onClick.Invoke();
            back.onClick.Invoke();
            yield return null;
            Assert.That(Facilities.MenuOpen, Is.False);
            Assert.That(Facilities.ConversationOpen, Is.False);
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            AssertNoDeparture();

            yield return BoardForConversation();
            yield return ReadyToClick();
            back = Facilities.ConversationView.BackButton;
            back.onClick.Invoke();
            back.onClick.Invoke();
            yield return Until(() => !Departure.Busy, 4, "Cancelling ferryman dialogue returns to the dock");
            yield return null;
            Assert.That(Facilities.MenuOpen, Is.False);
            Assert.That(Body.simulated, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.True);
            AssertNoDeparture();

            yield return BoardForConversation();
            yield return ReadyToClick();
            var next = Facilities.ConversationView.ContinueButton;
            next.onClick.Invoke();
            next.onClick.Invoke();
            yield return null;
            Assert.That(Facilities.ConversationOpen, Is.False);
            Assert.That(Facilities.View.IsOpen, Is.True);
            Assert.That(Departure.AwaitingDeparture, Is.True, "Double-clicking dialogue continuation must not select departure details.");
            AssertNoDeparture();
            _bridge.ReturnHome();
            yield return null;
            yield return null;
            Assert.That(Facilities.ConversationOpen, Is.False);
            Assert.That(Facilities.View.IsOpen, Is.False);
            Assert.That(Facilities.MenuOpen, Is.False);
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Idle));
            Assert.That(Body.simulated, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            AssertNoDeparture();
        }

        private void InteractWithStation(string id)
        {
            _campaign.PlayerObject.transform.position = _bridge.Home.FindStation(id);
            Body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            Assert.That(_bridge.Home.TryInteract(), Is.True, "Production home interaction: " + id);
        }

        private IEnumerator BoardForConversation()
        {
            InteractWithStation("pier");
            Assert.That(Departure.Phase, Is.EqualTo(HomeDepartureSequence.DeparturePhase.Boarding));
            yield return Until(() => Departure.AwaitingDeparture && Facilities.ConversationOpen, 8,
                "Boarding before the ferryman portrait conversation");
        }

        private void AssertConversation(string name)
        {
            Assert.That(Facilities.ConversationOpen, Is.True);
            Assert.That(Facilities.View.IsOpen, Is.False, "The portrait and dialogue must appear before the information page.");
            Assert.That(Facilities.MenuOpen, Is.True);
            Assert.That(_bridge.MenuOpen, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            var view = Facilities.ConversationView;
            Assert.That(view.Root.gameObject.activeInHierarchy, Is.True);
            Assert.That(view.Root.GetComponentInParent<Canvas>(), Is.Not.Null);
            Assert.That(view.Portrait.sprite, Is.Not.Null, "Each NPC needs its own imported portrait.");
            Assert.That(view.Portrait.sprite.texture.width, Is.GreaterThanOrEqualTo(512));
            Assert.That(view.Portrait.sprite.texture.height, Is.GreaterThanOrEqualTo(768),
                "Do not enlarge the 160×192 world sprite into a dialogue portrait.");
            var text = string.Join("\n", view.Root.GetComponentsInChildren<TMP_Text>().Select(label => label.text));
            Assert.That(text, Does.Contain(name));
            Assert.That(text.Length, Is.GreaterThan(20), "The NPC introduction includes an actual line of dialogue.");
            var expectedVoice = DialogueVoiceCatalog.LoadDefault().Resolve(name, view.DialogueText.text);
            Assert.That(expectedVoice, Is.Not.Null, "The real doctor/boarding interaction must have exact spoken audio.");
            Assert.That(_campaign.Soundscape.VoiceSource.clip, Is.SameAs(expectedVoice));
        }

        private void AssertNoDeparture()
        {
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.Graph, Is.Null);
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(_runStarts, Is.Zero);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
        }

        private IEnumerator ReleaseInputs()
        {
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            InputSystem.QueueStateEvent(_gamepad, new GamepadState());
            yield return null;
            yield return new WaitForSecondsRealtime(.21f);
        }

        private static IEnumerator ReadyToClick()
        { yield return null; yield return new WaitForSecondsRealtime(.21f); }

        private static IEnumerator Until(Func<bool> predicate, float timeout, string operation)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return new WaitForSecondsRealtime(.02f);
            Assert.That(predicate(), Is.True, operation + " exceeded its realtime timeout.");
        }
    }
}
