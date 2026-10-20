using System;
using System.Collections.Generic;

namespace Whisper.Levels
{
    /// <summary>Artwork selection is deterministic and does not consume graph or reward randomness.</summary>
    public static class CampaignRoomCatalog
    {
        private static readonly string[] Combat =
        {
            "combat_01_drydock", "combat_02_chain_foundry", "combat_03_quarantine_market",
            "combat_04_tide_archive", "combat_05_broken_observatory"
        };
        public static IReadOnlyList<string> ExpansionIds { get; } = Array.AsReadOnly(new[]
        {
            Combat[0], Combat[1], Combat[2], Combat[3], Combat[4],
            "blessing_01_sealed_sanctuary", "elite_01_bell_chapel", "rest_01_lamplit_basin",
            "shop_01_manifest_exchange", "treasure_01_sealed_reliquary", "boss_01_drowned_cathedral"
        });

        public static string ResolveArtworkId(RoomGraph graph, RoomNode node)
        {
            if (node.Kind == RoomKind.Entrance) return "entrance";
            if (node.Kind != RoomKind.Combat) return node.Kind switch
            {
                RoomKind.Blessing => ExpansionIds[5], RoomKind.Elite => ExpansionIds[6],
                RoomKind.Rest => ExpansionIds[7], RoomKind.Shop => ExpansionIds[8],
                RoomKind.Treasure => ExpansionIds[9], RoomKind.Boss => ExpansionIds[10],
                _ => throw new ArgumentOutOfRangeException(nameof(node))
            };
            // The accepted first combat room is kept. Later combats use the five new environments.
            if (node.Depth == 1) return "combat";
            var order = (string[])Combat.Clone();
            var random = new Random(unchecked(graph.Seed ^ 0x4D415053));
            for (var i = order.Length - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            var ordinal = 0;
            foreach (var other in graph.Nodes)
                if (other.Kind == RoomKind.Combat && other.Depth > 1 &&
                    (other.Depth < node.Depth || other.Depth == node.Depth && string.CompareOrdinal(other.Id, node.Id) < 0)) ordinal++;
            return order[ordinal % order.Length];
        }
    }
}
