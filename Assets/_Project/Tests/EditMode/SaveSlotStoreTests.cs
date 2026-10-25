using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Whisper.Narrative;

namespace Whisper.Tests.EditMode
{
    public sealed class SaveSlotStoreTests
    {
        private string _root;
        private SaveSlotStore _slots;
        [SetUp] public void Setup()
        {
            _root = Path.Combine(Path.GetTempPath(), "WhisperSaveSlots", Guid.NewGuid().ToString("N"));
            _slots = new SaveSlotStore(_root);
            var service = new NarrativeProgressService(new NarrativeProgressStore(_slots.ProgressPath(SaveSlotStore.OriginalId)));
            Assert.That(service.CollectArchive(NarrativeCatalog.ClocktowerSketch), Is.True);
        }
        [TearDown] public void Cleanup() { if (Directory.Exists(_root)) Directory.Delete(_root, true); }

        [Test] public void NewSlotStartsCleanWithoutChangingOriginalBytesAndSelectionSurvivesReconstruction()
        {
            var original = File.ReadAllBytes(_slots.ActiveProgressPath);
            Assert.That(_slots.TryCreate("从头测试", out var slot, out var error), Is.True, error);
            Assert.That(_slots.ActiveId, Is.EqualTo(SaveSlotStore.OriginalId), "Creation alone must not switch profiles.");
            Assert.That(slot.Progress.Archives, Is.Empty);
            Assert.That(slot.Progress.OraclePages, Is.Zero);
            Assert.That(_slots.TryActivate(slot.Id, out error), Is.True, error);
            Assert.That(new SaveSlotStore(_root).ActiveProgressPath, Is.EqualTo(slot.FilePath));
            Assert.That(File.ReadAllBytes(_slots.ProgressPath(SaveSlotStore.OriginalId)), Is.EqualTo(original));
        }

        [Test] public void ActiveSlotAndPathTraversalAreRejectedWithoutTouchingAnySave()
        {
            var bytes = File.ReadAllBytes(_slots.ActiveProgressPath);
            Assert.That(_slots.TryDelete(SaveSlotStore.OriginalId, out _), Is.False);
            Assert.That(_slots.TryActivate("../home-progress", out _), Is.False);
            Assert.That(_slots.TryDelete("../home-progress", out _), Is.False);
            Assert.Throws<ArgumentException>(() => _slots.ProgressPath("../home-progress"));
            Assert.That(File.ReadAllBytes(_slots.ActiveProgressPath), Is.EqualTo(bytes));
        }

        [Test] public void DeletingAnInactiveSlotPreservesARecoverableCopyAndTheCurrentSlot()
        {
            Assert.That(_slots.TryCreate("可移除", out var slot, out _), Is.True);
            var bytes = File.ReadAllBytes(slot.FilePath);
            Assert.That(_slots.TryDelete(slot.Id, out var error), Is.True, error);
            Assert.That(_slots.List().Any(s => s.Id == slot.Id), Is.False);
            Assert.That(_slots.ActiveId, Is.EqualTo(SaveSlotStore.OriginalId));
            Assert.That(Directory.GetFiles(Path.Combine(_root, "deleted-saves"), "progress.json", SearchOption.AllDirectories)
                .Any(path => File.ReadAllBytes(path).SequenceEqual(bytes)), Is.True);
        }

        [Test] public void FailedSelectionWriteKeepsThePreviousActiveSlot()
        {
            Assert.That(_slots.TryCreate("新档", out var slot, out _), Is.True);
            Directory.CreateDirectory(Path.Combine(_root, "active-save.json.tmp"));
            Assert.That(_slots.TryActivate(slot.Id, out _), Is.False);
            Assert.That(new SaveSlotStore(_root).ActiveId, Is.EqualTo(SaveSlotStore.OriginalId));
            Assert.That(File.Exists(slot.FilePath), Is.True);
        }

        [Test] public void CorruptAndFutureSlotsCannotBeActivatedOrOverwritten()
        {
            Assert.That(_slots.TryCreate("损坏档案", out var slot, out _), Is.True);
            File.WriteAllText(slot.FilePath, "broken json");
            Assert.That(_slots.TryActivate(slot.Id, out _), Is.False);
            var future = "{\"format\":\"Whisper.NarrativeProgress\",\"schemaVersion\":999,\"data\":{}}";
            File.WriteAllText(slot.FilePath, future);
            Assert.That(_slots.TryActivate(slot.Id, out _), Is.False);
            Assert.That(File.ReadAllText(slot.FilePath), Is.EqualTo(future));
            Assert.That(_slots.ActiveId, Is.EqualTo(SaveSlotStore.OriginalId));
        }

        [Test] public void ValidBackupCanBeLoadedWithoutLosingTheRecordedProgress()
        {
            Assert.That(_slots.TryCreate("备份", out var slot, out _), Is.True);
            var service = new NarrativeProgressService(new NarrativeProgressStore(slot.FilePath));
            Assert.That(service.CollectArchive(NarrativeCatalog.MissingRegister), Is.True);
            Assert.That(service.MarkRead(NarrativeCatalog.MissingRegister), Is.True);
            File.WriteAllText(slot.FilePath, "broken json");
            Assert.That(_slots.TryActivate(slot.Id, out var error), Is.True, error);
            Assert.That(_slots.Describe(slot.Id).Progress.Archives, Does.Contain(NarrativeCatalog.MissingRegister));
        }

        [Test] public void DefaultStoreUsesTheSelectedSlotWhileAnExplicitProfileAlwaysWins()
        {
            var previous = NarrativeRuntimeOptions.SaveRootOverride;
            try
            {
                NarrativeRuntimeOptions.SaveRootOverride = _root;
                Assert.That(_slots.TryCreate("新档", out var slot, out _), Is.True);
                Assert.That(_slots.TryActivate(slot.Id, out _), Is.True);
                Assert.That(new NarrativeProgressStore().FilePath, Is.EqualTo(slot.FilePath));
                var explicitPath = Path.Combine(_root, "isolated.json");
                Assert.That(new NarrativeProgressStore(explicitPath).FilePath, Is.EqualTo(explicitPath));
            }
            finally { NarrativeRuntimeOptions.SaveRootOverride = previous; }
        }
    }
}
