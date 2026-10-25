using System;
using NUnit.Framework;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class AssemblyTimelineTests
    {
        [Test] public void ToolWithdrawsBeforeHeroFlexesAndEndsAtRest()
        {
            Assert.That(AssemblyTimeline.HeroFrame(0), Is.Zero);
            Assert.That(AssemblyTimeline.HeroFrame(.3f), Is.EqualTo(2));
            Assert.That(AssemblyTimeline.HeroFrame(.5f), Is.EqualTo(3));
            Assert.That(AssemblyTimeline.DoctorFrame(.58f, 121), Is.EqualTo(120));
            Assert.That(AssemblyTimeline.HeroFrame(.7f), Is.EqualTo(5));
            Assert.That(AssemblyTimeline.HeroFrame(1), Is.EqualTo(7));
        }
        [Test] public void BothCutsVisitEachPoseOnceAndNeverRunOutOfBounds()
        {
            Assert.That(AssemblyTimeline.FirstDuration, Is.InRange(3, 4));
            Assert.That(AssemblyTimeline.RepeatDuration, Is.LessThan(AssemblyTimeline.FirstDuration));
            foreach (var duration in new[] { AssemblyTimeline.FirstDuration, AssemblyTimeline.RepeatDuration })
            {
                int prior = 0, changes = 0, doctor = 0;
                for (var i = 0; i <= 1000; i++)
                {
                    var p = (i / 1000f * duration) / duration;
                    var frame = AssemblyTimeline.HeroFrame(p);
                    Assert.That(frame, Is.InRange(prior, 7));
                    if (frame != prior) changes++;
                    prior = frame;
                    var next = AssemblyTimeline.DoctorFrame(p, 121);
                    Assert.That(next, Is.InRange(doctor, 120)); doctor = next;
                }
                Assert.That(changes, Is.EqualTo(7)); Assert.That(doctor, Is.EqualTo(120));
            }
        }
        [Test] public void SlightCameraPushSettlesBeforeToolWork()
        {
            Assert.That(AssemblyTimeline.CameraPush(0), Is.Zero);
            Assert.That(AssemblyTimeline.CameraPush(.18f), Is.EqualTo(1));
            Assert.That(AssemblyTimeline.CameraPush(1), Is.EqualTo(1));
        }
        [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void NonfiniteSamplingIsRejected(float progress)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => AssemblyTimeline.HeroFrame(progress));
            Assert.Throws<ArgumentOutOfRangeException>(() => AssemblyTimeline.DoctorFrame(progress, 121));
        }
        [Test] public void OvershootClampsAndInvalidDoctorCountIsRejected()
        {
            Assert.That(AssemblyTimeline.HeroFrame(-1), Is.Zero);
            Assert.That(AssemblyTimeline.HeroFrame(2), Is.EqualTo(7));
            Assert.That(AssemblyTimeline.DoctorFrame(2, 121), Is.EqualTo(120));
            Assert.Throws<ArgumentOutOfRangeException>(() => AssemblyTimeline.DoctorFrame(0, 1));
        }
    }
}
