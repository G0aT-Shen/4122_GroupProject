using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Only missing diagonal combat poses; cardinal directions keep the existing library.</summary>
    public static class M2CharacterDiagonals
    {
        public const string ResourceRoot = "M2CharacterDiagonals";
        private static readonly string[] Actions = { "charge", "charge_release", "hit" };
        private static readonly string[] Directions = { "ne", "nw", "sw", "se" };
        [Serializable] public sealed class Manifest { public int version; public ClipSpec[] clips; }
        [Serializable] public sealed class ClipSpec
        {
            public string action, direction, resource, trailResource, source;
            public int count, contactFrame, activeEndFrame, trailPadX, trailPadY;
            public float fps;
            public float[] tipX, tipY;
            public bool[] visible;
        }
        public sealed class Clip
        {
            public ClipSpec Spec { get; }
            public Sprite[] Frames { get; }
            public Sprite[] Trails { get; }
            public float Duration => Frames.Length / Spec.fps;
            public Clip(ClipSpec spec, Sprite[] frames, Sprite[] trails)
            { Spec = spec; Frames = frames; Trails = trails; }
            public int Frame(float age, float duration = 0) => Mathf.Clamp(
                Mathf.FloorToInt(Mathf.Clamp01(age / Mathf.Max(.001f, duration > 0 ? duration : Duration)) * Frames.Length),
                0, Frames.Length - 1);
            public int AttackFrame(float age, float windup, float active, float recovery)
            {
                float frame = age < windup ? Mathf.Lerp(0, Spec.contactFrame, age / Mathf.Max(.001f, windup)) :
                    age < windup + active ? Mathf.Lerp(Spec.contactFrame, Spec.activeEndFrame, (age-windup) / Mathf.Max(.001f, active)) :
                    Mathf.Lerp(Spec.activeEndFrame, Frames.Length-1, (age-windup-active) / Mathf.Max(.001f, recovery));
                return Mathf.Clamp(Mathf.FloorToInt(frame), 0, Frames.Length-1);
            }
        }
        private static bool _loaded;
        private static Dictionary<string, ClipSpec> _specs;
        private static Dictionary<string, Clip> _clips;
        private static HashSet<string> _rejected;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _loaded = false; _specs = null; _clips = null; _rejected = null; }

        public static void Validate(Manifest manifest)
        {
            if (manifest == null || manifest.version != 1 || manifest.clips == null)
                throw new InvalidOperationException("Expected diagonal character manifest version 1.");
            var ids = new HashSet<string>();
            foreach (var spec in manifest.clips)
            {
                if (spec == null || Array.IndexOf(Actions, spec.action) < 0 || Array.IndexOf(Directions, spec.direction) < 0 ||
                    spec.count < 2 || spec.count > 60 || float.IsNaN(spec.fps) || float.IsInfinity(spec.fps) || spec.fps <= 0 || spec.fps > 60 ||
                    spec.resource != ResourceRoot + "/" + spec.action + "_" + spec.direction + "/frames" ||
                    !ids.Add(spec.action + "_" + spec.direction))
                    throw new InvalidOperationException("Invalid or duplicate diagonal character clip.");
                if (spec.action != "charge_release") continue;
                if (spec.trailPadX < 0 || spec.trailPadX > 128 || spec.trailPadY < 0 || spec.trailPadY > 96 ||
                    spec.contactFrame < 1 || spec.activeEndFrame < spec.contactFrame || spec.activeEndFrame >= spec.count ||
                    spec.trailResource != ResourceRoot + "/charge_release_" + spec.direction + "/trail" ||
                    spec.tipX?.Length != spec.count || spec.tipY?.Length != spec.count || spec.visible?.Length != spec.count)
                    throw new InvalidOperationException("Diagonal release requires frame-locked weapon markers.");
                for (int i = 0; i < spec.count; i++)
                    if (float.IsNaN(spec.tipX[i]) || float.IsInfinity(spec.tipX[i]) || spec.tipX[i] < 0 || spec.tipX[i] >= 256 ||
                        float.IsNaN(spec.tipY[i]) || float.IsInfinity(spec.tipY[i]) || spec.tipY[i] < 0 || spec.tipY[i] >= 160)
                        throw new InvalidOperationException("Invalid diagonal weapon point.");
            }
        }

        public static bool TryGet(string action, Vector2 facing, out Clip clip)
        {
            clip = null;
            if (Array.IndexOf(Actions, action) < 0) return false;
            var direction = ActionPack04Library.Direction(facing.x, facing.y);
            if (Array.IndexOf(Directions, direction) < 0) return false;
            EnsureLoaded();
            var id = action + "_" + direction;
            if (_specs == null || !_specs.TryGetValue(id, out var spec) || _rejected.Contains(id)) return false;
            if (_clips.TryGetValue(id, out clip)) return true;
            try
            {
                var frames = LoadFrames(spec.resource, spec.count);
                var trails = spec.action == "charge_release" ? LoadFrames(spec.trailResource, spec.count,spec.trailPadX,spec.trailPadY) : null;
                clip = new Clip(spec, frames, trails); _clips.Add(id, clip); return true;
            }
            catch (Exception error)
            {
                _rejected.Add(id); clip = null;
                Debug.LogWarning("[M2 character diagonals] " + error.Message + "; keeping existing poses.");
                return false;
            }
        }
        private static Sprite[] LoadFrames(string resource, int count, int padX=0, int padY=0)
        {
            var frames = Resources.LoadAll<Sprite>(resource);
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            if (frames.Length != count) throw new InvalidOperationException("Frame count mismatch: " + resource);
            foreach (var frame in frames)
                if (frame.rect.size != new Vector2(256 + padX * 2,160 + padY * 2) || !Mathf.Approximately(frame.pixelsPerUnit,48) ||
                    Vector2.Distance(frame.pivot,new Vector2(128 + padX,28 + padY)) > .01f)
                    throw new InvalidOperationException("Incorrect PPU48 source registration: " + resource);
            return frames;
        }
        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            var text = Resources.Load<TextAsset>(ResourceRoot + "/manifest");
            if (text == null) return;
            try
            {
                var manifest = JsonUtility.FromJson<Manifest>(text.text); Validate(manifest);
                _specs = new Dictionary<string, ClipSpec>(); _clips = new Dictionary<string, Clip>(); _rejected = new HashSet<string>();
                foreach (var spec in manifest.clips) _specs.Add(spec.action + "_" + spec.direction, spec);
            }
            catch (Exception error) { _specs = null; Debug.LogWarning("[M2 character diagonals] " + error.Message); }
        }
    }
}
