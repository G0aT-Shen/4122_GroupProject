using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class SanFeedbackTests
    {
        [TestCase(100, SanBand.Clear)] [TestCase(75, SanBand.Clear)]
        [TestCase(74, SanBand.Anxious)] [TestCase(50, SanBand.Anxious)]
        [TestCase(49, SanBand.Hallucinating)] [TestCase(25, SanBand.Hallucinating)]
        [TestCase(24, SanBand.Mad)] [TestCase(1, SanBand.Mad)] [TestCase(0, SanBand.Collapsed)]
        public void AbsoluteSanBoundaries(int san, SanBand band) => Assert.That(SanFeedbackModel.Band(san), Is.EqualTo(band));
        [Test] public void OffRemovesOverlayAndLowIsStrictlyWeaker()
        {
            foreach (var san in new[] { 0, 1, 24, 25, 49, 50, 74 })
            {
                Assert.That(SanFeedbackModel.Strength(san, SanEffectIntensity.Off), Is.Zero);
                Assert.That(SanFeedbackModel.Strength(san, SanEffectIntensity.Low),
                    Is.LessThan(SanFeedbackModel.Strength(san, SanEffectIntensity.Medium)));
            }
        }
        [Test] public void SettingsClampAndKeepPresentationPreferencesSeparate()
        {
            var keys = new[] { "Master", "Effects", "Shake", "San" };
            var existed = new bool[keys.Length];
            var master = PlayerPrefs.GetFloat(PresentationSettings.Prefix + "Master", 1f);
            var effects = PlayerPrefs.GetFloat(PresentationSettings.Prefix + "Effects", .8f);
            var shake = PlayerPrefs.GetInt(PresentationSettings.Prefix + "Shake", 1);
            var san = PlayerPrefs.GetInt(PresentationSettings.Prefix + "San", 2);
            for (var i = 0; i < keys.Length; i++) existed[i] = PlayerPrefs.HasKey(PresentationSettings.Prefix + keys[i]);
            var originalListener = AudioListener.volume;
            try
            {
                PresentationSettings.SetMasterVolume(2); Assert.That(PresentationSettings.MasterVolume, Is.EqualTo(1));
                PresentationSettings.SetEffectsVolume(-2); Assert.That(PresentationSettings.EffectsVolume, Is.Zero);
                PresentationSettings.SetScreenShake(false); Assert.That(PresentationSettings.ScreenShake, Is.False);
                PresentationSettings.SetSanIntensity(SanEffectIntensity.Off);
                Assert.That(PresentationSettings.SanIntensity, Is.EqualTo(SanEffectIntensity.Off));
                PresentationSettings.SetMasterVolume(float.NaN); Assert.That(PresentationSettings.MasterVolume, Is.EqualTo(1));
            }
            finally
            {
                PlayerPrefs.SetFloat(PresentationSettings.Prefix + "Master", master);
                PlayerPrefs.SetFloat(PresentationSettings.Prefix + "Effects", effects);
                PlayerPrefs.SetInt(PresentationSettings.Prefix + "Shake", shake);
                PlayerPrefs.SetInt(PresentationSettings.Prefix + "San", san);
                for (var i = 0; i < keys.Length; i++) if (!existed[i]) PlayerPrefs.DeleteKey(PresentationSettings.Prefix + keys[i]);
                AudioListener.volume = originalListener;
            }
        }
    }
}
