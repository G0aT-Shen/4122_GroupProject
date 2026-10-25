using System;

namespace Whisper.Presentation
{
    /// <summary>Presentation time only. No gameplay transactions or global time-scale ownership.</summary>
    public sealed class PresentationSequence
    {
        private float _duration, _elapsed;
        public bool Running { get; private set; }
        public float Progress => _duration <= 0 ? 1 : Math.Min(1, _elapsed / _duration);
        public void Begin(float duration)
        {
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration < 0)
                throw new ArgumentOutOfRangeException(nameof(duration));
            _duration = duration; _elapsed = 0; Running = duration > 0;
        }
        public bool Advance(float seconds)
        {
            if (!Running) return false;
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0)
                throw new ArgumentOutOfRangeException(nameof(seconds));
            _elapsed = Math.Min(_duration, _elapsed + seconds);
            if (_elapsed < _duration) return false;
            Running = false; return true;
        }
        public void Finish() { _elapsed = _duration; Running = false; }
        public void Cancel() { Running = false; }
    }
}
