using System;
using UnityEngine;

namespace Whisper.Core
{
    public enum SanChangeReason
    {
        Initialization,
        Environment,
        Blessing,
        Recovery
    }

    public readonly struct SanChange
    {
        public readonly int Previous;
        public readonly int Current;
        public readonly int Maximum;
        public readonly SanChangeReason Reason;

        public SanChange(int previous, int current, int maximum, SanChangeReason reason)
        {
            Previous = previous;
            Current = current;
            Maximum = maximum;
            Reason = reason;
        }
    }

    public sealed class SanState : MonoBehaviour
    {
        [SerializeField, Min(1)] private int maximum = 100;
        [SerializeField, Min(0)] private int initial = 100;

        public event Action<SanChange> SanChanged;

        public int Current { get; private set; }
        public int Maximum { get; private set; }

        private void Awake()
        {
            Initialize(maximum, initial);
        }

        public void Initialize(int maximumValue, int initialValue)
        {
            var previous = Current;
            Maximum = Mathf.Max(1, maximumValue);
            Current = Mathf.Clamp(initialValue, 0, Maximum);
            SanChanged?.Invoke(new SanChange(previous, Current, Maximum, SanChangeReason.Initialization));
        }

        public void ChangeBy(int amount, SanChangeReason reason)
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
            SanChanged?.Invoke(new SanChange(previous, Current, Maximum, reason));
        }
    }
}
