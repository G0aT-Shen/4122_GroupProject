using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Narrative
{
    internal static class BestiaryCatalog
    {
        public const string Filter = "bestiary";
        public const string IdPrefix = "bestiary_";

        [Serializable] private sealed class Catalog { public Entry[] entries; }

        [Serializable] private sealed class Entry
        {
            public string id;
            public string title;
            public string category;
            public string story;
        }

        private static Catalog _catalog;

        public static void AddEntries(List<NarrativeArchiveView> views)
        {
            if (_catalog == null)
            {
                var asset = Resources.Load<TextAsset>("Narrative/bestiary");
                _catalog = JsonUtility.FromJson<Catalog>(asset.text);
            }

            foreach (var entry in _catalog.entries)
                views.Add(new NarrativeArchiveView(IdPrefix + entry.id, entry.title, entry.category, entry.story,
                    true, Filter, ContentIconCatalog.Monster(entry.id), isUtility: true));
        }
    }
}
