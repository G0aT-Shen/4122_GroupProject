using UnityEngine;

namespace Whisper.Core
{
    public sealed class DamageIntervalGate
    {
        private readonly float _interval;
        private float _nextAllowedTime = float.NegativeInfinity;

        public DamageIntervalGate(float interval)
        {
            _interval = Mathf.Max(0f, interval);
        }

        public bool TryPass(float now)
        {
            if (now < _nextAllowedTime)
            {
                return false;
            }

            _nextAllowedTime = now + _interval;
            return true;
        }
    }
}
