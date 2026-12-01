using System;
using UnityEngine;

namespace Whisper.Core
{
    public enum DamageKind { Unspecified, Direct, Burn, Splash }

    public enum FatalAttack
    {
        Unknown, Contact, JuvenileClaw, DrownedStrike, DreamBite, EchoWave, EchoOrb, GoldFirst, GoldSecond,
        BishopSweep, BishopThrust, BishopBrine, BishopDoubleSweep, BishopTentacle, BishopClaw, BishopPounce
    }

    public sealed class DamageRequest
    {
        public float Amount;
        public float Absorbed;
        public bool Prevented;
        public DamageRequest(float amount) { Amount = amount; }
    }

    public readonly struct DamageReport
    {
        public readonly Health Target;
        public readonly float Amount;
        public readonly DamageKind Kind;
        public readonly bool Killed;
        public DamageReport(Health target, float amount, DamageKind kind, bool killed)
        { Target = target; Amount = amount; Kind = kind; Killed = killed; }
    }

    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 10;

        public event Action<int> Damaged;
        public event Action<int, int> Changed;
        public event Action Died;
        public event Action<DamageRequest> DamageResolving;
        public event Action<DamageReport> DamageDealt;

        public int Max { get; private set; }
        public int BaseMaximum => maxHealth;
        public int Current => Mathf.CeilToInt(Mathf.Max(0, ExactCurrent - .0001f));
        public float ExactCurrent { get; private set; }
        public FatalAttack LastFatalAttack { get; private set; }
        public bool IsDead { get; private set; }
        private float _invulnerableUntil;
        private float _dashInvulnerableUntil;
        private float _maximumMultiplier = 1f;
        public bool IsInvulnerable => Time.time < _invulnerableUntil || Time.time < _dashInvulnerableUntil;

        public void GrantDashInvulnerability(float seconds) => _dashInvulnerableUntil = Time.time + Mathf.Max(0, seconds);
        public void EndDashInvulnerability() => _dashInvulnerableUntil = 0;

        public void GrantInvulnerability(float seconds)
        {
            _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + Mathf.Max(0, seconds));
        }

        private void OnDisable() { _invulnerableUntil = 0; _dashInvulnerableUntil = 0; }

        private void Awake()
        {
            Initialize(maxHealth);
        }

        public void Initialize(int maximum)
        {
            maxHealth = Mathf.Max(1, maximum);
            Max = Mathf.Max(1, Mathf.RoundToInt(maxHealth * _maximumMultiplier));
            ExactCurrent = Max;
            IsDead = false;
            LastFatalAttack = FatalAttack.Unknown;
            _invulnerableUntil = 0;
            _dashInvulnerableUntil = 0;
            Changed?.Invoke(Current, Max);
        }

        /// <summary>Keep the health fraction when equipment changes; never revive a dead owner.</summary>
        public void SetMaximumMultiplier(float multiplier)
        {
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier <= 0)
                throw new ArgumentOutOfRangeException(nameof(multiplier));
            _maximumMultiplier = multiplier;
            var next = Mathf.Max(1, Mathf.RoundToInt(maxHealth * multiplier));
            if (Max == next) return;
            var fraction = Max > 0 ? ExactCurrent / Max : 1f;
            Max = next;
            ExactCurrent = IsDead ? 0 : Mathf.Clamp(fraction * Max, 0, Max);
            Changed?.Invoke(Current, Max);
        }

        public void ApplyDamage(int amount)
        {
            TryApplyDamage(amount);
        }

        public bool TryApplyDamage(int amount) => TryApplyDamage((float)amount);

        public bool TryApplyDamage(float amount, Health source = null, DamageKind kind = DamageKind.Unspecified, FatalAttack attack = FatalAttack.Unknown)
        {
            if (IsDead || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount) || IsInvulnerable)
            {
                return false;
            }

            var request = new DamageRequest(amount);
            DamageResolving?.Invoke(request);
            if (request.Prevented) return false;
            var loss = Mathf.Min(ExactCurrent, Mathf.Max(0, request.Amount));
            ExactCurrent = Mathf.Max(0, ExactCurrent - loss);
            if (ExactCurrent < .0001f) ExactCurrent = 0;
            IsDead = ExactCurrent == 0;
            if (IsDead) LastFatalAttack = attack;
            // Accepted shield hits still interrupt and feed damage feedback.
            Damaged?.Invoke(Mathf.CeilToInt(loss + Mathf.Max(0, request.Absorbed)));
            Changed?.Invoke(Current, Max);
            // Credit damage before Died handlers remove the target or spawn another wave.
            source?.DamageDealt?.Invoke(new DamageReport(this, loss + Mathf.Max(0, request.Absorbed), kind, IsDead));

            if (Current != 0)
            {
                return true;
            }

            IsDead = true;
            Died?.Invoke();
            return true;
        }

        public void Heal(int amount) => HealExact(amount);

        public float HealExact(float amount)
        {
            if (IsDead || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount))
            {
                return 0;
            }
            var before = ExactCurrent;
            ExactCurrent = Mathf.Min(Max, ExactCurrent + amount);
            if (ExactCurrent == before) return 0;
            Changed?.Invoke(Current, Max);
            return ExactCurrent - before;
        }
    }
}
