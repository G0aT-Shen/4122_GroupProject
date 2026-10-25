using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Eight-direction delivery. Technical integration and art approval are separate states.</summary>
    public static class ActionPack04Library
    {
        public const string ResourceRoot = "ActionPack04";
        private static readonly string[] Directions = { "e", "ne", "n", "nw", "w", "sw", "s", "se" };
        private static readonly string[] Actions = { "death", "interact", "whirl", "rend" };
        [Serializable] public sealed class Manifest
        {
            public int version;
            public bool keyframesApproved, integrationReady;
            public ClipSpec[] clips;
        }
        [Serializable] public sealed class ClipSpec
        {
            public string action, direction, resource, sourceFrames;
            public int count, contactFrame, activeEndFrame, startFrame, endFrame;
            public float fps, playbackDuration;
            public bool approved, integrationReady;
        }
        public sealed class Clip
        {
            public ClipSpec Spec { get; }
            public Sprite[] Frames { get; }
            public float Duration => ActionPack04Sampling.Duration(Spec);
            public Clip(ClipSpec spec, Sprite[] frames) { Spec = spec; Frames = frames; }
        }
        private static Dictionary<string, Clip> _clips;
        private static Dictionary<string, ClipSpec> _specs;
        private static HashSet<string> _rejected;
        private static bool _loaded;
        public static int LoadedClipCount => _clips?.Count ?? 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _loaded = false; _clips = null; _specs = null; _rejected = null; }

        public static string Direction(float x, float y)
        {
            if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y))
                throw new ArgumentException("Facing must be finite.");
            if (x == 0 && y == 0) return "s";
            var angle = (Math.Atan2(y, x) * 180 / Math.PI + 382.5) % 360;
            return Directions[(int)(angle / 45)];
        }
        public static void Validate(Manifest manifest)
        {
            if (manifest == null || (manifest.version != 1 && manifest.version != 2) ||
                manifest.clips == null || manifest.clips.Length == 0)
                throw new InvalidOperationException("Expected a version 1 or 2 action delivery.");
            bool integrated = manifest.version == 2 && manifest.integrationReady;
            if (!manifest.keyframesApproved && !integrated)
                throw new InvalidOperationException("Art approval or explicit version 2 technical integration is required.");
            var ids = new HashSet<string>(); var actions = new HashSet<string>();
            foreach (var spec in manifest.clips)
            {
                if (spec == null || (!spec.approved && !(integrated && spec.integrationReady)) || Array.IndexOf(Actions, spec.action) < 0 ||
                    Array.IndexOf(Directions, spec.direction) < 0 || spec.count < 2 || spec.count > 9999 ||
                    float.IsNaN(spec.fps) || float.IsInfinity(spec.fps) || spec.fps <= 0 || spec.fps > 60 ||
                    spec.resource != ResourceRoot + "/" + spec.action + "_" + spec.direction)
                    throw new InvalidOperationException("Invalid or unapproved action clip.");
                if (spec.startFrame < 0 || spec.startFrame >= spec.count || spec.endFrame < 0 ||
                    ActionPack04Sampling.EndFrame(spec) <= spec.startFrame || ActionPack04Sampling.EndFrame(spec) >= spec.count ||
                    float.IsNaN(spec.playbackDuration) || float.IsInfinity(spec.playbackDuration) || spec.playbackDuration < 0)
                    throw new InvalidOperationException("Invalid action playback span or duration.");
                if (!ids.Add(spec.action + "_" + spec.direction)) throw new InvalidOperationException("Duplicate action direction.");
                if ((spec.action == "whirl" || spec.action == "rend") && (spec.contactFrame < spec.startFrame ||
                    spec.activeEndFrame < spec.contactFrame || spec.activeEndFrame > ActionPack04Sampling.EndFrame(spec)))
                    throw new InvalidOperationException("Attack clips need valid contact/end frame markers.");
                actions.Add(spec.action);
            }
            foreach (var action in actions)
                foreach (var direction in Directions)
                    if (!ids.Contains(action + "_" + direction)) throw new InvalidOperationException("Missing " + action + "_" + direction);
        }
        public static bool TryGet(string action, Vector2 facing, out Clip clip)
        {
            EnsureLoaded(); clip = null;
            var id = action + "_" + Direction(facing.x, facing.y);
            if (_specs == null || !_specs.TryGetValue(id, out var spec) || _rejected.Contains(id)) return false;
            if (_clips.TryGetValue(id, out clip)) return true;
            try
            {
                // Load only the direction that is actually used; avoid loading all 3,872 textures at startup.
                var frames = Resources.LoadAll<Sprite>(spec.resource);
                Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                if (frames.Length != spec.count) throw new InvalidOperationException("Frame count mismatch: " + spec.resource);
                foreach (var frame in frames)
                    if (frame.rect.width != 256 || frame.rect.height != 160 || !Mathf.Approximately(frame.pixelsPerUnit, 48) ||
                        Vector2.Distance(frame.pivot, new Vector2(128, 28)) > .01f)
                        throw new InvalidOperationException("Expected 256x160, PPU48, foot pivot(128,28): " + frame.name);
                clip = new Clip(spec, frames); _clips.Add(id, clip);
                return true;
            }
            catch (Exception error)
            {
                _rejected.Add(id); clip = null;
                Debug.LogWarning("[Action Pack 04] Clip rejected: " + error.Message);
                return false;
            }
        }
        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            var source = Resources.Load<TextAsset>(ResourceRoot + "/manifest");
            if (source == null) return;
            try
            {
                var manifest = JsonUtility.FromJson<Manifest>(source.text); Validate(manifest);
                var specs = new Dictionary<string, ClipSpec>();
                foreach (var spec in manifest.clips)
                    specs.Add(spec.action + "_" + spec.direction, spec);
                _specs = specs; _clips = new Dictionary<string, Clip>(); _rejected = new HashSet<string>();
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Action Pack 04] Optional clips rejected: " + error.Message);
            }
        }
    }
}
