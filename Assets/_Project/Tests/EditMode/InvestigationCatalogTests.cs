using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Narrative;

namespace Whisper.Tests.EditMode
{
    public sealed class InvestigationCatalogTests
    {
        private sealed class MemoryStore : INarrativeProgressStore
        {
            private NarrativeProgress _state = new();
            public NarrativeProgress Load() => _state;
            public bool TrySave(NarrativeProgress progress, out string error)
            { _state = progress; error = ""; return true; }
        }

        private sealed class SnapshotStore : INarrativeProgressStore
        {
            private NarrativeProgress _state;
            public SnapshotStore(NarrativeProgress state) { _state = state; }
            public NarrativeProgress Load() => _state;
            public bool TrySave(NarrativeProgress progress, out string error) { _state = progress; error = ""; return true; }
        }

        [Test]
        public void ZeroDeathPlayerMustReviewAtHomeAndDepartAgainBeforeFinalEvidence()
        {
            var narrative = NarrativeCatalog.LoadDefault();
            var catalog = InvestigationCatalog.LoadDefault(narrative);
            var service = new NarrativeProgressService(new MemoryStore());
            var collected = new List<string>();
            service.BeginRun("first"); service.RecordBossDefeated(); service.EndRun(NarrativeRunEndReason.Victory);
            for (var pass = 0; pass < catalog.Clues.Count; pass++)
                foreach (var clue in catalog.Clues.Where(c => c.IsAvailable(service.State, "boss", true, true)).ToArray())
                { service.CollectArchive(clue.Id); collected.Add(clue.Id); }
            Assert.That(collected.Count, Is.EqualTo(14));
            Assert.That(service.HasArchive(InvestigationCatalog.FatherDeathRecord), Is.False);
            Assert.That(service.HasArchive(InvestigationCatalog.FinalSeal), Is.False);
            Assert.That(service.TryReviewInvestigation(), Is.True);
            Assert.That(catalog.Clues.Any(c => c.IsAvailable(service.State, "boss", true, true)), Is.False,
                "Review must not unlock the just-finished departure, including after reload.");
            service = new NarrativeProgressService(new SnapshotStore(service.State));
            Assert.That(service.State.CanInvestigateLateEvidence, Is.False);
            service.BeginRun("second"); service.RecordBossDefeated(); service.EndRun(NarrativeRunEndReason.Victory);
            Assert.That(catalog.Clues.Count, Is.EqualTo(17), "Twelve new props and five original records to recover.");
            Assert.That(catalog.Clues.Count(c => c.ClosesListeningWindow), Is.EqualTo(1));
            for (var i = 0; i < catalog.Clues.Count; i++)
            {
                var available = catalog.Clues.Where(c => c.IsAvailable(service.State, "boss", true, true)).ToList();
                Assert.That(available, Is.Not.Empty, "A missed branch must not dead-end the post-fight investigation.");
                foreach (var clue in available)
                {
                    if (clue.ClosesListeningWindow)
                        Assert.That(collected.Count, Is.EqualTo(catalog.Clues.Count - 1), "Identity and death evidence precede closure.");
                    Assert.That(service.CollectArchive(clue.Id), Is.True);
                    collected.Add(clue.Id);
                }
                if (collected.Count == catalog.Clues.Count) break;
            }
            Assert.That(collected.Distinct().Count(), Is.EqualTo(catalog.Clues.Count));
            Assert.That(collected.Last(), Is.EqualTo(InvestigationCatalog.FinalSeal));
            Assert.That(service.State.DeathCount, Is.Zero);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment01), Is.False);
            Assert.That(service.HasArchive(NarrativeCatalog.Fragment02), Is.False);
            Assert.That(catalog.Clues.Any(c => c.IsAvailable(service.State, "boss", true, true)), Is.False);
        }

        [Test]
        public void ClearAndPostVictoryGatesCannotBeSubstitutedByPermanentArchives()
        {
            var catalog = InvestigationCatalog.LoadDefault(NarrativeCatalog.LoadDefault());
            foreach (var clue in catalog.Clues)
            {
                var service = new NarrativeProgressService(new MemoryStore());
                if (clue.RequiresPreparedInvestigation)
                {
                    service.BeginRun(); service.RecordBossDefeated(); service.EndRun(NarrativeRunEndReason.Victory);
                    service.CollectArchive(NarrativeCatalog.ChapelMargin); service.TryReviewInvestigation(); service.BeginRun();
                }
                foreach (var prerequisite in clue.RequiresArchives) service.CollectArchive(prerequisite);
                var room = clue.RoomKinds[0];
                if (clue.PostVictoryOnly)
                    Assert.That(clue.IsAvailable(service.State, room, true, false), Is.False, clue.Id);
                if (clue.RequiresRoomClear)
                    Assert.That(clue.IsAvailable(service.State, room, false, true), Is.False, clue.Id);
                Assert.That(clue.IsAvailable(service.State, "home", true, false), Is.False, clue.Id);
                Assert.That(clue.IsAvailable(service.State, room, true, true), Is.True, clue.Id);
                if (clue.RequiresArchives.Count > 0)
                    Assert.That(clue.IsAvailable(new NarrativeProgress(), room, true, true), Is.False, clue.Id);
            }
        }

        [Test]
        public void NewEvidenceAndAcquisitionTextRespectTheFrozenWritingConstraints()
        {
            var narrative = NarrativeCatalog.LoadDefault();
            var catalog = InvestigationCatalog.LoadDefault(narrative);
            var originals = new HashSet<string> { NarrativeCatalog.ClocktowerSketch, NarrativeCatalog.CatchLedger,
                NarrativeCatalog.MissingRegister, NarrativeCatalog.MedicalNotes, NarrativeCatalog.ChapelMargin };
            var forbidden = "需要 请 建议 点击 按 获得 完成 成功 失败 任务 目标 奖励 提示 注意 警告 解锁 恭喜 无法 不足 提升 增加 减少".Split(' ');
            var texts = new List<string>();
            foreach (var clue in catalog.Clues.Where(c => !originals.Contains(c.Id)))
            {
                var entry = narrative.GetArchive(clue.Id);
                Assert.That(entry.Text.Length, Is.GreaterThan(120), clue.Id + " ships a readable document or complete field record.");
                Assert.That(narrative.GetLine(clue.Id).Text.Split('\n').Length, Is.LessThanOrEqualTo(2), clue.Id);
                texts.Add(narrative.GetLine(clue.Id).Text);
            }
            Assert.That(narrative.BlessingAcquisitionConversations.Count, Is.EqualTo(9));
            foreach (var exchange in narrative.BlessingAcquisitionConversations)
            {
                Assert.That(exchange.Dialogue.Lines.Any(l => l.IsPlayer), Is.True);
                foreach (var line in exchange.Variants.SelectMany(v => v.Lines))
                {
                    Assert.That(line.RevealsName, Is.False);
                    Assert.That(line.VoiceResource, Is.Empty, "Unrecorded exchanges cannot reuse a mismatched voice.");
                    texts.Add(line.Text);
                }
            }
            foreach (var text in texts)
            {
                foreach (var word in forbidden) Assert.That(text.Contains(word), Is.False, text + " / " + word);
                Assert.That(text.Any(char.IsDigit), Is.False, text);
            }
        }

        [Test]
        public void CatalogRejectsSelfReferencingEvidenceBeforeItCanCreateAnUnreachableChain()
        {
            const string json = "{\"clues\":[{\"id\":\"evidence_father_letter\",\"roomKinds\":[\"entrance\"]," +
                "\"requiresArchives\":[\"evidence_father_letter\"]}]}";
            Assert.Throws<ArgumentException>(() => InvestigationCatalog.Parse(json, NarrativeCatalog.LoadDefault()));
        }
    }
}
