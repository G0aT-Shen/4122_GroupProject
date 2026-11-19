using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Blessings;
using Whisper.Prosthetics;

namespace Whisper.Player
{
    [DefaultExecutionOrder(-20)]
    [RequireComponent(typeof(Rigidbody2D), typeof(Health), typeof(PrototypeInput))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float moveSpeed = 5f;
        [SerializeField, Min(1f)] private float acceleration = 42f;
        [SerializeField, Min(1f)] private float braking = 58f;
        private Rigidbody2D _body;
        private Health _health;
        private PrototypeInput _input;
        private PlayerAttack _attack;
        private BlessingCombatRuntime _blessings;
        public void SetBlessingRuntime(BlessingCombatRuntime runtime) => _blessings=runtime;
        private ProstheticCombatRuntime _prosthetics;
        public void SetProstheticRuntime(ProstheticCombatRuntime runtime) => _prosthetics = runtime;
        private Collider2D _collider;
        private readonly RaycastHit2D[] _castHits = new RaycastHit2D[16];
        private Vector2 _moveInput, _dashDirection, _locomotionVelocity;
        private bool _controlsEnabled = true;
        private float _dashLeft, _dashReadyAt, _dashBufferLeft, _stunUntil, _pauseUntil;
        private int _dashSpent;
        private readonly Queue<float> _dashRechargeIntervals = new();
        private bool _dashCollisionOverride, _dashEnding;
        private LayerMask _originalExcludeLayers;
        public event Action DashStarted;
        public event Action DashEnded;
        public Vector2 Facing { get; private set; } = Vector2.right;
        public float MoveSpeed => moveSpeed;
        private readonly Dictionary<UnityEngine.Object, float> _moveModifiers = new();
        public float EnvironmentMoveMultiplier { get; private set; } = 1f;
        public void SetMoveSpeedModifier(UnityEngine.Object source, float multiplier)
        {
            if (source == null) return;
            _moveModifiers[source] = Mathf.Clamp(multiplier, .1f, 1f);
            RecomputeMoveModifiers();
        }
        public void RemoveMoveSpeedModifier(UnityEngine.Object source)
        {
            if (ReferenceEquals(source, null)) return;
            if (_moveModifiers.Remove(source)) RecomputeMoveModifiers();
        }
        private void RecomputeMoveModifiers()
        {
            EnvironmentMoveMultiplier = 1f;
            foreach (var modifier in _moveModifiers.Values) EnvironmentMoveMultiplier = Mathf.Min(EnvironmentMoveMultiplier, modifier);
        }
        public bool IsDashing => _dashLeft > 0 || _dashEnding;
        public bool IsStunned => Time.time < _stunUntil;
        public bool IsImpactPaused => Time.unscaledTime < _pauseUntil;
        public int MaxDashCharges => _attack != null ? Mathf.Max(1, _attack.Profile.dashCharges) : 2;
        public int DashCharges { get { RefillDash(); return Mathf.Max(0, MaxDashCharges - _dashSpent); } }
        public float DashRechargeRemaining => _dashSpent > 0 ? Mathf.Max(0, _dashReadyAt - Time.time) : 0;
        public float DashCooldownRemaining => DashCharges > 0 ? 0 : DashRechargeRemaining;
        public bool ControlsEnabled => _controlsEnabled;
        public float EffectiveDashCooldown => (_attack != null ? _attack.Profile.dashCooldown : .74f) *
            (_prosthetics != null ? _prosthetics.DashCooldownMultiplier : 1f);

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>(); _health = GetComponent<Health>();
            _input = GetComponent<PrototypeInput>(); _attack = GetComponent<PlayerAttack>();
            _collider = GetComponent<Collider2D>();
        }
        private void OnEnable() { _health = GetComponent<Health>(); _health.Damaged += OnDamaged; }
        private void Start() { if (_attack == null) _attack = GetComponent<PlayerAttack>(); }
        private void Update()
        {
            RefillDash();
            if (!CanMove()) { _moveInput = Vector2.zero; _dashBufferLeft = 0; EndDash(); _health.EndDashInvulnerability(); return; }
            _moveInput = MovementMath.Normalize(_input.Move);
            if (_input.DashPressed) _dashBufferLeft = _attack != null ? _attack.Profile.inputBuffer : .22f;
            if (_dashBufferLeft > 0 && TryDash(_moveInput)) _dashBufferLeft = 0;
            if (!IsImpactPaused) _dashBufferLeft = Mathf.Max(0, _dashBufferLeft - Time.deltaTime);
            if (!IsDashing && !IsStunned && (_attack == null || !_attack.IsAttacking))
            {
                var direction = _input.AimDirection(transform.position, _moveInput.sqrMagnitude > .01f ? _moveInput : Facing);
                Face(direction);
            }
        }
        public void Face(Vector2 direction) { if (direction.sqrMagnitude > .01f) Facing = direction.normalized; }
        public bool TryDash(Vector2 direction)
        {
            if (!isActiveAndEnabled || !CanMove() || IsDashing || IsStunned || _attack == null ||
                DashCharges <= 0 || !_attack.CanDashCancel) return false;
            _attack.CancelAttack();
            _locomotionVelocity = Vector2.zero;
            var dashFallback = direction.sqrMagnitude > .01f ? direction.normalized : Facing;
            _dashDirection = !_input.UsesGamepad && _attack.Profile.aimAssist.dashAtCursor ?
                _input.CursorDirection(transform.position, dashFallback) : dashFallback;
            Face(_dashDirection);
            _dashLeft = _attack.Profile.dashDuration;
            var recharge = EffectiveDashCooldown;
            // Baseline already has two charges. The upgrade discounts the second queued recovery,
            // without taking either charge away from an unequipped player.
            if (_dashSpent > 0 && _prosthetics != null && _prosthetics.FasterSecondDash) recharge *= .5f;
            if (_dashSpent == 0) _dashReadyAt = Time.time + recharge;
            _dashRechargeIntervals.Enqueue(Mathf.Max(.01f, recharge));
            _dashSpent++;
            _health.GrantDashInvulnerability(_attack.Profile.dashInvulnerability +
                (_prosthetics != null ? _prosthetics.AdditionalDashInvulnerability : 0));
            _originalExcludeLayers = _body.excludeLayers;
            _body.excludeLayers = _originalExcludeLayers.value | LayerMask.GetMask("Enemy");
            _dashCollisionOverride = true;
            DashStarted?.Invoke();
            return true;
        }
        private void FixedUpdate()
        {
            // Restore collisions only after the final dash displacement has integrated.
            if (_dashEnding) EndDash();
            if (!CanMove() || IsStunned || IsImpactPaused) { _locomotionVelocity = Vector2.zero; _body.linearVelocity = Vector2.zero; return; }
            if (IsDashing)
            {
                var p = _attack.Profile;
                float step = Mathf.Min(Time.fixedDeltaTime, _dashLeft);
                float before = 1f - _dashLeft / p.dashDuration;
                float after = Mathf.Min(1, before + step / p.dashDuration);
                // Integrate the speed curve: fast launch, softer landing, exact total distance.
                float distance = p.dashDistance * ((1.5f * after - .5f * after * after) - (1.5f * before - .5f * before * before));
                bool blocked = false;
                if (_collider != null)
                {
                    var filter = new ContactFilter2D { useTriggers=false, useLayerMask=true,
                        layerMask=Physics2D.GetLayerCollisionMask(gameObject.layer) & ~LayerMask.GetMask("Enemy") };
                    int count = _collider.Cast(_dashDirection, filter, _castHits, distance + .025f);
                    for(int i=0;i<count;i++)
                    {
                        if(_castHits[i].collider.attachedRigidbody == _body) continue;
                        if(_castHits[i].distance < distance + .025f)
                        { distance = Mathf.Max(0,_castHits[i].distance-.025f); blocked = true; }
                    }
                }
                _body.linearVelocity = _dashDirection * (distance / Time.fixedDeltaTime);
                _dashLeft = Mathf.Max(0,_dashLeft-step);
                // End on the following physics tick so the final displacement is integrated.
                if(blocked || _dashLeft <= 0) { _dashLeft=0; _dashEnding=true; }
                return;
            }
            var target = _moveInput * moveSpeed * (_attack != null ? _attack.MovementMultiplier : 1f) *
                (_blessings!=null?_blessings.MovementMultiplier:1f) * EnvironmentMoveMultiplier;
            _locomotionVelocity = Vector2.MoveTowards(_locomotionVelocity, target,
                (target.sqrMagnitude > .01f ? acceleration : braking) * Time.fixedDeltaTime);
            _body.linearVelocity = _locomotionVelocity;
            if (_attack != null) _body.linearVelocity += _attack.ConsumeLunge(Time.fixedDeltaTime) / Time.fixedDeltaTime;
        }
        private void OnDamaged(int amount)
        {
            EndDash();
            if (_attack != null) _attack.CancelAttack();
            if (!_health.IsDead)
            {
                _stunUntil = Time.time + (_attack != null ? _attack.Profile.hurtStun : .18f);
                _health.GrantInvulnerability(_attack != null ? _attack.Profile.hurtInvulnerability : .45f);
            }
            if (_body != null) _body.linearVelocity = Vector2.zero;
            _locomotionVelocity = Vector2.zero;
        }
        private void EndDash()
        {
            bool wasDashing = IsDashing;
            _dashLeft=0; _dashEnding=false;
            if (_dashCollisionOverride && _body != null) _body.excludeLayers = _originalExcludeLayers;
            _dashCollisionOverride=false;
            if (wasDashing) DashEnded?.Invoke();
        }
        private void RefillDash()
        {
            if (_attack == null) return;
            while (_dashSpent > 0 && Time.time >= _dashReadyAt)
            {
                _dashSpent--;
                if (_dashRechargeIntervals.Count > 0) _dashRechargeIntervals.Dequeue();
                if (_dashSpent > 0)
                    _dashReadyAt += _dashRechargeIntervals.Count > 0 ? _dashRechargeIntervals.Peek() : Mathf.Max(.01f, EffectiveDashCooldown);
                else _dashReadyAt = 0;
            }
        }
        public void PauseForImpact(float seconds) { _pauseUntil=Mathf.Max(_pauseUntil,Time.unscaledTime+seconds); }
        public void ClearImpactPause() => _pauseUntil=0;
        private void OnDisable()
        {
            if (_health != null) _health.Damaged -= OnDamaged;
            EndDash(); _dashBufferLeft=0; _stunUntil=0; _pauseUntil=0;
            _locomotionVelocity=Vector2.zero;
            if (_health != null) _health.EndDashInvulnerability();
            if (_body != null) _body.linearVelocity=Vector2.zero;
        }
        public void SetControlsEnabled(bool value)
        {
            _controlsEnabled=value;
            if (!value) _locomotionVelocity=Vector2.zero;
            if(!value) { _moveInput=Vector2.zero; _dashBufferLeft=0; _pauseUntil=0; EndDash(); _health.EndDashInvulnerability(); if(_body!=null)_body.linearVelocity=Vector2.zero; }
        }
        public void ResetForRun()
        {
            _moveModifiers.Clear(); EnvironmentMoveMultiplier = 1f;
            EndDash();
            _dashReadyAt = 0; _dashSpent = 0; _dashBufferLeft = 0; _stunUntil = 0; _pauseUntil = 0;
            _dashRechargeIntervals.Clear();
            _health.EndDashInvulnerability();
            _moveInput = Vector2.zero;
            _locomotionVelocity = Vector2.zero;
            Facing = Vector2.right;
            if (_body != null) _body.linearVelocity = Vector2.zero;
        }
        private bool CanMove() => _controlsEnabled && _health != null && !_health.IsDead && _input != null && _input.GameplayActive;
    }
}
