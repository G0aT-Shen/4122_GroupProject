using UnityEngine;
using Whisper.Core;

namespace Whisper.Player
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(PrototypeInput))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 5f;

        private Rigidbody2D _body;
        private Health _health;
        private PrototypeInput _input;
        private Vector2 _moveInput;
        private bool _controlsEnabled = true;

        public Vector2 Facing { get; private set; } = Vector2.right;
        public float MoveSpeed => moveSpeed;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _input = GetComponent<PrototypeInput>();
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
            if (!CanMove())
            {
                return Vector2.zero;
            }

            return MovementMath.Normalize(_input.Move);
        }
    }
}
