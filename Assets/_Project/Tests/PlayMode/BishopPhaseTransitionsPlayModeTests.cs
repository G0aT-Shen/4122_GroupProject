using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Video;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    internal static class BishopPhaseTestSupport
    {
        public static IEnumerator SkipAll(DrownedPortCampaign campaign)
        {
            float deadline = Time.realtimeSinceStartup + 10;
            while (campaign.BossTransitionActive && Time.realtimeSinceStartup < deadline)
            {
                campaign.BossTransitions.Skip();
                yield return null;
            }
            Assert.That(campaign.BossTransitionActive, Is.False, "Phase movies must release their combat ownership.");
        }
    }

    public sealed class BishopPhaseTransitionsPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private Scene _scene;
        private bool _oldEnabled, _oldMenu;
        private string _oldProfile, _oldRoot, _directory;
        private float _oldTime;
        private BishopPhaseTransitions Films => _campaign.BossTransitions;
        private Health BossHealth => _campaign.ActiveBoss.GetComponent<Health>();
        private PlayerController Controller => _campaign.PlayerObject.GetComponent<PlayerController>();

        [UnitySetUp] public IEnumerator Setup()
        {
            _oldEnabled = NarrativeRuntimeOptions.Enabled; _oldMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _oldProfile = NarrativeRuntimeOptions.ProfilePathOverride; _oldRoot = NarrativeRuntimeOptions.SaveRootOverride;
            _oldTime = Time.timeScale;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperBishopPhaseTests", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = false; NarrativeRuntimeOptions.ShowStartMenu = false;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "progress.json");
            NarrativeRuntimeOptions.SaveRootOverride = _directory;
            yield return LoadCampaign();
        }

        private IEnumerator LoadCampaign()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null; yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            Assert.That(_campaign, Is.Not.Null);
            _campaign.StartSeededRun(412218);
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { RoomGraph.BossId });
            _campaign.PlayerHealth.Initialize(10000);
            yield return null; yield return null;
        }

        [UnityTearDown] public IEnumerator Cleanup()
        {
            Films?.Unbind();
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Bishop phase cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            NarrativeRuntimeOptions.Enabled = _oldEnabled; NarrativeRuntimeOptions.ShowStartMenu = _oldMenu;
            NarrativeRuntimeOptions.ProfilePathOverride = _oldProfile; NarrativeRuntimeOptions.SaveRootOverride = _oldRoot;
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
            Time.timeScale = _oldTime;
        }

        private IEnumerator Until(Func<bool> predicate, float seconds = 18)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            var video = Films.Movies.GetComponent<VideoPlayer>();
            long highestFrame = -1; double highestTime = 0; bool prepared = false, playing = false;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                highestFrame = Math.Max(highestFrame, video.frame); highestTime = Math.Max(highestTime, video.time);
                prepared |= video.isPrepared; playing |= video.isPlaying; yield return null;
            }
            Assert.That(predicate(), Is.True, "Timed out: movie=" + Films.Movies.CurrentMovie + " maxFrame=" + highestFrame + " maxTime=" + highestTime + " prepared=" + prepared + " playing=" + playing + " completed=" + Films.Movies.CompletedCount + " decoderTimeout=" + Films.Movies.LastPlaybackTimedOut);
        }

        private void EnterPhaseTwo() => BossHealth.ApplyDamage(BossHealth.Max / 3);

        [UnityTest] public IEnumerator BothFilmsDecodeToTheirLastFrameAtPausedGameTimeAndRestoreTheNewForms()
        {
            var video = Films.Movies.GetComponent<VideoPlayer>();
            foreach (var id in new[] { "p1_to_p2", "p2_to_p3" })
            {
                Assert.That(MovementMoviePlayer.Available(id, BishopPhaseTransitions.ResourceRoot), Is.True);
                var clip = Resources.Load<VideoClip>(BishopPhaseTransitions.ResourceRoot + id);
                Assert.That(clip.frameCount, Is.EqualTo(121));
                Assert.That(clip.audioTrackCount, Is.Zero);
                Assert.That(clip.width, Is.EqualTo(1280));
                Assert.That(clip.height, Is.EqualTo(720));
            }
            EnterPhaseTwo();
            Assert.That(Films.Busy, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Controller.ControlsEnabled, Is.False);
            Assert.That(BossHealth.TryApplyDamage(int.MaxValue), Is.False);
            Assert.That(_campaign.PlayerHealth.TryApplyDamage(5), Is.False);
            var position = _campaign.ActiveBoss.transform.position;
            yield return Until(() => video.frame > 2);
            Assert.That(video.targetTexture.IsCreated(), Is.True);
            Assert.That(video.audioOutputMode, Is.EqualTo(VideoAudioOutputMode.None));
            yield return Until(() => !Films.Busy);
            Assert.That(Films.Movies.LastPlaybackSucceeded, Is.True);
            Assert.That(Films.Movies.CompletedCount, Is.EqualTo(1));
            Assert.That(_campaign.ActiveBoss.transform.position, Is.EqualTo(position));
            Assert.That(_campaign.ActiveBoss.GetComponent<BishopMovement>().DisplayedPhase, Is.EqualTo(2));
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            BossHealth.ApplyDamage(BossHealth.Current - BossHealth.Max / 3);
            yield return Until(() => Films.Movies.CurrentMovie == "p2_to_p3");
            Assert.That(_campaign.Music.CurrentCue, Is.EqualTo(CampaignMusicCue.BossTransformed));
            var source = _campaign.Music.ActiveSource;
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(source.isPlaying, Is.True);
            Assert.That(source.timeSamples, Is.GreaterThan(0), "P3 music plays during the film, despite timeScale zero.");
            yield return Until(() => !Films.Busy);
            Assert.That(Films.Movies.LastPlaybackSucceeded, Is.True);
            Assert.That(Films.Movies.CompletedCount, Is.EqualTo(2));
            Assert.That(BossHealth.Current, Is.EqualTo(BossHealth.Max * 2 / 3));
            Assert.That(_campaign.ActiveBoss.GetComponent<BishopMovement>().DisplayedPhase, Is.EqualTo(3));
            Assert.That(_campaign.Music.ActiveSource, Is.SameAs(source), "Returning to combat must not restart the third-phase track.");
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(video.targetTexture, Is.Null, "Completion releases the movie render texture.");
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest] public IEnumerator OversizedHitQueuesBothFilmsAndStartsThirdPhaseMusicOnlyAtTheSecondFilm()
        {
            BossHealth.ApplyDamage(int.MaxValue);
            Assert.That(_campaign.ActiveBoss.Phase, Is.EqualTo(3));
            Assert.That(BossHealth.Current, Is.EqualTo(BossHealth.Max * 2 / 3));
            Assert.That(BossHealth.TryApplyDamage(int.MaxValue), Is.False, "A second hit in the same frame cannot bypass the transformation.");
            yield return Until(() => Films.Movies.CurrentMovie == "p1_to_p2");
            Assert.That(_campaign.Music.CurrentCue, Is.EqualTo(CampaignMusicCue.BossInitial));
            Films.Skip();
            yield return Until(() => Films.Movies.CompletedCount == 1 && Films.Movies.Opaque);
            Assert.That(Films.Busy, Is.True, "The cut between queued films remains covered and owns combat.");
            Assert.That(Controller.ControlsEnabled, Is.False);
            yield return Until(() => Films.Movies.CurrentMovie == "p2_to_p3");
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.Music.CurrentCue, Is.EqualTo(CampaignMusicCue.BossTransformed));
            Films.Skip();
            yield return Until(() => !Films.Busy);
            Assert.That(Films.Movies.CompletedCount, Is.EqualTo(2));
            BossHealth.Heal(BossHealth.Max);
            BossHealth.ApplyDamage(BossHealth.Current - BossHealth.Max / 3);
            yield return null;
            Assert.That(Films.Busy, Is.False);
            Assert.That(BossHealth.Current, Is.EqualTo(BossHealth.Max / 3), "The true-form heal happens only once.");
            Assert.That(BossHealth.TryApplyDamage(int.MaxValue), Is.True);
            Assert.That(BossHealth.IsDead, Is.True);
        }

        [UnityTest] public IEnumerator RestartCancelsTheDecoderAndANewEncounterCanTransformAgain()
        {
            EnterPhaseTwo();
            yield return Until(() => Films.Movies.GetComponent<VideoPlayer>().frame > 1);
            _campaign.StartSeededRun(412219);
            yield return null;
            Assert.That(Films.Busy, Is.False);
            Assert.That(Films.Movies.GetComponent<VideoPlayer>().targetTexture, Is.Null);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(Controller.ControlsEnabled, Is.True);
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { RoomGraph.BossId });
            EnterPhaseTwo();
            Assert.That(Films.Busy, Is.True);
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            Assert.That(BossHealth.TryApplyDamage(1), Is.True, "Cancelled encounter guards must not leak onto the new Boss.");
        }

        [UnityTest] public IEnumerator SkippingReleasesOnlyTheFilmPauseAndLeavesOtherMenusPaused()
        {
            EnterPhaseTwo();
            _campaign.SetPresentationMenu(true);
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            Assert.That(Films.Movies.LastPlaybackSkipped, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Controller.ControlsEnabled, Is.False);
            _campaign.SetPresentationMenu(false);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(Controller.ControlsEnabled, Is.True);
        }

        [UnityTest] public IEnumerator PhaseDialogueWaitsForTheFilmAndOwnsThePauseBeforeCombatCanResume()
        {
            NarrativeRuntimeOptions.Enabled = true;
            yield return LoadCampaign();
            var bridge = _campaign.Narrative;
            Assert.That(bridge.CurrentLineId, Is.EqualTo("boss_arrival_01"));
            EnterPhaseTwo();
            yield return Until(() => Films.Movies.CurrentMovie == "p1_to_p2");
            Assert.That(bridge.CurrentLineId, Is.EqualTo("boss_arrival_01"));
            Assert.That(bridge.AdvanceBossDialogue(), Is.False);
            yield return BishopPhaseTestSupport.SkipAll(_campaign);
            Assert.That(_campaign.BossDialogueActive, Is.True);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(Controller.ControlsEnabled, Is.False);
            yield return null; yield return null;
            Assert.That(bridge.CurrentLineId, Is.EqualTo("boss_phase2_01"));
        }

        [UnityTest] public IEnumerator EscapeAndGamepadBackSkipWithoutOpeningSettingsOrLeakingCombatInput()
        {
            var background = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                EnterPhaseTwo();
                yield return Until(() => Films.Movies.Busy);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape, Key.Space));
                yield return null; yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Until(() => !Films.Busy);
                yield return null; yield return null;
                Assert.That(Films.Movies.LastPlaybackSkipped, Is.True);
                Assert.That(_campaign.PresentationMenuOpen, Is.False);
                BossHealth.ApplyDamage(BossHealth.Current - BossHealth.Max / 3);
                yield return Until(() => Films.Movies.Busy);
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.East));
                yield return null; yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return Until(() => !Films.Busy);
                yield return null; yield return null;
                Assert.That(Films.Movies.LastPlaybackSkipped, Is.True);
                Assert.That(_campaign.PresentationMenuOpen, Is.False);
                Assert.That(Controller.ControlsEnabled, Is.True);
                Assert.That(Films.Movies.CompletedCount, Is.EqualTo(2));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard); InputSystem.RemoveDevice(pad);
                InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
#endif
            }
        }

        [UnityTest] public IEnumerator DarkEdgesKeepCombatFrozenUntilTheNewPhaseIsVisible()
        {
            EnterPhaseTwo();
            var video = Films.Movies.GetComponent<VideoPlayer>();
            bool sawOpeningBlend = false, sawClosingBlend = false, sawWorldBlend = false, sawBlackCut = false;
            float deadline = Time.realtimeSinceStartup + 18;
            while (Films.Busy && Time.realtimeSinceStartup < deadline)
            {
                var alpha = Films.Movies.CoverOpacity;
                var blend = alpha > .01f && alpha < .99f;
                if (video.clip != null && Films.Movies.Busy)
                {
                    sawOpeningBlend |= blend && video.time < .25;
                    sawClosingBlend |= blend && video.time > video.clip.length - .25;
                }
                if (Films.Movies.CompletedCount > 0)
                {
                    sawBlackCut |= Films.Movies.Opaque;
                    sawWorldBlend |= Films.RevealingWorld && blend;
                }
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(Controller.ControlsEnabled, Is.False);
                Assert.That(BossHealth.TryApplyDamage(1), Is.False);
                Assert.That(_campaign.PlayerHealth.TryApplyDamage(1), Is.False);
                yield return null;
            }
            Assert.That(Films.Busy, Is.False);
            Assert.That(sawOpeningBlend && sawClosingBlend && sawBlackCut && sawWorldBlend, Is.True,
                "Actual playback must fade in/out, render black, then reveal the new world while protected. opening=" + sawOpeningBlend + " closing=" + sawClosingBlend + " black=" + sawBlackCut + " world=" + sawWorldBlend + " success=" + Films.Movies.LastPlaybackSucceeded + " timeout=" + Films.Movies.LastPlaybackTimedOut);
            Assert.That(Films.Movies.LastPlaybackSucceeded, Is.True);
            Assert.That(Films.Movies.CoverOpacity, Is.Zero);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.ActiveBoss.GetComponent<BishopMovement>().DisplayedPhase, Is.EqualTo(2));
        }

        [UnityTest] public IEnumerator RestartDuringTheDarkRevealCannotBringBackItsOverlayOrDamageGuards()
        {
            EnterPhaseTwo();
            yield return Until(() => Films.Movies.Busy);
            Films.Skip();
            yield return Until(() => Films.RevealingWorld && Films.Movies.CoverOpacity < .99f);
            _campaign.StartSeededRun(412220);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(Films.Busy, Is.False);
            Assert.That(Films.RevealingWorld, Is.False);
            Assert.That(Films.Movies.CoverOpacity, Is.Zero);
            Assert.That(Films.Movies.GetComponent<VideoPlayer>().targetTexture, Is.Null);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.PlayerHealth.TryApplyDamage(1), Is.True);
        }
    }
}
