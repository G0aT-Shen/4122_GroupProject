using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Combat;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Blessings;
using Whisper.Prosthetics;

namespace Whisper.Player
{
    [RequireComponent(typeof(Health), typeof(PlayerController), typeof(PrototypeInput))]
    public sealed class PlayerAttack : MonoBehaviour
    {
        public event Action Attacked;
        public event Action AttackEnded;
        public event Action ActiveWindowOpened;
        public event Action ChargeStarted;
        // One camera/audio impulse per swing, regardless of the number of targets.
        public event Action<float> ImpactConfirmed;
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
        private SanState _san;
        private System.Random _sanRandom = new System.Random(412220);
        private PrototypeInput _input;
        private AttackAimSolver _aimSolver;
        private Vector2 _aimFallback = Vector2.right;
        public Health AimTarget { get; private set; }
        private BlessingCombatRuntime _blessings;
        public void SetBlessingRuntime(BlessingCombatRuntime runtime) => _blessings=runtime;
        private ProstheticCombatRuntime _prosthetics;
        public void SetProstheticRuntime(ProstheticCombatRuntime runtime) => _prosthetics = runtime;
        private float _elapsed, _finishedAt = -100, _skillReadyAt, _pauseUntil, _lungeUsed;
        private bool _controlsEnabled = true, _activeOpened, _queuedAttack, _impactConfirmed;
        private int _lastStep = -1;
        private int _startedFrame = -1;
        private float _chargeElapsed;
        private CombatMove _chargedMove;
        private CombatMove _prostheticMove;
        private float _prostheticReadyAt;
        private enum BufferedSkill { None, Charge, Rend }
        private BufferedSkill _bufferedSkill;
        public const float SkillBufferSeconds = .16f;
        public bool HasBufferedSkill => _bufferedSkill != BufferedSkill.None;

        public CombatProfile Profile => profile != null ? profile : _runtimeProfile;
        public bool IsAttacking { get; private set; }
        public bool IsSkill { get; private set; }
        public bool IsProstheticSkill { get; private set; }
        public bool IsDashAttack { get; private set; }
        public bool IsCharging { get; private set; }
        public float ChargeProgress => IsCharging ? Mathf.Clamp01(_chargeElapsed / Mathf.Max(.1f, Profile.chargeDuration)) : ReleasedCharge;
        public float ReleasedCharge { get; private set; }
        public int ComboIndex { get; private set; }
        public CombatMove CurrentMove => IsProstheticSkill ? _prostheticMove : IsSkill ? _chargedMove ?? Profile.skill : IsDashAttack ? Profile.dashAttack : Profile.combo[ComboIndex];
        public float Elapsed => _elapsed;
        public Vector2 AttackDirection { get; private set; } = Vector2.right;
        public Vector2 LastAttackCenter { get; private set; }
        public float SkillCooldownRemaining => Mathf.Max(0, _skillReadyAt - Time.time);
        public float ProstheticCooldownRemaining => Mathf.Max(0, _prostheticReadyAt - Time.time);
        public float AttackSpeedMultiplier => IsSkill ? 1f : _prosthetics != null ? _prosthetics.NormalAttackSpeedMultiplier : 1f;
        public bool IsWhirlFinisher => !IsSkill && !IsDashAttack && ComboIndex == 2 && _prosthetics != null && _prosthetics.HasWhirlFinisher;
        public bool CanDashCancel => !IsAttacking || IsCharging || _elapsed >= CurrentMove.dashCancelAfter;
        public string Phase => !IsAttacking ? "READY" : IsCharging ? "CHARGE" : _elapsed < CurrentMove.windup ? "WINDUP" :
            _elapsed < CurrentMove.windup + CurrentMove.active ? "STRIKE" : "RECOVERY";
        public float MovementMultiplier => IsCharging ? Profile.chargeMoveMultiplier : IsAttacking ? CurrentMove.moveMultiplier : 1f;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _health = GetComponent<Health>();
            _san = GetComponent<SanState>();
            _input = GetComponent<PrototypeInput>();
            _aimSolver = new AttackAimSolver(BlockedByWall);
            if (profile == null) _runtimeProfile = ScriptableObject.CreateInstance<CombatProfile>();
            if (enemyLayers.value == 0) enemyLayers = LayerMask.GetMask("Enemy");
        }
        private void OnEnable() { _health = GetComponent<Health>(); _health.Damaged += OnDamaged; }
        private void OnDisable() { if (_health != null) _health.Damaged -= OnDamaged; CancelAttack(); }
        private void OnDestroy() { if (_runtimeProfile != null) Destroy(_runtimeProfile); }
        private void OnDamaged(int amount) { CancelAttack(); }

        private bool CanAct() => isActiveAndEnabled && _controlsEnabled && _health != null && !_health.IsDead &&
            (_san == null || _san.Current > 0) && _input.GameplayActive && !_controller.IsStunned;

        private void Update()
        {
            if (!CanAct()) { if (IsAttacking || HasBufferedSkill) CancelAttack(); return; }
            if (_bufferedSkill == BufferedSkill.Charge && !_input.SkillHeld) _bufferedSkill = BufferedSkill.None;
            if (_input.ProstheticPressed)
            {
                if (!TryProstheticSkill()) BufferSkill(BufferedSkill.Rend);
            }
            else if (_input.SkillPressed)
            {
                if (!BeginSkillCharge()) BufferSkill(BufferedSkill.Charge);
            }
            else if (_input.AttackPressed || (_input.AttackHeld && !IsAttacking)) TryAttack(Time.time);
            if (IsCharging)
            {
                if (_startedFrame == Time.frameCount) return;
                ResolveAim(false);
                _chargeElapsed += Time.deltaTime;
                if (_input.SkillReleased || _chargeElapsed >= Profile.chargeDuration) ReleaseSkillCharge();
                return;
            }
            if (!IsAttacking || _startedFrame == Time.frameCount || Time.unscaledTime < _pauseUntil) return;
            if (!CurrentMove.aim.snapOnFire) FaceAttackDirection(false);
            var move = CurrentMove;
            var previous = _elapsed;
            _elapsed += Time.deltaTime * AttackSpeedMultiplier;
            // A slow frame that crosses the entire active window still resolves one sample.
            if (previous < move.windup + move.active && _elapsed >= move.windup)
            {
                if (!_activeOpened) { _activeOpened = true; ActiveWindowOpened?.Invoke(); }
                ResolveHits(move);
            }
            // Finish the active window before an accepted input skips late recovery.
            bool queued = !HasBufferedSkill && !IsSkill && (IsDashAttack || ComboIndex < Profile.combo.Length - 1) && (_queuedAttack || _input.AttackHeld);
            float finishAt = queued ? Mathf.Clamp(move.chainAfter, move.windup + move.active, move.Duration) : move.Duration;
            if (!IsAttacking || _elapsed < finishAt) return;
            bool next = queued;
            int nextStep = IsDashAttack ? 0 : ComboIndex + 1;
            _lastStep = IsSkill || IsDashAttack ? -1 : ComboIndex;
            _finishedAt = Time.time;
            IsAttacking = false; IsSkill = false; IsProstheticSkill = false; IsDashAttack = false; _queuedAttack = false;
            AttackEnded?.Invoke();
            if (ConsumeBufferedSkill()) return;
            if (next && CanAct()) StartAttack(nextStep, false);
        }

        private void BufferSkill(BufferedSkill skill)
        {
            if (!CanAct() || !IsAttacking || IsSkill || IsCharging || IsDashAttack || _controller.IsDashing) return;
            var move = CurrentMove;
            if (_elapsed < move.windup + move.active ||
                (move.Duration - _elapsed) / AttackSpeedMultiplier > SkillBufferSeconds) return;
            if (skill == BufferedSkill.Charge && SkillCooldownRemaining > 0) return;
            if (skill == BufferedSkill.Rend && (_prosthetics == null || !_prosthetics.HasRend || ProstheticCooldownRemaining > 0)) return;
            _bufferedSkill = skill;
            _queuedAttack = false;
        }

        private bool ConsumeBufferedSkill()
        {
            var skill = _bufferedSkill;
            _bufferedSkill = BufferedSkill.None;
            if (!CanAct() || _controller.IsDashing) return false;
            return skill == BufferedSkill.Rend ? TryProstheticSkill() :
                skill == BufferedSkill.Charge && _input.SkillHeld && BeginSkillCharge();
        }

        public bool TryAttack(float now)
        {
            if (!CanAct()) return false;
            if (IsAttacking)
            {
                if (IsSkill || (!IsDashAttack && ComboIndex >= Profile.combo.Length - 1)) return false;
                // At most one next strike; hit stop never expires an accepted input.
                _queuedAttack = true;
                return true;
            }
            int next = now - _finishedAt <= Profile.comboGrace && _lastStep >= 0 &&
                _lastStep < Profile.combo.Length - 1 ? _lastStep + 1 : 0;
            StartAttack(_controller.IsDashing ? 0 : next, false, dashAttack: _controller.IsDashing);
            return true;
        }

        public bool TrySkill()
        {
            if (!CanAct() || _controller.IsDashing || IsAttacking || SkillCooldownRemaining > 0) return false;
            StartSkill(0, false);
            return true;
        }

        public bool TryProstheticSkill()
        {
            if (_prosthetics == null || !_prosthetics.HasRend || !CanAct() || _controller.IsDashing ||
                IsAttacking || ProstheticCooldownRemaining > 0) return false;
            _prostheticMove = _prosthetics.CreateRendMove(Profile);
            _prostheticReadyAt = Time.time + ProstheticCombatRuntime.RendCooldown;
            ReleasedCharge = 0; _chargedMove = null;
            StartAttack(2, true, prostheticSkill: true);
            return true;
        }

        public bool BeginSkillCharge()
        {
            if (!CanAct() || _controller.IsDashing || IsAttacking || SkillCooldownRemaining > 0) return false;
            IsAttacking = true; IsSkill = true; IsProstheticSkill = false; IsCharging = true; ComboIndex = 2;
            _startedFrame = Time.frameCount;
            _chargedMove = null; _chargeElapsed = 0; ReleasedCharge = 0;
            _queuedAttack = false; _elapsed = 0; _hitTargets.Clear();
            BeginAim();
            ResolveAim(CurrentMove.aim.snapOnCharge);
            ChargeStarted?.Invoke();
            return true;
        }

        public bool ReleaseSkillCharge()
        {
            if (!IsCharging) return false;
            if (!CanAct()) { CancelAttack(); return false; }
            // Resolve again inside StartAttack: the release frame must use the latest target/input.
            StartSkill(ChargeProgress, true);
            return true;
        }

        private void StartSkill(float charge, bool keepDirection)
        {
            ReleasedCharge = Mathf.Clamp01(charge);
            var baseMove = Profile.skill;
            _chargedMove = new CombatMove {
                label=baseMove.label, aim=baseMove.aim, damage=Mathf.RoundToInt(Mathf.Lerp(baseMove.damage, Profile.chargedSkillDamage, ReleasedCharge)),
                windup=baseMove.windup, active=baseMove.active, recovery=baseMove.recovery,
                reach=baseMove.reach, radius=baseMove.radius*Mathf.Lerp(1,Profile.chargedRadiusMultiplier,ReleasedCharge),
                knockback=baseMove.knockback*Mathf.Lerp(1,1.2f,ReleasedCharge), stagger=baseMove.stagger,
                shape=baseMove.shape, arcDegrees=baseMove.arcDegrees, pull=baseMove.pull,
                dashCancelAfter=baseMove.dashCancelAfter, chainAfter=baseMove.chainAfter,
                moveMultiplier=baseMove.moveMultiplier, lungeDistance=baseMove.lungeDistance, hitStop=baseMove.hitStop
            };
            IsCharging = false;
            _skillReadyAt = Time.time + Profile.skillCooldown;
            StartAttack(2, true, keepDirection);
        }

        private void StartAttack(int step, bool skill, bool keepDirection = false, bool dashAttack = false, bool prostheticSkill = false)
        {
            ComboIndex = step; IsSkill = skill; IsProstheticSkill = prostheticSkill; IsDashAttack = dashAttack; IsAttacking = true;
            _startedFrame = Time.frameCount;
            _elapsed = 0; _lungeUsed = 0; _activeOpened = false; _queuedAttack = false; _impactConfirmed = false; _hitTargets.Clear();
            if (!skill) { ReleasedCharge = 0; _chargedMove = null; }
            if (!keepDirection) BeginAim();
            ResolveAim(CurrentMove.aim.snapOnFire, applySanDeviation: true);
            if (dashAttack) _health.EndDashInvulnerability();
            _blessings?.BeginAttack();
            Attacked?.Invoke();
        }

        private void BeginAim()
        {
            // Keep the input baseline separate from the direction produced by soft lock.
            _aimFallback = _input.Move.sqrMagnitude > .01f ? _input.Move.normalized : _controller.Facing;
            if (Time.time - _finishedAt > Profile.comboGrace) AimTarget = null;
        }

        private void ResolveAim(bool snap, bool applySanDeviation = false)
        {
            var aim = CurrentMove.aim;
            var settings = Profile.aimAssist;
            var fallback = _input.Move.sqrMagnitude > .01f ? _input.Move.normalized : _aimFallback;
            bool cursorOverride = !_input.UsesGamepad && settings.attackAtCursor;
            bool cursorSoftLock = !_input.UsesGamepad && aim.useMouseDirection;
            var baseline = _input.AimDirection(transform.position, fallback, cursorOverride || cursorSoftLock || aim.manualAiming);
            // Remember explicit input, never the solver's target direction. Releasing a stick/key
            // during charge retains the most recent aim rather than the initial charge direction.
            _aimFallback = baseline;
            var result = _aimSolver.Resolve(transform.position, baseline, _health, enemyLayers,
                IsWhirlFinisher ? null : aim, settings, AimTarget, cursorOverride, cursorSoftLock);
            AimTarget = result.Target;
            AttackDirection = result.Direction;
            if (applySanDeviation && _san != null && _san.Current > 0 && _san.Current < 25)
                AttackDirection = SanGameplayRules.DeviateAttack(AttackDirection, _san.Current,
                    _sanRandom.NextDouble(), _sanRandom.NextDouble());
            FaceAttackDirection(snap);
        }

        private void FaceAttackDirection(bool snap)
        {
            var angle = Mathf.Atan2(_controller.Facing.y, _controller.Facing.x) * Mathf.Rad2Deg;
            var targetAngle = Mathf.Atan2(AttackDirection.y, AttackDirection.x) * Mathf.Rad2Deg;
            angle = snap ? targetAngle : Mathf.MoveTowardsAngle(angle, targetAngle, CurrentMove.aim.turnSpeed * Time.deltaTime);
            _controller.Face(new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)));
        }

        private void ResolveHits(CombatMove move)
        {
            // A level-three finisher keeps the existing swing timing and animation, but covers a full circle.
            // Its outer reach matches the old forward strike rather than quietly shortening the upgrade.
            var whirl = IsWhirlFinisher;
            LastAttackCenter = (Vector2)transform.position + (whirl ? Vector2.zero : AttackDirection * move.reach);
            var radius = whirl ? move.reach + move.radius : move.radius;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = enemyLayers, useTriggers = false };
            Physics2D.OverlapCircle(LastAttackCenter, radius, filter, _overlaps);
            foreach (var collider in _overlaps)
            {
                var target = collider.GetComponentInParent<Health>();
                if (target == null || target == _health || target.IsDead || _hitTargets.Contains(target)) continue;
                var position = (Vector2)target.transform.position;
                var offset = position - (Vector2)transform.position;
                if (!whirl && move.shape == MeleeShape.Arc && offset.sqrMagnitude > .04f &&
                    Vector2.Angle(AttackDirection, offset) > move.arcDegrees * .5f) continue;
                if (BlockedByWall(position)) continue;
                var blessed = _blessings!=null ? _blessings.ResolveHit(target,move.damage,IsSkill) : default;
                var damage = _blessings!=null ? blessed.Damage : move.damage;
                if (!IsSkill && _prosthetics != null) damage *= _prosthetics.NormalDamageMultiplier;
                var trueForm = target.GetComponent<BishopP3Attack>();
                bool heartHit = trueForm != null && trueForm.CanHitHeart(transform.position, LastAttackCenter, radius);
                if (heartHit) damage *= 1.5f;
                if (!target.TryApplyDamage(damage,_health,DamageKind.Direct)) continue;
                if (heartHit) trueForm.ConfirmHeartHit();
                _hitTargets.Add(target);
                _blessings?.ConfirmHit(target,position,blessed);
                var chaser = target.GetComponent<EnemyChaser>();
                if (chaser != null) chaser.ReceiveImpact(move.pull ? -offset : offset, move.knockback, move.stagger);
                var impactPosition = heartHit ? trueForm.HeartVisualPoint : position;
                HitConfirmed?.Invoke(target, impactPosition, Mathf.CeilToInt(damage));
                DamageConfirmed?.Invoke(target,impactPosition,damage);
                if (!_impactConfirmed)
                {
                    _impactConfirmed = true;
                    PauseForImpact(move.hitStop);
                    ImpactConfirmed?.Invoke(IsSkill || (!IsDashAttack && ComboIndex == 2) ? 1f : .5f);
                }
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
        public Vector2 ConsumeLunge(float deltaTime)
        {
            if (!IsAttacking || IsCharging || !_activeOpened || _controller.IsDashing) return Vector2.zero;
            var move = CurrentMove;
            if (_elapsed > move.windup + move.active) return Vector2.zero;
            var distance = Mathf.Min(Mathf.Max(0, move.lungeDistance - _lungeUsed), move.lungeDistance * deltaTime * AttackSpeedMultiplier / Mathf.Max(.01f, move.active));
            _lungeUsed += distance;
            return AttackDirection * distance;
        }
        public void CancelAttack()
        {
            bool wasActive = IsAttacking;
            _bufferedSkill = BufferedSkill.None;
            IsAttacking = false; IsSkill = false; IsProstheticSkill = false; IsCharging = false; IsDashAttack = false; _chargeElapsed = 0; ReleasedCharge = 0;
            _chargedMove = null; _queuedAttack = false; _lastStep = -1; _finishedAt = -100;
            AimTarget = null;
            _pauseUntil = 0;
            if (_controller != null) _controller.ClearImpactPause();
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
            _prostheticReadyAt = 0;
        }
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !IsAttacking) return;
            Gizmos.color = new Color(.95f,.78f,.48f,.7f);
            Gizmos.DrawWireSphere((Vector2)transform.position + (IsWhirlFinisher ? Vector2.zero : AttackDirection * CurrentMove.reach),
                IsWhirlFinisher ? CurrentMove.reach + CurrentMove.radius : CurrentMove.radius);
        }
    }
}
