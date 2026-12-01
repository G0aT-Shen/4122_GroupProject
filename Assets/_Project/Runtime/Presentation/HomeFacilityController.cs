using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Blessings;
using Whisper.Narrative;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Furniture commands use the same durable home ledger as run settlements.</summary>
    public sealed partial class HomeFacilityController : MonoBehaviour
    {
        private CampaignNarrativeBridge _bridge;
        private NarrativeProgressService Progress => _bridge.Progress;
        private HomeCanvasPanel _view;
        private ArchiveCanvasView _clinic;
        private ProstheticSlot _selectedProsthetic = ProstheticSlot.Arm;
        public ArchiveCanvasView ClinicView => _clinic;
        private string _page = "home", _message = "";
        public string CurrentPage => _page;
        private bool _dirty, _busy, _stickHeld;
        private int _lastCommandFrame = -1, _openedFrame;
        private float _nextCommandTime;
        private bool _confirmReleased;
        public bool MenuOpen => DoctorAnimationPlaying || (_view != null && _view.IsOpen) || (_clinic != null && _clinic.IsOpen) || ConversationOpen;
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
            controller._view = root.AddComponent<HomeCanvasPanel>();
            controller._view.Initialize(controller.Close);
            bridge.Progress.Changed += controller.ProgressChanged;
            return controller;
        }

        public void Open(string stationId)
        {
            if (_bridge == null || !_bridge.InHome || DoctorAnimationPlaying) return;
            if (stationId == "clinic" || stationId == "doctor") { OpenNpc("doctor"); return; }
            // These props have no interaction; modification belongs exclusively to the doctor.
            if (stationId == "surgery_chair" || stationId == "chair" || stationId == "workbench") return;
            if (stationId == "study" || stationId == "desk" || stationId == "investigation_desk")
            {
                if (_bridge.Travelling) return;
                if (!Progress.HasArchive(NarrativeCatalog.ClocktowerSketch) && !Progress.CollectArchive(NarrativeCatalog.ClocktowerSketch))
                { _bridge.ReportAcquisitionSaveError(); return; }
                _bridge.PresentInvestigation(() => _bridge.OpenArchives()); return;
            }
            if (stationId == "route") { _bridge.OpenArchives("route", CampaignNarrativeBridge.RouteArchiveId); return; }
            if (stationId == "bookshelf" || stationId == "shelf" || stationId == "archive")
            { _bridge.OpenArchives(); return; }
            OpenPage(stationId);
        }

        private void OpenPage(string stationId)
        {
            if (_bridge == null || !_bridge.InHome || DoctorAnimationPlaying) return;
            _bridge.Presenter?.ClosePanel();
            _clinic?.Close();
            EndNpcVoice();
            _conversation?.Dismiss();
            _conversationNpc = null;
            _page = stationId switch
            {
                "clinic" => "clinic",
                "cabinet" or "parts_cabinet" or "storage" => "cabinet",
                "shrine" or "curtain" or "prayer" => "shrine",
                "lamp" => "lamp", "pier" or "ferryman" => "pier", "arrival" => "arrival", _ => "home"
            };
            _message = "";
            _openedFrame = Time.frameCount;
            _confirmReleased = false;
            _stickHeld = true;
            Render(false);
            _bridge.Campaign.ConsumePresentationInput();
            MenuChanged?.Invoke();
        }

        public void Close()
        {
            var wasOpen = MenuOpen;
            CancelDoctorAnimation();
            EndNpcVoice();
            if (!wasOpen) return;
            _conversation?.Dismiss();
            _conversationNpc = null;
            _view.Close();
            _clinic?.Close();
            if (_bridge != null && _bridge.Campaign != null) _bridge.Campaign.ConsumePresentationInput();
            MenuChanged?.Invoke();
        }

        public bool HandleInput() => HandleInput(Keyboard.current);
        public bool HandleInput(Keyboard keyboard)
        {
            if (!MenuOpen) return false;
            if (DoctorAnimationPlaying)
            {
                if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonEast.wasPressedThisFrame ?? false))
                    SkipDoctorAnimation();
                _bridge.Campaign.ConsumePresentationInput();
                return true;
            }
            if (Time.frameCount == _doctorFinishedFrame)
            {
                _bridge.Campaign.ConsumePresentationInput();
                return true;
            }
            if (ConversationOpen)
            {
                _conversation.HandleInput(keyboard);
                _bridge.Campaign.ConsumePresentationInput();
                return true;
            }
            var pad = Gamepad.current;
            var held = (keyboard != null && (keyboard.enterKey.isPressed || keyboard.eKey.isPressed || keyboard.numpadEnterKey.isPressed)) ||
                (pad?.buttonSouth.isPressed ?? false);
            if (!held && Time.frameCount > _openedFrame) _confirmReleased = true;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false)) Close();
            else if (Time.frameCount > _openedFrame)
            {
                var direction = 0;
                if ((keyboard?.upArrowKey.wasPressedThisFrame ?? false) || (keyboard?.leftArrowKey.wasPressedThisFrame ?? false) ||
                    (pad?.dpad.up.wasPressedThisFrame ?? false) || (pad?.dpad.left.wasPressedThisFrame ?? false)) direction = -1;
                if ((keyboard?.downArrowKey.wasPressedThisFrame ?? false) || (keyboard?.rightArrowKey.wasPressedThisFrame ?? false) ||
                    (pad?.dpad.down.wasPressedThisFrame ?? false) || (pad?.dpad.right.wasPressedThisFrame ?? false)) direction = 1;
                var axis = pad?.leftStick.ReadValue() ?? Vector2.zero;
                var stick = Mathf.Abs(axis.x) > Mathf.Abs(axis.y) ? -axis.x : axis.y;
                if (Mathf.Abs(stick) < .3f) _stickHeld = false;
                else if (Mathf.Abs(stick) > .6f && !_stickHeld) { direction = stick > 0 ? -1 : 1; _stickHeld = true; }
                if (direction != 0) { if (_clinic?.IsOpen == true) _clinic.MoveFocus(direction); else _view.MoveFocus(direction); }
                if (_confirmReleased && ((keyboard?.enterKey.wasPressedThisFrame ?? false) ||
                    (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)))
                { _confirmReleased = false; if (_clinic?.IsOpen == true) _clinic.SubmitFocused(); else _view.SubmitFocused(); }
                var scroll = pad?.rightStick.y.ReadValue() ?? 0;
                if (_clinic?.IsOpen == true && Mathf.Abs(scroll) > .2f) _clinic.ScrollReading(-scroll * 500 * Time.unscaledDeltaTime);
            }
            _bridge.Campaign.ConsumePresentationInput();
            return true;
        }

        private void ProgressChanged() => _dirty = true;
        private void LateUpdate()
        {
            if (DoctorAnimationPlaying)
            {
                if (!DoctorContextValid) Close();
                return;
            }
            if (MenuOpen && !_bridge.InHome) { Close(); return; }
            if (_dirty && MenuOpen && !ConversationOpen) Render(true);
        }
        private void OnDestroy()
        {
            if (_bridge != null && _bridge.Progress != null) _bridge.Progress.Changed -= ProgressChanged;
            ReleaseConversationPortrait();
        }
        private void OnDisable() => Close();

        private bool Command()
        {
            if (!MenuOpen || ConversationOpen || DoctorAnimationPlaying || !_bridge.InHome || _busy || Time.frameCount == _lastCommandFrame ||
                Time.frameCount <= _openedFrame || Time.unscaledTime < _nextCommandTime) return false;
            _lastCommandFrame = Time.frameCount;
            _nextCommandTime = Time.unscaledTime + .18f;
            _bridge.Campaign.ConsumePresentationInput();
            return true;
        }

        private void Mutate(Func<bool> mutation, string success)
        {
            if (!Command()) return;
            _busy = true;
            try { _message = mutation() ? success : SaveFailure(); }
            finally { _busy = false; }
            Render(true);
        }

        private string SaveFailure() => string.IsNullOrEmpty(Progress.LastError)
            ? "条件或余额已变化，请检查当前状态。" : "保存未完成，材料与进度均未更改。请稍后重试。";

        private void Navigate(string page)
        {
            if (!Command()) return;
            _page = page; _message = "";
            Render(false);
        }

        private void Request(string command)
        {
            if (!Command()) return;
            ActionRequested?.Invoke(command);
        }

        private void Render(bool preserveScroll)
        {
            _dirty = false;
            var state = Progress.State;
            var prayer = state.SelectedPrayer.HasValue ? NarrativeCatalog.GodName(state.SelectedPrayer.Value) : "随机神系";
            var summary = $"神谕残页 {state.OraclePages}   /   深潜残渣 {state.DeepResidue}\n下次出发理智 {Progress.NextRunSanMaximum}/{Progress.NextRunSanMaximum}   ·   起始祈愿：{prayer}";
            if (_page == "clinic") { RenderClinic(); return; }
            if (_page == "lamp") { RenderLamp(preserveScroll); return; }
            _view.Begin(Title(_page), summary, _message, preserveScroll,
                dockside: _page == "pier" && _bridge.Departure?.AwaitingDeparture == true);
            switch (_page)
            {
                case "cabinet": RenderCabinet(); break;
                case "shrine": RenderShrine(); break;
                case "pier": RenderPier(); break;
                case "arrival": RenderArrival(); break;
                default:
                    _view.Section("灯还亮着。", "在“家”整理装备、祈愿与调查记录，再登船前往雾港。",
                        new HomeFacilityAction("调查档案", () => Request("archive")),
                        new HomeFacilityAction("设置", () => Request("settings")));
                    break;
            }
        }

        private static string Title(string page) => page switch
        {
            "cabinet" => "黄铜抽屉柜",
            "shrine" => "封帘祷室",
            "lamp" => "潮灯", "pier" => "鸦的渡口", "arrival" => "回潮台 · 归来记录", _ => DrownedPortCampaign.HomeTitle
        };

        private void RenderClinic()
        {
            if (_view.IsOpen) _view.Close();
            if (_clinic == null)
            {
                _clinic = gameObject.AddComponent<ArchiveCanvasView>();
                _clinic.Initialize(ClinicCommand, modifications: true);
            }
            var entries = Enum.GetValues(typeof(ProstheticSlot)).Cast<ProstheticSlot>().Select(slot =>
            {
                var level = Progress.State.ProstheticLevel(slot);
                var unlocked = Progress.State.IsTemplateUnlocked(slot);
                var equipped = Progress.State.IsEquipped(slot);
                var status = (!unlocked ? "模板未解锁" : level == 0 ? "尚未制作" : "Lv" + level) + " · " + (equipped ? "已装配" : "未装配");
                var cost = NarrativeProgressService.ProstheticUpgradeCost(level + 1);
                var body = (string.IsNullOrEmpty(_message) ? "" : _message + "\n\n") + ProstheticDescription(slot) +
                    $"\n\n装配代价：理智上限 −{(slot == ProstheticSlot.Heart ? 10 : 5)}。升级不重复增加上限代价。\n" +
                    (level < 3 ? $"{(level == 0 ? "制作 Lv1" : "升级 Lv" + (level + 1))}：深潜残渣 ×{cost}；现有 {Progress.State.DeepResidue}。" : "研究已完成，保留全部三级效果。") +
                    "\n\n材料来源：真实击败精英获得 3 份深潜残渣，击败主教获得 5 份；归家时入柜。";
                return new NarrativeArchiveView(slot.ToString(), ProstheticName(slot), status, body, true,
                    slot.ToString().ToLowerInvariant(), isUtility: true);
            }).ToList();
            _clinic.Show(entries, null, _selectedProsthetic.ToString());
            // A category change can exclude the previous selection; select its visible body part instead.
            if (_clinic.SelectedId == null)
            {
                var entry = entries.FirstOrDefault(e => e.Filter == _clinic.CurrentFilter);
                if (entry.Id != null) { _selectedProsthetic = Enum.Parse<ProstheticSlot>(entry.Id); _clinic.Select(entry.Id, true); }
            }
            _clinic.SetSummary($"神谕残页 {Progress.State.OraclePages}  /  深潜残渣 {Progress.State.DeepResidue}\n下次出发理智 {Progress.NextRunSanMaximum}/{Progress.NextRunSanMaximum}");
            var selected = _selectedProsthetic;
            var currentLevel = Progress.State.ProstheticLevel(selected);
            var hasTemplate = Progress.State.IsTemplateUnlocked(selected);
            var isEquipped = Progress.State.IsEquipped(selected);
            var price = NarrativeProgressService.ProstheticUpgradeCost(currentLevel + 1);
            _clinic.SetActions(
                new NarrativeAction("clinic_unlock", hasTemplate ? "模板已解锁" : "解锁模板 · 1 残页", !hasTemplate && Progress.State.OraclePages >= NarrativeProgressService.ProstheticTemplateCost),
                new NarrativeAction("clinic_upgrade", currentLevel >= 3 ? "已达 Lv3" : (currentLevel == 0 ? "制作 Lv1" : "升级 Lv" + (currentLevel + 1)) + $" · {price} 残渣", hasTemplate && currentLevel < 3 && Progress.State.DeepResidue >= price),
                new NarrativeAction("clinic_equip", isEquipped ? "卸下" : "装配", currentLevel > 0));
        }

        private void ClinicCommand(string command)
        {
            if (_clinic?.IsOpen != true) return;
            if (command == "close") { Close(); return; }
            if (!Command()) return;
            if (command.StartsWith("archive_filter:", StringComparison.Ordinal))
            { _clinic.Filter(command.Substring(15)); _message = ""; RenderClinic(); return; }
            if (command.StartsWith("read:", StringComparison.Ordinal))
            {
                if (Enum.TryParse<ProstheticSlot>(command.Substring(5), out var slot) && Enum.IsDefined(typeof(ProstheticSlot), slot))
                { _selectedProsthetic = slot; _message = ""; RenderClinic(); }
                return;
            }
            var playDoctor = false;
            _busy = true;
            try
            {
                var success = command switch
                {
                    "clinic_unlock" => Progress.TryUnlockProstheticTemplate(_selectedProsthetic),
                    "clinic_upgrade" => Progress.TryUpgradeProsthetic(_selectedProsthetic, Progress.State.ProstheticLevel(_selectedProsthetic)),
                    "clinic_equip" => Progress.TrySetProstheticEquipped(_selectedProsthetic, !Progress.State.IsEquipped(_selectedProsthetic)),
                    _ => false
                };
                _message = success ? "改造已保存，下次出发生效。" : SaveFailure();
                playDoctor = success && (command == "clinic_upgrade" ||
                    (command == "clinic_equip" && Progress.State.IsEquipped(_selectedProsthetic)));
            }
            finally { _busy = false; }
            if (playDoctor && PlayDoctorAnimation()) return;
            Render(true);
        }

        private void RenderCabinet()
        {
            var state = Progress.State;
            _view.Section("材料账册", $"可用深潜残渣：{state.DeepResidue}\n可用神谕残页：{state.OraclePages}\n上次归来：残渣 +{state.LastRunDeepResidue}，残页 +{state.LastRunSettledPages}。");
            foreach (ProstheticSlot slot in Enum.GetValues(typeof(ProstheticSlot)))
                _view.Section(ProstheticName(slot), state.ProstheticLevel(slot) > 0
                    ? $"Lv{state.ProstheticLevel(slot)} · {(state.IsEquipped(slot) ? "已装配" : "存放于柜内")}"
                    : state.IsTemplateUnlocked(slot) ? "模板已解锁，尚未制作。" : "模板未解锁。");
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
                _view.SectionWithIcon(ContentIconCatalog.Deity(god), NarrativeCatalog.GodName(god) + (selected ? " · 已祈愿" : ""), body,
                    unlocked ? new HomeFacilityAction(selected ? "已选为起始神系" : "祈愿此神系",
                        () => Mutate(() => Progress.TrySelectPrayer(captured), "祈愿已保存，下次出发的首次赐福生效。"), !selected) :
                        new HomeFacilityAction("解锁祈愿 · 1 残页", () => Mutate(() => Progress.TryUnlockPrayer(captured), "祈愿已解锁。选择此神系后用于下次出发。"),
                            state.OraclePages >= NarrativeProgressService.PrayerUnlockCost));
            }
        }

        private void RenderLamp(bool preserveScroll)
        {
            var level = Progress.State.SanUpgrade;
            var cost = Progress.NextSanUpgradeCost;
            var pages = Progress.State.OraclePages;
            var current = Progress.NextRunSanMaximum;
            _view.BeginSide("添灯芯", "潮灯庭院", _message, preserveScroll);
            _view.SetSideIcon(Resources.Load<Sprite>("Home/layers/lamp"));
            _view.AddRule();
            _view.AddStat("灯芯等级", $"{level} → {level + 1}");
            _view.AddStat("下次出发理智上限", $"{current} → {(long)current + NarrativeProgressService.SanUpgradeAmount}");
            _view.AddStat("所需神谕残页", cost.ToString());
            _view.AddStat("现有神谕残页", pages.ToString());
            var label = pages < cost ? "残页不足" : $"添灯芯 · {cost} 残页";
            _view.AddSideAction(label, () => Mutate(() => Progress.TryPurchaseSanUpgrade(level), "灯芯已添，下一次出发理智上限已增加。"),
                pages >= cost && level < NarrativeProgressService.MaxRepresentableLampLevel);
            _view.Section("", "每局首次真实普通战斗的残页在归家时结算。");
        }

        private void RenderPier()
        {
            var state = Progress.State;
            var aboard = _bridge.Departure != null && _bridge.Departure.AwaitingDeparture;
            var equipment = Enum.GetValues(typeof(ProstheticSlot)).Cast<ProstheticSlot>()
                .Where(state.IsEquipped).Select(slot => ProstheticName(slot) + " Lv" + state.ProstheticLevel(slot));
            var departure = new HomeFacilityAction(aboard ? "请鸦启程" : "登船准备出发", () => Request("depart"));
            var actions = _bridge.HasRouteIntelFor(_bridge.Campaign.NextDepartureSeed)
                ? new[] { departure, new HomeFacilityAction("阅读航路", () => Request("archive_route")) }
                : new[] { departure };
            _view.Section("准备摘要", $"下次出发理智：{Progress.NextRunSanMaximum}/{Progress.NextRunSanMaximum}\n已装配：{(equipment.Any() ? string.Join(" / ", equipment) : "无")}\n调查目标：{InvestigationGoal(state)}",
                actions);
        }

        private static string InvestigationGoal(NarrativeProgress state) => state.StoryStage switch
        {
            NarrativeStoryStage.Sealed => "听窗已闭，追查雾港仍未散去的低语。",
            NarrativeStoryStage.FatherDeath => "核对门内铆痕与窗外机簧。",
            NarrativeStoryStage.FirstVictory => state.InvestigationReviewed ? "循背页的听室印查找验视另册。" : "先在调查桌摊开手记背页。",
            _ => "潮蚀教区的钟楼。"
        };

        private void RenderArrival()
        {
            var state = Progress.State;
            _view.Section("归来记录", string.IsNullOrEmpty(state.LastRunId) ? "灯下还没有上一局的归来记录。" :
                $"{(state.LastRunEndReason == NarrativeRunEndReason.Death.ToString() ? "死亡归来" : state.LastRunEndReason == NarrativeRunEndReason.Victory.ToString() ? "胜利归来" : "调查中断归来")}\n本次入账：神谕残页 {state.LastRunSettledPages}，深潜残渣 {state.LastRunDeepResidue}。\n收录档案 {state.Archives.Count} 份；已知神名 {state.KnownGodNames.Count} 位。",
                new HomeFacilityAction("查看档案", () => Request("archive")), new HomeFacilityAction("查看材料柜", () => Navigate("cabinet")));
        }

        public static string ProstheticName(ProstheticSlot slot) => slot switch
        { ProstheticSlot.Arm => "噬骨之爪 · 手臂", ProstheticSlot.Leg => "趋影之腱 · 腿", _ => "不眠之心 · 心脏" };
        private static string ProstheticDescription(ProstheticSlot slot) => slot switch
        {
            ProstheticSlot.Arm => "Lv1：普攻与冲刺攻击伤害 +15%。\nLv2：C / LB 释放撕裂，前方 110° 扇形，冷却 6 秒；Q 蓄力保留。\nLv3：普攻第三段命中范围扩展为周身回旋。",
            ProstheticSlot.Leg => "Lv1：冲刺冷却 −15%。\nLv2：冲刺额外获得 0.2 秒无敌。\nLv3：保留基础双充能，连续第二次冲刺的回充间隔减半。",
            _ => "Lv1：最大生命 +20%。\nLv2：环境与受击导致的理智损失 −20%；领取和主动赐福费用照常。\nLv3：理智低于 25 时，普攻与冲刺攻击速度 +15%。"
        };
    }
}
