using System;
using System.Collections.Generic;

namespace Whisper.Levels
{
    /// <summary>Data-first floor: 6-8 rooms before the Boss and a forward-only rejoining branch.</summary>
    public static class RoomGraphGenerator
    {
        private static readonly RoomKind[] WeightedKinds =
            { RoomKind.Combat, RoomKind.Blessing, RoomKind.Shop, RoomKind.Treasure, RoomKind.Elite };
        private static readonly int[] Weights = { 135, 18, 14, 12, 9 };

        public static RoomGraph Generate(int seed)
        {
            var random = new Random(seed);
            // Keep this as one draw before room sampling so existing early-room seed cases stay stable.
            var length = random.Next(6, 9);
            var ids = new List<string>();
            var kinds = new List<RoomKind>();
            var depths = new List<int>();
            var rewardSeeds = new List<int>();
            var edges = new List<List<string>>();
            var main = new List<string>();

            void Add(string id, RoomKind kind, int depth)
            {
                ids.Add(id); kinds.Add(kind); depths.Add(depth);
                rewardSeeds.Add(random.Next()); edges.Add(new List<string>());
            }
            void Connect(string from, string to)
            {
                edges[ids.IndexOf(from)].Add(to);
            }

            Add(RoomGraph.EntranceId, RoomKind.Entrance, 0);
            var previousKind = RoomKind.Entrance;
            var previousId = RoomGraph.EntranceId;
            for (var depth = 1; depth <= length; depth++)
            {
                // Preserve the early special-room break after the opening battle.
                var kind = depth == 1 ? RoomKind.Combat : depth == 4 ? RoomKind.Rest :
                    Pick(random, previousKind, distinctFrom: depth == 2 ? RoomKind.Combat : null);
                var id = "room-" + depth.ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
                Add(id, kind, depth);
                main.Add(id);
                Connect(previousId, id);
                previousKind = kind;
                previousId = id;
            }

            // An alternative at the same depth rejoins the main path, so it cannot strand the run.
            var branchDepth = random.Next(2, 4);
            var parent = main[branchDepth - 2];
            var primary = main[branchDepth - 1];
            var next = main[branchDepth];
            var branchId = "branch-" + branchDepth.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var alternative = Pick(random, kinds[ids.IndexOf(parent)], kinds[ids.IndexOf(primary)], kinds[ids.IndexOf(next)]);
            Add(branchId, alternative, branchDepth);
            Connect(parent, branchId);
            Connect(branchId, next);

            // A second choice after the mandatory rest trades supplies for combat risk at equal depth.
            // Main-path draws and existing node identities stay stable for saved seeded runs.
            const int lateDepth = 5;
            var latePrimary = kinds[ids.IndexOf(main[lateDepth - 1])];
            var rejoinKind = kinds[ids.IndexOf(main[lateDepth])];
            bool primaryRisk = latePrimary == RoomKind.Combat || latePrimary == RoomKind.Elite;
            var lateAlternative = primaryRisk ? (rejoinKind == RoomKind.Shop ? RoomKind.Treasure : RoomKind.Shop)
                : rejoinKind == RoomKind.Elite ? RoomKind.Combat : RoomKind.Elite;
            Add("late-5", lateAlternative, lateDepth);
            Connect(main[lateDepth - 2], "late-5");
            Connect("late-5", main[lateDepth]);

            Add(RoomGraph.BossId, RoomKind.Boss, length + 1);
            // The graph records a potential exit; BossEntryPolicy gates it at each UI-open snapshot.
            for (var i = 0; i < ids.Count; i++)
                if (kinds[i] != RoomKind.Entrance && kinds[i] != RoomKind.Boss)
                    Connect(ids[i], RoomGraph.BossId);

            var nodes = new List<RoomNode>();
            for (var i = 0; i < ids.Count; i++)
                nodes.Add(new RoomNode(ids[i], kinds[i], depths[i], rewardSeeds[i], edges[i]));
            var graph = new RoomGraph(seed, nodes, main);
            if (!graph.HasReachableUnusedRest(RoomGraph.EntranceId, new HashSet<string>()))
                throw new InvalidOperationException("Generated floor has no reachable rest room.");
            return graph;
        }

        private static RoomKind Pick(Random random, RoomKind previous, RoomKind? distinctFrom = null, RoomKind? rejoin = null)
        {
            bool Eligible(RoomKind kind) => kind != distinctFrom &&
                (kind == RoomKind.Combat || (kind != previous && kind != rejoin));
            var total = 0;
            for (var i = 0; i < WeightedKinds.Length; i++)
                if (Eligible(WeightedKinds[i])) total += Weights[i];
            if (total == 0) throw new InvalidOperationException("No legal room type remains.");
            var roll = random.Next(total);
            for (var i = 0; i < WeightedKinds.Length; i++)
            {
                if (!Eligible(WeightedKinds[i])) continue;
                if (roll < Weights[i]) return WeightedKinds[i];
                roll -= Weights[i];
            }
            throw new InvalidOperationException("Room type sampling failed.");
        }
    }
}
