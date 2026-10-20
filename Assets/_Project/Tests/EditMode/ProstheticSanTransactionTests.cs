using NUnit.Framework;
using UnityEngine;
using Whisper.Core;

namespace Whisper.Tests.EditMode
{
    public sealed class ProstheticSanTransactionTests
    {
        private GameObject _owner;
        [TearDown] public void Cleanup() { if (_owner != null) Object.DestroyImmediate(_owner); }

        [Test]
        public void HeartResistanceAccumulatesFractionsAcrossDistinctAttackerTransactions()
        {
            _owner = new GameObject("Heart resistance"); var san = _owner.AddComponent<SanState>();
            san.Initialize(80, 80); san.SetEnvironmentLossMultiplier(.8f);
            for (var i = 0; i < 5; i++) new SanTransactions(san).EnemyHit(false);
            Assert.That(san.Current, Is.EqualTo(72), "Five ordinary hits must total 8 San, not independently rounded 5 or 10");
            new SanTransactions(san).EnemyHit(true); Assert.That(san.Current, Is.EqualTo(68));
        }

        [Test]
        public void ExplicitBlessingPricesRecoveryAndMaximumCostsAreNeverDiscounted()
        {
            _owner = new GameObject("Heart costs"); var san = _owner.AddComponent<SanState>();
            san.Initialize(80, 80); san.SetEnvironmentLossMultiplier(.8f);
            var transactions = new SanTransactions(san);
            transactions.BlessingSelected(10); transactions.BlessingActivated(10);
            Assert.That(san.Current, Is.EqualTo(60));
            transactions.BlessingRecovery(6); Assert.That(san.Current, Is.EqualTo(66));
            transactions.SetLimbAdjustedMaximum(60); Assert.That(san.Current, Is.EqualTo(60));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => san.ApplyEnvironmentLoss(10, SanSource.BlessingSelection));
        }

        [Test]
        public void EnvironmentalTicksConserveTwentyPercentAndUnbindClearsFractionalState()
        {
            _owner = new GameObject("Heart environment"); var san = _owner.AddComponent<SanState>();
            san.Initialize(80, 80); san.SetEnvironmentLossMultiplier(.8f);
            var transactions = new SanTransactions(san);
            for (var i = 0; i < 5; i++) transactions.DomainTick();
            Assert.That(san.Current, Is.EqualTo(76));
            transactions.Anomaly(15); Assert.That(san.Current, Is.EqualTo(64));
            transactions.EnemyHit(false);
            san.SetEnvironmentLossMultiplier(1); transactions.EnemyHit(false);
            Assert.That(san.Current, Is.EqualTo(61));
            san.Initialize(80, 80); Assert.That(san.Current, Is.EqualTo(80));
        }

        [Test]
        public void HealthMultiplierPreservesBaseAndFractionWithoutRevivingOrCompounding()
        {
            _owner = new GameObject("Heart health"); var health = _owner.AddComponent<Health>(); health.Initialize(20);
            health.SetMaximumMultiplier(1.2f); health.SetMaximumMultiplier(1.2f);
            Assert.That(health.Max, Is.EqualTo(24)); Assert.That(health.BaseMaximum, Is.EqualTo(20));
            health.ApplyDamage(12); health.SetMaximumMultiplier(1);
            Assert.That(health.ExactCurrent, Is.EqualTo(10).Within(.001f));
            health.ApplyDamage(100); health.SetMaximumMultiplier(1.2f);
            Assert.That(health.IsDead, Is.True); Assert.That(health.Current, Is.Zero);
        }
    }
}
