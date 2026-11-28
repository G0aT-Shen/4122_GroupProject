using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Enemy;

namespace Whisper.Presentation
{
    public static class BishopAttackFrames
    {
        [Serializable] private sealed class Manifest { public Clip[] clips; }
        [Serializable] public sealed class Clip
        {
            public string attack, direction;
            public int frameCount, windupFrames, activeFrames, recoveryFrames;
            public float windup, active, recovery;
            [NonSerialized] public Sprite[] Frames;
            public float Duration => windup + active + recovery;
            public int FrameAt(float elapsed)
            {
                if (elapsed < windup) return Mathf.Min(windupFrames - 1, Mathf.FloorToInt(elapsed / windup * windupFrames));
                if (elapsed < windup + active) return windupFrames + Mathf.Min(activeFrames - 1,
                    Mathf.FloorToInt((elapsed - windup) / active * activeFrames));
                return windupFrames + activeFrames + Mathf.Clamp(
                    Mathf.FloorToInt((elapsed - windup - active) / recovery * recoveryFrames), 0, recoveryFrames - 1);
            }
        }
        private static Dictionary<string, Clip> _clips;
        private static bool _ready;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _clips = null; _ready = false; }
        public static string Name(BishopAttackKind kind) => kind == BishopAttackKind.Sweep ? "sweep" :
            kind == BishopAttackKind.Thrust ? "thrust" : "brine_cast";
        public static bool Ready
        {
            get
            {
                if (_clips != null) return _ready;
                _clips = new Dictionary<string, Clip>();
                var json = Resources.Load<TextAsset>("BishopP1Attacks/clips");
                if (json == null) return false;
                var manifest = JsonUtility.FromJson<Manifest>(json.text);
                if (manifest?.clips == null || manifest.clips.Length != 9) return false;
                foreach (var clip in manifest.clips)
                {
                    var key = clip.attack + "_" + clip.direction;
                    clip.Frames = Resources.LoadAll<Sprite>("BishopP1Attacks/" + key);
                    Array.Sort(clip.Frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                    if (clip.frameCount != clip.Frames.Length || clip.frameCount != clip.windupFrames + clip.activeFrames + clip.recoveryFrames ||
                        clip.windup <= 0 || clip.active <= 0 || clip.recovery <= 0) return false;
                    _clips.Add(key, clip);
                }
                foreach (var attack in new[] { "sweep", "thrust", "brine_cast" })
                    foreach (var direction in new[] { "n", "s", "e" })
                        if (!_clips.ContainsKey(attack + "_" + direction)) return false;
                return _ready = true;
            }
        }
        public static Clip Get(BishopAttackKind kind, string direction) => Ready &&
            _clips.TryGetValue(Name(kind) + "_" + (direction == "w" ? "e" : direction), out var clip) ? clip : null;
    }
}
