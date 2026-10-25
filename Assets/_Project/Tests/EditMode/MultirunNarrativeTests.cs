using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Whisper.Blessings;
using Whisper.Narrative;

namespace Whisper.Tests.EditMode
{
    public sealed class MultirunNarrativeTests
    {
        private sealed class MemoryStore : INarrativeProgressStore
        {
            public NarrativeProgress Saved = new();
            public bool Fail;
            public NarrativeProgress Load() => Saved;
            public bool TrySave(NarrativeProgress progress, out string error)
            { error = Fail ? "locked" : ""; if (Fail) return false; Saved = progress; return true; }
        }

        [Test]
        public void DeathAndUnfinishedVictoryCannotSubstituteForHomeReviewOrNextDeparture()
        {
            var store = new MemoryStore();
            var service = new NarrativeProgressService(store);
            service.BeginRun("death"); service.EndRun(NarrativeRunEndReason.Death);
            Assert.That(service.TryReviewInvestigation(), Is.False);
            service.BeginRun("first-win"); service.RecordBossDefeated();
            service.CollectArchive(NarrativeCatalog.ChapelMargin);
            Assert.That(service.TryReviewInvestigation(), Is.False, "Cannot study while an active run remains.");
            service.EndRun(NarrativeRunEndReason.Victory);
            var before = service.State;
            store.Fail = true;
            Assert.That(service.TryReviewInvestigation(), Is.False);
            Assert.That(service.State, Is.SameAs(before));
            store.Fail = false;
            Assert.That(service.TryReviewInvestigation(), Is.True);
            Assert.That(service.TryReviewInvestigation(), Is.False);
            service = new NarrativeProgressService(store);
            Assert.That(service.State.InvestigationReviewed, Is.True);
            Assert.That(service.State.CanInvestigateLateEvidence, Is.False);
            service.BeginRun("prepared");
            Assert.That(service.State.CanInvestigateLateEvidence, Is.True);
            service.EndRun(NarrativeRunEndReason.Victory);
            Assert.That(service.State.CanInvestigateLateEvidence, Is.True, "Settlement precedes walking investigation.");
        }

        [Test]
        public void AllNineAcquisitionContextsRememberCompletionAndPrioritizeKnownFactsWithoutNamingGods()
        {
            var catalog = NarrativeCatalog.LoadDefault();
            foreach (var exchange in catalog.BlessingAcquisitionConversations)
            {
                var store = new MemoryStore();
                var service = new NarrativeProgressService(store);
                Assert.That(exchange.SelectDialogue(service.State), Is.SameAs(exchange.Dialogue));
                var before = service.State;
                store.Fail = true;
                Assert.That(service.RecordAcquisitionExchange(exchange.Dialogue.Id), Is.False);
                Assert.That(service.State, Is.SameAs(before));
                store.Fail = false;
                Assert.That(service.RecordAcquisitionExchange(exchange.Dialogue.Id), Is.True);
                service = new NarrativeProgressService(store);
                Assert.That(exchange.SelectDialogue(service.State).Id, Does.EndWith("_repeat"));
                service.CollectArchive(InvestigationCatalog.FatherDeathRecord);
                Assert.That(exchange.SelectDialogue(service.State).Id, Does.EndWith("_father_death"));
                service.CollectArchive(InvestigationCatalog.FinalSeal);
                Assert.That(exchange.SelectDialogue(service.State).Id, Does.EndWith("_sealed"));
                Assert.That(service.State.KnownGodNames, Is.Empty);
                Assert.That(service.State.CompletedGodConversations, Is.Empty);
                Assert.That(exchange.Variants.Distinct().Count(), Is.EqualTo(4));
            }
        }

        [TestCase(NarrativeStoryStage.FatherDeath)]
        [TestCase(NarrativeStoryStage.Sealed)]
        public void LaterGodMeetingsRetainTwoOpeningsThenRotateOnlyCurrentFacts(NarrativeStoryStage stage)
        {
            var catalog = NarrativeCatalog.LoadDefault();
            var service = new NarrativeProgressService(new MemoryStore());
            service.CollectArchive(stage == NarrativeStoryStage.Sealed ? InvestigationCatalog.FinalSeal : InvestigationCatalog.FatherDeathRecord);
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                for (var i = 0; i < 2; i++)
                {
                    var opening = catalog.NextGodConversation(god, service.State);
                    Assert.That(opening.StoryStage, Is.Null);
                    Assert.That(service.CompleteGodConversation(opening), Is.True);
                }
                string last = null;
                for (var i = 0; i < 8; i++)
                {
                    var meeting = catalog.NextGodConversation(god, service.State);
                    Assert.That(meeting, Is.Not.Null);
                    Assert.That(meeting.StoryStage, Is.EqualTo(stage));
                    Assert.That(meeting.Id, Is.Not.EqualTo(last));
                    Assert.That(service.CompleteGodConversation(meeting), Is.True);
                    last = meeting.Id;
                }
            }
        }

        [TestCase("evidence_listening_death_register", NarrativeStoryStage.FatherDeath)]
        [TestCase("evidence_listening_seal", NarrativeStoryStage.Sealed)]
        public void SchemaThreeKnownFactsSurviveMigrationWithoutReopeningTheMystery(string archive, NarrativeStoryStage stage)
        {
            var directory = Path.Combine(Path.GetTempPath(), "WhisperMultirun", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var path = Path.Combine(directory, "profile.json");
                File.WriteAllText(path, "{\"format\":\"Whisper.NarrativeProgress\",\"schemaVersion\":3,\"data\":{\"bossDefeated\":true,\"archives\":[\"" + archive + "\"]}}");
                var service = new NarrativeProgressService(new NarrativeProgressStore(path));
                Assert.That(service.State.StoryStage, Is.EqualTo(stage));
                Assert.That(service.State.CanInvestigateLateEvidence, Is.True);
                service.BeginRun(); service.EndRun(NarrativeRunEndReason.Interrupted);
                var reloaded = new NarrativeProgressService(new NarrativeProgressStore(path));
                Assert.That(reloaded.State.StoryStage, Is.EqualTo(stage));
                Assert.That(reloaded.State.CanInvestigateLateEvidence, Is.True);
                Assert.That(reloaded.HasArchive(archive), Is.True);
                Assert.That(File.ReadAllText(path), Does.Contain("\"schemaVersion\": 4"));
            }
            finally { Directory.Delete(directory, true); }
        }
    }
}
