using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class LocalizationLayoutPlayModeTests
    {
        private string _oldPath, _oldRoot, _directory;
        private bool _oldEnabled, _oldMenu, _hadLanguage;
        private int _oldLanguage;
        private DrownedPortCampaign _campaign;
        [Serializable] private sealed class LabelReport
        {
            public string name, source, rendered;
            public float font, width, height, preferred;
            public bool overflow, missing;
        }
        [Serializable] private sealed class ScreenReport { public string name; public int width, height; public List<LabelReport> labels; }
        [Serializable] private sealed class Report { public List<ScreenReport> screens; }
        private readonly List<ScreenReport> _screens = new();
        private readonly List<string> _issues = new();
        private const string Evidence = "docs/evidence/current/localization-2026-10-25";
        private const string LanguageKey = PresentationSettings.Prefix + "Language";
#if UNITY_EDITOR
        private UnityEditor.EditorWindow _gameView;
        private int _oldSize;
        private object _sizeGroup;
        private readonly List<int> _addedSizes = new();
#endif
        [UnitySetUp] public IEnumerator Setup()
        {
            _oldPath = NarrativeRuntimeOptions.ProfilePathOverride; _oldRoot = NarrativeRuntimeOptions.SaveRootOverride;
            _oldEnabled = NarrativeRuntimeOptions.Enabled; _oldMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _directory = Path.Combine(Application.temporaryCachePath, "WhisperLocalization", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "progress.json");
            NarrativeRuntimeOptions.SaveRootOverride = _directory;
            NarrativeRuntimeOptions.Enabled = NarrativeRuntimeOptions.ShowStartMenu = true;
            _hadLanguage = PlayerPrefs.HasKey(LanguageKey); _oldLanguage = PlayerPrefs.GetInt(LanguageKey);
            PresentationSettings.SetLanguage(GameLanguage.English);
            Directory.CreateDirectory(Evidence);
#if UNITY_EDITOR
            var type = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            _gameView = UnityEditor.EditorWindow.GetWindow(type);
            _oldSize = (int)type.GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_gameView);
#endif
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null; yield return null;
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign?.StartMenu, Is.Not.Null);
        }
        [UnityTearDown] public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            // The reload above still uses the disposable profile. Restore preferences only after cleanup.
            NarrativeRuntimeOptions.ProfilePathOverride = _oldPath; NarrativeRuntimeOptions.SaveRootOverride = _oldRoot;
            NarrativeRuntimeOptions.Enabled = _oldEnabled; NarrativeRuntimeOptions.ShowStartMenu = _oldMenu;
            PresentationSettings.SetLanguage((GameLanguage)_oldLanguage);
            if (!_hadLanguage) PlayerPrefs.DeleteKey(LanguageKey);
            PlayerPrefs.Save();
#if UNITY_EDITOR
            if (_gameView != null) _gameView.GetType().GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_gameView, _oldSize);
            if (_sizeGroup != null)
                foreach (var index in _addedSizes.OrderByDescending(value => value))
                    _sizeGroup.GetType().GetMethod("RemoveCustomSize").Invoke(_sizeGroup, new object[] { index });
            _addedSizes.Clear();
#endif
            Time.timeScale = 1;
        }
        [UnityTest] public IEnumerator EnglishScreensAtWideAndStandardAspectRemainReadable()
        {
            foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(1024, 768) })
            {
                SetSize(size.x, size.y); yield return null; yield return null;
                if (!_campaign.StartMenu.IsOpen)
                {
                    yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
                    yield return null; yield return null;
                    _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
                }
                var menu = _campaign.StartMenu;
                yield return Capture("title-" + size.x, menu.Root);
                menu.OpenSettings(); yield return null;
                yield return Capture("settings-" + size.x, menu.Root);
                Assert.That(menu.LanguageButton, Is.Not.Null);
                menu.LanguageButton.onClick.Invoke(); yield return null;
                Assert.That(GameLocalization.Language, Is.EqualTo(GameLanguage.SimplifiedChinese));
                menu.LanguageButton.onClick.Invoke(); yield return null;
                Assert.That(GameLocalization.Language, Is.EqualTo(GameLanguage.English));
                menu.ReturnToMain(); menu.EnterHome(); yield return null; yield return null;
                var bridge = _campaign.Narrative;
                var facilities = _campaign.GetComponentInChildren<HomeFacilityController>();
                bridge.Progress.CollectArchive(NarrativeCatalog.MedicalNotes);
                facilities.OpenNpc("doctor"); yield return null; yield return null;
                yield return Capture("doctor-" + size.x, facilities.ConversationView.transform);
                yield return new WaitForSecondsRealtime(.2f);
                facilities.ConversationView.ContinueButton.onClick.Invoke();
                yield return new WaitForSecondsRealtime(.2f);
                Assert.That(facilities.ClinicView?.IsOpen, Is.True);
                foreach (var slot in new[] { "Arm", "Leg", "Heart" })
                {
                    facilities.ClinicView.RecordButton(slot).onClick.Invoke();
                    yield return new WaitForSecondsRealtime(.2f);
                    Assert.That(facilities.ClinicView.SelectedId, Is.EqualTo(slot));
                    yield return Capture("modifications-" + slot.ToLowerInvariant() + "-" + size.x, facilities.ClinicView.Root);
                }
                facilities.Close(); yield return null;
                foreach (Whisper.Blessings.BlessingGod god in Enum.GetValues(typeof(Whisper.Blessings.BlessingGod)))
                    bridge.CompleteGodIntroduction(god);
                foreach (var station in new[] { "cabinet", "shrine", "lamp", "pier", "arrival" })
                {
                    facilities.Open(station); yield return null;
                    yield return Capture(station + "-" + size.x, facilities.View.Root);
                    facilities.Close(); yield return null;
                }
                bridge.Saves.Open(); yield return null;
                yield return Capture("saves-" + size.x, bridge.Saves.View.Root);
                bridge.Saves.Close(); yield return null;
                facilities.Close(); yield return null;
                bridge.Presenter.ArchiveButton.onClick.Invoke(); yield return null; yield return null;
                bridge.Presenter.Archives.RecordButton(NarrativeCatalog.MedicalNotes).onClick.Invoke();
                yield return null; yield return null;
                yield return Capture("archives-" + size.x, bridge.Presenter.Archives.Root);
                bridge.Presenter.CloseButton.onClick.Invoke(); yield return null;
                var hud = _campaign.GetComponentInChildren<CampaignHudController>();
                hud.OpenSettings(); yield return null;
                var pauseLanguage = hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>().Single(b => b.name == "language");
                pauseLanguage.onClick.Invoke(); yield return null;
                Assert.That(GameLocalization.Language, Is.EqualTo(GameLanguage.SimplifiedChinese));
                pauseLanguage.onClick.Invoke(); yield return null;
                Assert.That(GameLocalization.Language, Is.EqualTo(GameLanguage.English));
                yield return Capture("pause-settings-" + size.x, hud.Root);
                hud.Root.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "modalCancel").onClick.Invoke();
                yield return null;
                _campaign.StartSeededRun(20261025); yield return null; yield return null;
                yield return Capture("combat-hud-" + size.x, hud.Root);
                BlessingFlowTestSupport.OpenReward(_campaign); yield return null; yield return null;
                Assert.That(hud.BlessingView.IsVisible, Is.True);
                yield return new WaitForSecondsRealtime(.4f);
                foreach (var group in hud.BlessingView.Root.GetComponentsInParent<CanvasGroup>())
                    Assert.That(group.alpha, Is.GreaterThan(.95f), "Capture the visible encounter after its entrance transition.");
                yield return Capture("deity-dialogue-" + size.x, hud.BlessingView.Root);
                yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
                yield return Capture("blessings-" + size.x, hud.BlessingView.Root);
            }
            File.WriteAllText(Path.Combine(Evidence, "layout-audit.json"), JsonUtility.ToJson(new Report { screens = _screens }, true));
            Assert.That(_issues, Is.Empty, string.Join("\n", _issues));
        }
        private IEnumerator Capture(string name, Transform root)
        {
            yield return null; Canvas.ForceUpdateCanvases(); yield return null;
            var labels = new List<LabelReport>();
            foreach (var label in root.GetComponentsInChildren<TMP_Text>())
            {
                if (string.IsNullOrEmpty(label.text) || label.color.a < .01f) continue;
                label.ForceMeshUpdate();
                var rendered = label.GetParsedText();
                var rect = label.rectTransform.rect;
                var overflow = label.isTextOverflowing;
                var missing = GameLocalization.ContainsChinese(rendered);
                // Scroll contents deliberately extend beyond their viewport; individual labels must still contain their text.
                if (overflow || missing) _issues.Add(name + "/" + label.name + (missing ? " untranslated: " : " overflow: ") + rendered);
                labels.Add(new LabelReport { name = label.name, source = label.text, rendered = rendered, font = label.fontSize,
                    width = rect.width, height = rect.height, preferred = label.preferredHeight, overflow = overflow, missing = missing });
            }
            _screens.Add(new ScreenReport { name = name, width = Screen.width, height = Screen.height, labels = labels });
            Assert.That(labels.Count, Is.GreaterThan(0), name + " must actually render text.");
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(Evidence, name + ".png")));
            yield return null; yield return null;
        }
        private void SetSize(int width, int height)
        {
#if UNITY_EDITOR
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType);
            var sizes = singleton.GetProperty("instance").GetValue(null);
            var groupType = assembly.GetType("UnityEditor.GameViewSizeGroupType");
            var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupType, "Standalone") });
            _sizeGroup = group;
            var sizeType = assembly.GetType("UnityEditor.GameViewSize");
            var kind = assembly.GetType("UnityEditor.GameViewSizeType");
            var count = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null);
            var index = -1;
            for (var candidate = 0; candidate < count; candidate++)
            {
                var existing = group.GetType().GetMethod("GetGameViewSize").Invoke(group, new object[] { candidate });
                if ((int)sizeType.GetProperty("width").GetValue(existing) == width &&
                    (int)sizeType.GetProperty("height").GetValue(existing) == height &&
                    sizeType.GetProperty("sizeType").GetValue(existing).ToString() == "FixedResolution")
                { index = candidate; break; }
            }
            if (index < 0)
            {
                var ctor = sizeType.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, new[] { kind, typeof(int), typeof(int), typeof(string) }, null);
                var item = ctor.Invoke(new[] { Enum.Parse(kind, "FixedResolution"), (object)width, height, "Localization " + width + "x" + height });
                group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { item });
                index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
                _addedSizes.Add(index);
            }
            _gameView.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(_gameView, index);
            _gameView.Repaint();
#endif
        }
    }
}
