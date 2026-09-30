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
        private SanTransactions _sanTransactions;
        private bool _elite;

        public void SetElite(bool elite) => _elite = elite;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _gate = new DamageIntervalGate(damageInterval);
            if (targetHealth != null && targetHealth.TryGetComponent<SanState>(out var san))
                _sanTransactions = new SanTransactions(san);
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

            if (targetHealth.TryApplyDamage(damage)) _sanTransactions?.EnemyHit(_elite);
        }
    }
}
