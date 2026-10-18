using UnityEngine;
using Whisper.Core;
using Whisper.Blessings;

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
        private BlessingCombatRuntime _targetBlessings;

        public int Phase => _trueForm ? 3 : _self.Current > _self.Max * 2 / 3 ? 1 : 2;

        public void Initialize(Health target)
        {
            _target = target;
            _targetBlessings=target!=null?target.GetComponent<BlessingCombatRuntime>():null;
            if (target != null && target.TryGetComponent<SanState>(out var san))
                _sanTransactions = new SanTransactions(san);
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
        }

        private void OnEnable()
        {
            _self.DamageResolving += PreserveTrueFormThreshold;
            _self.Damaged += RevealTrueForm;
        }

        private void OnDisable()
        {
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
            if (_trueForm || _self.IsDead || _self.ExactCurrent > _self.Max / 3f + .0001f) return;
            // Latch before healing: health/UI events can re-enter, and phase must never fall back to P2.
            _trueForm = true;
            _telegraphing = false;
            _ring.enabled = false;
            _nextAttack = Time.time + 1.2f;
            _self.HealExact(_self.Max * 2f / 3f - _self.ExactCurrent);
        }

        private void Update()
        {
            if (_self.IsDead || _target == null || _target.IsDead) return;
            if(_targetBlessings!=null && _targetBlessings.IsHidden)
            { _telegraphing=false; _ring.enabled=false; _nextAttack=Time.time+1; return; }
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
            _ring.enabled = true;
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
