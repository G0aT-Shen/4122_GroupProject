using UnityEngine;
using UnityEngine.InputSystem;

namespace Whisper.Player
{
    public sealed class PrototypeInput : MonoBehaviour
    {
        [SerializeField] private InputActionAsset actions;

        private InputActionAsset _runtimeActions;
        private InputActionMap _gameplay;
        private InputActionMap _ui;
        private InputActionMap _global;
        private InputAction _move;
        private InputAction _attack;
        private InputAction _restart;
        private InputAction _interact, _pause, _archives, _mist, _sacrifice, _owned;
        private InputAction _dash, _skill, _prosthetic, _aimPointer, _aimStick;
        private Camera _camera;
        public bool UsesGamepad { get; private set; }
        public PlayerBindings Bindings { get; private set; }
        private readonly System.Collections.Generic.Dictionary<string, string> _hintCache = new();
        private int _hintRevision = -1;
        private bool _hintPad;
        public string PresentHint(string text)
        {
            if (string.IsNullOrEmpty(text) || Bindings == null) return text;
            if (_hintRevision != Bindings.Revision || _hintPad != UsesGamepad)
            { _hintRevision = Bindings.Revision; _hintPad = UsesGamepad; _hintCache.Clear(); }
            if (_hintCache.TryGetValue(text, out var hint)) return hint;
            var interact = Bindings.Display("Interact", UsesGamepad);
            hint = text.Replace("E ·", interact + " ·").Replace("按 E", "按 " + interact)
                .Replace("R ·", Bindings.Display("Restart", false) + " ·");
            if (_hintCache.Count > 128) _hintCache.Clear();
            return _hintCache[text] = hint;
        }

        private int _suppressedFrame = -1;
        private bool AcceptGameplay => GameplayActive && Bindings?.CapturingInput != true && _suppressedFrame != Time.frameCount;
        public void SuppressGameplayThisFrame() => _suppressedFrame = Time.frameCount;
        public Vector2 Move => AcceptGameplay && _move != null && _move.enabled ? _move.ReadValue<Vector2>() : Vector2.zero;
        // UI Toolkit pointer events do not consume InputAction presses automatically.
        public bool PointerBlocked { get; set; }
        public bool AttackPressed => AcceptGameplay && _attack.WasPressedThisFrame() &&
            !(_attack.activeControl?.device is Mouse && PointerBlocked);
        public bool AttackHeld => AcceptGameplay && _attack.IsPressed() &&
            !(_attack.activeControl?.device is Mouse && PointerBlocked);
        public bool RestartPressed => GlobalPressed(_restart);
        public bool InteractPressed => GlobalPressed(_interact);
        public bool PausePressed => GlobalPressed(_pause);
        public bool ArchivesPressed => GlobalPressed(_archives);
        public bool MistPressed => GlobalPressed(_mist);
        public bool SacrificePressed => GlobalPressed(_sacrifice);
        public bool OwnedPressed => GlobalPressed(_owned);
        public bool DashPressed => AcceptGameplay && _dash != null && _dash.WasPressedThisFrame();
        public bool SkillPressed => AcceptGameplay && _skill != null && _skill.WasPressedThisFrame();
        public bool SkillHeld => AcceptGameplay && _skill != null && _skill.IsPressed();
        public bool SkillReleased => AcceptGameplay && _skill != null && _skill.WasReleasedThisFrame();
        public bool ProstheticPressed => AcceptGameplay && _prosthetic != null && _prosthetic.WasPressedThisFrame();
        public bool GameplayActive => _gameplay != null && _gameplay.enabled;
        public bool UiActive => _ui != null && _ui.enabled;

        private void Awake()
        {
            if (_runtimeActions != null) return;
            if (actions == null)
            {
                Debug.LogError("PrototypeInput requires a WhisperActions asset.", this);
                enabled = false;
                return;
            }

            _runtimeActions = Instantiate(actions);
            _gameplay = _runtimeActions.FindActionMap("Gameplay", true);
            _ui = _runtimeActions.FindActionMap("UI", true);
            _move = _gameplay.FindAction("Move", true);
            _attack = _gameplay.FindAction("Attack", true);
            // These commands remain available while either gameplay or a modal owns the active map.
            // The campaign/presenter decides whether a command is legal and consumes it for that frame.
            _global = new InputActionMap("GlobalCommands");
            _runtimeActions.AddActionMap(_global);
            _restart = GlobalButton("Restart", "r");
            _interact = GlobalButton("Interact", "e", "buttonWest");
            _pause = GlobalButton("Pause", "escape", "start");
            _archives = GlobalButton("Archives", "tab", "select");
            _mist = GlobalButton("Mist", "z", "dpad/left");
            _sacrifice = GlobalButton("Sacrifice", "x", "dpad/right");
            _owned = GlobalButton("Owned", "i", "dpad/up");
            _dash = _gameplay.FindAction("Dash");
            _skill = _gameplay.FindAction("Skill");
            // Q remains the approved charge. Free LB for the separately unlocked prosthetic action.
            if (_skill != null)
                for (var i = 0; i < _skill.bindings.Count; i++)
                    if (string.Equals(_skill.bindings[i].effectivePath, "<Gamepad>/leftShoulder", System.StringComparison.OrdinalIgnoreCase))
                        _skill.ApplyBindingOverride(i, "<Gamepad>/leftTrigger");
            _prosthetic = _gameplay.FindAction("Prosthetic");
            if (_prosthetic == null)
            {
                _prosthetic = _gameplay.AddAction("Prosthetic", InputActionType.Button, "<Keyboard>/c");
                _prosthetic.AddBinding("<Gamepad>/leftShoulder");
            }
            _aimPointer = _gameplay.FindAction("AimPointer");
            _aimStick = _gameplay.FindAction("AimStick");
            Bindings = gameObject.AddComponent<PlayerBindings>();
            Bindings.Initialize(_runtimeActions);
            foreach (var action in _gameplay.actions) action.performed += TrackInputDevice;
            foreach (var action in _global.actions) action.performed += TrackInputDevice;
            _camera = Camera.main;
        }

        private void OnEnable()
        {
            _global?.Enable();
            _gameplay?.Enable();
        }

        private void OnDisable()
        {
            _gameplay?.Disable();
            _ui?.Disable();
            _global?.Disable();
        }

        private void OnDestroy()
        {
            if (_runtimeActions == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(_runtimeActions);
            }
            else
            {
                DestroyImmediate(_runtimeActions);
            }
        }

        public void SwitchToUi()
        {
            _gameplay?.Disable();
            _ui?.Enable();
        }

        public void SwitchToGameplay()
        {
            _ui?.Disable();
            _gameplay?.Enable();
        }

        private InputAction GlobalButton(string name, string keyboard, string gamepad = null)
        {
            var action = _global.AddAction(name, InputActionType.Button, "<Keyboard>/" + keyboard);
            if (!string.IsNullOrEmpty(gamepad)) action.AddBinding("<Gamepad>/" + gamepad);
            return action;
        }

        private bool GlobalPressed(InputAction action) => Bindings?.CapturingInput != true && isActiveAndEnabled && action != null && action.enabled && action.WasPressedThisFrame();

        private void TrackInputDevice(InputAction.CallbackContext context)
        {
            if ((context.action == _aimStick && context.ReadValue<Vector2>().sqrMagnitude <= .16f) ||
                (context.action == _move && context.ReadValue<Vector2>().sqrMagnitude <= .01f)) return;
            UsesGamepad = context.control?.device is Gamepad;
        }

        public Vector2 AimDirection(Vector2 origin, Vector2 fallback, bool useCursor = false)
        {
            if (!GameplayActive) return fallback;
            if (!UsesGamepad && useCursor) return CursorDirection(origin, fallback);
            var stick = UsesGamepad && _aimStick != null ? _aimStick.ReadValue<Vector2>() : Vector2.zero;
            if (stick.sqrMagnitude > .16f) return stick.normalized;
            return fallback;
        }

        public Vector2 CursorDirection(Vector2 origin, Vector2 fallback)
        {
            if (GameplayActive && _aimPointer != null)
            {
                if (_camera == null) _camera = Camera.main;
                if (_camera != null)
                {
                    var point = _aimPointer.ReadValue<Vector2>();
                    var world = (Vector2)_camera.ScreenToWorldPoint(new Vector3(point.x,point.y,-_camera.transform.position.z));
                    var direction = world - origin;
                    if (direction.sqrMagnitude > .01f) return direction.normalized;
                }
            }
            return fallback;
        }
    }
}
