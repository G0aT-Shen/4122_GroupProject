using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class MovementFerryPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private CampaignNarrativeBridge _bridge;
        private string _directory, _oldPath;
        private bool _oldEnabled;
        [UnitySetUp] public IEnumerator Setup()
        {
            _oldEnabled = NarrativeRuntimeOptions.Enabled; _oldPath = NarrativeRuntimeOptions.ProfilePathOverride;
            _directory = Path.Combine(Path.GetTempPath(), "WhisperMovementFerryTests", Guid.NewGuid().ToString("N"));
            NarrativeRuntimeOptions.Enabled = true;
            NarrativeRuntimeOptions.ProfilePathOverride = Path.Combine(_directory, "progress.json");
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null; yield return null;
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            _bridge = _campaign.Narrative;
            Assert.That(_bridge.Movies, Is.Not.Null);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            _bridge?.CancelMovies();
            Time.timeScale = 1;
            var scene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Movement ferry cleanup"));
            yield return SceneManager.UnloadSceneAsync(scene);
            NarrativeRuntimeOptions.Enabled = _oldEnabled; NarrativeRuntimeOptions.ProfilePathOverride = _oldPath;
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
            Time.timeScale = 1;
        }
        [Test] public void AuthoredDirectionsHaveFootPivotsAndPreserveCardinalDashFallback()
        {
            foreach (var vector in new[] { new Vector2(1,1), new Vector2(-1,1), new Vector2(-1,-1), new Vector2(1,-1) })
            {
                Assert.That(MovementAnimationLibrary.TryGet("dash", vector, out var clip), Is.True);
                Assert.That(clip.Frames.Length, Is.EqualTo(12));
                Assert.That(clip.Frame(.21f, .21f), Is.EqualTo(11));
                foreach (var sprite in clip.Frames)
                { Assert.That(sprite.pivot, Is.EqualTo(new Vector2(128,28))); Assert.That(sprite.pixelsPerUnit, Is.EqualTo(48)); }
            }
            foreach (var vector in new[] { Vector2.up, Vector2.right, Vector2.down, Vector2.left })
                Assert.That(MovementAnimationLibrary.TryGet("dash", vector, out _), Is.False);
            Assert.That(MovementAnimationLibrary.TryGet("run", Vector2.down, out _), Is.False, "Down run retains the original CA01 fallback.");
            foreach (var vector in new[] { new Vector2(-1,-1), new Vector2(1,1), new Vector2(1,-1), new Vector2(-1,1) })
            {
                Assert.That(MovementAnimationLibrary.TryGet("run", vector, out var clip), Is.True);
                Assert.That(clip.Frame(clip.Duration), Is.Zero);
            }
        }
        [UnityTest] public IEnumerator CombinedDeathCommitsDuringTheBlackJoinAndRisesOnlyOnce()
        {
            int commits = 0;
            yield return _bridge.Movies.Play("c10_death_home", () =>
            {
                Assert.That(_bridge.Movies.Opaque, Is.True);
                var movieTime = _bridge.Movies.GetComponent<UnityEngine.Video.VideoPlayer>().time;
                Assert.That(movieTime, Is.InRange(1.5, 1.9));
                commits++;
            });
            Assert.That(commits, Is.EqualTo(1));
            Assert.That(_bridge.Movies.LastPlaybackSucceeded, Is.True);
        }
        [UnityTest] public IEnumerator MapHomecomingSettlesOnceAndReturnsControlWithoutVideo()
        {
            _campaign.StartSeededRun(412209);
            var runId = _bridge.Progress.State.ActiveRunId;
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            _bridge.RequestReturnHome();
            _bridge.RequestReturnHome();
            yield return Until(() => _bridge.InHome, 5);
            Assert.That(_bridge.MovieSequenceActive, Is.True);
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.False);
            Assert.That(_bridge.Movies.GetComponentsInChildren<UnityEngine.UI.RawImage>(true)
                .Any(x => x.isActiveAndEnabled), Is.False);
            yield return Until(() => !_bridge.MovieSequenceActive, 5);
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(x => x == runId), Is.EqualTo(1));
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            Assert.That(_campaign.RoomCamera.orthographicSize, Is.GreaterThan(10));
            Assert.That(_campaign.Soundscape.VoiceSource.isPlaying, Is.False);
        }
        [UnityTest] public IEnumerator CancelledMapTransitionCannotCommitAWorldChange()
        {
            int commits = 0;
            var routine = _bridge.StartCoroutine(_bridge.Movies.ChangeWorld(() => commits++));
            yield return null;
            _bridge.Movies.Cancel();
            yield return routine;
            Assert.That(commits, Is.Zero);
            Assert.That(_bridge.Movies.Busy, Is.False);
            Assert.That(_bridge.Movies.Opaque, Is.False);
        }
        [UnityTest] public IEnumerator DialogueTailHoldsCaptionAndCanBeSkipped()
        {
            var routine = _bridge.StartCoroutine(_bridge.Movies.Play("t02_room_tide", holdLast: true, duration: .2f,
                speaker: "鸦", dialogue: "等待这句话说完。", minimumDuration: 20));
            yield return Until(() => _bridge.Movies.LastPlaybackSucceeded && _bridge.Movies.Busy &&
                !_bridge.Movies.GetComponent<UnityEngine.Video.VideoPlayer>().isPlaying, 10);
            Assert.That(_bridge.Movies.Busy, Is.True);
            Assert.That(_bridge.Movies.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)
                .Any(t => !string.IsNullOrEmpty(t.text) && t.text.Contains("等待这句话")), Is.True);
            _bridge.Movies.Skip(); yield return routine;
            Assert.That(_bridge.Movies.LastPlaybackSkipped, Is.True);
            Assert.That(_bridge.Movies.Busy, Is.False);
        }
        [UnityTest] public IEnumerator NaturalAndSkippedCoveredCommitsAreOpaqueAndExactlyOnce()
        {
            int count = 0;
            Action commit = () => { Assert.That(_bridge.Movies.Opaque, Is.True); count++; };
            yield return _bridge.Movies.Play("t02_room_tide", commit, duration: .7f);
            Assert.That(count, Is.EqualTo(1));
            Assert.That(_bridge.Movies.LastPlaybackSucceeded, Is.True);
            var routine = _bridge.StartCoroutine(_bridge.Movies.Play("t02_room_tide", commit));
            yield return null; _bridge.Movies.Skip(); _bridge.Movies.Skip();
            yield return routine;
            Assert.That(count, Is.EqualTo(2));
            Assert.That(_bridge.Movies.LastPlaybackSkipped, Is.True);
            Assert.That(_bridge.Movies.LastPlaybackSucceeded, Is.False);
            Assert.That(_bridge.Movies.Busy, Is.False);
        }
        [UnityTest] public IEnumerator InvestigationCompletionSkipAndCancellationOwnOneReveal()
        {
            int reveals = 0;
            Assert.That(_bridge.PresentInvestigation(() => reveals++), Is.True);
            Assert.That(_bridge.PresentInvestigation(() => reveals++), Is.False);
            yield return Until(() => !_bridge.MovieSequenceActive, 15);
            Assert.That(reveals, Is.EqualTo(1));
            Assert.That(_bridge.Movies.LastPlaybackSucceeded, Is.True);
            Assert.That(_bridge.PresentInvestigation(() => reveals++), Is.True);
            yield return null; _bridge.Movies.Skip();
            yield return Until(() => !_bridge.MovieSequenceActive, 5);
            Assert.That(reveals, Is.EqualTo(2));
            Assert.That(_bridge.PresentInvestigation(() => reveals++), Is.True);
            yield return null; _bridge.CancelMovies(); yield return null;
            Assert.That(reveals, Is.EqualTo(2));
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
            Assert.That(_bridge.PresentInvestigation(() => reveals++), Is.True);
            yield return null; _bridge.ReturnHome(); yield return null;
            Assert.That(reveals, Is.EqualTo(2), "World changes cancel stale archive callbacks.");
            Assert.That(_bridge.MovieSequenceActive, Is.False);
        }
        [UnityTest] public IEnumerator StudyActuallyDelaysArchiveUntilSkipAndNeverOpensTwice()
        {
            _bridge.Facilities.Open("study");
            Assert.That(_bridge.Presenter.MenuOpen, Is.False);
            Assert.That(_bridge.Progress.HasArchive(NarrativeCatalog.ClocktowerSketch), Is.True);
            yield return null; _bridge.Movies.Skip();
            yield return Until(() => !_bridge.MovieSequenceActive, 5);
            Assert.That(_bridge.Presenter.MenuOpen, Is.True);
            Assert.That(_bridge.InvestigationPanelsOpened, Is.EqualTo(1));
            _bridge.Movies.Skip(); yield return null;
            Assert.That(_bridge.InvestigationPanelsOpened, Is.EqualTo(1));
        }

        [UnityTest] public IEnumerator RunClueOpensItsArchiveWithoutTheStudyMovie()
        {
            const int seed = 412209;
            _campaign.StartSeededRun(seed);
            Assert.That(_bridge.InHome, Is.False);
            var rest = RoomGraphGenerator.Generate(seed).Nodes.First(node => node.Kind == RoomKind.Rest);
            var enterRoom = typeof(DrownedPortCampaign).GetMethod("EnterRoom",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            enterRoom.Invoke(_campaign, new object[] { rest.Id });
            yield return null;
            Assert.That(_bridge.HasRoomClue, Is.True);
            _campaign.PlayerObject.transform.position = _bridge.CluePosition;
            Assert.That(_bridge.TryRoomClueInteraction(), Is.True);
            Assert.That(_bridge.Progress.HasArchive("evidence_medical_notes"), Is.True);
            Assert.That(_bridge.Presenter.Archives.IsOpen, Is.True);
            Assert.That(_bridge.MovieSequenceActive, Is.False);
            Assert.That(_bridge.Movies.Busy, Is.False);
        }
        private static IEnumerator Until(Func<bool> predicate, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(predicate(), Is.True, "Movement movie sequence exceeded realtime timeout.");
        }
        [UnityTest] public IEnumerator EscapeSkipsTheMovieAndStillCommitsTheSelectedDestination()
        {
            _campaign.DebugPrepareBossBoundary(40);
            var target = _campaign.RoomChoices.First(id => id != RoomGraph.BossId);
            yield return null; yield return null;
            Assert.That(_campaign.RequestTravelTo(target), Is.True, "The selected room must start its movie transition.");
            Assert.That(_campaign.RequestTravelTo(target), Is.False);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
                yield return null; yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Until(() => !_bridge.MovieSequenceActive, 6);
                Assert.That(_campaign.CurrentNodeId, Is.EqualTo(target));
                Assert.That(_bridge.Movies.CoveredCommitCount, Is.EqualTo(1));
                Assert.That(_campaign.RoomChoiceOpen, Is.False);
                Assert.That(_bridge.Movies.LastPlaybackSkipped, Is.True, "The synthetic Escape press must reach the active movie player.");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }
        [UnityTest] public IEnumerator DeathHomeAndRiseSkipSettleTheRunOnceAndRestoreControls()
        {
            Assert.That(_campaign.StartNextDeparture(), Is.True);
            var runId = _bridge.Progress.State.ActiveRunId;
            Assert.That(runId, Is.Not.Empty);
            _campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            Assert.That(_campaign.PlayerHealth.IsDead, Is.True);
            _bridge.RequestReturnHome(); _bridge.RequestReturnHome();
            var deadline = Time.realtimeSinceStartup + 10;
            while (_bridge.MovieSequenceActive && Time.realtimeSinceStartup < deadline)
            { _bridge.Movies.Skip(); yield return null; }
            Assert.That(_bridge.MovieSequenceActive, Is.False);
            Assert.That(_bridge.InHome, Is.True);
            Assert.That(_bridge.Progress.State.SettledRunIds.Count(id => id == runId), Is.EqualTo(1));
            Assert.That(_bridge.Progress.State.ActiveRunId, Is.Empty);
            Assert.That(_bridge.Movies.CoveredCommitCount, Is.EqualTo(1));
            Assert.That(_campaign.PlayerHealth.IsDead, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            Assert.That(_campaign.PlayerObject.GetComponent<PlayerController>().ControlsEnabled, Is.True);
        }
        [UnityTest] public IEnumerator CancellingAndDestroyingAContinuationReleaseBothMovieTextures()
        {
            Func<int> textures = () => Resources.FindObjectsOfTypeAll<RenderTexture>().Count(t => t.name.StartsWith("Movement movie texture "));
            int baseline = textures();
            var owner = new GameObject("Movie lifetime test");
            var movie = owner.AddComponent<MovementMoviePlayer>();
            try
            {
                movie.Cover(true);
                movie.HoldForConversation();
                Assert.That(movie.GetComponentInChildren<Canvas>(true).gameObject.activeSelf, Is.False,
                    "Skipping before a valid frame must not leave a black movie Canvas above the menu.");
                yield return movie.Play("t02_room_tide", holdLast: true, duration: .2f);
                Assert.That(textures(), Is.EqualTo(baseline+1));
                _bridge.StartCoroutine(movie.Play("c02_investigate"));
                yield return null; movie.Cancel(); yield return null; yield return null;
                Assert.That(textures(), Is.EqualTo(baseline));
                yield return movie.Play("t02_room_tide", holdLast: true, duration: .2f);
                _bridge.StartCoroutine(movie.Play("c02_investigate"));
                UnityEngine.Object.Destroy(owner); yield return null; yield return null;
                Assert.That(textures(), Is.EqualTo(baseline));
                LogAssert.NoUnexpectedReceived();
            }
            finally { if (owner != null) UnityEngine.Object.Destroy(owner); }
        }
    }
}
