using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Whisper.Blessings
{
    public enum BlessingGod { KindledSun, MutedNight, DevouringMaw }
    public enum BlessingRarity { Common, Rare, Legendary }

    public sealed class BlessingDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public BlessingGod God { get; }
        public BlessingRarity Rarity { get; }
        public int SelectionSanCost { get; }
        public int ActiveSanCost { get; }
        public bool IsActive { get; }
        public string EffectType { get; }
        public string Description { get; }

        public BlessingDefinition(string id, string name, BlessingGod god, BlessingRarity rarity,
            int selectionSanCost, int activeSanCost, bool isActive, string effectType, string description)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(effectType))
                throw new ArgumentException("Blessing id, name and effect type are required.");
            if (!Enum.IsDefined(typeof(BlessingGod), god) || !Enum.IsDefined(typeof(BlessingRarity), rarity))
                throw new ArgumentException("Unknown blessing god or rarity.");
            if (selectionSanCost != (rarity == BlessingRarity.Common ? 0 : 10))
                throw new ArgumentException("Common selections cost 0 San; rare/legendary selections cost 10.");
            if (activeSanCost < 0 || (!isActive && activeSanCost != 0))
                throw new ArgumentException("Invalid active San cost.");
            Id = id; Name = name; God = god; Rarity = rarity;
            SelectionSanCost = selectionSanCost; ActiveSanCost = activeSanCost;
            IsActive = isActive; EffectType = effectType; Description = description ?? "";
        }
    }

    public static class BlessingCatalog
    {
        public const string ResourceName = "Week3Blessings";
        [Serializable] private sealed class Data { public Entry[] blessings; }
        [Serializable] private sealed class Entry
        {
            public string id, name, god, rarity, effectType, description;
            public int selectionSanCost, activeSanCost;
            public bool isActive;
        }

        public static IReadOnlyList<BlessingDefinition> LoadDefault()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null) throw new InvalidOperationException("Missing blessing catalog: " + ResourceName);
            return Parse(asset.text);
        }

        public static IReadOnlyList<BlessingDefinition> Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Empty blessing catalog.", nameof(json));
            var data = JsonUtility.FromJson<Data>(json);
            if (data?.blessings == null) throw new ArgumentException("Catalog has no blessings array.", nameof(json));
            var entries = new List<BlessingDefinition>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in data.blessings)
            {
                if (entry == null || !Enum.TryParse(entry.god, out BlessingGod god) ||
                    !Enum.TryParse(entry.rarity, out BlessingRarity rarity))
                    throw new ArgumentException("Invalid blessing entry or enum.", nameof(json));
                var definition = new BlessingDefinition(entry.id, entry.name, god, rarity, entry.selectionSanCost,
                    entry.activeSanCost, entry.isActive, entry.effectType, entry.description);
                if (!ids.Add(definition.Id)) throw new ArgumentException("Duplicate blessing ID: " + definition.Id, nameof(json));
                entries.Add(definition);
            }
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                if (entries.FindAll(entry => entry.God == god).Count < 3)
                    throw new ArgumentException("Each god needs at least three distinct cards.", nameof(json));
            return new ReadOnlyCollection<BlessingDefinition>(entries);
        }

        public static string GodName(BlessingGod god) => god switch
        {
            BlessingGod.KindledSun => "燧日", BlessingGod.MutedNight => "缄夜",
            BlessingGod.DevouringMaw => "噬渊", _ => throw new ArgumentOutOfRangeException(nameof(god))
        };
    }
}
