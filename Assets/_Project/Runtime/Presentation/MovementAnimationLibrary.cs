using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Optional, independently authored movement directions; missing entries use the existing motions.</summary>
    public static class MovementAnimationLibrary
    {
        public const string ResourceRoot = "MovementFerry";
        [Serializable] public sealed class Manifest { public int version; public ClipSpec[] clips; }
        [Serializable] public sealed class ClipSpec
        {
            public string action, direction, resource, source;
            public int count;
            public float fps;
            public bool loop;
        }
        public sealed class Clip
        {
            public ClipSpec Spec { get; }
            public Sprite[] Frames { get; }
            public float Duration => Frames.Length / Spec.fps;
            public Clip(ClipSpec spec, Sprite[] frames) { Spec = spec; Frames = frames; }
            public int Frame(float age, float duration = 0)
            {
                if (float.IsNaN(age) || age < 0) age = 0;
                if (Spec.loop) return Mathf.FloorToInt(Mathf.Repeat(age, Duration) * Spec.fps) % Frames.Length;
                return Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(age / Mathf.Max(.001f, duration > 0 ? duration : Duration)) * Frames.Length), 0, Frames.Length - 1);
            }
        }
        private static Dictionary<string, ClipSpec> _specs;
        private static Dictionary<string, Clip> _clips;
        private static HashSet<string> _rejected;
        private static bool _loaded;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _loaded = false; _specs = null; _clips = null; _rejected = null; }
        public static void Validate(Manifest manifest)
        {
            if (manifest == null || manifest.version != 1 || manifest.clips == null || manifest.clips.Length == 0)
                throw new InvalidOperationException("Expected movement manifest version 1.");
            var ids = new HashSet<string>();
            foreach (var spec in manifest.clips)
            {
                if (spec == null || (spec.action != "dash" && spec.action != "run" && spec.action != "walk") ||
                    Array.IndexOf(new[] { "e", "ne", "n", "nw", "w", "sw", "s", "se" }, spec.direction) < 0 ||
                    spec.resource != ResourceRoot + "/" + spec.action + "_" + spec.direction || spec.count < 2 || spec.count > 240 ||
                    float.IsNaN(spec.fps) || float.IsInfinity(spec.fps) || spec.fps <= 0 || spec.fps > 60 ||
                    spec.loop != (spec.action != "dash") || !ids.Add(spec.action + "_" + spec.direction))
                    throw new InvalidOperationException("Invalid or duplicate movement direction.");
            }
        }
        public static bool TryGet(string action, Vector2 facing, out Clip clip)
        {
            EnsureLoaded(); clip = null;
            var id = action + "_" + ActionPack04Library.Direction(facing.x, facing.y);
            if (_specs == null || !_specs.TryGetValue(id, out var spec) || _rejected.Contains(id)) return false;
            if (_clips.TryGetValue(id, out clip)) return true;
            try
            {
                var frames = Resources.LoadAll<Sprite>(spec.resource);
                Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                if (frames.Length != spec.count) throw new InvalidOperationException("Movement frame count mismatch: " + id);
                foreach (var frame in frames)
                    if (frame.rect.size != new Vector2(256, 160) || !Mathf.Approximately(frame.pixelsPerUnit, 48) ||
                        Vector2.Distance(frame.pivot, new Vector2(128, 28)) > .01f)
                        throw new InvalidOperationException("Expected movement 256x160 PPU48 foot pivot: " + id);
                clip = new Clip(spec, frames); _clips.Add(id, clip); return true;
            }
            catch (Exception error)
            { _rejected.Add(id); clip = null; Debug.LogWarning("[Movement] " + error.Message); return false; }
        }
        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            var text = Resources.Load<TextAsset>(ResourceRoot + "/movement-manifest");
            if (text == null) return;
            try
            {
                var manifest = JsonUtility.FromJson<Manifest>(text.text); Validate(manifest);
                _specs = new Dictionary<string, ClipSpec>(); _clips = new Dictionary<string, Clip>(); _rejected = new HashSet<string>();
                foreach (var spec in manifest.clips) _specs.Add(spec.action + "_" + spec.direction, spec);
            }
            catch (Exception error) { _specs = null; Debug.LogWarning("[Movement] " + error.Message); }
        }
    }
}
