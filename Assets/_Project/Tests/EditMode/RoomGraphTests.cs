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
        public void FloorHasValidDepthConnectedRestReversibleEdgesAndTerminalBoss(int seed)
        {
            var graph = RoomGraphGenerator.Generate(seed);
            Assert.That(graph.MainPath.Count, Is.InRange(5, 6));
            Assert.That(graph.GetNode(graph.MainPath[0]).Kind, Is.EqualTo(RoomKind.Combat));
            Assert.That(graph.MainPath.Select(id => graph.GetNode(id).Kind), Does.Contain(RoomKind.Rest));
            Assert.That(graph.Nodes.Select(node => node.Id).Distinct().Count(), Is.EqualTo(graph.Nodes.Count));
            for (var i = 0; i < graph.MainPath.Count; i++)
            {
                var node = graph.GetNode(graph.MainPath[i]);
                Assert.That(node.Depth, Is.EqualTo(i + 1));
                if (i + 1 < graph.MainPath.Count) Assert.That(node.Neighbors, Does.Contain(graph.MainPath[i + 1]));
            }
            Assert.That(graph.GetNode(RoomGraph.BossId).Neighbors, Is.Empty);
            Assert.That(graph.Nodes.Count, Is.GreaterThan(graph.MainPath.Count + 2), "At least one alternative must exist.");
            var visited = new HashSet<string> { RoomGraph.EntranceId };
            var queue = new Queue<string>(visited);
            while (queue.Count > 0)
            {
                var node = graph.GetNode(queue.Dequeue());
                foreach (var nextId in node.Neighbors)
                {
                    var next = graph.GetNode(nextId);
                    if (next.Kind != RoomKind.Boss)
                    {
                        Assert.That(next.Neighbors, Does.Contain(node.Id), "Ordinary edges must allow backtracking.");
                        Assert.That(next.Kind, Is.Not.EqualTo(node.Kind), "Adjacent rooms repeat a type.");
                    }
                    if (visited.Add(nextId)) queue.Enqueue(nextId);
                }
            }
            Assert.That(visited.Count, Is.EqualTo(graph.Nodes.Count), "A room is unreachable.");
            foreach (var node in graph.Nodes.Where(node => node.Kind != RoomKind.Boss))
                Assert.That(graph.HasReachableUnusedRest(node.Id, new HashSet<string>()), Is.True);
        }

        [Test]
        public void SeedReproducesNodesRewardSeedsAndEdgesWithoutDependingOnOtherRuns()
        {
            string Describe(RoomGraph graph) => string.Join(";", graph.Nodes.Select(node =>
                $"{node.Id}:{node.Kind}:{node.Depth}:{node.RewardSeed}:{string.Join(",", node.Neighbors)}"));
            foreach (var seed in Seeds)
            {
                var expected = Describe(RoomGraphGenerator.Generate(seed));
                RoomGraphGenerator.Generate(seed ^ 123456);
                Assert.That(Describe(RoomGraphGenerator.Generate(seed)), Is.EqualTo(expected));
            }
            Assert.That(Seeds.Select(seed => Describe(RoomGraphGenerator.Generate(seed))).Distinct().Count(), Is.GreaterThan(15));
        }

        [Test]
        public void UsedRestIsNotOfferedAsRecoveryAndBossCannotBeUsedForBacktracking()
        {
            var graph = RoomGraphGenerator.Generate(20261005);
            var used = new HashSet<string>(graph.Nodes.Where(node => node.Kind == RoomKind.Rest).Select(node => node.Id));
            foreach (var node in graph.Nodes)
                Assert.That(graph.HasReachableUnusedRest(node.Id, used), Is.False);
            Assert.That(graph.HasReachableUnusedRest(RoomGraph.BossId, new HashSet<string>()), Is.False);
            Assert.Throws<ArgumentException>(() => graph.GetNode("missing"));
        }
    }
}
