using System;

namespace Whisper.Presentation
{
    public enum SanBand { Clear, Anxious, Hallucinating, Mad, Collapsed }

    /// <summary>Absolute San bands; independent of the Boss gate and blessing rarity ratios.</summary>
    public static class SanFeedbackModel
    {
        public static SanBand Band(int san) => san <= 0 ? SanBand.Collapsed : san < 25 ? SanBand.Mad :
            san < 50 ? SanBand.Hallucinating : san < 75 ? SanBand.Anxious : SanBand.Clear;
        public static string Name(SanBand band) => band switch
        {
            SanBand.Clear => "清明", SanBand.Anxious => "焦虑", SanBand.Hallucinating => "幻视",
            SanBand.Mad => "疯狂", SanBand.Collapsed => "崩溃", _ => throw new ArgumentOutOfRangeException(nameof(band))
        };
        public static float Strength(int san, SanEffectIntensity intensity)
        {
            if (intensity == SanEffectIntensity.Off) return 0;
            var strength = Band(san) switch
            {
                SanBand.Anxious => .2f, SanBand.Hallucinating => .4f,
                SanBand.Mad => .65f, SanBand.Collapsed => .8f, _ => 0f
            };
            return intensity == SanEffectIntensity.Low ? strength * .45f : strength;
        }

        public static string ObscureHint(string hint, int san, SanEffectIntensity intensity, bool suppressed)
        {
            if (suppressed || san >= 50 || intensity != SanEffectIntensity.Medium || string.IsNullOrEmpty(hint)) return hint;
            var chars = hint.ToCharArray();
            // Stable missing strokes, never flashing; preserve key names, punctuation and the readable majority.
            for (var i = 4; i < chars.Length; i += 7)
                if ((chars[i] >= '\u4e00' && chars[i] <= '\u9fff') ||
                    (i + 1 < chars.Length && char.IsLower(chars[i]) && char.IsLetter(chars[i - 1]) && char.IsLetter(chars[i + 1])))
                    chars[i] = '░';
            return new string(chars);
        }
    }
}
