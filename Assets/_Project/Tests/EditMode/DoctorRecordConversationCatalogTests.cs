using System;
using System.Linq;
using NUnit.Framework;
using Whisper.Narrative;

namespace Whisper.Tests
{
    public sealed class DoctorRecordConversationCatalogTests
    {
        private sealed class MemoryStore : INarrativeProgressStore
        {
            private NarrativeProgress _progress = new();
            public NarrativeProgress Load() => _progress;
            public bool TrySave(NarrativeProgress progress, out string error) { _progress = progress; error = ""; return true; }
        }

        [Test] public void MedicalImpressionsAreNotDiscussedUntilTheirOwnPhysicalRecordIsCollected()
        {
            var catalog = DoctorRecordConversationCatalog.LoadDefault();
            var progress = new NarrativeProgressService(new MemoryStore());
            Assert.That(catalog.AvailableLines(progress.State), Is.Empty);
            progress.CollectArchive(NarrativeCatalog.MedicalNotes);
            var first = catalog.AvailableLines(progress.State);
            Assert.That(first.Count, Is.EqualTo(8));
            Assert.That(first.Any(l => l.text.Contains("港外") || l.text.Contains("闻钟时")), Is.False);
            var snapshot = progress.State;
            catalog.AvailableLines(snapshot);
            Assert.That(progress.State, Is.SameAs(snapshot), "Reviewing medical observations cannot grant story facts.");
            progress.CollectArchive("evidence_bell_case_sheet");
            var all = catalog.AvailableLines(progress.State);
            Assert.That(all.Count, Is.EqualTo(14));
            Assert.That(all.Count(l => l.speaker == "骸"), Is.EqualTo(7));
            Assert.That(all.Count(l => l.speaker == "奈特·沃德"), Is.EqualTo(7));
            Assert.That(all.Any(l => l.text.Contains("港外")), Is.True);
            Assert.That(progress.HasArchive(InvestigationCatalog.FatherDeathRecord), Is.False);
        }

        [Test] public void ConversationRejectsUnknownEvidenceAndUnsupportedSpeakers()
        {
            var narrative = NarrativeCatalog.LoadDefault();
            Assert.Throws<ArgumentException>(() => DoctorRecordConversationCatalog.Parse(
                "{\"conversations\":[{\"id\":\"bad\",\"requiresArchives\":[\"missing\"],\"lines\":[{\"speaker\":\"骸\",\"text\":\"原话。\"}]}]}", narrative));
            Assert.Throws<ArgumentException>(() => DoctorRecordConversationCatalog.Parse(
                "{\"conversations\":[{\"id\":\"bad\",\"requiresArchives\":[\"evidence_medical_notes\"],\"lines\":[{\"speaker\":\"神\",\"text\":\"原话。\"}]}]}", narrative));
        }
    }
}
