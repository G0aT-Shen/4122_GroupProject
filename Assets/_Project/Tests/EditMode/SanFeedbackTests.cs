using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class SanFeedbackTests
    {
        [TestCase("combat", 49, true)] [TestCase("elite", 24, true)] [TestCase("boss", 1, true)]
        [TestCase("combat", 50, false)] [TestCase("combat", 0, true)] [TestCase("rest", 20, false)]
        [TestCase("shop", 20, false)] [TestCase("treasure", 20, false)] [TestCase("entrance", 20, false)]
        public void ApparitionsRespectThresholdsAndSafeRooms(string room, int san, bool expected)
        {
            Assert.That(SanVisualFeedback.AllowsApparitions(room, san, SanEffectIntensity.Medium), Is.EqualTo(expected));
            Assert.That(SanVisualFeedback.AllowsApparitions(room, san, SanEffectIntensity.Off), Is.False);
        }

        [TestCase(0, -1, 0)] [TestCase(-1, -1, 1)] [TestCase(-1, 0, 2)] [TestCase(-1, 1, 3)]
        [TestCase(0, 1, 4)] [TestCase(1, 1, 5)] [TestCase(1, 0, 6)] [TestCase(1, -1, 7)]
        public void ApparitionFacingCoversTheFullTurnTowardThePlayer(float x, float y, int expected)
            => Assert.That(SanVisualFeedback.FacingDirection(new Vector2(x, y)), Is.EqualTo(expected));

        [Test] public void ApparitionFacingHoldsAcrossSmallBoundaryMotionAndOverlappingPositions()
        {
            static Vector2 Toward(float degrees) => new Vector2(-Mathf.Sin(degrees * Mathf.Deg2Rad), -Mathf.Cos(degrees * Mathf.Deg2Rad));
            Assert.That(SanVisualFeedback.FacingDirection(Toward(24), 0), Is.Zero, "Crossing a 22.5-degree seam slightly must not flicker");
            Assert.That(SanVisualFeedback.FacingDirection(Toward(31), 0), Is.EqualTo(1));
            Assert.That(SanVisualFeedback.FacingDirection(Toward(22), 1), Is.EqualTo(1), "Returning across the seam slightly keeps the new view");
            Assert.That(SanVisualFeedback.FacingDirection(Toward(14), 1), Is.Zero);
            Assert.That(SanVisualFeedback.FacingDirection(Toward(359), 0), Is.Zero, "The south seam wraps continuously");
            Assert.That(SanVisualFeedback.FacingDirection(Vector2.zero, 6), Is.EqualTo(6));
        }

        [Test] public void BothApparitionsShipEightSeparateDirectionalSprites()
        {
            var loaded = new System.Collections.Generic.HashSet<Sprite>();
            var textures = new System.Collections.Generic.HashSet<Texture2D>();
            foreach (var type in new[] { "drowned_ghost", "impossible_witness" })
                foreach (var direction in new[] { "s", "sw", "w", "nw", "n", "ne", "e", "se" })
                {
                    var path = "SanVisions/" + type + "_" + direction;
                    var sprite = Resources.Load<Sprite>(path);
                    Assert.That(sprite, Is.Not.Null, "Missing authored view: " + path);
                    Assert.That(loaded.Add(sprite), Is.True, "Directions must resolve to distinct art assets");
                    Assert.That(textures.Add(sprite.texture), Is.True, "Each generated view must have its own imported PNG");
                    Assert.That(sprite.texture.filterMode, Is.EqualTo(FilterMode.Bilinear));
                }
            Assert.That(loaded.Count, Is.EqualTo(16));
        }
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
