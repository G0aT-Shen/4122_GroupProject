using System.Collections.Generic;
using UnityEngine;
using Whisper.Blessings;

namespace Whisper.Presentation
{
    /// <summary>Shared authored artwork for clues, divine emblems and individual blessings.</summary>
    public static class ContentIconCatalog
    {
        public const string ResourceRoot = "UI/ContentIcons/";
        private static readonly Dictionary<string, Sprite> Sprites = new();

        public static Sprite Clue(string archiveId) => Load("clues", archiveId);
        public static Sprite Monster(string monsterId) => Load("monsters", monsterId);
        public static Sprite Blessing(string blessingId) => Load("blessings", blessingId);
        public static Sprite Deity(BlessingGod god) => Load("deities", god switch
        {
            BlessingGod.KindledSun => "deity_sun",
            BlessingGod.MutedNight => "deity_night",
            BlessingGod.DevouringMaw => "deity_maw",
            _ => null
        });

        public static void Apply(UnityEngine.UI.Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = sprite != null;
        }

        private static Sprite Load(string category, string id)
        {
            if (string.IsNullOrEmpty(id) || id.IndexOfAny(new[] { '/', '\\', '.' }) >= 0) return null;
            var resource = ResourceRoot + category + "/" + id;
            if (!Sprites.TryGetValue(resource, out var sprite) || sprite == null)
            {
                sprite = Resources.Load<Sprite>(resource);
                if (sprite != null) Sprites[resource] = sprite;
            }
            return sprite;
        }
    }
}
