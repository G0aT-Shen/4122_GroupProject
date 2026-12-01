using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Presentation;

namespace Whisper.Player
{
    /// <summary>Name-based override keys also cover runtime-created global actions. Never edits the source asset.</summary>
    public sealed class PlayerBindings : MonoBehaviour
    {
        public static readonly string[] Commands = { "Move/up", "Move/down", "Move/left", "Move/right", "Attack", "Dash", "Skill", "Prosthetic", "Interact", "Mist", "Sacrifice", "Owned", "Archives", "Restart" };
        public static readonly string[] Captions = { "向上移动", "向下移动", "向左移动", "向右移动", "普攻", "冲刺", "蓄力斩", "撕裂", "调查 / 交谈", "破雾", "献祭", "已获赐福", "调查档案", "重新出发" };
        private readonly List<(string key, InputAction action, int index, string path)> _slots = new();
        private InputActionAsset _asset;
        private InputActionRebindingExtensions.RebindingOperation _operation;
        public bool Listening => _operation != null;
        private int _finishedFrame = -2;
        public bool CapturingInput => Listening || Time.frameCount <= _finishedFrame + 1;
        public string Status { get; private set; } = "";
        public event Action Changed;
        public int Revision { get; private set; }
        private float _started;
        private InputAction _disabledAction;
        private bool _restoreEnabled;
        private string Key(string command, bool gamepad) => command + (gamepad ? ".Gamepad" : ".Keyboard");
        public void Initialize(InputActionAsset asset)
        {
            _asset = asset;
            foreach (var command in Commands) foreach (bool pad in new[] { false, true })
            {
                var parts = command.Split('/');
                var action = asset.FindAction("Gameplay/" + parts[0]) ?? asset.FindAction("GlobalCommands/" + parts[0]);
                if (action == null || pad && parts.Length > 1) continue;
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    var binding = action.bindings[i];
                    if (binding.isComposite || (parts.Length > 1 && binding.name != parts[1]) ||
                        !binding.effectivePath.StartsWith(pad ? "<Gamepad>" : "<Keyboard>", StringComparison.OrdinalIgnoreCase)) continue;
                    var key = Key(command, pad);
                    _slots.Add((key, action, i, binding.effectivePath));
                    var saved = PlayerPrefs.GetString(PresentationSettings.Prefix + "Binding." + key, "");
                    if (!string.IsNullOrEmpty(saved)) action.ApplyBindingOverride(i, saved);
                    break;
                }
            }
        }
        private int Slot(string command, bool pad) => _slots.FindIndex(s => s.key == Key(command, pad));
        public string Display(string command, bool pad = false)
        {
            int slot = Slot(command, pad);
            if (slot < 0) return "—";
            var binding = _slots[slot];
            if (pad)
            {
                var path = binding.action.bindings[binding.index].effectivePath.ToLowerInvariant();
                var glyph = path switch
                {
                    "<gamepad>/dpad/left" => "←", "<gamepad>/dpad/right" => "→", "<gamepad>/dpad/up" => "↑", "<gamepad>/dpad/down" => "↓",
                    "<gamepad>/leftshoulder" => "LB", "<gamepad>/rightshoulder" => "RB", "<gamepad>/lefttrigger" => "LT", "<gamepad>/righttrigger" => "RT",
                    "<gamepad>/buttonsouth" => "A", "<gamepad>/buttonwest" => "X", "<gamepad>/buttonnorth" => "Y", _ => null
                };
                if (glyph != null) return glyph;
            }
            return binding.action.GetBindingDisplayString(binding.index);
        }
        public bool CanBind(string command, bool pad) => Slot(command, pad) >= 0;
        public bool TryAssign(string command, bool pad, string path)
        {
            int index = Slot(command, pad);
            if (index < 0 || string.IsNullOrEmpty(path) || !path.StartsWith(pad ? "<Gamepad>/" : "<Keyboard>/", StringComparison.OrdinalIgnoreCase)) return false;
            if (pad && (path.StartsWith("<Gamepad>/leftStick/", StringComparison.OrdinalIgnoreCase) || path.StartsWith("<Gamepad>/rightStick/", StringComparison.OrdinalIgnoreCase)))
            { Status = "摇杆方向保留用于移动与瞄准"; return false; }
            if (path.Equals("<Keyboard>/escape", StringComparison.OrdinalIgnoreCase) || path.Equals("<Gamepad>/start", StringComparison.OrdinalIgnoreCase) ||
                pad && path.Equals("<Gamepad>/buttonEast", StringComparison.OrdinalIgnoreCase)) { Status = "该按键保留用于返回"; return false; }
            foreach (var map in _asset.actionMaps)
            {
                if (map.name == "UI") continue;
                foreach (var action in map.actions) for (int i = 0; i < action.bindings.Count; i++)
                    if (!(action == _slots[index].action && i == _slots[index].index) &&
                        string.Equals(action.bindings[i].effectivePath, path, StringComparison.OrdinalIgnoreCase))
                    { Status = "按键已被占用，请先调整原操作"; return false; }
            }
            var slot = _slots[index];
            slot.action.ApplyBindingOverride(slot.index, path);
            PlayerPrefs.SetString(PresentationSettings.Prefix + "Binding." + slot.key, path); PlayerPrefs.Save();
            Status = "按键已保存"; Revision++; Changed?.Invoke(); return true;
        }
        public void Begin(string command, bool pad)
        {
            Cancel(); int index = Slot(command, pad); if (index < 0) return;
            var slot = _slots[index];
            _disabledAction = slot.action; _restoreEnabled = slot.action.enabled; slot.action.Disable();
            Status = "请按新按键 · Esc / B 取消"; _started = Time.unscaledTime;
            _operation = slot.action.PerformInteractiveRebinding(slot.index).WithExpectedControlType("Button")
                .OnMatchWaitForAnother(.1f)
                .WithControlsHavingToMatchPath(pad ? "<Gamepad>/*" : "<Keyboard>/*")
                .WithControlsExcluding("<Gamepad>/leftStick/*").WithControlsExcluding("<Gamepad>/rightStick/*")
                .WithCancelingThrough("<Keyboard>/escape").WithControlsExcluding("<Mouse>")
                .OnComplete(op => { var path = slot.action.bindings[slot.index].overridePath; slot.action.ApplyBindingOverride(slot.index, slot.path);
                    var previous = PlayerPrefs.GetString(PresentationSettings.Prefix + "Binding." + slot.key, slot.path);
                    slot.action.ApplyBindingOverride(slot.index, previous); Finish();
                    if (!TryAssign(command, pad, path)) Changed?.Invoke(); })
                .OnCancel(op => { Finish(); Status = "已取消"; Changed?.Invoke(); }).Start();
            Changed?.Invoke();
        }
        private void Finish()
        {
            var op = _operation; _operation = null; op?.Dispose(); _finishedFrame = Time.frameCount;
            if (_restoreEnabled) _disabledAction?.Enable();
            _disabledAction = null; _restoreEnabled = false;
        }
        public void Cancel() { if (_operation != null) _operation.Cancel(); }
        private void Update()
        {
            if (Listening && (Time.unscaledTime - _started > 10 || Gamepad.current?.buttonEast.wasPressedThisFrame == true)) Cancel();
        }
        public void ResetDefaults()
        {
            Cancel(); foreach (var slot in _slots) { slot.action.ApplyBindingOverride(slot.index, slot.path); PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "Binding." + slot.key); }
            PlayerPrefs.Save(); Status = "已恢复默认按键"; Revision++; Changed?.Invoke();
        }
        private void OnDisable() => Cancel();
        private void OnDestroy() => Finish();
    }
}
