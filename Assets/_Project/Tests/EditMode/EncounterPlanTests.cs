using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Whisper.Levels;

namespace Whisper.Tests.EditMode
{
    public sealed class EncounterPlanTests
    {
        [Test]
        public void FirstCombatAndBossKeepAcceptedDurationWhileDeepRoomsVaryWithinBudget()
        {
            var variants = new HashSet<string>();
            for (var seed = -8; seed < 64; seed++)
            {
                var graph = RoomGraphGenerator.Generate(seed);
                Assert.That(EncounterPlan.Create(seed, graph.GetNode(graph.MainPath[0])).Waves, Is.EqualTo(new[] { 3, 4 }));
                Assert.That(EncounterPlan.Create(seed, graph.GetNode(RoomGraph.BossId)).Waves, Is.EqualTo(new[] { 1 }));
                foreach (var node in graph.Nodes.Where(node => node.Kind == RoomKind.Combat || node.Kind == RoomKind.Elite))
                {
                    var plan = EncounterPlan.Create(seed, node);
                    Assert.That(plan.TotalEnemies, Is.EqualTo(node.Depth >= 5 ? 8 : 7));
                    Assert.That(plan.Waves.All(count => count >= 2 && count <= 4), Is.True, "Authored markers should never overlap five enemies in one wave.");
                    Assert.That(EncounterPlan.Create(seed, node).Waves, Is.EqualTo(plan.Waves));
                    Assert.That(EncounterPlan.Create(seed, node).MarkerOffset, Is.EqualTo(plan.MarkerOffset));
                    if (node.Depth >= 5) variants.Add(string.Join(",", plan.Waves));
                    for (var wave = 1; wave <= plan.Waves.Count; wave++)
                        Assert.That(Enumerable.Range(0, plan.Waves[wave - 1]).Select(i => plan.SpawnMarker(wave, i, 4)).Distinct().Count(),
                            Is.EqualTo(plan.Waves[wave - 1]));
                }
            }
            Assert.That(variants.Count, Is.GreaterThanOrEqualTo(3), "Later encounters need more than one repeated wave shape.");
        }

        [Test]
        public void EncounterSamplingDoesNotMutateGraphOrRewardSeeds()
        {
            var graph = RoomGraphGenerator.Generate(1);
            var before = graph.Nodes.Select(node => node.RewardSeed).ToArray();
            foreach (var node in graph.Nodes) EncounterPlan.Create(1, node);
            Assert.That(graph.Nodes.Select(node => node.RewardSeed), Is.EqualTo(before));
            Assert.That(RoomGraphGenerator.Generate(1).Nodes.Select(node => node.RewardSeed), Is.EqualTo(before));
        }
    }
}
