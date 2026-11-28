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
    public sealed class HomeStreamliningPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private string _directory, _oldPath, _oldRoot;
        private bool _oldEnabled, _oldStart;
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge Bridge => _campaign.Narrative;
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _oldBackground;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _oldEditorInput;
#endif
        private SaveSlotStore _slots;

        [UnitySetUp] public IEnumerator Setup()
        {
            _oldPath = NarrativeRuntimeOptions.ProfilePathOverride; _oldRoot = NarrativeRuntimeOptions.SaveRootOverride;
            _oldEnabled = NarrativeRuntimeOptions.Enabled; _oldStart = NarrativeRuntimeOptions.ShowStartMenu;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperHomeStreamlining", Guid.NewGuid().ToString("N"));
            _slots = new SaveSlotStore(_directory);
            var progress = new NarrativeProgressService(new NarrativeProgressStore(_slots.ActiveProgressPath));
            Assert.That(progress.MarkOpeningObjectiveSeen(), Is.True);
            Assert.That(progress.CollectArchive("profile_nate_ward"), Is.True);
            Assert.That(progress.CollectArchive(NarrativeCatalog.MissingRegister), Is.True);
            Assert.That(progress.BeginRun("old-test-run"), Is.True);
            Assert.That(progress.RecordFirstCombatClear("old-test-run"), Is.True);
            Assert.That(progress.EndRun(NarrativeRunEndReason.Interrupted, "old-test-run"), Is.True);
            NarrativeRuntimeOptions.SaveRootOverride = _directory; NarrativeRuntimeOptions.ProfilePathOverride = null;
            NarrativeRuntimeOptions.Enabled = true; NarrativeRuntimeOptions.ShowStartMenu = true;
            _oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _oldEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(ScenePath);
            yield return null; yield return null;
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            _campaign.StartMenu.EnterHome();
            yield return Ready();
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            var scene = SceneManager.GetActiveScene();
            if (scene.IsValid() && scene.path == ScenePath)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Home streamlining cleanup"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            NarrativeRuntimeOptions.Enabled = _oldEnabled; NarrativeRuntimeOptions.ShowStartMenu = _oldStart;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldPath; NarrativeRuntimeOptions.SaveRootOverride = _oldRoot;
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _oldBackground;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _oldEditorInput;
#endif
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
            Time.timeScale = 1;
        }

        [UnityTest] public IEnumerator ModificationRequiresDoctorConversationAndPropsHaveNoTriggersOrShortcut()
        {
            Assert.That(Bridge.Home.Stations.Select(s => s.Id), Does.Not.Contain("surgery_chair"));
            Assert.That(Bridge.Home.Stations.Select(s => s.Id), Does.Not.Contain("workbench"));
            foreach (var prop in new[] { "surgery_chair", "chair", "workbench" })
            {
                Bridge.Facilities.Open(prop); yield return null;
                Assert.That(Bridge.Facilities.MenuOpen, Is.False);
            }
            Bridge.Facilities.Open("parts_cabinet"); yield return Ready();
            Assert.That(Bridge.Facilities.View.Buttons, Is.Empty, "The cabinet only reports inventory.");
            Bridge.Facilities.Close();
            Bridge.Facilities.Open("clinic"); yield return Ready();
            Assert.That(Bridge.Facilities.ConversationOpen, Is.True);
            Assert.That(Bridge.Facilities.View.IsOpen, Is.False);
            Bridge.Facilities.ConversationView.ContinueButton.onClick.Invoke(); yield return Ready();
            Assert.That(Bridge.Facilities.ClinicView.IsOpen, Is.True);
            Assert.That(Bridge.Facilities.ClinicView.Buttons.Any(b => b.interactable && b.GetComponentInChildren<TMP_Text>().text.Contains("解锁模板")), Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ArchivesShareOneBrowserRetainUnreadSelectionAndCloseDirectlyFromTheStudy()
        {
            Bridge.Facilities.Open("study"); yield return Ready();
            Bridge.Movies.Skip();
            var deadline = Time.realtimeSinceStartup + 5;
            while (Bridge.Presenter.Archives?.IsOpen != true && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(Bridge.Presenter.Archives?.IsOpen, Is.True);
            Bridge.Presenter.FilterArchives("evidence"); yield return Ready();
            var view = Bridge.Presenter.Archives;
            Assert.That(view.CurrentFilter, Is.EqualTo("evidence"));
            Assert.That(view.RecordButton(NarrativeCatalog.ClocktowerSketch), Is.Not.Null, "The home sketch belongs with the evidence.");
            Assert.That(Bridge.Facilities.MenuOpen, Is.False);
            Assert.That(view.RecordButton(InvestigationCatalog.FatherDeathRecord), Is.Null);
            Bridge.Presenter.FilterArchives("unread"); yield return Ready();
            var row = view.RecordButton(NarrativeCatalog.MissingRegister);
            row.onClick.Invoke(); yield return Ready();
            Assert.That(Bridge.Progress.IsRead(NarrativeCatalog.MissingRegister), Is.True);
            Assert.That(view.RecordButton(NarrativeCatalog.MissingRegister), Is.SameAs(row), "Reading must not remove the current unread row mid-read.");
            Assert.That(view.ReadingBody.text, Is.EqualTo(Bridge.Catalog.GetArchive(NarrativeCatalog.MissingRegister).Text));
            Bridge.Presenter.FilterArchives("unread"); yield return Ready();
            Assert.That(view.RecordButton(NarrativeCatalog.MissingRegister), Is.Null);
            Assert.That(view.SelectedId, Is.Null, "Explicit refilter clears an excluded selection.");
            Bridge.Presenter.FilterArchives("fragment"); yield return Ready();
            Assert.That(view.SelectedId, Is.Null);
            Assert.That(view.ReadingBody.text, Does.Not.Contain("是他的笔迹"));
            Bridge.Presenter.CloseButton.onClick.Invoke(); yield return Ready();
            Assert.That(Bridge.Facilities.View.IsOpen, Is.False);
            Assert.That(Bridge.Facilities.MenuOpen, Is.False);
            Assert.That(Bridge.MenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Bridge.Facilities.Open("bookshelf"); yield return Ready();
            Assert.That(Bridge.Presenter.Archives, Is.SameAs(view));
            Bridge.Presenter.FilterArchives("profile"); yield return Ready();
            Bridge.Presenter.CloseButton.onClick.Invoke(); yield return Ready();
            Assert.That(Bridge.MenuOpen, Is.False);
            Bridge.OpenArchives(null, NarrativeCatalog.MissingRegister); yield return Ready();
            Assert.That(view.SelectedId, Is.EqualTo(NarrativeCatalog.MissingRegister));
            Assert.That(view.RecordButton(view.SelectedId), Is.Not.Null, "Opening a particular record must make its directory row visible despite the previous filter.");
            Bridge.Presenter.CloseButton.onClick.Invoke(); yield return Ready();
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator ReadingReusesRowsAndAllRecordsFitTheScrollableBodyAtTwoAspectRatios()
        {
            foreach (var entry in Bridge.Catalog.Archives)
                if (!Bridge.Progress.HasArchive(entry.Id)) Assert.That(Bridge.Progress.CollectArchive(entry.Id), Is.True);
            Bridge.OpenArchives("all"); yield return Ready();
            var view = Bridge.Presenter.Archives;
            var rows = Bridge.Catalog.Archives.ToDictionary(e => e.Id, e => view.RecordButton(e.Id));
            foreach (var entry in Bridge.Catalog.Archives)
            {
                view.RecordButton(entry.Id).onClick.Invoke(); yield return null;
                foreach (var row in rows) Assert.That(view.RecordButton(row.Key), Is.SameAs(row.Value));
            }
            var canvas = Bridge.Presenter.GetComponent<Canvas>();
            var cameraObject = new GameObject("Archive layout camera");
            var camera = cameraObject.AddComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            RenderTexture target = null;
            try
            {
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768) })
                {
                    target = new RenderTexture(size.x, size.y, 24); camera.targetTexture = target;
                    yield return null; yield return null; Canvas.ForceUpdateCanvases();
                    foreach (var entry in Bridge.Catalog.Archives)
                    {
                        view.Select(entry.Id, true); Canvas.ForceUpdateCanvases(); view.ReadingBody.ForceMeshUpdate();
                        Assert.That(view.ReadingBody.isTextOverflowing, Is.False, entry.Id + " / " + size);
                        Assert.That(view.ReadingBody.rectTransform.rect.height, Is.GreaterThanOrEqualTo(view.ReadingBody.preferredHeight - 2), entry.Id);
                    }
                    var close = RectTransformUtility.CalculateRelativeRectTransformBounds(view.Root, view.CloseButton.transform);
                    Assert.That(view.Root.rect.Contains(close.min) && view.Root.rect.Contains(close.max), Is.True);
                    view.Select(NarrativeCatalog.MedicalNotes, true); Canvas.ForceUpdateCanvases();
                    SaveImage(camera, target, "archives-" + size.x + ".png");
                    view.RecordButton(CampaignNarrativeBridge.RouteArchiveId).onClick.Invoke(); yield return Ready();
                    if (!Bridge.Progress.State.RouteResearchUnlocked)
                    {
                        SaveImage(camera, target, "route-locked-" + size.x + ".png");
                        view.Buttons.Single(b => b.name == "DetailAction" && b.interactable).onClick.Invoke(); yield return Ready();
                    }
                    foreach (var text in view.Root.GetComponentsInChildren<TMP_Text>())
                    {
                        text.ForceMeshUpdate();
                        Assert.That(text.isTextOverflowing, Is.False, text.name + " / route / " + size);
                    }
                    SaveImage(camera, target, "route-" + size.x + ".png");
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

        [UnityTest] public IEnumerator NewSaveReloadsCleanAndLoadingOriginalRestoresItsOwnLedger()
        {
            var originalBytes = File.ReadAllBytes(_slots.ProgressPath(SaveSlotStore.OriginalId));
            var old = _campaign;
            Bridge.Saves.Open(); yield return Ready();
            SaveButton("新建存档").onClick.Invoke(); yield return Ready();
            SaveButton("创建并开始").onClick.Invoke();
            yield return WaitForReload(old);
            Assert.That(_slots.ActiveId, Is.Not.EqualTo(SaveSlotStore.OriginalId));
            Assert.That(Bridge.Progress.HasArchive(NarrativeCatalog.MissingRegister), Is.False);
            Assert.That(Bridge.Progress.State.OraclePages, Is.Zero);
            Assert.That(Bridge.Progress.State.DeathCount, Is.Zero);
            Assert.That(Bridge.Progress.State.SettledRunIds, Is.Empty);
            Assert.That(_campaign.StartMenu.IsOpen, Is.True);
            Assert.That(File.ReadAllBytes(_slots.ProgressPath(SaveSlotStore.OriginalId)), Is.EqualTo(originalBytes));
            old = _campaign;
            yield return Ready(); _campaign.StartMenu.SavesButton.onClick.Invoke(); yield return Ready();
            Assert.That(Bridge.Saves.IsOpen, Is.True);
            SaveButton("载入存档").onClick.Invoke(); yield return Ready();
            SaveButton("确认载入").onClick.Invoke(); yield return WaitForReload(old);
            Assert.That(_slots.ActiveId, Is.EqualTo(SaveSlotStore.OriginalId));
            Assert.That(Bridge.Progress.HasArchive(NarrativeCatalog.MissingRegister), Is.True);
            Assert.That(Bridge.Progress.State.OraclePages, Is.EqualTo(1));
            Assert.That(Bridge.Progress.State.SettledRunIds, Does.Contain("old-test-run"));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator SaveManagerAtTheTitleFitsTwoAspectRatiosAndReturnsWithoutStartingTheGame()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath); yield return Ready();
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign.StartMenu.IsOpen, Is.True);
            _campaign.StartMenu.SavesButton.onClick.Invoke(); yield return Ready();
            Assert.That(Bridge.Saves.IsOpen, Is.True);
            var canvas = Bridge.Saves.GetComponent<Canvas>();
            var cameraObject = new GameObject("Save manager layout camera");
            var camera = cameraObject.AddComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor;
            canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
            RenderTexture target = null;
            try
            {
                foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768) })
                {
                    target = new RenderTexture(size.x, size.y, 24); camera.targetTexture = target;
                    yield return null; yield return null; Canvas.ForceUpdateCanvases();
                    foreach (var text in Bridge.Saves.View.Root.GetComponentsInChildren<TMP_Text>())
                    {
                        text.ForceMeshUpdate();
                        Assert.That(text.isTextOverflowing, Is.False, text.name + " / " + size);
                    }
                    SaveImage(camera, target, "saves-" + size.x + ".png");
                    camera.targetTexture = null; UnityEngine.Object.Destroy(target); target = null;
                }
            }
            finally
            {
                camera.targetTexture = null; if (target != null) UnityEngine.Object.Destroy(target);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
                UnityEngine.Object.Destroy(cameraObject);
            }
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Escape)); yield return null; yield return null;
            Assert.That(Bridge.Saves.IsOpen, Is.False);
            Assert.That(_campaign.StartMenu.IsOpen, Is.True);
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Bridge.Progress.State.ActiveRunId, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator SaveDeletionNeedsConfirmationAndCancelRetainsTheFile()
        {
            Assert.That(_slots.TryCreate("删除测试", out var slot, out _), Is.True);
            Bridge.Saves.Open(); yield return Ready();
            Assert.That(Time.timeScale, Is.Zero);
            SaveButton("删除存档").onClick.Invoke(); yield return Ready();
            Assert.That(File.Exists(slot.FilePath), Is.True);
            SaveButton("取消").onClick.Invoke(); yield return Ready();
            Assert.That(File.Exists(slot.FilePath), Is.True);
            SaveButton("删除存档").onClick.Invoke(); yield return Ready();
            SaveButton("确认删除").onClick.Invoke(); yield return Ready();
            Assert.That(File.Exists(slot.FilePath), Is.False);
            Assert.That(File.Exists(_slots.ActiveProgressPath), Is.True);
            Bridge.Saves.Close(); yield return Ready();
            Assert.That(Time.timeScale, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator HeldConfirmationCannotCreateASecondSaveOrSkipTheNewSaveConfirmation()
        {
            Bridge.Saves.Open(); yield return Ready();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(Key.Enter));
            yield return null; yield return null; yield return null;
            Assert.That(_slots.List().Count, Is.EqualTo(1));
            Assert.That(Bridge.Saves.View.Root.GetComponentsInChildren<TMP_Text>().Any(t => t.text == "从头开始"), Is.True);
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState()); yield return Ready();
            SaveButton("取消").onClick.Invoke(); yield return Ready();
            Bridge.Saves.Close(); yield return Ready();
            Assert.That(Bridge.MenuOpen, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        private UnityEngine.UI.Button SaveButton(string label) => Bridge.Saves.View.Buttons.Single(b => b.interactable && b.GetComponentInChildren<TMP_Text>().text == label);
        private UnityEngine.UI.Button FacilityButton(string label) => Bridge.Facilities.View.Buttons.Single(b => b.interactable && b.GetComponentInChildren<TMP_Text>().text == label);
        private IEnumerator Ready() { yield return null; yield return new WaitForSecondsRealtime(.23f); }
        private static void SaveImage(Camera camera, RenderTexture target, string name)
        {
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            try
            {
                camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
                var directory = Path.GetFullPath("docs/evidence/current/archive-documents-doctor-2026-10-25");
                Directory.CreateDirectory(directory); File.WriteAllBytes(Path.Combine(directory, name), image.EncodeToPNG());
            }
            finally { RenderTexture.active = previous; UnityEngine.Object.Destroy(image); }
        }
        private IEnumerator WaitForReload(DrownedPortCampaign old)
        {
            var deadline = Time.realtimeSinceStartup + 12;
            do { yield return null; _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>(); }
            while ((_campaign == null || _campaign == old || _campaign.Narrative?.Presenter == null) && Time.realtimeSinceStartup < deadline);
            Assert.That(_campaign != null && _campaign != old, Is.True);
            yield return Ready();
        }
    }
}
