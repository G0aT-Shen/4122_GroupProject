using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Narrative
{
    public sealed partial class CampaignNarrativeBridge
    {
        public const string RouteArchiveId = "home_route_research";
        public const string ReviewArchiveId = "home_investigation_review";
        private string _archiveMessage;
        private float _archiveMutationAt;
        private bool _routeReadingPaid;
        private int? _chartedDepartureSeed;
        private int? _chartedRunSeed;
        public bool RouteReadingVisible => _routeReadingPaid && InHome && Presenter.Archives?.IsOpen == true;
        public bool HasRouteIntelFor(int seed) => InHome ? _chartedDepartureSeed == seed : _chartedRunSeed == seed;

        internal void ApplyDepartureChart(int seed)
        {
            _chartedRunSeed = _chartedDepartureSeed == seed ? (int?)seed : null;
            _chartedDepartureSeed = null;
            _routeReadingPaid = false;
        }

        private void AddHomeArchiveEntries(List<NarrativeArchiveView> entries)
        {
            if (!InHome) return;
            BestiaryCatalog.AddEntries(entries);
            var state = Progress.State;
            var body = new StringBuilder();
            if (!string.IsNullOrEmpty(_archiveMessage)) body.Append(_archiveMessage).Append("\n\n");
            if (_routeReadingPaid)
            {
                body.Append("潮蚀庭院出发。以下是下次出发的已知路线。\n\n");
                var graph = RoomGraphGenerator.Generate(_campaign.NextDepartureSeed);
                foreach (var group in graph.Nodes.Where(n => n.Kind != RoomKind.Entrance && n.Kind != RoomKind.Boss)
                             .GroupBy(n => n.Depth).OrderBy(g => g.Key))
                    body.Append("第 ").Append(group.Key).Append(" 层：")
                        .Append(string.Join(" / ", group.Select(n => RouteRoomName(n.Kind)))).Append('\n');
                body.Append("\n主教入口：清完至少 3 个非入口 / Boss 房间且理智 ≥40；未达条件继续沿前方路线。路线只向前，分支随后汇合。");
            }
            else
            {
                body.Append("对照钟楼草图与带回的环境证据，整理下一次调查的房型、分支与休整位置。\n\n")
                    .Append("钟楼草图：").Append(Progress.HasArchive(NarrativeCatalog.ClocktowerSketch) ? "已收录" : "尚未收录")
                    .Append("\n证据条件：").Append(Progress.CanResearchRoute ? "已满足" : "尚未满足，需要至少一份环境证据")
                    .Append($"\n整理费用：神谕残页 ×{NarrativeProgressService.RouteResearchCost}；现有 {state.OraclePages}。\n\n每次查阅消耗 1 张残页。关闭档案后，再次查阅需重新付费。");
            }
            entries.Add(new NarrativeArchiveView(RouteArchiveId, "潮蚀教区 · 航路", _routeReadingPaid ? "航路已整理" : "航路待整理",
                body.ToString(), true, "route", ContentIconCatalog.Clue(NarrativeCatalog.ClocktowerSketch), true));
            if (state.BossDefeated)
                entries.Add(new NarrativeArchiveView(ReviewArchiveId, "手记背页", state.InvestigationReviewed ? "已核对" : "等待核对",
                    (string.IsNullOrEmpty(_archiveMessage) ? "" : _archiveMessage + "\n\n") +
                    (state.StoryStage == NarrativeStoryStage.Sealed ? "听窗的铜板已经落定。背页、验视册与内闩拓痕仍留在案上。" :
                    state.StoryStage == NarrativeStoryStage.FatherDeath ? "验视册与背页已经对上。门内的铆痕与窗外的机构，还可继续核对。" :
                    state.InvestigationReviewed ? "背页的听室印已拓下。再次出发时，可沿验视另册查下去。" :
                    "主教座前带回的纸与手记末页压在一起，背面还有一道印。"), true, "evidence", isUtility: true));
        }

        private void RefreshArchiveActions()
        {
            if (Presenter.Archives?.IsOpen != true) return;
            if (InHome && Presenter.Archives.SelectedId == RouteArchiveId && !_routeReadingPaid)
                Presenter.SetArchiveActions(new NarrativeAction("research_route", "整理航路 · 1 残页",
                    Progress.CanResearchRoute && Progress.State.OraclePages >= NarrativeProgressService.RouteResearchCost));
            else if (InHome && Presenter.Archives.SelectedId == ReviewArchiveId)
                Presenter.SetArchiveActions(new NarrativeAction("review_investigation", Progress.State.InvestigationReviewed ? "重读背页" : "摊开手记背页",
                    Progress.State.InvestigationReviewed || Progress.CanReviewInvestigation));
            else Presenter.SetArchiveActions();
        }

        private bool CanMutateArchive(string selectedId)
        {
            if (!InHome || Presenter.Archives?.IsOpen != true || Presenter.Archives.SelectedId != selectedId || Time.unscaledTime < _archiveMutationAt) return false;
            _archiveMutationAt = Time.unscaledTime + .18f;
            return true;
        }

        private void ResearchRoute()
        {
            if (!CanMutateArchive(RouteArchiveId) || _routeReadingPaid) return;
            if (Progress.TryPurchaseRouteReading())
            {
                _chartedDepartureSeed = _campaign.NextDepartureSeed;
                _routeReadingPaid = true;
                _archiveMessage = null;
            }
            else _archiveMessage = ArchiveSaveFailure();
            OpenArchives("route", RouteArchiveId);
        }

        private void ReviewInvestigationInArchives()
        {
            if (!CanMutateArchive(ReviewArchiveId)) return;
            if (!Progress.State.InvestigationReviewed && !Progress.TryReviewInvestigation())
            { _archiveMessage = ArchiveSaveFailure(); OpenArchives("evidence", ReviewArchiveId); return; }
            _archiveMessage = null;
            OpenArchives("evidence", NarrativeCatalog.CaseReview);
        }

        private string ArchiveSaveFailure() => string.IsNullOrEmpty(Progress.LastError)
            ? "条件或余额已变化，请检查当前状态。" : "保存未完成，材料与进度均未更改。请稍后重试。";

        private static string RouteRoomName(RoomKind kind) => kind switch
        {
            RoomKind.Combat => "战斗", RoomKind.Blessing => "赐福", RoomKind.Shop => "商店", RoomKind.Treasure => "宝箱",
            RoomKind.Elite => "精英", RoomKind.Rest => "休整", RoomKind.Boss => "主教", _ => "入口"
        };
    }
}
