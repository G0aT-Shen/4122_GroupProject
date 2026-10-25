using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class HarborAudioPlayModeTests
    {
        private Scene _scene;
        private DrownedPortCampaign _campaign;
        private CampaignHudController _hud;
        private HarborSoundscape _soundscape;
        private TidehookAudio _hook;
        private float _timeScale, _listenerVolume;
        private readonly Dictionary<string, (bool Exists, float Value)> _preferences = new();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _timeScale = Time.timeScale;
            _listenerVolume = AudioListener.volume;
            foreach (var name in new[] { "Effects", "Ambience", "Voice" })
            {
                var key = PresentationSettings.Prefix + name;
                _preferences[key] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetFloat(key));
            }
            PresentationSettings.SetEffectsVolume(.8f);
            PresentationSettings.SetAmbienceVolume(.7f);
            PresentationSettings.SetVoiceVolume(.8f);
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            _scene = SceneManager.GetActiveScene();
            yield return null;
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _soundscape = _campaign.Soundscape;
            _hud = _campaign.GetComponentInChildren<CampaignHudController>();
            _hook = _campaign.PlayerHealth.GetComponent<TidehookAudio>();
            Assert.That(_soundscape, Is.Not.Null);
            Assert.That(_hook, Is.Not.Null, "The playable player's attack feedback must install the mechanical accents.");
            Assert.That(_hud, Is.Not.Null);
            Assert.That(_hud.Ready, Is.True);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Harbor audio test cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            foreach (var item in _preferences)
            {
                if (item.Value.Exists) PlayerPrefs.SetFloat(item.Key, item.Value.Value);
                else PlayerPrefs.DeleteKey(item.Key);
            }
            _preferences.Clear();
            // HUD disable saves its settings; restore the original key existence on disk too.
            PresentationSettings.Apply();
            PlayerPrefs.Save();
            AudioListener.volume = _listenerVolume;
            Time.timeScale = _timeScale;
        }

        [UnityTest]
        public IEnumerator RealSceneKeepsOneSoundscapeAndFourSourcesAcrossUiReenableAndRestarts()
        {
            var originalSources = _soundscape.GetComponentsInChildren<AudioSource>();
            Assert.That(originalSources.Length, Is.EqualTo(4));
            CollectionAssert.AreEquivalent(new[] { "Ambience - sea", "Ambience - timber and rope",
                "Ambience - distant bell", "Voice - gods" }, originalSources.Select(source => source.name));
            Assert.That(_soundscape.SeaSource.loop, Is.True);
            foreach (var source in originalSources.Where(source => source != _soundscape.VoiceSource))
            {
                Assert.That(source.clip, Is.Not.Null, source.name + " must use a shipped audio asset.");
                Assert.That(source.clip.length, Is.GreaterThan(0));
            }

            for (var iteration = 0; iteration < 3; iteration++)
            {
                _hud.enabled = false;
                Assert.That(_soundscape.isActiveAndEnabled, Is.True, "World ambience must outlive HUD visibility.");
                _hud.enabled = true;
                _campaign.StartSeededRun(4122 + iteration);
                Assert.That(HarborSoundscape.Install(_campaign), Is.SameAs(_soundscape));
                yield return null;
            }
            Assert.That(_campaign.GetComponentsInChildren<HarborSoundscape>(true).Length, Is.EqualTo(1));
            CollectionAssert.AreEquivalent(originalSources, _soundscape.GetComponentsInChildren<AudioSource>());
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EachGodAcquisitionSelectsItsRecordedVoiceAndVisibleSubtitle()
        {
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                var offer = OpenOfferFor(god);
                Assert.That(_campaign.Blessings.TryConfirm(offer.RewardId, offer.Candidates[0].Id), Is.True);
                var clipName = god == BlessingGod.KindledSun ? "whisper_sun" :
                    god == BlessingGod.MutedNight ? "whisper_night" : "whisper_maw";
                Assert.That(_soundscape.VoiceSource.clip,
                    Is.SameAs(Resources.Load<AudioClip>(HarborSoundscape.ResourceRoot + clipName)));
                Assert.That(_soundscape.VoiceSource.clip, Is.Not.Null);
                Assert.That(_soundscape.Subtitle, Is.EqualTo(HarborSoundscape.WhisperText(god)));
                yield return null;
                var caption = _hud.Root.Q<TMP_Text>("godWhisper");
                Assert.That(caption, Is.Not.Null);
                Assert.That(caption.text, Is.EqualTo(_soundscape.Subtitle));
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DivineDialoguePlaysBeforeTheChoiceAndAcceptanceDoesNotRestartItsVoice()
        {
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
            yield return null;
            yield return null;
            Assert.That(_hud.BlessingDialogue, Is.True);
            Assert.That(_soundscape.DivineEncounterSpeaking, Is.True);
            Assert.That(_soundscape.Subtitle, Does.EndWith(_hud.CurrentGodDialogueLine.Text));
            Assert.That(_soundscape.VoiceSource.clip, Is.SameAs(ExpectedDialogueClip(offer.God, _hud.CurrentGodDialogueLine)));
            Assert.That(_campaign.Blessings.Owned, Is.Empty);
            Assert.That(Time.timeScale, Is.Zero, "Dialogue voice progresses while gameplay is paused.");
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            Assert.That(_soundscape.DivineEncounterSpeaking, Is.False);
            Assert.That(_soundscape.Subtitle, Is.Empty);
            _hud.BlessingView.CardButtons[0].onClick.Invoke();
            yield return null;
            Assert.That(_campaign.Blessings.Owned.Single().Id, Is.EqualTo(offer.Candidates[0].Id));
            Assert.That(_soundscape.DivineEncounterSpeaking, Is.False);
            Assert.That(_soundscape.Subtitle, Is.Empty, "Claiming this gift must not play the already heard line again.");
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DialogueRecordingsFollowEachSpeakerAndCurrentTextAcrossMeetings()
        {
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                _campaign.Blessings.CancelPending();
                yield return null;
                _campaign.Blessings.OpenOffer("voiced-first-meeting-" + god, 20261021, god);
                yield return null;
                yield return null;
                var conversation = _hud.CurrentGodConversation;
                var firstLine = _hud.CurrentGodDialogueLine;
                Assert.That(firstLine.IsPlayer, Is.False);
                Assert.That(firstLine.VoiceResource, Is.Not.Empty, "The approved opening recording must be explicitly matched.");
                var openingClip = _soundscape.VoiceSource.clip;
                Assert.That(openingClip, Is.SameAs(ExpectedDialogueClip(god, firstLine)));
                Assert.That(_soundscape.Subtitle, Does.EndWith(firstLine.Text));
                if (god == BlessingGod.MutedNight) Assert.That(firstLine.Text, Is.EqualTo("别出声，它在听"));
                if (god == BlessingGod.DevouringMaw) Assert.That(firstLine.Text, Is.EqualTo("呃啊啊啊啊啊"));

                Assert.That(conversation.Lines.Any(line => line.IsPlayer), Is.True);
                while (!_hud.CurrentGodDialogueLine.IsPlayer)
                    yield return BlessingFlowTestSupport.AdvanceDialogueLine(_hud);
                Assert.That(_soundscape.VoiceSource.clip, Is.SameAs(ExpectedDialogueClip(god, _hud.CurrentGodDialogueLine)));
                Assert.That(_soundscape.VoiceSource.clip, Is.Not.SameAs(openingClip),
                    "A protagonist reply must replace the god's old line with its own recording.");
                Assert.That(_hud.BlessingView.Root.Find("DivineIntroduction/Words/Introduction").GetComponent<TMP_Text>().text,
                    Is.EqualTo(_hud.CurrentGodDialogueLine.Text));
                yield return BlessingFlowTestSupport.ShowCandidates(_campaign);

                _campaign.Blessings.CancelPending();
                yield return null;
                _campaign.Blessings.OpenOffer("unvoiced-second-meeting-" + god, 20261022, god);
                yield return null;
                yield return null;
                Assert.That(_hud.CurrentGodConversation.Id, Is.Not.EqualTo(conversation.Id));
                Assert.That(_hud.CurrentGodDialogueLine.VoiceResource, Is.Null.Or.Empty);
                Assert.That(_soundscape.VoiceSource.clip, Is.SameAs(ExpectedDialogueClip(god, _hud.CurrentGodDialogueLine)),
                    "Later meetings use their exact recording; unvoiced roles retain their explicit fallback.");
                if (god != BlessingGod.DevouringMaw)
                    Assert.That(_soundscape.VoiceSource.clip, Is.Not.SameAs(openingClip),
                        "New spoken story text cannot borrow a recording of the opening line.");
                yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RestartUnsubscribesOldBlessingServiceAndBindsTheNewRun()
        {
            var oldService = _campaign.Blessings;
            BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            Assert.That(_soundscape.Subtitle, Is.Not.Empty);
            _campaign.StartSeededRun(943);
            Assert.That(_soundscape.Subtitle, Is.Empty);
            var staleOffer = oldService.OpenOffer("stale-audio-reward", 77);
            Assert.That(oldService.TryConfirm(staleOffer.RewardId, staleOffer.Candidates[0].Id), Is.True);
            Assert.That(_soundscape.Subtitle, Is.Empty, "An obsolete run must not trigger a god's voice.");

            var currentGod = BlessingFlowTestSupport.OpenReward(_campaign).God;
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            Assert.That(_soundscape.Subtitle, Is.EqualTo(HarborSoundscape.WhisperText(currentGod)));
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SettingsSlidersIndependentlyMuteCurrentAmbienceVoiceAndMechanicalEffects()
        {
            BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            _hook.PlayAttack(1, false, 0);
            var hookSource = HookSources().Single();
            var hookGain = hookSource.volume;
            var voiceGain = _soundscape.VoiceSource.volume;
            Assert.That(hookGain, Is.GreaterThan(0));
            Assert.That(voiceGain, Is.GreaterThan(0));
            _hud.OpenSettings();
            yield return null;

            _hud.Root.Q<Slider>("ambienceVolume").value = 0;
            Assert.That(_soundscape.GetComponentsInChildren<AudioSource>()
                .Where(source => source != _soundscape.VoiceSource).All(source => source.volume == 0), Is.True);
            Assert.That(_soundscape.VoiceSource.volume, Is.EqualTo(voiceGain).Within(.00001f));
            Assert.That(hookSource.volume, Is.EqualTo(hookGain).Within(.00001f));

            _hud.Root.Q<Slider>("voiceVolume").value = 0;
            Assert.That(_soundscape.VoiceSource.volume, Is.Zero, "Voice mute must affect an already selected clip.");
            Assert.That(_soundscape.Subtitle, Is.Not.Empty, "Muting voices must preserve accessible subtitles.");
            Assert.That(hookSource.volume, Is.EqualTo(hookGain).Within(.00001f));

            _hud.Root.Q<Slider>("ambienceVolume").value = .4f;
            Assert.That(_soundscape.SeaSource.volume, Is.GreaterThan(0));
            Assert.That(_soundscape.VoiceSource.volume, Is.Zero);
            _hud.Root.Q<Slider>("effectsVolume").value = 0;
            Assert.That(hookSource.volume, Is.Zero);
            Assert.That(_soundscape.SeaSource.volume, Is.GreaterThan(0));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DeathClearsVoiceAndAccentsAndDisablingStopsEverySoundscapeSource()
        {
            // Avoid the Night blessing that intentionally prevents the first lethal hit.
            var offer = OpenOfferFor(BlessingGod.KindledSun);
            Assert.That(_campaign.Blessings.TryConfirm(offer.RewardId, offer.Candidates[0].Id), Is.True);
            _hook.PlayAttack(2, false, 0);
            Assert.That(HookSources(), Is.Not.Empty);
            _campaign.PlayerHealth.Initialize(1);
            Assert.That(_campaign.PlayerHealth.TryApplyDamage(10000), Is.True);
            yield return null;
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            Assert.That(_soundscape.Subtitle, Is.Empty);
            Assert.That(HookSources(), Is.Empty);
            foreach (var source in _soundscape.GetComponentsInChildren<AudioSource>()
                .Where(source => source != _soundscape.SeaSource))
                Assert.That(source.isPlaying, Is.False, source.name);

            _soundscape.enabled = false;
            yield return null;
            Assert.That(_soundscape.GetComponentsInChildren<AudioSource>().Any(source => source.isPlaying), Is.False);
            Assert.That(_soundscape.Subtitle, Is.Empty);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MechanicalAttacksRouteToPullAndReleaseWithoutGrowingSourcesOrRepeatingVariants()
        {
            BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            var sourceCount = _hook.GetComponents<AudioSource>().Length;
            _hook.StopAll();
            _hook.PlayAttack(0, false, 0);
            Assert.That(HookSources(), Is.Empty, "The first strike keeps the original swing sound.");
            string previous = null;
            for (var attempt = 0; attempt < 12; attempt++)
            {
                _hook.StopAll();
                _hook.PlayAttack(1, false, 0);
                var clip = HookSources().Single().clip;
                Assert.That(clip.name, Does.StartWith("hook_pull_"));
                Assert.That(clip.name, Is.Not.EqualTo(previous));
                previous = clip.name;
            }
            _hook.StopAll();
            _hook.PlayAttack(2, false, 0);
            Assert.That(HookSources().Single().clip.name, Does.StartWith("hook_release_"));
            _hook.StopAll();
            _hook.PlayAttack(0, true, 1);
            var charged = HookSources().Single();
            Assert.That(charged.clip.name, Does.StartWith("hook_release_"));
            Assert.That(charged.pitch, Is.LessThan(1));
            for (var attempt = 0; attempt < 48; attempt++) _hook.PlayAttack(attempt % 3, attempt % 4 == 0, .6f);
            Assert.That(_hook.GetComponents<AudioSource>().Length, Is.EqualTo(sourceCount));
            Assert.That(HookSources().Length, Is.LessThanOrEqualTo(4));
            _hook.StopAll();
            Time.timeScale = 0;
            _hook.PlayAttack(1, false, 0);
            Assert.That(HookSources(), Is.Empty, "Paused gameplay must not begin new mechanical accents.");
            Time.timeScale = 1;
            _hook.enabled = false;
            Assert.That(HookSources(), Is.Empty);
            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator SettingsPausePreservesWhisperSubtitleAndResumesItsAudioPosition()
        {
            BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return null;
            var subtitle = _soundscape.Subtitle;
            var voice = _soundscape.VoiceSource;
            var hadAudioOutput = voice.isPlaying;
            _campaign.SetPresentationMenu(true);
            yield return null;
            var pausedSample = voice.timeSamples;
            Assert.That(voice.isPlaying, Is.False);
            // Longer than the whole spoken line: its subtitle clock must also pause.
            yield return new WaitForSecondsRealtime(Mathf.Max(4f, voice.clip.length + 1f));
            Assert.That(_soundscape.Subtitle, Is.EqualTo(subtitle));
            if (hadAudioOutput) Assert.That(voice.timeSamples, Is.EqualTo(pausedSample));
            _campaign.SetPresentationMenu(false);
            yield return null;
            Assert.That(_soundscape.Subtitle, Is.EqualTo(subtitle));
            // Headless runners may have no audio device; state/subtitle assertions still apply.
            if (hadAudioOutput && voice.isPlaying)
                Assert.That(voice.timeSamples, Is.GreaterThanOrEqualTo(pausedSample));
            LogAssert.NoUnexpectedReceived();
        }

        private static AudioClip ExpectedDialogueClip(BlessingGod god, Whisper.Narrative.GodDialogueLine line)
        {
            var speaker = line.IsPlayer ? DialogueVoiceCatalog.PlayerSpeaker : Whisper.Narrative.NarrativeCatalog.GodName(god);
            var clip = DialogueVoiceCatalog.LoadDefault().Resolve(speaker, line.Text);
            return clip != null ? clip : string.IsNullOrEmpty(line.VoiceResource) ? null : Resources.Load<AudioClip>(line.VoiceResource);
        }

        private AudioSource[] HookSources() => _hook.GetComponents<AudioSource>()
            .Where(source => source.clip != null && source.clip.name.StartsWith("hook_", StringComparison.Ordinal)).ToArray();

        private BlessingOffer OpenOfferFor(BlessingGod god)
        {
            var service = _campaign.Blessings;
            service.CancelPending();
            _campaign.PlayerSan.Initialize(100, 100);
            for (var seed = 0; seed < 100; seed++)
            {
                var offer = service.OpenOffer("audio-god-" + god + "-" + seed, seed);
                if (offer.God == god) return offer;
                service.CancelPending();
            }
            Assert.Fail("Could not produce a reward for " + god);
            return null;
        }
    }
}
