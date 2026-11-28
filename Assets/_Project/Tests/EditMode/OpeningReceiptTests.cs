using System;
using System.IO;
using NUnit.Framework;
using Whisper.Narrative;

namespace Whisper.Tests.EditMode
{
    public sealed class OpeningReceiptTests
    {
        private string _root;
        [SetUp] public void Setup() => _root = Path.Combine(Path.GetTempPath(), "WhisperOpeningReceipts", Guid.NewGuid().ToString("N"));
        [TearDown] public void Cleanup() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

        [Test]
        public void ViewingReceiptPersistsForOneSaveWithoutMarkingAnotherNewSlot()
        {
            var slots = new SaveSlotStore(_root);
            Assert.That(slots.TryCreate("First investigation", out var first, out var error), Is.True, error);
            Assert.That(slots.TryCreate("Second investigation", out var second, out error), Is.True, error);
            var progress = new NarrativeProgressService(new NarrativeProgressStore(first.FilePath));
            Assert.That(progress.State.OpeningFilmSeen, Is.False);
            Assert.That(progress.MarkOpeningFilmSeen(), Is.True);
            var reloaded = new NarrativeProgressStore(first.FilePath).Load();
            Assert.That(reloaded.OpeningFilmSeen, Is.True);
            Assert.That(reloaded.OpeningObjectiveSeen, Is.False, "Exiting at the menu must retain the post-Start objective for later.");
            Assert.That(progress.MarkOpeningObjectiveSeen(), Is.True);
            Assert.That(new NarrativeProgressStore(first.FilePath).Load().OpeningObjectiveSeen, Is.True);
            Assert.That(new NarrativeProgressStore(second.FilePath).Load().OpeningFilmSeen, Is.False);
            Assert.That(progress.State.ActiveRunId, Is.Empty);
            Assert.That(progress.State.Archives, Is.Empty);
            Assert.That(progress.State.OraclePages, Is.Zero);
        }

        [Test]
        public void OlderSaveSkipsNewOpeningAndKeepsExistingResources()
        {
            Directory.CreateDirectory(_root);
            var path = Path.Combine(_root, "older-save.json");
            File.WriteAllText(path, "{\"format\":\"Whisper.NarrativeProgress\",\"schemaVersion\":4,\"data\":{\"archives\":[\"old_evidence\"],\"deathCount\":3,\"oraclePages\":2}}");
            var original = File.ReadAllText(path);
            var progress = new NarrativeProgressStore(path).Load();
            Assert.That(progress.OpeningFilmSeen, Is.True);
            Assert.That(progress.OpeningObjectiveSeen, Is.True);
            Assert.That(progress.DeathCount, Is.EqualTo(3));
            Assert.That(progress.OraclePages, Is.EqualTo(2));
            Assert.That(progress.Archives, Does.Contain("old_evidence"));
            Assert.That(File.ReadAllText(path), Is.EqualTo(original), "Loading an old save must not silently rewrite it.");
        }

        private sealed class FailingStore : INarrativeProgressStore
        {
            public NarrativeProgress Load() => new NarrativeProgress();
            public bool TrySave(NarrativeProgress progress, out string error) { error = "Write failed"; return false; }
        }

        [Test]
        public void FailedReceiptWriteDoesNotPublishAFalseSeenFlag()
        {
            var progress = new NarrativeProgressService(new FailingStore());
            Assert.That(progress.MarkOpeningFilmSeen(), Is.False);
            Assert.That(progress.State.OpeningFilmSeen, Is.False);
            Assert.That(progress.MarkOpeningObjectiveSeen(), Is.False);
            Assert.That(progress.State.OpeningObjectiveSeen, Is.False);
        }
    }
}
