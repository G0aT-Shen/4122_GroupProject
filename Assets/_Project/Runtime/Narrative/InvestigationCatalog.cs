using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Whisper.Narrative
{
    /// <summary>Physical evidence gates, independent of encounter counts and god dialogue.</summary>
    public sealed class InvestigationClue
    {
        public string Id { get; }
        public string Artifact { get; }
        public IReadOnlyList<string> RoomKinds { get; }
        public IReadOnlyList<string> RequiresArchives { get; }
        public Vector2 Offset { get; }
        public bool RequiresRoomClear { get; }
        public bool PostVictoryOnly { get; }
        public bool ClosesListeningWindow { get; }
        public bool RequiresPreparedInvestigation { get; }

        internal InvestigationClue(string id, string artifact, string[] rooms, string[] prerequisites,
            Vector2 offset, bool clear, bool postVictory, bool closesWindow, bool prepared)
        {
            Id = id; Artifact = artifact;
            RoomKinds = Array.AsReadOnly(rooms ?? Array.Empty<string>());
            RequiresArchives = Array.AsReadOnly(prerequisites ?? Array.Empty<string>());
            Offset = offset; RequiresRoomClear = clear; PostVictoryOnly = postVictory;
            ClosesListeningWindow = closesWindow; RequiresPreparedInvestigation = prepared;
        }

        public bool IsAvailable(NarrativeProgress progress, string roomKind, bool roomCleared, bool postVictory)
        {
            if (progress == null || progress.Archives.Contains(Id)) return false;
            if (PostVictoryOnly && !postVictory) return false;
            if (RequiresPreparedInvestigation && !progress.CanInvestigateLateEvidence) return false;
            // The bishop's confiscated effects remain accessible after the fight. Missing a
            // branch room can be recovered without requiring one particular random route.
            var roomMatches = postVictory && roomKind == "boss";
            foreach (var room in RoomKinds) roomMatches |= room == roomKind;
            if (!roomMatches || (RequiresRoomClear && !roomCleared)) return false;
            foreach (var prerequisite in RequiresArchives)
                if (!progress.Archives.Contains(prerequisite)) return false;
            return true;
        }
    }

    public sealed class InvestigationCatalog
    {
        public const string ResourceName = "Narrative/investigation";
        public const string FatherDeathRecord = "evidence_listening_death_register";
        public const string FinalSeal = "evidence_listening_seal";
        public IReadOnlyList<InvestigationClue> Clues { get; }
        private readonly Dictionary<string, InvestigationClue> _index = new(StringComparer.Ordinal);
        [Serializable] private sealed class Data { public Entry[] clues; }
        [Serializable] private sealed class Entry
        {
            public string id, artifact;
            public string[] roomKinds, requiresArchives;
            public float x, y;
            public bool requiresRoomClear, postVictoryOnly, closesListeningWindow, requiresPreparedInvestigation;
        }

        private InvestigationCatalog(List<InvestigationClue> clues)
        {
            Clues = new ReadOnlyCollection<InvestigationClue>(clues);
            foreach (var clue in clues)
                if (!_index.TryAdd(clue.Id, clue)) throw new ArgumentException("Duplicate investigation: " + clue.Id);
            foreach (var clue in clues) Visit(clue, new HashSet<string>(), new HashSet<string>());
        }

        public InvestigationClue Get(string id) => id != null && _index.TryGetValue(id, out var clue) ? clue : null;

        public static InvestigationCatalog LoadDefault(NarrativeCatalog narrative)
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null) throw new InvalidOperationException("Missing investigation catalog.");
            return Parse(asset.text, narrative);
        }

        public static InvestigationCatalog Parse(string json, NarrativeCatalog narrative)
        {
            var data = JsonUtility.FromJson<Data>(json);
            if (data?.clues == null) throw new ArgumentException("Investigation clues are required.");
            var clues = new List<InvestigationClue>();
            foreach (var entry in data.clues)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.id) || entry.roomKinds == null || entry.roomKinds.Length == 0)
                    throw new ArgumentException("Each investigation needs an ID and a room.");
                if (narrative.GetArchive(entry.id) == null || narrative.GetLine(entry.id) == null)
                    throw new ArgumentException("Investigation archive/response missing: " + entry.id);
                if (entry.requiresArchives != null)
                    foreach (var prerequisite in entry.requiresArchives)
                        if (narrative.GetArchive(prerequisite) == null)
                            throw new ArgumentException("Unknown investigation prerequisite: " + prerequisite);
                if (entry.closesListeningWindow && (!entry.postVictoryOnly || entry.id != FinalSeal))
                    throw new ArgumentException("The listening window closes only at the final post-victory evidence.");
                clues.Add(new InvestigationClue(entry.id, entry.artifact, entry.roomKinds, entry.requiresArchives,
                    new Vector2(entry.x, entry.y), entry.requiresRoomClear, entry.postVictoryOnly, entry.closesListeningWindow, entry.requiresPreparedInvestigation));
            }
            return new InvestigationCatalog(clues);
        }

        private void Visit(InvestigationClue clue, HashSet<string> visiting, HashSet<string> visited)
        {
            if (visited.Contains(clue.Id)) return;
            if (!visiting.Add(clue.Id)) throw new ArgumentException("Cyclic investigation prerequisites: " + clue.Id);
            foreach (var prerequisite in clue.RequiresArchives)
                if (_index.TryGetValue(prerequisite, out var parent)) Visit(parent, visiting, visited);
            visiting.Remove(clue.Id); visited.Add(clue.Id);
        }
    }
}
