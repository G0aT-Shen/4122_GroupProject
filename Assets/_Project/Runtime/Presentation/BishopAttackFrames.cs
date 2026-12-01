using System;
using System.Collections;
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
        private static int _generation;
        public static bool IsLoaded => _ready;
        public static void Release() { _generation++; _clips = null; _ready = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Release();
        public static string Name(BishopAttackKind kind) => kind == BishopAttackKind.Sweep ? "sweep" :
            kind == BishopAttackKind.Thrust ? "thrust" : "brine_cast";
        public static bool Ready
        {
            get
            {
                if (!_ready) { var load = Prepare(); while (load.MoveNext()) { } }
                return _ready;
            }
        }

        // One authored clip per frame under the transition cover. Publish only a complete cache.
        public static IEnumerator Prepare()
        {
            if (_ready) yield break;
            int generation = _generation;
            var clips = new Dictionary<string, Clip>();
            var json = Resources.Load<TextAsset>("BishopP1Attacks/clips");
            if (json == null) yield break;
            var manifest = JsonUtility.FromJson<Manifest>(json.text);
            if (manifest?.clips == null || manifest.clips.Length != 9) yield break;
            foreach (var clip in manifest.clips)
            {
                var key = clip.attack + "_" + clip.direction;
                clip.Frames = Resources.LoadAll<Sprite>("BishopP1Attacks/" + key);
                Array.Sort(clip.Frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                if (clip.frameCount != clip.Frames.Length || clip.frameCount != clip.windupFrames + clip.activeFrames + clip.recoveryFrames ||
                    clip.windup <= 0 || clip.active <= 0 || clip.recovery <= 0) yield break;
                clips.Add(key, clip);
                yield return null;
                if (generation != _generation) yield break;
            }
            foreach (var attack in new[] { "sweep", "thrust", "brine_cast" })
                foreach (var direction in new[] { "n", "s", "e" })
                    if (!clips.ContainsKey(attack + "_" + direction)) yield break;
            if (generation != _generation) yield break;
            _clips = clips;
            _ready = true;
        }
        public static Clip Get(BishopAttackKind kind, string direction) => Ready &&
            _clips.TryGetValue(Name(kind) + "_" + (direction == "w" ? "e" : direction), out var clip) ? clip : null;
    }
}
