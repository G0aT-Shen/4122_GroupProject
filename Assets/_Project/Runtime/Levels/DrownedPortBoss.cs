using UnityEngine;
using Whisper.Core;
using Whisper.Blessings;
using Whisper.Player;
using System.Collections.Generic;

namespace Whisper.Levels
{
    [RequireComponent(typeof(Health))]
    public sealed class DrownedPortBoss : MonoBehaviour
    {
        private Health _self, _target;
        private SanTransactions _sanTransactions;
        private LineRenderer _ring;
        private Material _ringMaterial;
        private float _nextAttack, _strikeAt;
        private bool _telegraphing;
        private bool _trueForm;
        private int _reportedPhase = 1;
        private Whisper.Enemy.BishopP1Attack _phaseOneAttacks;
        private Whisper.Enemy.BishopP2Attack _phaseTwoAttacks;
        private Whisper.Enemy.BishopP3Attack _phaseThreeAttacks;
        public event System.Action<int> PhaseChanged;
        private BlessingCombatRuntime _targetBlessings;
        private SanState _targetSan;
        private Vector2 _gazeStart, _gazeEnd;
        private LineRenderer _gaze;
        private readonly List<RaycastHit2D> _gazeObstructions = new();
        private float _nextGaze, _gazeTickAt;
        private int _gazeTicks;
        public bool IsGazing => _phaseThreeAttacks != null && _phaseThreeAttacks.HandlesPhaseThree ? _phaseThreeAttacks.IsGazing : _gazeTicks > 0;

        public const float GazeRange = 12f;

        public int Phase => _trueForm ? 3 : _self.Current > _self.Max * 2 / 3 ? 1 : 2;

        public void Initialize(Health target)
        {
            _target = target;
            _targetBlessings=target!=null?target.GetComponent<BlessingCombatRuntime>():null;
            if (target != null && target.TryGetComponent<SanState>(out var san))
            {
                _targetSan = san;
                _sanTransactions = new SanTransactions(san);
            }

            Whisper.Presentation.BishopMovement.TryAttach(this);
            _phaseOneAttacks = Whisper.Enemy.BishopP1Attack.TryAttach(this, target);
            _phaseTwoAttacks = Whisper.Enemy.BishopP2Attack.TryAttach(this, target);
            _phaseThreeAttacks = Whisper.Enemy.BishopP3Attack.TryAttach(this, target);
        }

        private void Awake()
        {
            _self = GetComponent<Health>();
            var ringObject = new GameObject("Tide attack warning");
            ringObject.transform.SetParent(transform, false);
            _ring = ringObject.AddComponent<LineRenderer>();
            _ring.useWorldSpace = false;
            _ring.loop = true;
            _ring.positionCount = 48;
            _ring.startWidth = .035f;
            _ring.endWidth = .035f;
            _ring.sortingOrder = 1900;
            _ringMaterial = new Material(Shader.Find("Sprites/Default"));
            _ring.material = _ringMaterial;
            _ring.enabled = false;
            _nextAttack = Time.time + 2f;
            var gazeObject = new GameObject("True form gaze - turn away or break line of sight");
            gazeObject.transform.SetParent(transform, false);
            _gaze = gazeObject.AddComponent<LineRenderer>();
            _gaze.useWorldSpace = true; _gaze.positionCount = 2;
            _gaze.startWidth = .055f; _gaze.endWidth = .025f;
            _gaze.sortingOrder = 1901; _gaze.sharedMaterial = _ringMaterial;
            _gaze.startColor = new Color(.61f, .34f, .37f, .55f);
            _gaze.endColor = new Color(.61f, .34f, .37f, .22f);
            _gaze.enabled = false;
        }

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
            StopGaze();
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
                _telegraphing = false;
                _ring.enabled = false;
                _nextAttack = Time.time + 1.2f;
                _nextGaze = Time.time + 2f;
                _self.HealExact(_self.Max * 2f / 3f - _self.ExactCurrent);
            }
            if (Phase <= _reportedPhase) return;
            _reportedPhase = Phase;
            PhaseChanged?.Invoke(_reportedPhase);
        }

        private void Update()
        {
            if (_self.IsDead || _target == null || _target.IsDead) { StopGaze(); return; }
            if (_targetSan != null && _targetSan.Current == 0) { StopGaze(); return; }
            if (Time.timeScale <= 0) return;
            if (_phaseOneAttacks != null && _phaseOneAttacks.HandlesPhaseOne) return;
            if (_phaseTwoAttacks != null && _phaseTwoAttacks.HandlesPhaseTwo) return;
            if (_phaseThreeAttacks != null && _phaseThreeAttacks.HandlesPhaseThree) { StopGaze(); return; }
            if(_targetBlessings!=null && _targetBlessings.IsHidden)
            { StopGaze(); _telegraphing=false; _ring.enabled=false; _nextAttack=Time.time+1; return; }
            UpdateGaze();
            if (_targetSan != null && _targetSan.Current == 0) return;
            if (_telegraphing)
            {
                if (Time.time >= _strikeAt) Strike();
                return;
            }
            if (Time.time < _nextAttack) return;
            _telegraphing = true;
            _strikeAt = Time.time + .8f;
            var radius = Phase == 1 ? 2.1f : Phase == 2 ? 2.5f : 2.9f;
            for (var i = 0; i < _ring.positionCount; i++)
            {
                var angle = i * Mathf.PI * 2f / _ring.positionCount;
                _ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius / transform.localScale.x,
                    Mathf.Sin(angle) * radius / transform.localScale.y, 0));
            }
            _ring.startColor = _ring.endColor = new Color(.93f, .42f, .28f, .9f);
            _ring.enabled = Phase == 2;
        }

        public bool PlayerExposedToGaze()
        {
            if (_phaseThreeAttacks != null && _phaseThreeAttacks.HandlesPhaseThree) return _phaseThreeAttacks.IsPlayerExposed();
            if (_target == null || _target.IsDead || !IsGazing) return false;
            var bodyPoint = (Vector2)_target.transform.position + Vector2.up * .8f;
            if (Whisper.Enemy.BishopP3Attack.DistanceToBeamSquared(bodyPoint, _gazeStart, _gazeEnd) > .4f * .4f) return false;
            var origin = (Vector2)transform.position;
            var delta = (Vector2)_target.transform.position - origin;
            Physics2D.Raycast(origin, delta.normalized, new ContactFilter2D { useTriggers = false }, _gazeObstructions, delta.magnitude);
            foreach (var hit in _gazeObstructions)
                if (hit.collider != null && hit.collider.GetComponentInParent<Health>() == null) return false;
            return true;
        }

        private void UpdateGaze()
        {
            if (!_trueForm || _targetSan == null) return;
            if (IsGazing)
            {

                while (_gazeTicks > 0 && Time.time >= _gazeTickAt)
                {
                    _gazeTicks--;
                    _gazeTickAt += 1f;
                    if (PlayerExposedToGaze()) _targetSan.ApplyEnvironmentLoss(10, SanSource.Anomaly);
                    if (_targetSan.Current == 0) { StopGaze(); return; }
                }
                if (_gazeTicks == 0) StopGaze();
            }
            else if (Time.time >= _nextGaze && Vector2.Distance(transform.position, _target.transform.position) <= GazeRange)
            {
                _gazeTicks = 3;
                _gazeTickAt = Time.time + 1f;
                _nextGaze = Time.time + 8f;
                _gazeStart = (Vector2)transform.position + Vector2.up * 1.4f;
                var aim = (Vector2)_target.transform.position + Vector2.up * .8f;
                _gazeEnd = _gazeStart + (aim - _gazeStart).normalized * GazeRange;
                _gaze.SetPosition(0, _gazeStart);
                _gaze.SetPosition(1, _gazeEnd);
                _gaze.enabled = true;
            }
        }

        private void StopGaze() { _gazeTicks = 0; if (_gaze != null) _gaze.enabled = false; }

        public void ResumeAfterSanCollapse()
        {
            _phaseOneAttacks?.Suspend();
            _phaseTwoAttacks?.Suspend();
            _phaseThreeAttacks?.Suspend();
            StopGaze(); _telegraphing = false; _ring.enabled = false;
            _nextAttack = Time.time + 1.2f; _nextGaze = Time.time + 2f;
        }

        private void Strike()
        {
            _telegraphing = false;
            _ring.enabled = false;
            var radius = Phase == 1 ? 2.1f : Phase == 2 ? 2.5f : 2.9f;
            if (Vector2.Distance(transform.position, _target.transform.position) <= radius)
            {
                var before=_target.ExactCurrent;
                if (_target.TryApplyDamage(Phase == 3 ? 3 : 2) && _target.ExactCurrent<before) _sanTransactions?.EnemyHit(true);
            }
            _nextAttack = Time.time + (Phase == 1 ? 3.2f : Phase == 2 ? 2.6f : 2f);
        }

        private void OnDestroy()
        {
            if (_ringMaterial != null) Destroy(_ringMaterial);
        }
    }
}
