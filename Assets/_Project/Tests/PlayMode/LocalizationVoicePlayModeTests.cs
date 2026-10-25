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
    /// <summary>Uses the published bilingual pilots, so partial voice production is enough to run this fixture.</summary>
    public sealed class LocalizationVoicePlayModeTests
    {
        private const string PlayerText = "这些字和手记里的笔迹一样。写字的人来过这里，后来去了哪儿？";
        private const string NightText = "别出声，它在听";
        private const string DoctorText = "铜屑卡在指缝里。先把手摊开。";
        private const string HomeLineId = "home_clocktower_sketch";
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private Scene _scene;
        private bool _oldEnabled, _oldStartMenu, _hadVoicePreference, _hadLanguagePreference;
        private string _oldProfile, _oldSaveRoot, _directory;
        private int _oldLanguagePreference;
        private float _oldVoice, _oldTimeScale;
        private HarborSoundscape Sound => _campaign.Soundscape;
        private AudioSource Voice => Sound.VoiceSource;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _oldEnabled = NarrativeRuntimeOptions.Enabled;
            _oldStartMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _oldProfile = NarrativeRuntimeOptions.ProfilePathOverride;
            _oldSaveRoot = NarrativeRuntimeOptions.SaveRootOverride;
            _oldTimeScale = Time.timeScale;
            _hadVoicePreference = PlayerPrefs.HasKey(PresentationSettings.Prefix + "Voice");
            _hadLanguagePreference = PlayerPrefs.HasKey(PresentationSettings.Prefix + "Language");
            _oldVoice = PresentationSettings.VoiceVolume;
            _oldLanguagePreference = PlayerPrefs.GetInt(PresentationSettings.Prefix + "Language", 0);
            _directory = Path.Combine(Path.GetTempPath(), "WhisperLocalizationVoiceTests", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "progress.json");
            NarrativeRuntimeOptions.SaveRootOverride = Path.Combine(_directory, "slots");
            PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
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
            Assert.That(Clip(GameLanguage.English, DialogueVoiceCatalog.PlayerSpeaker, PlayerText), Is.Not.Null,
                "Import the published English protagonist pilot before running the bilingual playback fixture.");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Localization voice cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            NarrativeRuntimeOptions.Enabled = _oldEnabled;
            NarrativeRuntimeOptions.ShowStartMenu = _oldStartMenu;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldProfile;
            NarrativeRuntimeOptions.SaveRootOverride = _oldSaveRoot;
            if (_hadVoicePreference) PlayerPrefs.SetFloat(PresentationSettings.Prefix + "Voice", _oldVoice);
            else PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "Voice");
            PresentationSettings.SetLanguage((GameLanguage)Mathf.Clamp(_oldLanguagePreference, 0, 1));
            if (_hadLanguagePreference) PlayerPrefs.SetInt(PresentationSettings.Prefix + "Language", _oldLanguagePreference);
            else PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "Language");
            PresentationSettings.Apply();
            PlayerPrefs.Save();
            Time.timeScale = _oldTimeScale;
            var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "WhisperLocalizationVoiceTests")) + Path.DirectorySeparatorChar;
            if (!string.IsNullOrEmpty(_directory) && Path.GetFullPath(_directory).StartsWith(root, StringComparison.OrdinalIgnoreCase) &&
                Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        private static AudioClip Clip(GameLanguage language, string speaker, string text)
            => DialogueVoiceCatalog.Load(language).Resolve(speaker, text);

        private void IsolateVoice(bool outsideHome = false)
        {
            if (outsideHome) _campaign.StartSeededRun(4122);
            _bridge.enabled = false;
            Sound.EndStoryDialogue();
        }

        private void ReplaceVoiceCatalogue(DialogueVoiceCatalog catalogue)
            => typeof(HarborSoundscape).GetField("_dialogueCatalog", PrivateInstance).SetValue(Sound, catalogue);

        [UnityTest]
        public IEnumerator PausedStorySwitchesToExactEnglishAndBackWithoutChangingMuteOrAddingSources()
        {
            IsolateVoice();
            var source = Voice;
            var sources = Sound.GetComponentsInChildren<AudioSource>();
            var chinese = Clip(GameLanguage.SimplifiedChinese, DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            var english = Clip(GameLanguage.English, DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Sound.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(Voice.clip, Is.SameAs(chinese));
            yield return new WaitForSecondsRealtime(.15f);
            _campaign.SetPresentationMenu(true);
            yield return null;
            yield return null;
            Assert.That(Voice.isPlaying, Is.False);

            PresentationSettings.SetVoiceVolume(0);
            PresentationSettings.SetLanguage(GameLanguage.English);
            Assert.That(Voice.clip, Is.SameAs(english));
            Assert.That(Voice.clip, Is.Not.SameAs(chinese));
            Assert.That(Voice.isPlaying, Is.False, "Changing language inside settings must not unpause speech.");
            Assert.That(Voice.volume, Is.Zero, "Language switching must preserve the player's dialogue mute.");
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.EqualTo(english.length).Within(.03f));
            var pausedSample = Voice.timeSamples;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(Voice.timeSamples, Is.EqualTo(pausedSample));
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.EqualTo(english.length).Within(.03f));

            _campaign.SetPresentationMenu(false);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.LessThan(english.length - .1f),
                "Muting controls gain, not the subtitle/voice clock.");
            PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
            Assert.That(Voice.clip, Is.SameAs(chinese));
            Assert.That(Voice.volume, Is.Zero);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.EqualTo(chinese.length).Within(.03f));
            Assert.That(Voice, Is.SameAs(source));
            CollectionAssert.AreEquivalent(sources, Sound.GetComponentsInChildren<AudioSource>());
            Sound.EndStoryDialogue();
            Assert.That(Voice.isPlaying, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MissingEnglishClipStaysSilentAndCurrentIdentityRecoversWhenSwitchingBack()
        {
            IsolateVoice();
            PresentationSettings.SetLanguage(GameLanguage.English);
            // Inject only an in-memory unavailable catalogue. Never delete or rewrite a real audio asset.
            ReplaceVoiceCatalogue(DialogueVoiceCatalog.FromJson("{\"entries\":[]}"));
            _campaign.SetPresentationMenu(true);
            var duration = Sound.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, PlayerText, "Audio/Harbor/whisper_sun");
            Assert.That(duration, Is.Zero);
            Assert.That(Voice.isPlaying, Is.False, "An unavailable English line cannot fall back to a Chinese recording.");
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.Zero);
            yield return null;

            PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
            var expected = Clip(GameLanguage.SimplifiedChinese, DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(Voice.clip, Is.SameAs(expected), "Retain the source identity even when the other language has no recording.");
            Assert.That(Voice.isPlaying, Is.False);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.EqualTo(expected.length).Within(.03f));
            _campaign.SetPresentationMenu(false);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.LessThan(expected.length));
            Sound.EndStoryDialogue();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DivineInterruptionSwitchesLanguageAndRestoresTheSuspendedStoryInThatLanguage()
        {
            IsolateVoice(true);
            Sound.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            yield return new WaitForSecondsRealtime(.15f);
            Sound.SetStoryDialoguePaused(true);
            Sound.BeginDivineEncounter(BlessingGod.MutedNight, "language-preemption", "", NightText);
            _campaign.SetPresentationMenu(true);
            yield return null;
            PresentationSettings.SetLanguage(GameLanguage.English);
            var night = Clip(GameLanguage.English, "缄夜", NightText);
            var story = Clip(GameLanguage.English, DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(night, Is.Not.Null);
            Assert.That(Voice.clip, Is.SameAs(night));
            Assert.That(Voice.isPlaying, Is.False);
            Assert.That(Sound.Subtitle, Does.EndWith(NightText));
            var suspendedRemaining = Sound.StoryDialogueRemainingSeconds;
            Assert.That(suspendedRemaining, Is.EqualTo(story.length).Within(.03f));
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.EqualTo(suspendedRemaining).Within(.03f));
            _campaign.SetPresentationMenu(false);
            yield return null;
            Sound.EndDivineEncounter();
            Assert.That(Voice.clip, Is.SameAs(story));
            Assert.That(Voice.isPlaying, Is.False, "The hidden story stays paused until its caption is restored.");
            Sound.SetStoryDialoguePaused(false);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.LessThan(suspendedRemaining));
            Sound.EndStoryDialogue();
            Assert.That(Voice.isPlaying, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator AmbientNightEncounterKeepsItsRecordingAcrossPunctuationAndLanguageChanges()
        {
            IsolateVoice(true);
            Sound.BeginDivineEncounter(BlessingGod.MutedNight, "ambient-language-test");
            Assert.That(Voice.clip, Is.SameAs(Resources.Load<AudioClip>("Audio/Harbor/whisper_night")));
            Assert.That(Sound.Subtitle, Does.EndWith(NightText + "。"));
            _campaign.SetPresentationMenu(true);
            yield return null;
            PresentationSettings.SetLanguage(GameLanguage.English);
            Assert.That(Voice.clip, Is.SameAs(Clip(GameLanguage.English, "缄夜", NightText)),
                "The ambient subtitle's final Chinese period is not part of the recorded English source key.");
            Assert.That(Voice.isPlaying, Is.False);
            PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
            Assert.That(Voice.clip, Is.SameAs(Resources.Load<AudioClip>("Audio/Harbor/whisper_night")));
            Sound.EndDivineEncounter();
            Assert.That(Voice.isPlaying, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ExpiredAmbientWhisperDoesNotReplayWithoutACaptionAfterLanguageChanges()
        {
            IsolateVoice(true);
            _bridge.Progress.RevealGod(BlessingGod.MutedNight);
            // Invoke the real ambient path without waiting for its randomized scheduling interval.
            typeof(HarborSoundscape).GetMethod("PlayWhisper", PrivateInstance)
                .Invoke(Sound, new object[] { BlessingGod.MutedNight, false });
            var original = Resources.Load<AudioClip>("Audio/Harbor/whisper_night");
            Assert.That(Voice.clip, Is.SameAs(original));
            Assert.That(Sound.DivineEncounterSpeaking, Is.False);
            Assert.That(Sound.Subtitle, Does.EndWith(NightText + "。"));
            yield return new WaitForSecondsRealtime(Mathf.Max(3.5f, original.length + .35f) + .15f);
            Assert.That(Sound.Subtitle, Is.Empty);
            Assert.That(Voice.isPlaying, Is.False);

            PresentationSettings.SetLanguage(GameLanguage.English);
            Assert.That(Voice.isPlaying, Is.False, "An expired ambient sentence must not restart invisibly in English.");
            Assert.That(Sound.Subtitle, Is.Empty);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Voice.isPlaying, Is.False);
            PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
            Assert.That(Voice.isPlaying, Is.False, "Returning to Chinese must not revive the same expired sentence.");
            Assert.That(Sound.Subtitle, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ReenabledSoundscapeReloadsTheSelectedLanguageWithoutRecreatingSources()
        {
            IsolateVoice();
            var source = Voice;
            var sources = Sound.GetComponentsInChildren<AudioSource>();
            Sound.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(Voice.clip, Is.SameAs(Clip(GameLanguage.SimplifiedChinese, DialogueVoiceCatalog.PlayerSpeaker, PlayerText)));
            Sound.enabled = false;
            Assert.That(Voice.isPlaying, Is.False);
            PresentationSettings.SetLanguage(GameLanguage.English);
            Sound.enabled = true;
            Sound.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(Voice.clip, Is.SameAs(Clip(GameLanguage.English, DialogueVoiceCatalog.PlayerSpeaker, PlayerText)),
                "A disabled soundscape misses locale events and must refresh its catalogue when enabled again.");
            yield return new WaitForSecondsRealtime(.1f);

            Sound.enabled = false;
            PresentationSettings.SetLanguage(GameLanguage.SimplifiedChinese);
            Sound.enabled = true;
            Sound.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(Voice.clip, Is.SameAs(Clip(GameLanguage.SimplifiedChinese, DialogueVoiceCatalog.PlayerSpeaker, PlayerText)));
            Assert.That(Voice, Is.SameAs(source));
            CollectionAssert.AreEquivalent(sources, Sound.GetComponentsInChildren<AudioSource>());
            Sound.EndStoryDialogue();
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NpcInterruptionChangesItsOwnVoiceAndResumesTheTranslatedInvestigation()
        {
            IsolateVoice();
            Sound.PlayStoryDialogue(DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            yield return new WaitForSecondsRealtime(.1f);
            Sound.SetStoryDialoguePaused(true);
            Sound.BeginNpcDialogue("骸", DoctorText);
            Assert.That(Voice.clip, Is.SameAs(Clip(GameLanguage.SimplifiedChinese, "骸", DoctorText)));
            _campaign.SetPresentationMenu(true);
            yield return null;
            PresentationSettings.SetLanguage(GameLanguage.English);
            Assert.That(Voice.clip, Is.SameAs(Clip(GameLanguage.English, "骸", DoctorText)));
            var remaining = Sound.StoryDialogueRemainingSeconds;
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.EqualTo(remaining).Within(.03f));
            Sound.EndNpcDialogue();
            Assert.That(Voice.clip, Is.SameAs(Clip(GameLanguage.English, DialogueVoiceCatalog.PlayerSpeaker, PlayerText)));
            Assert.That(Voice.isPlaying, Is.False);
            _campaign.SetPresentationMenu(false);
            Sound.SetStoryDialoguePaused(false);
            yield return new WaitForSecondsRealtime(.15f);
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.LessThan(remaining));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator NonverbalMawUsesTheSameExactTakeAndEditedEnglishLinesNeverPlayChineseFallbacks()
        {
            IsolateVoice(true);
            const string sourceText = "噬渊。你听见了。";
            var chinese = Clip(GameLanguage.SimplifiedChinese, "噬渊", sourceText);
            var english = Clip(GameLanguage.English, "噬渊", sourceText);
            Assert.That(english, Is.SameAs(chinese), "The approved wordless performance is language independent.");
            Sound.BeginDivineEncounter(BlessingGod.DevouringMaw, "maw-language-test", "Audio/Harbor/whisper_sun", sourceText);
            PresentationSettings.SetLanguage(GameLanguage.English);
            Assert.That(Voice.clip, Is.SameAs(english));
            Assert.That(Sound.Subtitle, Does.EndWith(sourceText));
            Assert.That(GameLocalization.Translate(Sound.Subtitle), Does.Contain("You heard."));
            Sound.BeginDivineEncounter(BlessingGod.MutedNight, "edited-text-test", "Audio/Harbor/whisper_night", NightText + " [changed]");
            Assert.That(Voice.clip, Is.Null);
            Assert.That(Voice.isPlaying, Is.False, "A stale line must not gain an unrelated Chinese fallback in English mode.");
            Sound.EndDivineEncounter();
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator VisibleCaptionSurvivesTheFullReplacementRecordingIncludingMutedPlayback()
        {
            // Reuse the real evidence trigger and presenter with a published pilot. This changes only
            // this scene instance's in-memory line index, never Resources or a player's save/profile.
            var lines = (Dictionary<string, StoryEntry>)typeof(NarrativeCatalog).GetField("_lines", PrivateInstance)
                .GetValue(_bridge.Catalog);
            var original = lines[HomeLineId];
            lines[HomeLineId] = new StoryEntry(original.Id, original.Title, PlayerText, DialogueVoiceCatalog.PlayerSpeaker,
                original.Category, original.Trigger, original.OnceScope, original.Priority, original.ArchiveId);
            Assert.That(_bridge.ExamineEvidence(HomeLineId), Is.True);
            yield return null;
            yield return null;
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));
            var chinese = Clip(GameLanguage.SimplifiedChinese, DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(Voice.clip, Is.SameAs(chinese));
            yield return new WaitForSecondsRealtime(Mathf.Max(.1f, chinese.length - .6f));
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));

            _campaign.SetPresentationMenu(true);
            yield return null;
            PresentationSettings.SetVoiceVolume(0);
            PresentationSettings.SetLanguage(GameLanguage.English);
            yield return null;
            yield return null;
            var english = Clip(GameLanguage.English, DialogueVoiceCatalog.PlayerSpeaker, PlayerText);
            Assert.That(Voice.clip, Is.SameAs(english));
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.True);
            Assert.That(_bridge.CurrentLineRemainingSeconds, Is.GreaterThanOrEqualTo(english.length - .05f),
                "A near-finished Chinese caption must extend to cover the replacement English recording.");
            var text = _bridge.Presenter.GetComponentsInChildren<TMP_Text>(true).First(label => label.text == PlayerText);
            text.ForceMeshUpdate();
            Assert.That(text.GetParsedText(), Is.EqualTo(GameLocalization.Translate(PlayerText)));
            Assert.That(GameLocalization.ContainsChinese(text.GetParsedText()), Is.False);
            var pausedRemaining = _bridge.CurrentLineRemainingSeconds;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_bridge.CurrentLineRemainingSeconds, Is.EqualTo(pausedRemaining).Within(.03f));

            _campaign.SetPresentationMenu(false);
            var deadline = Time.realtimeSinceStartup + english.length + 2f;
            while (Sound.StoryDialogueRemainingSeconds > .15f && Time.realtimeSinceStartup < deadline)
            {
                Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));
                Assert.That(_bridge.Presenter.SubtitleVisible, Is.True);
                Assert.That(Voice.volume, Is.Zero);
                yield return null;
            }
            Assert.That(Sound.StoryDialogueRemainingSeconds, Is.LessThanOrEqualTo(.15f));
            while (_bridge.CurrentLineId == HomeLineId && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(_bridge.CurrentLineId, Is.Not.EqualTo(HomeLineId), "Muted speech must still finish and release its caption.");
            Assert.That(Voice.isPlaying, Is.False);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator UnvoicedCaptionGetsFreshReadingTimeWhenItsLanguageChanges()
        {
            var lines = (Dictionary<string, StoryEntry>)typeof(NarrativeCatalog).GetField("_lines", PrivateInstance)
                .GetValue(_bridge.Catalog);
            var original = lines[HomeLineId];
            var narration = _bridge.Catalog.GetLine("run_death");
            lines[HomeLineId] = new StoryEntry(original.Id, original.Title, narration.Text, narration.Speaker,
                original.Category, original.Trigger, original.OnceScope, original.Priority, original.ArchiveId);
            Assert.That(_bridge.ExamineEvidence(HomeLineId), Is.True);
            yield return null;
            yield return null;
            Assert.That(Voice.isPlaying, Is.False, "This real narration has subtitles without a character recording.");
            yield return new WaitForSecondsRealtime(Mathf.Max(.1f, _bridge.CurrentLineRemainingSeconds - .5f));
            _campaign.SetPresentationMenu(true);
            yield return null;
            PresentationSettings.SetLanguage(GameLanguage.English);
            yield return null;
            var expected = Mathf.Max(4f, GameLocalization.Translate(narration.Text).Length * .055f);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));
            Assert.That(_bridge.CurrentLineRemainingSeconds, Is.GreaterThanOrEqualTo(expected - .05f),
                "An unvoiced English caption needs a fresh reading budget, independent of audio availability.");
            Assert.That(Voice.isPlaying, Is.False);
            _campaign.SetPresentationMenu(false);
            yield return new WaitForSecondsRealtime(.75f);
            Assert.That(_bridge.CurrentLineId, Is.EqualTo(HomeLineId));
            Assert.That(_bridge.Presenter.SubtitleVisible, Is.True);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
