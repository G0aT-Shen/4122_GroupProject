using System;

namespace Whisper.Presentation
{
    /// <summary>Maps visual landmarks to combat time; never changes hit windows or damage.</summary>
    public static class ActionPack04Sampling
    {
        public static int EndFrame(ActionPack04Library.ClipSpec spec) => spec.endFrame > 0 ? spec.endFrame : spec.count - 1;
        public static float Duration(ActionPack04Library.ClipSpec spec) => spec.playbackDuration > 0
            ? spec.playbackDuration : (EndFrame(spec) - spec.startFrame + 1) / spec.fps;

        private static int Between(int from, int to, float progress)
            // Float phase arithmetic can fall just below an exact source-frame boundary.
            => Math.Max(from, Math.Min(to, (int)Math.Floor(from + (to - from) * Math.Max(0, Math.Min(1, progress)) + .00001)));
        private static void Time(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0) throw new ArgumentOutOfRangeException(name);
        }
        public static int TimedFrame(ActionPack04Library.ClipSpec spec, float age)
        {
            Time(age, nameof(age));
            int span = EndFrame(spec) - spec.startFrame + 1;
            return Math.Min(EndFrame(spec), spec.startFrame + (int)Math.Floor(span * Math.Min(1, age / Duration(spec))));
        }
        public static int AttackFrame(ActionPack04Library.ClipSpec spec, float elapsed, float windup, float active, float recovery)
        {
            Time(elapsed, nameof(elapsed)); Time(windup, nameof(windup)); Time(active, nameof(active)); Time(recovery, nameof(recovery));
            if (elapsed >= windup + active + recovery) return EndFrame(spec);
            if (elapsed < windup) return Between(spec.startFrame, spec.contactFrame, elapsed / windup);
            if (elapsed < windup + active) return Between(spec.contactFrame, spec.activeEndFrame, (elapsed - windup) / active);
            return recovery > 0 ? Between(spec.activeEndFrame, EndFrame(spec), (elapsed - windup - active) / recovery) : EndFrame(spec);
        }
    }
}
