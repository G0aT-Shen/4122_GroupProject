using System;
using NUnit.Framework;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class PresentationSequenceTests
    {
        [Test] public void CompletesOnceAndKeepsItsFinalState()
        {
            var sequence = new PresentationSequence(); sequence.Begin(.4f);
            Assert.That(sequence.Advance(.2f), Is.False);
            Assert.That(sequence.Progress, Is.EqualTo(.5f).Within(.0001));
            Assert.That(sequence.Advance(1), Is.True);
            Assert.That(sequence.Progress, Is.EqualTo(1));
            Assert.That(sequence.Advance(1), Is.False);
        }
        [Test] public void CancellationNeverBecomesACompletedTransaction()
        {
            var sequence = new PresentationSequence(); sequence.Begin(.45f);
            sequence.Advance(.1f); sequence.Cancel();
            Assert.That(sequence.Advance(10), Is.False);
            Assert.That(sequence.Progress, Is.LessThan(1));
            sequence.Begin(.2f);
            Assert.That(sequence.Progress, Is.Zero);
            sequence.Finish(); Assert.That(sequence.Progress, Is.EqualTo(1));
        }
        [Test] public void ZeroDurationIsAlreadyAtTheFinalLayout()
        {
            var sequence = new PresentationSequence(); sequence.Begin(0);
            Assert.That(sequence.Running, Is.False);
            Assert.That(sequence.Progress, Is.EqualTo(1));
        }
        [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidDurationsAreRejected(float duration)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PresentationSequence().Begin(duration));
        }
    }
}
