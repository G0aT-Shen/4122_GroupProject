using NUnit.Framework;
using UnityEngine;
using Whisper.Core;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class SanGameplayRulesTests
    {
        [TestCase(0, 0)] [TestCase(1, 1)] [TestCase(2, 1)] [TestCase(3, 2)]
        [TestCase(10, 7)] [TestCase(11, 7)] [TestCase(100, 70)] [TestCase(int.MaxValue, 1503238552)]
        public void CollapseLossRoundsUpAndKeepsOneWithoutOverflow(int amount, int remaining)
            => Assert.That(SanGameplayRules.ResourcesAfterCollapse(amount), Is.EqualTo(remaining));

        [Test]
        public void AnxietyExpandsAwarenessAndMadnessOnlyRarelyDeviatesAim()
        {
            Assert.That(SanGameplayRules.AlertRadiusMultiplier(75), Is.EqualTo(1));
            Assert.That(SanGameplayRules.AlertRadiusMultiplier(74), Is.EqualTo(1.1f));
            Assert.That(SanGameplayRules.AlertRadiusMultiplier(1), Is.EqualTo(1.1f));
            foreach (var san in new[] { 0, 25, 49, 74, 100 })
                Assert.That(SanGameplayRules.DeviateAttack(Vector2.right, san, 0, 0), Is.EqualTo(Vector2.right));
            Assert.That(SanGameplayRules.DeviateAttack(Vector2.right, 24, .02, 0), Is.EqualTo(Vector2.right));
            var left = SanGameplayRules.DeviateAttack(Vector2.right, 24, .019, 0);
            var right = SanGameplayRules.DeviateAttack(Vector2.right, 1, 0, 1);
            Assert.That(Vector2.Angle(left, Vector2.right), Is.EqualTo(8).Within(.001));
            Assert.That(left.y, Is.LessThan(0)); Assert.That(right.y, Is.GreaterThan(0));
            Assert.That(left.magnitude, Is.EqualTo(1).Within(.00001));
        }

        [Test]
        public void HintInterferencePreservesInputKeyAndRespectsReducedDisturbance()
        {
            const string hint = "E · 靠近房间地点按键调查遗留的记录";
            var masked = SanFeedbackModel.ObscureHint(hint, 49, SanEffectIntensity.Medium, false);
            Assert.That(masked, Does.StartWith("E · ")); Assert.That(masked, Does.Contain("░"));
            Assert.That(SanFeedbackModel.ObscureHint(hint, 50, SanEffectIntensity.Medium, false), Is.EqualTo(hint));
            foreach (var intensity in new[] { SanEffectIntensity.Low, SanEffectIntensity.Off })
                Assert.That(SanFeedbackModel.ObscureHint(hint, 1, intensity, false), Is.EqualTo(hint));
            Assert.That(SanFeedbackModel.ObscureHint(hint, 1, SanEffectIntensity.Medium, true), Is.EqualTo(hint));
        }

        [Test]
        public void CollapseLossRetriesItsSnapshotWithoutTaxingLaterRewardsOrPermanentCurrency()
        {
            var store = new MemoryStore(); var service = new NarrativeProgressService(store);
            Assert.That(service.BeginRun("old"), Is.True);
            Assert.That(service.RecordDeepResidue(5, "old-boss"), Is.True);
            Assert.That(service.EndRun(NarrativeRunEndReason.Interrupted), Is.True);
            Assert.That(service.BeginRun("current"), Is.True);
            Assert.That(service.RecordDeepResidue(3, "first-elite"), Is.True);
            var loss = 3 - SanGameplayRules.ResourcesAfterCollapse(3);
            store.Fail = true;
            Assert.That(service.ApplySanCollapseLoss(loss), Is.False);
            Assert.That(service.State.ActiveRunDeepResidue, Is.EqualTo(3));
            store.Fail = false;
            Assert.That(service.RecordDeepResidue(3, "later-elite"), Is.True);
            Assert.That(service.ApplySanCollapseLoss(loss), Is.True);
            Assert.That(service.State.ActiveRunDeepResidue, Is.EqualTo(5), "The later +3 is outside the earlier loss snapshot.");
            Assert.That(service.State.DeepResidue, Is.EqualTo(5), "Permanent currency is never part of a collapse.");
            Assert.That(service.RecordDeepResidue(3, "first-elite"), Is.False, "Loss must not clear one-time reward receipts.");
            Assert.That(service.ApplySanCollapseLoss(1, "old"), Is.False);
            Assert.That(service.EndRun(NarrativeRunEndReason.Interrupted), Is.True);
            Assert.That(service.State.DeepResidue, Is.EqualTo(10));
        }

        private sealed class MemoryStore : INarrativeProgressStore
        {
            private NarrativeProgress _state = new NarrativeProgress();
            public bool Fail;
            public NarrativeProgress Load() => _state;
            public bool TrySave(NarrativeProgress progress, out string error)
            { error = Fail ? "test save failure" : ""; if (Fail) return false; _state = progress; return true; }
        }
    }
}
