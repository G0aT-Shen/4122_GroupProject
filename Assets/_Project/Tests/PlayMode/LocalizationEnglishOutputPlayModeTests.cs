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
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Final listener-output checks through the real boss, divine, and home conversation screens.</summary>
    public sealed class LocalizationEnglishOutputPlayModeTests
    {
        [Serializable]
        private sealed class Manifest
        {
            public string language, production_state;
            public int planned_mappings;
            public DialogueVoiceCatalog.Entry[] entries;
        }

        [Serializable]
        private sealed class OutputWindow
        {
            public string speaker, sourceText, englishText, resource, route;
            public bool muted, captionVisibleBefore, captionVisibleAfter;
            public float voiceSetting, sourceGain, listenerGain, clipSeconds, storyRemainingBefore, storyRemainingAfter;
            public int firstSample, lastSample, outputWindows;
            public double listenerRmsMax, sourceRmsMax;
        }

        [Serializable]
        private sealed class OutputReport
        {
            public string method = "English exact-source pilots through production boss/dialogue/NPC screens. Final AudioListener channel-0 RMS and voice-source RMS; all other sources temporarily muted. Test master and dialogue gain 0.8; each speaker repeated at dialogue gain zero. Raw preferences, source mutes, listener state, and disposable profile restored. This is signal verification, not subjective listening.";
            public string test, manifestState;
            public int publishedMappings, plannedMappings;
            public bool allWindowsPassed;
            public OutputWindow[] windows;
        }

        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private Manifest _manifest;
        private Scene _scene;
        private string _oldProfile, _oldSaveRoot, _directory;
        private bool _oldEnabled, _oldStartMenu, _oldListenerPause;
        private bool _hadMaster, _hadVoice, _hadLanguage;
        private float _oldMasterRaw, _oldVoiceRaw, _oldTimeScale, _oldListenerVolume;
        private int _oldLanguageRaw;
        private readonly Dictionary<AudioSource, bool> _otherMutes = new();
        private readonly List<OutputWindow> _windows = new();
        private bool _allWindowsPassed;
        private bool _voiceMuteCaptured, _oldVoiceMute;
        private HarborSoundscape Sound => _campaign.Soundscape;
        private AudioSource Voice => Sound.VoiceSource;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _windows.Clear();
            _otherMutes.Clear();
            _allWindowsPassed = false;
            _voiceMuteCaptured = false;
            _oldEnabled = NarrativeRuntimeOptions.Enabled;
            _oldStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _oldProfile = NarrativeRuntimeOptions.ProfilePathOverride;
            _oldSaveRoot = NarrativeRuntimeOptions.SaveRootOverride;
            _oldTimeScale = Time.timeScale;
            _oldListenerPause = AudioListener.pause;
            _oldListenerVolume = AudioListener.volume;
            _hadMaster = PlayerPrefs.HasKey(PresentationSettings.Prefix + "Master");
            _hadVoice = PlayerPrefs.HasKey(PresentationSettings.Prefix + "Voice");
            _hadLanguage = PlayerPrefs.HasKey(PresentationSettings.Prefix + "Language");
            _oldMasterRaw = PlayerPrefs.GetFloat(PresentationSettings.Prefix + "Master", 1f);
            _oldVoiceRaw = PlayerPrefs.GetFloat(PresentationSettings.Prefix + "Voice", .8f);
            _oldLanguageRaw = PlayerPrefs.GetInt(PresentationSettings.Prefix + "Language", 0);
            _directory = Path.Combine(Path.GetTempPath(), "WhisperEnglishOutputTests", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "progress.json");
            NarrativeRuntimeOptions.SaveRootOverride = Path.Combine(_directory, "slots");
            Time.timeScale = 1;
            AudioListener.pause = false;
            PresentationSettings.SetLanguage(GameLanguage.English);
            PresentationSettings.SetMasterVolume(.8f);
            PresentationSettings.SetVoiceVolume(.8f);
            var document = Resources.Load<TextAsset>(DialogueVoiceCatalog.EnglishResourcePath);
            Assert.That(document, Is.Not.Null);
            _manifest = JsonUtility.FromJson<Manifest>(document.text);
            Assert.That(_manifest.entries, Is.Not.Null);
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            _scene = SceneManager.GetActiveScene();
            yield return null;
            yield return null;
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            Assert.That(_bridge, Is.Not.Null);
            _oldVoiceMute = Voice.mute;
            _voiceMuteCaptured = true;
            Voice.mute = false;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (_campaign != null)
            {
                Sound.EndNpcDialogue();
                Sound.EndDivineEncounter();
                Sound.EndStoryDialogue();
                if (_voiceMuteCaptured) Voice.mute = _oldVoiceMute;
            }
            RestoreOtherSources();
            WriteReport();
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("English output cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            NarrativeRuntimeOptions.Enabled = _oldEnabled;
            NarrativeRuntimeOptions.ShowStartMenu = _oldStartMenu;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldProfile;
            NarrativeRuntimeOptions.SaveRootOverride = _oldSaveRoot;
            RestoreFloatPreference("Master", _hadMaster, _oldMasterRaw);
            RestoreFloatPreference("Voice", _hadVoice, _oldVoiceRaw);
            PresentationSettings.SetLanguage((GameLanguage)Mathf.Clamp(_oldLanguageRaw, 0, 1));
            if (_hadLanguage) PlayerPrefs.SetInt(PresentationSettings.Prefix + "Language", _oldLanguageRaw);
            else PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "Language");
            PresentationSettings.Apply();
            AudioListener.volume = _oldListenerVolume;
            AudioListener.pause = _oldListenerPause;
            PlayerPrefs.Save();
            Time.timeScale = _oldTimeScale;
            var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "WhisperEnglishOutputTests")) + Path.DirectorySeparatorChar;
            if (!string.IsNullOrEmpty(_directory) && Path.GetFullPath(_directory).StartsWith(root, StringComparison.OrdinalIgnoreCase) &&
                Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        private static void RestoreFloatPreference(string name, bool existed, float value)
        {
            if (existed) PlayerPrefs.SetFloat(PresentationSettings.Prefix + name, value);
            else PlayerPrefs.DeleteKey(PresentationSettings.Prefix + name);
        }

        private void IsolateFinalOutput()
        {
            foreach (var source in Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (source == Voice) continue;
                if (!_otherMutes.ContainsKey(source)) _otherMutes.Add(source, source.mute);
                source.mute = true;
            }
        }

        private void RestoreOtherSources()
        {
            foreach (var pair in _otherMutes) if (pair.Key != null) pair.Key.mute = pair.Value;
            _otherMutes.Clear();
        }

        private DialogueVoiceCatalog.Entry Entry(string speaker, string source)
        {
            var entry = _manifest.entries.SingleOrDefault(item => item.speaker == speaker && item.source_text == source);
            Assert.That(entry, Is.Not.Null, "Published English pilot missing: " + speaker + " / " + source);
            Assert.That(entry.mode, Is.EqualTo("speech"));
            Assert.That(entry.resource, Does.StartWith("Audio/Dialogue/en/"));
            return entry;
        }

        private static TMP_Text Caption(Component view, string source)
        {
            var caption = view.GetComponentsInChildren<TMP_Text>(true)
                .FirstOrDefault(label => label.text == source && label.gameObject.activeInHierarchy);
            Assert.That(caption, Is.Not.Null, "The production conversation must display the exact current source text.");
            return caption;
        }

        private static bool CaptionMatches(TMP_Text caption, string english)
        {
            if (caption == null || !caption.gameObject.activeInHierarchy) return false;
            caption.ForceMeshUpdate();
            return caption.GetParsedText() == english && !GameLocalization.ContainsChinese(caption.GetParsedText());
        }

        private IEnumerator Measure(DialogueVoiceCatalog.Entry entry, string route, Action replay, Func<TMP_Text> caption,
            bool muted, bool storyClock)
        {
            IsolateFinalOutput();
            var source = Voice;
            var originalSourceCount = Sound.GetComponentsInChildren<AudioSource>().Length;
            PresentationSettings.SetVoiceVolume(muted ? 0f : .8f);
            replay();
            var expected = Resources.Load<AudioClip>(entry.resource);
            Assert.That(expected, Is.Not.Null, entry.resource);
            Assert.That(Voice.clip, Is.SameAs(expected));
            Assert.That(Voice.clip, Is.SameAs(DialogueVoiceCatalog.Load(GameLanguage.English).Resolve(entry.speaker, entry.source_text)));
            Assert.That(Voice.clip, Is.Not.SameAs(DialogueVoiceCatalog.Load(GameLanguage.SimplifiedChinese).Resolve(entry.speaker, entry.source_text)));
            Assert.That(Voice.pitch, Is.EqualTo(1f));
            Assert.That(Voice.panStereo, Is.Zero);
            Assert.That(GameLocalization.Translate(entry.source_text), Is.EqualTo(entry.text), "Published speech must match the displayed English script.");
            var window = new OutputWindow
            {
                speaker = entry.speaker, sourceText = entry.source_text, englishText = entry.text, resource = entry.resource,
                route = route, muted = muted, voiceSetting = PresentationSettings.VoiceVolume,
                sourceGain = Voice.volume, listenerGain = AudioListener.volume, clipSeconds = expected.length,
                firstSample = Voice.timeSamples, storyRemainingBefore = Sound.StoryDialogueRemainingSeconds,
                captionVisibleBefore = CaptionMatches(caption(), entry.text)
            };
            _windows.Add(window);
            Assert.That(window.captionVisibleBefore, Is.True);
            // Let a previous audible buffer drain before the mute control, then sample many DSP windows.
            yield return new WaitForSecondsRealtime(.25f);
            var listener = new float[1024];
            var local = new float[1024];
            var until = Time.realtimeSinceStartup + Mathf.Min(.8f, Mathf.Max(.4f, expected.length - .55f));
            while (Time.realtimeSinceStartup < until)
            {
                AudioListener.GetOutputData(listener, 0);
                Voice.GetOutputData(local, 0);
                double listenerEnergy = 0, sourceEnergy = 0;
                for (var i = 0; i < listener.Length; i++)
                {
                    listenerEnergy += listener[i] * listener[i];
                    sourceEnergy += local[i] * local[i];
                }
                window.listenerRmsMax = Math.Max(window.listenerRmsMax, Math.Sqrt(listenerEnergy / listener.Length));
                window.sourceRmsMax = Math.Max(window.sourceRmsMax, Math.Sqrt(sourceEnergy / local.Length));
                window.lastSample = Voice.timeSamples;
                window.outputWindows++;
                yield return null;
            }
            window.storyRemainingAfter = Sound.StoryDialogueRemainingSeconds;
            window.captionVisibleAfter = CaptionMatches(caption(), entry.text);
            Assert.That(window.outputWindows, Is.GreaterThan(1));
            Assert.That(window.lastSample, Is.GreaterThan(window.firstSample + expected.frequency / 4),
                "The recording must advance in real time even while dialogue gain is zero.");
            Assert.That(window.captionVisibleAfter, Is.True, "Muting cannot dismiss or replace the English caption.");
            if (storyClock)
                Assert.That(window.storyRemainingAfter, Is.LessThan(window.storyRemainingBefore - .25f));
            if (muted)
            {
                Assert.That(Voice.volume, Is.Zero);
                Assert.That(window.listenerRmsMax, Is.LessThan(.00001), "Dialogue mute must suppress the actual final output.");
            }
            else
            {
                Assert.That(window.sourceRmsMax, Is.GreaterThan(.00001), "The loaded clip must produce a real source signal.");
                Assert.That(window.listenerRmsMax, Is.GreaterThan(.00001),
                    "A loaded clip and isPlaying=true do not prove that English speech reaches the AudioListener.");
            }
            Assert.That(Voice, Is.SameAs(source));
            Assert.That(Sound.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(originalSourceCount));
        }

        [UnityTest]
        public IEnumerator BossAndProtagonistEnglishPilotsReachFinalOutputAndMutePreservesTheirVisibleLines()
        {
            try
            {
                _campaign.StartSeededRun(5);
                typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(_campaign, new object[] { RoomGraph.BossId });
                _campaign.PlayerHealth.GrantInvulnerability(999);
                yield return null;
                yield return null;
                foreach (var lineId in new[] { "boss_arrival_01", "boss_arrival_02" })
                {
                    Assert.That(_bridge.CurrentLineId, Is.EqualTo(lineId));
                    var line = _bridge.Catalog.GetLine(lineId);
                    var entry = Entry(line.Speaker, line.Text);
                    Action replay = () => Sound.PlayStoryDialogue(line.Speaker, line.Text);
                    Func<TMP_Text> caption = () => Caption(_bridge.Presenter.BossDialogueView, line.Text);
                    yield return Measure(entry, "Production boss arrival dialogue", replay, caption, false, true);
                    yield return Measure(entry, "Production boss arrival dialogue", replay, caption, true, true);
                    Assert.That(_bridge.CurrentLineId, Is.EqualTo(lineId));
                    if (lineId == "boss_arrival_01")
                    {
                        Assert.That(_bridge.Presenter.BossContinueButton.interactable, Is.True);
                        _bridge.Presenter.BossContinueButton.onClick.Invoke();
                        yield return null;
                        yield return null;
                    }
                }
            }
            finally
            {
                if (_campaign != null) Sound.EndStoryDialogue();
                RestoreOtherSources();
                PresentationSettings.SetVoiceVolume(.8f);
            }
            LogAssert.NoUnexpectedReceived();
            _allWindowsPassed = true;
        }

        [UnityTest]
        public IEnumerator SunAndNightEnglishFirstMeetingsReachFinalOutputWithSilentMuteControls()
        {
            try
            {
                _campaign.StartSeededRun(4122);
                _campaign.PlayerHealth.GrantInvulnerability(999);
                var hud = _campaign.GetComponentInChildren<CampaignHudController>();
                Assert.That(hud, Is.Not.Null);
                _campaign.Blessings.CancelPending();
                yield return null;
                foreach (var god in new[] { BlessingGod.KindledSun, BlessingGod.MutedNight })
                {
                    var reward = "english-output-" + god;
                    _campaign.Blessings.OpenOffer(reward, 20261025 + (int)god, god);
                    yield return null;
                    yield return null;
                    Assert.That(hud.BlessingDialogue, Is.True);
                    var line = hud.CurrentGodDialogueLine;
                    Assert.That(line.IsPlayer, Is.False);
                    var entry = Entry(NarrativeCatalog.GodName(god), line.Text);
                    Action replay = () => Sound.BeginDivineEncounter(god, reward, "Audio/Harbor/whisper_maw", line.Text);
                    Func<TMP_Text> caption = () => Caption(hud.BlessingView, line.Text);
                    yield return Measure(entry, "Production first divine encounter", replay, caption, false, false);
                    yield return Measure(entry, "Production first divine encounter", replay, caption, true, false);
                    Assert.That(Sound.Subtitle, Does.EndWith(line.Text));
                    _campaign.Blessings.CancelPending();
                    yield return null;
                    yield return null;
                }
            }
            finally
            {
                if (_campaign != null) { _campaign.Blessings.CancelPending(); Sound.EndDivineEncounter(); }
                RestoreOtherSources();
                PresentationSettings.SetVoiceVolume(.8f);
            }
            LogAssert.NoUnexpectedReceived();
            _allWindowsPassed = true;
        }

        [UnityTest]
        public IEnumerator DoctorAndFerrymanEnglishMeetingsReachFinalOutputWhileMuteRetainsPortraitCaptions()
        {
            try
            {
                Assert.That(_campaign.InHome, Is.True);
                Assert.That(_bridge.Progress.CollectArchive(InvestigationCatalog.FinalSeal), Is.True);
                foreach (var npc in new[] { "doctor", "ferryman" })
                {
                    _bridge.Facilities.OpenNpc(npc);
                    yield return null;
                    yield return null;
                    var view = _bridge.Facilities.ConversationView;
                    Assert.That(view.IsOpen, Is.True);
                    var speaker = npc == "doctor" ? "骸" : "鸦";
                    var entry = Entry(speaker, view.DialogueText.text);
                    Action replay = () => Sound.BeginNpcDialogue(speaker, entry.source_text);
                    Func<TMP_Text> caption = () => view.DialogueText;
                    yield return Measure(entry, "Production home NPC meeting after sealing the window", replay, caption, false, false);
                    yield return Measure(entry, "Production home NPC meeting after sealing the window", replay, caption, true, false);
                    Assert.That(view.IsOpen, Is.True);
                    _bridge.Facilities.Close();
                    yield return null;
                }
            }
            finally
            {
                if (_bridge != null) _bridge.Facilities.Close();
                RestoreOtherSources();
                PresentationSettings.SetVoiceVolume(.8f);
            }
            LogAssert.NoUnexpectedReceived();
            _allWindowsPassed = true;
        }

        [UnityTest]
        public IEnumerator PublishedManifestUsesExactSourcesAndCompletePublicationCoversEveryChineseMapping()
        {
            var original = JsonUtility.FromJson<Manifest>(Resources.Load<TextAsset>(DialogueVoiceCatalog.ResourcePath).text);
            var originalKeys = original.entries.ToDictionary(entry => entry.speaker + "\n" + entry.text, StringComparer.Ordinal);
            var published = new HashSet<string>(StringComparer.Ordinal);
            var englishCatalogue = DialogueVoiceCatalog.Load(GameLanguage.English);
            Assert.That(_manifest.language, Is.EqualTo("en"));
            Assert.That(_manifest.planned_mappings, Is.EqualTo(original.entries.Length));
            foreach (var entry in _manifest.entries)
            {
                Assert.That(entry.source_text, Is.Not.Null.And.Not.Empty, entry.id);
                var key = entry.speaker + "\n" + entry.source_text;
                Assert.That(published.Add(key), Is.True, "Duplicate English speaker/source identity: " + entry.id);
                Assert.That(originalKeys.TryGetValue(key, out var chinese), Is.True, "English mapping has no current Chinese source: " + entry.id);
                Assert.That(entry.id, Is.EqualTo(chinese.id));
                Assert.That(entry.mode, Is.EqualTo(chinese.mode));
                Assert.That(entry.text, Is.EqualTo(GameLocalization.Translate(entry.source_text)), entry.id);
                if (entry.mode == "speech") Assert.That(entry.resource, Does.StartWith("Audio/Dialogue/en/"), entry.id);
                else Assert.That(entry.resource, Is.EqualTo(chinese.resource), "Wordless performances retain their approved original take.");
                var clip = Resources.Load<AudioClip>(entry.resource);
                Assert.That(clip, Is.Not.Null, entry.resource);
                Assert.That(clip.samples, Is.GreaterThan(0), entry.resource);
                Assert.That(clip.length, Is.GreaterThan(.1f), entry.resource);
                Assert.That(englishCatalogue.Resolve(entry.speaker, entry.source_text), Is.SameAs(clip));
            }
            Assert.That(published.Count, Is.LessThanOrEqualTo(originalKeys.Count));
            if (_manifest.production_state != "in_progress")
            {
                Assert.That(_manifest.production_state, Is.EqualTo("complete"), "Final voice publication must declare its state explicitly.");
                CollectionAssert.AreEquivalent(originalKeys.Keys, published,
                    "A completed English publication must cover every current Chinese speaker/source mapping.");
                Assert.That(_manifest.entries.Count(entry => entry.mode == "speech"), Is.EqualTo(original.entries.Count(entry => entry.mode == "speech")));
            }
            yield return null;
            LogAssert.NoUnexpectedReceived();
            _allWindowsPassed = true;
        }

        private void WriteReport()
        {
            if (_manifest == null) return;
            var directory = Path.GetFullPath("docs/evidence/current/english-localization-2026-10-25");
            Directory.CreateDirectory(directory);
            var test = TestContext.CurrentContext.Test.Name;
            var filename = "english-output-" + test + ".json";
            File.WriteAllText(Path.Combine(directory, filename), JsonUtility.ToJson(new OutputReport
            {
                test = test, manifestState = _manifest.production_state, publishedMappings = _manifest.entries.Length,
                plannedMappings = _manifest.planned_mappings, allWindowsPassed = _allWindowsPassed, windows = _windows.ToArray()
            }, true));
        }
    }
}
