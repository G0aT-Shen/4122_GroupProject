using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Whisper.Levels;

namespace Whisper.Tests.EditMode
{
    public sealed class RoomGraphTests
    {
        public static IEnumerable<int> Seeds => Enumerable.Range(0, 20).Concat(new[] { -1, int.MinValue, int.MaxValue, 20261005 });

        [TestCaseSource(nameof(Seeds))]
        public void FloorHasValidDepthForwardOnlyBranchesReachableRestAndTerminalBoss(int seed)
        {
            var graph = RoomGraphGenerator.Generate(seed);
            AssertFloorStructure(graph);
            AssertCompleteRoutes(graph);
        }

        private static void AssertFloorStructure(RoomGraph graph)
        {
            Assert.That(graph.MainPath.Count, Is.InRange(6, 8), "Entrance and Boss are not counted as floor rooms.");
            Assert.That(graph.GetNode(graph.MainPath[0]).Kind, Is.EqualTo(RoomKind.Combat));
            Assert.That(graph.GetNode(graph.MainPath[3]).Kind, Is.EqualTo(RoomKind.Rest));
            Assert.That(graph.Nodes.Count(node => node.Kind == RoomKind.Rest), Is.EqualTo(1));
            Assert.That(graph.Nodes.Select(node => node.Id).Distinct().Count(), Is.EqualTo(graph.Nodes.Count));
            for (var i = 0; i < graph.MainPath.Count; i++)
            {
                var node = graph.GetNode(graph.MainPath[i]);
                Assert.That(node.Depth, Is.EqualTo(i + 1));
                if (i + 1 < graph.MainPath.Count) Assert.That(node.Neighbors, Does.Contain(graph.MainPath[i + 1]));
            }
            Assert.That(graph.GetNode(RoomGraph.BossId).Neighbors, Is.Empty);
            Assert.That(graph.GetNode(RoomGraph.BossId).Depth, Is.EqualTo(graph.MainPath.Count + 1));
            Assert.That(graph.Nodes.Count, Is.GreaterThan(graph.MainPath.Count + 2), "At least one alternative must exist.");
            var visited = new HashSet<string> { RoomGraph.EntranceId };
            var queue = new Queue<string>(visited);
            while (queue.Count > 0)
            {
                var node = graph.GetNode(queue.Dequeue());
                foreach (var nextId in node.Neighbors)
                {
                    var next = graph.GetNode(nextId);
                    Assert.That(next.Depth, Is.GreaterThan(node.Depth), "Every exit must advance; cycles and return paths are forbidden.");
                    Assert.That(next.Neighbors, Does.Not.Contain(node.Id), "A room cannot lead back to its predecessor.");
                    if (next.Kind != RoomKind.Boss)
                    {
                        Assert.That(next.Kind, Is.Not.EqualTo(node.Kind), "Adjacent rooms repeat a type.");
                    }
                    if (visited.Add(nextId)) queue.Enqueue(nextId);
                }
            }
            Assert.That(visited.Count, Is.EqualTo(graph.Nodes.Count), "A room is unreachable.");
            foreach (var node in graph.Nodes.Where(node => node.Kind != RoomKind.Boss))
            {
                Assert.That(node.Neighbors, Is.Not.Empty, "Forward progress must not strand a room.");
                if (node.Kind != RoomKind.Entrance)
                    Assert.That(node.Neighbors, Does.Contain(RoomGraph.BossId), "Keep potential early Boss exits for the San gate.");
                Assert.That(graph.HasReachableUnusedRest(node.Id, new HashSet<string>()), Is.EqualTo(node.Depth <= 4),
                    "The rest room is reachable only before or at its depth, never by walking backwards.");
            }
        }

        private static void AssertCompleteRoutes(RoomGraph graph)
        {
            var routeCount = 0;
            void Follow(string id, int rooms, bool visitedRest, HashSet<string> visited)
            {
                var node = graph.GetNode(id);
                Assert.That(visited.Add(id), Is.True, "A complete route cannot revisit a room.");
                if (node.Kind != RoomKind.Entrance) rooms++;
                visitedRest |= node.Kind == RoomKind.Rest;
                var forward = node.Neighbors.Where(next => next != RoomGraph.BossId).ToArray();
                if (forward.Length == 0)
                {
                    Assert.That(rooms, Is.InRange(6, 8), "Every route that declines early Boss entry must play 6-8 rooms.");
                    Assert.That(rooms, Is.EqualTo(graph.MainPath.Count), "Taking the branch must neither shorten nor extend the floor.");
                    Assert.That(visitedRest, Is.True, "Every complete route must pass the fourth-room recovery stop.");
                    Assert.That(node.Neighbors, Does.Contain(RoomGraph.BossId), "The final room must lead to the Boss.");
                    routeCount++;
                }
                foreach (var next in forward)
                {
                    Assert.That(graph.GetNode(next).Depth, Is.EqualTo(node.Depth + 1), "A normal exit must not skip a floor room.");
                    Follow(next, rooms, visitedRest, new HashSet<string>(visited));
                }
            }
            Follow(RoomGraph.EntranceId, 0, false, new HashSet<string>());
            Assert.That(routeCount, Is.GreaterThanOrEqualTo(2), "Both the main and alternative routes must finish.");
        }

        [Test]
        public void RandomSeedSweepKeepsCompleteRoutesValidAndDeterministic()
        {
            var seeds = new Random(20261020);
            var lengths = new HashSet<int>();
            for (var i = 0; i < 1024; i++)
            {
                var seed = seeds.Next() ^ (i % 2 == 0 ? int.MinValue : 0);
                var graph = RoomGraphGenerator.Generate(seed);
                AssertFloorStructure(graph);
                AssertCompleteRoutes(graph);
                var expected = Describe(graph);
                RoomGraphGenerator.Generate(seed ^ 123456);
                Assert.That(Describe(RoomGraphGenerator.Generate(seed)), Is.EqualTo(expected), $"Seed {seed} must reproduce its whole floor.");
                lengths.Add(graph.MainPath.Count);
            }
            Assert.That(lengths, Is.EquivalentTo(new[] { 6, 7, 8 }));
        }

        [TestCase(-1)]
        [TestCase(5)]
        [TestCase(10)]
        [TestCase(19)]
        public void ExistingTreasureDoorRegressionSeedsKeepTreasureAsTheSecondRoom(int seed)
        {
            var graph = RoomGraphGenerator.Generate(seed);
            Assert.That(graph.GetNode(graph.MainPath[1]).Kind, Is.EqualTo(RoomKind.Treasure));
        }

        private static string Describe(RoomGraph graph) => string.Join(";", graph.Nodes.Select(node =>
            $"{node.Id}:{node.Kind}:{node.Depth}:{node.RewardSeed}:{string.Join(",", node.Neighbors)}"));

        [Test]
        public void SeedReproducesNodesRewardSeedsAndEdgesWithoutDependingOnOtherRuns()
        {
            foreach (var seed in Seeds)
            {
                var expected = Describe(RoomGraphGenerator.Generate(seed));
                RoomGraphGenerator.Generate(seed ^ 123456);
                Assert.That(Describe(RoomGraphGenerator.Generate(seed)), Is.EqualTo(expected));
            }
            Assert.That(Seeds.Select(seed => Describe(RoomGraphGenerator.Generate(seed))).Distinct().Count(), Is.GreaterThan(15));
        }

        [Test]
        public void UsedRestAndRestBehindThePlayerCannotDelayFallbackRecovery()
        {
            var graph = RoomGraphGenerator.Generate(20261005);
            var used = new HashSet<string>(graph.Nodes.Where(node => node.Kind == RoomKind.Rest).Select(node => node.Id));
            foreach (var node in graph.Nodes)
                Assert.That(graph.HasReachableUnusedRest(node.Id, used), Is.False);
            Assert.That(graph.HasReachableUnusedRest(RoomGraph.BossId, new HashSet<string>()), Is.False);
            Assert.That(graph.HasReachableUnusedRest(graph.MainPath[4], new HashSet<string>()), Is.False,
                "An unused rest room behind this node cannot be reached.");
            Assert.Throws<ArgumentException>(() => graph.GetNode("missing"));
        }
    }
}
