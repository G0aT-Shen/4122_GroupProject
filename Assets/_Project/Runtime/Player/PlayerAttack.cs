using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Whisper.Core;

namespace Whisper.Player
{
    [RequireComponent(typeof(Health), typeof(PlayerController))]
    public sealed class PlayerAttack : MonoBehaviour
    {
        [SerializeField, Min(1)] private int damage = 2;
        [SerializeField, Min(0f)] private float cooldown = 0.4f;
        [SerializeField, Min(0f)] private float attackDistance = 0.85f;
        [SerializeField, Min(0.05f)] private float attackRadius = 0.65f;
        [SerializeField] private LayerMask enemyLayers;

        private readonly HashSet<Health> _hitTargets = new();
        private PlayerController _controller;
        private Health _health;
        private AttackCooldown _attackCooldown;
        private bool _controlsEnabled = true;

        public Vector2 LastAttackCenter { get; private set; }

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _attackCooldown = new AttackCooldown(cooldown);
        }

        private void Update()
        {
            if (!CanAttack() || !AttackPressed())
            {
                return;
            }

            TryAttack(Time.time);
        }

        public bool TryAttack(float now)
        {
            if (!CanAttack() || !_attackCooldown.TryConsume(now))
            {
                return false;
            }

            var facing = _controller.Facing.sqrMagnitude > 0.0001f
                ? _controller.Facing.normalized
                : Vector2.right;
            LastAttackCenter = (Vector2)transform.position + facing * attackDistance;

            _hitTargets.Clear();
            var hits = Physics2D.OverlapCircleAll(LastAttackCenter, attackRadius, enemyLayers);
            foreach (var hit in hits)
            {
                var target = hit.GetComponentInParent<Health>();
                if (target == null || target == _health || !_hitTargets.Add(target))
                {
                    continue;
                }

                target.ApplyDamage(damage);
            }

            return true;
        }

        public void SetControlsEnabled(bool enabled)
        {
            _controlsEnabled = enabled;
        }

        private bool CanAttack()
        {
            return _controlsEnabled && _health != null && !_health.IsDead;
        }

        private static bool AttackPressed()
        {
            var mousePressed = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            var keyboardPressed = Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame;
            return mousePressed || keyboardPressed;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.949f, 0.784f, 0.475f, 0.8f);
            Gizmos.DrawWireSphere(LastAttackCenter, attackRadius);
        }
    }
}
