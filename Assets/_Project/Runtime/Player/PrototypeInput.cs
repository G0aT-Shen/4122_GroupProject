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

        public Vector2 Move => _move != null && _move.enabled ? _move.ReadValue<Vector2>() : Vector2.zero;
        public bool AttackPressed => GameplayActive && _attack.WasPressedThisFrame();
        public bool RestartPressed => UiActive && _restart.WasPressedThisFrame();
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
    }
}
