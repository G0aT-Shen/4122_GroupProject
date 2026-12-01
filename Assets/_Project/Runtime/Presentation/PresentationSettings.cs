using System;
using UnityEngine;

namespace Whisper.Presentation
{
    public enum SanEffectIntensity { Off, Low, Medium }

    /// <summary>Local presentation preferences only; never writes run or permanent progression.</summary>
    public static class PresentationSettings
    {
        public const string Prefix = "Whisper.Presentation.";
        public static event Action Changed;
        public static GameLanguage Language => (GameLanguage)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Language", 0), 0, 1);
        public static void SetLanguage(GameLanguage language)
        {
            var next = (GameLanguage)Mathf.Clamp((int)language, 0, 1);
            if (Language == next) return;
            PlayerPrefs.SetInt(Prefix + "Language", (int)next);
            PlayerPrefs.Save();
            GameLocalization.NotifyChanged();
            Changed?.Invoke();
        }
        public static float MasterVolume => ReadVolume("Master", 1f);
        public static float MusicVolume => ReadVolume("Music", .85f);
        public static float EffectsVolume => ReadVolume("Effects", .8f);
        public static float AmbienceVolume => ReadVolume("Ambience", .7f);
        public static float VoiceVolume => ReadVolume("Voice", .8f);
        public static bool ScreenShake => PlayerPrefs.GetInt(Prefix + "Shake", 1) != 0;
        public static bool LargeText => PlayerPrefs.GetInt(Prefix + "LargeText", 0) != 0;
        public static void SetLargeText(bool enabled) { PlayerPrefs.SetInt(Prefix + "LargeText", enabled ? 1 : 0); PlayerPrefs.Save(); Changed?.Invoke(); }
        public static SanEffectIntensity SanIntensity => (SanEffectIntensity)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "San", 2), 0, 2);

        private static float ReadVolume(string key, float fallback)
        {
            var value = PlayerPrefs.GetFloat(Prefix + key, fallback);
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp01(value);
        }
        public static void SetMasterVolume(float value) => SetVolume("Master", value);
        public static void SetMusicVolume(float value) => SetVolume("Music", value);
        public static void SetEffectsVolume(float value) => SetVolume("Effects", value);
        public static void SetAmbienceVolume(float value) => SetVolume("Ambience", value);
        public static void SetVoiceVolume(float value) => SetVolume("Voice", value);
        private static void SetVolume(string key, float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) return;
            PlayerPrefs.SetFloat(Prefix + key, Mathf.Clamp01(value));
            Apply();
        }
        public static void SetScreenShake(bool enabled)
        {
            PlayerPrefs.SetInt(Prefix + "Shake", enabled ? 1 : 0);
            Apply();
        }
        public static void SetSanIntensity(SanEffectIntensity value)
        {
            PlayerPrefs.SetInt(Prefix + "San", Mathf.Clamp((int)value, 0, 2));
            Apply();
        }
        public static void Apply()
        {
            AudioListener.volume = MasterVolume;
            Changed?.Invoke();
        }
        public static void Save() => PlayerPrefs.Save();
    }
}
