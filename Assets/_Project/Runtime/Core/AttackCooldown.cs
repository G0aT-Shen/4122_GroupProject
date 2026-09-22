using UnityEngine;

namespace Whisper.Core
{
    public sealed class AttackCooldown
    {
        private readonly float _duration;
        private float _nextReadyTime = float.NegativeInfinity;

        public AttackCooldown(float duration)
        {
            _duration = Mathf.Max(0f, duration);
        }

        public bool TryConsume(float now)
        {
            if (now < _nextReadyTime)
            {
                return false;
            }

            _nextReadyTime = now + _duration;
            return true;
        }
    }
}
