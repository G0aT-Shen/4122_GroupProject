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
        public bool IsOpeningPatrol { get; }
        private readonly int _tactic;
        private static readonly string[][] OpeningPatrol =
        {
            new[] { "drowned", "echo", "drowned", "webbed" },
            new[] { "mother", "echo", "webbed", "drowned", "echo" }
        };

        private EncounterPlan(int[] waves, int positionSeed, string name, bool hasRoomMist = false, bool openingPatrol = false, int tactic = 0)
        {
            Waves = Array.AsReadOnly(waves);
            _positionSeed = positionSeed;
            HasRoomMist = hasRoomMist;
            Name = name;
            IsOpeningPatrol = openingPatrol;
            _tactic = tactic;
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
            if (node.Depth == 1) return new EncounterPlan(new[] { 4, 5 }, roomSeed, "前哨巡逻", mist, openingPatrol: true);
            var variant = random.Next(3);
            var late = node.Depth >= 5;
            var waves = late
                ? variant == 0 ? new[] { 6, 5 } : variant == 1 ? new[] { 4, 3, 4 } : new[] { 3, 4, 4 }
                : variant == 0 ? new[] { 5, 4 } : variant == 1 ? new[] { 4, 5 } : new[] { 3, 3, 3 };
            var name = variant == 0 ? "远压逼位" : variant == 1 ? "母体护卫" : node.Kind == RoomKind.Elite ? "执事猎群" : "迂回猎群";
            return new EncounterPlan(waves, roomSeed, (late ? "深区 · " : "") + name, mist, tactic: variant);
        }

        public Random SpawnRandom(int wave) => new Random(unchecked(_positionSeed + wave * 104729));
        public string EnemyKind(int wave, int index)
        {
            if (IsOpeningPatrol) return OpeningEnemyKind(wave, index);
            if (wave < 1 || wave > Waves.Count || index < 0 || index >= Waves[wave - 1]) throw new ArgumentOutOfRangeException(nameof(index));
            // Keep durability/count budgets. A brood has one mother in its last wave; ranged pressure has two casters at most.
            if (_tactic == 1 && wave == Waves.Count && index == 0) return "mother";
            if (_tactic == 0) return index < 2 ? "echo" : index % 2 == 0 ? "drowned" : "webbed";
            if (_tactic == 1) return index % 3 == 1 ? "drowned" : index % 3 == 2 ? "webbed" : "echo";
            return index % 3 == 0 ? "drowned" : "webbed";
        }
        public string OpeningEnemyKind(int wave, int index)
        {
            if (!IsOpeningPatrol) return null;
            if (wave < 1 || wave > OpeningPatrol.Length || index < 0 || index >= OpeningPatrol[wave - 1].Length)
                throw new ArgumentOutOfRangeException(nameof(index));
            return OpeningPatrol[wave - 1][index];
        }
    }
}
