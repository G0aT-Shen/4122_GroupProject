using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Narrative;

namespace Whisper.Tests.EditMode
{
    public sealed class NarrativeProgressTests
    {
        private string _directory;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "WhisperNarrativeTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _path = Path.Combine(_directory, "progress.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }

        [Test]
        public void NewProfileHasNoGiftCurrencyAndDoesNotFabricateACompletedRun()
        {
            var service = Service();
            Assert.That(service.State.OraclePages, Is.Zero);
            Assert.That(service.State.DeathCount, Is.Zero);
            Assert.That(service.State.Archives, Is.Empty);
            Assert.That(service.State.KnownGodNames, Is.Empty);
            Assert.That(service.NextRunSanMaximum, Is.EqualTo(100));
            Assert.That(service.TryPurchaseSanUpgrade(), Is.False);
            Assert.That(service.RecordFirstCombatClear(), Is.False);
            Assert.That(service.RecordBossDefeated(), Is.False);
            Assert.That(service.EndRun(NarrativeRunEndReason.Death), Is.False);
            Assert.That(File.Exists(_path), Is.False, "Reading a fresh profile must not create a completion or a save.");
        }

        [Test]
        public void RealFirstCombatPaysOnceAtSettlementAndOneTierAffectsNextRun()
        {
            var service = Service();
            Assert.That(service.BeginRun("first"), Is.True);
            Assert.That(service.BeginRun("second"), Is.False, "An outstanding run must be settled first.");
            Assert.That(service.RecordFirstCombatClear("stale"), Is.False);
            Assert.That(service.RecordFirstCombatClear("first"), Is.True);
            Assert.That(service.RecordFirstCombatClear("first"), Is.False);
            Assert.That(service.State.OraclePages, Is.Zero);
            Assert.That(service.State.ActiveRunEarnedPages, Is.EqualTo(1));
            Assert.That(service.TryPurchaseSanUpgrade(), Is.False);
            Assert.That(service.EndRun(NarrativeRunEndReason.Death, "first"), Is.True);
            Assert.That(service.EndRun(NarrativeRunEndReason.Death, "first"), Is.False);
            Assert.That(service.State.OraclePages, Is.EqualTo(1));
            Assert.That(service.State.DeathCount, Is.EqualTo(1));
            Assert.That(service.State.LastRunSettledPages, Is.EqualTo(1));
            Assert.That(service.TryPurchaseSanUpgrade(), Is.True);
            Assert.That(service.TryPurchaseSanUpgrade(), Is.False);
            Assert.That(service.NextRunSanMaximum, Is.EqualTo(105));
            Assert.That(service.State.OraclePages, Is.Zero);
            var restarted = Service();
            Assert.That(restarted.NextRunSanMaximum, Is.EqualTo(105));
            Assert.That(restarted.BeginRun("first"), Is.False, "A settled run identifier cannot be reused.");
        }

        [Test]
        public void DeathFragmentsUseRealDeathsWhileBossFragmentPersistsBeforeRewardSettlement()
        {
            var service = Service();
            service.BeginRun("death-1");
            service.EndRun(NarrativeRunEndReason.Death);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment01), Is.True);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment02), Is.False);
            service.BeginRun("interrupted");
            service.EndRun(NarrativeRunEndReason.Interrupted);
            Assert.That(service.State.DeathCount, Is.EqualTo(1));
            service.BeginRun("death-2");
            service.EndRun(NarrativeRunEndReason.Death);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment02), Is.True);
            service.BeginRun("boss");
            Assert.That(service.RecordBossDefeated("boss"), Is.True);
            Assert.That(service.RecordBossDefeated("boss"), Is.False);
            var afterQuitBeforeReward = Service();
            Assert.That(afterQuitBeforeReward.State.BossDefeated, Is.True);
            Assert.That(afterQuitBeforeReward.HasArchive(NarrativeCatalog.Fragment03), Is.True);
            Assert.That(afterQuitBeforeReward.State.DeathCount, Is.EqualTo(2));
            Assert.That(afterQuitBeforeReward.State.ActiveRunId, Is.EqualTo("boss"));
            afterQuitBeforeReward.EndRun(NarrativeRunEndReason.Interrupted);
            Assert.That(afterQuitBeforeReward.State.DeathCount, Is.EqualTo(2));
        }

        [Test]
        public void ZeroDeathVictoryKeepsClosureAndDoesNotUnlockDeathFragments()
        {
            var service = Service();
            service.BeginRun("victory");
            service.RecordFirstCombatClear();
            service.RecordBossDefeated();
            Assert.That(service.EndRun(NarrativeRunEndReason.Victory), Is.True);
            Assert.That(service.State.DeathCount, Is.Zero);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment03), Is.True);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment01), Is.False);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment02), Is.False);
            Assert.That(service.State.OraclePages, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void InterruptedRunOnlyRecoversPersistedEarningsAndNeverCreatesADeath(bool earned)
        {
            var service = Service();
            service.BeginRun("interrupted");
            if (earned) service.RecordFirstCombatClear();
            var restarted = Service();
            Assert.That(restarted.State.OraclePages, Is.Zero, "Load itself must not invent a settlement.");
            Assert.That(restarted.EndRun(NarrativeRunEndReason.Interrupted), Is.True);
            for (var i = 0; i < 3; i++)
            {
                restarted = Service();
                Assert.That(restarted.EndRun(NarrativeRunEndReason.Interrupted, "interrupted"), Is.False);
                Assert.That(restarted.State.OraclePages, Is.EqualTo(earned ? 1 : 0));
                Assert.That(restarted.State.DeathCount, Is.Zero);
                Assert.That(restarted.State.SettledRunIds.Count, Is.EqualTo(1));
            }
        }

        [Test]
        public void UnreadArchivesAndGodNamesSurviveCancellationAndRestart()
        {
            var service = Service();
            Assert.That(service.MarkRead(NarrativeCatalog.CatchLedger), Is.False);
            Assert.That(service.CollectArchive(NarrativeCatalog.CatchLedger), Is.True);
            Assert.That(service.CollectArchive(NarrativeCatalog.CatchLedger), Is.False);
            Assert.That(service.RevealGod(BlessingGod.MutedNight), Is.True);
            Assert.That(service.RevealGod(BlessingGod.MutedNight), Is.False);
            var restarted = Service();
            Assert.That(restarted.IsGodKnown(BlessingGod.MutedNight), Is.True);
            Assert.That(restarted.IsGodKnown(BlessingGod.KindledSun), Is.False);
            Assert.That(restarted.HasArchive(NarrativeCatalog.CatchLedger), Is.True);
            Assert.That(restarted.IsRead(NarrativeCatalog.CatchLedger), Is.False);
            Assert.That(restarted.MarkRead(NarrativeCatalog.CatchLedger), Is.True);
            Assert.That(restarted.MarkRead(NarrativeCatalog.CatchLedger), Is.False);
            Assert.That(Service().IsRead(NarrativeCatalog.CatchLedger), Is.True);
        }

        [Test]
        public void FailedPurchasePublishesNothingAndRetainsThePreviousSnapshotAndDisk()
        {
            var disk = new NarrativeProgressStore(_path);
            var failing = new FailableStore(disk);
            var service = new NarrativeProgressService(failing);
            service.BeginRun("income");
            service.RecordFirstCombatClear();
            service.EndRun(NarrativeRunEndReason.Interrupted);
            var before = service.State;
            var previousBytes = File.ReadAllBytes(_path);
            var notifications = 0;
            service.Changed += () => notifications++;
            failing.FailNext = true;
            Assert.That(service.TryPurchaseSanUpgrade(), Is.False);
            Assert.That(service.LastError, Is.Not.Empty);
            Assert.That(service.State, Is.SameAs(before));
            Assert.That(service.State.OraclePages, Is.EqualTo(1));
            Assert.That(service.NextRunSanMaximum, Is.EqualTo(100));
            Assert.That(notifications, Is.Zero);
            CollectionAssert.AreEqual(previousBytes, File.ReadAllBytes(_path));
            Assert.That(service.TryPurchaseSanUpgrade(), Is.True);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(Service().NextRunSanMaximum, Is.EqualTo(105));
        }

        [Test]
        public void FailedSettlementRetainsEarnedReceiptAndCanRetryExactlyOnce()
        {
            var failing = new FailableStore(new NarrativeProgressStore(_path));
            var service = new NarrativeProgressService(failing);
            service.BeginRun("retry");
            service.RecordFirstCombatClear();
            failing.FailNext = true;
            Assert.That(service.EndRun(NarrativeRunEndReason.Death), Is.False);
            Assert.That(service.State.ActiveRunId, Is.EqualTo("retry"));
            Assert.That(service.State.ActiveRunEarnedPages, Is.EqualTo(1));
            Assert.That(service.State.DeathCount, Is.Zero);
            Assert.That(service.EndRun(NarrativeRunEndReason.Death), Is.True);
            Assert.That(service.EndRun(NarrativeRunEndReason.Death), Is.False);
            Assert.That(service.State.OraclePages, Is.EqualTo(1));
            Assert.That(service.State.DeathCount, Is.EqualTo(1));
        }

        [Test]
        public void RealDiskWriteFailurePreservesTheOldSaveAndDoesNotSpendCurrency()
        {
            var service = Service();
            service.BeginRun("disk-failure");
            service.RecordFirstCombatClear();
            service.EndRun(NarrativeRunEndReason.Interrupted);
            var bytes = File.ReadAllBytes(_path);
            Directory.CreateDirectory(_path + ".tmp");
            Assert.That(service.TryPurchaseSanUpgrade(), Is.False);
            Assert.That(service.State.OraclePages, Is.EqualTo(1));
            Assert.That(service.State.SanUpgrade, Is.Zero);
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(_path));
        }

        [Test]
        public void CorruptMainFallsBackToBackupAndRecoverySaveKeepsThatValidBackup()
        {
            var service = Service();
            service.CollectArchive("previous");
            service.CollectArchive("latest");
            var backupBytes = File.ReadAllBytes(_path + ".bak");
            File.WriteAllText(_path, "{truncated");
            var store = new NarrativeProgressStore(_path);
            var recovered = new NarrativeProgressService(store);
            Assert.That(store.LoadedFromPath, Is.EqualTo(_path + ".bak"));
            Assert.That(recovered.HasArchive("previous"), Is.True);
            Assert.That(recovered.HasArchive("latest"), Is.False);
            Assert.That(recovered.CollectArchive("after-recovery"), Is.True);
            CollectionAssert.AreEqual(backupBytes, File.ReadAllBytes(_path + ".bak"));
            Assert.That(Service().HasArchive("after-recovery"), Is.True);
        }

        [Test]
        public void MissingMainCanRecoverACompleteTemporarySnapshot()
        {
            var service = Service();
            service.CollectArchive("durable");
            File.Move(_path, _path + ".tmp");
            var store = new NarrativeProgressStore(_path);
            var recovered = new NarrativeProgressService(store);
            Assert.That(store.LoadedFromPath, Is.EqualTo(_path + ".tmp"));
            Assert.That(recovered.HasArchive("durable"), Is.True);
            Assert.That(recovered.CollectArchive("another"), Is.True);
            Assert.That(Service().HasArchive("durable"), Is.True);
        }

        [Test]
        public void FutureSchemaNeverGetsOverwrittenEvenWithAnOlderUsableBackup()
        {
            var service = Service();
            service.CollectArchive("previous");
            service.CollectArchive("latest");
            var newer = "{\"format\":\"Whisper.NarrativeProgress\",\"schemaVersion\":999,\"data\":{\"archives\":{\"future\":true}}}";
            File.WriteAllText(_path, newer);
            var store = new NarrativeProgressStore(_path);
            var oldBuild = new NarrativeProgressService(store);
            Assert.That(store.WritesBlocked, Is.True);
            Assert.That(oldBuild.HasArchive("previous"), Is.True);
            Assert.That(oldBuild.CollectArchive("must-not-overwrite"), Is.False);
            Assert.That(File.ReadAllText(_path), Is.EqualTo(newer));
            Assert.That(oldBuild.LastError, Is.Not.Empty);
        }

        [Test]
        public void AdditiveDefaultsAndUnknownContentIdsRoundTripWithoutLoss()
        {
            File.WriteAllText(_path, "{\"format\":\"Whisper.NarrativeProgress\",\"schemaVersion\":1,\"data\":{\"knownGodNames\":[\"FutureGod\"],\"archives\":[\"future_archive\"]}}");
            var service = Service();
            Assert.That(service.HasArchive("future_archive"), Is.True);
            Assert.That(service.State.DeathCount, Is.Zero);
            Assert.That(service.State.OraclePages, Is.Zero);
            Assert.That(service.CollectArchive(NarrativeCatalog.ClocktowerSketch), Is.True);
            Assert.That(Service().HasArchive("future_archive"), Is.True);
            Assert.That(File.ReadAllText(_path), Does.Contain("FutureGod"));
        }

        [Test]
        public void FrozenFragmentsAndIntroductionsUseExactGddTextAndHaveNoMismatchedAudio()
        {
            var catalog = NarrativeCatalog.LoadDefault();
            Assert.That(catalog.GetArchive(NarrativeCatalog.Fragment01).Text,
                Is.EqualTo("雾从港外来。先遮住灯，再遮住路。若你看见第二盏灯，不要靠近——我已经试过。"));
            Assert.That(catalog.GetArchive(NarrativeCatalog.Fragment02).Text,
                Is.EqualTo("义肢接上以后，手指还会在夜里敲桌。不是我在敲。……不是。"));
            Assert.That(catalog.GetArchive(NarrativeCatalog.Fragment03).Text,
                Is.EqualTo("我在门里。你在门外。你在门里。——把这句划掉。把我划掉。"));
            Assert.That(catalog.GodIntroduction(BlessingGod.KindledSun).Text, Is.EqualTo("名字给你。用它叫我，我会听见。"));
            Assert.That(catalog.GodIntroduction(BlessingGod.MutedNight).Text, Is.EqualTo("把黑暗叫作缄夜。别把它叫作夜。"));
            Assert.That(catalog.GodIntroduction(BlessingGod.DevouringMaw).Text, Is.EqualTo("叫得出我的名字，你就已经欠了我。"));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                Assert.That(catalog.GodIntroduction(god).VoiceResource, Is.Empty,
                    "Existing random whisper recordings are not the frozen name-delivery lines.");
            Assert.That(catalog.Archives.Count(entry => entry.Id.StartsWith("evidence_", StringComparison.Ordinal)), Is.EqualTo(4));
            Assert.That(catalog.GetArchive(NarrativeCatalog.NateProfile).Title, Is.EqualTo("纳撒尼尔·埃利亚斯·沃德"));
            Assert.That(catalog.GetArchive(NarrativeCatalog.NateProfile).Text, Does.Contain("Nathaniel Elias Ward"));
            Assert.That(catalog.GetArchive("unknown"), Is.Null);
            var asset = Resources.Load<TextAsset>(NarrativeCatalog.ResourceName);
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(asset.text.Replace("\"id\": \"fragment_02\"", "\"id\": \"fragment_01\"")));
        }

        [Test]
        public void AssemblySeenIsDurableAcrossReloadAndIdempotent()
        {
            var service = Service();
            Assert.That(service.State.AssemblySeen, Is.False);
            Assert.That(service.MarkAssemblySeen(), Is.True);
            Assert.That(service.MarkAssemblySeen(), Is.False, "Marking twice must not create a second save transaction.");
            var reloaded = Service();
            Assert.That(reloaded.State.AssemblySeen, Is.True, "The first-play flag must survive a reload so repeats use the short staging.");
        }

        private NarrativeProgressService Service() => new NarrativeProgressService(new NarrativeProgressStore(_path));

        private sealed class FailableStore : INarrativeProgressStore
        {
            private readonly INarrativeProgressStore _inner;
            public bool FailNext;
            public FailableStore(INarrativeProgressStore inner) { _inner = inner; }
            public NarrativeProgress Load() => _inner.Load();
            public bool TrySave(NarrativeProgress progress, out string error)
            {
                if (!FailNext) return _inner.TrySave(progress, out error);
                FailNext = false;
                error = "Simulated disk failure.";
                return false;
            }
        }
    }
}
