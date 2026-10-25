using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Whisper.Core;

namespace Whisper.Blessings
{
    public sealed class BlessingOffer
    {
        public string RewardId { get; }
        public int Seed { get; }
        public BlessingGod God { get; }
        public int SanAtOpen { get; }
        public int MaximumSanAtOpen { get; }
        public IReadOnlyList<BlessingDefinition> Candidates { get; }
        internal BlessingOffer(string rewardId, int seed, BlessingGod god, int san, int maximum,
            List<BlessingDefinition> candidates)
        {
            RewardId = rewardId; Seed = seed; God = god; SanAtOpen = san; MaximumSanAtOpen = maximum;
            Candidates = new ReadOnlyCollection<BlessingDefinition>(candidates.ToArray());
        }
    }

    /// <summary>A receipt for a real second- or third-god acquisition in this run.</summary>
    public sealed class BlessingAcquisitionContext
    {
        public string RewardId { get; }
        public BlessingGod God { get; }
        public IReadOnlyList<BlessingGod> PreviouslyHeldGods { get; }

        internal BlessingAcquisitionContext(string rewardId, BlessingGod god, List<BlessingGod> previouslyHeldGods)
        {
            RewardId = rewardId;
            God = god;
            PreviouslyHeldGods = new ReadOnlyCollection<BlessingGod>(previouslyHeldGods.ToArray());
        }
    }

    public readonly struct BlessingSelection
    {
        public string RewardId { get; }
        public BlessingDefinition Definition { get; }
        public BlessingAcquisitionContext AcquisitionContext { get; }
        internal BlessingSelection(string rewardId, BlessingDefinition definition, BlessingAcquisitionContext acquisitionContext = null)
        { RewardId = rewardId; Definition = definition; AcquisitionContext = acquisitionContext; }
    }

    /// <summary>One offer per room reward. Each blessing can be acquired once per run.</summary>
    public sealed class BlessingService
    {
        private readonly List<BlessingDefinition> _catalog;
        private readonly Dictionary<string, BlessingOffer> _offers = new(StringComparer.Ordinal);
        private readonly HashSet<string> _claimed = new(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _selectionCounts = new(StringComparer.Ordinal);
        private readonly List<BlessingDefinition> _owned = new();
        private readonly List<BlessingGod> _heldGods = new();
        private readonly List<BlessingAcquisitionContext> _acquisitionInteractions = new();
        private readonly SanState _san;
        private readonly SanTransactions _transactions;
        private bool _processing;

        public BlessingOffer PendingOffer { get; private set; }
        public IReadOnlyList<BlessingDefinition> Owned { get; }
        public IReadOnlyList<BlessingGod> HeldGods { get; }
        public IReadOnlyList<BlessingAcquisitionContext> AcquisitionInteractions { get; }
        public BlessingAcquisitionContext LastAcquisitionContext { get; private set; }
        public event Action<BlessingOffer> OfferChanged;
        public event Action<BlessingSelection> SelectionConfirmed;
        public event Action<BlessingDefinition> ActivationConfirmed;

        public BlessingService(IEnumerable<BlessingDefinition> catalog, SanState san)
        {
            if (catalog == null) throw new ArgumentNullException(nameof(catalog));
            _san = san != null ? san : throw new ArgumentNullException(nameof(san));
            _transactions = new SanTransactions(_san);
            _catalog = new List<BlessingDefinition>(catalog);
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in _catalog)
                if (definition == null || !ids.Add(definition.Id)) throw new ArgumentException("Null or duplicate blessing.", nameof(catalog));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                if (_catalog.FindAll(entry => entry.God == god).Count < 3)
                    throw new ArgumentException("Each god needs at least three cards.", nameof(catalog));
            Owned = _owned.AsReadOnly(); HeldGods = _heldGods.AsReadOnly();
            AcquisitionInteractions = _acquisitionInteractions.AsReadOnly();
        }

        public bool IsClaimed(string rewardId) => rewardId != null && _claimed.Contains(rewardId);
        public int SelectionCount(string blessingId) => blessingId != null && _selectionCounts.TryGetValue(blessingId, out var count) ? count : 0;

        public BlessingOffer OpenOffer(string rewardId, int seed, BlessingGod? prayer = null)
        {
            if (PendingOffer != null && PendingOffer.RewardId != rewardId)
                throw new InvalidOperationException("Cancel or confirm the pending offer first.");
            var offer = PrepareOffer(rewardId, seed, prayer);
            if (offer == null || ReferenceEquals(PendingOffer, offer)) return offer;
            PendingOffer = offer;
            OfferChanged?.Invoke(offer);
            return offer;
        }

        /// <summary>Freezes a world reward without opening its modal or emitting UI events.</summary>
        public BlessingOffer PrepareOffer(string rewardId, int seed, BlessingGod? prayer = null)
        {
            if (_processing) throw new InvalidOperationException("A blessing transaction is already in progress.");
            if (string.IsNullOrWhiteSpace(rewardId)) throw new ArgumentException("Reward ID is required.", nameof(rewardId));
            if (IsClaimed(rewardId)) throw new InvalidOperationException("This room reward was already claimed.");
            if (_offers.TryGetValue(rewardId, out var offer))
            {
                if (offer.Seed != seed) throw new ArgumentException("A room reward cannot change seed.", nameof(seed));
                // A canceled offer can outlive another acquisition through the service API.
                // Keep its unowned choices without rerolling the surviving cards.
                var remaining = new List<BlessingDefinition>();
                foreach (var card in offer.Candidates)
                    if (SelectionCount(card.Id) == 0) remaining.Add(card);
                if (remaining.Count != offer.Candidates.Count)
                {
                    offer = remaining.Count == 0 ? null : new BlessingOffer(rewardId, seed, offer.God,
                        offer.SanAtOpen, offer.MaximumSanAtOpen, remaining);
                    if (offer != null) _offers[rewardId] = offer;
                }
            }
            if (offer == null)
            {
                var random = new Random(seed);
                var gods = new[] { BlessingGod.KindledSun, BlessingGod.MutedNight, BlessingGod.DevouringMaw };
                var godWeights = new int[gods.Length];
                var godTotal = 0;
                for (var i = 0; i < gods.Length; i++)
                {
                    godWeights[i] = _catalog.Exists(entry => entry.God == gods[i] && SelectionCount(entry.Id) == 0)
                        ? (_heldGods.Contains(gods[i]) ? 3 : 2) : 0; // Held god weight x1.5, once per god.
                    godTotal += godWeights[i];
                }
                // No duplicate filler cards and no modal that prevents leaving an exhausted room.
                if (godTotal == 0) return null;
                var godRoll = random.Next(godTotal);
                var godIndex = 0;
                for (; godIndex < gods.Length - 1 && godRoll >= godWeights[godIndex]; godIndex++)
                    godRoll -= godWeights[godIndex];
                var god = prayer.HasValue && _catalog.Exists(entry => entry.God == prayer.Value && SelectionCount(entry.Id) == 0)
                    ? prayer.Value : gods[godIndex];
                var pool = _catalog.FindAll(entry => entry.God == god && SelectionCount(entry.Id) == 0);
                var candidates = new List<BlessingDefinition>();
                var ratio = (double)_san.Current / _san.Maximum;
                var weights = ratio >= .7 ? new[] { 57, 30, 13 } : ratio < .3 ? new[] { 55, 30, 15 } : new[] { 60, 30, 10 };
                for (var pick = 0; pick < 3 && pool.Count > 0; pick++)
                {
                    var total = 0;
                    for (var rarity = 0; rarity < weights.Length; rarity++)
                        if (pool.Exists(entry => (int)entry.Rarity == rarity)) total += weights[rarity];
                    var roll = random.Next(total);
                    var chosenRarity = 0;
                    for (; chosenRarity < weights.Length; chosenRarity++)
                    {
                        if (!pool.Exists(entry => (int)entry.Rarity == chosenRarity)) continue;
                        if (roll < weights[chosenRarity]) break;
                        roll -= weights[chosenRarity];
                    }
                    var sameRarity = pool.FindAll(entry => (int)entry.Rarity == chosenRarity);
                    var definition = sameRarity[random.Next(sameRarity.Count)];
                    candidates.Add(definition); pool.Remove(definition);
                }
                offer = new BlessingOffer(rewardId, seed, god, _san.Current, _san.Maximum, candidates);
                _offers[rewardId] = offer;
            }
            return offer;
        }

        public bool CancelPending()
        {
            if (_processing || PendingOffer == null) return false;
            PendingOffer = null;
            OfferChanged?.Invoke(null);
            return true;
        }

        public bool TryConfirm(string rewardId, string blessingId)
        {
            if (_processing || PendingOffer == null || PendingOffer.RewardId != rewardId || IsClaimed(rewardId) ||
                SelectionCount(blessingId) != 0) return false;
            BlessingDefinition selected = null;
            foreach (var candidate in PendingOffer.Candidates)
                if (candidate.Id == blessingId) { selected = candidate; break; }
            if (selected == null) return false;
            var acquisition = !_heldGods.Contains(selected.God) && _heldGods.Count > 0
                ? new BlessingAcquisitionContext(rewardId, selected.God, _heldGods) : null;
            _processing = true;
            try
            {
                PendingOffer = null;
                _claimed.Add(rewardId);
                if (!_heldGods.Contains(selected.God)) _heldGods.Add(selected.God);
                _owned.Add(selected);
                _selectionCounts[selected.Id] = 1;
                LastAcquisitionContext = acquisition;
                if (acquisition != null) _acquisitionInteractions.Add(acquisition);
                _transactions.BlessingSelected(selected.SelectionSanCost);
                OfferChanged?.Invoke(null);
                SelectionConfirmed?.Invoke(new BlessingSelection(rewardId, selected, acquisition));
                return true;
            }
            finally { _processing = false; }
        }

        public bool TryActivate(string blessingId, Func<BlessingDefinition, bool> activateEffect)
        {
            if (_processing || activateEffect == null || SelectionCount(blessingId) == 0) return false;
            var definition = _owned.Find(entry => entry.Id == blessingId);
            if (definition == null || !definition.IsActive || _san.Current < definition.ActiveSanCost) return false;
            _processing = true;
            try
            {
                if (!activateEffect(definition)) return false;
                _transactions.BlessingActivated(definition.ActiveSanCost);
                ActivationConfirmed?.Invoke(definition);
                return true;
            }
            finally { _processing = false; }
        }
    }
}
