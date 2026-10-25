using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    /// <summary>Explicit new/load/delete actions; switching always reloads the scene, never mixes ledgers.</summary>
    public sealed class SaveManagementController : MonoBehaviour
    {
        private CampaignNarrativeBridge _bridge;
        private SaveSlotStore _store;
        private HomeCanvasPanel _view;
        private int _openedFrame, _lastFrame = -1;
        private bool _released, _stickHeld, _confirmation, _switching;
        private string _message;
        public bool IsOpen => _view != null && _view.IsOpen;
        public HomeCanvasPanel View => _view;
        public event Action MenuChanged;

        public static SaveManagementController Install(CampaignNarrativeBridge bridge)
        {
            var root = new GameObject("Save Management Canvas", typeof(RectTransform));
            root.transform.SetParent(bridge.transform, false);
            var controller = root.AddComponent<SaveManagementController>();
            controller._bridge = bridge;
            controller._view = root.AddComponent<HomeCanvasPanel>();
            controller._view.Initialize(controller.Close, 650);
            controller._view.SetCloseLabel("Esc  /  返回");
            return controller;
        }

        public void Open()
        {
            if (!_bridge.InHome || _switching) return;
            // A test/debug profile without its own slot root must not operate on real player saves.
            if (NarrativeRuntimeOptions.ProfilePathOverride != null && NarrativeRuntimeOptions.SaveRootOverride == null)
            { _bridge.Campaign.ShowNotice("当前为隔离测试档案，存档管理未连接玩家存档。", 4); return; }
            _store = new SaveSlotStore(SaveSlotStore.DefaultRoot);
            _message = "";
            Render(); MenuChanged?.Invoke();
        }

        public void Close()
        {
            if (!IsOpen || _switching) return;
            if (_confirmation) { Render(); return; }
            _view.Close();
            _bridge.Campaign.ConsumePresentationInput();
            _bridge.Campaign.StartMenu?.ReturnToMain();
            MenuChanged?.Invoke();
        }

        private void Begin(string title)
        {
            _view.Begin(title, "永久进度自动保存。切换存档后回到开始界面，从“家”重新出发。", _message, false);
            _openedFrame = Time.frameCount; _released = false; _stickHeld = true;
            _bridge.Campaign.ConsumePresentationInput();
        }

        private void Render()
        {
            _confirmation = false;
            Begin("存档管理");
            _view.Section("新的调查", "建立独立存档，从头开始。已有存档保留。",
                new HomeFacilityAction("新建存档", () => Command(ConfirmNew)));
            try
            {
                var active = _store.ActiveId;
                foreach (var slot in _store.List())
                {
                    var captured = slot;
                    var state = slot.Progress;
                    var text = $"归来 {state.SettledRunIds.Count} 次 · 档案 {state.Archives.Count} 份 · 神谕残页 {state.OraclePages} · 深潜残渣 {state.DeepResidue}";
                    if (!string.IsNullOrEmpty(slot.Warning)) text += "\n" + slot.Warning;
                    _view.Section(slot.Name + (slot.Id == active ? " · 当前" : ""), text,
                        new HomeFacilityAction(slot.Id == active ? "正在使用" : "载入存档", () => Command(() => ConfirmLoad(captured)), slot.Id != active && slot.CanLoad),
                        new HomeFacilityAction("删除存档", () => Command(() => ConfirmDelete(captured)), slot.Id != active));
                }
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            { _view.Section("暂时无法读取存档列表", e.Message); }
        }

        private void ConfirmNew()
        {
            _confirmation = true; Begin("从头开始");
            _view.Section("新建独立存档", "当前进度会保留在原存档中。新存档没有已解锁的义体、祈愿或调查进度。",
                new HomeFacilityAction("取消", () => Command(Render)), new HomeFacilityAction("创建并开始", () => Command(() =>
                {
                    if (!_store.TryCreate("新的调查 " + DateTime.Now.ToString("MM-dd HH:mm"), out var slot, out _message)) { Render(); return; }
                    Switch(slot.Id);
                })));
        }

        private void ConfirmLoad(SaveSlotInfo slot)
        {
            _confirmation = true; Begin("切换存档");
            _view.Section(slot.Name, "将回到此存档的“家”。当前存档的永久进度会保留。",
                new HomeFacilityAction("取消", () => Command(Render)), new HomeFacilityAction("确认载入", () => Command(() => Switch(slot.Id))));
        }

        private void ConfirmDelete(SaveSlotInfo slot)
        {
            _confirmation = true; Begin("删除存档");
            _view.Section(slot.Name, "确定将此存档从存档列表中移除？正在使用的存档不能删除。",
                new HomeFacilityAction("取消", () => Command(Render)), new HomeFacilityAction("确认删除", () => Command(() =>
                {
                    _message = _store.TryDelete(slot.Id, out var error) ? "存档已移除。" : error;
                    Render();
                })));
        }

        private void Switch(string id)
        {
            var previous = _store.ActiveId;
            var previousOverride = NarrativeRuntimeOptions.ProfilePathOverride;
            if (!_store.TryActivate(id, out _message)) { Render(); return; }
            _switching = true;
            try
            {
                NarrativeRuntimeOptions.ProfilePathOverride = NarrativeRuntimeOptions.SaveRootOverride != null ? _store.ProgressPath(id) : null;
                _bridge.Campaign.Soundscape?.EndStoryDialogue();
                Time.timeScale = 1;
                SceneManager.LoadScene(_bridge.gameObject.scene.path);
            }
            catch (Exception e)
            {
                _store.TryActivate(previous, out _);
                NarrativeRuntimeOptions.ProfilePathOverride = previousOverride;
                _message = "未能载入存档：" + e.Message; _switching = false; Render(); MenuChanged?.Invoke();
            }
        }

        private void Command(Action action)
        {
            if (!IsOpen || !_released || Time.frameCount <= _openedFrame || _lastFrame == Time.frameCount || _switching) return;
            _lastFrame = Time.frameCount;
            _bridge.Campaign.ConsumePresentationInput(); action();
        }

        private void Update()
        {
            if (!IsOpen) return;
            var keyboard = Keyboard.current; var pad = Gamepad.current;
            var held = (keyboard?.enterKey.isPressed ?? false) || (keyboard?.eKey.isPressed ?? false) ||
                (keyboard?.numpadEnterKey.isPressed ?? false) || (pad?.buttonSouth.isPressed ?? false) || (Mouse.current?.leftButton.isPressed ?? false);
            if (!held && Time.frameCount > _openedFrame) _released = true;
            // The title HUD consumes campaign input; this topmost modal owns its input independently.
            HandleInput(keyboard);
        }

        public void HandleInput(Keyboard keyboard)
        {
            if (!IsOpen) return;
            var pad = Gamepad.current;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false)) { Close(); return; }
            var direction = 0;
            if ((keyboard?.upArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false)) direction = -1;
            if ((keyboard?.downArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false)) direction = 1;
            var axis = pad?.leftStick.y.ReadValue() ?? 0;
            if (Mathf.Abs(axis) < .3f) _stickHeld = false;
            else if (Mathf.Abs(axis) > .6f && !_stickHeld) { direction = axis > 0 ? -1 : 1; _stickHeld = true; }
            if (direction != 0) _view.MoveFocus(direction);
            if ((keyboard?.enterKey.wasPressedThisFrame ?? false) || (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false))
                _view.SubmitFocused();
            var scroll = pad?.rightStick.y.ReadValue() ?? 0;
            if (Mathf.Abs(scroll) > .2f) _view.ScrollBy(-scroll * 500 * Time.unscaledDeltaTime);
            _bridge.Campaign.ConsumePresentationInput();
        }
    }
}
