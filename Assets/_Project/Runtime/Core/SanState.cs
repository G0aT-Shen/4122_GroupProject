using System;
using UnityEngine;

namespace Whisper.Core
{
    public enum SanChangeReason
    {
        Initialization,
        Environment,
        Blessing,
        Recovery,
        MaximumChange
    }

    // A stable source ID for the run ledger, HUD and future blessing/limb systems.
    public enum SanSource
    {
        Unspecified,
        Initialization,
        EnemyHit,
        EliteHit,
        Anomaly,
        Domain,
        BlessingSelection,
        BlessingActivation,
        BlessingEffect,
        EliteKill,
        RestRoom,
        Sedative,
        LimbMaximum,
        FallbackRecovery,
        CollapseRecovery
    }

    public readonly struct SanChange
    {
        public readonly int Previous;
        public readonly int Current;
        public readonly int Maximum;
        public readonly SanChangeReason Reason;
        public readonly SanSource Source;

        public SanChange(int previous, int current, int maximum, SanChangeReason reason, SanSource source)
        {
            Previous = previous;
            Current = current;
            Maximum = maximum;
            Reason = reason;
            Source = source;
        }
    }

    public sealed class SanState : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximum = 100;
        [SerializeField, Min(0)] private int initial = 100;

        public event Action<SanChange> SanChanged;

        public int Current { get; private set; }
        public int Maximum { get; private set; }
        public float EnvironmentLossMultiplier { get; private set; } = 1f;
        private double _environmentLossRemainder;

        private void Awake()
        {
            Initialize(maximum, initial);
        }

        public void Initialize(int maximumValue, int initialValue)
        {
            var previous = Current;
            Maximum = Mathf.Max(1, maximumValue);
            Current = Mathf.Clamp(initialValue, 0, Maximum);
            _environmentLossRemainder = 0;
            SanChanged?.Invoke(new SanChange(previous, Current, Maximum, SanChangeReason.Initialization, SanSource.Initialization));
        }

        public void SetEnvironmentLossMultiplier(float multiplier)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier < 0 || multiplier > 1)
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            if (Mathf.Approximately(EnvironmentLossMultiplier, multiplier)) return;
            EnvironmentLossMultiplier = multiplier;
            _environmentLossRemainder = 0;
        }

        /// <summary>Conserve fractional reductions across attackers; explicit blessing prices bypass this path.</summary>
        public void ApplyEnvironmentLoss(int loss, SanSource source)
        {
            if (loss < 0) throw new ArgumentOutOfRangeException(nameof(loss));
            if (source != SanSource.EnemyHit && source != SanSource.EliteHit &&
                source != SanSource.Anomaly && source != SanSource.Domain)
                throw new ArgumentOutOfRangeException(nameof(source));
            if (Current == 0) { _environmentLossRemainder = 0; return; }
            var exact = loss * (double)EnvironmentLossMultiplier + _environmentLossRemainder;
            var applied = (int)Math.Floor(exact + .000001);
            _environmentLossRemainder = Math.Max(0, exact - applied);
            ChangeBy(-applied, SanChangeReason.Environment, source);
            if (Current == 0) _environmentLossRemainder = 0;
        }

        public void ChangeBy(int amount, SanChangeReason reason, SanSource source = SanSource.Unspecified)
        {
            if (reason == SanChangeReason.Initialization)
            {
                throw new ArgumentException("Use Initialize for initialization changes.", nameof(reason));
            }

            var next = (int)Math.Max(0L, Math.Min(Maximum, (long)Current + amount));
            if (next == Current)
            {
                return;
            }

            var previous = Current;
            Current = next;
            SanChanged?.Invoke(new SanChange(previous, Current, Maximum, reason, source));
        }

        public void SetMaximum(int maximumValue, SanSource source = SanSource.LimbMaximum)
        {
            var previous = Current;
            var nextMaximum = Mathf.Max(1, maximumValue);
            var nextCurrent = Mathf.Min(Current, nextMaximum);
            if (Maximum == nextMaximum && Current == nextCurrent) return;
            Maximum = nextMaximum;
            Current = nextCurrent;
            SanChanged?.Invoke(new SanChange(previous, Current, Maximum, SanChangeReason.MaximumChange, source));
        }
    }

    // One transaction per trigger. Callers own reward selection, inventory and limb slot state.
    public sealed class SanTransactions
    {
        private readonly SanState _state;

        public SanTransactions(SanState state) { _state = state ?? throw new ArgumentNullException(nameof(state)); }

        public void EnemyHit(bool elite) => _state.ApplyEnvironmentLoss(elite ? 5 : 2,
            elite ? SanSource.EliteHit : SanSource.EnemyHit);
        public void Anomaly(int loss)
        {
            if (loss != 5 && loss != 10 && loss != 15) throw new ArgumentOutOfRangeException(nameof(loss));
            _state.ApplyEnvironmentLoss(loss, SanSource.Anomaly);
        }
        public void DomainTick() => _state.ApplyEnvironmentLoss(1, SanSource.Domain);
        public void BlessingSelected(int cost)
        {
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            _state.ChangeBy(-cost, SanChangeReason.Blessing, SanSource.BlessingSelection);
        }
        public void BlessingActivated(int cost)
        {
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost));
            _state.ChangeBy(-cost, SanChangeReason.Blessing, SanSource.BlessingActivation);
        }
        public void BlessingRecovery(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            _state.ChangeBy(amount, SanChangeReason.Blessing, SanSource.BlessingEffect);
        }
        public void EliteKilled() => _state.ChangeBy(5, SanChangeReason.Recovery, SanSource.EliteKill);
        public void Rested() => _state.ChangeBy(30, SanChangeReason.Recovery, SanSource.RestRoom);
        public void UseSedative() => _state.ChangeBy(15, SanChangeReason.Recovery, SanSource.Sedative);
        public void SetLimbAdjustedMaximum(int value) => _state.SetMaximum(value, SanSource.LimbMaximum);
        public void FallbackToBossThreshold() => _state.ChangeBy(Math.Max(0, 40 - _state.Current),
            SanChangeReason.Recovery, SanSource.FallbackRecovery);
    }
}
