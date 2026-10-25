using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Whisper.Blessings;

namespace Whisper.Narrative
{
    public sealed class BlessingAcquisitionConversation
    {
        public GodConversation Dialogue { get; }
        public IReadOnlyList<BlessingGod> RequiresHeldGods { get; }
        public IReadOnlyList<GodConversation> Variants { get; }
        public GodConversation SelectDialogue(NarrativeProgress progress)
        {
            var index = progress.StoryStage == NarrativeStoryStage.Sealed ? 3 :
                progress.StoryStage == NarrativeStoryStage.FatherDeath ? 2 :
                progress.CompletedAcquisitionExchanges.Contains(Dialogue.Id) ? 1 : 0;
            return Variants[index];
        }

        public BlessingAcquisitionConversation(GodConversation dialogue, IEnumerable<BlessingGod> requiresHeldGods, GodConversation repeat = null, GodConversation fatherDeath = null, GodConversation sealedWindow = null)
        {
            Dialogue = dialogue ?? throw new ArgumentNullException(nameof(dialogue));
            if (dialogue.Ambient || dialogue.RequiresArchives.Count > 0 || dialogue.RequiresBossDefeated || dialogue.RequiresKnownGods.Count > 0)
                throw new ArgumentException("Acquisition exchanges depend on the run's held gods only.", nameof(dialogue));
            foreach (var line in dialogue.Lines)
                if (line.RevealsName)
                    throw new ArgumentException("Acquisition exchanges cannot replace a naming encounter.", nameof(dialogue));
            var held = requiresHeldGods == null ? new List<BlessingGod>() : new List<BlessingGod>(requiresHeldGods);
            if (held.Count < 1 || held.Count > 2)
                throw new ArgumentException("An acquisition exchange requires one or two previously held gods.", nameof(requiresHeldGods));
            var unique = new HashSet<BlessingGod>();
            foreach (var god in held)
                if (!Enum.IsDefined(typeof(BlessingGod), god) || god == dialogue.God || !unique.Add(god))
                    throw new ArgumentException("Acquisition prerequisites must be distinct other gods.", nameof(requiresHeldGods));
            RequiresHeldGods = new ReadOnlyCollection<BlessingGod>(held);
            var variants = new[] { dialogue, repeat ?? dialogue, fatherDeath ?? dialogue, sealedWindow ?? dialogue };
            foreach (var variant in variants)
            {
                if (variant.God != dialogue.God || variant.Ambient || variant.StoryStage.HasValue || variant.RequiresArchives.Count > 0 ||
                    variant.RequiresKnownGods.Count > 0 || variant.RequiresBossDefeated)
                    throw new ArgumentException("Invalid acquisition variant: " + variant.Id);
                foreach (var line in variant.Lines)
                    if (line.RevealsName) throw new ArgumentException("Acquisition variants cannot reveal names.");
            }
            Variants = Array.AsReadOnly(variants);
        }

        public bool Matches(BlessingAcquisitionContext context)
        {
            if (context == null || context.God != Dialogue.God || context.PreviouslyHeldGods.Count != RequiresHeldGods.Count) return false;
            foreach (var required in RequiresHeldGods)
            {
                var found = false;
                foreach (var held in context.PreviouslyHeldGods) found |= held == required;
                if (!found) return false;
            }
            return true;
        }

        internal bool HasSameContext(BlessingAcquisitionConversation other)
        {
            if (other.Dialogue.God != Dialogue.God || other.RequiresHeldGods.Count != RequiresHeldGods.Count) return false;
            foreach (var required in RequiresHeldGods)
            {
                var found = false;
                foreach (var held in other.RequiresHeldGods) found |= held == required;
                if (!found) return false;
            }
            return true;
        }
    }

    public sealed partial class NarrativeCatalog
    {
        public IReadOnlyList<BlessingAcquisitionConversation> BlessingAcquisitionConversations { get; }

        public BlessingAcquisitionConversation FindBlessingAcquisitionConversation(BlessingAcquisitionContext context)
        {
            foreach (var conversation in BlessingAcquisitionConversations)
                if (conversation.Matches(context)) return conversation;
            return null;
        }

        private static List<BlessingAcquisitionConversation> AcquisitionDefinitions(Conversation[] entries)
        {
            var result = new List<BlessingAcquisitionConversation>();
            if (entries == null) return result;
            foreach (var entry in entries)
            {
                var dialogue = ConversationDefinitions(new[] { entry })[0];
                var held = new List<BlessingGod>();
                if (entry.requiresHeldGods != null)
                    foreach (var godName in entry.requiresHeldGods)
                    {
                        if (!Enum.TryParse(godName, out BlessingGod god) || !Enum.IsDefined(typeof(BlessingGod), god))
                            throw new ArgumentException("Unknown held god in acquisition exchange: " + godName);
                        held.Add(god);
                    }
                GodConversation Variant(string suffix, DialogueLine[] lines)
                {
                    if (lines == null || lines.Length == 0) return null;
                    var values = new List<GodDialogueLine>();
                    foreach (var line in lines) values.Add(new GodDialogueLine(line.text, line.speaker, line.revealsName, line.voiceResource));
                    return new GodConversation(dialogue.Id + suffix, dialogue.God, values);
                }
                result.Add(new BlessingAcquisitionConversation(dialogue, held, Variant("_repeat", entry.repeatLines),
                    Variant("_father_death", entry.fatherDeathLines), Variant("_sealed", entry.sealedLines)));
            }
            return result;
        }

        private void ValidateAcquisitionConversations(HashSet<string> ids)
        {
            for (var i = 0; i < BlessingAcquisitionConversations.Count; i++)
            {
                var conversation = BlessingAcquisitionConversations[i];
                var variantIds = new HashSet<string>();
                foreach (var variant in conversation.Variants)
                    if (variantIds.Add(variant.Id) && !ids.Add(variant.Id))
                        throw new ArgumentException("Duplicate acquisition conversation ID: " + variant.Id);
                for (var j = 0; j < i; j++)
                    if (conversation.HasSameContext(BlessingAcquisitionConversations[j]))
                        throw new ArgumentException("Duplicate acquisition conversation context: " + conversation.Dialogue.Id);
            }
        }
    }
}
