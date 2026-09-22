using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Core;

namespace Whisper.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 5f;

        private Rigidbody2D _body;
        private Health _health;
        private Vector2 _moveInput;
        private bool _controlsEnabled = true;

        public Vector2 Facing { get; private set; } = Vector2.right;
        public float MoveSpeed => moveSpeed;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
        }

        private void Update()
        {
            _moveInput = ReadMovement();
            if (_moveInput.sqrMagnitude > 0.0001f)
            {
                Facing = _moveInput.normalized;
            }
        }

        private void FixedUpdate()
        {
            _body.linearVelocity = CanMove() ? _moveInput * moveSpeed : Vector2.zero;
        }

        private void OnDisable()
        {
            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        public void SetControlsEnabled(bool enabled)
        {
            _controlsEnabled = enabled;
            if (!enabled)
            {
                _moveInput = Vector2.zero;
            }
        }

        private bool CanMove()
        {
            return _controlsEnabled && _health != null && !_health.IsDead;
        }

        private Vector2 ReadMovement()
        {
            if (!CanMove() || Keyboard.current == null)
            {
                return Vector2.zero;
            }

            var keyboard = Keyboard.current;
            var horizontal = ReadAxis(
                keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed,
                keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed);
            var vertical = ReadAxis(
                keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed,
                keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed);

            return MovementMath.Normalize(new Vector2(horizontal, vertical));
        }

        private static float ReadAxis(bool negative, bool positive)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }
    }
}
