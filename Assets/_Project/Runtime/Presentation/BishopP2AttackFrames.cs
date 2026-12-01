using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Enemy;

namespace Whisper.Presentation
{
    public static class BishopP2AttackFrames
    {
        [Serializable] public sealed class Part { public int frames; public float duration; }
        [Serializable] public sealed class Clip
        {
            public string key, attack, direction;
            public int frameCount;
            public float widthPixels;
            public Part[] parts;
            [NonSerialized] public Sprite[] Frames;
            public float Duration(float windup = -1) => Start(parts.Length, windup);
            public float Start(int part, float windup = -1)
            {
                float result = 0;
                for (int i = 0; i < part; i++) result += i == 0 && windup > 0 ? windup : parts[i].duration;
                return result;
            }
            public int FrameAt(float elapsed, float windup = -1)
            {
                int offset = 0;
                elapsed = Mathf.Max(0, elapsed);
                for (int i = 0; i < parts.Length; i++)
                {
                    float duration = i == 0 && windup > 0 ? windup : parts[i].duration;
                    if (elapsed < duration || i == parts.Length - 1)
                        return offset + Mathf.Clamp(Mathf.FloorToInt(elapsed / duration * parts[i].frames), 0, parts[i].frames - 1);
                    elapsed -= duration; offset += parts[i].frames;
                }
                return frameCount - 1;
            }
        }
        [Serializable] private sealed class Manifest { public Clip[] clips, effects; }
        private static Dictionary<string, Clip> _clips;
        private static bool _ready;
        private static int _generation;
        public static bool IsLoaded => _ready;
        public static void Release() { _generation++; _clips = null; _ready = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Release();
        public static string Name(BishopP2AttackKind kind) => kind switch
        {
            BishopP2AttackKind.DoubleSweep => "sweep_double",
            BishopP2AttackKind.Tentacle => "tentacle_cast",
            BishopP2AttackKind.Tide => "tide_call",
            _ => "bell_chant"
        };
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
            var json = Resources.Load<TextAsset>("BishopP2Attacks/clips");
            if (json == null) yield break;
            var manifest = JsonUtility.FromJson<Manifest>(json.text);
            if (manifest?.clips?.Length != 12 || manifest.effects?.Length != 3) yield break;
            foreach (var group in new[] { manifest.clips, manifest.effects }) foreach (var clip in group)
            {
                if (clip == null || string.IsNullOrEmpty(clip.key) || clip.parts == null || clips.ContainsKey(clip.key)) yield break;
                int count = 0;
                foreach (var part in clip.parts)
                { if (part.frames <= 0 || part.duration <= 0) yield break; count += part.frames; }
                clip.Frames = Resources.LoadAll<Sprite>("BishopP2Attacks/" + clip.key);
                Array.Sort(clip.Frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                if (count != clip.frameCount || count != clip.Frames.Length) yield break;
                clips.Add(clip.key, clip);
                yield return null;
                if (generation != _generation) yield break;
            }
            foreach (var kind in new[] { "sweep_double", "tentacle_cast", "tide_call", "bell_chant" })
                foreach (var direction in new[] { "n", "s", "e" })
                    if (!clips.ContainsKey(kind + "_" + direction)) yield break;
            foreach (var kind in new[] { "tentacle", "tide", "bell" }) if (!clips.ContainsKey("fx_" + kind)) yield break;
            if (generation != _generation) yield break;
            _clips = clips;
            _ready = true;
        }
        public static Clip Get(BishopP2AttackKind kind, string direction) => Ready &&
            _clips.TryGetValue(Name(kind) + "_" + (direction == "w" ? "e" : direction), out var clip) ? clip : null;
        public static Clip Effect(string kind) => Ready && _clips.TryGetValue("fx_" + kind, out var clip) ? clip : null;
    }
}
