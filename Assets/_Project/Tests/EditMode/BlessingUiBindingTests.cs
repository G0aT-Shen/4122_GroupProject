using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class BlessingUiBindingTests
    {
        private GameObject _owner;
        private SanState _san;
        private BlessingService _service;
        private BlessingUiBinding _binding;
        [SetUp] public void Setup()
        {
            _owner = new GameObject("UI binding test"); _san = _owner.AddComponent<SanState>();
            _san.Initialize(100, 100);
            _service = new BlessingService(BlessingCatalog.LoadDefault(), _san);
            _binding = new BlessingUiBinding();
        }
        [TearDown] public void Cleanup() { _binding.Dispose(); Object.DestroyImmediate(_owner); }

        [Test] public void LateBindingReadsAlreadyOpenedEntranceAndPublishesSnapshot()
        {
            var offer = _service.OpenOffer("entrance", 123);
            var updates = 0; _binding.Changed += () => updates++;
            _binding.Bind(_service);
            Assert.That(_binding.Offer, Is.SameAs(offer));
            Assert.That(updates, Is.EqualTo(1));
        }
        [Test] public void RebindingTwiceDoesNotAccumulateSubscriptionsOrListenToOldRun()
        {
            _binding.Bind(_service); _binding.Bind(_service);
            var updates = 0; _binding.Changed += () => updates++;
            _service.OpenOffer("old", 1);
            Assert.That(updates, Is.EqualTo(1));
            var replacement = new BlessingService(BlessingCatalog.LoadDefault(), _san);
            _binding.Bind(replacement); updates = 0;
            _service.CancelPending();
            Assert.That(updates, Is.Zero);
            replacement.OpenOffer("new", 2);
            Assert.That(updates, Is.EqualTo(1));
        }
        [Test] public void QueuedClicksFromOldRunOrCanceledOfferCannotConfirmCurrentReward()
        {
            var first = _service.OpenOffer("entrance", 123); _binding.Bind(_service);
            _service.CancelPending();
            Assert.That(_binding.Confirm(_service, null, first.Candidates[0].Id), Is.False);
            Assert.That(_binding.Confirm(_service, first, first.Candidates[0].Id), Is.False);
            var replacement = new BlessingService(BlessingCatalog.LoadDefault(), _san);
            replacement.OpenOffer("entrance", 123); _binding.Bind(replacement);
            Assert.That(_binding.Confirm(_service, first, first.Candidates[0].Id), Is.False);
            Assert.That(replacement.Owned, Is.Empty);
        }
        [Test] public void ConfirmChargesOnceAndUpdatesOwnershipCancelNeverCharges()
        {
            var offer = _service.OpenOffer("entrance", 456); _binding.Bind(_service);
            var initial = _san.Current;
            Assert.That(_binding.Cancel(), Is.True); Assert.That(_san.Current, Is.EqualTo(initial));
            _service.OpenOffer("entrance", 456);
            Assert.That(_binding.Confirm(_service, offer, offer.Candidates[0].Id), Is.True);
            Assert.That(_binding.Confirm(_service, offer, offer.Candidates[0].Id), Is.False);
            Assert.That(_binding.Owned.Single().Id, Is.EqualTo(offer.Candidates[0].Id));
            Assert.That(_san.Current, Is.EqualTo(initial - offer.Candidates[0].SelectionSanCost));
        }
        [Test] public void DisposeUnsubscribesAndCanBeBoundAgainAfterReenable()
        {
            _binding.Bind(_service); _binding.Dispose();
            var changes = 0; _binding.Changed += () => changes++;
            _service.OpenOffer("entrance", 1); Assert.That(changes, Is.Zero);
            _binding.Bind(_service); Assert.That(changes, Is.EqualTo(1));
            Assert.That(_binding.Offer, Is.Not.Null);
        }
    }
}
