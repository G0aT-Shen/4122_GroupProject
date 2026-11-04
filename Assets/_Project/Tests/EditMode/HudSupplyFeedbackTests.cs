using NUnit.Framework;
using UnityEngine;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class HudSupplyFeedbackTests
    {
        [Test]
        public void InitialReadySnapshotDoesNotInventReadinessOrRechargeEvents()
        {
            var edges = new HudFeedbackEdges();
            var result = edges.Observe(2, false, false);
            Assert.That(result.RefilledCharges, Is.Zero);
            Assert.That(result.SkillReady || result.ProstheticReady, Is.False);
        }

        [Test]
        public void RealCooldownCompletionIsReportedOnlyOnce()
        {
            var edges = new HudFeedbackEdges();
            edges.Observe(1, true, true);
            var ready = edges.Observe(1, false, false);
            Assert.That(ready.SkillReady && ready.ProstheticReady, Is.True);
            var unchanged = edges.Observe(1, false, false);
            Assert.That(unchanged.SkillReady || unchanged.ProstheticReady, Is.False);
            edges.Observe(1, true, false);
            Assert.That(edges.Observe(1, false, false).SkillReady, Is.True);
        }

        [Test]
        public void ChargeConsumptionCannotLookLikeRefillAndCatchUpUsesRealCount()
        {
            var edges = new HudFeedbackEdges();
            edges.Observe(2, false, false);
            Assert.That(edges.Observe(0, false, false).RefilledCharges, Is.Zero);
            Assert.That(edges.Observe(1, false, false).RefilledCharges, Is.EqualTo(1));
            Assert.That(edges.Observe(2, false, false).RefilledCharges, Is.EqualTo(1));
            Assert.That(edges.Observe(2, false, false).RefilledCharges, Is.Zero);
        }

        [Test]
        public void NewRunOrActorResetDoesNotReplayExistingReadyState()
        {
            var edges = new HudFeedbackEdges();
            edges.Observe(0, true, true);
            edges.Reset();
            var result = edges.Observe(2, false, false);
            Assert.That(result.RefilledCharges, Is.Zero);
            Assert.That(result.SkillReady || result.ProstheticReady, Is.False);
        }

        [Test]
        public void SanFeedbackCarriesActualClampedDeltaAndSource()
        {
            var owner = new GameObject("San receipt test");
            try
            {
                var san = owner.AddComponent<SanState>();
                san.Initialize(100, 95);
                using (var model = new SanDisplayModel(san))
                {
                    SanChange received = default;
                    int events = 0;
                    model.DetailedChanged += change => { received = change; events++; };
                    san.ChangeBy(30, SanChangeReason.Recovery, SanSource.RestRoom);
                    Assert.That(received.Current - received.Previous, Is.EqualTo(5));
                    Assert.That(received.Source, Is.EqualTo(SanSource.RestRoom));
                    Assert.That(model.Current, Is.EqualTo(100));
                    san.ChangeBy(30, SanChangeReason.Recovery, SanSource.RestRoom);
                    Assert.That(events, Is.EqualTo(1));
                }
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void DisposedSanBindingCannotContinueSendingFeedback()
        {
            var owner = new GameObject("San unsubscribe test");
            try
            {
                var san = owner.AddComponent<SanState>();
                san.Initialize(100, 80);
                var model = new SanDisplayModel(san);
                int events = 0;
                model.DetailedChanged += change => events++;
                model.Dispose();
                san.ChangeBy(-5, SanChangeReason.Environment, SanSource.EnemyHit);
                Assert.That(events, Is.Zero);
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [Test]
        public void LeaveAndZeroRecoveryNeverCreateSuccessReceipts()
        {
            var ledger = new RoomSupplyFeedbackLedger();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Shop, "leave", 10, 20, 50, 50, 10, 10)), Is.False);
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Rest, "rest", 20, 20, 100, 100, 10, 10)), Is.False);
            Assert.That(ledger.Count, Is.Zero);
        }

        [Test]
        public void RestRequiresActualHpOrSanRecovery()
        {
            var ledger = new RoomSupplyFeedbackLedger();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Rest, "rest", 20, 20, 70, 100, 10, 10)), Is.True);
            ledger.Clear();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Rest, "rest", 12.5f, 20, 100, 100, 10, 10)), Is.True);
        }

        [Test]
        public void CostOnlyOrUnsupportedRoomCannotClaimSuccess()
        {
            var ledger = new RoomSupplyFeedbackLedger();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Shop, "medicine", 20, 20, 50, 50, 10, 7)), Is.False);
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Combat, "medicine", 10, 20, 50, 50, 10, 7)), Is.False);
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Rest, "rest", float.NaN, 20, 50, 60, 10, 10)), Is.False);
        }

        [Test]
        public void SuccessfulPurchaseAndSanPricedTreasureKeepTheirTrueDeltas()
        {
            var ledger = new RoomSupplyFeedbackLedger();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Shop, "medicine", 8, 20, 50, 50, 10, 7)), Is.True);
            ledger.Clear();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Treasure, "relic", 20, 20, 50, 44, 10, 16)), Is.True);
        }

        [Test]
        public void OneRoomCannotReplayAReceiptUnderAnotherOfferId()
        {
            var ledger = new RoomSupplyFeedbackLedger();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Treasure, "bandage", 10, 16, 50, 50, 10, 10)), Is.True);
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Treasure, "relic", 10, 10, 50, 44, 10, 16)), Is.False);
            Assert.That(ledger.Count, Is.EqualTo(1));
            ledger.Clear();
            Assert.That(ledger.TryRecord(Receipt(RoomKind.Treasure, "relic", 10, 10, 50, 44, 10, 16)), Is.True);
        }

        private static RoomSupplyCommit Receipt(RoomKind kind, string offer, float beforeHp, float afterHp,
            int beforeSan, int afterSan, int beforeCoins, int afterCoins) =>
            new RoomSupplyCommit("test-node", offer, kind, Vector3.zero,
                beforeHp, afterHp, beforeSan, afterSan, beforeCoins, afterCoins);
    }
}
