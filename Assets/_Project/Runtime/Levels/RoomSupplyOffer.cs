using System;
using System.Collections.Generic;

namespace Whisper.Levels
{
    public sealed class RoomSupplyOffer
    {
        public string Id { get; }
        public string Title { get; }
        public string Description { get; }
        public int CoinCost { get; }
        public int SanCost { get; }
        public int HealthGain { get; }
        public int SanGain { get; }
        public int CoinGain { get; }

        private RoomSupplyOffer(string id, string title, string description, int coins = 0, int san = 0,
            int healthGain = 0, int sanGain = 0, int coinGain = 0)
        {
            Id = id; Title = title; Description = description; CoinCost = coins; SanCost = san;
            HealthGain = healthGain; SanGain = sanGain; CoinGain = coinGain;
        }

        private static readonly IReadOnlyList<RoomSupplyOffer> Shop = Array.AsReadOnly(new[]
        {
            new RoomSupplyOffer("medicine", "船医伤药", "交付 3 枚打捞铜币，恢复 12 生命。", coins: 3, healthGain: 12),
            new RoomSupplyOffer("sedative", "镇静滴剂", "交付 3 枚打捞铜币，恢复 15 理智。", coins: 3, sanGain: 15),
            new RoomSupplyOffer("leave", "保留铜币", "本次不交易，继续前进。")
        });
        private static readonly IReadOnlyList<RoomSupplyOffer> Treasure = Array.AsReadOnly(new[]
        {
            new RoomSupplyOffer("bandage", "取走干燥绷带", "恢复 6 生命；铜匣留在原处。", healthGain: 6),
            new RoomSupplyOffer("relic", "触碰低语铜匣", "承受 6 理智的代价，取走 6 枚打捞铜币；放弃绷带。", san: 6, coinGain: 6),
            new RoomSupplyOffer("leave", "保持封存", "放弃本房物资，继续前进。")
        });

        public static IReadOnlyList<RoomSupplyOffer> For(string room) => room == "shop" ? Shop :
            room == "treasure" ? Treasure : Array.Empty<RoomSupplyOffer>();
    }
}
