using UnityEngine;
using Whisper.Core;

namespace Whisper.Levels
{
    [RequireComponent(typeof(Health))]
    public sealed class DrownedPortBoss : MonoBehaviour
    {
        private Health _self;
        private bool _trueForm;
        private int _reportedPhase = 1;
        private Whisper.Enemy.BishopP1Attack _phaseOneAttacks;
        private Whisper.Enemy.BishopP2Attack _phaseTwoAttacks;
        private Whisper.Enemy.BishopP3Attack _phaseThreeAttacks;
        public event System.Action<int> PhaseChanged;
        public bool ResourcesPreparing { get; set; }
        public bool IsGazing => _phaseThreeAttacks != null && _phaseThreeAttacks.IsGazing;

        public const float GazeRange = 12f;

        public int Phase => _trueForm ? 3 : _self.Current > _self.Max * 2 / 3 ? 1 : 2;

        public void Initialize(Health target)
        {
            Whisper.Presentation.BishopMovement.TryAttach(this);
            _phaseOneAttacks = Whisper.Enemy.BishopP1Attack.TryAttach(this, target);
            _phaseTwoAttacks = Whisper.Enemy.BishopP2Attack.TryAttach(this, target, prepareResources: false);
            _phaseThreeAttacks = Whisper.Enemy.BishopP3Attack.TryAttach(this, target, prepareResources: false);
        }

        private void Awake()
        {
            _self = GetComponent<Health>();
            Whisper.Presentation.BishopResources.Retain(this);
        }

        public System.Collections.IEnumerator PreparePhase(int phase)
        {
            if (phase == 1) yield return Whisper.Presentation.BishopAttackFrames.Prepare();
            else if (phase == 2) yield return Whisper.Presentation.BishopP2AttackFrames.Prepare();
            else if (phase == 3) yield return Whisper.Presentation.BishopP3AttackFrames.Prepare();
            yield return Whisper.Presentation.BishopMovementFrames.Prepare(phase);
        }

        private void OnDestroy() => Whisper.Presentation.BishopResources.Release(this);

        private void OnEnable()
        {
            _self.DamageResolving += PreserveTrueFormThreshold;
            _self.Damaged += RevealTrueForm;
        }

        private void OnDisable()
        {
            _phaseOneAttacks?.Suspend();
            _phaseTwoAttacks?.Suspend();
            _phaseThreeAttacks?.Suspend();
            _self.DamageResolving -= PreserveTrueFormThreshold;
            _self.Damaged -= RevealTrueForm;
        }

        private void PreserveTrueFormThreshold(DamageRequest request)
        {
            if (_trueForm || request.Prevented) return;
            // Even a lethal burst must reach the one-time transformation before the final fight.
            request.Amount = Mathf.Min(request.Amount, Mathf.Max(0, _self.ExactCurrent - _self.Max / 3f));
        }

        private void RevealTrueForm(int damage)
        {
            if (_self.IsDead) return;
            if (!_trueForm && _self.ExactCurrent <= _self.Max / 3f + .0001f)
            {
                // Latch before healing: health/UI events can re-enter, and phase must never fall back to P2.
                _trueForm = true;
                _self.HealExact(_self.Max * 2f / 3f - _self.ExactCurrent);
            }
            if (Phase <= _reportedPhase) return;
            _reportedPhase = Phase;
            PhaseChanged?.Invoke(_reportedPhase);
        }

        public bool PlayerExposedToGaze() => IsGazing && _phaseThreeAttacks.IsPlayerExposed();

        public void ResumeAfterSanCollapse()
        {
            _phaseOneAttacks?.Suspend();
            _phaseTwoAttacks?.Suspend();
            _phaseThreeAttacks?.Suspend();
        }
    }
}
