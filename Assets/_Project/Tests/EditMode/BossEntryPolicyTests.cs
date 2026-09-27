using NUnit.Framework;
using Whisper.Combat;

namespace Whisper.Tests.EditMode
{
    public sealed class BossEntryPolicyTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void EarlyRoomsHideBossWithoutReadingSan(int clearedRooms)
        {
            var reads = 0;
            var decision = BossEntryPolicy.Capture(clearedRooms, () =>
            {
                reads++;
                return 100;
            });

            Assert.That(decision.CanEnter, Is.False);
            Assert.That(decision.SanAtOpen, Is.Null);
            Assert.That(reads, Is.Zero);
        }

        [TestCase(3, 39, false)]
        [TestCase(3, 40, true)]
        [TestCase(3, 41, true)]
        [TestCase(4, 39, false)]
        public void EligibleRoomsUseInclusiveSanThreshold(int clearedRooms, int san, bool expected)
        {
            var decision = BossEntryPolicy.Capture(clearedRooms, () => san);

            Assert.That(decision.ClearedRooms, Is.EqualTo(clearedRooms));
            Assert.That(decision.SanAtOpen, Is.EqualTo(san));
            Assert.That(decision.CanEnter, Is.EqualTo(expected));
        }

        [Test]
        public void DecisionStaysStableUntilNextCapture()
        {
            var san = 40;
            var first = BossEntryPolicy.Capture(3, () => san);
            san = 39;

            Assert.That(first.CanEnter, Is.True);
            Assert.That(first.SanAtOpen, Is.EqualTo(40));
            Assert.That(BossEntryPolicy.Capture(4, () => san).CanEnter, Is.False);
        }
    }
}
