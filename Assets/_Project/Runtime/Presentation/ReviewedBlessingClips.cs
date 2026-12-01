using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Reviewed native-rate flipbooks, loaded on first use by each blessing.</summary>
    public static class ReviewedBlessingClips
    {
        public const string Prefix = "ReviewedBlessings/";
        public const string FireTail = Prefix + "fire-tail";
        public const string Curse = Prefix + "curse";
        public const string ReverseClock = Prefix + "reverse-clock";

        [Serializable]
        public sealed class Clip
        {
            public string name;
            public int count, fps;
            public float duration;
            [NonSerialized] private Sprite[] _frames;

            public Sprite[] Frames
            {
                get
                {
                    if (_frames != null) return _frames;
                    var frames = Resources.LoadAll<Sprite>(Prefix + name);
                    if (frames.Length != count)
                    {
                        Debug.LogError("Incomplete reviewed blessing flipbook " + name);
                        return null;
                    }
                    Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                    _frames = frames;
                    return _frames;
                }
            }
        }

        [Serializable] private sealed class Manifest { public Clip[] clips; }
        private static Dictionary<string, Clip> _clips;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => _clips = null;

        public static Clip Get(string resource)
        {
            if (resource == null || !resource.StartsWith(Prefix, StringComparison.Ordinal)) return null;
            if (_clips == null)
            {
                var asset = Resources.Load<TextAsset>(Prefix + "clips");
                _clips = new Dictionary<string, Clip>(StringComparer.Ordinal);
                if (asset == null) { Debug.LogError("Missing reviewed blessing clips"); return null; }
                foreach (var clip in JsonUtility.FromJson<Manifest>(asset.text).clips)
                    _clips.Add(Prefix + clip.name, clip);
            }
            return _clips.TryGetValue(resource, out var found) ? found : null;
        }
    }
}
