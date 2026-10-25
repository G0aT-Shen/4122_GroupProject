using System;

namespace Whisper.Presentation
{
    /// <summary>Shared C12 phase boundaries. Frame numbers refer to dedicated authored poses.</summary>
    public static class AssemblyTimeline
    {
        public const float FirstDuration = 3.4f, RepeatDuration = 1.2f;
        public static int HeroFrame(float progress)
        {
            var p = Clamp(progress);
            if (p < .10f) return 0; // rest
            if (p < .20f) return 1; // offer
            if (p < .46f) return 2; // hold for doctor's tool
            if (p < .58f) return 3; // joint locks
            if (p < .68f) return 4; // raise
            if (p < .79f) return 5; // flex once
            if (p < .90f) return 6; // extend/lower
            return 7;              // rest
        }
        public static int DoctorFrame(float progress, int count)
        {
            if (count < 2) throw new ArgumentOutOfRangeException(nameof(count));
            var p = Clamp(progress);
            // Reach/tool/withdraw completes before the hero's single flex.
            float source = p < .20f ? p / .20f * .25f :
                p < .46f ? .25f + (p - .20f) / .26f * .35f :
                p < .58f ? .60f + (p - .46f) / .12f * .40f : 1f;
            return Math.Min(count - 1, (int)(source * (count - 1) + .00001f));
        }
        public static float CameraPush(float progress)
        {
            var p = Math.Min(1f, Clamp(progress) / .18f);
            return p * p * (3f - 2f * p);
        }
        private static float Clamp(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
            return Math.Max(0, Math.Min(1, value));
        }
    }
}
