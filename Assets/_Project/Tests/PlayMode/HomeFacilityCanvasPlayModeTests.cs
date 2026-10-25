using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Production Playable + Canvas commands; every save belongs to a disposable profile.</summary>
    public sealed class HomeFacilityCanvasPlayModeTests
    {
        private string _directory, _path, _oldPath;
        private bool _oldEnabled;
        private Scene _scene;
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private HomeFacilityController _facilities;
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        [UnitySetUp] public IEnumerator Setup()
        {
            _oldEnabled = NarrativeRuntimeOptions.Enabled;
            _oldPath = NarrativeRuntimeOptions.ProfilePathOverride;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperFacilityPlayMode", Guid.NewGuid().ToString("N"));
            _path = Path.Combine(_directory, "progress.json");
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ProfilePathOverride = _path;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null; yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            _facilities = _bridge.Facilities;
            Assert.That(_facilities, Is.Not.Null);
            Assert.That(_bridge.InHome, Is.True);
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            if (Directory.Exists(_path + ".tmp")) Directory.Delete(_path + ".tmp");
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Home facility test cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            NarrativeRuntimeOptions.Enabled = _oldEnabled;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldPath;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
            Time.timeScale = 1;
        }

        [UnityTest] public IEnumerator FurnitureInteractionOpensCanvasPausesAndRestoresWalking()
        {
            var station = _bridge.Home.Stations.First(s => s.Id == "clinic");
            _campaign.PlayerObject.transform.position = station.Position;
            Physics2D.SyncTransforms();
            Assert.That(_bridge.Home.TryInteract(), Is.True);
            yield return null;
            Assert.That(_facilities.MenuOpen, Is.True);
            Assert.That(_bridge.MenuOpen, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False);
            Assert.That(_facilities.GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.ScreenSpaceOverlay));
            Assert.That(_facilities.GetComponent<GraphicRaycaster>(), Is.Not.Null);
            _facilities.Close();
            yield return null;
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator HoldingSouthFromShrineMovesTheRealPlayerThroughItsDoor()
        {
            var home = _bridge.Home;
            var player = _campaign.PlayerObject;
            var body = player.GetComponent<Rigidbody2D>();
            var controller = player.GetComponent<PlayerController>();
            var start = home.FindStation("shrine");
            player.transform.position = start;
            body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return null;
            Assert.That(body.simulated, Is.True);
            Assert.That(controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(_bridge.Travelling, Is.False);

            var minimumInputY = 0f;
            var minimumVelocityY = 0f;
            // This keyboard is created before the production scene loads in Setup. Let the
            // normal Input System / Update / FixedUpdate loop drive the actual Rigidbody2D.
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.S));
            var releaseAt = Time.realtimeSinceStartup + 1f;
            try
            {
                while (Time.realtimeSinceStartup < releaseAt)
                {
                    yield return null;
                    minimumInputY = Mathf.Min(minimumInputY, _campaign.PlayerInput.Move.y);
                    minimumVelocityY = Mathf.Min(minimumVelocityY, body.linearVelocity.y);
                }
            }
            finally
            {
                InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            }
            yield return new WaitForSecondsRealtime(.12f);
            var diagnostic = $"Observed Move.y {minimumInputY:0.00}, velocity.y {minimumVelocityY:0.00}, position {body.position}.";
            Assert.That(Vector2.Distance(start, body.position), Is.GreaterThan(2f), diagnostic);
            Assert.That(body.position.y, Is.LessThan(home.ToWorld(new Vector2(768, 365)).y),
                "The real player body must cross south of the shrine doorway. " + diagnostic);
            Assert.That(_campaign.PlayerInput.Move, Is.EqualTo(Vector2.zero), "Releasing S must release movement.");
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(_facilities.MenuOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_bridge.Travelling, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator RealCanvasButtonsUnlockMakeAndEquipWithoutDuplicateCosts()
        {
            Earn("materials", true);
            _facilities.Open("surgery_chair");
            yield return ReadyToClick();
            var unlock = Button("解锁模板 · 1 残页");
            unlock.onClick.Invoke(); unlock.onClick.Invoke();
            Assert.That(_bridge.Progress.State.IsTemplateUnlocked(ProstheticSlot.Arm), Is.True);
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            yield return ReadyToClick();
            var make = Button("制作 Lv1 · 2 残渣");
            make.onClick.Invoke(); make.onClick.Invoke();
            Assert.That(_bridge.Progress.State.ProstheticArmLevel, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.DeepResidue, Is.EqualTo(1));
            yield return ReadyToClick();
            Button("装配").onClick.Invoke();
            var disk = new NarrativeProgressService(new NarrativeProgressStore(_path));
            Assert.That(disk.State.EquippedArm, Is.True);
            Assert.That(disk.NextRunSanMaximum, Is.EqualTo(95));
            Assert.That(disk.State.ProstheticLegLevel, Is.Zero);
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            Assert.That(_facilities.Assembly.Busy, Is.True);
            Assert.That(_facilities.Assembly.FirstPlayback, Is.True);
            Assert.That(_bridge.Home.InteractionsEnabled, Is.False);
            _facilities.Assembly.Skip(); _facilities.Assembly.Skip();
            Assert.That(_facilities.Assembly.Busy, Is.False);
            Assert.That(_bridge.Home.InteractionsEnabled, Is.True);
            Assert.That(new NarrativeProgressStore(_path).Load().DeepResidue, Is.EqualTo(1));
            Assert.That(_facilities.Assembly.Play(null), Is.True);
            Assert.That(_facilities.Assembly.FirstPlayback, Is.False);
            _facilities.Close();
            Assert.That(_facilities.Assembly.Busy, Is.False);
            Assert.That(_bridge.Home.InteractionsEnabled, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator C12DedicatedPosesCameraAndPhysicsRestoreAfterNaturalCompletion()
        {
            var reduced = CombatEffects.ReducedMotion; CombatEffects.SetReducedMotion(false);
            try
            {
                _facilities.Open("clinic"); yield return null;
                var sequence = _facilities.Assembly;
                var player = _campaign.PlayerObject.transform;
                var body = player.GetComponent<Rigidbody2D>();
                var position = player.position; var simulated = body.simulated;
                var velocity = new Vector2(.2f, .1f); body.linearVelocity = velocity; body.angularVelocity = 3;
                var doctor = _bridge.Home.Doctor; var doctorPosition = doctor.position;
                var doctorSprite = doctor.GetComponent<SpriteRenderer>().sprite;
                var camera = _campaign.RoomCamera; var cameraPosition = camera.transform.position; var size = camera.orthographicSize;
                int completed = 0;
                Assert.That(sequence.HeroAnimationAvailable && sequence.DoctorAnimationAvailable, Is.True);
                Assert.That(sequence.Play(() => completed++), Is.True);
                Assert.That(sequence.Play(null), Is.False);
                Assert.That(body.simulated, Is.False);
                var clock = sequence.GetComponent<CanvasTransition>();
                clock.Tick(AssemblyTimeline.FirstDuration * .7f);
                yield return null;
                Assert.That(sequence.ControlsCamera, Is.True);
                Assert.That(camera.orthographicSize, Is.LessThan(size));
                var view = player.GetComponentInChildren<CA01VideoMotionTrial>();
                Assert.That(view.CurrentClip, Is.EqualTo("c12_assembly"));
                Assert.That(view.CurrentFrame, Is.EqualTo(5));
                clock.Tick(10);
                Assert.That(completed, Is.EqualTo(1)); Assert.That(sequence.Busy, Is.False);
                Assert.That(player.position, Is.EqualTo(position)); Assert.That(body.simulated, Is.EqualTo(simulated));
                Assert.That(body.linearVelocity, Is.EqualTo(velocity)); Assert.That(body.angularVelocity, Is.EqualTo(3));
                Assert.That(doctor.position, Is.EqualTo(doctorPosition));
                Assert.That(doctor.GetComponent<SpriteRenderer>().sprite, Is.EqualTo(doctorSprite));
                Assert.That(camera.transform.position, Is.EqualTo(cameraPosition)); Assert.That(camera.orthographicSize, Is.EqualTo(size));
                Assert.That(new NarrativeProgressStore(_path).Load().AssemblySeen, Is.True);
                Assert.That(sequence.Play(null), Is.True); Assert.That(sequence.FirstPlayback, Is.False);
                sequence.Cancel(); Assert.That(view.CurrentClip, Is.Not.EqualTo("c12_assembly"));
                Assert.That(_bridge.Home.InteractionsEnabled, Is.True);
                LogAssert.NoUnexpectedReceived();
            }
            finally { CombatEffects.SetReducedMotion(reduced); }
        }

        [UnityTest] public IEnumerator C12ReturnHomeCancelsWithoutRestoringOldWorldPlacement()
        {
            _facilities.Open("clinic"); yield return null;
            int completed = 0;
            Assert.That(_facilities.Assembly.Play(() => completed++), Is.True);
            var oldHome = _bridge.Home;
            _bridge.ReturnHome(); yield return null;
            Assert.That(_facilities.Assembly.Busy, Is.False); Assert.That(completed, Is.Zero);
            Assert.That(_bridge.Home, Is.Not.EqualTo(oldHome));
            Assert.That(_campaign.PlayerObject.transform.position, Is.EqualTo(_bridge.Home.ArrivalPoint));
            Assert.That(_campaign.PlayerObject.GetComponent<Rigidbody2D>().simulated, Is.True);
            Assert.That(_bridge.Progress.State.AssemblySeen, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator C12DeathAtFinalSampleCancelsWithoutMarkingWatchedOrInvokingCallback()
        {
            _facilities.Open("clinic"); yield return null;
            int completed = 0; var sequence = _facilities.Assembly;
            Assert.That(sequence.Play(() => completed++), Is.True);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            // Completion may run before this component's Update: the sample must recheck context.
            sequence.GetComponent<CanvasTransition>().Complete();
            Assert.That(sequence.Busy, Is.False); Assert.That(completed, Is.Zero);
            Assert.That(_bridge.Progress.State.AssemblySeen, Is.False);
            Assert.That(_campaign.PlayerObject.GetComponent<Rigidbody2D>().simulated, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator FailedDiskWriteKeepsCurrencyAndShowsRetryFeedback()
        {
            Earn("purchase", false);
            _facilities.Open("clinic");
            yield return ReadyToClick();
            Directory.CreateDirectory(_path + ".tmp");
            Button("解锁模板 · 1 残页").onClick.Invoke();
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.IsTemplateUnlocked(ProstheticSlot.Arm), Is.False);
            Assert.That(Text(), Does.Contain("保存未完成"));
            Directory.Delete(_path + ".tmp");
            yield return ReadyToClick();
            Button("解锁模板 · 1 残页").onClick.Invoke();
            Assert.That(_bridge.Progress.State.IsTemplateUnlocked(ProstheticSlot.Arm), Is.True);
            Assert.That(new NarrativeProgressStore(_path).Load().OraclePages, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator PrayerDoesNotLeakUnknownNamesAndNeedsUnlockBeforeSelection()
        {
            Earn("prayer", false);
            _facilities.Open("shrine");
            yield return ReadyToClick();
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                Assert.That(Text(), Does.Not.Contain(NarrativeCatalog.GodName(god)));
            Assert.That(_facilities.View.Buttons.Any(b => b.interactable), Is.False);
            Assert.That(_bridge.Progress.TrySelectPrayer(BlessingGod.KindledSun), Is.False);
            _bridge.Progress.RevealGod(BlessingGod.KindledSun);
            yield return ReadyToClick();
            Button("解锁祈愿 · 1 残页").onClick.Invoke();
            Assert.That(_bridge.Progress.State.SelectedPrayer, Is.Null);
            yield return ReadyToClick();
            Button("祈愿此神系").onClick.Invoke();
            Assert.That(new NarrativeProgressStore(_path).Load().SelectedPrayer, Is.EqualTo(BlessingGod.KindledSun));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator InvestigationReadsRealArchiveAndUnlocksRouteWithEvidence()
        {
            Earn("research", false);
            _bridge.Progress.CollectArchive(NarrativeCatalog.MissingRegister);
            _facilities.Open("study");
            yield return ReadyToClick();
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.ClocktowerSketch), Is.True);
            Button("钟楼草图").onClick.Invoke();
            Assert.That(Text(), Does.Contain("是他的笔迹"));
            Assert.That(new NarrativeProgressStore(_path).Load().ReadArchives, Does.Contain(NarrativeCatalog.ClocktowerSketch));
            _facilities.Open("study");
            yield return ReadyToClick();
            Button("整理航路 · 1 残页").onClick.Invoke();
            Assert.That(_bridge.Progress.State.RouteResearchUnlocked, Is.True);
            yield return ReadyToClick();
            Button("阅读下次航路").onClick.Invoke();
            Assert.That(Text(), Does.Contain("第 4 层：休整"));
            Assert.That(Text(), Does.Contain("理智 ≥40"));
            Assert.That(new NarrativeProgressStore(_path).Load().OraclePages, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator SettingsFromHomeCanReturnWithoutStuckPauseOrGameplayInput()
        {
            _facilities.Open("home");
            yield return ReadyToClick();
            Button("设置").onClick.Invoke();
            yield return null;
            Assert.That(_facilities.MenuOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            hud.Root.Q<UnityEngine.UI.Button>("modalCancel").onClick.Invoke();
            yield return null;
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator EscapeAndHeldAttackDoNotPassThroughFurnitureClose()
        {
            _facilities.Open("clinic");
            yield return ReadyToClick();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.J, Key.Space));
            yield return null;
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            Assert.That(_campaign.PlayerInput.DashPressed, Is.False);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape, Key.J, Key.Space));
            yield return null;
            Assert.That(_facilities.MenuOpen, Is.False);
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            Assert.That(_campaign.PlayerInput.DashPressed, Is.False);
            yield return null;
            Assert.That(_bridge.MenuOpen, Is.False, "Holding Escape must not reopen the home menu.");
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator FacilityCanvasScrollsAt720pAndFourByThreeWithoutClippingClose()
        {
            Earn("layout", true);
            _facilities.Open("clinic");
            yield return ReadyToClick();
            var canvas = _facilities.GetComponent<Canvas>();
            var cameraObject = new GameObject("Facility layout camera");
            var camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera; canvas.planeDistance = 10;
            RenderTexture target = null;
            try
            {
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768) })
                {
                    target = new RenderTexture(size.x, size.y, 16);
                    camera.targetTexture = target;
                    yield return null; yield return null;
                    Canvas.ForceUpdateCanvases();
                    Assert.That(camera.pixelWidth, Is.EqualTo(size.x));
                    Assert.That(camera.pixelHeight, Is.EqualTo(size.y));
                    var root = _facilities.View.Root;
                    var scroll = root.GetComponentInChildren<ScrollRect>();
                    Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height), size.ToString());
                    var close = root.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == "CloseFacility");
                    var closeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, close.transform);
                    Assert.That(closeBounds.min.x, Is.GreaterThanOrEqualTo(root.rect.xMin - 1));
                    Assert.That(closeBounds.max.x, Is.LessThanOrEqualTo(root.rect.xMax + 1));
                    Assert.That(closeBounds.min.y, Is.GreaterThanOrEqualTo(root.rect.yMin - 1));
                    Assert.That(closeBounds.max.y, Is.LessThanOrEqualTo(root.rect.yMax + 1));
                    _facilities.View.MoveFocus(1);
                    Canvas.ForceUpdateCanvases();
                    var selected = EventSystem.current.currentSelectedGameObject;
                    Assert.That(selected, Is.Not.Null);
                    var selectedBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, selected.transform);
                    Assert.That(selectedBounds.min.y, Is.GreaterThanOrEqualTo(scroll.viewport.rect.yMin - 2));
                    Assert.That(selectedBounds.max.y, Is.LessThanOrEqualTo(scroll.viewport.rect.yMax + 2));
                    foreach (var label in root.GetComponentsInChildren<TMP_Text>())
                        Assert.That(label.font, Is.Not.Null, label.name);
                    camera.targetTexture = null;
                    UnityEngine.Object.Destroy(target); target = null;
                }
            }
            finally
            {
                camera.targetTexture = null;
                if (target != null) UnityEngine.Object.Destroy(target);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
                UnityEngine.Object.Destroy(cameraObject);
            }
            LogAssert.NoUnexpectedReceived();
        }

        // Test arrange goes through the production income and settlement ledger, never a player profile.
        private void Earn(string id, bool elite)
        {
            Assert.That(_bridge.Progress.BeginRun(id), Is.True);
            Assert.That(_bridge.Progress.RecordFirstCombatClear(id), Is.True);
            if (elite) Assert.That(_bridge.Progress.RecordDeepResidue(3, "test-elite", id), Is.True);
            Assert.That(_bridge.Progress.EndRun(NarrativeRunEndReason.Interrupted, id), Is.True);
        }
        private IEnumerator ReadyToClick() { yield return null; yield return new WaitForSecondsRealtime(.21f); }
        private UnityEngine.UI.Button Button(string label) => _facilities.View.Buttons.First(b => b.interactable &&
            b.GetComponentInChildren<TMP_Text>(true).text == label);
        private string Text() => string.Join("\n", _facilities.View.Root.GetComponentsInChildren<TMP_Text>().Select(label => label.text));
    }
}
