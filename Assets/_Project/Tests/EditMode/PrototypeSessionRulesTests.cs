using NUnit.Framework;
using Whisper.Prototype;

namespace Whisper.Tests.EditMode
{
    public sealed class PrototypeSessionRulesTests
    {
        [TestCase(PrototypeState.Victory)]
        [TestCase(PrototypeState.Defeat)]
        public void PlayingSessionAcceptsFirstTerminalOutcome(PrototypeState requested)
        {
            var result = PrototypeSessionRules.ResolveFinalState(PrototypeState.Playing, requested);

            Assert.That(result, Is.EqualTo(requested));
        }

        [TestCase(PrototypeState.Victory, PrototypeState.Defeat)]
        [TestCase(PrototypeState.Defeat, PrototypeState.Victory)]
        public void CompletedSessionKeepsFirstOutcome(PrototypeState current, PrototypeState requested)
        {
            var result = PrototypeSessionRules.ResolveFinalState(current, requested);

            Assert.That(result, Is.EqualTo(current));
        }
    }
}
