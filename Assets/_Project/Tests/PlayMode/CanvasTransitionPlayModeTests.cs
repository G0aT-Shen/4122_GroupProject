using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class CanvasTransitionPlayModeTests
    {
        private GameObject _owner;
        private bool _reduced;
        private float _timeScale;
        [SetUp] public void Setup()
        {
            _reduced = CombatEffects.ReducedMotion; _timeScale = Time.timeScale;
            CombatEffects.SetReducedMotion(false);
            _owner = new GameObject("Canvas transition test");
        }
        [TearDown] public void Cleanup()
        {
            Object.DestroyImmediate(_owner);
            CombatEffects.SetReducedMotion(_reduced); Time.timeScale = _timeScale;
        }
        [UnityTest] public IEnumerator PresentationCompletesWhileGameplayIsPaused()
        {
            Time.timeScale = 0;
            var motion = _owner.AddComponent<CanvasTransition>();
            int completed = 0; float last = -1;
            motion.Play(.03f, value => last = value, () => completed++);
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(last, Is.EqualTo(1)); Assert.That(completed, Is.EqualTo(1));
            Assert.That(Time.timeScale, Is.Zero, "Motion must not own global pause.");
        }
        [Test] public void CharacterSequenceCanKeepReadableTimingWithReducedMotion()
        {
            CombatEffects.SetReducedMotion(true);
            var motion = _owner.AddComponent<CanvasTransition>(); int completed = 0;
            motion.Play(3.4f, _ => { }, () => completed++, completeForReducedMotion: false);
            Assert.That(motion.Running, Is.True);
            motion.Tick(1); Assert.That(completed, Is.Zero);
            motion.Tick(3); motion.Complete(); Assert.That(completed, Is.EqualTo(1));
        }

        [Test] public void ReducedMotionAppliesFinalLayoutAndCallbackImmediately()
        {
            CombatEffects.SetReducedMotion(true);
            var motion = _owner.AddComponent<CanvasTransition>();
            int completed = 0; float value = 0;
            motion.Play(.45f, progress => value = progress, () => completed++);
            motion.Tick(10); motion.Complete();
            Assert.That(value, Is.EqualTo(1)); Assert.That(completed, Is.EqualTo(1));
        }
        [Test] public void TurningOnReducedMotionDuringPlaybackCompletesExactlyOnce()
        {
            var motion = _owner.AddComponent<CanvasTransition>(); int completed = 0;
            motion.Play(.45f, _ => { }, () => completed++);
            motion.Tick(.1f); CombatEffects.SetReducedMotion(true); motion.Tick(.01f); motion.Complete();
            Assert.That(completed, Is.EqualTo(1)); Assert.That(motion.Progress, Is.EqualTo(1));
        }
        [Test] public void DisableCancelsWithoutRunningAStaleCompletion()
        {
            var motion = _owner.AddComponent<CanvasTransition>(); int completed = 0;
            motion.Play(.45f, _ => { }, () => completed++);
            motion.enabled = false; motion.Tick(1);
            Assert.That(completed, Is.Zero); Assert.That(motion.Running, Is.False);
        }
        [Test] public void CompletionCanStartAnotherSequenceWithoutLosingItsCallback()
        {
            var motion = _owner.AddComponent<CanvasTransition>(); int completed = 0;
            motion.Play(.1f, _ => { }, () =>
            {
                completed++; motion.Play(.2f, _ => { }, () => completed++);
            });
            motion.Tick(.1f); Assert.That(completed, Is.EqualTo(1));
            Assert.That(motion.Running, Is.True);
            motion.Tick(.2f); motion.Complete(); Assert.That(completed, Is.EqualTo(2));
        }
        [Test] public void ReplacementDropsTheOldCallback()
        {
            var motion = _owner.AddComponent<CanvasTransition>(); int stale = 0, current = 0;
            motion.Play(.4f, _ => { }, () => stale++);
            motion.Play(.2f, _ => { }, () => current++); motion.Tick(.3f);
            Assert.That(stale, Is.Zero); Assert.That(current, Is.EqualTo(1));
        }
    }
}
