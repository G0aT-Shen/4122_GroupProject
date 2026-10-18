using System;
using UnityEngine;

namespace Whisper.Core
{
    public enum DamageKind { Unspecified, Direct, Burn, Splash }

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
        public int Current => Mathf.CeilToInt(Mathf.Max(0, ExactCurrent - .0001f));
        public float ExactCurrent { get; private set; }
        public bool IsDead { get; private set; }
        private float _invulnerableUntil;
        private float _dashInvulnerableUntil;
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
            Max = maxHealth;
            ExactCurrent = Max;
            IsDead = false;
            _invulnerableUntil = 0;
            _dashInvulnerableUntil = 0;
            Changed?.Invoke(Current, Max);
        }

        public void ApplyDamage(int amount)
        {
            TryApplyDamage(amount);
        }

        public bool TryApplyDamage(int amount) => TryApplyDamage((float)amount);

        public bool TryApplyDamage(float amount, Health source = null, DamageKind kind = DamageKind.Unspecified)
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
