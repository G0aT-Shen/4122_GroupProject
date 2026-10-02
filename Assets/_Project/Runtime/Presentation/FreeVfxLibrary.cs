using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Deterministic frame order for the normalized CC0 library.</summary>
    public static class FreeVfxLibrary
    {
        private static readonly Dictionary<string, Sprite[]> Cache = new();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Cache.Clear();

        public static Sprite[] Load(string name)
        {
            if (Cache.TryGetValue(name, out var frames)) return frames;
            frames = Resources.LoadAll<Sprite>("FreeVisuals/VFX/" + name);
            if (frames.Length == 0) return null;
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            Cache[name] = frames;
            return frames;
        }
    }
}
