using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Existing-pixel cutout gait and authored north/south claw poses.</summary>
    public static class WebbedJuvenileMotion
    {
        public const int WalkFrameCount = 16;
        public const float StrideWorldUnits = .7f;
        private const string Root = "WebbedJuvenileMotion";
        private static readonly string[] Directions = { "e", "ne", "n", "nw", "w", "sw", "s", "se" };
        private static Dictionary<string, Sprite[]> _walk, _attack;
        private static Dictionary<string, Sprite> _idle;
        private static bool _loaded, _ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { _loaded = _ready = false; _walk = _attack = null; _idle = null; }

        public static string Direction(Vector2 facing, string previous = null)
        {
            if (facing.sqrMagnitude < .0001f) return previous ?? "s";
            if (previous != null)
            {
                int i = Array.IndexOf(Directions, previous);
                if (i >= 0 && Vector2.Angle(facing, new Vector2(Mathf.Cos(i*Mathf.PI/4), Mathf.Sin(i*Mathf.PI/4))) <= 28.5f)
                    return previous;
            }
            int sector = Mathf.FloorToInt(Mathf.Atan2(facing.y, facing.x)*4/Mathf.PI + .5f);
            return Directions[(sector + 8) % 8];
        }

        public static bool Ready { get { EnsureLoaded(); return _ready; } }
        public static Sprite Idle(string direction) => Ready && _idle.TryGetValue(direction, out var sprite) ? sprite : null;
        public static Sprite Walk(string direction, int frame) => Ready && _walk.TryGetValue(direction, out var frames)
            ? frames[((frame % WalkFrameCount) + WalkFrameCount) % WalkFrameCount] : null;
        public static Sprite Attack(Vector2 direction, int frame) => Ready && _attack.TryGetValue(direction.y > 0 ? "n" : "s", out var frames)
            ? frames[Mathf.Clamp(frame, 0, frames.Length - 1)] : null;

        private static Sprite[] Load(string path, int count)
        {
            var frames = Resources.LoadAll<Sprite>(path);
            Array.Sort(frames, (a,b) => string.CompareOrdinal(a.name,b.name));
            if (frames.Length != count) throw new InvalidOperationException("Incomplete juvenile motion: " + path);
            foreach (var sprite in frames)
                if (sprite.rect.size != new Vector2(256,256) || !Mathf.Approximately(sprite.pixelsPerUnit,48) ||
                    Vector2.Distance(sprite.pivot,new Vector2(128,48)) > .01f)
                    throw new InvalidOperationException("Juvenile motion registration differs: " + path);
            return frames;
        }

        private static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            try
            {
                _walk = new Dictionary<string,Sprite[]>(); _attack = new Dictionary<string,Sprite[]>(); _idle = new Dictionary<string,Sprite>();
                foreach (var direction in Directions)
                {
                    _walk.Add(direction,Load(Root + "/walk_" + direction,WalkFrameCount));
                    var idle = Resources.Load<Sprite>(Root + "/idle_" + direction);
                    if (idle == null) throw new InvalidOperationException("Missing juvenile idle: " + direction);
                    _idle.Add(direction,idle);
                }
                foreach (var direction in new[]{"n","s"}) _attack.Add(direction,Load(Root + "/attack_" + direction,WebbedJuvenileFrames.FrameCount));
                _ready = true;
            }
            catch (InvalidOperationException error)
            {
                _ready = false;
                Debug.LogWarning("[Juvenile motion] " + error.Message + "; keeping existing side poses.");
            }
        }
    }
}
