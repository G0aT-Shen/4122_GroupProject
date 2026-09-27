using UnityEngine;
using Whisper.Core;

namespace Whisper.Enemy
{
    [RequireComponent(typeof(Health))]
    public sealed class ContactDamage : MonoBehaviour
    {
        [SerializeField] private Health targetHealth;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField, Min(0f)] private float damageInterval = 0.75f;

        private Health _health;
        private DamageIntervalGate _gate;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _gate = new DamageIntervalGate(damageInterval);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!isActiveAndEnabled || _health.IsDead || targetHealth == null || targetHealth.IsDead || targetHealth.IsInvulnerable)
            {
                return;
            }

            if (collision.gameObject != targetHealth.gameObject || !_gate.TryPass(Time.time))
            {
                return;
            }

            targetHealth.ApplyDamage(damage);
        }
    }
}
