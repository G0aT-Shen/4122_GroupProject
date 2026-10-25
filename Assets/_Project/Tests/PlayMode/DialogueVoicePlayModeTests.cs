using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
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
    public sealed class DialogueVoicePlayModeTests
    {
        [Serializable]
        private sealed class Manifest { public DialogueVoiceCatalog.Entry[] entries; }
        [Serializable]
        private sealed class DeityOutputWindow
        {
            public string speaker, text, clip;
            public float voiceSetting, sourceGain, listenerGain;
            public double listenerRmsMax, sourceRmsMax;
            public int firstSample, lastSample;
            public bool muted, subtitleVisible;
        }
        [Serializable]
        private sealed class DeityOutputReport
        {
            public string method = "Production HarborSoundscape divine dialogue API; isolated test profile; other sources temporarily muted and restored in finally. No subjective listening.";
            public DeityOutputWindow[] windows;
        }
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private Scene _scene;
        private bool _oldEnabled, _oldStartMenu, _hadVoicePreference;
        private string _oldProfile, _directory;
        private float _oldVoice, _oldTimeScale;
        private HarborSoundscape Soundscape => _campaign.Soundscape;
        private AudioSource Voice => Soundscape.VoiceSource;
        private static string HomeText => NarrativeCatalog.LoadDefault().GetLine("home_clocktower_sketch").Text;
        private const string HomeLineId = "home_clocktower_sketch";
        private static string RefusalText => NarrativeCatalog.LoadDefault().GetLine("boss_trueform_04").Text;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _oldEnabled = NarrativeRuntimeOptions.Enabled;
            _oldStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _oldProfile = NarrativeRuntimeOptions.ProfilePathOverride;
            _oldTimeScale = Time.timeScale;
            _hadVoicePreference = PlayerPrefs.HasKey(PresentationSettings.Prefix + "Voice");
            _oldVoice = PresentationSettings.VoiceVolume;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperDialogueVoiceTests", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "progress.json");
            PresentationSettings.SetVoiceVolume(.8f);
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            _scene = SceneManager.GetActiveScene();
            yield return null;
            yield return null;
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _bridge = _campaign.Narrative;
            Assert.That(_bridge, Is.Not.Null);
            // The current home flow does not auto-queue the legacy home_arrival line.
            // Examining the sketch is the real public evidence/narration trigger.
            Assert.That(_bridge.ExamineEvidence(HomeLineId), Is.True);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Dialogue voice cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            NarrativeRuntimeOptions.Enabled = _oldEnabled;
            NarrativeRuntimeOptions.ShowStartMenu = _oldStartMenu;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldProfile;
            if (_hadVoicePreference) PlayerPrefs.SetFloat(PresentationSettings.Prefix + "Voice", _oldVoice);
            else PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "Voice");
            PresentationSettings.Apply();
            PlayerPrefs.Save();
            Time.timeScale = _oldTimeScale;
            var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "WhisperDialogueVoiceTests")) + Path.DirectorySeparatorChar;
            if (!string.IsNullOrEmpty(_directory) && Path.GetFullPath(_directory).StartsWith(root, StringComparison.OrdinalIgnoreCase) &&
                Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [UnityTest]
        public IEnumerator HomeNarrativeUsesItsRecordingAndPausesItsCaptionWithTheMenu()
        {
            var deadline = Time.realtimeSinceStartup + 4;
            while (_bridge.CurrentLineId != HomeLineId && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));
            var expected = DialogueVoiceCatalog.LoadDefault().Resolve(DialogueVoiceCatalog.PlayerSpeaker, HomeText);
            Assert.That(expected, Is.Not.Null);
            Assert.That(Voice.clip, Is.SameAs(expected));
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.True);
            _campaign.SetPresentationMenu(true);
            yield return null;
            var pausedSample = Voice.timeSamples;
            Assert.That(Voice.isPlaying, Is.False);
            yield return new WaitForSecondsRealtime(Mathf.Max(4.5f, expected.length + .5f));
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId), "The subtitle clock must stop with the paused voice.");
            Assert.That(Voice.timeSamples, Is.EqualTo(pausedSample));
            PresentationSettings.SetVoiceVolume(0);
            Assert.That(Voice.volume, Is.Zero);
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.True, "Voice mute preserves the line's subtitle.");
            _campaign.SetPresentationMenu(false);
            yield return null;
            Assert.That(Voice.clip, Is.SameAs(expected));
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));
            yield return new WaitForSecondsRealtime(Mathf.Max(4, expected.length + .35f) + .25f);
            Assert.That(_bridge.CurrentLineId, Is.Not.EqualTo(HomeLineId));
            Assert.That(Voice.isPlaying, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ReplacingOrEndingAStoryLineUsesTheSameSourceAndNeverReplaysUnmatchedText()
        {
            _bridge.enabled = false;
            var sources = Soundscape.GetComponentsInChildren<AudioSource>();
            Assert.That(Soundscape.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, HomeText), Is.GreaterThan(0));
            var first = Voice.clip;
            Assert.That(Soundscape.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, RefusalText), Is.GreaterThan(0));
            Assert.That(Voice.clip, Is.Not.SameAs(first));
            CollectionAssert.AreEquivalent(sources, Soundscape.GetComponentsInChildren<AudioSource>());
            Assert.That(Soundscape.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, "This script has no recording."), Is.Zero);
            Assert.That(Voice.isPlaying, Is.False, "A missing recording must stop the previous line.");
            Soundscape.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, HomeText);
            Soundscape.EndStoryDialogue();
            Assert.That(Voice.isPlaying, Is.False);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator HidingAHomeCaptionBehindAFacilityPanelResumesTheSameSentenceWithoutExtendingIt()
        {
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));
            yield return new WaitForSecondsRealtime(.2f);
            var clip = Voice.clip;
            _bridge.Facilities.Open("cabinet");
            yield return null;
            var captionRemaining = _bridge.CurrentLineRemainingSeconds;
            var audioRemaining = Soundscape.StoryDialogueRemainingSeconds;
            var sample = Voice.timeSamples;
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.False);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(_bridge.CurrentLineRemainingSeconds, Is.EqualTo(captionRemaining).Within(.03f));
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.EqualTo(audioRemaining).Within(.03f));
            _bridge.Facilities.Close();
            yield return null;
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.True);
            Assert.That(Voice.clip, Is.SameAs(clip));
            Assert.That(Voice.timeSamples, Is.GreaterThanOrEqualTo(sample));
            Assert.That(_bridge.CurrentLineRemainingSeconds, Is.LessThanOrEqualTo(captionRemaining + .03f),
                "Repainting a hidden subtitle must not restart its timer.");
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.LessThanOrEqualTo(audioRemaining + .03f));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.LessThan(audioRemaining));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DivineSpeechTemporarilyPreemptsAStoryAndRestoresItsPositionUnlessTheStoryWasCleared()
        {
            _campaign.StartSeededRun(4122);
            _bridge.enabled = false;
            Soundscape.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, HomeText);
            yield return new WaitForSecondsRealtime(.2f);
            var storyClip = Voice.clip;
            Soundscape.SetStoryDialoguePaused(true);
            var remaining = Soundscape.StoryDialogueRemainingSeconds;
            var sample = Voice.timeSamples;
            var manifest = JsonUtility.FromJson<Manifest>(Resources.Load<TextAsset>(DialogueVoiceCatalog.ResourcePath).text);
            var night = manifest.entries.Last(entry => entry.speaker == "缄夜" && entry.resource.StartsWith("Audio/Dialogue/", StringComparison.Ordinal));
            Soundscape.BeginDivineEncounter(BlessingGod.MutedNight, "preempt-test", "", night.text);
            Assert.That(Voice.clip, Is.Not.SameAs(storyClip));
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.EqualTo(remaining).Within(.03f));
            Soundscape.EndDivineEncounter();
            Assert.That(Voice.clip, Is.SameAs(storyClip));
            Assert.That(Voice.timeSamples, Is.GreaterThanOrEqualTo(sample));
            Assert.That(Voice.isPlaying, Is.False, "The original story stays paused until its UI is visible again.");
            Soundscape.SetStoryDialoguePaused(false);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.LessThan(remaining));
            Soundscape.BeginDivineEncounter(BlessingGod.MutedNight, "clear-preempt-test", "", night.text);
            Soundscape.EndStoryDialogue();
            Soundscape.EndDivineEncounter();
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.Zero);
            Assert.That(Voice.isPlaying, Is.False, "Clearing a suspended sentence prevents stale playback after a divine exchange.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DivineExchangeSwitchesBetweenThePlayerAndNightAndRetainsOtherGodsFallback()
        {
            _campaign.StartSeededRun(4122);
            _bridge.enabled = false;
            var manifest = JsonUtility.FromJson<Manifest>(Resources.Load<TextAsset>(DialogueVoiceCatalog.ResourcePath).text);
            var night = manifest.entries.Last(entry => entry.speaker == "缄夜" && entry.resource.StartsWith("Audio/Dialogue/", StringComparison.Ordinal));
            var catalog = DialogueVoiceCatalog.LoadDefault();
            Soundscape.BeginDivineEncounter(BlessingGod.MutedNight, "voice-test", "", HomeText, true);
            Assert.That(Voice.clip, Is.SameAs(catalog.Resolve(DialogueVoiceCatalog.PlayerSpeaker, HomeText)));
            Assert.That(Soundscape.Subtitle, Does.StartWith(DialogueVoiceCatalog.PlayerSpeaker + "："));
            Soundscape.BeginDivineEncounter(BlessingGod.MutedNight, "voice-test", "", night.text);
            Assert.That(Voice.clip, Is.SameAs(catalog.Resolve("缄夜", night.text)));
            Soundscape.EndStoryDialogue();
            Assert.That(Soundscape.DivineEncounterSpeaking, Is.True, "Closing a story caption must not stop the active divine exchange.");
            Soundscape.BeginDivineEncounter(BlessingGod.DevouringMaw, "voice-test", "Audio/Harbor/whisper_maw", "字幕表达低吟的含义。");
            Assert.That(Voice.clip, Is.SameAs(Resources.Load<AudioClip>("Audio/Harbor/whisper_maw")));
            Soundscape.EndDivineEncounter();
            Assert.That(Voice.isPlaying, Is.False);
            Assert.That(Soundscape.Subtitle, Is.Empty);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SunAndLocalCharonMawResolveExactDialogueAndReachTheListenerWhileMuteKeepsSubtitles()
        {
            _campaign.StartSeededRun(4122);
            _bridge.enabled = false;
            var manifest = JsonUtility.FromJson<Manifest>(Resources.Load<TextAsset>(DialogueVoiceCatalog.ResourcePath).text);
            var sun = manifest.entries.First(entry => entry.speaker == "燧日" && entry.resource.StartsWith("Audio/Dialogue/", StringComparison.Ordinal));
            var maw = manifest.entries.First(entry => entry.speaker == "噬渊" && entry.resource.StartsWith("Audio/Dialogue/", StringComparison.Ordinal));
            var source = Voice;
            var sourceCount = Soundscape.GetComponentsInChildren<AudioSource>().Length;
            var windows = new System.Collections.Generic.List<DeityOutputWindow>();
            var others = Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(item => item != source).ToArray();
            var originalMutes = others.Select(item => item.mute).ToArray();
            IEnumerator Measure(DialogueVoiceCatalog.Entry entry, BlessingGod god, bool muted)
            {
                PresentationSettings.SetVoiceVolume(muted ? 0 : _oldVoice);
                // A wrong explicit fallback must lose to the exact current speaker/text.
                Soundscape.BeginDivineEncounter(god, "supplied-deity-output", "Audio/Harbor/whisper_night", entry.text);
                Assert.That(Voice, Is.SameAs(source));
                Assert.That(Voice.clip, Is.SameAs(DialogueVoiceCatalog.LoadDefault().Resolve(entry.speaker, entry.text)));
                Assert.That(Voice.pitch, Is.EqualTo(1));
                Assert.That(Voice.panStereo, Is.Zero);
                var window = new DeityOutputWindow {
                    speaker = entry.speaker, text = entry.text, clip = Voice.clip.name,
                    voiceSetting = PresentationSettings.VoiceVolume, sourceGain = Voice.volume,
                    listenerGain = AudioListener.volume, muted = muted, firstSample = Voice.timeSamples,
                    subtitleVisible = Soundscape.Subtitle.Contains(entry.text) };
                Assert.That(window.subtitleVisible, Is.True);
                yield return new WaitForSecondsRealtime(.12f);
                var output = new float[1024]; var local = new float[1024];
                var until = Time.realtimeSinceStartup + .7f;
                while (Time.realtimeSinceStartup < until)
                {
                    AudioListener.GetOutputData(output, 0); Voice.GetOutputData(local, 0);
                    double total = 0, localTotal = 0;
                    for (var i = 0; i < output.Length; i++) { total += output[i] * output[i]; localTotal += local[i] * local[i]; }
                    window.listenerRmsMax = Math.Max(window.listenerRmsMax, Math.Sqrt(total / output.Length));
                    window.sourceRmsMax = Math.Max(window.sourceRmsMax, Math.Sqrt(localTotal / local.Length));
                    window.lastSample = Voice.timeSamples;
                    yield return null;
                }
                windows.Add(window);
                Assert.That(Soundscape.Subtitle, Does.Contain(entry.text));
                Assert.That(window.lastSample, Is.GreaterThan(window.firstSample));
                if (muted) Assert.That(window.listenerRmsMax, Is.LessThan(.00001), "Muted control must be silent at final output.");
                else if (_oldVoice > 0 && PresentationSettings.MasterVolume > 0)
                    Assert.That(window.listenerRmsMax, Is.GreaterThan(.00001), "isPlaying alone does not establish audible final output.");
            }
            try
            {
                foreach (var item in others) item.mute = true;
                yield return Measure(sun, BlessingGod.KindledSun, false);
                yield return Measure(maw, BlessingGod.DevouringMaw, false);
                yield return Measure(maw, BlessingGod.DevouringMaw, true);
                Soundscape.EndDivineEncounter();
                Assert.That(Voice.isPlaying, Is.False);
                Assert.That(Soundscape.Subtitle, Is.Empty);
                Assert.That(Soundscape.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(sourceCount));
            }
            finally
            {
                for (var i = 0; i < others.Length; i++) if (others[i] != null) others[i].mute = originalMutes[i];
                PresentationSettings.SetVoiceVolume(_oldVoice);
                Soundscape.EndDivineEncounter();
                var path = Path.GetFullPath("docs/evidence/current/maw-charon-local-2026-10-25/runtime-output-probe.json");
                File.WriteAllText(path, JsonUtility.ToJson(new DeityOutputReport { windows = windows.ToArray() }, true));
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MawLocalCharonOpeningAndMappedReplyPlayThroughTheProductionGodEncounter()
        {
            _campaign.StartSeededRun(4122);
            var hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(hud, Is.Not.Null);
            _campaign.Blessings.CancelPending();
            yield return null;
            _campaign.Blessings.OpenOffer("local-maw-first-meeting", 20261025, BlessingGod.DevouringMaw);
            yield return null; yield return null;
            Assert.That(hud.BlessingDialogue, Is.True);
            Assert.That(hud.CurrentGodConversation.God, Is.EqualTo(BlessingGod.DevouringMaw));
            Assert.That(hud.CurrentGodDialogueLine.Text, Is.EqualTo("呃啊啊啊啊啊"));
            var opening = Resources.Load<AudioClip>("Audio/Harbor/whisper_maw");
            Assert.That(Voice.clip, Is.SameAs(opening));
            Assert.That(Voice.clip.frequency, Is.EqualTo(32000));
            Assert.That(Voice.clip.channels, Is.EqualTo(1));
            Assert.That(Soundscape.Subtitle, Does.EndWith(hud.CurrentGodDialogueLine.Text));
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            _campaign.Blessings.CancelPending();
            yield return null;
            _campaign.Blessings.OpenOffer("local-maw-second-meeting", 20261026, BlessingGod.DevouringMaw);
            yield return null; yield return null;
            Assert.That(hud.BlessingDialogue, Is.True);
            var line = hud.CurrentGodDialogueLine;
            Assert.That(line.IsPlayer, Is.False);
            Assert.That(Voice.clip, Is.SameAs(DialogueVoiceCatalog.LoadDefault().Resolve("噬渊", line.Text)));
            Assert.That(Voice.clip, Is.Not.SameAs(opening), "Later replies use their mapped local Charon recording.");
            Assert.That(Voice.clip.name, Does.StartWith("maw_local_"), "The existing local Resources paths are retained for the extracted recordings.");
            Assert.That(Soundscape.Subtitle, Does.EndWith(line.Text));
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            _campaign.Blessings.CancelPending();
            yield return null;
            Assert.That(Voice.isPlaying, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NpcPortraitKeepsItsVoiceWhileCombatIsPausedAndRestoresTheInterruptedInvestigation()
        {
            yield return new WaitForSecondsRealtime(.2f);
            var original = Voice.clip;
            var remaining = Soundscape.StoryDialogueRemainingSeconds;
            var sample = Voice.timeSamples;
            var sources = Soundscape.GetComponentsInChildren<AudioSource>().Length;
            _bridge.Facilities.OpenNpc("doctor");
            yield return null; yield return null;
            var view = _bridge.Facilities.ConversationView;
            Assert.That(Voice.clip, Is.SameAs(DialogueVoiceCatalog.LoadDefault().Resolve("骸", view.DialogueText.text)));
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Voice.isPlaying, Is.True, "The NPC page must not inherit the hidden story's pause flag.");
            yield return new WaitForSecondsRealtime(.25f);
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.EqualTo(remaining).Within(.03f));
            _bridge.Facilities.Close();
            yield return null; yield return null;
            Assert.That(Voice.clip, Is.SameAs(original));
            Assert.That(Voice.timeSamples, Is.GreaterThanOrEqualTo(sample));
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Soundscape.StoryDialogueRemainingSeconds, Is.LessThan(remaining));
            Assert.That(Soundscape.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(sources));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NpcVoiceHonorsOverlaysAndMuteAndStopsOnDetailsCloseAndDisable()
        {
            Soundscape.EndStoryDialogue();
            var facilities = _bridge.Facilities;
            facilities.OpenNpc("doctor");
            yield return null; yield return null;
            var text = facilities.ConversationView.DialogueText.text;
            _campaign.SetPresentationMenu(true);
            yield return null; yield return null;
            var pausedAt = Voice.timeSamples;
            Assert.That(Voice.isPlaying, Is.False);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Voice.timeSamples, Is.EqualTo(pausedAt));
            _campaign.SetPresentationMenu(false);
            yield return null; yield return null;
            Assert.That(Voice.isPlaying, Is.True);
            PresentationSettings.SetVoiceVolume(0);
            Assert.That(Voice.volume, Is.Zero);
            Assert.That(facilities.ConversationView.DialogueText.text, Is.EqualTo(text));
            yield return new WaitForSecondsRealtime(.21f);
            facilities.ConversationView.ContinueButton.onClick.Invoke();
            Assert.That(Voice.isPlaying, Is.False, "The spoken introduction ends before the detail page.");
            facilities.Close();
            facilities.OpenNpc("ferryman");
            yield return null;
            facilities.Close();
            Assert.That(Voice.isPlaying, Is.False);
            facilities.OpenNpc("doctor");
            yield return null;
            facilities.enabled = false;
            Assert.That(Voice.isPlaying, Is.False, "Disabling the home UI cannot leave an orphaned NPC voice.");
            Assert.That(facilities.ConversationOpen, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AllNpcStoryStagesResolveTheirExactCurrentSpokenText()
        {
            var heard = new System.Collections.Generic.HashSet<string>();
            IEnumerator CheckStage()
            {
                foreach (var who in new[] { "doctor", "ferryman" })
                {
                    _bridge.Facilities.OpenNpc(who);
                    yield return null; yield return null;
                    var view = _bridge.Facilities.ConversationView;
                    var expected = DialogueVoiceCatalog.LoadDefault().Resolve(view.SpeakerText.text, view.DialogueText.text);
                    Assert.That(expected, Is.Not.Null, view.SpeakerText.text + " / " + view.DialogueText.text);
                    Assert.That(Voice.clip, Is.SameAs(expected));
                    heard.Add(view.SpeakerText.text + "\n" + view.DialogueText.text);
                    _bridge.Facilities.Close();
                    yield return null;
                }
            }
            yield return CheckStage();
            Assert.That(_bridge.Progress.BeginRun("npc-death-voice"), Is.True);
            Assert.That(_bridge.Progress.EndRun(NarrativeRunEndReason.Death, "npc-death-voice"), Is.True);
            yield return CheckStage();
            Assert.That(_bridge.Progress.BeginRun("npc-victory-voice"), Is.True);
            Assert.That(_bridge.Progress.EndRun(NarrativeRunEndReason.Victory, "npc-victory-voice"), Is.True);
            yield return CheckStage();
            Assert.That(_bridge.Progress.CollectArchive(InvestigationCatalog.FatherDeathRecord), Is.True);
            yield return CheckStage();
            Assert.That(_bridge.Progress.CollectArchive(InvestigationCatalog.FinalSeal), Is.True);
            yield return CheckStage();
            Assert.That(heard.Count, Is.EqualTo(9), "The tenth NPC text is the boat's awaiting-departure branch, covered by the boarding fixture.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DeathAndRestartStopThePreviousRecordingWithoutAddingVoiceSources()
        {
            _campaign.StartSeededRun(4122);
            _bridge.enabled = false;
            Soundscape.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, HomeText);
            var count = Soundscape.GetComponentsInChildren<AudioSource>().Length;
            _campaign.PlayerHealth.Initialize(1);
            Assert.That(_campaign.PlayerHealth.TryApplyDamage(10000), Is.True);
            Assert.That(Voice.isPlaying, Is.False, "The death callback clears the old story sentence immediately.");
            _campaign.RestartRun();
            yield return null;
            Assert.That(Voice.isPlaying, Is.False);
            Assert.That(Soundscape.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(count));
            LogAssert.NoUnexpectedReceived();
        }
    }
}
