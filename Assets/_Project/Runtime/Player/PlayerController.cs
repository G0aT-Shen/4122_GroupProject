using System;
using UnityEngine;
using Whisper.Core;
using Whisper.Blessings;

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
        private Collider2D _collider;
        private readonly RaycastHit2D[] _castHits = new RaycastHit2D[16];
        private Vector2 _moveInput, _dashDirection;
        private bool _controlsEnabled = true;
        private float _dashLeft, _dashReadyAt, _dashQueuedUntil, _stunUntil, _pauseUntil;
        public event Action DashStarted;
        public event Action DashEnded;
        public Vector2 Facing { get; private set; } = Vector2.right;
        public float MoveSpeed => moveSpeed;
        public bool IsDashing => _dashLeft > 0;
        public bool IsStunned => Time.time < _stunUntil;
        public bool IsImpactPaused => Time.unscaledTime < _pauseUntil;
        public float DashCooldownRemaining => Mathf.Max(0, _dashReadyAt - Time.time);
        public bool ControlsEnabled => _controlsEnabled;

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
            if (!CanMove()) { _moveInput = Vector2.zero; _dashQueuedUntil = 0; EndDash(); return; }
            _moveInput = MovementMath.Normalize(_input.Move);
            if (_input.DashPressed) _dashQueuedUntil = Time.time + .28f;
            if (_dashQueuedUntil > Time.time && TryDash(_moveInput)) _dashQueuedUntil = 0;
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
                DashCooldownRemaining > 0 || !_attack.CanDashCancel) return false;
            _attack.CancelAttack();
            _dashDirection = direction.sqrMagnitude > .01f ? direction.normalized : Facing;
            Face(_dashDirection);
            _dashLeft = _attack.Profile.dashDuration;
            _dashReadyAt = Time.time + _attack.Profile.dashCooldown;
            _health.GrantInvulnerability(Mathf.Min(_attack.Profile.dashInvulnerability, _dashLeft));
            DashStarted?.Invoke();
            return true;
        }
        private void FixedUpdate()
        {
            if (!CanMove() || IsStunned || IsImpactPaused) { _body.linearVelocity = Vector2.zero; return; }
            if (IsDashing)
            {
                var p = _attack.Profile;
                float step = Mathf.Min(Time.fixedDeltaTime, _dashLeft);
                float distance = p.dashDistance / Mathf.Max(.01f,p.dashDuration) * step;
                bool blocked = false;
                if (_collider != null)
                {
                    var filter = new ContactFilter2D { useTriggers=false, useLayerMask=true,
                        layerMask=Physics2D.GetLayerCollisionMask(gameObject.layer) };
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
                if(blocked || _dashLeft <= 0) { _dashLeft=0; DashEnded?.Invoke(); }
                return;
            }
            var target = _moveInput * moveSpeed * (_attack != null ? _attack.MovementMultiplier : 1f) *
                (_blessings!=null?_blessings.MovementMultiplier:1f);
            _body.linearVelocity = Vector2.MoveTowards(_body.linearVelocity, target,
                (target.sqrMagnitude > .01f ? acceleration : braking) * Time.fixedDeltaTime);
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
        }
        private void EndDash()
        {
            if (!IsDashing) return;
            _dashLeft=0; DashEnded?.Invoke();
        }
        public void PauseForImpact(float seconds) { _pauseUntil=Mathf.Max(_pauseUntil,Time.unscaledTime+seconds); }
        private void OnDisable()
        {
            if (_health != null) _health.Damaged -= OnDamaged;
            EndDash(); _dashQueuedUntil=0; _stunUntil=0; _pauseUntil=0;
            if (_body != null) _body.linearVelocity=Vector2.zero;
        }
        public void SetControlsEnabled(bool value)
        {
            _controlsEnabled=value;
            if(!value) { _moveInput=Vector2.zero; _dashQueuedUntil=0; EndDash(); if(_body!=null)_body.linearVelocity=Vector2.zero; }
        }
        public void ResetForRun()
        {
            EndDash();
            _dashReadyAt = 0; _dashQueuedUntil = 0; _stunUntil = 0; _pauseUntil = 0;
            _moveInput = Vector2.zero;
            Facing = Vector2.right;
            if (_body != null) _body.linearVelocity = Vector2.zero;
        }
        private bool CanMove() => _controlsEnabled && _health != null && !_health.IsDead && _input != null && _input.GameplayActive;
    }
}
