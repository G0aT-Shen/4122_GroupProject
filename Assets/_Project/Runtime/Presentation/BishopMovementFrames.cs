using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Presentation
{
    public static class BishopMovementFrames
    {
        public const float FramesPerSecond = 24;
        private static readonly string[] Directions = { "n", "s", "e" };
        private static readonly Dictionary<int, ClipSet> Phases = new();
        private sealed class ClipSet
        {
            public readonly Dictionary<string, Sprite[]> Walks = new();
            public readonly Dictionary<string, Sprite> Idles = new();
            public bool Ready = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Release();

        private static int _generation;
        public static void Release() { _generation++; Phases.Clear(); }
        public static bool IsLoaded(int phase) => Phases.TryGetValue(phase, out var clips) && clips.Ready;

        public static bool IsReady(int phase)
        {
            if (!IsLoaded(phase)) { var load = Prepare(phase); while (load.MoveNext()) { } }
            return IsLoaded(phase);
        }

        public static IEnumerator Prepare(int phase)
        {
            if (phase < 1 || phase > 3 || IsLoaded(phase)) yield break;
            int generation = _generation;
            var clips = new ClipSet();
            foreach (var direction in Directions)
            {
                var root = "BishopP" + phase + "Movement/";
                clips.Idles[direction] = Resources.Load<Sprite>(root + "idle_" + direction);
                clips.Ready &= clips.Idles[direction] != null;
                var frames = Resources.LoadAll<Sprite>(root + "walk_" + direction);
                Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
                clips.Walks[direction] = frames;
                var expected = phase == 1 ? (direction == "e" ? 32 : 28) : phase == 2 ? 20 :
                    direction == "n" ? 42 : direction == "s" ? 29 : 39;
                clips.Ready &= frames.Length == expected;
                yield return null;
                if (generation != _generation) yield break;
            }
            if (!clips.Ready) Debug.LogWarning($"Bishop P{phase} movement assets incomplete; retaining legacy boss appearance.");
            if (generation == _generation) Phases[phase] = clips;
        }

        private static string SourceDirection(string direction) => direction == "w" ? "e" : direction;
        public static Sprite Idle(int phase, string direction) => IsReady(phase) && Phases[phase].Idles.TryGetValue(SourceDirection(direction), out var sprite) ? sprite : null;
        public static int FrameCount(int phase, string direction) => IsReady(phase) && Phases[phase].Walks.TryGetValue(SourceDirection(direction), out var frames) ? frames.Length : 0;
        public static Sprite Walk(int phase, string direction, int frame) => IsReady(phase) && Phases[phase].Walks.TryGetValue(SourceDirection(direction), out var frames)
            ? frames[((frame % frames.Length) + frames.Length) % frames.Length] : null;

        public static string Direction(Vector2 facing, string previous)
        {
            if (facing.sqrMagnitude < .0001f) return previous ?? "s";
            var axis = previous == "n" ? Vector2.up : previous == "e" ? Vector2.right :
                previous == "w" ? Vector2.left : Vector2.down;
            if (previous != null && Vector2.Angle(facing, axis) <= 53f) return previous;
            return Mathf.Abs(facing.x) >= Mathf.Abs(facing.y) ? (facing.x > 0 ? "e" : "w") : (facing.y > 0 ? "n" : "s");
        }
    }
}
