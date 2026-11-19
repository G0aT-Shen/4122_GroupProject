using System;
using NUnit.Framework;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class ActionPack04SamplingTests
    {
        private static ActionPack04Library.ClipSpec Spec() => new()
        { count = 121, fps = 24, startFrame = 32, contactFrame = 46, activeEndFrame = 94, endFrame = 108 };

        [TestCase(.16f, .11f, .2f)]
        [TestCase(.08f, .055f, .1f)]
        public void ContactAndActiveEndFollowCombatWindowsRatherThanSourceSeconds(float windup, float active, float recovery)
        {
            var spec = Spec();
            Assert.That(ActionPack04Sampling.AttackFrame(spec, 0, windup, active, recovery), Is.EqualTo(32));
            Assert.That(ActionPack04Sampling.AttackFrame(spec, windup, windup, active, recovery), Is.EqualTo(46));
            Assert.That(ActionPack04Sampling.AttackFrame(spec, windup + active, windup, active, recovery), Is.EqualTo(94));
            Assert.That(ActionPack04Sampling.AttackFrame(spec, windup + active + recovery, windup, active, recovery), Is.EqualTo(108));
        }
        [Test] public void LargeElapsedTimeClampsAtTheSettledPose()
        {
            Assert.That(ActionPack04Sampling.AttackFrame(Spec(), float.MaxValue, .16f, .11f, .2f), Is.EqualTo(108));
        }
        [Test] public void SamplingIsMonotonicAcrossAllThreePhases()
        {
            var previous = 32;
            for (int i = 0; i <= 100; i++)
            {
                var frame = ActionPack04Sampling.AttackFrame(Spec(), i * .005f, .16f, .11f, .2f);
                Assert.That(frame, Is.InRange(previous, 108)); previous = frame;
            }
        }
        [Test] public void TimedInteractionPreservesTheExistingShortPresentationDuration()
        {
            var spec = new ActionPack04Library.ClipSpec { count = 121, fps = 24, endFrame = 120, playbackDuration = .4f };
            Assert.That(ActionPack04Sampling.Duration(spec), Is.EqualTo(.4f));
            Assert.That(ActionPack04Sampling.TimedFrame(spec, .2f), Is.EqualTo(60));
            Assert.That(ActionPack04Sampling.TimedFrame(spec, .399f), Is.EqualTo(120));
            Assert.That(ActionPack04Sampling.TimedFrame(spec, 10), Is.EqualTo(120));
        }
        [Test] public void LegacyDeliveryKeepsItsSourceFpsWhenNoDurationOverrideExists()
        {
            var spec = new ActionPack04Library.ClipSpec { count = 8, fps = 20 };
            Assert.That(ActionPack04Sampling.TimedFrame(spec, .05f), Is.EqualTo(1));
            Assert.That(ActionPack04Sampling.TimedFrame(spec, .35f), Is.EqualTo(7));
        }
        [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidClockValuesCannotSelectAnArbitraryFrame(float elapsed)
            => Assert.Throws<ArgumentOutOfRangeException>(() => ActionPack04Sampling.AttackFrame(Spec(), elapsed, .16f, .11f, .2f));
    }
}
