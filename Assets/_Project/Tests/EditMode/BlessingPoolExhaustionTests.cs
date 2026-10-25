using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;

namespace Whisper.Tests.EditMode
{
    public sealed class BlessingPoolExhaustionTests
    {
        private GameObject _owner;
        private SanState _san;
        private BlessingService _service;
        [SetUp] public void Setup()
        {
            _owner = new GameObject("Pool exhaustion"); _san = _owner.AddComponent<SanState>();
            _san.Initialize(100, 100);
            _service = new BlessingService(BlessingCatalog.LoadDefault(), _san);
        }
        [TearDown] public void Cleanup() => UnityEngine.Object.DestroyImmediate(_owner);
        private void Acquire(string id)
        {
            for (var seed = 0; seed < 10000; seed++)
            {
                var reward = id + "-" + seed;
                var offer = _service.OpenOffer(reward, seed);
                if (offer.Candidates.Any(card => card.Id == id))
                { _san.Initialize(100, 100); Assert.That(_service.TryConfirm(reward, id), Is.True); return; }
                _service.CancelPending();
            }
            Assert.Fail("Failed to obtain " + id);
        }
        private BlessingOffer SunOffer(string prefix)
        {
            for (var seed = 0; seed < 10000; seed++)
            {
                var offer = _service.OpenOffer(prefix + seed, seed);
                if (offer.God == BlessingGod.KindledSun) return offer;
                _service.CancelPending();
            }
            throw new InvalidOperationException("Sun offer not found");
        }
        [Test] public void ShortPoolsReturnOnlyUnownedCardsAndExhaustedGodIsNotDrawn()
        {
            var cards = BlessingCatalog.LoadDefault().Where(card => card.God == BlessingGod.KindledSun).ToArray();
            for (var i = 0; i < 4; i++) Acquire(cards[i].Id);
            var two = SunOffer("two-");
            Assert.That(two.Candidates.Count, Is.EqualTo(2));
            Assert.That(two.Candidates.All(card => _service.SelectionCount(card.Id) == 0), Is.True);
            _service.CancelPending(); Acquire(cards[4].Id);
            var one = SunOffer("one-"); Assert.That(one.Candidates.Single().Id, Is.EqualTo(cards[5].Id));
            Assert.That(_service.TryConfirm(one.RewardId, cards[5].Id), Is.True);
            for (var seed = 0; seed < 50; seed++)
            {
                var offer = _service.OpenOffer("exhausted-sun-" + seed, seed);
                Assert.That(offer.God, Is.Not.EqualTo(BlessingGod.KindledSun)); _service.CancelPending();
            }
        }
        [Test] public void AllEighteenCanBeAcquiredExactlyOnceAndPoolEndsWithoutModalOrCharge()
        {
            var claimed = 0;
            while (claimed < 18)
            {
                var offer = _service.OpenOffer("unique-" + claimed, 1000 + claimed);
                Assert.That(offer.Candidates.All(card => _service.SelectionCount(card.Id) == 0), Is.True);
                _san.Initialize(100, 100);
                Assert.That(_service.TryConfirm(offer.RewardId, offer.Candidates[0].Id), Is.True); claimed++;
            }
            var before = _san.Current;
            Assert.That(_service.OpenOffer("no-more", 999), Is.Null);
            Assert.That(_service.PendingOffer, Is.Null);
            Assert.That(_san.Current, Is.EqualTo(before));
            Assert.That(_service.Owned.Select(card => card.Id).Distinct().Count(), Is.EqualTo(18));
        }
        [Test] public void CachedOfferDropsCardsAcquiredElsewhereWithoutRerollingSurvivors()
        {
            var old = _service.OpenOffer("cached", 99);
            var acquired = old.Candidates[0].Id;
            var survivors = old.Candidates.Skip(1).Select(card => card.Id).ToArray();
            _service.CancelPending(); Acquire(acquired);
            var reopened = _service.OpenOffer("cached", 99);
            CollectionAssert.AreEqual(survivors, reopened.Candidates.Select(card => card.Id));
            Assert.That(_service.TryConfirm("cached", acquired), Is.False);
        }

        [Test] public void PreparedWorldRewardDropsAnAcquiredCardWithoutChangingItsGodOrSurvivors()
        {
            var prepared = _service.PrepareOffer("ground-gift", 20261021, BlessingGod.DevouringMaw);
            var acquired = prepared.Candidates[0].Id;
            var survivors = prepared.Candidates.Skip(1).Select(card => card.Id).ToArray();
            Acquire(acquired);
            var changes = 0;
            _service.OfferChanged += _ => changes++;
            var filtered = _service.PrepareOffer("ground-gift", 20261021);
            Assert.That(filtered.God, Is.EqualTo(prepared.God));
            Assert.That(filtered.SanAtOpen, Is.EqualTo(prepared.SanAtOpen));
            CollectionAssert.AreEqual(survivors, filtered.Candidates.Select(card => card.Id));
            Assert.That(_service.PendingOffer, Is.Null);
            Assert.That(changes, Is.Zero);
            Assert.That(_service.OpenOffer("ground-gift", 20261021), Is.SameAs(filtered));
            Assert.That(_service.TryConfirm("ground-gift", acquired), Is.False);
        }
    }
}
