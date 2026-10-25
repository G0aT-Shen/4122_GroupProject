using UnityEngine;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>Self-authored, quiet UI cues and a San heartbeat; no third-party audio assets.</summary>
    public sealed class CampaignAudio : MonoBehaviour
    {
        private AudioSource _ui, _heart;
        private AudioClip _confirm, _cancel, _heartbeat;
        private BlessingService _service;
        public void Bind(BlessingService service)
        {
            if (_service != null) { _service.SelectionConfirmed -= Acquired; _service.ActivationConfirmed -= Activated; }
            _service = service;
            if (_service != null) { _service.SelectionConfirmed += Acquired; _service.ActivationConfirmed += Activated; }
        }
        private void Acquired(BlessingSelection selection) => Confirm();
        private void Activated(BlessingDefinition definition) => Confirm();
        private void Awake() => EnsureInitialized();
        private void EnsureInitialized()
        {
            if (_ui != null) return;
            _ui = gameObject.AddComponent<AudioSource>();
            _ui.playOnAwake = false; _ui.spatialBlend = 0; _ui.priority = 64;
            _heart = gameObject.AddComponent<AudioSource>();
            _heart.playOnAwake = false; _heart.spatialBlend = 0; _heart.loop = true; _heart.priority = 32;
            _confirm = Tone("Whisper UI confirm", 440f, .09f);
            _cancel = Tone("Whisper UI cancel", 220f, .07f);
            _heartbeat = Heartbeat(); _heart.clip = _heartbeat;
        }
        public void Confirm() { EnsureInitialized(); if (isActiveAndEnabled) _ui.PlayOneShot(_confirm, .14f * PresentationSettings.EffectsVolume); }
        public void Cancel() { EnsureInitialized(); if (isActiveAndEnabled) _ui.PlayOneShot(_cancel, .10f * PresentationSettings.EffectsVolume); }
        public void Refresh(int san, bool paused)
        {
            EnsureInitialized();
            var band = SanFeedbackModel.Band(san);
            var audible = band != SanBand.Clear && !paused && PresentationSettings.EffectsVolume > 0;
            _heart.volume = (band == SanBand.Anxious ? .08f : band == SanBand.Hallucinating ? .12f : .18f) * PresentationSettings.EffectsVolume;
            _heart.pitch = band == SanBand.Anxious ? .85f : band == SanBand.Hallucinating ? 1f : 1.2f;
            if (audible && !_heart.isPlaying) _heart.Play();
            else if (!audible && _heart.isPlaying) _heart.Stop();
        }
        private static AudioClip Tone(string name, float frequency, float seconds)
        {
            const int rate = 22050;
            var data = new float[Mathf.CeilToInt(rate * seconds)];
            for (var i = 0; i < data.Length; i++)
            {
                var t = (float)i / rate;
                data[i] = Mathf.Sin(2 * Mathf.PI * frequency * t) * Mathf.Sin(Mathf.PI * i / data.Length) * .25f;
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        private static AudioClip Heartbeat()
        {
            const int rate = 22050;
            var data = new float[rate];
            for (var i = 0; i < data.Length; i++)
            {
                var t = (float)i / rate;
                for (var beat = 0; beat < 2; beat++)
                {
                    var start = beat == 0 ? .02f : .19f;
                    var age = t - start;
                    if (age >= 0 && age < .12f) data[i] += Mathf.Sin(2 * Mathf.PI * 65 * age) * Mathf.Sin(Mathf.PI * age / .12f) * .35f;
                }
            }
            var clip = AudioClip.Create("Whisper San heartbeat", data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        private void OnDisable() { Bind(null); if (_ui != null) _ui.Stop(); if (_heart != null) _heart.Stop(); }
        private void OnDestroy()
        {
            if (_confirm != null) Destroy(_confirm);
            if (_cancel != null) Destroy(_cancel);
            if (_heartbeat != null) Destroy(_heartbeat);
        }
    }
}
