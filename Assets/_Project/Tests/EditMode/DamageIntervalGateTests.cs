using NUnit.Framework;
using Whisper.Core;

namespace Whisper.Tests.EditMode
{
    public sealed class DamageIntervalGateTests
    {
        [Test]
        public void FirstHitSucceedsAndFurtherHitsWaitForInterval()
        {
            var gate = new DamageIntervalGate(0.75f);

            Assert.That(gate.TryPass(2f), Is.True);
            Assert.That(gate.TryPass(2.5f), Is.False);
            Assert.That(gate.TryPass(2.75f), Is.True);
        }
    }
}
