using System;
using System.Collections.Generic;

namespace Whisper.Levels
{
    /// <summary>Seeded wave arrangements. Durability stays on the campaign's accepted health settings.</summary>
    public sealed class EncounterPlan
    {
        public IReadOnlyList<int> Waves { get; }
        public int MarkerOffset { get; }
        public string Name { get; }
        public int TotalEnemies { get; }

        private EncounterPlan(int[] waves, int markerOffset, string name)
        {
            Waves = Array.AsReadOnly(waves);
            MarkerOffset = markerOffset;
            Name = name;
            foreach (var count in waves) TotalEnemies += count;
        }

        public static EncounterPlan Create(int seed, RoomNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (node.Kind == RoomKind.Boss) return new EncounterPlan(new[] { 1 }, 0, "潮蚀主教");
            if (node.Kind != RoomKind.Combat && node.Kind != RoomKind.Elite)
                return new EncounterPlan(Array.Empty<int>(), 0, "");
            // Keep the accepted first combat sample and its seven-enemy duration intact.
            if (node.Depth == 1) return new EncounterPlan(new[] { 3, 4 }, 0, "前哨巡逻");
            var random = new Random(unchecked(seed ^ node.RewardSeed ^ node.Depth * 7919));
            var variant = random.Next(3);
            var late = node.Depth >= 5;
            var waves = late
                ? variant == 0 ? new[] { 4, 4 } : variant == 1 ? new[] { 3, 2, 3 } : new[] { 2, 3, 3 }
                : variant == 0 ? new[] { 4, 3 } : variant == 1 ? new[] { 3, 4 } : new[] { 2, 2, 3 };
            var name = waves.Length == 3 ? "分批增援" : variant == 0 ? "先遣包围" : "后队压进";
            return new EncounterPlan(waves, random.Next(4), (late ? "深区 · " : "") + name);
        }

        public int SpawnMarker(int wave, int enemy, int markerCount)
        {
            if (markerCount <= 0) throw new ArgumentOutOfRangeException(nameof(markerCount));
            return (MarkerOffset + Math.Max(0, wave - 1) + enemy) % markerCount;
        }
    }
}
