using UnityEngine;
using Whisper.Core;

namespace Whisper.Presentation
{
    /// <summary>Mechanical accents played once when a tidehook attack becomes active.</summary>
    [DisallowMultipleComponent]
    public sealed class TidehookAudio : MonoBehaviour
    {
        private const int VoiceCount = 4;
        private const int VariantCount = 3;
        private const float PullGainDb = -10f;
        private const float ReleaseGainDb = -8f;
        private readonly AudioSource[] _voices = new AudioSource[VoiceCount];
        private readonly float[] _voiceGains = new float[VoiceCount];
        private readonly bool[] _resumeVoices = new bool[VoiceCount];
        private readonly AudioClip[] _pullClips = new AudioClip[VariantCount];
        private readonly AudioClip[] _releaseClips = new AudioClip[VariantCount];
        // Audio variation must not consume the gameplay's UnityEngine.Random sequence.
        private readonly System.Random _random = new System.Random();
        private Health _health;
        private int _pullCount, _releaseCount, _lastPull = -1, _lastRelease = -1, _nextVoice;
        private bool _paused;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _pullCount = LoadVariants("hook_pull_", _pullClips);
            _releaseCount = LoadVariants("hook_release_", _releaseClips);
            for (int i = 0; i < VoiceCount; i++)
            {
                var source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 0;
                source.dopplerLevel = 0;
                source.volume = 0;
                _voices[i] = source;
            }
        }

        private void OnEnable()
        {
            if (_health != null) _health.Died += StopAll;
            PresentationSettings.Changed += ApplyVolume;
            ApplyVolume();
        }

        private void OnDisable()
        {
            if (_health != null) _health.Died -= StopAll;
            PresentationSettings.Changed -= ApplyVolume;
            StopAll();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < VoiceCount; i++)
                if (_voices[i] != null) Destroy(_voices[i]);
        }

        private static int LoadVariants(string prefix, AudioClip[] clips)
        {
            int count = 0;
            for (int i = 1; i <= VariantCount; i++)
            {
                var clip = Resources.Load<AudioClip>("Audio/Harbor/" + prefix + i.ToString("00"));
                if (clip != null) clips[count++] = clip;
            }
            return count;
        }

        /// <summary>Combo indices are zero based; charged Q gains weight as charge approaches one.</summary>
        public void PlayAttack(int comboIndex, bool isSkill, float charge)
        {
            if (!isActiveAndEnabled || Time.timeScale <= 0 || (_health != null && _health.IsDead)) return;
            if (_paused) SetPaused(false);
            if (isSkill)
            {
                float strength = float.IsNaN(charge) || float.IsInfinity(charge) ? 0 : Mathf.Clamp01(charge);
                Play(_releaseClips, _releaseCount, ref _lastRelease,
                    Mathf.Lerp(ReleaseGainDb, -5f, strength), Mathf.Lerp(1.02f, .88f, strength));
            }
            else if (comboIndex == 1)
                Play(_pullClips, _pullCount, ref _lastPull, PullGainDb, 1f);
            else if (comboIndex == 2)
                Play(_releaseClips, _releaseCount, ref _lastRelease, ReleaseGainDb, .96f);
        }

        private void Play(AudioClip[] clips, int count, ref int previous, float gainDb, float pitch)
        {
            if (count == 0) return;
            int variant = 0;
            if (count > 1)
            {
                variant = _random.Next(previous >= 0 ? count - 1 : count);
                if (previous >= 0 && variant >= previous) variant++;
            }
            previous = variant;
            int index = _nextVoice;
            for (int i = 0; i < VoiceCount; i++)
            {
                int candidate = (_nextVoice + i) % VoiceCount;
                if (!_voices[candidate].isPlaying && !_resumeVoices[candidate]) { index = candidate; break; }
            }
            _nextVoice = (index + 1) % VoiceCount;
            var source = _voices[index];
            // A voice owns one clip and one pitch; a new strike never retunes an older voice.
            source.Stop();
            source.clip = clips[variant];
            source.pitch = pitch + (float)(_random.NextDouble() * .05 - .025);
            _voiceGains[index] = Mathf.Pow(10f, gainDb / 20f);
            source.volume = _voiceGains[index] * PresentationSettings.EffectsVolume;
            _resumeVoices[index] = false;
            source.Play();
        }

        private void Update()
        {
            // Hit stop uses the attack's private clock, so it never interrupts this audio.
            bool pause = Time.timeScale <= 0;
            if (pause != _paused) SetPaused(pause);
        }

        private void SetPaused(bool pause)
        {
            _paused = pause;
            for (int i = 0; i < VoiceCount; i++)
            {
                var source = _voices[i];
                if (source == null) continue;
                if (pause)
                {
                    _resumeVoices[i] = source.isPlaying;
                    if (_resumeVoices[i]) source.Pause();
                }
                else
                {
                    if (_resumeVoices[i]) source.UnPause();
                    _resumeVoices[i] = false;
                }
            }
        }

        private void ApplyVolume()
        {
            float effects = PresentationSettings.EffectsVolume;
            for (int i = 0; i < VoiceCount; i++)
                if (_voices[i] != null) _voices[i].volume = _voiceGains[i] * effects;
        }

        public void StopAll()
        {
            for (int i = 0; i < VoiceCount; i++)
            {
                if (_voices[i] != null) { _voices[i].Stop(); _voices[i].clip = null; }
                _resumeVoices[i] = false;
            }
            _paused = false;
        }
    }
}
