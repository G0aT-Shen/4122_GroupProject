using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Blessings;
using Whisper.Levels;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>Furniture commands use the same durable home ledger as run settlements.</summary>
    public sealed class HomeFacilityController : MonoBehaviour
    {
        private CampaignNarrativeBridge _bridge;
        private NarrativeProgressService Progress => _bridge.Progress;
        private NarrativeCatalog _catalog;
        private HomeCanvasPanel _view;
        private HomeAssemblySequence _assembly;
        public HomeAssemblySequence Assembly => _assembly;
        private string _page = "home", _message = "", _readArchive;
        private bool _dirty, _busy, _stickHeld;
        private int _lastCommandFrame = -1, _openedFrame;
        private float _nextCommandTime;
        private bool _confirmReleased;
        public bool MenuOpen => _view != null && _view.IsOpen;
        public HomeCanvasPanel View => _view;
        public event Action<string> ActionRequested;
        public event Action MenuChanged;

        public static HomeFacilityController Install(CampaignNarrativeBridge bridge)
        {
            var existing = bridge.GetComponentInChildren<HomeFacilityController>(true);
            if (existing != null) return existing;
            var root = new GameObject("Home Facilities Canvas", typeof(RectTransform));
            root.transform.SetParent(bridge.transform, false);
            var controller = root.AddComponent<HomeFacilityController>();
            controller._bridge = bridge;
            controller._catalog = NarrativeCatalog.LoadDefault();
            controller._view = root.AddComponent<HomeCanvasPanel>();
            controller._view.Initialize(controller.Close);
            controller._assembly = root.AddComponent<HomeAssemblySequence>();
            controller._assembly.Initialize(bridge);
            bridge.Progress.Changed += controller.ProgressChanged;
            return controller;
        }

        public void Open(string stationId)
        {
            if (_bridge == null || !_bridge.InHome) return;
            _page = stationId switch
            {
                "clinic" or "doctor" or "surgery_chair" or "chair" or "workbench" => "clinic",
                "cabinet" or "parts_cabinet" or "storage" => "cabinet",
                "study" or "desk" or "investigation_desk" => "study",
                "bookshelf" or "shelf" or "archive" => "bookshelf",
                "shrine" or "curtain" or "prayer" => "shrine",
                "lamp" => "lamp", "pier" or "ferryman" => "pier", "arrival" => "arrival", _ => "home"
            };
            _readArchive = null;
            _message = "";
            _openedFrame = Time.frameCount;
            _confirmReleased = false;
            _stickHeld = true;
            if (_page == "study" && !Progress.HasArchive(NarrativeCatalog.ClocktowerSketch))
            {
                if (!Progress.CollectArchive(NarrativeCatalog.ClocktowerSketch)) _message = SaveFailure();
                else _message = "已收录钟楼草图。";
            }
            Render(false);
            _bridge.Campaign.ConsumePresentationInput();
            MenuChanged?.Invoke();
        }

        public void Close()
        {
            if (!MenuOpen) return;
            _assembly?.Cancel();
            _view.Close();
            if (_bridge != null && _bridge.Campaign != null) _bridge.Campaign.ConsumePresentationInput();
            MenuChanged?.Invoke();
        }

        public bool HandleInput() => HandleInput(Keyboard.current);
        public bool HandleInput(Keyboard keyboard)
        {
            if (!MenuOpen) return false;
            var pad = Gamepad.current;
            if (_assembly?.Busy == true)
            {
                if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (keyboard?.enterKey.wasPressedThisFrame ?? false) ||
                    (pad?.buttonEast.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)) _assembly.Skip();
                _bridge.Campaign.ConsumePresentationInput(); return true;
            }
            var held = (keyboard != null && (keyboard.enterKey.isPressed || keyboard.eKey.isPressed || keyboard.numpadEnterKey.isPressed)) ||
                (pad?.buttonSouth.isPressed ?? false);
            if (!held && Time.frameCount > _openedFrame) _confirmReleased = true;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false)) Close();
            else if (Time.frameCount > _openedFrame)
            {
                var direction = 0;
                if ((keyboard?.upArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false)) direction = -1;
                if ((keyboard?.downArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false)) direction = 1;
                var stick = pad?.leftStick.y.ReadValue() ?? 0;
                if (Mathf.Abs(stick) < .3f) _stickHeld = false;
                else if (Mathf.Abs(stick) > .6f && !_stickHeld) { direction = stick > 0 ? -1 : 1; _stickHeld = true; }
                if (direction != 0) _view.MoveFocus(direction);
                if (_confirmReleased && ((keyboard?.enterKey.wasPressedThisFrame ?? false) ||
                    (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)))
                { _confirmReleased = false; _view.SubmitFocused(); }
            }
            _bridge.Campaign.ConsumePresentationInput();
            return true;
        }

        private void ProgressChanged() => _dirty = true;
        private void LateUpdate()
        {
            if (MenuOpen && !_bridge.InHome) { Close(); return; }
            if (_dirty && MenuOpen) Render(true);
        }
        private void OnDestroy()
        {
            if (_bridge != null && _bridge.Progress != null) _bridge.Progress.Changed -= ProgressChanged;
        }
        private void OnDisable() => Close();

        private bool Command()
        {
            if (!MenuOpen || !_bridge.InHome || _busy || _assembly?.Busy == true || Time.frameCount == _lastCommandFrame ||
                Time.frameCount <= _openedFrame || Time.unscaledTime < _nextCommandTime) return false;
            _lastCommandFrame = Time.frameCount;
            _nextCommandTime = Time.unscaledTime + .18f;
            _bridge.Campaign.ConsumePresentationInput();
            return true;
        }

        private void Mutate(Func<bool> mutation, string success, bool assembly = false)
        {
            if (!Command()) return;
            _busy = true;
            try
            {
                bool committed = mutation();
                _message = committed ? success : SaveFailure();
                if (committed && assembly)
                    _assembly.Play(() => { _message = "义肢校准完成。"; _dirty = true; });
            }
            finally { _busy = false; }
            Render(true);
        }

        private string SaveFailure() => string.IsNullOrEmpty(Progress.LastError)
            ? "条件或余额已变化，请检查当前状态。" : "保存未完成，材料与进度均未更改。请稍后重试。";

        private void Navigate(string page)
        {
            if (!Command()) return;
            _page = page; _readArchive = null; _message = "";
            Render(false);
        }

        private void Request(string command)
        {
            if (!Command()) return;
            ActionRequested?.Invoke(command);
        }

        private void ReadArchive(string id)
        {
            if (!Command() || !Progress.HasArchive(id)) return;
            _readArchive = id;
            _message = "";
            if (!Progress.IsRead(id) && !Progress.MarkRead(id)) _message = SaveFailure();
            Render(false);
        }

        private void Render(bool preserveScroll)
        {
            _dirty = false;
            var state = Progress.State;
            var prayer = state.SelectedPrayer.HasValue ? NarrativeCatalog.GodName(state.SelectedPrayer.Value) : "随机神系";
            var summary = $"神谕残页 {state.OraclePages}   /   深潜残渣 {state.DeepResidue}\n下次出发理智 {Progress.NextRunSanMaximum}/{Progress.NextRunSanMaximum}   ·   起始祈愿：{prayer}";
            _view.Begin(_readArchive != null ? "调查档案" : Title(_page), summary, _message, preserveScroll,
                dockside: _page == "pier" && _bridge.Departure?.AwaitingDeparture == true);
            if (_readArchive != null)
            {
                var entry = _catalog.GetArchive(_readArchive);
                if (entry != null) _view.Section(entry.Title, entry.Text,
                    new HomeFacilityAction("返回档案", () => { if (Command()) { _readArchive = null; Render(false); } }));
                return;
            }
            switch (_page)
            {
                case "clinic": RenderClinic(); break;
                case "cabinet": RenderCabinet(); break;
                case "study": RenderStudy(); break;
                case "bookshelf": RenderArchives(null); break;
                case "evidence": RenderArchives("evidence"); break;
                case "fragments": RenderArchives("fragment"); break;
                case "profiles": RenderArchives("profile"); break;
                case "shrine": RenderShrine(); break;
                case "lamp": RenderLamp(); break;
                case "pier": RenderPier(); break;
                case "route": RenderRoute(); break;
                case "arrival": RenderArrival(); break;
                default:
                    _view.Section("灯还亮着。", "在家整理装备、祈愿与调查记录，再登船前往雾港。",
                        new HomeFacilityAction("调查档案", () => Navigate("bookshelf")),
                        new HomeFacilityAction("设置", () => Request("settings")));
                    break;
            }
        }

        private static string Title(string page) => page switch
        {
            "clinic" => "骸的改造室", "cabinet" => "黄铜抽屉柜", "study" => "奈特的调查桌",
            "bookshelf" or "evidence" or "fragments" or "profiles" => "调查档案", "shrine" => "封帘祷室",
            "lamp" => "潮灯", "pier" => "鸦的渡口", "route" => "已整理的航路", "arrival" => "回潮台 · 归来记录", _ => "家"
        };

        private void RenderClinic()
        {
            _view.Section("骸 · 鸟嘴医师", Progress.State.BossDefeated ? "“钟停过一次。你的脉搏还没有。”" :
                Progress.State.DeathCount > 0 ? "“旧线还在。伤口换了地方。”" : "“先看清你要舍弃的，再把手放上来。”");
            foreach (ProstheticSlot slot in Enum.GetValues(typeof(ProstheticSlot)))
            {
                var captured = slot;
                var level = Progress.State.ProstheticLevel(slot);
                var unlocked = Progress.State.IsTemplateUnlocked(slot);
                var equipped = Progress.State.IsEquipped(slot);
                var cost = NarrativeProgressService.ProstheticUpgradeCost(level + 1);
                var penalty = slot == ProstheticSlot.Heart ? 10 : 5;
                var text = $"{(!unlocked ? "模板未解锁" : level == 0 ? "模板已解锁，尚未制作" : "已制作 Lv" + level)}   ·   {(equipped ? "已装配" : "未装配")}\n" +
                    ProstheticDescription(slot) + $"\n装配代价：理智上限 −{penalty}。升级不重复增加上限代价。\n" +
                    (level < 3 ? $"{(level == 0 ? "制作 Lv1" : "研究 Lv" + (level + 1))}：深潜残渣 ×{cost}；现有 {Progress.State.DeepResidue}。" : "研究已完成，保留全部三级效果。");
                _view.Section(ProstheticName(slot), text,
                    new HomeFacilityAction(unlocked ? "模板已解锁" : "解锁模板 · 1 残页",
                        () => Mutate(() => Progress.TryUnlockProstheticTemplate(captured), "义肢模板已解锁并保存；制作另需深潜残渣。"),
                        !unlocked && Progress.State.OraclePages >= NarrativeProgressService.ProstheticTemplateCost),
                    new HomeFacilityAction(level >= 3 ? "已达 Lv3" : (level == 0 ? "制作 Lv1" : "升级 Lv" + (level + 1)) + $" · {cost} 残渣",
                        () => Mutate(() => Progress.TryUpgradeProsthetic(captured, level), "研究已保存。装配后的效果用于下一次出发。"),
                        unlocked && level < 3 && Progress.State.DeepResidue >= cost),
                    new HomeFacilityAction(equipped ? "卸下" : "装配",
                        () => Mutate(() => Progress.TrySetProstheticEquipped(captured, !equipped), equipped ? "已卸下，下一次出发的理智上限已恢复。" : "已装配，下一次出发的理智上限已更新。", captured == ProstheticSlot.Arm && !equipped), level > 0));
            }
            _view.Section("材料来源", "真实击败精英获得 3 份深潜残渣，击败主教获得 5 份；归家时入柜。重复查看、重开或调试清场不会产生材料。");
        }

        private void RenderCabinet()
        {
            var state = Progress.State;
            _view.Section("材料账册", $"可用深潜残渣：{state.DeepResidue}\n可用神谕残页：{state.OraclePages}\n上次归来：残渣 +{state.LastRunDeepResidue}，残页 +{state.LastRunSettledPages}。");
            foreach (ProstheticSlot slot in Enum.GetValues(typeof(ProstheticSlot)))
                _view.Section(ProstheticName(slot), state.ProstheticLevel(slot) > 0
                    ? $"Lv{state.ProstheticLevel(slot)} · {(state.IsEquipped(slot) ? "已装配" : "存放于柜内")}"
                    : state.IsTemplateUnlocked(slot) ? "模板已解锁，尚未制作。" : "模板未解锁。工作台可查看研究与材料要求。");
            _view.Section("工作台", "材料与模块记录随永久档案保存。",
                new HomeFacilityAction("前往改造记录", () => Navigate("clinic")));
        }

        private void RenderStudy()
        {
            _view.Section("手边的记录", "钟楼草图与带回的证据可以在这里交叉比对。未读记录保留标记。",
                new HomeFacilityAction("环境证据", () => Navigate("evidence")),
                new HomeFacilityAction("低语残章", () => Navigate("fragments")),
                new HomeFacilityAction("钟楼草图", () => ReadArchive(NarrativeCatalog.ClocktowerSketch), Progress.HasArchive(NarrativeCatalog.ClocktowerSketch)));
            var unlocked = Progress.State.RouteResearchUnlocked;
            _view.Section("整理航路", unlocked
                    ? "航路已整理。出发前可读下一次调查的房型、分支与休整位置；关内继续遵守单向推进与理智门槛。"
                    : $"需要钟楼草图与至少一份环境证据。消耗 {NarrativeProgressService.RouteResearchCost} 张神谕残页，永久整理航路情报。\n证据条件：{(Progress.CanResearchRoute ? "已满足" : "尚未满足")}；现有残页：{Progress.State.OraclePages}。",
                unlocked ? new HomeFacilityAction("阅读下次航路", () => Navigate("route")) :
                    new HomeFacilityAction("整理航路 · 1 残页", () => Mutate(Progress.TryUnlockRouteResearch, "航路已整理并保存。"),
                        Progress.CanResearchRoute && Progress.State.OraclePages >= NarrativeProgressService.RouteResearchCost));
        }

        private void RenderArchives(string filter)
        {
            _view.Section("分类", "人物资料、环境证据与低语残章分别收录。",
                new HomeFacilityAction("人物资料", () => Navigate("profiles")),
                new HomeFacilityAction("环境证据", () => Navigate("evidence")),
                new HomeFacilityAction("低语残章", () => Navigate("fragments")));
            var entries = _catalog.Archives.Where(entry => Progress.HasArchive(entry.Id) &&
                (filter == null || entry.Id.StartsWith(filter + "_", StringComparison.Ordinal))).ToArray();
            if (entries.Length == 0) _view.Section("尚未收录", "此分类还没有带回的记录。");
            foreach (var entry in entries)
            {
                var id = entry.Id;
                _view.Section(entry.Title, entry.Category + (Progress.IsRead(id) ? " · 已读" : " · 未读"),
                    new HomeFacilityAction("阅读", () => ReadArchive(id)));
            }
        }

        private void RenderShrine()
        {
            var state = Progress.State;
            _view.Section("起始神系祈愿", "解锁一位已知神明的祈愿，选择下一次出发时首先回应的神系。只改变潮蚀庭院原有的首次赐福，候选仍需自行选择并支付领取代价。",
                new HomeFacilityAction(state.SelectedPrayer.HasValue ? "恢复随机神系" : "当前：随机神系",
                    () => Mutate(() => Progress.TrySelectPrayer(null), "下一次出发恢复随机神系。"), state.SelectedPrayer.HasValue));
            var cards = BlessingCatalog.LoadDefault();
            foreach (BlessingGod god in Enum.GetValues(typeof(BlessingGod)))
            {
                if (!Progress.IsGodKnown(god))
                { _view.Section("封闭的帘龛", "尚未知晓其名。先在雾港与帘后的存在相遇。"); continue; }
                var captured = god;
                var unlocked = state.UnlockedPrayers.Contains(god);
                var selected = state.SelectedPrayer == god;
                var body = string.Join("\n", cards.Where(card => card.God == god).Select(card =>
                    card.Name + " · " + card.Description + $"（领取 {card.SelectionSanCost} 理智" + (card.IsActive ? $"；主动另耗 {card.ActiveSanCost} / 次）" : "）")));
                _view.Section(NarrativeCatalog.GodName(god) + (selected ? " · 已祈愿" : ""), body,
                    unlocked ? new HomeFacilityAction(selected ? "已选为起始神系" : "祈愿此神系",
                        () => Mutate(() => Progress.TrySelectPrayer(captured), "祈愿已保存，下次出发的首次赐福生效。"), !selected) :
                        new HomeFacilityAction("解锁祈愿 · 1 残页", () => Mutate(() => Progress.TryUnlockPrayer(captured), "祈愿已解锁。选择此神系后用于下次出发。"),
                            state.OraclePages >= NarrativeProgressService.PrayerUnlockCost));
            }
        }

        private void RenderLamp()
        {
            var upgraded = Progress.State.SanUpgrade > 0;
            _view.Section("添灯芯", upgraded ? "新铜线已经固定。永久理智上限 +5；装备义肢的上限代价单独计算。"
                : "消耗 1 张神谕残页，永久理智上限 +5。每局首次真实普通战斗的残页在归家时结算。",
                new HomeFacilityAction(upgraded ? "灯芯已添" : "添灯芯 · 1 残页", () => Mutate(Progress.TryPurchaseSanUpgrade, "灯芯已添，下一次出发理智上限已增加。"),
                    !upgraded && Progress.State.OraclePages >= NarrativeProgressService.SanUpgradeCost));
        }

        private void RenderPier()
        {
            var state = Progress.State;
            var aboard = _bridge.Departure != null && _bridge.Departure.AwaitingDeparture;
            var equipment = Enum.GetValues(typeof(ProstheticSlot)).Cast<ProstheticSlot>()
                .Where(state.IsEquipped).Select(slot => ProstheticName(slot) + " Lv" + state.ProstheticLevel(slot));
            _view.Section("鸦 · 摆渡人", state.BossDefeated ? "“钟停了。水底的回声还没有。”" : aboard
                ? "“坐稳。绳还系着，雾里的路等你开口。”" : "“绳还系着。上船以后，再告诉我往哪边去。”");
            _view.Section("准备摘要", $"下次出发理智：{Progress.NextRunSanMaximum}/{Progress.NextRunSanMaximum}\n已装配：{(equipment.Any() ? string.Join(" / ", equipment) : "无")}\n调查目标：潮蚀教区的钟楼。",
                new HomeFacilityAction(aboard ? "请鸦启程" : "登船准备出发", () => Request("depart")),
                new HomeFacilityAction("阅读航路", () => Navigate("route"), state.RouteResearchUnlocked));
        }

        private void RenderRoute()
        {
            if (!Progress.State.RouteResearchUnlocked) { _view.Section("航路尚未整理", "在调查桌对照钟楼草图与环境证据后整理。", new HomeFacilityAction("返回调查桌", () => Navigate("study"))); return; }
            var graph = RoomGraphGenerator.Generate(_bridge.Campaign.RunSeed);
            var body = new StringBuilder("潮蚀庭院出发。以下是本次出发的已知路线。\n");
            foreach (var group in graph.Nodes.Where(node => node.Kind != RoomKind.Entrance && node.Kind != RoomKind.Boss).GroupBy(node => node.Depth).OrderBy(group => group.Key))
                body.Append("第 ").Append(group.Key).Append(" 层：").Append(string.Join(" / ", group.Select(node => RoomName(node.Kind)))).Append('\n');
            body.Append("主教入口：清完至少 3 个非入口 / Boss 房间且理智 ≥40；未达条件继续沿前方路线。路线只向前，分支随后汇合。");
            _view.Section("潮蚀教区 · 下一次调查", body.ToString(), new HomeFacilityAction("返回准备摘要", () => Navigate("pier")));
        }

        private void RenderArrival()
        {
            var state = Progress.State;
            _view.Section("归来记录", string.IsNullOrEmpty(state.LastRunId) ? "灯下还没有上一局的归来记录。" :
                $"{(state.LastRunEndReason == NarrativeRunEndReason.Death.ToString() ? "死亡归来" : state.LastRunEndReason == NarrativeRunEndReason.Victory.ToString() ? "胜利归来" : "调查中断归来")}\n本次入账：神谕残页 {state.LastRunSettledPages}，深潜残渣 {state.LastRunDeepResidue}。\n收录档案 {state.Archives.Count} 份；已知神名 {state.KnownGodNames.Count} 位。",
                new HomeFacilityAction("查看档案", () => Navigate("bookshelf")), new HomeFacilityAction("查看材料柜", () => Navigate("cabinet")));
        }

        public static string ProstheticName(ProstheticSlot slot) => slot switch
        { ProstheticSlot.Arm => "噬骨之爪 · 手臂", ProstheticSlot.Leg => "趋影之腱 · 腿", _ => "不眠之心 · 心脏" };
        private static string ProstheticDescription(ProstheticSlot slot) => slot switch
        {
            ProstheticSlot.Arm => "Lv1：普攻与冲刺攻击伤害 +15%。\nLv2：C / LB 释放撕裂，前方 110° 扇形，冷却 6 秒；Q 蓄力保留。\nLv3：普攻第三段命中范围扩展为周身回旋。",
            ProstheticSlot.Leg => "Lv1：冲刺冷却 −15%。\nLv2：冲刺额外获得 0.2 秒无敌。\nLv3：保留基础双充能，连续第二次冲刺的回充间隔减半。",
            _ => "Lv1：最大生命 +20%。\nLv2：环境与受击导致的理智损失 −20%；领取和主动赐福费用照常。\nLv3：理智低于 25 时，普攻与冲刺攻击速度 +15%。"
        };
        private static string RoomName(RoomKind kind) => kind switch
        {
            RoomKind.Combat => "战斗", RoomKind.Blessing => "赐福", RoomKind.Shop => "商店", RoomKind.Treasure => "宝箱",
            RoomKind.Elite => "精英", RoomKind.Rest => "休整", RoomKind.Boss => "主教", _ => "入口"
        };
    }
}
