using NUnit.Framework;
using UnityEngine;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class SanStateTests
    {
        private GameObject _owner;

        [TearDown]
        public void TearDown()
        {
            if (_owner != null)
            {
                Object.DestroyImmediate(_owner);
            }
        }

        [Test]
        public void ChangesClampToBoundsAndPublishReasonAndValues()
        {
            var san = CreateSan();
            SanChange? last = null;
            var eventCount = 0;
            san.SanChanged += change =>
            {
                last = change;
                eventCount++;
            };

            san.Initialize(100, 120);
            Assert.That(san.Current, Is.EqualTo(100));
            Assert.That(last.Value.Reason, Is.EqualTo(SanChangeReason.Initialization));

            san.ChangeBy(-150, SanChangeReason.Environment);
            Assert.That(san.Current, Is.Zero);
            Assert.That(last.Value.Previous, Is.EqualTo(100));
            Assert.That(last.Value.Current, Is.Zero);
            Assert.That(last.Value.Maximum, Is.EqualTo(100));
            Assert.That(last.Value.Reason, Is.EqualTo(SanChangeReason.Environment));

            san.ChangeBy(-1, SanChangeReason.Environment);
            Assert.That(eventCount, Is.EqualTo(2), "A clamped no-op should not publish an event.");

            san.ChangeBy(200, SanChangeReason.Recovery);
            Assert.That(san.Current, Is.EqualTo(100));
            Assert.That(last.Value.Reason, Is.EqualTo(SanChangeReason.Recovery));
            Assert.That(eventCount, Is.EqualTo(3));
        }

        [Test]
        public void InvalidRangeAndExtremeDeltaStayWithinBounds()
        {
            var san = CreateSan();
            san.Initialize(0, -5);
            Assert.That(san.Maximum, Is.EqualTo(1));
            Assert.That(san.Current, Is.Zero);

            san.ChangeBy(int.MaxValue, SanChangeReason.Blessing);
            Assert.That(san.Current, Is.EqualTo(1));
            san.ChangeBy(int.MinValue, SanChangeReason.Environment);
            Assert.That(san.Current, Is.Zero);
        }

        [TestCase(39, false)]
        [TestCase(40, true)]
        [TestCase(41, true)]
        public void BossAdmissionUsesSanFortyBoundary(int value, bool expected)
        {
            var san = CreateSan();
            san.Initialize(100, value);
            Assert.That(BossSanGate.CanEnter(san), Is.EqualTo(expected));
        }

        [Test]
        public void DisplayModelTracksSanWithoutHealthEvents()
        {
            var san = CreateSan();
            san.Initialize(100, 50);
            using (var model = new SanDisplayModel(san))
            {
                var notifications = 0;
                model.Changed += () => notifications++;
                san.ChangeBy(-11, SanChangeReason.Environment);

                Assert.That(model.Current, Is.EqualTo(39));
                Assert.That(model.Maximum, Is.EqualTo(100));
                Assert.That(model.Percent, Is.EqualTo(39f));
                Assert.That(notifications, Is.EqualTo(1));
            }
        }

        [Test]
        public void BlessingCostsAreSeparateTransactionsAndLimbMaximumOnlyClampsCurrent()
        {
            var san = CreateSan();
            san.Initialize(100, 60);
            var transactions = new SanTransactions(san);
            var changes = new System.Collections.Generic.List<SanChange>();
            san.SanChanged += changes.Add;

            transactions.BlessingSelected(10);
            transactions.BlessingActivated(10);
            transactions.SetLimbAdjustedMaximum(35);
            Assert.That(san.Current, Is.EqualTo(35));
            Assert.That(san.Maximum, Is.EqualTo(35));
            Assert.That(changes[0].Source, Is.EqualTo(SanSource.BlessingSelection));
            Assert.That(changes[1].Source, Is.EqualTo(SanSource.BlessingActivation));
            Assert.That(changes[2].Source, Is.EqualTo(SanSource.LimbMaximum));
            Assert.That(changes[2].Reason, Is.EqualTo(SanChangeReason.MaximumChange));
            Assert.That(changes[2].Previous, Is.EqualTo(40));
            transactions.SetLimbAdjustedMaximum(80);
            Assert.That(san.Current, Is.EqualTo(35), "Increasing the cap must not heal the player.");
        }

        [Test]
        public void SourcesUseFrozenValuesAndFallbackStopsAtForty()
        {
            var san = CreateSan();
            san.Initialize(100, 50);
            var transactions = new SanTransactions(san);
            var changes = new System.Collections.Generic.List<SanChange>();
            san.SanChanged += changes.Add;

            transactions.EnemyHit(false);
            transactions.EnemyHit(true);
            transactions.Anomaly(5);
            Assert.That(san.Current, Is.EqualTo(38));
            transactions.FallbackToBossThreshold();
            Assert.That(san.Current, Is.EqualTo(40));
            Assert.That(changes[0].Source, Is.EqualTo(SanSource.EnemyHit));
            Assert.That(changes[1].Source, Is.EqualTo(SanSource.EliteHit));
            Assert.That(changes[2].Source, Is.EqualTo(SanSource.Anomaly));
            Assert.That(changes[3].Source, Is.EqualTo(SanSource.FallbackRecovery));
            transactions.FallbackToBossThreshold();
            Assert.That(changes.Count, Is.EqualTo(4));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => transactions.Anomaly(7));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => transactions.BlessingSelected(-1));
        }

        private SanState CreateSan()
        {
            _owner = new GameObject("San Test Owner");
            return _owner.AddComponent<SanState>();
        }
    }
}
