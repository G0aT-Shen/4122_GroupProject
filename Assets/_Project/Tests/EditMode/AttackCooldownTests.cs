using NUnit.Framework;
using Whisper.Core;

namespace Whisper.Tests.EditMode
{
    public sealed class AttackCooldownTests
    {
        [Test]
        public void FirstAttackSucceedsEarlyRepeatFailsAndLaterAttackSucceeds()
        {
            var cooldown = new AttackCooldown(0.4f);

            Assert.That(cooldown.TryConsume(1f), Is.True);
            Assert.That(cooldown.TryConsume(1.2f), Is.False);
            Assert.That(cooldown.TryConsume(1.4f), Is.True);
        }
    }
}
