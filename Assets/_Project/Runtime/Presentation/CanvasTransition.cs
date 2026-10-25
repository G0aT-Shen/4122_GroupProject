using System;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Cancelable, re-entrant unscaled Canvas motion. Completion is delivered at most once.</summary>
    public sealed class CanvasTransition : MonoBehaviour
    {
        private readonly PresentationSequence _clock = new();
        private Action<float> _sample;
        private Action _finished;
        private int _version;
        private bool _completeForReducedMotion = true;
        public bool Running => _clock.Running;
        public float Progress => _clock.Progress;
        public void Play(float duration, Action<float> sample, Action finished = null, bool completeForReducedMotion = true)
        {
            Cancel();
            if (float.IsNaN(duration) || float.IsInfinity(duration) || duration < 0)
                throw new ArgumentOutOfRangeException(nameof(duration));
            _completeForReducedMotion = completeForReducedMotion;
            _clock.Begin(CombatEffects.ReducedMotion && _completeForReducedMotion ? 0 : duration);
            _sample = sample; _finished = finished;
            var version = _version;
            _sample?.Invoke(_clock.Progress);
            if (version == _version && !Running) DeliverCompletion();
        }
        private void Update() => Tick(Time.unscaledDeltaTime);
        public void Tick(float unscaledSeconds)
        {
            if (!Running) return;
            if (CombatEffects.ReducedMotion && _completeForReducedMotion) { Complete(); return; }
            _clock.Advance(unscaledSeconds);
            var version = _version;
            _sample?.Invoke(_clock.Progress);
            if (version == _version && !Running) DeliverCompletion();
        }
        public void Complete()
        {
            if (_sample == null && _finished == null) return;
            _clock.Finish();
            var version = _version;
            _sample?.Invoke(1);
            if (version == _version) DeliverCompletion();
        }
        private void DeliverCompletion()
        {
            var done = _finished;
            _sample = null; _finished = null;
            done?.Invoke();
        }
        public void Cancel()
        {
            _version++; _clock.Cancel(); _sample = null; _finished = null;
        }
        private void OnDisable() => Cancel();
    }
}
