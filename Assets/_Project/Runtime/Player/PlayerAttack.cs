using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Presentation;
using Whisper.Blessings;

namespace Whisper.Player
{
    [RequireComponent(typeof(Health), typeof(PlayerController), typeof(PrototypeInput))]
    public sealed class PlayerAttack : MonoBehaviour
    {
        public event Action Attacked;
        public event Action AttackEnded;
        public event Action ActiveWindowOpened;
        public event Action ChargeStarted;
        public event Action<Health, Vector2, int> HitConfirmed;
        public event Action<Health, Vector2, float> DamageConfirmed;
        [SerializeField] private CombatProfile profile;
        [SerializeField] private LayerMask enemyLayers;
        private CombatProfile _runtimeProfile;
        private readonly HashSet<Health> _hitTargets = new();
        private readonly List<Collider2D> _overlaps = new(32);
        private readonly List<RaycastHit2D> _obstructions = new(16);
        private PlayerController _controller;
        private Health _health;
        private PrototypeInput _input;
        private BlessingCombatRuntime _blessings;
        public void SetBlessingRuntime(BlessingCombatRuntime runtime) => _blessings=runtime;
        private float _elapsed, _bufferUntil = -1, _finishedAt = -100, _skillReadyAt, _pauseUntil;
        private bool _controlsEnabled = true, _activeOpened;
        private int _lastStep = -1;
        private float _chargeElapsed;
        private CombatMove _chargedMove;

        public CombatProfile Profile => profile != null ? profile : _runtimeProfile;
        public bool IsAttacking { get; private set; }
        public bool IsSkill { get; private set; }
        public bool IsCharging { get; private set; }
        public float ChargeProgress => IsCharging ? Mathf.Clamp01(_chargeElapsed / Mathf.Max(.1f, Profile.chargeDuration)) : ReleasedCharge;
        public float ReleasedCharge { get; private set; }
        public int ComboIndex { get; private set; }
        public CombatMove CurrentMove => IsSkill ? _chargedMove ?? Profile.skill : Profile.combo[ComboIndex];
        public Vector2 AttackDirection { get; private set; } = Vector2.right;
        public Vector2 LastAttackCenter { get; private set; }
        public float SkillCooldownRemaining => Mathf.Max(0, _skillReadyAt - Time.time);
        public bool CanDashCancel => !IsAttacking || IsCharging || _elapsed >= CurrentMove.windup + CurrentMove.active;
        public string Phase => !IsAttacking ? "READY" : IsCharging ? "CHARGE" : _elapsed < CurrentMove.windup ? "WINDUP" :
            _elapsed < CurrentMove.windup + CurrentMove.active ? "STRIKE" : "RECOVERY";
        public float MovementMultiplier => IsCharging ? Profile.chargeMoveMultiplier : IsAttacking ? Profile.attackMoveMultiplier : 1f;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _input = GetComponent<PrototypeInput>();
            if (profile == null) _runtimeProfile = ScriptableObject.CreateInstance<CombatProfile>();
            if (enemyLayers.value == 0) enemyLayers = LayerMask.GetMask("Enemy");
        }
        private void OnEnable() { _health = GetComponent<Health>(); _health.Damaged += OnDamaged; }
        private void OnDisable() { if (_health != null) _health.Damaged -= OnDamaged; CancelAttack(); }
        private void OnDestroy() { if (_runtimeProfile != null) Destroy(_runtimeProfile); }
        private void OnDamaged(int amount) { CancelAttack(); }

        private bool CanAct() => isActiveAndEnabled && _controlsEnabled && _health != null && !_health.IsDead &&
            _input.GameplayActive && !_controller.IsDashing && !_controller.IsStunned;

        private void Update()
        {
            if (!CanAct()) { if (IsAttacking) CancelAttack(); return; }
            if (_input.SkillPressed) BeginSkillCharge();
            else if (_input.AttackPressed) TryAttack(Time.time);
            if (IsCharging)
            {
                _chargeElapsed += Time.deltaTime;
                if (_input.SkillReleased || _chargeElapsed >= Profile.chargeDuration) ReleaseSkillCharge();
                return;
            }
            if (!IsAttacking || Time.unscaledTime < _pauseUntil) return;
            var move = CurrentMove;
            var previous = _elapsed;
            _elapsed += Time.deltaTime;
            // A slow frame that crosses the entire active window still resolves one sample.
            if (previous < move.windup + move.active && _elapsed >= move.windup)
            {
                if (!_activeOpened) { _activeOpened = true; ActiveWindowOpened?.Invoke(); }
                ResolveHits(move);
            }
            // A queued strike flows out of recovery a little early; the active
            // window and its animation still finish before the next move starts.
            bool queued = !IsSkill && ComboIndex < Profile.combo.Length - 1 && Time.time <= _bufferUntil;
            float finishAt = move.Duration - (queued ? Mathf.Min(.07f, move.recovery * .35f) : 0f);
            if (!IsAttacking || _elapsed < finishAt) return;
            bool next = !IsSkill && ComboIndex < Profile.combo.Length - 1 && Time.time <= _bufferUntil;
            int nextStep = ComboIndex + 1;
            _lastStep = IsSkill ? -1 : ComboIndex;
            _finishedAt = Time.time;
            IsAttacking = false; IsSkill = false; _bufferUntil = -1;
            AttackEnded?.Invoke();
            if (next && CanAct()) StartAttack(nextStep, false);
        }

        public bool TryAttack(float now)
        {
            if (!CanAct()) return false;
            if (IsAttacking)
            {
                if (IsSkill || ComboIndex >= Profile.combo.Length - 1 || _elapsed < .04f) return false;
                // Keep an early press through the remaining animation instead
                // of dropping it before recovery begins.
                _bufferUntil = now + Mathf.Max(Profile.inputBuffer, CurrentMove.Duration - _elapsed + .08f);
                return true;
            }
            int next = now - _finishedAt <= Profile.comboGrace && _lastStep >= 0 &&
                _lastStep < Profile.combo.Length - 1 ? _lastStep + 1 : 0;
            StartAttack(next, false);
            return true;
        }

        public bool TrySkill()
        {
            if (!CanAct() || IsAttacking || SkillCooldownRemaining > 0) return false;
            StartSkill(0, false);
            return true;
        }

        public bool BeginSkillCharge()
        {
            if (!CanAct() || IsAttacking || SkillCooldownRemaining > 0) return false;
            IsAttacking = true; IsSkill = true; IsCharging = true; ComboIndex = 2;
            _chargedMove = null; _chargeElapsed = 0; ReleasedCharge = 0;
            _bufferUntil = -1; _hitTargets.Clear();
            LockDirection();
            ChargeStarted?.Invoke();
            return true;
        }

        public bool ReleaseSkillCharge()
        {
            if (!IsCharging) return false;
            if (!CanAct()) { CancelAttack(); return false; }
            StartSkill(ChargeProgress, true);
            return true;
        }

        private void StartSkill(float charge, bool keepDirection)
        {
            ReleasedCharge = Mathf.Clamp01(charge);
            var baseMove = Profile.skill;
            _chargedMove = new CombatMove {
                label=baseMove.label, damage=Mathf.RoundToInt(Mathf.Lerp(baseMove.damage, Profile.chargedSkillDamage, ReleasedCharge)),
                windup=baseMove.windup, active=baseMove.active, recovery=baseMove.recovery,
                reach=baseMove.reach, radius=baseMove.radius*Mathf.Lerp(1,Profile.chargedRadiusMultiplier,ReleasedCharge),
                knockback=baseMove.knockback*Mathf.Lerp(1,1.2f,ReleasedCharge), stagger=baseMove.stagger,
                shape=baseMove.shape, arcDegrees=baseMove.arcDegrees, pull=baseMove.pull
            };
            IsCharging = false;
            _skillReadyAt = Time.time + Profile.skillCooldown;
            StartAttack(2, true, keepDirection);
        }

        private void StartAttack(int step, bool skill, bool keepDirection = false)
        {
            ComboIndex = step; IsSkill = skill; IsAttacking = true;
            _elapsed = 0; _activeOpened = false; _bufferUntil = -1; _hitTargets.Clear();
            if (!skill) { ReleasedCharge = 0; _chargedMove = null; }
            if (!keepDirection) LockDirection();
            _blessings?.BeginAttack();
            Attacked?.Invoke();
        }

        private void LockDirection()
        {
            AttackDirection = _input.AimDirection(transform.position, _controller.Facing).normalized;
            if (AttackDirection.sqrMagnitude < .1f) AttackDirection = Vector2.right;
            _controller.Face(AttackDirection);
        }

        private void ResolveHits(CombatMove move)
        {
            LastAttackCenter = (Vector2)transform.position + AttackDirection * move.reach;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = enemyLayers, useTriggers = false };
            Physics2D.OverlapCircle(LastAttackCenter, move.radius, filter, _overlaps);
            foreach (var collider in _overlaps)
            {
                var target = collider.GetComponentInParent<Health>();
                if (target == null || target == _health || target.IsDead || _hitTargets.Contains(target)) continue;
                var position = (Vector2)target.transform.position;
                var offset = position - (Vector2)transform.position;
                if (move.shape == MeleeShape.Arc && offset.sqrMagnitude > .04f &&
                    Vector2.Angle(AttackDirection, offset) > move.arcDegrees * .5f) continue;
                if (BlockedByWall(position)) continue;
                var blessed = _blessings!=null ? _blessings.ResolveHit(target,move.damage,IsSkill) : default;
                var damage = _blessings!=null ? blessed.Damage : move.damage;
                if (!target.TryApplyDamage(damage,_health,DamageKind.Direct)) continue;
                _hitTargets.Add(target);
                _blessings?.ConfirmHit(target,position,blessed);
                var chaser = target.GetComponent<EnemyChaser>();
                if (chaser != null) chaser.ReceiveImpact(move.pull ? -offset : offset, move.knockback, move.stagger);
                HitConfirmed?.Invoke(target, position, Mathf.CeilToInt(damage));
                DamageConfirmed?.Invoke(target,position,damage);
                PauseForImpact(CombatEffects.ReducedMotion ? .015f : (IsSkill || ComboIndex == 2 ? .055f : .035f));
            }
        }

        private bool BlockedByWall(Vector2 target)
        {
            var origin = (Vector2)transform.position;
            var delta = target - origin;
            var filter = new ContactFilter2D { useTriggers = false };
            Physics2D.Raycast(origin, delta.normalized, filter, _obstructions, delta.magnitude);
            foreach (var hit in _obstructions)
                if (hit.collider != null && hit.collider.GetComponentInParent<Health>() == null) return true;
            return false;
        }

        public void PauseForImpact(float duration)
        {
            _pauseUntil = Mathf.Max(_pauseUntil, Time.unscaledTime + duration);
            _controller.PauseForImpact(duration);
        }
        public void CancelAttack()
        {
            bool wasActive = IsAttacking;
            IsAttacking = false; IsSkill = false; IsCharging = false; _chargeElapsed = 0; ReleasedCharge = 0;
            _chargedMove = null; _bufferUntil = -1; _lastStep = -1; _finishedAt = -100;
            _pauseUntil = 0;
            if (wasActive) AttackEnded?.Invoke();
        }
        public void SetControlsEnabled(bool value)
        {
            _controlsEnabled = value;
            if (!value) CancelAttack();
        }
        public void ResetForRun()
        {
            CancelAttack();
            _skillReadyAt = 0;
        }
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !IsAttacking) return;
            Gizmos.color = new Color(.95f,.78f,.48f,.7f);
            Gizmos.DrawWireSphere((Vector2)transform.position + AttackDirection * CurrentMove.reach, CurrentMove.radius);
        }
    }
}
