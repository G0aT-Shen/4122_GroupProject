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
            Assert.That(_facilities.ConversationOpen, Is.True);
            yield return ReadyToClick();
            _facilities.ConversationView.ContinueButton.onClick.Invoke();
            yield return null;
            Assert.That(_facilities.ClinicView.IsOpen, Is.True);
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
            yield return OpenDoctor();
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
            Assert.That(_facilities.DoctorAnimationPlaying, Is.True);
            _facilities.SkipDoctorAnimation();
            yield return ReadyToClick();
            Button("装配").onClick.Invoke();
            var disk = new NarrativeProgressService(new NarrativeProgressStore(_path));
            Assert.That(disk.State.EquippedArm, Is.True);
            Assert.That(disk.NextRunSanMaximum, Is.EqualTo(95));
            Assert.That(disk.State.ProstheticLegLevel, Is.Zero);
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator FailedDiskWriteKeepsCurrencyAndShowsRetryFeedback()
        {
            Earn("purchase", false);
            yield return OpenDoctor();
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
            yield return null;
            _bridge.Movies.Skip();
            var movieDeadline = Time.realtimeSinceStartup + 5;
            while (_bridge.MovieSequenceActive && Time.realtimeSinceStartup < movieDeadline) yield return null;
            Assert.That(_bridge.MovieSequenceActive, Is.False);
            yield return ReadyToClick();
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.ClocktowerSketch), Is.True);
            _bridge.Presenter.Archives.RecordButton(NarrativeCatalog.ClocktowerSketch).onClick.Invoke();
            Assert.That(_bridge.Presenter.Archives.ReadingBody.text,
                Is.EqualTo(_bridge.Catalog.GetArchive(NarrativeCatalog.ClocktowerSketch).Text));
            Assert.That(new NarrativeProgressStore(_path).Load().ReadArchives, Does.Contain(NarrativeCatalog.ClocktowerSketch));
            yield return ReadyToClick();
            _bridge.Presenter.FilterArchives("route");
            yield return ReadyToClick();
            _bridge.Presenter.Archives.RecordButton(CampaignNarrativeBridge.RouteArchiveId).onClick.Invoke();
            yield return ReadyToClick();
            ArchiveButton("整理航路 · 1 残页").onClick.Invoke();
            Assert.That(_bridge.Progress.State.RouteResearchUnlocked, Is.True);
            yield return ReadyToClick();
            Assert.That(_facilities.View.IsOpen, Is.False);
            Assert.That(_bridge.Presenter.Archives.ReadingBody.text, Does.Contain("第 4 层：休整"));
            Assert.That(_bridge.Presenter.Archives.ReadingBody.text, Does.Contain("理智 ≥40"));
            Assert.That(new NarrativeProgressStore(_path).Load().OraclePages, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ClinicFiltersKeepFocusOnTheTabAndOnlyModifyTheSelectedBodyPart()
        {
            Earn("selected-part-a", true); Earn("selected-part-b", true);
            yield return OpenDoctor(); yield return ReadyToClick();
            var view = _facilities.ClinicView;
            var heartTab = view.Buttons.Single(b => b.name == "ArchiveFilterheart");
            for (var i = 0; i < view.Buttons.Count && EventSystem.current.currentSelectedGameObject != heartTab.gameObject; i++) view.MoveFocus(1);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(heartTab.gameObject));
            view.SubmitFocused(); yield return ReadyToClick();
            Assert.That(view.SelectedId, Is.EqualTo(ProstheticSlot.Heart.ToString()));
            Assert.That(view.RecordButton(ProstheticSlot.Arm.ToString()), Is.Null);
            Assert.That(view.ReadingBody.text, Does.Contain("最大生命 +20%"));
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(heartTab.gameObject));
            view.SubmitFocused(); yield return ReadyToClick();
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(2), "Confirming a filter twice must never purchase a template.");
            Button("解锁模板 · 1 残页").onClick.Invoke(); yield return ReadyToClick();
            Button("制作 Lv1 · 2 残渣").onClick.Invoke(); _facilities.SkipDoctorAnimation(); yield return ReadyToClick();
            Button("装配").onClick.Invoke(); _facilities.SkipDoctorAnimation(); yield return ReadyToClick();
            Assert.That(_bridge.Progress.State.ProstheticHeartLevel, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.ProstheticArmLevel, Is.Zero);
            Assert.That(_bridge.Progress.NextRunSanMaximum, Is.EqualTo(90));
            Button("卸下").onClick.Invoke(); yield return ReadyToClick();
            Assert.That(new NarrativeProgressService(new NarrativeProgressStore(_path)).NextRunSanMaximum, Is.EqualTo(100));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator RouteRequiresEvidenceAndSaveFailureKeepsPagesUntilSuccessfulRetry()
        {
            Earn("route-retry", false);
            _facilities.Open("study"); yield return null;
            _bridge.Movies.Skip();
            var deadline = Time.realtimeSinceStartup + 5;
            while (_bridge.MovieSequenceActive && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(_bridge.MovieSequenceActive, Is.False);
            yield return ReadyToClick();
            _bridge.Presenter.Archives.RecordButton(CampaignNarrativeBridge.RouteArchiveId).onClick.Invoke(); yield return ReadyToClick();
            var button = _bridge.Presenter.Archives.Buttons.Single(b => b.name == "DetailAction");
            Assert.That(button.interactable, Is.False, "A sketch alone cannot unlock the route.");
            Assert.That(_bridge.Progress.CollectArchive(NarrativeCatalog.MissingRegister), Is.True);
            _bridge.OpenArchives("route", CampaignNarrativeBridge.RouteArchiveId); yield return ReadyToClick();
            Directory.CreateDirectory(_path + ".tmp");
            ArchiveButton("整理航路 · 1 残页").onClick.Invoke(); yield return ReadyToClick();
            Assert.That(_bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.RouteResearchUnlocked, Is.False);
            Assert.That(_bridge.Presenter.Archives.ReadingBody.text, Does.Contain("保存未完成"));
            Directory.Delete(_path + ".tmp");
            ArchiveButton("整理航路 · 1 残页").onClick.Invoke(); yield return ReadyToClick();
            Assert.That(new NarrativeProgressStore(_path).Load().RouteResearchUnlocked, Is.True);
            Assert.That(_bridge.Progress.State.OraclePages, Is.Zero);
            Assert.That(_bridge.Presenter.Archives.Buttons.Any(b => b.name == "DetailAction"), Is.False, "Unlocked route cannot be purchased again.");
            Assert.That(_bridge.Presenter.Archives.ReadingBody.text, Does.Contain("第 4 层：休整"));
            _bridge.Presenter.CloseButton.onClick.Invoke(); yield return ReadyToClick();
            Assert.That(_bridge.MenuOpen, Is.False);
            Assert.That(_facilities.View.IsOpen, Is.False);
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
            yield return OpenDoctor();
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
            yield return OpenDoctor();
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
                    var root = _facilities.ClinicView.Root;
                    var scroll = root.GetComponentsInChildren<ScrollRect>().Single(r => r.name == "ArchiveReadingScroll");
                    Assert.That(scroll.viewport.rect.height, Is.GreaterThan(0), size.ToString());
                    Assert.That(_facilities.ClinicView.ReadingBody.rectTransform.rect.height,
                        Is.GreaterThanOrEqualTo(_facilities.ClinicView.ReadingBody.preferredHeight - 2));
                    var close = _facilities.ClinicView.CloseButton;
                    var closeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(root, close.transform);
                    Assert.That(closeBounds.min.x, Is.GreaterThanOrEqualTo(root.rect.xMin - 1));
                    Assert.That(closeBounds.max.x, Is.LessThanOrEqualTo(root.rect.xMax + 1));
                    Assert.That(closeBounds.min.y, Is.GreaterThanOrEqualTo(root.rect.yMin - 1));
                    Assert.That(closeBounds.max.y, Is.LessThanOrEqualTo(root.rect.yMax + 1));
                    _facilities.ClinicView.MoveFocus(1);
                    Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.Null);
                    foreach (var label in root.GetComponentsInChildren<TMP_Text>())
                    {
                        label.ForceMeshUpdate();
                        Assert.That(label.font, Is.Not.Null, label.name);
                        Assert.That(label.isTextOverflowing, Is.False, label.name + " / " + size);
                    }
                    SaveImage(camera, target, "clinic-" + size.x + ".png");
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

        [UnityTest] public IEnumerator ArchivesShowCollectedArtworkWithoutRevealingFutureClues()
        {
            Assert.That(_bridge.Progress.CollectArchive(NarrativeCatalog.MissingRegister), Is.True);
            var known = ContentIconCatalog.Clue(NarrativeCatalog.MissingRegister);
            var hidden = ContentIconCatalog.Clue(InvestigationCatalog.FatherDeathRecord);
            Assert.That(known, Is.Not.Null);
            Assert.That(hidden, Is.Not.Null);
            Assert.That(_bridge.Progress.HasArchive(InvestigationCatalog.FatherDeathRecord), Is.False);
            _facilities.Open("bookshelf");
            yield return ReadyToClick();
            var browser = _bridge.Presenter.Archives;
            Assert.That(_facilities.MenuOpen, Is.False);
            var images = browser.Root.GetComponentsInChildren<UnityEngine.UI.Image>();
            Assert.That(images.Any(image => image.sprite == known && image.enabled), Is.True);
            Assert.That(images.Any(image => image.sprite == hidden && image.enabled), Is.False);
            browser.RecordButton(NarrativeCatalog.MissingRegister).onClick.Invoke();
            yield return null;
            Assert.That(browser.SelectedId, Is.EqualTo(NarrativeCatalog.MissingRegister));
            Assert.That(browser.Root.GetComponentsInChildren<UnityEngine.UI.Image>()
                .Any(image => image.sprite == known && image.enabled), Is.True);
            Assert.That(_bridge.Progress.IsRead(NarrativeCatalog.MissingRegister), Is.True);
            _bridge.Presenter.CloseButton.onClick.Invoke();
            yield return null;
            _bridge.OpenArchives();
            yield return null;
            Assert.That(_bridge.Presenter.Archives, Is.SameAs(browser));
            Assert.That(browser.SelectedId, Is.EqualTo(NarrativeCatalog.MissingRegister));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator DoctorUpgradePlaysInMapWithoutChangingPlayerOrChargingTwice()
        {
            yield return PrepareDoctorAnimation();
            var doctor = _bridge.Home.Doctor.GetComponent<SpriteRenderer>();
            var rest = doctor.sprite;
            var point = doctor.transform.position;
            var scale = doctor.transform.localScale;
            var player = _campaign.PlayerObject.transform.position;
            var cameraSize = _campaign.RoomCamera.orthographicSize;
            var make = Button("制作 Lv1 · 2 残渣");
            make.onClick.Invoke(); make.onClick.Invoke();
            var saved = File.ReadAllText(_path);
            Assert.That(_facilities.DoctorAnimationPlaying, Is.True);
            Assert.That(_facilities.MenuOpen, Is.True);
            Assert.That(_facilities.ClinicView.IsOpen, Is.False, "Opaque clinic UI must reveal the map animation.");
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.Soundscape.VoiceSource.isPlaying, Is.False);
            var first = doctor.sprite;
            yield return new WaitForSecondsRealtime(.8f);
            Assert.That(doctor.sprite, Is.Not.SameAs(first));
            Assert.That(doctor.sprite.pixelsPerUnit, Is.EqualTo(rest.pixelsPerUnit));
            Assert.That(doctor.transform.position, Is.EqualTo(point));
            Assert.That(doctor.transform.localScale, Is.EqualTo(scale));
            Assert.That(_campaign.PlayerObject.transform.position, Is.EqualTo(player));
            Assert.That(_campaign.RoomCamera.orthographicSize, Is.EqualTo(cameraSize));
            _facilities.Open("lamp");
            Assert.That(_facilities.CurrentPage, Is.EqualTo("clinic"));
            var deadline = Time.realtimeSinceStartup + 5;
            while (_facilities.DoctorAnimationPlaying && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            Assert.That(doctor.sprite, Is.SameAs(rest));
            Assert.That(_facilities.ClinicView.IsOpen, Is.True);
            Assert.That(File.ReadAllText(_path), Is.EqualTo(saved), "Playback and completion must not write or charge again.");
            Assert.That(_bridge.Progress.State.DeepResidue, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator DoctorSkipEquipAndUnloadKeepSavedTransactionAndInputGates()
        {
            yield return PrepareDoctorAnimation();
            Button("制作 Lv1 · 2 残渣").onClick.Invoke();
            _facilities.SkipDoctorAnimation(); _facilities.SkipDoctorAnimation();
            Assert.That(_facilities.ClinicView.IsOpen, Is.True);
            yield return ReadyToClick();
            Button("装配").onClick.Invoke();
            Assert.That(_facilities.DoctorAnimationPlaying, Is.True);
            Assert.That(new NarrativeProgressStore(_path).Load().EquippedArm, Is.True);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape));
            yield return null;
            _facilities.HandleInput(_keyboard);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            Assert.That(_facilities.ClinicView.IsOpen, Is.True, "Esc skips once; it must not also close the restored clinic.");
            Assert.That(_campaign.PlayerInput.AttackPressed, Is.False);
            yield return ReadyToClick();
            Button("卸下").onClick.Invoke();
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            Assert.That(_bridge.Progress.State.EquippedArm, Is.False);
            Assert.That(_bridge.Progress.State.DeepResidue, Is.EqualTo(1));
            Earn("doctor-upgrade-materials", true);
            yield return ReadyToClick();
            Button("升级 Lv2 · 4 残渣").onClick.Invoke();
            Assert.That(_facilities.DoctorAnimationPlaying, Is.True);
            Assert.That(new NarrativeProgressStore(_path).Load().ProstheticArmLevel, Is.EqualTo(2));
            _facilities.SkipDoctorAnimation();
            Assert.That(_bridge.Progress.State.DeepResidue, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator DoctorFailedSaveLeavesClinicVisibleAndNeverStartsAnimation()
        {
            yield return PrepareDoctorAnimation();
            var sprite = _bridge.Home.Doctor.GetComponent<SpriteRenderer>().sprite;
            Directory.CreateDirectory(_path + ".tmp");
            Button("制作 Lv1 · 2 残渣").onClick.Invoke();
            yield return null;
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            Assert.That(_facilities.ClinicView.IsOpen, Is.True);
            Assert.That(_bridge.Home.Doctor.GetComponent<SpriteRenderer>().sprite, Is.SameAs(sprite));
            Assert.That(_bridge.Progress.State.DeepResidue, Is.EqualTo(3));
            Assert.That(_bridge.Progress.State.ProstheticArmLevel, Is.Zero);
            Assert.That(Text(), Does.Contain("保存未完成"));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator DoctorCloseAndDisableRestoreSpriteWithoutLateClinicReopen()
        {
            yield return PrepareDoctorAnimation();
            var doctor = _bridge.Home.Doctor.GetComponent<SpriteRenderer>();
            var rest = doctor.sprite;
            Button("制作 Lv1 · 2 残渣").onClick.Invoke();
            _facilities.Close();
            Assert.That(doctor.sprite, Is.SameAs(rest));
            Assert.That(_facilities.MenuOpen, Is.False);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            yield return OpenDoctor(); yield return ReadyToClick();
            Button("装配").onClick.Invoke();
            _facilities.enabled = false;
            Assert.That(doctor.sprite, Is.SameAs(rest));
            Assert.That(_facilities.MenuOpen, Is.False);
            _facilities.enabled = true;
            yield return new WaitForSecondsRealtime(4.3f);
            Assert.That(_facilities.MenuOpen, Is.False);
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(new NarrativeProgressStore(_path).Load().EquippedArm, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator DoctorWorldReplacementAndDeathCancelWithoutReopeningUi()
        {
            yield return PrepareDoctorAnimation();
            Button("制作 Lv1 · 2 残渣").onClick.Invoke();
            _bridge.ReturnHome(); yield return null;
            Assert.That(_facilities.MenuOpen, Is.False);
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            yield return OpenDoctor(); yield return ReadyToClick();
            var doctor = _bridge.Home.Doctor.GetComponent<SpriteRenderer>();
            var rest = doctor.sprite;
            Button("装配").onClick.Invoke();
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null; yield return null;
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            Assert.That(_facilities.ClinicView.IsOpen, Is.False);
            Assert.That(doctor.sprite, Is.SameAs(rest));
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator PrepareDoctorAnimation()
        {
            Earn("doctor-materials", true);
            yield return OpenDoctor(); yield return ReadyToClick();
            Button("解锁模板 · 1 残页").onClick.Invoke();
            Assert.That(_facilities.DoctorAnimationPlaying, Is.False);
            yield return ReadyToClick();
        }

        // Test arrange goes through the production income and settlement ledger, never a player profile.
        private void Earn(string id, bool elite)
        {
            Assert.That(_bridge.Progress.BeginRun(id), Is.True);
            Assert.That(_bridge.Progress.RecordFirstCombatClear(id), Is.True);
            if (elite) Assert.That(_bridge.Progress.RecordDeepResidue(3, "test-elite", id), Is.True);
            Assert.That(_bridge.Progress.EndRun(NarrativeRunEndReason.Interrupted, id), Is.True);
        }
        private IEnumerator OpenDoctor()
        {
            _facilities.Open("doctor");
            yield return ReadyToClick();
            Assert.That(_facilities.ConversationOpen, Is.True);
            _facilities.ConversationView.ContinueButton.onClick.Invoke();
            yield return null;
        }
        private IEnumerator ReadyToClick() { yield return null; yield return new WaitForSecondsRealtime(.21f); }
        private UnityEngine.UI.Button Button(string label) => (_facilities.ClinicView?.IsOpen == true ? _facilities.ClinicView.Buttons : _facilities.View.Buttons).First(b => b.interactable &&
            b.GetComponentInChildren<TMP_Text>(true).text == label);
        private string Text() => string.Join("\n", (_facilities.ClinicView?.IsOpen == true ? _facilities.ClinicView.Root : _facilities.View.Root).GetComponentsInChildren<TMP_Text>().Select(label => label.text));
        private UnityEngine.UI.Button ArchiveButton(string label) => _bridge.Presenter.Archives.Buttons.Single(b => b.interactable && b.GetComponentInChildren<TMP_Text>().text == label);
        private static void SaveImage(Camera camera, RenderTexture target, string name)
        {
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
                var directory = Path.GetFullPath("docs/evidence/current/home-directory-refactor-2026-10-25");
                Directory.CreateDirectory(directory); File.WriteAllBytes(Path.Combine(directory, name), image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; UnityEngine.Object.Destroy(image); }
        }
    }
}
