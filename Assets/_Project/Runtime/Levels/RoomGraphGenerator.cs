using System;
using System.Collections.Generic;

namespace Whisper.Levels
{
    /// <summary>Data-first floor slice: 5-6 main rooms, a rejoining branch and reversible ordinary edges.</summary>
    public static class RoomGraphGenerator
    {
        private static readonly RoomKind[] WeightedKinds =
            { RoomKind.Combat, RoomKind.Blessing, RoomKind.Shop, RoomKind.Treasure, RoomKind.Elite };
        private static readonly int[] Weights = { 47, 18, 14, 12, 9 };

        public static RoomGraph Generate(int seed)
        {
            var random = new Random(seed);
            var length = random.Next(5, 7);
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
            void Connect(string from, string to, bool reversible = true)
            {
                edges[ids.IndexOf(from)].Add(to);
                if (reversible) edges[ids.IndexOf(to)].Add(from);
            }

            Add(RoomGraph.EntranceId, RoomKind.Entrance, 0);
            var previousKind = RoomKind.Entrance;
            var previousId = RoomGraph.EntranceId;
            for (var depth = 1; depth <= length; depth++)
            {
                var kind = depth == 1 ? RoomKind.Combat : depth == 4 ? RoomKind.Rest : Pick(random, previousKind);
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

            Add(RoomGraph.BossId, RoomKind.Boss, length + 1);
            // The graph records a potential exit; BossEntryPolicy gates it at each UI-open snapshot.
            for (var i = 0; i < ids.Count; i++)
                if (kinds[i] != RoomKind.Entrance && kinds[i] != RoomKind.Boss)
                    Connect(ids[i], RoomGraph.BossId, false);

            var nodes = new List<RoomNode>();
            for (var i = 0; i < ids.Count; i++)
                nodes.Add(new RoomNode(ids[i], kinds[i], depths[i], rewardSeeds[i], edges[i]));
            var graph = new RoomGraph(seed, nodes, main);
            if (!graph.HasReachableUnusedRest(RoomGraph.EntranceId, new HashSet<string>()))
                throw new InvalidOperationException("Generated floor has no reachable rest room.");
            return graph;
        }

        private static RoomKind Pick(Random random, params RoomKind[] excluded)
        {
            var total = 0;
            for (var i = 0; i < WeightedKinds.Length; i++)
                if (Array.IndexOf(excluded, WeightedKinds[i]) < 0) total += Weights[i];
            if (total == 0) throw new InvalidOperationException("No legal room type remains.");
            var roll = random.Next(total);
            for (var i = 0; i < WeightedKinds.Length; i++)
            {
                if (Array.IndexOf(excluded, WeightedKinds[i]) >= 0) continue;
                if (roll < Weights[i]) return WeightedKinds[i];
                roll -= Weights[i];
            }
            throw new InvalidOperationException("Room type sampling failed.");
        }
    }
}
