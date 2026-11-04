using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class CampaignMusicPlayModeTests
    {
        private Scene _scene;
        private DrownedPortCampaign _campaign;
        private CampaignHudController _hud;
        private CampaignMusic _music;
        private float _timeScale, _listenerVolume;
        private readonly Dictionary<string, (bool Exists, float Value)> _preferences = new();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _timeScale = Time.timeScale;
            _listenerVolume = AudioListener.volume;
            foreach (var name in new[] { "Master", "Music", "Effects", "Ambience", "Voice" })
            {
                var key = PresentationSettings.Prefix + name;
                _preferences[key] = (PlayerPrefs.HasKey(key), PlayerPrefs.GetFloat(key));
            }
            PresentationSettings.SetMusicVolume(.8f);
            PresentationSettings.SetEffectsVolume(.8f);
            PresentationSettings.SetAmbienceVolume(.7f);
            PresentationSettings.SetVoiceVolume(.8f);
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            _scene = SceneManager.GetActiveScene();
            yield return null;
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _music = _campaign.Music;
            _hud = _campaign.GetComponentInChildren<CampaignHudController>();
            Assert.That(_music, Is.Not.Null, "The real playable campaign must install music independently of HUD visibility.");
            Assert.That(_hud, Is.Not.Null);
            Assert.That(_hud.Ready, Is.True);
            Assert.That(MusicSources().Length, Is.EqualTo(2));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Campaign music test cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            // HUD disable can persist sliders; restore both values and original key existence after unloading.
            foreach (var item in _preferences)
            {
                if (item.Value.Exists) PlayerPrefs.SetFloat(item.Key, item.Value.Value);
                else PlayerPrefs.DeleteKey(item.Key);
            }
            _preferences.Clear();
            PresentationSettings.Apply();
            PlayerPrefs.Save();
            AudioListener.volume = _listenerVolume;
            Time.timeScale = _timeScale;
        }

        [UnityTest]
        public IEnumerator EntranceThenTwoCombatWavesKeepOneCombatCueUntilTheRoomIsCleared()
        {
            AssertCue(CampaignMusicCue.Exploration, "exploration");
            yield return EnterFirstCombat();
            AssertCue(CampaignMusicCue.Combat, "combat");
            yield return new WaitForSecondsRealtime(.3f);
            var combatSource = _music.ActiveSource;
            var sample = PlayingSample(combatSource);
            Assert.That(_campaign.Wave, Is.EqualTo(1));
            var firstWave = Object.FindObjectsByType<EnemyChaser>(FindObjectsSortMode.None)
                .Select(enemy => enemy.GetComponent<Health>()).Where(health => !health.IsDead).ToArray();
            Assert.That(firstWave.Length, Is.EqualTo(_campaign.ActiveEnemyCount));
            Assert.That(firstWave, Is.Not.Empty);
            foreach (var health in firstWave) health.ApplyDamage(int.MaxValue);
            yield return null;
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.Wave, Is.EqualTo(2));
            Assert.That(_campaign.ActiveEnemyCount, Is.GreaterThan(0));
            AssertCue(CampaignMusicCue.Combat, "combat");
            Assert.That(_music.ActiveSource, Is.SameAs(combatSource), "A wave boundary must not restart or crossfade the same track.");
            AssertPositionDidNotRewind(combatSource, sample);
            _campaign.DebugDefeatEncounter();
            yield return null;
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            AssertCue(CampaignMusicCue.Exploration, "exploration");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(_music.ActiveSource.volume, Is.GreaterThan(0), "The cleared encounter keeps exploration audible while its world reward waits.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator BossOnlySwitchesToVeilAtItsThirdPhaseAndStopsBeforeVictoryReward()
        {
            _campaign.DebugPrepareBossBoundary(100);
            yield return new WaitForSecondsRealtime(1.5f);
            _campaign.PlayerHealth.GrantInvulnerability(60);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            yield return null;
            var boss = _campaign.ActiveBoss;
            Assert.That(boss, Is.Not.Null);
            var health = boss.GetComponent<Health>();
            var chargedDamage = _campaign.PlayerHealth.GetComponent<PlayerAttack>().Profile.chargedSkillDamage;
            Assert.That(health.Current, Is.EqualTo(health.Max));
            Assert.That(health.Max, Is.GreaterThanOrEqualTo(chargedDamage * 20),
                "The boss must survive sustained attacks long enough to audition its musical phases.");
            Assert.That(boss.Phase, Is.EqualTo(1));
            AssertCue(CampaignMusicCue.BossInitial, "boss_initial");
            yield return new WaitForSecondsRealtime(.3f);
            var initialSource = _music.ActiveSource;
            var initialClip = initialSource.clip;
            var initialSample = PlayingSample(initialSource);
            Assert.That(health.TryApplyDamage(health.Current - health.Max * 2 / 3), Is.True);
            yield return null;
            Assert.That(boss.Phase, Is.EqualTo(2));
            AssertCue(CampaignMusicCue.BossInitial, "boss_initial");
            Assert.That(_music.ActiveSource, Is.SameAs(initialSource));
            AssertPositionDidNotRewind(initialSource, initialSample);
            Assert.That(health.TryApplyDamage(health.Current - health.Max / 3), Is.True);
            yield return null;
            Assert.That(boss.Phase, Is.EqualTo(3));
            Assert.That(health.Current, Is.EqualTo(health.Max * 2 / 3),
                "Revealing the true form must restore the Boss to two-thirds health exactly once.");
            AssertCue(CampaignMusicCue.BossTransformed, "boss_transformed");
            var transformedSource = _music.ActiveSource;
            // The authored prewarning now outlasts the exploration-to-boss fade. By the time
            // a real boss can transform, its initial arrangement is the dominant outgoing deck.
            Assert.That(initialSource.clip, Is.SameAs(initialClip),
                "The transformed cue must preserve the dominant initial arrangement during its fade.");
            Assert.That(initialSource.volume, Is.GreaterThan(0));
            yield return new WaitForSecondsRealtime(.3f);
            var transformedSample = PlayingSample(transformedSource);
            health.Heal(health.Max);
            yield return null;
            Assert.That(health.Current, Is.EqualTo(health.Max));
            Assert.That(boss.Phase, Is.EqualTo(3), "Healing must not undo the revealed true form.");
            AssertCue(CampaignMusicCue.BossTransformed, "boss_transformed");
            Assert.That(_music.ActiveSource, Is.SameAs(transformedSource), "Healing must not restart Veil or return to the initial cue.");
            AssertPositionDidNotRewind(transformedSource, transformedSample);
            Assert.That(health.TryApplyDamage(health.Current - health.Max / 3), Is.True);
            yield return null;
            Assert.That(health.Current, Is.EqualTo(health.Max / 3),
                "Crossing the same health threshold again must not grant a second transformation heal.");
            Assert.That(boss.Phase, Is.EqualTo(3));
            Assert.That(health.TryApplyDamage(1), Is.True);
            yield return null;
            Assert.That(health.Current, Is.EqualTo(health.Max / 3 - 1));
            Assert.That(_music.ActiveSource, Is.SameAs(transformedSource), "Further phase-three damage must not restart Veil.");
            AssertPositionDidNotRewind(transformedSource, transformedSample);
            _campaign.DebugDefeatEncounter();
            yield return null;
            Assert.That(_campaign.Victory, Is.False, "The reward still needs claiming.");
            Assert.That(_music.CurrentCue, Is.EqualTo(CampaignMusicCue.None));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(MusicSources().All(source => source.volume <= .0001f), Is.True);
            BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return null;
            Assert.That(_campaign.Victory, Is.True);
            Assert.That(_music.CurrentCue, Is.EqualTo(CampaignMusicCue.None));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator OversizedHitRevealsAndHealsTrueFormBeforeASecondHitCanDefeatIt()
        {
            _campaign.DebugPrepareBossBoundary(100);
            _campaign.PlayerHealth.GrantInvulnerability(60);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            yield return null;
            var boss = _campaign.ActiveBoss;
            Assert.That(boss, Is.Not.Null);
            var health = boss.GetComponent<Health>();
            var deathNotifications = 0;
            health.Died += () => deathNotifications++;
            Assert.That(health.TryApplyDamage(int.MaxValue), Is.True);
            yield return null;
            Assert.That(health.IsDead, Is.False, "Even a lethal opening hit must reveal the true form before the encounter can end.");
            Assert.That(deathNotifications, Is.Zero);
            Assert.That(health.Current, Is.EqualTo(health.Max * 2 / 3));
            Assert.That(boss.Phase, Is.EqualTo(3));
            Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(1));
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            AssertCue(CampaignMusicCue.BossTransformed, "boss_transformed");
            Assert.That(health.TryApplyDamage(int.MaxValue), Is.True);
            yield return null;
            Assert.That(health.IsDead, Is.True, "The one-time transformation protection must not prevent a later lethal hit.");
            Assert.That(deathNotifications, Is.EqualTo(1));
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
            yield return EncounterFlowTestSupport.WaitForClear(_campaign);
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_music.CurrentCue, Is.EqualTo(CampaignMusicCue.None));
            BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return null;
            Assert.That(_campaign.Victory, Is.True);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator LaterEncountersResumeCombatAfterExplorationHasReleasedItsDeck()
        {
            yield return EnterFirstCombat();
            yield return new WaitForSecondsRealtime(1.5f);
            var combatClip = _music.ActiveSource.clip;
            var previousSample = PlayingSample(_music.ActiveSource);
            // The shipped scene's route passes an elite room before its next ordinary combat room.
            // Both encounters use the combat cue and must preserve its progression across exploration.
            var route = _campaign.Graph.MainPath.Skip(1).Take(2).ToArray();
            Assert.That(route.Length, Is.EqualTo(2));
            Assert.That(_campaign.Graph.GetNode(route[0]).Kind, Is.EqualTo(RoomKind.Elite));
            Assert.That(_campaign.Graph.GetNode(route[1]).Kind, Is.EqualTo(RoomKind.Combat));
            foreach (var nextRoom in route)
            {
                _campaign.DebugDefeatEncounter();
                yield return null;
                AssertCue(CampaignMusicCue.Exploration, "exploration");
                yield return new WaitForSecondsRealtime(1.5f);
                Assert.That(MusicSources().Any(source => source.clip == combatClip), Is.False,
                    "Wait until the old combat deck is actually released; immediate fade reversal does not test saved position.");
                BlessingFlowTestSupport.OpenReward(_campaign);
                Assert.That(_campaign.TryChooseBlessing(0), Is.True);
                yield return EncounterFlowTestSupport.WaitForExit(_campaign);
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                Assert.That(_campaign.TryTravelTo(nextRoom), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                yield return null;
                Assert.That(_campaign.ActiveEnemyCount, Is.GreaterThan(0));
                AssertCue(CampaignMusicCue.Combat, "combat");
                yield return new WaitForSecondsRealtime(.1f);
                var resumedSource = _music.ActiveSource;
                if (previousSample > 0 && resumedSource.isPlaying)
                    Assert.That(resumedSource.timeSamples, Is.GreaterThanOrEqualTo(previousSample),
                        "The next encounter must continue the combat arrangement instead of repeatedly playing its opening.");
                yield return new WaitForSecondsRealtime(.3f);
                previousSample = PlayingSample(resumedSource);
            }
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("combat"));
            _campaign.StartSeededRun(20261005);
            yield return EnterFirstCombat();
            AssertCue(CampaignMusicCue.Combat, "combat");
            yield return new WaitForSecondsRealtime(.1f);
            var freshSource = _music.ActiveSource;
            if (previousSample > 0 && freshSource.isPlaying)
                Assert.That(freshSource.timeSamples, Is.LessThan(previousSample - combatClip.frequency / 2),
                    "A new run must clear the saved combat position and begin the arrangement again.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MusicSliderControlsBothCrossfadeSourcesAndMenuKeepsTheCueRunningAtLowerGain()
        {
            BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            var voice = _campaign.Soundscape.VoiceSource;
            // Let the initial spoken reward finish before measuring the menu's independent duck.
            yield return new WaitForSecondsRealtime(Mathf.Max(1.5f, (voice.clip?.length ?? 0f) + .3f));
            yield return EnterFirstCombat(false, waitForActors: false);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(MusicSources().Count(source => source.clip != null && source.volume > 0), Is.EqualTo(2),
                "Exploration and combat should overlap during the transition.");
            _hud.OpenSettings();
            yield return null;
            var slider = _hud.Root.Q<Slider>("musicVolume");
            Assert.That(slider, Is.Not.Null);
            slider.value = 0;
            Assert.That(MusicSources().All(source => source.volume == 0), Is.True,
                "Muting must immediately silence both the outgoing and incoming cue.");
            _hud.Root.Q<Slider>("effectsVolume").value = 0;
            _hud.Root.Q<Slider>("ambienceVolume").value = 0;
            _hud.Root.Q<Slider>("voiceVolume").value = 0;
            slider.value = .6f;
            Assert.That(MusicSources().Any(source => source.volume > 0), Is.True,
                "Music remains independent of the three other audio categories.");
            var gains = MusicSources().Select(source => source.volume).ToArray();
            _hud.Root.Q<Slider>("effectsVolume").value = .3f;
            _hud.Root.Q<Slider>("ambienceVolume").value = .3f;
            _hud.Root.Q<Slider>("voiceVolume").value = .3f;
            CollectionAssert.AreEqual(gains, MusicSources().Select(source => source.volume).ToArray());
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(Time.timeScale, Is.Zero);
            AssertCue(CampaignMusicCue.Combat, "combat");
            var source = _music.ActiveSource;
            var duckedGain = source.volume;
            Assert.That(duckedGain, Is.GreaterThan(0));
            var sample = PlayingSample(source);
            yield return new WaitForSecondsRealtime(.3f);
            if (sample > 0 && source.isPlaying)
                Assert.That(source.timeSamples, Is.GreaterThan(sample), "Music continues while settings are paused so volume can be auditioned.");
            Submit(_hud.Root.Q<Button>("modalCancel"));
            yield return PresentationFlowTestSupport.WaitForSettled();
            // Gain recovery starts after the real exit handoff: 5 dB at 8 dB/second.
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_music.ActiveSource, Is.SameAs(source));
            Assert.That(duckedGain / source.volume, Is.EqualTo(Mathf.Pow(10, -5f / 20)).Within(.03f));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DeathFadesOutAndRapidRestartsOrHudReenableKeepExactlyTwoMusicSources()
        {
            var originalSources = MusicSources();
            yield return new WaitForSecondsRealtime(.3f);
            // The initial offer is still unclaimed, so no death-prevention blessing can intercept this hit.
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return null;
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            Assert.That(_music.CurrentCue, Is.EqualTo(CampaignMusicCue.None));
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(MusicSources().All(source => source.volume <= .0001f), Is.True);
            for (var iteration = 0; iteration < 3; iteration++)
            {
                _hud.enabled = false;
                Assert.That(_music.isActiveAndEnabled, Is.True);
                _hud.enabled = true;
                _campaign.StartSeededRun(61018 + iteration);
                _campaign.StartSeededRun(62018 + iteration);
                Assert.That(CampaignMusic.Install(_campaign), Is.SameAs(_music));
                yield return null;
                Assert.That(_campaign.PlayerHealth.IsDead, Is.False);
                AssertCue(CampaignMusicCue.Exploration, "exploration");
            }
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(_music.ActiveSource.volume, Is.GreaterThan(0));
            Assert.That(_campaign.GetComponentsInChildren<CampaignMusic>(true).Length, Is.EqualTo(1));
            CollectionAssert.AreEquivalent(originalSources, MusicSources());
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator EnterFirstCombat(bool claimEntrance = true, bool waitForActors = true)
        {
            if (claimEntrance)
            {
                BlessingFlowTestSupport.OpenReward(_campaign);
                Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            }
            _campaign.PlayerHealth.GrantInvulnerability(60);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            if (waitForActors) yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            yield return null;
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("combat"));
        }

        private AudioSource[] MusicSources() => _music.GetComponentsInChildren<AudioSource>(true);

        private void AssertCue(CampaignMusicCue cue, string clip)
        {
            Assert.That(_music.CurrentCue, Is.EqualTo(cue));
            Assert.That(_music.ActiveSource, Is.Not.Null);
            Assert.That(_music.ActiveSource.clip, Is.SameAs(Resources.Load<AudioClip>(CampaignMusic.ResourceRoot + clip)));
        }

        private static int PlayingSample(AudioSource source) => source.isPlaying ? source.timeSamples : -1;

        private static void AssertPositionDidNotRewind(AudioSource source, int previousSample)
        {
            // Batch runners may lack an audio output device. Cue, clip and source identity remain mandatory.
            if (previousSample > 0 && source.isPlaying)
                Assert.That(source.timeSamples, Is.GreaterThanOrEqualTo(previousSample));
        }

        private static void Submit(Button button)
        {
            Assert.That(button, Is.Not.Null);
            button.onClick.Invoke();
        }
    }
}
