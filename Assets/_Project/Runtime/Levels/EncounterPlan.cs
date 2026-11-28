using System;
using System.Collections.Generic;

namespace Whisper.Levels
{
    /// <summary>Seeded wave arrangements. Durability stays on the campaign's accepted health settings.</summary>
    public sealed class EncounterPlan
    {
        public IReadOnlyList<int> Waves { get; }
        public bool HasRoomMist { get; }
        private readonly int _positionSeed;
        public string Name { get; }
        public int TotalEnemies { get; }

        private EncounterPlan(int[] waves, int positionSeed, string name, bool hasRoomMist = false)
        {
            Waves = Array.AsReadOnly(waves);
            _positionSeed = positionSeed;
            HasRoomMist = hasRoomMist;
            Name = name;
            foreach (var count in waves) TotalEnemies += count;
        }

        public static EncounterPlan Create(int seed, RoomNode node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (node.Kind == RoomKind.Boss) return new EncounterPlan(new[] { 1 }, 0, "潮蚀主教");
            if (node.Kind != RoomKind.Combat && node.Kind != RoomKind.Elite)
                return new EncounterPlan(Array.Empty<int>(), 0, "");
            int roomSeed = unchecked(seed ^ node.RewardSeed ^ node.Depth * 7919);
            var random = new Random(roomSeed);
            bool mist = node.Kind == RoomKind.Combat && new Random(roomSeed ^ 0x4D495354).Next(3) == 0;
            if (node.Depth == 1) return new EncounterPlan(new[] { 4, 5 }, roomSeed, "前哨巡逻", mist);
            var variant = random.Next(3);
            var late = node.Depth >= 5;
            var waves = late
                ? variant == 0 ? new[] { 6, 5 } : variant == 1 ? new[] { 4, 3, 4 } : new[] { 3, 4, 4 }
                : variant == 0 ? new[] { 5, 4 } : variant == 1 ? new[] { 4, 5 } : new[] { 3, 3, 3 };
            var name = waves.Length == 3 ? "分批增援" : variant == 0 ? "先遣包围" : "后队压进";
            return new EncounterPlan(waves, roomSeed, (late ? "深区 · " : "") + name, mist);
        }

        public Random SpawnRandom(int wave) => new Random(unchecked(_positionSeed + wave * 104729));
    }
}
