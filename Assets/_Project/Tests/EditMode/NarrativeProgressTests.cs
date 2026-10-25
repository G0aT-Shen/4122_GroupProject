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
        public void EachGodStartsWithTwoOrderedEncountersEvenWhenEvidenceAndLegacyNamesExist()
        {
            var catalog = ConversationCatalog();
            var service = Service();
            service.CollectArchive("clue");
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                service.RevealGod(god);
                var first = catalog.NextGodConversation(god, service.State);
                Assert.That(first.Id, Is.EqualTo(god + "_first"));
                Assert.That(first.Lines.Any(line => line.RevealsName), Is.False);
                Assert.That(service.CompleteGodConversation(first), Is.True);
                var second = catalog.NextGodConversation(god, service.State);
                Assert.That(second.Id, Is.EqualTo(god + "_second"));
                Assert.That(service.CompleteGodConversation(second), Is.True);
                Assert.That(catalog.NextGodConversation(god, service.State).Id, Is.EqualTo(god + "_clue"));
            }
        }

        [Test]
        public void NameAndCompletionPersistTogetherAfterSecondEncounterAndOnlyOnce()
        {
            var catalog = ConversationCatalog();
            var service = Service();
            var first = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            Assert.That(service.IsGodKnown(BlessingGod.MutedNight), Is.False);
            Assert.That(service.CompleteGodConversation(first), Is.True);
            Assert.That(Service().IsGodKnown(BlessingGod.MutedNight), Is.False);
            var second = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            var notifications = 0;
            service.Changed += () => notifications++;
            Assert.That(service.CompleteGodConversation(second), Is.True);
            var savedBytes = File.ReadAllBytes(_path);
            Assert.That(service.CompleteGodConversation(second), Is.False);
            Assert.That(notifications, Is.EqualTo(1));
            CollectionAssert.AreEqual(savedBytes, File.ReadAllBytes(_path));
            var restarted = Service();
            Assert.That(restarted.IsGodKnown(BlessingGod.MutedNight), Is.True);
            Assert.That(restarted.State.HasCompletedGodConversation(second.Id), Is.True);
            Assert.That(restarted.State.LastGodConversation(BlessingGod.MutedNight), Is.EqualTo(second.Id));
        }

        [Test]
        public void EvidenceAndBossGatesNeverLeakAndNewEvidenceTakesPriorityOverAmbient()
        {
            var catalog = ConversationCatalog();
            var service = Service();
            CompleteOpenings(catalog, service, BlessingGod.MutedNight);
            var ambient = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            Assert.That(ambient.Id, Is.EqualTo("MutedNight_ambient_1"));
            Assert.That(service.CompleteGodConversation(ambient), Is.True);
            var lockedClue = catalog.GodConversations.Single(value => value.Id == "MutedNight_clue");
            Assert.That(service.CompleteGodConversation(lockedClue), Is.False, "Completion cannot bypass archive requirements.");
            service.CollectArchive("clue");
            var clue = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            Assert.That(clue.Id, Is.EqualTo("MutedNight_clue"));
            service.CompleteGodConversation(clue);
            Assert.That(catalog.NextGodConversation(BlessingGod.MutedNight, service.State).Id, Is.EqualTo("MutedNight_ambient_2"));
            service.BeginRun("boss-gate");
            service.RecordBossDefeated();
            Assert.That(catalog.NextGodConversation(BlessingGod.MutedNight, service.State).Id, Is.EqualTo("MutedNight_boss"));
        }

        [TestCase(BlessingGod.KindledSun, BlessingGod.MutedNight)]
        [TestCase(BlessingGod.MutedNight, BlessingGod.KindledSun)]
        [TestCase(BlessingGod.DevouringMaw, BlessingGod.KindledSun)]
        public void CrossGodStoryWaitsForTheOtherGodsCompletedNamingEncounter(BlessingGod god, BlessingGod mentionedGod)
        {
            var catalog = ConversationCatalog(true);
            var service = Service();
            CompleteOpenings(catalog, service, god);
            var locked = catalog.GodConversations.Single(value => value.Id == god + "_cross");
            var bytes = File.ReadAllBytes(_path);
            Assert.That(locked.IsAvailable(service.State), Is.False);
            Assert.That(service.CompleteGodConversation(locked), Is.False, "Completion must also enforce name prerequisites.");
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(_path));
            Assert.That(catalog.NextGodConversation(god, service.State).Id, Is.EqualTo(god + "_ambient_1"));

            var first = catalog.NextGodConversation(mentionedGod, service.State);
            Assert.That(service.CompleteGodConversation(first), Is.True);
            Assert.That(service.IsGodKnown(mentionedGod), Is.False);
            Assert.That(locked.IsAvailable(service.State), Is.False, "Seeing a god is not knowing its name.");
            Assert.That(catalog.NextGodConversation(god, service.State).Id, Is.EqualTo(god + "_ambient_1"));

            var second = catalog.NextGodConversation(mentionedGod, service.State);
            Assert.That(second.Lines.Any(line => line.RevealsName), Is.True);
            Assert.That(locked.IsAvailable(service.State), Is.False, "An offered naming exchange has not yet been completed.");
            Assert.That(service.CompleteGodConversation(second), Is.True);
            var offered = catalog.NextGodConversation(god, service.State);
            Assert.That(offered.Id, Is.EqualTo(locked.Id));
            CollectionAssert.AreEqual(new[] { mentionedGod }, offered.RequiresKnownGods,
                "Selecting an encounter must retain its name prerequisite.");
            Assert.That(offered.IsAvailable(new NarrativeProgress()), Is.False);
            Assert.That(service.CompleteGodConversation(offered), Is.True);
        }

        [Test]
        public void KnownOtherGodNeverMovesCrossGodDialogueAheadOfTheOpeningPair()
        {
            var catalog = ConversationCatalog(true);
            var service = Service();
            CompleteOpenings(catalog, service, BlessingGod.MutedNight);
            service.CollectArchive("clue");
            service.BeginRun("all-branches-ready");
            service.RecordBossDefeated();

            var first = catalog.NextGodConversation(BlessingGod.KindledSun, service.State);
            Assert.That(first.Id, Is.EqualTo("KindledSun_first"));
            Assert.That(service.CompleteGodConversation(first), Is.True);
            var second = catalog.NextGodConversation(BlessingGod.KindledSun, service.State);
            Assert.That(second.Id, Is.EqualTo("KindledSun_second"));
            Assert.That(service.CompleteGodConversation(second), Is.True);
            Assert.That(catalog.NextGodConversation(BlessingGod.KindledSun, service.State).Id, Is.EqualTo("KindledSun_cross"));
        }

        [Test]
        public void LockedCrossGodBranchesDoNotBlockAvailableArchiveDialogue()
        {
            var catalog = ConversationCatalog(true);
            var service = Service();
            CompleteOpenings(catalog, service, BlessingGod.KindledSun);
            service.CollectArchive("clue");
            var selected = catalog.NextGodConversation(BlessingGod.KindledSun, service.State);
            Assert.That(selected.Id, Is.EqualTo("KindledSun_clue"));
            Assert.That(service.CompleteGodConversation(selected), Is.True);
            Assert.That(service.State.HasCompletedGodConversation("KindledSun_cross"), Is.False);
            Assert.That(service.State.HasCompletedGodConversation("KindledSun_cross_clue"), Is.False);
        }

        [Test]
        public void CrossGodNamesAndCompletionPersistWithoutBypassingArchiveOrBossGates()
        {
            var catalog = ConversationCatalog(true);
            var service = Service();
            CompleteOpenings(catalog, service, BlessingGod.KindledSun);
            CompleteOpenings(catalog, service, BlessingGod.MutedNight);
            service = Service();
            var offered = catalog.NextGodConversation(BlessingGod.KindledSun, service.State);
            Assert.That(offered.Id, Is.EqualTo("KindledSun_cross"));

            // Even a real offer from a different profile cannot import an unknown name.
            var unknownProfile = new NarrativeProgressService(new NarrativeProgressStore(Path.Combine(_directory, "unknown-name.json")));
            CompleteOpenings(catalog, unknownProfile, BlessingGod.KindledSun);
            Assert.That(unknownProfile.CompleteGodConversation(offered), Is.False);
            Assert.That(service.CompleteGodConversation(offered), Is.True);
            service = Service();
            Assert.That(service.IsGodKnown(BlessingGod.MutedNight), Is.True);
            Assert.That(service.State.HasCompletedGodConversation(offered.Id), Is.True);
            var combined = catalog.GodConversations.Single(value => value.Id == "KindledSun_cross_clue");
            Assert.That(service.CompleteGodConversation(combined), Is.False, "A known name does not supply an uncollected archive.");

            var noArchive = new NarrativeProgressService(new NarrativeProgressStore(Path.Combine(_directory, "no-archive.json")));
            CompleteOpenings(catalog, noArchive, BlessingGod.KindledSun);
            CompleteOpenings(catalog, noArchive, BlessingGod.MutedNight);
            noArchive.BeginRun("without-archive");
            noArchive.RecordBossDefeated();
            Assert.That(combined.IsAvailable(noArchive.State), Is.False, "Even the name and Boss result cannot bypass its archive gate.");

            service.CollectArchive("clue");
            Assert.That(combined.IsAvailable(service.State), Is.False, "The archive and known name cannot bypass its Boss gate.");
            service.BeginRun("cross-god-boss");
            service.RecordBossDefeated();
            var combinedOffer = catalog.NextGodConversation(BlessingGod.KindledSun, service.State);
            Assert.That(combinedOffer.Id, Is.EqualTo(combined.Id));
            Assert.That(combinedOffer.RequiresArchives, Does.Contain("clue"));
            Assert.That(combinedOffer.RequiresBossDefeated, Is.True);
            Assert.That(combinedOffer.RequiresKnownGods, Does.Contain(BlessingGod.MutedNight));
            Assert.That(service.CompleteGodConversation(combinedOffer), Is.True);
            var restarted = Service();
            Assert.That(restarted.State.HasCompletedGodConversation(combinedOffer.Id), Is.True);
            Assert.That(catalog.NextGodConversation(BlessingGod.KindledSun, restarted.State).Id, Is.EqualTo("KindledSun_clue"));
        }

        [TestCase("FutureGod")]
        [TestCase("99")]
        [TestCase("")]
        public void CatalogRejectsUnknownGodNamePrerequisites(string requiredGod)
        {
            var json = ConversationCatalogJson(true).Replace("\"requiresKnownGods\":[\"MutedNight\"]",
                "\"requiresKnownGods\":[\"" + requiredGod + "\"]");
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(json));
        }

        [TestCase("first")]
        [TestCase("second")]
        public void OpeningEncountersCannotDependOnKnowingAnotherGod(string opening)
        {
            var marker = "\"id\":\"MutedNight_" + opening + "\",";
            var json = ConversationCatalogJson(true).Replace(marker, marker + "\"requiresKnownGods\":[\"KindledSun\"],");
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(json));
        }

        [Test]
        public void AmbientRotationSurvivesRestartAndOtherGodsCannotChangeItsCursor()
        {
            var catalog = ConversationCatalog();
            var service = Service();
            CompleteOpenings(catalog, service, BlessingGod.MutedNight);
            CompleteOpenings(catalog, service, BlessingGod.KindledSun);
            var expected = new[] { "MutedNight_ambient_1", "MutedNight_ambient_2", "MutedNight_ambient_1", "MutedNight_ambient_2" };
            foreach (var id in expected)
            {
                var selected = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
                Assert.That(selected.Id, Is.EqualTo(id));
                Assert.That(service.CompleteGodConversation(selected), Is.True);
                var otherGod = catalog.NextGodConversation(BlessingGod.KindledSun, service.State);
                Assert.That(service.CompleteGodConversation(otherGod), Is.True);
                service = Service();
            }
            Assert.That(service.State.CompletedGodConversations.Count(id => id.StartsWith("MutedNight_ambient_", StringComparison.Ordinal)), Is.EqualTo(2),
                "Repeat ambient encounters change the cursor without duplicating completion IDs.");
        }

        [Test]
        public void RepeatedAndStaleOffersCannotAdvanceAmbientHistory()
        {
            var catalog = ConversationCatalog();
            var service = Service();
            CompleteOpenings(catalog, service, BlessingGod.MutedNight);
            var first = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            var duplicateOffer = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            Assert.That(service.State.IsCurrentGodConversationOffer(duplicateOffer), Is.True);
            Assert.That(service.IsCurrentGodConversationOffer(duplicateOffer), Is.True);
            Assert.That(service.IsCurrentGodConversationOffer(null), Is.False);
            service.CompleteGodConversation(first);
            Assert.That(service.State.IsCurrentGodConversationOffer(duplicateOffer), Is.False);
            Assert.That(service.IsCurrentGodConversationOffer(first), Is.False);
            Assert.That(service.IsCurrentGodConversationOffer(duplicateOffer), Is.False);
            var second = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            service.CompleteGodConversation(second);
            var bytes = File.ReadAllBytes(_path);
            Assert.That(service.CompleteGodConversation(first), Is.False);
            Assert.That(service.CompleteGodConversation(duplicateOffer), Is.False);
            Assert.That(Service().State.IsCurrentGodConversationOffer(duplicateOffer), Is.False);
            Assert.That(service.State.LastGodConversation(BlessingGod.MutedNight), Is.EqualTo(second.Id));
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(_path));
            Assert.That(service.CompleteGodConversation(catalog.NextGodConversation(BlessingGod.MutedNight, service.State)), Is.True);
        }

        [Test]
        public void FailedConversationSaveDoesNotRevealNameOrSkipAnEncounter()
        {
            var catalog = ConversationCatalog();
            var failing = new FailableStore(new NarrativeProgressStore(_path));
            var service = new NarrativeProgressService(failing);
            service.CompleteGodConversation(catalog.NextGodConversation(BlessingGod.MutedNight, service.State));
            var second = catalog.NextGodConversation(BlessingGod.MutedNight, service.State);
            var snapshot = service.State;
            var bytes = File.ReadAllBytes(_path);
            failing.FailNext = true;
            Assert.That(service.CompleteGodConversation(second), Is.False);
            Assert.That(service.State, Is.SameAs(snapshot));
            Assert.That(service.IsGodKnown(BlessingGod.MutedNight), Is.False);
            Assert.That(service.State.HasCompletedGodConversation(second.Id), Is.False);
            CollectionAssert.AreEqual(bytes, File.ReadAllBytes(_path));
            Assert.That(catalog.NextGodConversation(BlessingGod.MutedNight, service.State).Id, Is.EqualTo(second.Id));
            Assert.That(service.CompleteGodConversation(second), Is.True);
            Assert.That(Service().IsGodKnown(BlessingGod.MutedNight), Is.True);
        }

        [Test]
        public void VersionTwoMigrationPreservesNamesAndGrowthAndStartsTheNewDialogueSequence()
        {
            File.WriteAllText(_path, "{\"format\":\"Whisper.NarrativeProgress\",\"schemaVersion\":2,\"data\":{\"knownGodNames\":[\"MutedNight\"],\"archives\":[\"clue\"],\"deathCount\":2,\"oraclePages\":4,\"sanUpgrade\":1}}");
            var catalog = ConversationCatalog();
            var service = Service();
            Assert.That(service.State.KnownGodNames, Does.Contain(BlessingGod.MutedNight));
            Assert.That(service.State.DeathCount, Is.EqualTo(2));
            Assert.That(service.State.OraclePages, Is.EqualTo(4));
            Assert.That(service.State.SanUpgrade, Is.EqualTo(1));
            Assert.That(service.State.CompletedGodConversations, Is.Empty);
            Assert.That(catalog.NextGodConversation(BlessingGod.MutedNight, service.State).Id, Is.EqualTo("MutedNight_first"));
            service.CompleteGodConversation(catalog.NextGodConversation(BlessingGod.MutedNight, service.State));
            var restarted = Service();
            Assert.That(restarted.IsGodKnown(BlessingGod.MutedNight), Is.True);
            Assert.That(restarted.State.OraclePages, Is.EqualTo(4));
            Assert.That(catalog.NextGodConversation(BlessingGod.MutedNight, restarted.State).Id, Is.EqualTo("MutedNight_second"));
            Assert.That(File.ReadAllText(_path), Does.Contain("\"schemaVersion\": " + NarrativeProgressStore.CurrentSchemaVersion));
        }

        [Test]
        public void CatalogRejectsInvalidDialogueReferencesAndAcceptsLegacyCatalogs()
        {
            var json = ConversationCatalogJson();
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(json.Replace("\"requiresArchives\":[\"clue\"]", "\"requiresArchives\":[\"missing\"]")));
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(json.Replace("\"speaker\":\"player\"", "\"speaker\":\"nobody\"")));
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(json.Replace("\"id\":\"MutedNight_ambient_2\"", "\"id\":\"MutedNight_ambient_1\"")));
            var legacy = NarrativeCatalog.Parse(LegacyCatalogJson());
            Assert.That(legacy.GodConversations, Is.Empty);
            Assert.That(legacy.NextGodConversation(BlessingGod.MutedNight, new NarrativeProgress()), Is.Null);
        }

        [Test]
        public void FrozenFragmentsAndIntroductionsUseExactGddTextAndHaveNoMismatchedAudio()
        {
            var catalog = NarrativeCatalog.LoadDefault();
            Assert.That(catalog.GetArchive(NarrativeCatalog.Fragment01).Text,
                Does.Contain("\n雾从港外来。先遮住灯，再遮住路。若你看见第二盏灯，不要靠近——我已经试过。\n"));
            Assert.That(catalog.GetArchive(NarrativeCatalog.Fragment02).Text,
                Does.Contain("\n义肢接上以后，手指还会在夜里敲桌。不是我在敲。……不是。\n"));
            Assert.That(catalog.GetArchive(NarrativeCatalog.Fragment03).Text,
                Does.Contain("\n我在门里。你在门外。你在门里。——把这句划掉。把我划掉。\n"));
            Assert.That(catalog.GodIntroduction(BlessingGod.KindledSun).Text, Is.EqualTo("名字给你。用它叫我，我会听见。"));
            Assert.That(catalog.GodIntroduction(BlessingGod.MutedNight).Text, Is.EqualTo("把黑暗叫作缄夜。别把它叫作夜。"));
            Assert.That(catalog.GodIntroduction(BlessingGod.DevouringMaw).Text, Is.EqualTo("叫得出我的名字，你就已经欠了我。"));
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
                Assert.That(catalog.GodIntroduction(god).VoiceResource, Is.Empty,
                    "Existing random whisper recordings are not the frozen name-delivery lines.");
            foreach (var id in new[] { NarrativeCatalog.CatchLedger, NarrativeCatalog.MissingRegister,
                NarrativeCatalog.MedicalNotes, NarrativeCatalog.ChapelMargin })
                Assert.That(catalog.GetArchive(id), Is.Not.Null, "The four original evidence entries remain available.");
            Assert.That(catalog.GetArchive(NarrativeCatalog.NateProfile).Title, Is.EqualTo("纳撒尼尔·埃利亚斯·沃德"));
            Assert.That(catalog.GetArchive(NarrativeCatalog.NateProfile).Text, Does.Contain("Nathaniel Elias Ward"));
            Assert.That(catalog.GetArchive("unknown"), Is.Null);
            var asset = Resources.Load<TextAsset>(NarrativeCatalog.ResourceName);
            Assert.Throws<ArgumentException>(() => NarrativeCatalog.Parse(asset.text.Replace("\"id\": \"fragment_02\"", "\"id\": \"fragment_01\"")));
        }

        private NarrativeProgressService Service() => new NarrativeProgressService(new NarrativeProgressStore(_path));

        private static void CompleteOpenings(NarrativeCatalog catalog, NarrativeProgressService service, BlessingGod god)
        {
            Assert.That(service.CompleteGodConversation(catalog.NextGodConversation(god, service.State)), Is.True);
            Assert.That(service.CompleteGodConversation(catalog.NextGodConversation(god, service.State)), Is.True);
        }

        private static NarrativeCatalog ConversationCatalog(bool includeKnownGodBranches = false) =>
            NarrativeCatalog.Parse(ConversationCatalogJson(includeKnownGodBranches));

        private static string LegacyCatalogJson() => "{\"archives\":[{\"id\":\"clue\",\"text\":\"A scene clue.\"}],\"lines\":[" +
            "{\"id\":\"god_kindled_sun\",\"text\":\"sun\"}," +
            "{\"id\":\"god_muted_night\",\"text\":\"night\"}," +
            "{\"id\":\"god_devouring_maw\",\"text\":\"maw\"}]}";

        private static string ConversationCatalogJson(bool includeKnownGodBranches = false)
        {
            var conversations = new System.Collections.Generic.List<string>();
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                var prefix = "{\"god\":\"" + god + "\",\"id\":\"" + god;
                conversations.Add(prefix + "_first\",\"lines\":[{\"speaker\":\"god\",\"text\":\"Quiet.\"},{\"speaker\":\"player\",\"text\":\"Who is listening?\"}]}");
                conversations.Add(prefix + "_second\",\"lines\":[{\"speaker\":\"god\",\"text\":\"My name.\",\"revealsName\":true}]}");
                if (includeKnownGodBranches)
                {
                    var mentionedGod = god == BlessingGod.KindledSun ? BlessingGod.MutedNight : BlessingGod.KindledSun;
                    var nameRequirement = "\"requiresKnownGods\":[\"" + mentionedGod + "\"],";
                    conversations.Add(prefix + "_cross\"," + nameRequirement + "\"lines\":[{\"speaker\":\"god\",\"text\":\"You heard the other name.\"}]}");
                    conversations.Add(prefix + "_cross_clue\"," + nameRequirement + "\"requiresArchives\":[\"clue\"],\"requiresBossDefeated\":true,\"lines\":[{\"speaker\":\"god\",\"text\":\"That name also marks the paper.\"}]}");
                }
                conversations.Add(prefix + "_clue\",\"requiresArchives\":[\"clue\"],\"lines\":[{\"speaker\":\"god\",\"text\":\"The clue has meaning.\"}]}");
                conversations.Add(prefix + "_boss\",\"requiresArchives\":[\"clue\"],\"requiresBossDefeated\":true,\"lines\":[{\"speaker\":\"god\",\"text\":\"After the guardian.\"}]}");
                conversations.Add(prefix + "_ambient_1\",\"ambient\":true,\"lines\":[{\"speaker\":\"god\",\"text\":\"The tide waits.\"}]}");
                conversations.Add(prefix + "_ambient_2\",\"ambient\":true,\"lines\":[{\"speaker\":\"player\",\"text\":\"I am still here.\"}]}");
            }
            var legacy = LegacyCatalogJson();
            return legacy.Substring(0, legacy.Length - 1) + ",\"godConversations\":[" + string.Join(",", conversations) + "]}";
        }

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
