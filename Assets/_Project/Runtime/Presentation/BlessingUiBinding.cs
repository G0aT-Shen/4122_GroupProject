using System;
using System.Collections.Generic;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>Owns subscriptions, including a snapshot when the first offer predates the UI.</summary>
    public sealed class BlessingUiBinding : IDisposable
    {
        public BlessingService Service { get; private set; }
        public BlessingOffer Offer => Service?.PendingOffer;
        public IReadOnlyList<BlessingDefinition> Owned => Service?.Owned ?? Array.Empty<BlessingDefinition>();
        public IReadOnlyList<BlessingGod> HeldGods => Service?.HeldGods ?? Array.Empty<BlessingGod>();
        public event Action Changed;

        public void Bind(BlessingService service)
        {
            Unsubscribe();
            Service = service;
            if (Service != null)
            {
                Service.OfferChanged += OfferChanged;
                Service.SelectionConfirmed += Selected;
                Service.ActivationConfirmed += Activated;
            }
            Changed?.Invoke();
        }

        // A queued click from an old run or closed offer must never confirm a new reward.
        public bool Confirm(BlessingService expectedService, BlessingOffer expectedOffer, string id)
        {
            return Service != null && expectedOffer != null && ReferenceEquals(Service, expectedService) &&
                ReferenceEquals(Offer, expectedOffer) && Service.TryConfirm(expectedOffer.RewardId, id);
        }

        public bool Cancel() => Service != null && Service.CancelPending();
        private void OfferChanged(BlessingOffer offer) => Changed?.Invoke();
        private void Selected(BlessingSelection selection) => Changed?.Invoke();
        private void Activated(BlessingDefinition definition) => Changed?.Invoke();

        private void Unsubscribe()
        {
            if (Service == null) return;
            Service.OfferChanged -= OfferChanged;
            Service.SelectionConfirmed -= Selected;
            Service.ActivationConfirmed -= Activated;
        }

        public void Dispose()
        {
            Unsubscribe();
            Service = null;
            Changed = null;
        }
    }
}
