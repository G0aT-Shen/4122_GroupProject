using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Whisper.Blessings;
using Whisper.Core;

namespace Whisper.Narrative
{
    public enum NarrativeStoryStage { Investigation, FirstVictory, FatherDeath, Sealed }
    public enum NarrativeRunEndReason { Death, Victory, Interrupted }
    public enum ProstheticSlot { Arm, Leg, Heart }

    [Serializable]
    internal sealed class GodConversationReceiptData
    {
        public string god;
        public string conversationId;
        public int sequence;
    }

    // Pure save data. Live Unity objects, room instances and subtitle queues never enter this model.
    [Serializable]
    internal sealed class NarrativeProgressData
    {
        public int openingPresentationStage; // 0: new file, 1: film seen, 2: objective finished.
        public List<string> knownGodNames = new List<string>();
        public List<string> completedGodConversations = new List<string>();
        public List<GodConversationReceiptData> lastGodConversations = new List<GodConversationReceiptData>();
        public List<string> archives = new List<string>();
        public List<string> readArchives = new List<string>();
        public List<string> settledRunIds = new List<string>();
        public List<string> completedAcquisitionExchanges = new List<string>();
        public bool investigationPreparedForRun;
        public int deathCount;
        public bool bossDefeated;
        public int oraclePages;
        public int sanUpgrade;
        public int prostheticArmLevel, prostheticLegLevel, prostheticHeartLevel;
        public List<string> unlockedTemplates = new List<string>();
        public bool equippedArm, equippedLeg, equippedHeart;
        public int deepResidue, activeRunDeepResidue, lastRunDeepResidue;
        public List<string> activeRunResidueSources = new List<string>();
        public List<string> unlockedPrayers = new List<string>();
        public string selectedPrayer = "";
        public string activeRunId = "";
        public int activeRunEarnedPages;
        public bool activeRunBossDefeated;
        public string lastRunId = "";
        public string lastRunEndReason = "";
        public int lastRunSettledPages;
    }

    // Immutable published snapshot: a failed disk transaction cannot partially spend resources.
    public sealed class NarrativeProgress
    {
        private readonly NarrativeProgressData _data;
        public bool OpeningFilmSeen => _data.openingPresentationStage >= 1;
        public bool OpeningObjectiveSeen => _data.openingPresentationStage >= 2;
        public ReadOnlyCollection<BlessingGod> KnownGodNames { get; }
        public ReadOnlyCollection<string> CompletedGodConversations { get; }
        public ReadOnlyCollection<string> Archives { get; }
        public ReadOnlyCollection<string> ReadArchives { get; }
        public ReadOnlyCollection<string> SettledRunIds { get; }
        public ReadOnlyCollection<string> CompletedAcquisitionExchanges { get; }
        public bool InvestigationReviewed => Archives.Contains(NarrativeCatalog.CaseReview);
        // Retained after settlement because post-victory exploration belongs to the same departure.
        public bool CanInvestigateLateEvidence => _data.investigationPreparedForRun ||
            Archives.Contains(InvestigationCatalog.FatherDeathRecord) || Archives.Contains(InvestigationCatalog.FinalSeal);
        public NarrativeStoryStage StoryStage => Archives.Contains(InvestigationCatalog.FinalSeal) ? NarrativeStoryStage.Sealed :
            Archives.Contains(InvestigationCatalog.FatherDeathRecord) ? NarrativeStoryStage.FatherDeath :
            BossDefeated ? NarrativeStoryStage.FirstVictory : NarrativeStoryStage.Investigation;
        public int DeathCount => _data.deathCount;
        public bool BossDefeated => _data.bossDefeated;
        public int OraclePages => _data.oraclePages;
        public int SanUpgrade => _data.sanUpgrade;
        public int ProstheticArmLevel => _data.prostheticArmLevel;
        public int ProstheticLegLevel => _data.prostheticLegLevel;
        public int ProstheticHeartLevel => _data.prostheticHeartLevel;
        public ReadOnlyCollection<ProstheticSlot> UnlockedProstheticTemplates { get; }
        public bool IsTemplateUnlocked(ProstheticSlot slot) => UnlockedProstheticTemplates.Contains(slot);
        public bool EquippedArm => _data.equippedArm;
        public bool EquippedLeg => _data.equippedLeg;
        public bool EquippedHeart => _data.equippedHeart;
        public int DeepResidue => _data.deepResidue;
        public int ActiveRunDeepResidue => _data.activeRunDeepResidue;
        public int LastRunDeepResidue => _data.lastRunDeepResidue;
        public ReadOnlyCollection<string> ActiveRunResidueSources { get; }
        public ReadOnlyCollection<BlessingGod> UnlockedPrayers { get; }
        public BlessingGod? SelectedPrayer => Enum.TryParse(_data.selectedPrayer, out BlessingGod god) &&
            Enum.IsDefined(typeof(BlessingGod), god) ? god : null;
        public int ProstheticLevel(ProstheticSlot slot) => slot switch
        { ProstheticSlot.Arm => ProstheticArmLevel, ProstheticSlot.Leg => ProstheticLegLevel, ProstheticSlot.Heart => ProstheticHeartLevel, _ => 0 };
        public bool IsEquipped(ProstheticSlot slot) => slot switch
        { ProstheticSlot.Arm => EquippedArm, ProstheticSlot.Leg => EquippedLeg, ProstheticSlot.Heart => EquippedHeart, _ => false };
        public string ActiveRunId => _data.activeRunId;
        public int ActiveRunEarnedPages => _data.activeRunEarnedPages;
        public bool ActiveRunBossDefeated => _data.activeRunBossDefeated;
        public string LastRunId => _data.lastRunId;
        public string LastRunEndReason => _data.lastRunEndReason;
        public int LastRunSettledPages => _data.lastRunSettledPages;

        public bool HasCompletedGodConversation(string id) => id != null && CompletedGodConversations.Contains(id);

        public bool IsCurrentGodConversationOffer(GodConversation conversation) => conversation != null &&
            conversation.IsAvailable(this) &&
            (!conversation.OfferedAtSequence.HasValue || conversation.OfferedAtSequence.Value == GodConversationSequence(conversation.God)) &&
            (conversation.Ambient || !HasCompletedGodConversation(conversation.Id));

        public string LastGodConversation(BlessingGod god)
        {
            var key = god.ToString();
            foreach (var receipt in _data.lastGodConversations)
                if (receipt.god == key) return receipt.conversationId;
            return "";
        }

        internal int GodConversationSequence(BlessingGod god)
        {
            var key = god.ToString();
            foreach (var receipt in _data.lastGodConversations)
                if (receipt.god == key) return receipt.sequence;
            return 0;
        }

        public NarrativeProgress() : this(new NarrativeProgressData()) { }

        internal NarrativeProgress(NarrativeProgressData data)
        {
            _data = Copy(data);
            var gods = new List<BlessingGod>();
            foreach (var name in _data.knownGodNames)
                if (Enum.TryParse(name, out BlessingGod god) && Enum.IsDefined(typeof(BlessingGod), god) && !gods.Contains(god))
                    gods.Add(god);
            KnownGodNames = new ReadOnlyCollection<BlessingGod>(gods);
            CompletedGodConversations = new ReadOnlyCollection<string>(_data.completedGodConversations);
            CompletedAcquisitionExchanges = new ReadOnlyCollection<string>(_data.completedAcquisitionExchanges);
            Archives = new ReadOnlyCollection<string>(_data.archives);
            ReadArchives = new ReadOnlyCollection<string>(_data.readArchives);
            SettledRunIds = new ReadOnlyCollection<string>(_data.settledRunIds);
            ActiveRunResidueSources = new ReadOnlyCollection<string>(_data.activeRunResidueSources);
            var templates = new List<ProstheticSlot>();
            foreach (var name in _data.unlockedTemplates)
                if (Enum.TryParse(name, out ProstheticSlot slot) && Enum.IsDefined(typeof(ProstheticSlot), slot) && !templates.Contains(slot)) templates.Add(slot);
            UnlockedProstheticTemplates = new ReadOnlyCollection<ProstheticSlot>(templates);
            var prayers = new List<BlessingGod>();
            foreach (var name in _data.unlockedPrayers)
                if (Enum.TryParse(name, out BlessingGod god) && Enum.IsDefined(typeof(BlessingGod), god) && !prayers.Contains(god)) prayers.Add(god);
            UnlockedPrayers = new ReadOnlyCollection<BlessingGod>(prayers);
        }

        internal NarrativeProgressData CopyData() => Copy(_data);

        private static NarrativeProgressData Copy(NarrativeProgressData data) => new NarrativeProgressData
        {
            openingPresentationStage = data.openingPresentationStage,
            knownGodNames = CopyIds(data.knownGodNames), archives = CopyIds(data.archives),
            completedGodConversations = CopyIds(data.completedGodConversations),
            completedAcquisitionExchanges = CopyIds(data.completedAcquisitionExchanges),
            investigationPreparedForRun = data.investigationPreparedForRun,
            lastGodConversations = CopyConversationReceipts(data.lastGodConversations),
            readArchives = CopyIds(data.readArchives), settledRunIds = CopyIds(data.settledRunIds),
            deathCount = data.deathCount, bossDefeated = data.bossDefeated,
            oraclePages = data.oraclePages, sanUpgrade = data.sanUpgrade,
            prostheticArmLevel = data.prostheticArmLevel, prostheticLegLevel = data.prostheticLegLevel, prostheticHeartLevel = data.prostheticHeartLevel,
            unlockedTemplates = CopyIds(data.unlockedTemplates),
            equippedArm = data.equippedArm, equippedLeg = data.equippedLeg, equippedHeart = data.equippedHeart,
            deepResidue = data.deepResidue, activeRunDeepResidue = data.activeRunDeepResidue, lastRunDeepResidue = data.lastRunDeepResidue,
            activeRunResidueSources = CopyIds(data.activeRunResidueSources), unlockedPrayers = CopyIds(data.unlockedPrayers),
            selectedPrayer = data.selectedPrayer ?? "",
            activeRunId = data.activeRunId ?? "", activeRunEarnedPages = data.activeRunEarnedPages,
            activeRunBossDefeated = data.activeRunBossDefeated,
            lastRunId = data.lastRunId ?? "", lastRunEndReason = data.lastRunEndReason ?? "",
            lastRunSettledPages = data.lastRunSettledPages
        };

        private static List<GodConversationReceiptData> CopyConversationReceipts(List<GodConversationReceiptData> source)
        {
            var result = new List<GodConversationReceiptData>();
            if (source == null) return result;
            foreach (var receipt in source)
                if (receipt != null)
                    result.Add(new GodConversationReceiptData
                    { god = receipt.god, conversationId = receipt.conversationId, sequence = receipt.sequence });
            return result;
        }

        private static List<string> CopyIds(List<string> source)
        {
            var result = new List<string>();
            if (source == null) return result;
            foreach (var id in source)
                if (!string.IsNullOrWhiteSpace(id) && !result.Contains(id)) result.Add(id);
            return result;
        }
    }

    public interface INarrativeProgressStore
    {
        NarrativeProgress Load();
        bool TrySave(NarrativeProgress progress, out string error);
    }

    public sealed class NarrativeProgressService
    {
        public const int BaseSanMaximum = 100;
        public const int SanUpgradeAmount = 5;
        internal const int MaxRepresentableLampLevel = (int.MaxValue - BaseSanMaximum) / SanUpgradeAmount;
        public int NextSanUpgradeCost => State.SanUpgrade + 1;
        // Home integration trial prices; these are not the GDD's frozen module acquisition rules.
        public const int PrayerUnlockCost = 1;
        public const int RouteResearchCost = 1;
        public const int ProstheticTemplateCost = 1;
        private readonly INarrativeProgressStore _store;
        private readonly HashSet<GodConversation> _completedOffers = new HashSet<GodConversation>();
        private bool _committing;

        public NarrativeProgress State { get; private set; }
        public string LastError { get; private set; } = "";
        public int NextRunSanMaximum => BaseSanMaximum + SanUpgradeAmount * State.SanUpgrade -
            (State.EquippedArm ? 5 : 0) - (State.EquippedLeg ? 5 : 0) - (State.EquippedHeart ? 10 : 0);
        public int CurrentRunSanMaximum => NextRunSanMaximum;
        public event Action Changed;

        public NarrativeProgressService(INarrativeProgressStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            State = _store.Load() ?? new NarrativeProgress();
        }

        public bool IsGodKnown(BlessingGod god) => State.KnownGodNames.Contains(god);
        public bool HasArchive(string id) => State.Archives.Contains(id);
        public bool IsRead(string id) => State.ReadArchives.Contains(id);
        public bool MarkOpeningFilmSeen() => Commit(data =>
        {
            if (data.openingPresentationStage >= 1) return false;
            data.openingPresentationStage = 1;
            return true;
        });
        public bool MarkOpeningObjectiveSeen() => Commit(data =>
        {
            if (data.openingPresentationStage >= 2) return false;
            data.openingPresentationStage = 2;
            return true;
        });
        public bool IsCurrentGodConversationOffer(GodConversation conversation) => conversation != null &&
            !_completedOffers.Contains(conversation) && State.IsCurrentGodConversationOffer(conversation);

        public bool BeginRun(string runId = null)
        {
            if (!string.IsNullOrEmpty(State.ActiveRunId)) return NoChange();
            var id = string.IsNullOrWhiteSpace(runId) ? Guid.NewGuid().ToString("N") : runId;
            return Commit(data =>
            {
                if (data.settledRunIds.Contains(id)) return false;
                data.activeRunId = id;
                data.investigationPreparedForRun = State.InvestigationReviewed;
                data.activeRunEarnedPages = 0;
                data.activeRunBossDefeated = false;
                data.activeRunDeepResidue = 0;
                data.activeRunResidueSources.Clear();
                return true;
            });
        }

        // The caller must only submit a real, non-debug ordinary combat clear.
        public bool RecordFirstCombatClear(string runId = null) => Commit(data =>
        {
            if (!MatchesActiveRun(data, runId) || data.activeRunEarnedPages != 0) return false;
            data.activeRunEarnedPages = 1;
            return true;
        });

        // Boss evidence is durable at actual death, before its reward panel is resolved.
        public bool RecordBossDefeated(string runId = null) => Commit(data =>
        {
            if (!MatchesActiveRun(data, runId) || data.activeRunBossDefeated) return false;
            data.activeRunBossDefeated = true;
            data.bossDefeated = true;
            Add(data.archives, NarrativeCatalog.Fragment03);
            return true;
        });

        // Only real elite / Boss rewards call this, with a stable room reward source.
        public bool RecordDeepResidue(int amount, string sourceId, string runId = null)
        {
            if ((amount != 3 && amount != 5) || string.IsNullOrWhiteSpace(sourceId)) return NoChange();
            return Commit(data =>
            {
                if (!MatchesActiveRun(data, runId) || data.activeRunResidueSources.Contains(sourceId) ||
                    data.activeRunDeepResidue > int.MaxValue - amount) return false;
                data.activeRunDeepResidue += amount;
                data.activeRunResidueSources.Add(sourceId);
                return true;
            });
        }

        public bool EndRun(NarrativeRunEndReason reason, string runId = null)
        {
            if (!Enum.IsDefined(typeof(NarrativeRunEndReason), reason)) return NoChange();
            return Commit(data =>
            {
                if (!MatchesActiveRun(data, runId)) return false;
                var earned = data.activeRunEarnedPages;
                if (data.oraclePages > int.MaxValue - earned || data.deepResidue > int.MaxValue - data.activeRunDeepResidue) return false;
                data.oraclePages += earned;
                data.deepResidue += data.activeRunDeepResidue;
                data.lastRunDeepResidue = data.activeRunDeepResidue;
                data.settledRunIds.Add(data.activeRunId);
                data.lastRunId = data.activeRunId;
                data.lastRunEndReason = reason.ToString();
                data.lastRunSettledPages = earned;
                if (reason == NarrativeRunEndReason.Death)
                {
                    if (data.deathCount < int.MaxValue) data.deathCount++;
                    if (data.deathCount == 1) Add(data.archives, NarrativeCatalog.Fragment01);
                    else if (data.deathCount == 2) Add(data.archives, NarrativeCatalog.Fragment02);
                }
                if (reason == NarrativeRunEndReason.Victory)
                {
                    data.bossDefeated = true;
                    Add(data.archives, NarrativeCatalog.Fragment03);
                }
                data.activeRunId = "";
                data.activeRunEarnedPages = 0;
                data.activeRunBossDefeated = false;
                data.activeRunDeepResidue = 0;
                data.activeRunResidueSources.Clear();
                return true;
            });
        }

        public bool ApplySanCollapseLoss(int loss, string runId = null) => Commit(data =>
        {
            if (loss < 0 || !MatchesActiveRun(data, runId)) return false;
            // The caller snapshots loss at collapse time. Save retries must not tax later rewards.
            data.activeRunDeepResidue = data.activeRunDeepResidue == 0 ? 0 : Math.Max(1, data.activeRunDeepResidue - loss);
            return true;
        });

        public bool CollectArchive(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NoChange();
            return Commit(data => Add(data.archives, id));
        }

        public bool CanReviewInvestigation => string.IsNullOrEmpty(State.ActiveRunId) && State.BossDefeated &&
            HasArchive(NarrativeCatalog.ChapelMargin) && HasArchive(NarrativeCatalog.Fragment03) && !State.InvestigationReviewed;

        public bool TryReviewInvestigation()
        {
            if (!CanReviewInvestigation) return NoChange();
            return Commit(data => Add(data.archives, NarrativeCatalog.CaseReview));
        }

        // Separate from ordinary meetings: receiving a second god must not consume a naming encounter.
        public bool RecordAcquisitionExchange(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return NoChange();
            return Commit(data => Add(data.completedAcquisitionExchanges, id));
        }

        public bool RevealGod(BlessingGod god)
        {
            if (!Enum.IsDefined(typeof(BlessingGod), god)) return NoChange();
            return Commit(data => Add(data.knownGodNames, god.ToString()));
        }

        // Completion and name revelation publish together only after the full exchange has been delivered.
        public bool CompleteGodConversation(GodConversation conversation)
        {
            if (!IsCurrentGodConversationOffer(conversation) || !conversation.IsAvailable(State)) return NoChange();
            var saved = Commit(data =>
            {
                var completed = data.completedGodConversations.Contains(conversation.Id);
                if (completed && !conversation.Ambient) return false;
                var godKey = conversation.God.ToString();
                var receipt = data.lastGodConversations.Find(value => value.god == godKey);
                if (receipt != null && (receipt.conversationId == conversation.Id || receipt.sequence == int.MaxValue)) return false;
                Add(data.completedGodConversations, conversation.Id);
                if (receipt == null)
                {
                    receipt = new GodConversationReceiptData { god = godKey };
                    data.lastGodConversations.Add(receipt);
                }
                receipt.conversationId = conversation.Id;
                receipt.sequence++;
                foreach (var line in conversation.Lines)
                    if (line.RevealsName) Add(data.knownGodNames, godKey);
                return true;
            });
            if (saved) _completedOffers.Add(conversation);
            return saved;
        }

        public bool MarkRead(string id) => Commit(data => data.archives.Contains(id) && Add(data.readArchives, id));

        public bool TryPurchaseSanUpgrade() => TryPurchaseSanUpgrade(State.SanUpgrade);

        public bool TryPurchaseSanUpgrade(int expectedLevel) => Commit(data =>
        {
            if (!string.IsNullOrEmpty(data.activeRunId) || data.sanUpgrade != expectedLevel ||
                data.sanUpgrade >= MaxRepresentableLampLevel) return false;
            var cost = data.sanUpgrade + 1;
            if (data.oraclePages < cost) return false;
            data.oraclePages -= cost;
            data.sanUpgrade++;
            return true;
        });

        public static int ProstheticUpgradeCost(int nextLevel) => nextLevel >= 1 && nextLevel <= 3 ? nextLevel * 2 : 0;

        public bool TryUnlockProstheticTemplate(ProstheticSlot slot)
        {
            if (!Enum.IsDefined(typeof(ProstheticSlot), slot)) return NoChange();
            return Commit(data =>
            {
                var key = slot.ToString();
                if (!string.IsNullOrEmpty(data.activeRunId) || data.unlockedTemplates.Contains(key) || data.oraclePages < ProstheticTemplateCost) return false;
                data.oraclePages -= ProstheticTemplateCost;
                data.unlockedTemplates.Add(key);
                return true;
            });
        }

        public bool TryUpgradeProsthetic(ProstheticSlot slot, int expectedLevel = -1)
        {
            if (!Enum.IsDefined(typeof(ProstheticSlot), slot)) return NoChange();
            return Commit(data =>
            {
                if (!string.IsNullOrEmpty(data.activeRunId) || !data.unlockedTemplates.Contains(slot.ToString())) return false;
                var level = slot == ProstheticSlot.Arm ? data.prostheticArmLevel : slot == ProstheticSlot.Leg ? data.prostheticLegLevel : data.prostheticHeartLevel;
                if (level >= 3 || (expectedLevel >= 0 && level != expectedLevel)) return false;
                var cost = ProstheticUpgradeCost(level + 1);
                if (data.deepResidue < cost) return false;
                data.deepResidue -= cost;
                if (slot == ProstheticSlot.Arm) data.prostheticArmLevel++;
                else if (slot == ProstheticSlot.Leg) data.prostheticLegLevel++;
                else data.prostheticHeartLevel++;
                return true;
            });
        }

        public bool TrySetProstheticEquipped(ProstheticSlot slot, bool equipped)
        {
            if (!Enum.IsDefined(typeof(ProstheticSlot), slot)) return NoChange();
            return Commit(data =>
            {
                if (!string.IsNullOrEmpty(data.activeRunId)) return false;
                var level = slot == ProstheticSlot.Arm ? data.prostheticArmLevel : slot == ProstheticSlot.Leg ? data.prostheticLegLevel : data.prostheticHeartLevel;
                var before = slot == ProstheticSlot.Arm ? data.equippedArm : slot == ProstheticSlot.Leg ? data.equippedLeg : data.equippedHeart;
                if (before == equipped || (equipped && level <= 0)) return false;
                if (slot == ProstheticSlot.Arm) data.equippedArm = equipped;
                else if (slot == ProstheticSlot.Leg) data.equippedLeg = equipped;
                else data.equippedHeart = equipped;
                return true;
            });
        }

        public bool TryUnlockPrayer(BlessingGod god)
        {
            if (!Enum.IsDefined(typeof(BlessingGod), god)) return NoChange();
            return Commit(data =>
            {
                var key = god.ToString();
                if (!string.IsNullOrEmpty(data.activeRunId) || !data.knownGodNames.Contains(key) ||
                    data.unlockedPrayers.Contains(key) || data.oraclePages < PrayerUnlockCost) return false;
                data.oraclePages -= PrayerUnlockCost;
                data.unlockedPrayers.Add(key);
                return true;
            });
        }

        public bool TrySelectPrayer(BlessingGod? god)
        {
            if (god.HasValue && !Enum.IsDefined(typeof(BlessingGod), god.Value)) return NoChange();
            return Commit(data =>
            {
                var key = god.HasValue ? god.Value.ToString() : "";
                if (!string.IsNullOrEmpty(data.activeRunId) || data.selectedPrayer == key ||
                    (god.HasValue && (!data.knownGodNames.Contains(key) || !data.unlockedPrayers.Contains(key)))) return false;
                data.selectedPrayer = key;
                return true;
            });
        }

        public bool CanResearchRoute => HasArchive(NarrativeCatalog.ClocktowerSketch) &&
            (HasArchive(NarrativeCatalog.CatchLedger) || HasArchive(NarrativeCatalog.MissingRegister) ||
             HasArchive(NarrativeCatalog.MedicalNotes) || HasArchive(NarrativeCatalog.ChapelMargin));

        public bool TryPurchaseRouteReading() => Commit(data =>
        {
            if (!string.IsNullOrEmpty(data.activeRunId) || data.oraclePages < RouteResearchCost ||
                !data.archives.Contains(NarrativeCatalog.ClocktowerSketch) ||
                !(data.archives.Contains(NarrativeCatalog.CatchLedger) || data.archives.Contains(NarrativeCatalog.MissingRegister) ||
                  data.archives.Contains(NarrativeCatalog.MedicalNotes) || data.archives.Contains(NarrativeCatalog.ChapelMargin))) return false;
            data.oraclePages -= RouteResearchCost;
            return true;
        });

        private static bool MatchesActiveRun(NarrativeProgressData data, string runId) =>
            !string.IsNullOrEmpty(data.activeRunId) &&
            (runId == null || string.Equals(data.activeRunId, runId, StringComparison.Ordinal)) &&
            !data.settledRunIds.Contains(data.activeRunId);

        private static bool Add(List<string> values, string id)
        {
            if (values.Contains(id)) return false;
            values.Add(id);
            return true;
        }

        private bool NoChange() { LastError = ""; return false; }

        private bool Commit(Func<NarrativeProgressData, bool> apply)
        {
            if (_committing) return false;
            LastError = "";
            var next = State.CopyData();
            if (!apply(next)) return false;
            _committing = true;
            try
            {
                var candidate = new NarrativeProgress(next);
                try
                {
                    if (!_store.TrySave(candidate, out var error))
                    {
                        LastError = string.IsNullOrEmpty(error) ? "永久档案未能保存。" : error;
                        return false;
                    }
                }
                catch (Exception error)
                {
                    LastError = "永久档案未能保存：" + error.Message;
                    return false;
                }
                State = candidate;
            }
            finally { _committing = false; }
            Changed?.Invoke();
            return true;
        }
    }
}
