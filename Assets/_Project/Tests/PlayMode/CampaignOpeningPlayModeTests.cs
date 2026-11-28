using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Video;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class CampaignOpeningPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private bool _enabled, _menu, _film;
        private string _previousPath, _directory, _profile, _saved;
        private NarrativeProgress _initialProgress;
        private InputSettings.BackgroundBehavior _background;
        private CampaignOpeningSequence Opening => _campaign.StartMenu.Opening;
        private PlayerController Controller => _campaign.PlayerObject.GetComponent<PlayerController>();

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _enabled = NarrativeRuntimeOptions.Enabled;
            _menu = NarrativeRuntimeOptions.ShowStartMenu;
            _film = NarrativeRuntimeOptions.ShowOpeningFilm;
            _previousPath = NarrativeRuntimeOptions.ProfilePathOverride;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperOpeningTests", Guid.NewGuid().ToString("N"));
            _profile = Path.Combine(_directory, "progress.json");
            NarrativeRuntimeOptions.Enabled = NarrativeRuntimeOptions.ShowStartMenu = NarrativeRuntimeOptions.ShowOpeningFilm = true;
            NarrativeRuntimeOptions.ProfilePathOverride = _profile;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Time.timeScale = 1;
            var load = SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return Until(() => load.isDone, 30);
            yield return Until(() =>
            {
                _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
                return _campaign?.StartMenu?.Opening != null;
            }, 12);
            _saved = File.Exists(_profile) ? File.ReadAllText(_profile) : "";
            _initialProgress = _campaign.Narrative.Progress.State;
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            var scene = _campaign == null ? default : _campaign.gameObject.scene;
            if (scene.IsValid() && scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Opening test cleanup"));
                var unload = SceneManager.UnloadSceneAsync(scene);
                if (unload != null) yield return Until(() => unload.isDone, 20);
            }
            NarrativeRuntimeOptions.Enabled = _enabled;
            NarrativeRuntimeOptions.ShowStartMenu = _menu;
            NarrativeRuntimeOptions.ShowOpeningFilm = _film;
            NarrativeRuntimeOptions.ProfilePathOverride = _previousPath;
            InputSystem.settings.backgroundBehavior = _background;
            Time.timeScale = 1;
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [UnityTest]
        public IEnumerator FilmPlaysAtPausedGameTimeWithoutMixingHomeAudioOrChangingProgress()
        {
            yield return Until(() => Opening.Phase == CampaignOpeningSequence.Stage.Film && Opening.Player.time > .3, 18);
            Assert.That(Opening.LastError, Is.Null);
            Assert.That(Opening.Player.isPlaying, Is.True);
            Assert.That(Opening.Player.frame, Is.GreaterThan(0));
            Assert.That(Opening.Player.audioOutputMode, Is.EqualTo(VideoAudioOutputMode.AudioSource));
            Assert.That(Opening.Player.GetTargetAudioSource(0), Is.SameAs(Opening.FilmAudio));
            Assert.That(_campaign.StartMenu.IsOpen, Is.False);
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.False);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.Music.ActiveSource.volume, Is.Zero);
            Assert.That(_campaign.Soundscape.SeaSource.volume, Is.Zero);
            AssertProgressUntouched();
        }

        [UnityTest]
        public IEnumerator SkipThenStartPlaysOriginalObjectiveBeforeReleasingThePreparedHome()
        {
            Opening.SkipToMenu();
            yield return Until(() => Opening.Phase == CampaignOpeningSequence.Stage.Menu, 15);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(_campaign.StartMenu.IsOpen, Is.True);
            Assert.That(_campaign.Narrative.Progress.State.OpeningFilmSeen, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.False);
            AssertProgressUntouched();
            var home = _campaign.Narrative.Home;
            _campaign.StartMenu.StartButton.onClick.Invoke();
            _campaign.StartMenu.StartButton.onClick.Invoke();
            Assert.That(Opening.Phase, Is.EqualTo(CampaignOpeningSequence.Stage.Objective));
            Assert.That(_campaign.StartMenu.IsOpen, Is.False);
            Assert.That(Controller.ControlsEnabled, Is.False);
            yield return Until(() => Opening.Player.isPlaying && Opening.Player.time > CampaignOpeningSequence.MenuGateSeconds + .2, 15);
            Assert.That(Opening.LastError, Is.Null);
            Assert.That(Time.timeScale, Is.Zero);
            yield return Until(() => Opening.Phase == CampaignOpeningSequence.Stage.Complete, 18);
            Assert.That(_campaign.Narrative.Home, Is.SameAs(home));
            Assert.That(_campaign.InHome, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.True);
            Assert.That(_campaign.PlayerInput.GameplayActive, Is.True);
            Assert.That(_campaign.PresentationMenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(Opening.Player.targetTexture, Is.Null);
            Assert.That(Opening.FilmAudio.isPlaying, Is.False);
            Assert.That(_campaign.Narrative.Progress.State.OpeningObjectiveSeen, Is.True);
            AssertProgressUntouched();

            var reload = SceneManager.LoadSceneAsync(_campaign.gameObject.scene.path);
            yield return Until(() => reload.isDone, 30);
            yield return Until(() =>
            {
                _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
                return _campaign?.StartMenu != null;
            }, 12);
            Assert.That(_campaign.StartMenu.Opening, Is.Null, "Returning to the same save must show the menu directly.");
            Assert.That(_campaign.StartMenu.IsOpen, Is.True);

            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "another-new-save.json");
            var another = SceneManager.LoadSceneAsync(_campaign.gameObject.scene.path);
            yield return Until(() => another.isDone, 30);
            yield return Until(() =>
            {
                _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
                return _campaign?.StartMenu?.Opening != null;
            }, 12);
            Assert.That(_campaign.Narrative.Progress.State.OpeningFilmSeen, Is.False, "A different new save owns its own viewing receipt.");
        }

        [UnityTest]
        public IEnumerator NaturalBlackTailGateWaitsForStartInsteadOfPlayingTheObjective()
        {
            yield return Until(() => Opening.Phase == CampaignOpeningSequence.Stage.Film && Opening.Player.time > .2, 18);
            Opening.Player.time = CampaignOpeningSequence.MenuGateSeconds - .7;
            yield return Until(() => Opening.Phase == CampaignOpeningSequence.Stage.MenuFade, 8);
            var menuGateAt = Time.realtimeSinceStartup;
            Assert.That(_campaign.StartMenu.IsOpen, Is.False, "Hold on black before the menu starts fading in.");
            yield return new WaitForSecondsRealtime(.5f);
            Assert.That(_campaign.StartMenu.IsOpen, Is.False);
            yield return Until(() => Opening.Phase == CampaignOpeningSequence.Stage.Menu, 12);
            Assert.That(Time.realtimeSinceStartup - menuGateAt, Is.GreaterThanOrEqualTo(3.9f), "The black hold and menu fade need their full four seconds.");
            var pausedAt = Opening.Player.time;
            yield return new WaitForSecondsRealtime(.4f);
            Assert.That(Opening.Player.isPlaying, Is.False);
            Assert.That(Opening.Player.time, Is.EqualTo(pausedAt).Within(.05));
            Assert.That(pausedAt, Is.InRange(CampaignOpeningSequence.MenuGateSeconds - .1, CampaignOpeningSequence.MenuGateSeconds + .5));
            Assert.That(_campaign.StartMenu.IsOpen, Is.True);
            Assert.That(_campaign.PresentationMenuOpen, Is.True);
            Assert.That(Controller.ControlsEnabled, Is.False);
            AssertProgressUntouched();
        }

        private void AssertProgressUntouched()
        {
            Assert.That(_campaign.Graph, Is.Null);
            Assert.That(_campaign.Narrative.Progress.State.ActiveRunId, Is.Empty);
            var state = _campaign.Narrative.Progress.State;
            Assert.That(state.Archives, Is.EquivalentTo(_initialProgress.Archives));
            Assert.That(state.SettledRunIds, Is.EquivalentTo(_initialProgress.SettledRunIds));
            Assert.That(state.OraclePages, Is.EqualTo(_initialProgress.OraclePages));
            Assert.That(state.DeepResidue, Is.EqualTo(_initialProgress.DeepResidue));
            Assert.That(state.DeathCount, Is.EqualTo(_initialProgress.DeathCount));
            if (!state.OpeningFilmSeen)
                Assert.That(File.Exists(_profile) ? File.ReadAllText(_profile) : "", Is.EqualTo(_saved));
        }

        private IEnumerator Until(Func<bool> condition, float seconds, [System.Runtime.CompilerServices.CallerLineNumber] int line = 0)
        {
            var until = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < until) yield return null;
            if (condition()) yield break;
            var opening = _campaign == null ? null : _campaign.StartMenu?.Opening;
            var video = opening == null ? null : opening.Player;
            var playback = video == null ? "destroyed" : $"time={video.time}, frame={video.frame}, prepared={video.isPrepared}, playing={video.isPlaying}, clock={video.timeUpdateMode}, speed={video.playbackSpeed}";
            Assert.Fail($"Opening wait at line {line} timed out; phase={(opening == null ? "none" : opening.Phase.ToString())}, {playback}, error={opening?.LastError}, focused={Application.isFocused}, background={Application.runInBackground}, capture={Time.captureDeltaTime}, audioPaused={AudioListener.pause}, dsp={AudioSettings.dspTime}.");
        }
    }
}
