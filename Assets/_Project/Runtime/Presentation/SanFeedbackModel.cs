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

        internal static string ObscureText(string text)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= 1) return text;
            char[] output = null;
            bool inTag = false;
            int wordCharacters = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<' && text.IndexOf('>', i + 1) >= 0) inTag = true;
                if (inTag)
                {
                    if (c == '>') inTag = false;
                    continue;
                }
                if (!char.IsLetterOrDigit(c)) continue;
                if (wordCharacters++ % 6 != 1 || ((c >= 'A' && c <= 'Z') && text.Length < 5)) continue;
                output ??= text.ToCharArray();
                output[i] = '░';
            }
            return output == null ? text : new string(output);
        }

        public static string ObscureHint(string hint, int san, SanEffectIntensity intensity, bool suppressed)
        {
            if (suppressed || san >= 50 || intensity != SanEffectIntensity.Medium || string.IsNullOrEmpty(hint)) return hint;
            return ObscureText(hint);
        }
    }
}
