using System;
using System.IO;
using NUnit.Framework;
using Whisper.Blessings;
using Whisper.Narrative;

namespace Whisper.Tests.EditMode
{
    public sealed class HomeFacilityProgressTests
    {
        private string _directory, _path;
        [SetUp] public void SetUp()
        {
            _directory = Path.Combine(Path.GetTempPath(), "WhisperHomeFacilityTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _path = Path.Combine(_directory, "progress.json");
        }
        [TearDown] public void TearDown()
        { if (Directory.Exists(_directory)) Directory.Delete(_directory, true); }
        private NarrativeProgressService Service() => new NarrativeProgressService(new NarrativeProgressStore(_path));

        [Test] public void FreshAndVersionOneProfilesHaveNoGiftMaterialsOrTemplates()
        {
            var fresh = Service();
            Assert.That(fresh.State.DeepResidue, Is.Zero);
            Assert.That(fresh.State.UnlockedProstheticTemplates, Is.Empty);
            Assert.That(fresh.TryUnlockProstheticTemplate(ProstheticSlot.Arm), Is.False);
            Assert.That(fresh.TryUpgradeProsthetic(ProstheticSlot.Arm), Is.False);
            Assert.That(fresh.TrySetProstheticEquipped(ProstheticSlot.Arm, true), Is.False);
            File.WriteAllText(_path, "{\"format\":\"Whisper.NarrativeProgress\",\"schemaVersion\":1,\"data\":{\"oraclePages\":2,\"sanUpgrade\":1,\"archives\":[\"future_archive\"]}}");
            var migrated = Service();
            Assert.That(migrated.State.OraclePages, Is.EqualTo(2));
            Assert.That(migrated.NextRunSanMaximum, Is.EqualTo(105));
            Assert.That(migrated.State.DeepResidue, Is.Zero);
            Assert.That(migrated.State.UnlockedProstheticTemplates, Is.Empty);
            Assert.That(migrated.HasArchive("future_archive"), Is.True);
            Assert.That(migrated.TryUnlockProstheticTemplate(ProstheticSlot.Arm), Is.True);
            Assert.That(File.ReadAllText(_path), Does.Contain("\"schemaVersion\": " + NarrativeProgressStore.CurrentSchemaVersion));
            Assert.That(Service().State.IsTemplateUnlocked(ProstheticSlot.Arm), Is.True);
        }

        [Test] public void RealResidueReceiptsSurviveReloadAndSettleOncePerRunAndRoom()
        {
            var service = Service();
            Assert.That(service.RecordDeepResidue(3, "elite-1"), Is.False);
            service.BeginRun("voyage");
            Assert.That(service.RecordDeepResidue(3, "elite-1", "other-run"), Is.False);
            Assert.That(service.RecordDeepResidue(3, "elite-1", "voyage"), Is.True);
            Assert.That(service.RecordDeepResidue(3, "elite-1", "voyage"), Is.False);
            Assert.That(service.RecordDeepResidue(5, "boss", "voyage"), Is.True);
            Assert.That(service.RecordDeepResidue(100, "fabricated", "voyage"), Is.False);
            Assert.That(service.State.DeepResidue, Is.Zero);
            var resumed = Service();
            Assert.That(resumed.State.ActiveRunDeepResidue, Is.EqualTo(8));
            Assert.That(resumed.RecordDeepResidue(5, "boss", "voyage"), Is.False);
            Assert.That(resumed.EndRun(NarrativeRunEndReason.Interrupted, "voyage"), Is.True);
            Assert.That(resumed.State.DeepResidue, Is.EqualTo(8));
            Assert.That(resumed.State.LastRunDeepResidue, Is.EqualTo(8));
            Assert.That(resumed.State.ActiveRunResidueSources, Is.Empty);
            Assert.That(Service().EndRun(NarrativeRunEndReason.Interrupted, "voyage"), Is.False);
            Assert.That(Service().State.DeepResidue, Is.EqualTo(8));
            Assert.That(Service().State.DeathCount, Is.Zero);
        }

        [Test] public void TemplateAndLevelsHaveSeparateCostsAndStaleUpgradeCannotSpendAgain()
        {
            var service = Service();
            Earn(service, "first", 4);
            Assert.That(service.State.DeepResidue, Is.EqualTo(12));
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Arm), Is.False, "Owning residue does not bypass template research.");
            Assert.That(service.TryUnlockProstheticTemplate(ProstheticSlot.Arm), Is.True);
            Assert.That(service.State.OraclePages, Is.Zero);
            Assert.That(service.TryUnlockProstheticTemplate(ProstheticSlot.Arm), Is.False);
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Arm, 0), Is.True);
            Assert.That(service.State.DeepResidue, Is.EqualTo(10));
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Arm, 0), Is.False);
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Arm, 1), Is.True);
            Assert.That(service.State.DeepResidue, Is.EqualTo(6));
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Arm, 2), Is.True);
            Assert.That(service.State.DeepResidue, Is.Zero);
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Arm, 3), Is.False);
            Assert.That(service.State.ProstheticArmLevel, Is.EqualTo(3));
            Assert.That(service.NextRunSanMaximum, Is.EqualTo(100), "Research does not equip for the player.");
            Assert.That(service.TrySetProstheticEquipped(ProstheticSlot.Arm, true), Is.True);
            Assert.That(service.NextRunSanMaximum, Is.EqualTo(95));
            Assert.That(service.TrySetProstheticEquipped(ProstheticSlot.Arm, false), Is.True);
            Assert.That(Service().NextRunSanMaximum, Is.EqualTo(100));
        }

        [Test] public void ThreeSlotsReduceMaximumOnceAndCannotChangeDuringAnActiveRun()
        {
            var service = Service();
            foreach (ProstheticSlot slot in Enum.GetValues(typeof(ProstheticSlot)))
            {
                Earn(service, slot.ToString(), 1);
                Assert.That(service.TryUnlockProstheticTemplate(slot), Is.True);
                Assert.That(service.TryUpgradeProsthetic(slot), Is.True);
                Assert.That(service.TrySetProstheticEquipped(slot, true), Is.True);
            }
            Assert.That(service.NextRunSanMaximum, Is.EqualTo(80));
            Earn(service, "lamp", 0);
            Assert.That(service.TryPurchaseSanUpgrade(), Is.True);
            Assert.That(service.NextRunSanMaximum, Is.EqualTo(85));
            service.BeginRun("equipped");
            Assert.That(service.TrySetProstheticEquipped(ProstheticSlot.Heart, false), Is.False);
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Leg), Is.False);
            Assert.That(Service().NextRunSanMaximum, Is.EqualTo(85));
        }

        [Test] public void PrayerRequiresKnownNameAndUnlockThenSelectionIsFreeAndPersistent()
        {
            var service = Service();
            Earn(service, "page", 0);
            Assert.That(service.TryUnlockPrayer(BlessingGod.DevouringMaw), Is.False);
            service.RevealGod(BlessingGod.DevouringMaw);
            Assert.That(service.TrySelectPrayer(BlessingGod.DevouringMaw), Is.False);
            Assert.That(service.TryUnlockPrayer(BlessingGod.DevouringMaw), Is.True);
            Assert.That(service.TryUnlockPrayer(BlessingGod.DevouringMaw), Is.False);
            Assert.That(service.State.OraclePages, Is.Zero);
            Assert.That(service.TrySelectPrayer(BlessingGod.DevouringMaw), Is.True);
            Assert.That(Service().State.SelectedPrayer, Is.EqualTo(BlessingGod.DevouringMaw));
            Assert.That(service.TrySelectPrayer(BlessingGod.MutedNight), Is.False);
            service.BeginRun("next");
            Assert.That(service.TrySelectPrayer(null), Is.False);
            service.EndRun(NarrativeRunEndReason.Interrupted);
            Assert.That(service.TrySelectPrayer(null), Is.True);
            Assert.That(Service().State.SelectedPrayer, Is.Null);
        }

        [Test] public void RouteResearchRequiresRealNamedEvidenceAndSpendsOnlyOnce()
        {
            var service = Service();
            Earn(service, "page", 0);
            service.CollectArchive(NarrativeCatalog.ClocktowerSketch);
            service.CollectArchive("evidence_fabricated");
            Assert.That(service.TryUnlockRouteResearch(), Is.False);
            service.CollectArchive(NarrativeCatalog.MissingRegister);
            Assert.That(service.CanResearchRoute, Is.True);
            Assert.That(service.TryUnlockRouteResearch(), Is.True);
            Assert.That(service.TryUnlockRouteResearch(), Is.False);
            Assert.That(Service().State.RouteResearchUnlocked, Is.True);
            Assert.That(Service().State.OraclePages, Is.Zero);
        }

        [Test] public void FailedFacilityPurchaseAndSettlementDoNotPublishPartialState()
        {
            var store = new FailableStore(new NarrativeProgressStore(_path));
            var service = new NarrativeProgressService(store);
            Earn(service, "income", 1);
            var before = service.State;
            store.Fail = true;
            Assert.That(service.TryUnlockProstheticTemplate(ProstheticSlot.Arm), Is.False);
            Assert.That(service.State, Is.SameAs(before));
            Assert.That(service.State.OraclePages, Is.EqualTo(1));
            store.Fail = false;
            service.TryUnlockProstheticTemplate(ProstheticSlot.Arm);
            before = service.State;
            store.Fail = true;
            Assert.That(service.TryUpgradeProsthetic(ProstheticSlot.Arm), Is.False);
            Assert.That(service.State, Is.SameAs(before));
            Assert.That(Service().State.DeepResidue, Is.EqualTo(3));
            store.Fail = false;
            service.BeginRun("settlement"); service.RecordDeepResidue(5, "boss");
            store.Fail = true;
            Assert.That(service.EndRun(NarrativeRunEndReason.Victory), Is.False);
            Assert.That(service.State.ActiveRunDeepResidue, Is.EqualTo(5));
            Assert.That(service.State.DeepResidue, Is.EqualTo(3));
            store.Fail = false;
            Assert.That(service.EndRun(NarrativeRunEndReason.Victory), Is.True);
            Assert.That(Service().State.DeepResidue, Is.EqualTo(8));
        }

        private static void Earn(NarrativeProgressService service, string id, int elites)
        {
            Assert.That(service.BeginRun(id), Is.True);
            Assert.That(service.RecordFirstCombatClear(), Is.True);
            for (var i = 0; i < elites; i++) Assert.That(service.RecordDeepResidue(3, "elite-" + i), Is.True);
            Assert.That(service.EndRun(NarrativeRunEndReason.Interrupted), Is.True);
        }
        private sealed class FailableStore : INarrativeProgressStore
        {
            private readonly INarrativeProgressStore _inner;
            public bool Fail;
            public FailableStore(INarrativeProgressStore inner) { _inner = inner; }
            public NarrativeProgress Load() => _inner.Load();
            public bool TrySave(NarrativeProgress progress, out string error)
            { if (!Fail) return _inner.TrySave(progress, out error); error = "Simulated write failure"; return false; }
        }
    }
}
