using UnityEngine;
using Whisper.Core;
using Whisper.Blessings;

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
        private BlessingCombatRuntime _targetBlessings;
        private BishopP1Attack _bossAttackOwner;
        private BishopP2Attack _bossPhaseTwoAttackOwner;
        private BishopP3Attack _bossPhaseThreeAttackOwner;
        public void SetBossAttackOwner(BishopP1Attack owner) => _bossAttackOwner = owner;
        public void SetBossPhaseTwoAttackOwner(BishopP2Attack owner) => _bossPhaseTwoAttackOwner = owner;
        public void SetBossPhaseThreeAttackOwner(BishopP3Attack owner) => _bossPhaseThreeAttackOwner = owner;

        public void SetElite(bool elite) => _elite = elite;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _targetBlessings=targetHealth!=null?targetHealth.GetComponent<BlessingCombatRuntime>():null;
            _gate = new DamageIntervalGate(damageInterval);
            if (targetHealth != null && targetHealth.TryGetComponent<SanState>(out var san))
                _sanTransactions = new SanTransactions(san);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (!isActiveAndEnabled || _health.IsDead || targetHealth == null || targetHealth.IsDead || targetHealth.IsInvulnerable ||
                (_bossAttackOwner != null && _bossAttackOwner.HandlesPhaseOne) ||
                (_bossPhaseTwoAttackOwner != null && _bossPhaseTwoAttackOwner.HandlesPhaseTwo) ||
                (_bossPhaseThreeAttackOwner != null && _bossPhaseThreeAttackOwner.HandlesPhaseThree))
            {
                return;
            }
            if(_targetBlessings!=null && _targetBlessings.IsHidden) return;

            if (collision.gameObject != targetHealth.gameObject || !_gate.TryPass(Time.time))
            {
                return;
            }

            var before=targetHealth.ExactCurrent;
            if (targetHealth.TryApplyDamage(damage, _health, DamageKind.Direct, FatalAttack.Contact) && targetHealth.ExactCurrent<before) _sanTransactions?.EnemyHit(_elite);
        }
    }
}
