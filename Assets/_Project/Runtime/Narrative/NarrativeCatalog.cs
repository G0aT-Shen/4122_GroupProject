using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using Whisper.Blessings;

namespace Whisper.Narrative
{
    public sealed class StoryEntry
    {
        public string Id { get; }
        public string Title { get; }
        public string Text { get; }
        public string Speaker { get; }
        public string Category { get; }
        public string Trigger { get; }
        public string OnceScope { get; }
        public int Priority { get; }
        public string ArchiveId { get; }
        public string VoiceResource { get; }

        public StoryEntry(string id, string title, string text, string speaker, string category,
            string trigger = "", string onceScope = "", int priority = 0, string archiveId = "", string voiceResource = "")
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Story entries require stable IDs and text.");
            Id = id; Title = title ?? ""; Text = text; Speaker = speaker ?? ""; Category = category ?? "";
            Trigger = trigger ?? ""; OnceScope = onceScope ?? ""; Priority = priority;
            ArchiveId = archiveId ?? ""; VoiceResource = voiceResource ?? "";
        }
    }

    public sealed class NarrativeCatalog
    {
        public const string ResourceName = "Narrative/catalog";
        public const string ClocktowerSketch = "home_clocktower_sketch";
        public const string NateProfile = "profile_nate_ward";
        public const string CatchLedger = "evidence_catch_ledger";
        public const string MissingRegister = "evidence_missing_register";
        public const string MedicalNotes = "evidence_medical_notes";
        public const string ChapelMargin = "evidence_chapel_margin";
        public const string Fragment01 = "fragment_01";
        public const string Fragment02 = "fragment_02";
        public const string Fragment03 = "fragment_03";

        private readonly Dictionary<string, StoryEntry> _archives;
        private readonly Dictionary<string, StoryEntry> _lines;
        public IReadOnlyList<StoryEntry> Archives { get; }
        public IReadOnlyList<StoryEntry> Lines { get; }

        [Serializable] private sealed class Data { public Entry[] archives; public Entry[] lines; }
        [Serializable] private sealed class Entry
        {
            public string id, title, text, speaker, category, trigger, onceScope, archiveId, voiceResource;
            public int priority;
        }

        private NarrativeCatalog(List<StoryEntry> archives, List<StoryEntry> lines)
        {
            _archives = Index(archives);
            _lines = Index(lines);
            Archives = new ReadOnlyCollection<StoryEntry>(archives);
            Lines = new ReadOnlyCollection<StoryEntry>(lines);
        }

        public static NarrativeCatalog LoadDefault()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null) throw new InvalidOperationException("Missing narrative catalog: " + ResourceName);
            return Parse(asset.text);
        }

        public static NarrativeCatalog Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Empty narrative catalog.", nameof(json));
            var data = JsonUtility.FromJson<Data>(json);
            if (data?.archives == null || data.lines == null) throw new ArgumentException("Narrative archives and lines are required.", nameof(json));
            var catalog = new NarrativeCatalog(Definitions(data.archives), Definitions(data.lines));
            foreach (var line in catalog.Lines)
                if (!string.IsNullOrEmpty(line.ArchiveId) && catalog.GetArchive(line.ArchiveId) == null)
                    throw new ArgumentException("Missing referenced narrative archive: " + line.ArchiveId, nameof(json));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                if (catalog.GodIntroduction(god) == null) throw new ArgumentException("A god introduction is missing.", nameof(json));
            return catalog;
        }

        public StoryEntry GetArchive(string id) => id != null && _archives.TryGetValue(id, out var entry) ? entry : null;
        public StoryEntry GetLine(string id) => id != null && _lines.TryGetValue(id, out var entry) ? entry : null;

        public StoryEntry GodIntroduction(BlessingGod god) => GetLine(god switch
        {
            BlessingGod.KindledSun => "god_kindled_sun",
            BlessingGod.MutedNight => "god_muted_night",
            BlessingGod.DevouringMaw => "god_devouring_maw",
            _ => throw new ArgumentOutOfRangeException(nameof(god))
        });

        // Display callers must still consult progress before using a complete name.
        public static string GodName(BlessingGod god) => BlessingCatalog.GodName(god);

        private static List<StoryEntry> Definitions(Entry[] entries)
        {
            var result = new List<StoryEntry>();
            foreach (var entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null narrative entry.");
                result.Add(new StoryEntry(entry.id, entry.title, entry.text, entry.speaker, entry.category,
                    entry.trigger, entry.onceScope, entry.priority, entry.archiveId, entry.voiceResource));
            }
            return result;
        }

        private static Dictionary<string, StoryEntry> Index(List<StoryEntry> entries)
        {
            var index = new Dictionary<string, StoryEntry>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (index.ContainsKey(entry.Id)) throw new ArgumentException("Duplicate narrative ID: " + entry.Id);
                index.Add(entry.Id, entry);
            }
            return index;
        }
    }
}
