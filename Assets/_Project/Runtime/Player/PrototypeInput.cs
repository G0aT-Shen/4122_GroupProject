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
        private InputAction _move;
        private InputAction _attack;
        private InputAction _restart;
        private InputAction _dash, _skill, _prosthetic, _aimPointer, _aimStick;
        private Camera _camera;

        private int _suppressedFrame = -1;
        private bool AcceptGameplay => GameplayActive && _suppressedFrame != Time.frameCount;
        public void SuppressGameplayThisFrame() => _suppressedFrame = Time.frameCount;
        public Vector2 Move => AcceptGameplay && _move != null && _move.enabled ? _move.ReadValue<Vector2>() : Vector2.zero;
        // UI Toolkit pointer events do not consume InputAction presses automatically.
        public bool PointerBlocked { get; set; }
        public bool AttackPressed => AcceptGameplay && _attack.WasPressedThisFrame() &&
            !(_attack.activeControl?.device is Mouse && PointerBlocked);
        public bool AttackHeld => AcceptGameplay && _attack.IsPressed() &&
            !(_attack.activeControl?.device is Mouse && PointerBlocked);
        public bool RestartPressed => UiActive && _restart.WasPressedThisFrame();
        public bool DashPressed => AcceptGameplay && _dash != null && _dash.WasPressedThisFrame();
        public bool SkillPressed => AcceptGameplay && _skill != null && _skill.WasPressedThisFrame();
        public bool SkillHeld => AcceptGameplay && _skill != null && _skill.IsPressed();
        public bool SkillReleased => AcceptGameplay && _skill != null && _skill.WasReleasedThisFrame();
        public bool ProstheticPressed => AcceptGameplay && _prosthetic != null && _prosthetic.WasPressedThisFrame();
        public bool GameplayActive => _gameplay != null && _gameplay.enabled;
        public bool UiActive => _ui != null && _ui.enabled;

        private void Awake()
        {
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
            _restart = _ui.FindAction("Restart", true);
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
            _camera = Camera.main;
        }

        private void OnEnable()
        {
            _gameplay?.Enable();
        }

        private void OnDisable()
        {
            _gameplay?.Disable();
            _ui?.Disable();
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

        public Vector2 AimDirection(Vector2 origin, Vector2 fallback)
        {
            if (!GameplayActive) return fallback;
            var stick = _aimStick != null ? _aimStick.ReadValue<Vector2>() : Vector2.zero;
            if (stick.sqrMagnitude > .16f) return stick.normalized;
            // Keyboard attacks follow movement; mouse attacks aim at the pointer.
            if (_attack.activeControl?.device is Mouse && _aimPointer != null)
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
