using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Narrative;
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
        public void PreparedRewardFreezesOneGodWithoutOpeningChargingOrNotifyingUi()
        {
            var notifications = new List<BlessingOffer>();
            _service.OfferChanged += notifications.Add;
            var beforeTimeScale = Time.timeScale;

            var prepared = _service.PrepareOffer("world-reward", 20261021, BlessingGod.MutedNight);

            Assert.That(prepared.God, Is.EqualTo(BlessingGod.MutedNight));
            Assert.That(prepared.Candidates.Count, Is.EqualTo(3));
            Assert.That(prepared.Candidates.All(card => card.God == prepared.God), Is.True);
            Assert.That(_service.PendingOffer, Is.Null);
            Assert.That(_service.Owned, Is.Empty);
            Assert.That(_san.Current, Is.EqualTo(100));
            Assert.That(Time.timeScale, Is.EqualTo(beforeTimeScale));
            Assert.That(notifications, Is.Empty);
            Assert.That(_service.TryConfirm(prepared.RewardId, prepared.Candidates[0].Id), Is.False,
                "A world reward cannot be confirmed before its interaction opens the offer.");

            _san.Initialize(100, 12);
            Assert.That(_service.PrepareOffer("world-reward", 20261021, BlessingGod.KindledSun), Is.SameAs(prepared));
            Assert.That(prepared.SanAtOpen, Is.EqualTo(100), "Approaching the reward must not redraw after a San change.");
            Assert.That(_service.OpenOffer("world-reward", 20261021), Is.SameAs(prepared));
            Assert.That(_service.PendingOffer, Is.SameAs(prepared));
            CollectionAssert.AreEqual(new[] { prepared }, notifications);
            Assert.That(_san.Current, Is.EqualTo(12));
            Assert.That(_service.OpenOffer("world-reward", 20261021), Is.SameAs(prepared));
            Assert.That(notifications.Count, Is.EqualTo(1), "An already open offer must not restart presentation.");
        }

        [Test]
        public void PreparingAnotherRewardDoesNotReplaceTheOpenOfferOrChargeForEither()
        {
            var open = _service.OpenOffer("open", 7);
            var notifications = 0;
            _service.OfferChanged += _ => notifications++;
            var prepared = _service.PrepareOffer("next-world-reward", 8);
            Assert.That(prepared, Is.Not.Null);
            Assert.That(_service.PendingOffer, Is.SameAs(open));
            Assert.That(notifications, Is.Zero);
            Assert.That(_san.Current, Is.EqualTo(100));
            Assert.Throws<ArgumentException>(() => _service.PrepareOffer("next-world-reward", 9));
            Assert.That(_service.CancelPending(), Is.True);
            Assert.That(_service.OpenOffer("next-world-reward", 8), Is.SameAs(prepared));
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

        [TestCase(BlessingGod.KindledSun, BlessingGod.MutedNight)]
        [TestCase(BlessingGod.KindledSun, BlessingGod.DevouringMaw)]
        [TestCase(BlessingGod.MutedNight, BlessingGod.KindledSun)]
        [TestCase(BlessingGod.MutedNight, BlessingGod.DevouringMaw)]
        [TestCase(BlessingGod.DevouringMaw, BlessingGod.KindledSun)]
        [TestCase(BlessingGod.DevouringMaw, BlessingGod.MutedNight)]
        public void CrossGodAcquisitionReceiptsRequireARealSuccessfulNewGodClaim(BlessingGod firstGod, BlessingGod joiningGod)
        {
            var catalog = AcquisitionCatalog();
            var events = new List<BlessingSelection>();
            _service.SelectionConfirmed += events.Add;
            var first = _service.OpenOffer("first-god", 100, firstGod);
            Assert.That(_service.TryConfirm(first.RewardId, first.Candidates[0].Id), Is.True);
            Assert.That(events[0].AcquisitionContext, Is.Null);
            Assert.That(_service.AcquisitionInteractions, Is.Empty, "The first god has no previously held counterpart.");

            var joining = _service.OpenOffer("joining-god", 101, joiningGod);
            Assert.That(_service.AcquisitionInteractions, Is.Empty, "Drawing an offer is not accepting it.");
            Assert.That(_service.CancelPending(), Is.True);
            Assert.That(_service.TryConfirm(joining.RewardId, joining.Candidates[0].Id), Is.False);
            Assert.That(_service.AcquisitionInteractions, Is.Empty);
            Assert.That(_service.OpenOffer(joining.RewardId, 101), Is.SameAs(joining));
            Assert.That(_service.TryConfirm(joining.RewardId, "not-a-candidate"), Is.False);
            Assert.That(_service.AcquisitionInteractions, Is.Empty);
            Assert.That(_service.TryConfirm(joining.RewardId, joining.Candidates[0].Id), Is.True);

            var receipt = _service.LastAcquisitionContext;
            Assert.That(receipt, Is.SameAs(events[1].AcquisitionContext));
            Assert.That(receipt.RewardId, Is.EqualTo(joining.RewardId));
            Assert.That(receipt.God, Is.EqualTo(joiningGod));
            CollectionAssert.AreEqual(new[] { firstGod }, receipt.PreviouslyHeldGods);
            var exchange = catalog.FindBlessingAcquisitionConversation(receipt);
            Assert.That(exchange.Dialogue.God, Is.EqualTo(joiningGod));
            CollectionAssert.AreEqual(new[] { firstGod }, exchange.RequiresHeldGods);
            Assert.That(_service.TryConfirm(joining.RewardId, joining.Candidates[0].Id), Is.False);
            Assert.That(_service.AcquisitionInteractions.Count, Is.EqualTo(1));

            var sameGod = _service.OpenOffer("same-god-again", 102, joiningGod);
            Assert.That(_service.TryConfirm(sameGod.RewardId, sameGod.Candidates[0].Id), Is.True);
            Assert.That(events[2].AcquisitionContext, Is.Null, "A further card is not a newly joining god.");
            Assert.That(_service.LastAcquisitionContext, Is.Null, "A previous successful context must not leak into another card.");
            Assert.That(_service.AcquisitionInteractions.Count, Is.EqualTo(1));
            CollectionAssert.AreEqual(new[] { firstGod }, receipt.PreviouslyHeldGods, "The receipt snapshots the pre-claim set.");
        }

        [TestCase(BlessingGod.KindledSun, false)]
        [TestCase(BlessingGod.KindledSun, true)]
        [TestCase(BlessingGod.MutedNight, false)]
        [TestCase(BlessingGod.MutedNight, true)]
        [TestCase(BlessingGod.DevouringMaw, false)]
        [TestCase(BlessingGod.DevouringMaw, true)]
        public void ThirdGodMatchesBothHeldGodsRegardlessOfTheirAcquisitionOrderAndResetsWithTheRun(BlessingGod lastGod, bool reverse)
        {
            var previousGods = Enum.GetValues(typeof(BlessingGod)).Cast<BlessingGod>().Where(god => god != lastGod).ToArray();
            if (reverse) Array.Reverse(previousGods);
            foreach (var god in previousGods)
            {
                var offer = _service.OpenOffer("before-" + god, 200 + (int)god, god);
                Assert.That(_service.TryConfirm(offer.RewardId, offer.Candidates[0].Id), Is.True);
            }
            var joining = _service.OpenOffer("last-god", 210, lastGod);
            Assert.That(_service.TryConfirm(joining.RewardId, joining.Candidates[0].Id), Is.True);
            var receipt = _service.LastAcquisitionContext;
            CollectionAssert.AreEqual(previousGods, receipt.PreviouslyHeldGods);
            var selected = AcquisitionCatalog().FindBlessingAcquisitionConversation(receipt);
            Assert.That(selected, Is.Not.Null);
            Assert.That(selected.RequiresHeldGods.Count, Is.EqualTo(2), "A pair exchange must not match a three-god context.");
            CollectionAssert.AreEquivalent(previousGods, selected.RequiresHeldGods);
            Assert.That(_service.AcquisitionInteractions.Count, Is.EqualTo(2));
            var replacement = new BlessingService(_catalog, _san);
            Assert.That(replacement.HeldGods, Is.Empty);
            Assert.That(replacement.AcquisitionInteractions, Is.Empty);
            Assert.That(replacement.LastAcquisitionContext, Is.Null);
        }

        [Test]
        public void AcquisitionCatalogRejectsMissingRepeatedSelfOrUnknownGodsAndNameRevelations()
        {
            var json = AcquisitionCatalogJson();
            var marker = "\"requiresHeldGods\":[\"MutedNight\"]";
            foreach (var invalid in new[] { "[]", "[\"FutureGod\"]", "[\"KindledSun\"]", "[\"MutedNight\",\"MutedNight\"]" })
                Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(json.Replace(marker, "\"requiresHeldGods\":" + invalid)), invalid);
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(json.Replace("\"speaker\":\"god\",", "\"speaker\":\"god\",\"revealsName\":true,")));
            Assert.That(AcquisitionCatalog().BlessingAcquisitionConversations.Count, Is.EqualTo(9));
            Assert.That(AcquisitionCatalog().FindBlessingAcquisitionConversation(null), Is.Null);
        }

        private static NarrativeCatalog AcquisitionCatalog() => NarrativeCatalog.Parse(AcquisitionCatalogJson());

        private static string AcquisitionCatalogJson()
        {
            var entries = new List<string>();
            foreach (BlessingGod joining in Enum.GetValues(typeof(BlessingGod)))
            {
                var previous = Enum.GetValues(typeof(BlessingGod)).Cast<BlessingGod>().Where(god => god != joining).ToArray();
                foreach (var held in previous)
                    entries.Add("{\"id\":\"pair_" + joining + "_" + held + "\",\"god\":\"" + joining +
                        "\",\"requiresHeldGods\":[\"" + held + "\"],\"lines\":[{\"speaker\":\"god\",\"text\":\"A different mark.\"}]}");
                entries.Add("{\"id\":\"third_" + joining + "\",\"god\":\"" + joining +
                    "\",\"requiresHeldGods\":[\"" + previous[0] + "\",\"" + previous[1] +
                    "\"],\"lines\":[{\"speaker\":\"god\",\"text\":\"Both marks remain.\"}]}");
            }
            return "{\"archives\":[],\"lines\":[{\"id\":\"god_kindled_sun\",\"text\":\"sun\"}," +
                "{\"id\":\"god_muted_night\",\"text\":\"night\"},{\"id\":\"god_devouring_maw\",\"text\":\"maw\"}]," +
                "\"blessingAcquisitionConversations\":[" + string.Join(",", entries) + "]}";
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

        [TestCase(BlessingRarity.Common, 0)]
        [TestCase(BlessingRarity.Common, 1)]
        [TestCase(BlessingRarity.Rare, 0)]
        [TestCase(BlessingRarity.Rare, 9)]
        [TestCase(BlessingRarity.Rare, 10)]
        [TestCase(BlessingRarity.Rare, 11)]
        [TestCase(BlessingRarity.Legendary, 0)]
        [TestCase(BlessingRarity.Legendary, 9)]
        [TestCase(BlessingRarity.Legendary, 10)]
        [TestCase(BlessingRarity.Legendary, 11)]
        public void TryConfirm_AtSanCostBoundary_ConfirmsOnceAndClampsSelectionCharge(BlessingRarity rarity, int current)
        {
            _san.Initialize(100, current);
            var changes = new List<SanChange>();
            var confirmations = new List<BlessingSelection>();
            _san.SanChanged += changes.Add;
            _service.SelectionConfirmed += confirmations.Add;

            var selected = Claim(card => card.Rarity == rarity, "selection-boundary-");
            var expected = Math.Max(0, current - selected.SelectionSanCost);
            Assert.That(_san.Current, Is.EqualTo(expected));
            Assert.That(_service.Owned.Single(), Is.SameAs(selected));
            Assert.That(_service.SelectionCount(selected.Id), Is.EqualTo(1));
            Assert.That(confirmations.Count, Is.EqualTo(1));
            Assert.That(_service.TryConfirm(confirmations[0].RewardId, selected.Id), Is.False);
            Assert.That(confirmations.Count, Is.EqualTo(1));
            Assert.That(changes.Count, Is.EqualTo(expected == current ? 0 : 1),
                "SanChanged records actual changes; a zero-cost or already-zero selection creates no charge event.");
            if (changes.Count == 1)
            {
                Assert.That(changes[0].Previous, Is.EqualTo(current));
                Assert.That(changes[0].Current, Is.EqualTo(expected));
                Assert.That(changes[0].Reason, Is.EqualTo(SanChangeReason.Blessing));
                Assert.That(changes[0].Source, Is.EqualTo(SanSource.BlessingSelection));
            }
        }

        [TestCase(0, false)]
        [TestCase(9, false)]
        [TestCase(10, true)]
        [TestCase(11, true)]
        public void TryActivate_SacrificeAtSanCostBoundary_RequiresFullCostBeforeEffect(int current, bool expectedSuccess)
        {
            Claim(card => card.Id == "maw_sacrifice", "paid-active-boundary-");
            _san.Initialize(100, current);
            var changes = new List<SanChange>();
            var effects = 0;
            var confirmations = 0;
            _san.SanChanged += changes.Add;
            _service.ActivationConfirmed += _ => confirmations++;

            var success = _service.TryActivate("maw_sacrifice", card => { effects++; return true; });

            Assert.That(success, Is.EqualTo(expectedSuccess));
            Assert.That(effects, Is.EqualTo(expectedSuccess ? 1 : 0), "Insufficient San must reject before the effect callback.");
            Assert.That(confirmations, Is.EqualTo(expectedSuccess ? 1 : 0));
            Assert.That(_san.Current, Is.EqualTo(expectedSuccess ? current - 10 : current));
            Assert.That(changes.Count, Is.EqualTo(expectedSuccess ? 1 : 0));
            if (expectedSuccess)
            {
                Assert.That(changes[0].Previous, Is.EqualTo(current));
                Assert.That(changes[0].Current, Is.EqualTo(current - 10));
                Assert.That(changes[0].Source, Is.EqualTo(SanSource.BlessingActivation));
            }
            Assert.That(_service.SelectionCount("maw_sacrifice"), Is.EqualTo(1));
        }

        [TestCase(0)]
        [TestCase(9)]
        public void TryActivate_ZeroCostRevealBelowPaidSkillCost_ConfirmsWithoutSanCharge(int current)
        {
            var reveal = Claim(card => card.Id == "sun_break_mist", "free-active-boundary-");
            Assert.That(reveal.SelectionSanCost, Is.Zero);
            Assert.That(reveal.ActiveSanCost, Is.Zero);
            _san.Initialize(100, current);
            var changes = new List<SanChange>();
            var effects = 0;
            var confirmations = 0;
            _san.SanChanged += changes.Add;
            _service.ActivationConfirmed += _ => confirmations++;

            Assert.That(_service.TryActivate(reveal.Id, card => { effects++; return true; }), Is.True);

            Assert.That(effects, Is.EqualTo(1));
            Assert.That(confirmations, Is.EqualTo(1));
            Assert.That(_san.Current, Is.EqualTo(current));
            Assert.That(changes, Is.Empty, "The service charges zero; the real reveal effect owns its separate +6 recovery.");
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
