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

    public sealed class GodDialogueLine
    {
        public string Text { get; }
        public string Speaker { get; }
        public bool IsPlayer => Speaker == "player";
        public bool RevealsName { get; }
        public string VoiceResource { get; }

        public GodDialogueLine(string text, string speaker, bool revealsName = false, string voiceResource = "")
        {
            if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("God dialogue requires text.", nameof(text));
            if (speaker != "god" && speaker != "player")
                throw new ArgumentException("God dialogue speakers must be god or player.", nameof(speaker));
            if (revealsName && speaker != "god")
                throw new ArgumentException("Only a god's own dialogue may reveal its name.", nameof(revealsName));
            Text = text;
            Speaker = speaker;
            RevealsName = revealsName;
            VoiceResource = voiceResource ?? "";
        }
    }

    public sealed class GodConversation
    {
        public string Id { get; }
        public BlessingGod God { get; }
        public IReadOnlyList<GodDialogueLine> Lines { get; }
        public bool Ambient { get; }
        public IReadOnlyList<string> RequiresArchives { get; }
        public bool RequiresBossDefeated { get; }
        public IReadOnlyList<BlessingGod> RequiresKnownGods { get; }
        // A selected offer belongs to one encounter. A delayed callback cannot complete a later encounter.
        internal int? OfferedAtSequence { get; }
        public NarrativeStoryStage? StoryStage { get; }

        public GodConversation(string id, BlessingGod god, IEnumerable<GodDialogueLine> lines, bool ambient = false,
            IEnumerable<string> requiresArchives = null, bool requiresBossDefeated = false,
            IEnumerable<BlessingGod> requiresKnownGods = null, NarrativeStoryStage? storyStage = null)
            : this(id, god, lines, ambient, requiresArchives, requiresBossDefeated, requiresKnownGods, storyStage, null) { }

        private GodConversation(string id, BlessingGod god, IEnumerable<GodDialogueLine> lines, bool ambient,
            IEnumerable<string> requiresArchives, bool requiresBossDefeated,
            IEnumerable<BlessingGod> requiresKnownGods, NarrativeStoryStage? storyStage, int? offeredAtSequence)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("God conversations require stable IDs.", nameof(id));
            if (!Enum.IsDefined(typeof(BlessingGod), god)) throw new ArgumentOutOfRangeException(nameof(god));
            var lineList = lines == null ? new List<GodDialogueLine>() : new List<GodDialogueLine>(lines);
            if (lineList.Count == 0 || lineList.Contains(null))
                throw new ArgumentException("God conversations require dialogue lines.", nameof(lines));
            var archiveList = new List<string>();
            if (requiresArchives != null)
                foreach (var archive in requiresArchives)
                {
                    if (string.IsNullOrWhiteSpace(archive)) throw new ArgumentException("Empty conversation prerequisite.", nameof(requiresArchives));
                    if (!archiveList.Contains(archive)) archiveList.Add(archive);
                }
            var knownGodList = new List<BlessingGod>();
            if (requiresKnownGods != null)
                foreach (var requiredGod in requiresKnownGods)
                {
                    if (!Enum.IsDefined(typeof(BlessingGod), requiredGod))
                        throw new ArgumentOutOfRangeException(nameof(requiresKnownGods));
                    if (!knownGodList.Contains(requiredGod)) knownGodList.Add(requiredGod);
                }
            Id = id;
            God = god;
            Lines = new ReadOnlyCollection<GodDialogueLine>(lineList);
            Ambient = ambient;
            RequiresArchives = new ReadOnlyCollection<string>(archiveList);
            RequiresBossDefeated = requiresBossDefeated;
            RequiresKnownGods = new ReadOnlyCollection<BlessingGod>(knownGodList);
            OfferedAtSequence = offeredAtSequence;
            StoryStage = storyStage;
        }

        public bool IsAvailable(NarrativeProgress progress)
        {
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            if (StoryStage.HasValue && StoryStage.Value != progress.StoryStage) return false;
            if (RequiresBossDefeated && !progress.BossDefeated) return false;
            foreach (var archive in RequiresArchives)
                if (!progress.Archives.Contains(archive)) return false;
            foreach (var god in RequiresKnownGods)
                if (!progress.KnownGodNames.Contains(god)) return false;
            return true;
        }

        internal GodConversation Offer(NarrativeProgress progress) => new GodConversation(Id, God, Lines, Ambient,
            RequiresArchives, RequiresBossDefeated, RequiresKnownGods, StoryStage, progress.GodConversationSequence(God));
    }

    public sealed partial class NarrativeCatalog
    {
        public const string ResourceName = "Narrative/catalog";
        public const string ClocktowerSketch = "home_clocktower_sketch";
        public const string NateProfile = "profile_nate_ward";
        public const string CatchLedger = "evidence_catch_ledger";
        public const string MissingRegister = "evidence_missing_register";
        public const string MedicalNotes = "evidence_medical_notes";
        public const string ChapelMargin = "evidence_chapel_margin";
        public const string CaseReview = "evidence_case_review";
        public const string Fragment01 = "fragment_01";
        public const string Fragment02 = "fragment_02";
        public const string Fragment03 = "fragment_03";

        private readonly Dictionary<string, StoryEntry> _archives;
        private readonly Dictionary<string, StoryEntry> _lines;
        private readonly Dictionary<BlessingGod, List<GodConversation>> _godConversations;
        public IReadOnlyList<StoryEntry> Archives { get; }
        public IReadOnlyList<StoryEntry> Lines { get; }
        public IReadOnlyList<GodConversation> GodConversations { get; }

        [Serializable] private sealed class Data
        {
            public Entry[] archives;
            public Entry[] lines;
            public Conversation[] godConversations, blessingAcquisitionConversations;
        }
        [Serializable] private sealed class Entry
        {
            public string id, title, text, speaker, category, trigger, onceScope, archiveId, voiceResource;
            public int priority;
        }
        [Serializable] private sealed class Conversation
        {
            public string id, god, storyStage;
            public bool ambient, requiresBossDefeated;
            public string[] requiresArchives, requiresKnownGods, requiresHeldGods;
            public DialogueLine[] lines, repeatLines, fatherDeathLines, sealedLines;
        }
        [Serializable] private sealed class DialogueLine
        {
            public string speaker, text, voiceResource;
            public bool revealsName;
        }

        private NarrativeCatalog(List<StoryEntry> archives, List<StoryEntry> lines, List<GodConversation> conversations,
            List<BlessingAcquisitionConversation> acquisitionConversations)
        {
            _archives = Index(archives);
            _lines = Index(lines);
            Archives = new ReadOnlyCollection<StoryEntry>(archives);
            Lines = new ReadOnlyCollection<StoryEntry>(lines);
            GodConversations = new ReadOnlyCollection<GodConversation>(conversations);
            BlessingAcquisitionConversations = new ReadOnlyCollection<BlessingAcquisitionConversation>(acquisitionConversations);
            _godConversations = new Dictionary<BlessingGod, List<GodConversation>>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var conversation in conversations)
            {
                if (!ids.Add(conversation.Id)) throw new ArgumentException("Duplicate god conversation ID: " + conversation.Id);
                if (!_godConversations.TryGetValue(conversation.God, out var godList))
                {
                    godList = new List<GodConversation>();
                    _godConversations.Add(conversation.God, godList);
                }
                godList.Add(conversation);
            }
            ValidateAcquisitionConversations(ids);
        }

        public static NarrativeCatalog LoadDefault()
        {
            var asset = Resources.Load<TextAsset>(ResourceName);
            if (asset == null) throw new InvalidOperationException("Missing narrative catalog: " + ResourceName);
            var catalog = Parse(asset.text);
            catalog.ValidateGodConversations();
            return catalog;
        }

        public static NarrativeCatalog Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ArgumentException("Empty narrative catalog.", nameof(json));
            var data = JsonUtility.FromJson<Data>(json);
            if (data?.archives == null || data.lines == null) throw new ArgumentException("Narrative archives and lines are required.", nameof(json));
            var catalog = new NarrativeCatalog(Definitions(data.archives), Definitions(data.lines),
                ConversationDefinitions(data.godConversations), AcquisitionDefinitions(data.blessingAcquisitionConversations));
            foreach (var line in catalog.Lines)
                if (!string.IsNullOrEmpty(line.ArchiveId) && catalog.GetArchive(line.ArchiveId) == null)
                    throw new ArgumentException("Missing referenced narrative archive: " + line.ArchiveId, nameof(json));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                if (catalog.GodIntroduction(god) == null) throw new ArgumentException("A god introduction is missing.", nameof(json));
            foreach (var conversation in catalog.GodConversations)
                foreach (var archiveId in conversation.RequiresArchives)
                    if (catalog.GetArchive(archiveId) == null)
                        throw new ArgumentException("Missing referenced conversation archive: " + archiveId, nameof(json));
            if (catalog.GodConversations.Count > 0) catalog.ValidateGodConversations();
            return catalog;
        }

        public StoryEntry GetArchive(string id) => id != null && _archives.TryGetValue(id, out var entry) ? entry : null;
        public StoryEntry GetLine(string id) => id != null && _lines.TryGetValue(id, out var entry) ? entry : null;

        public GodConversation NextGodConversation(BlessingGod god, NarrativeProgress progress)
        {
            if (!Enum.IsDefined(typeof(BlessingGod), god)) throw new ArgumentOutOfRangeException(nameof(god));
            if (progress == null) throw new ArgumentNullException(nameof(progress));
            if (!_godConversations.TryGetValue(god, out var conversations)) return null;
            // The first two story encounters always precede optional evidence branches and ambient lines.
            var openingCount = 0;
            foreach (var conversation in conversations)
            {
                if (conversation.Ambient) continue;
                if (openingCount++ >= 2) break;
                if (!progress.HasCompletedGodConversation(conversation.Id))
                    return conversation.IsAvailable(progress) ? conversation.Offer(progress) : null;
            }
            // Facts learned across runs take precedence over old optional speculation.
            var staged = conversations.FindAll(c => c.StoryStage == progress.StoryStage && c.IsAvailable(progress));
            foreach (var conversation in staged)
                if (!progress.HasCompletedGodConversation(conversation.Id)) return conversation.Offer(progress);
            if (progress.StoryStage >= NarrativeStoryStage.FatherDeath && staged.Count > 0)
            {
                var last = progress.LastGodConversation(god);
                var next = staged.Find(c => c.Ambient && c.Id != last);
                return next?.Offer(progress);
            }
            foreach (var conversation in conversations)
                if (!conversation.Ambient && !progress.HasCompletedGodConversation(conversation.Id) && conversation.IsAvailable(progress))
                    return conversation.Offer(progress);
            foreach (var conversation in conversations)
                if (conversation.Ambient && !progress.HasCompletedGodConversation(conversation.Id) && conversation.IsAvailable(progress))
                    return conversation.Offer(progress);

            // Once every ambient exchange has been heard, cycle from this god's last exchange.
            var previous = progress.LastGodConversation(god);
            var previousIndex = conversations.FindIndex(conversation => conversation.Id == previous);
            for (var offset = 1; offset <= conversations.Count; offset++)
            {
                var conversation = conversations[(previousIndex + offset) % conversations.Count];
                if (conversation.Ambient && conversation.Id != previous && conversation.IsAvailable(progress))
                    return conversation.Offer(progress);
            }
            return null;
        }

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

        private static List<GodConversation> ConversationDefinitions(Conversation[] entries)
        {
            var result = new List<GodConversation>();
            if (entries == null) return result; // Older test catalogs and tools may still contain introductions only.
            foreach (var entry in entries)
            {
                if (entry == null) throw new ArgumentException("Null god conversation.");
                if (!Enum.TryParse(entry.god, out BlessingGod god) || !Enum.IsDefined(typeof(BlessingGod), god))
                    throw new ArgumentException("Unknown conversation god: " + entry.god);
                var lines = new List<GodDialogueLine>();
                if (entry.lines != null)
                    foreach (var line in entry.lines)
                    {
                        if (line == null) throw new ArgumentException("Null god dialogue line.");
                        lines.Add(new GodDialogueLine(line.text, line.speaker, line.revealsName, line.voiceResource));
                    }
                var requiredGods = new List<BlessingGod>();
                if (entry.requiresKnownGods != null)
                    foreach (var godName in entry.requiresKnownGods)
                    {
                        if (!Enum.TryParse(godName, out BlessingGod requiredGod) || !Enum.IsDefined(typeof(BlessingGod), requiredGod))
                            throw new ArgumentException("Unknown required conversation god: " + godName);
                        requiredGods.Add(requiredGod);
                    }
                result.Add(new GodConversation(entry.id, god, lines, entry.ambient, entry.requiresArchives,
                    entry.requiresBossDefeated, requiredGods, ParseStoryStage(entry.storyStage)));
            }
            return result;
        }

        private static NarrativeStoryStage? ParseStoryStage(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            if (Enum.TryParse(value, out NarrativeStoryStage stage) && Enum.IsDefined(typeof(NarrativeStoryStage), stage)) return stage;
            throw new ArgumentException("Unknown narrative story stage: " + value);
        }

        private void ValidateGodConversations()
        {
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                if (!_godConversations.TryGetValue(god, out var conversations))
                    throw new ArgumentException("Missing god conversations: " + god);
                var openings = new List<GodConversation>();
                var ambientCount = 0;
                foreach (var conversation in conversations)
                    if (conversation.Ambient) ambientCount++;
                    else if (openings.Count < 2) openings.Add(conversation);
                if (openings.Count < 2 || ambientCount < 2)
                    throw new ArgumentException("Each god requires two opening encounters and at least two ambient exchanges: " + god);
                for (var i = 0; i < openings.Count; i++)
                {
                    var conversation = openings[i];
                    if (conversation.StoryStage.HasValue || conversation.RequiresArchives.Count > 0 || conversation.RequiresBossDefeated || conversation.RequiresKnownGods.Count > 0)
                        throw new ArgumentException("Opening god encounters cannot require evidence or other god names: " + conversation.Id);
                    var revealsName = false;
                    foreach (var line in conversation.Lines) revealsName |= line.RevealsName;
                    if (revealsName != (i == 1))
                        throw new ArgumentException("The god's name must be revealed at the second encounter: " + god);
                }
            }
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
