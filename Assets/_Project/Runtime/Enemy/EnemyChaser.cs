using UnityEngine;
using Whisper.Core;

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

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
        }

        private void FixedUpdate()
        {
            if (!CanPursue())
            {
                _body.linearVelocity = Vector2.zero;
                return;
            }

            var offset = (Vector2)(target.position - transform.position);
            _body.linearVelocity = offset.magnitude <= stoppingDistance
                ? Vector2.zero
                : offset.normalized * moveSpeed;
        }

        private void OnDisable()
        {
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
            return target != null && targetHealth != null && !_health.IsDead && !targetHealth.IsDead;
        }
    }
}
