using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Whisper.Levels
{
    public enum RoomKind { Entrance, Combat, Blessing, Shop, Treasure, Elite, Rest, Boss }

    public sealed class RoomNode
    {
        public string Id { get; }
        public RoomKind Kind { get; }
        public int Depth { get; }
        public int RewardSeed { get; }
        public IReadOnlyList<string> Neighbors { get; }

        internal RoomNode(string id, RoomKind kind, int depth, int rewardSeed, List<string> neighbors)
        {
            Id = id;
            Kind = kind;
            Depth = depth;
            RewardSeed = rewardSeed;
            Neighbors = new ReadOnlyCollection<string>(neighbors.ToArray());
        }
    }

    /// <summary>Run-local node identities are independent of the reusable room artwork.</summary>
    public sealed class RoomGraph
    {
        public const string EntranceId = "entrance";
        public const string BossId = "boss";
        private readonly Dictionary<string, RoomNode> _byId = new(StringComparer.Ordinal);

        public int Seed { get; }
        public IReadOnlyList<RoomNode> Nodes { get; }
        public IReadOnlyList<string> MainPath { get; }

        internal RoomGraph(int seed, List<RoomNode> nodes, List<string> mainPath)
        {
            Seed = seed;
            Nodes = new ReadOnlyCollection<RoomNode>(nodes.ToArray());
            MainPath = new ReadOnlyCollection<string>(mainPath.ToArray());
            foreach (var node in nodes) _byId.Add(node.Id, node);
        }

        public RoomNode GetNode(string id)
        {
            if (id == null || !_byId.TryGetValue(id, out var node))
                throw new ArgumentException("Unknown room node: " + id, nameof(id));
            return node;
        }

        public bool HasReachableUnusedRest(string startId, ISet<string> cleared)
        {
            if (cleared == null) throw new ArgumentNullException(nameof(cleared));
            GetNode(startId);
            var visited = new HashSet<string>(StringComparer.Ordinal) { startId };
            var queue = new Queue<string>();
            queue.Enqueue(startId);
            while (queue.Count > 0)
            {
                var node = GetNode(queue.Dequeue());
                if (node.Kind == RoomKind.Boss) continue;
                if (node.Kind == RoomKind.Rest && !cleared.Contains(node.Id)) return true;
                foreach (var neighbor in node.Neighbors)
                {
                    var next = GetNode(neighbor);
                    if (next.Kind != RoomKind.Boss && next.Depth > node.Depth &&
                        !cleared.Contains(neighbor) && visited.Add(neighbor)) queue.Enqueue(neighbor);
                }
            }
            return false;
        }

        public static string TemplateId(RoomKind kind) => kind switch
        {
            RoomKind.Entrance => "entrance", RoomKind.Combat => "combat",
            RoomKind.Blessing => "blessing", RoomKind.Shop => "shop",
            RoomKind.Treasure => "treasure", RoomKind.Elite => "elite",
            RoomKind.Rest => "rest", RoomKind.Boss => "boss",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
