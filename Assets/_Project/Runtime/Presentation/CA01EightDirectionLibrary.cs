using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>
    /// Optional complete library of authored eight-direction normal attacks.
    /// An absent or invalid library never replaces any of the existing CA01 frames.
    /// </summary>
    public static class CA01EightDirectionLibrary
    {
        public const string ManifestResource = "CA01EightDirection/manifest";
        public const string ResourceRoot = "CA01EightDirection/";
        private static readonly string[] Actions = { "attack", "attack2", "attack3" };
        private static readonly string[] Directions = { "e", "ne", "n", "nw", "w", "sw", "s", "se" };

        [Serializable]
        public sealed class Manifest
        {
            public int version, frameWidth, frameHeight;
            public float pixelsPerUnit;
            public ClipSpec[] clips;
        }

        [Serializable]
        public sealed class ClipSpec
        {
            public string name, resource;
            public int width, height, columns, count, contactFrame, followThroughFrame;
            public float fps, pivotX, pivotY;
            public float[] tipX, tipY;
        }

        public sealed class Clip
        {
            public readonly ClipSpec spec;
            public readonly Sprite[] sprites;
            public float Duration => sprites.Length / spec.fps;
            internal Clip(ClipSpec specification, Sprite[] frames)
            { spec = specification; sprites = frames; }
        }

        private static Dictionary<string, Clip> _clips;
        private static Dictionary<Sprite, Vector2> _tips;
        private static bool _loadAttempted;
        private static string _notReadyReason;

        public static bool Ready { get { EnsureLoaded(); return _clips != null; } }
        public static string NotReadyReason { get { EnsureLoaded(); return _notReadyReason; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _clips = null; _tips = null; _loadAttempted = false; _notReadyReason = null;
        }

        /// <summary>Throws for any schema or completeness error. Shared with the Editor importer.</summary>
        public static void ValidateManifest(Manifest manifest)
        {
            if (manifest == null || manifest.version != 1 || manifest.frameWidth != 256 ||
                manifest.frameHeight != 160 || !Finite(manifest.pixelsPerUnit) ||
                !Mathf.Approximately(manifest.pixelsPerUnit, 48f) ||
                manifest.clips == null || manifest.clips.Length != 24)
                throw new InvalidOperationException("Expected eight-direction manifest v1, 24 clips, 256x160 and PPU48.");

            var expected = new HashSet<string>(StringComparer.Ordinal);
            foreach (var action in Actions)
                foreach (var direction in Directions) expected.Add(action + "_" + direction);
            var resources = new HashSet<string>(StringComparer.Ordinal);
            var actionTiming = new Dictionary<string, ClipSpec>(StringComparer.Ordinal);
            foreach (var clip in manifest.clips)
            {
                if (clip == null || string.IsNullOrEmpty(clip.name) || !expected.Remove(clip.name))
                    throw new InvalidOperationException("Unknown or duplicate eight-direction attack clip.");
                // Exact paths prevent traversal, extensions, aliases and substitution from the old library.
                if (clip.resource != ResourceRoot + clip.name || !resources.Add(clip.resource))
                    throw new InvalidOperationException(clip.name + ": resource must be " + ResourceRoot + clip.name + ".");
                if (clip.width != 256 || clip.height != 160 || clip.count < 4 ||
                    clip.columns < 1 || clip.columns > 16 || clip.columns > clip.count ||
                    ((long)clip.count + clip.columns - 1) / clip.columns * clip.height > 4096 ||
                    !Finite(clip.fps) || clip.fps <= 0f ||
                    !Finite(clip.pivotX) || !Finite(clip.pivotY) ||
                    !Mathf.Approximately(clip.pivotX, .5f) || !Mathf.Approximately(clip.pivotY, .175f) ||
                    clip.contactFrame <= 0 || clip.followThroughFrame <= clip.contactFrame ||
                    clip.followThroughFrame >= clip.count - 1)
                    throw new InvalidOperationException(clip.name + ": invalid geometry, timing or foot pivot.");
                string actionName = clip.name.Substring(0, clip.name.LastIndexOf('_'));
                if (actionTiming.TryGetValue(actionName, out var timing))
                {
                    if (clip.count != timing.count || !Mathf.Approximately(clip.fps, timing.fps) ||
                        clip.contactFrame != timing.contactFrame || clip.followThroughFrame != timing.followThroughFrame)
                        throw new InvalidOperationException(actionName + ": all eight directions must use the same frame count and timing markers.");
                }
                else actionTiming.Add(actionName, clip);
                if (clip.tipX == null || clip.tipY == null || clip.tipX.Length != clip.count || clip.tipY.Length != clip.count)
                    throw new InvalidOperationException(clip.name + ": one authored weapon tip per frame is required.");
                for (int i = 0; i < clip.count; i++)
                    if (!Finite(clip.tipX[i]) || !Finite(clip.tipY[i]) ||
                        clip.tipX[i] < 0f || clip.tipX[i] >= clip.width ||
                        clip.tipY[i] < 0f || clip.tipY[i] >= clip.height)
                        throw new InvalidOperationException(clip.name + ": invalid weapon tip at frame " + i + ".");
            }
            if (expected.Count != 0) throw new InvalidOperationException("Eight-direction attack library is incomplete.");
        }

        /// <summary>Validates imported geometry and real readable alpha before a library can become Ready.</summary>
        public static void ValidateSprites(Manifest manifest, ClipSpec spec, Sprite[] sprites)
        {
            if (sprites == null || sprites.Length != spec.count)
                throw new InvalidOperationException(spec.name + ": incomplete sprite slicing.");
            Texture2D texture = null;
            int rows = (spec.count + spec.columns - 1) / spec.columns;
            for (int i = 0; i < sprites.Length; i++)
            {
                var sprite = sprites[i];
                if (sprite == null || sprite.name != spec.name + "_" + i.ToString("D3") || sprite.texture == null)
                    throw new InvalidOperationException(spec.name + ": unordered or missing sprite " + i + ".");
                if (texture == null) texture = sprite.texture;
                var expectedRect = new Rect((i % spec.columns) * spec.width,
                    rows * spec.height - (i / spec.columns + 1) * spec.height, spec.width, spec.height);
                if (sprite.texture != texture || sprite.rect != expectedRect ||
                    !Mathf.Approximately(sprite.pixelsPerUnit, manifest.pixelsPerUnit) ||
                    (sprite.pivot - new Vector2(spec.pivotX * spec.width, spec.pivotY * spec.height)).sqrMagnitude > .0001f)
                    throw new InvalidOperationException(spec.name + ": frame geometry, pivot or PPU mismatch at " + i + ".");
            }
            if (texture == null || texture.width != spec.width * spec.columns || texture.height != spec.height * rows ||
                texture.filterMode != FilterMode.Point || texture.mipmapCount != 1 ||
                texture.wrapMode != TextureWrapMode.Clamp || !texture.isReadable || texture.format != TextureFormat.RGBA32)
                throw new InvalidOperationException(spec.name + ": expected readable, uncompressed RGBA32 Point sheet without mipmaps.");

            var pixels = texture.GetPixels32();
            var opaque = new int[spec.count];
            for (int y = 0; y < texture.height; y++)
                for (int x = 0; x < texture.width; x++)
                {
                    byte alpha = pixels[y * texture.width + x].a;
                    if (alpha != 0 && alpha != 255)
                        throw new InvalidOperationException(spec.name + ": alpha must be binary.");
                    int frame = ((texture.height - 1 - y) / spec.height) * spec.columns + x / spec.width;
                    if (frame >= spec.count)
                    {
                        if (alpha != 0) throw new InvalidOperationException(spec.name + ": unused sheet cells must be transparent.");
                    }
                    else if (alpha == 255) opaque[frame]++;
                }
            for (int i = 0; i < spec.count; i++)
                if (opaque[i] == 0 || opaque[i] == spec.width * spec.height)
                    throw new InvalidOperationException(spec.name + ": empty or opaque-background frame " + i + ".");
        }

        private static void EnsureLoaded()
        {
            if (_loadAttempted) return;
            _loadAttempted = true;
            var asset = Resources.Load<TextAsset>(ManifestResource);
            if (asset == null)
            {
                _notReadyReason = "NotReady: " + ManifestResource + " is missing; existing CA01 animations remain active.";
                return;
            }
            try
            {
                var manifest = JsonUtility.FromJson<Manifest>(asset.text);
                ValidateManifest(manifest);
                var clips = new Dictionary<string, Clip>(StringComparer.Ordinal);
                var tips = new Dictionary<Sprite, Vector2>();
                foreach (var spec in manifest.clips)
                {
                    var sprites = Resources.LoadAll<Sprite>(spec.resource);
                    Array.Sort(sprites, (a, b) => string.CompareOrdinal(a != null ? a.name : null, b != null ? b.name : null));
                    ValidateSprites(manifest, spec, sprites);
                    clips.Add(spec.name, new Clip(spec, sprites));
                    for (int i = 0; i < sprites.Length; i++)
                    {
                        if (tips.ContainsKey(sprites[i]))
                            throw new InvalidOperationException("A sprite cannot be reused by multiple authored directions.");
                        // Tip coordinates are pixel centers measured from the frame's top left.
                        tips.Add(sprites[i], new Vector2(
                            (spec.tipX[i] + .5f - sprites[i].pivot.x) / manifest.pixelsPerUnit,
                            (spec.height - spec.tipY[i] - .5f - sprites[i].pivot.y) / manifest.pixelsPerUnit));
                    }
                }
                // Publish both dictionaries together only after every sprite in all 24 clips passes.
                _tips = tips; _clips = clips; _notReadyReason = null;
            }
            catch (Exception issue)
            {
                _clips = null; _tips = null;
                _notReadyReason = "NotReady: " + issue.Message + " Existing CA01 animations remain active.";
                Debug.LogWarning("[CA01 Eight Direction] " + _notReadyReason);
            }
        }

        public static bool TryGetClip(string key, out Clip clip)
        {
            EnsureLoaded();
            clip = null;
            return key != null && _clips != null && _clips.TryGetValue(key, out clip);
        }

        public static bool TryGetClip(string action, Vector2 facing, out Clip clip) =>
            TryGetClip(action + "_" + GetDirection(facing), out clip);

        public static bool TryGetTip(Sprite sprite, out Vector2 localTip)
        {
            EnsureLoaded();
            localTip = Vector2.zero;
            return sprite != null && _tips != null && _tips.TryGetValue(sprite, out localTip);
        }

        /// <summary>Eight half-open sectors, east at zero degrees. A zero vector deterministically faces east.</summary>
        public static string GetDirection(Vector2 facing)
        {
            if (!Finite(facing.x) || !Finite(facing.y)) throw new ArgumentOutOfRangeException(nameof(facing));
            if (facing.sqrMagnitude <= .00000001f) return "e";
            float angle = Mathf.Repeat(Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg, 360f);
            return Directions[Mathf.FloorToInt((angle + 22.5f) / 45f) % 8];
        }

        /// <summary>Maps the current combat phase to authored poses without changing any combat duration.</summary>
        public static int SampleFrame(ClipSpec spec, float elapsed, float windup, float active, float recovery)
        {
            if (spec == null || spec.count < 4 || spec.contactFrame <= 0 ||
                spec.followThroughFrame <= spec.contactFrame || spec.followThroughFrame >= spec.count - 1)
                throw new ArgumentException("Invalid attack frame markers.", nameof(spec));
            if (!Finite(elapsed) || !Finite(windup) || !Finite(active) || !Finite(recovery) ||
                windup <= 0f || active <= 0f || recovery <= 0f)
                throw new ArgumentOutOfRangeException(nameof(elapsed), "Combat phase durations must be finite and positive.");
            elapsed = Mathf.Max(0f, elapsed);
            float frame;
            if (elapsed < windup)
                frame = Mathf.Lerp(0f, spec.contactFrame, elapsed / windup);
            else if (elapsed < windup + active)
                frame = Mathf.Lerp(spec.contactFrame, spec.followThroughFrame, (elapsed - windup) / active);
            else
                frame = Mathf.Lerp(spec.followThroughFrame, spec.count - 1, (elapsed - windup - active) / recovery);
            return Mathf.Clamp(Mathf.FloorToInt(frame), 0, spec.count - 1);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
