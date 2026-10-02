using UnityEngine;
using Whisper.Core;
using Whisper.Blessings;

namespace Whisper.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class EnemyChaser : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Health targetHealth;
        [SerializeField, Min(0f)] private float moveSpeed = 2.25f;
        [SerializeField, Min(0f)] private float stoppingDistance = 0.75f;

        private Rigidbody2D _body;
        private Health _health;
        private BlessingCombatRuntime _targetBlessings;
        public Vector2 Facing { get; private set; } = Vector2.down;
        private Vector2 _knockback;
        private float _staggerUntil;

        public void ReceiveImpact(Vector2 direction, float force, float stagger)
        {
            if (_health == null || _health.IsDead) return;
            _knockback = direction.normalized * force;
            _staggerUntil = Mathf.Max(_staggerUntil, Time.time + stagger);
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _targetBlessings=targetHealth!=null?targetHealth.GetComponent<BlessingCombatRuntime>():null;
        }

        private void FixedUpdate()
        {
            if (!CanPursue())
            {
                _body.linearVelocity = Vector2.zero;
                return;
            }

            var offset = (Vector2)(target.position - transform.position);
            if(offset.sqrMagnitude>.01f) Facing=offset.normalized;
            if (Time.time < _staggerUntil)
            {
                _body.linearVelocity = _knockback;
                _knockback = Vector2.MoveTowards(_knockback, Vector2.zero, 35f * Time.fixedDeltaTime);
                return;
            }
            _body.linearVelocity = offset.magnitude <= stoppingDistance
                ? Vector2.zero
                : offset.normalized * moveSpeed;
        }

        private void OnDisable()
        {
            _staggerUntil = 0; _knockback = Vector2.zero;
            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }

            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        private bool CanPursue()
        {
            return target != null && targetHealth != null && !_health.IsDead && !targetHealth.IsDead &&
                (_targetBlessings==null || !_targetBlessings.IsHidden);
        }
    }
}
