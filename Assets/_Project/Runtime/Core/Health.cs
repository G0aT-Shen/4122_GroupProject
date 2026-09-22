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
            Changed?.Invoke(Current, Max);
        }

        public void ApplyDamage(int amount)
        {
            if (IsDead || amount <= 0)
            {
                return;
            }

            Current = Mathf.Max(0, Current - amount);
            Damaged?.Invoke(amount);
            Changed?.Invoke(Current, Max);

            if (Current != 0)
            {
                return;
            }

            IsDead = true;
            Died?.Invoke();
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
