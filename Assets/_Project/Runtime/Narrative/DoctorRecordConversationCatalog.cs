using System;
using System.Collections.Generic;
using UnityEngine;

namespace Whisper.Narrative
{
    /// <summary>Evidence-backed home topics; opening or replaying them never grants an archive.</summary>
    public sealed class DoctorRecordConversationCatalog
    {
        public const string ResourceName = "Narrative/doctor_records";
        [Serializable] public sealed class Line { public string speaker, text; }
        [Serializable] public sealed class Conversation { public string id; public string[] requiresArchives; public Line[] lines; }
        [Serializable] private sealed class Document { public Conversation[] conversations; }
        public IReadOnlyList<Conversation> Conversations { get; }

        private DoctorRecordConversationCatalog(Conversation[] conversations) => Conversations = Array.AsReadOnly(conversations);

        public static DoctorRecordConversationCatalog LoadDefault()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null) throw new InvalidOperationException("Missing doctor record conversations.");
            return Parse(asset.text, NarrativeCatalog.LoadDefault());
        }

        public static DoctorRecordConversationCatalog Parse(string json, NarrativeCatalog narrative)
        {
            var entries = JsonUtility.FromJson<Document>(json)?.conversations;
            if (entries == null || entries.Length == 0) throw new ArgumentException("Doctor conversations are required.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || !ids.Add(entry.id) ||
                    entry.requiresArchives == null || entry.requiresArchives.Length == 0 || entry.lines == null || entry.lines.Length == 0)
                    throw new ArgumentException("Invalid doctor conversation.");
                foreach (var id in entry.requiresArchives)
                    if (narrative.GetArchive(id) == null) throw new ArgumentException("Unknown doctor evidence: " + id);
                foreach (var line in entry.lines)
                    if (line == null || (line.speaker != "奈特·沃德" && line.speaker != "骸") || string.IsNullOrWhiteSpace(line.text))
                        throw new ArgumentException("Invalid doctor dialogue line: " + entry.id);
            }
            return new DoctorRecordConversationCatalog(entries);
        }

        public IReadOnlyList<Line> AvailableLines(NarrativeProgress progress)
        {
            var lines = new List<Line>();
            foreach (var conversation in Conversations)
            {
                var available = progress != null;
                foreach (var id in conversation.requiresArchives) available &= progress?.Archives.Contains(id) == true;
                if (available) lines.AddRange(conversation.lines);
            }
            return lines.AsReadOnly();
        }
    }
}
