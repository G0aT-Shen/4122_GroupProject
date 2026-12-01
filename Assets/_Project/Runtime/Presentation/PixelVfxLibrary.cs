using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Native 48 PPU flipbooks. Direction and size are drawn into the frames.</summary>
    public static class PixelVfxLibrary
    {
        [Serializable] private sealed class Clip { public string name, resource; public int count; }
        [Serializable] private sealed class Manifest { public Clip[] clips; }
        private static readonly Dictionary<string, Sprite[]> Frames = new();
        private static bool _loaded;
        public static bool Ready { get { EnsureLoaded(); return Frames.Count > 0; } }
        public static int ClipCount { get { EnsureLoaded(); return Frames.Count; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Frames.Clear(); _loaded = false; }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            var asset = Resources.Load<TextAsset>("PixelVfxTrial/manifest");
            if (asset == null)
            {
                Debug.LogError("[Pixel VFX] Missing effect manifest.");
                return;
            }
            try
            {
                var manifest = JsonUtility.FromJson<Manifest>(asset.text);
                if (manifest?.clips == null || manifest.clips.Length == 0) return;
                foreach (var clip in manifest.clips)
                {
                    if (clip == null || string.IsNullOrEmpty(clip.name) || string.IsNullOrEmpty(clip.resource))
                        throw new ArgumentException("Invalid clip entry");
                    var frames = Resources.LoadAll<Sprite>(clip.resource);
                    if (frames.Length != clip.count || clip.count <= 0)
                        throw new ArgumentException("Incomplete flipbook " + clip.name);
                    Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                    Frames.Add(clip.name, frames);
                }
            }
            catch (ArgumentException issue)
            {
                Frames.Clear();
                Debug.LogError("[Pixel VFX] " + issue.Message);
            }
        }

        public static Sprite[] Load(string name)
        {
            var reviewed = ReviewedBlessingClips.Get(name);
            if (reviewed != null) return reviewed.Frames;
            EnsureLoaded(); return Frames.TryGetValue(name, out var frames) ? frames : null;
        }

        public static Sprite[] Directional(string name, Vector2 direction)
        {
            var sector = ((Mathf.RoundToInt(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg / 45f) % 8) + 8) % 8;
            return Load(name + "_" + sector);
        }
    }
}
