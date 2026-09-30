using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Object = UnityEngine.Object;

namespace Whisper.Tests.EditMode
{
    public sealed class BlessingServiceTests
    {
        private GameObject _owner;
        private SanState _san;
        private BlessingService _service;
        private IReadOnlyList<BlessingDefinition> _catalog;

        [SetUp]
        public void Setup()
        {
            _owner = new GameObject("Blessing service test");
            _san = _owner.AddComponent<SanState>();
            _san.Initialize(100, 100);
            _catalog = BlessingCatalog.LoadDefault();
            _service = new BlessingService(_catalog, _san);
        }
        [TearDown] public void Teardown() => Object.DestroyImmediate(_owner);

        [Test]
        public void CatalogHasSixCardsPerGodAndSeparateSelectionAndActivationCosts()
        {
            Assert.That(_catalog.Count, Is.EqualTo(18));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                Assert.That(_catalog.Count(card => card.God == god), Is.EqualTo(6));
            Assert.That(_catalog.Select(card => card.Id).Distinct().Count(), Is.EqualTo(18));
            var sacrifice = _catalog.Single(card => card.Id == "maw_sacrifice");
            Assert.That(sacrifice.SelectionSanCost, Is.EqualTo(10));
            Assert.That(sacrifice.ActiveSanCost, Is.EqualTo(10));
            Assert.That(sacrifice.IsActive, Is.True);
            var asset = Resources.Load<TextAsset>(BlessingCatalog.ResourceName);
            Assert.Throws<ArgumentException>(() => BlessingCatalog.Parse(asset.text.Replace("sun_embers", "sun_brand")));
        }

        [TestCase(100, 100)]
        [TestCase(100, 70)]
        [TestCase(100, 30)]
        [TestCase(100, 29)]
        [TestCase(80, 56)]
        public void SameContextAndSeedReproduceOneGodWithThreeDifferentCards(int maximum, int current)
        {
            _san.Initialize(maximum, current);
            var replay = new BlessingService(_catalog, _san);
            for (var seed = 0; seed < 30; seed++)
            {
                var first = _service.OpenOffer("room-" + seed, seed);
                var second = replay.OpenOffer("room-" + seed, seed);
                Assert.That(first.Candidates.Count, Is.EqualTo(3));
                Assert.That(first.Candidates.Select(card => card.Id).Distinct().Count(), Is.EqualTo(3));
                Assert.That(first.Candidates.All(card => card.God == first.God), Is.True);
                CollectionAssert.AreEqual(first.Candidates.Select(card => card.Id), second.Candidates.Select(card => card.Id));
                Assert.That(_san.Current, Is.EqualTo(current), "Drawing must not charge San.");
                _service.CancelPending(); replay.CancelPending();
            }
        }

        [Test]
        public void CancelReopensTheSameOfferAndWrongStaleOrRepeatedConfirmDoesNotCharge()
        {
            var offer = _service.OpenOffer("entrance", 20261005);
            Assert.That(_service.TryConfirm("other-room", offer.Candidates[0].Id), Is.False);
            Assert.That(_service.TryConfirm("entrance", "not-a-candidate"), Is.False);
            Assert.That(_service.CancelPending(), Is.True);
            Assert.That(_service.TryConfirm("entrance", offer.Candidates[0].Id), Is.False);
            Assert.That(_san.Current, Is.EqualTo(100));
            Assert.That(_service.OpenOffer("entrance", 20261005), Is.SameAs(offer));
            Assert.Throws<ArgumentException>(() => _service.OpenOffer("entrance", 5));
            Assert.That(_service.TryConfirm("entrance", offer.Candidates[0].Id), Is.True);
            var paid = _san.Current;
            Assert.That(paid, Is.EqualTo(100 - offer.Candidates[0].SelectionSanCost));
            Assert.That(_service.TryConfirm("entrance", offer.Candidates[0].Id), Is.False);
            Assert.Throws<InvalidOperationException>(() => _service.OpenOffer("entrance", 20261005));
            Assert.That(_san.Current, Is.EqualTo(paid));
            Assert.That(_service.SelectionCount(offer.Candidates[0].Id), Is.EqualTo(1));
        }

        private BlessingDefinition Claim(Func<BlessingDefinition, bool> predicate, string prefix)
        {
            for (var seed = 0; seed < 1000; seed++)
            {
                var offer = _service.OpenOffer(prefix + seed, seed);
                var candidate = offer.Candidates.FirstOrDefault(predicate);
                if (candidate != null)
                {
                    Assert.That(_service.TryConfirm(offer.RewardId, candidate.Id), Is.True);
                    return candidate;
                }
                _service.CancelPending();
            }
            Assert.Fail("No matching card was offered.");
            return null;
        }

        [Test]
        public void AllThreeGodsCoexistAndAClaimedRoomCannotOverwritePreviousBlessings()
        {
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                Claim(card => card.God == god, god + "-");
            Assert.That(_service.HeldGods.Count, Is.EqualTo(3));
            Assert.That(_service.Owned.Select(card => card.God).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void HeldGodGetsOneAndAHalfWeightWhileOtherGodsRemainAvailable()
        {
            Claim(card => card.God == BlessingGod.KindledSun && card.Rarity == BlessingRarity.Common, "owned-");
            var counts = new int[3];
            for (var seed = 0; seed < 6000; seed++)
            {
                var offer = _service.OpenOffer("weight-" + seed, seed);
                counts[(int)offer.God]++;
                _service.CancelPending();
            }
            Assert.That(counts[0] / 6000.0, Is.InRange(.39, .47), "Expected held-god share near 3/7.");
            Assert.That(counts[1] / 6000.0, Is.InRange(.25, .32));
            Assert.That(counts[2] / 6000.0, Is.InRange(.25, .32));
        }

        [Test]
        public void SelectionAndOnlySuccessfulActivationProduceSeparateLedgerSources()
        {
            var changes = new List<SanChange>();
            _san.SanChanged += changes.Add;
            Claim(card => card.Id == "maw_sacrifice", "sacrifice-");
            Assert.That(_san.Current, Is.EqualTo(90));
            Assert.That(changes.Count, Is.EqualTo(1));
            Assert.That(changes[0].Source, Is.EqualTo(SanSource.BlessingSelection));
            Assert.That(_service.TryActivate("maw_sacrifice", card => false), Is.False);
            Assert.That(_service.TryActivate("sun_break_mist", card => true), Is.False, "Unowned cards cannot activate.");
            Assert.That(_san.Current, Is.EqualTo(90));
            Assert.That(_service.TryActivate("maw_sacrifice", card => true), Is.True);
            Assert.That(_san.Current, Is.EqualTo(80));
            Assert.That(changes[1].Source, Is.EqualTo(SanSource.BlessingActivation));
            Assert.That(_service.TryActivate("maw_sacrifice", card => true), Is.True);
            Assert.That(_san.Current, Is.EqualTo(70));
        }

        [Test]
        public void ReentrantOrThrowingEffectsCannotDoubleChargeOrLeaveServiceLocked()
        {
            Claim(card => card.Id == "maw_sacrifice", "reentrant-");
            Assert.That(_service.TryActivate("maw_sacrifice", card =>
            {
                Assert.That(_service.TryActivate(card.Id, nested => true), Is.False);
                return true;
            }), Is.True);
            Assert.That(_san.Current, Is.EqualTo(80));
            Assert.Throws<InvalidOperationException>(() => _service.TryActivate("maw_sacrifice", card => throw new InvalidOperationException()));
            Assert.That(_san.Current, Is.EqualTo(80));
            Assert.That(_service.TryActivate("maw_sacrifice", card => true), Is.True);
            Assert.That(_san.Current, Is.EqualTo(70));
        }
    }
}
