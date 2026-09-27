using System;
using UnityEngine;

namespace Whisper.Core
{
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maxHealth = 10;

        public event Action<int> Damaged;
        public event Action<int, int> Changed;
        public event Action Died;

        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool IsDead { get; private set; }
        private float _invulnerableUntil;
        public bool IsInvulnerable => Time.time < _invulnerableUntil;

        public void GrantInvulnerability(float seconds)
        {
            _invulnerableUntil = Mathf.Max(_invulnerableUntil, Time.time + Mathf.Max(0, seconds));
        }

        private void OnDisable() { _invulnerableUntil = 0; }

        private void Awake()
        {
            Initialize(maxHealth);
        }

        public void Initialize(int maximum)
        {
            maxHealth = Mathf.Max(1, maximum);
            Max = maxHealth;
            Current = Max;
            IsDead = false;
            _invulnerableUntil = 0;
            Changed?.Invoke(Current, Max);
        }

        public void ApplyDamage(int amount)
        {
            TryApplyDamage(amount);
        }

        public bool TryApplyDamage(int amount)
        {
            if (IsDead || amount <= 0 || IsInvulnerable)
            {
                return false;
            }

            Current = Mathf.Max(0, Current - amount);
            IsDead = Current == 0;
            Damaged?.Invoke(amount);
            Changed?.Invoke(Current, Max);

            if (Current != 0)
            {
                return true;
            }

            IsDead = true;
            Died?.Invoke();
            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0)
            {
                return;
            }

            Current = Mathf.Min(Max, Current + amount);
            Changed?.Invoke(Current, Max);
        }
    }
}
