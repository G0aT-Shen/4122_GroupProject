using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    /// <summary>Eight-way cutout locomotion and a locked four-way single-claw attack.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyChaser), typeof(Health), typeof(SpriteRenderer))]
    public sealed class WebbedJuvenileAttack : MonoBehaviour
    {
        [SerializeField, Min(0)] private float attackReach = 1.7f;
        [SerializeField, Min(0)] private float repeatDelay = .55f;
        [SerializeField, Min(1)] private int damage = 1;
        private Health _health, _target;
        private EnemyChaser _chaser;
        private SpriteRenderer _renderer;
        private Rigidbody2D _body;
        private BlessingCombatRuntime _targetBlessings;
        private SanTransactions _san;
        private readonly RaycastHit2D[] _obstructions = new RaycastHit2D[32];
        private Collider2D _targetCollider;
        private Vector2 _idleFacing = Vector2.down;
        private float _elapsed, _readyAt, _approachSide, _stridePhase;
        private Vector2 _lastPosition;
        private string _movementDirection = "s";
        private bool _moving;
        private bool _hit, _configured;
        public bool IsAttacking { get; private set; }
        public Vector2 LockedDirection { get; private set; } = Vector2.right;
        public int AnimationFrame { get; private set; }
        public int SuccessfulHits { get; private set; }
        public int AttackCount { get; private set; }
        public string CurrentMotion { get; private set; }
        public int DisplayedFrame { get; private set; }

        public static WebbedJuvenileAttack TryAttach(GameObject owner, Health target)
        {
            if (owner == null || target == null || !WebbedJuvenileFrames.Ready) return null;
            var pilot = owner.GetComponent<WebbedJuvenileAttack>();
            if (pilot == null) pilot = owner.AddComponent<WebbedJuvenileAttack>();
            pilot.Configure(target);
            return pilot;
        }

        private void Awake()
        {
            _health = GetComponent<Health>();
            _chaser = GetComponent<EnemyChaser>();
            _renderer = GetComponent<SpriteRenderer>();
            _body = GetComponent<Rigidbody2D>();
        }

        public void Configure(Health target)
        {
            if (_configured) return;
            _target = target;
            _targetCollider = target.GetComponent<Collider2D>();
            _targetBlessings = target.GetComponent<BlessingCombatRuntime>();
            if (target.TryGetComponent<SanState>(out var san)) _san = new SanTransactions(san);
            var contact = GetComponent<ContactDamage>();
            if (contact != null) contact.enabled = false;
            transform.localScale = Vector3.one;
            var footprint = GetComponent<CircleCollider2D>();
            if (footprint != null) { footprint.radius = .3f; footprint.offset = new Vector2(0, .12f); }
            GetComponent<YSortRenderer>()?.SetFootOffsetY(0);
            _renderer.color = Color.white;
            _configured = true;
            _lastPosition = transform.position;
            _health.Damaged += OnDamaged;
            ShowIdle();
        }

        private bool CanAct => _configured && _target != null && !_target.IsDead && !_health.IsDead &&
            _target.gameObject.activeInHierarchy && _chaser.enabled && !_chaser.IsStaggered &&
            (_targetBlessings == null || !_targetBlessings.IsHidden);

        private void Update()
        {
            if (Time.deltaTime <= 0) return;
            if (!CanAct)
            {
                CancelAttack();
                return;
            }
            if (IsAttacking)
            {
                AdvanceAttack(Time.deltaTime);
                return;
            }
            var delta = (Vector2)(_target.transform.position - transform.position);
            if (WebbedJuvenileMotion.Ready) _chaser.ClearAttackApproach();
            else
            {
                // Keep the old side-only fallback if optional directional assets fail.
                if (Mathf.Abs(delta.x) > .25f) _approachSide = delta.x > 0 ? -1 : 1;
                if (_approachSide == 0) _approachSide = 1;
                if (!_chaser.TrySetAttackApproach(new Vector2(_approachSide * 1.25f, 0)) &&
                    !_chaser.TrySetAttackApproach(new Vector2(-_approachSide * 1.25f, 0)) &&
                    !_chaser.TrySetAttackApproach(new Vector2(_approachSide * .9f, 0)) &&
                    !_chaser.TrySetAttackApproach(new Vector2(-_approachSide * .9f, 0))) _chaser.ClearAttackApproach();
            }
            if (delta.sqrMagnitude > .0001f) _idleFacing = delta.normalized;
            ShowLocomotion();
            if (Time.time >= _readyAt && delta.sqrMagnitude <= 1.65f*1.65f) TryAttack();
        }

        private void AdvanceAttack(float deltaTime)
        {
                var previous = _elapsed;
                _elapsed += deltaTime;
                AnimationFrame = Mathf.Min(WebbedJuvenileFrames.FrameCount - 1,
                    Mathf.FloorToInt(_elapsed * WebbedJuvenileFrames.FramesPerSecond));
                ShowAttackFrame();
                if (previous < WebbedJuvenileFrames.ActiveEndFrame / WebbedJuvenileFrames.FramesPerSecond &&
                    _elapsed >= WebbedJuvenileFrames.ActiveStartFrame / WebbedJuvenileFrames.FramesPerSecond && !_hit) TryHit();
                if (_elapsed >= WebbedJuvenileFrames.Duration)
                {
                    IsAttacking = false;
                    _chaser.SetAttackMotionLocked(false);
                    _readyAt = Time.time + repeatDelay;
                    ShowIdle();
                }
        }

        public bool TryAttack()
        {
            if (!isActiveAndEnabled || !CanAct || IsAttacking || Time.time < _readyAt) return false;
            var delta = (Vector2)(_target.transform.position - transform.position);
            if (delta.sqrMagnitude > 1.65f*1.65f || Blocked()) return false;
            if (!WebbedJuvenileMotion.Ready && (Mathf.Abs(delta.y) > .55f || Mathf.Abs(delta.x) < .45f)) return false;
            if (delta.sqrMagnitude < .0001f) delta = _idleFacing;
            LockedDirection = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                ? (delta.x >= 0 ? Vector2.right : Vector2.left)
                : (delta.y >= 0 ? Vector2.up : Vector2.down);
            _idleFacing = LockedDirection;
            _movementDirection = WebbedJuvenileMotion.Direction(LockedDirection);
            IsAttacking = true; _elapsed = 0; _hit = false; AnimationFrame = 0; AttackCount++;
            _chaser.SetAttackMotionLocked(true);
            _lastPosition = transform.position;
            ShowAttackFrame();
            return true;
        }

        private void TryHit()
        {
            if (!CanAct || _target.IsInvulnerable) return;
            var origin = (Vector2)transform.position;
            var delta = (Vector2)_target.transform.position - origin;
            if (Vector2.Angle(LockedDirection, delta) > 45) return;
            var nearest = _targetCollider != null ? _targetCollider.ClosestPoint(origin) : (Vector2)_target.transform.position;
            if (Vector2.Distance(origin, nearest) > attackReach || Blocked()) return;
            var before = _target.ExactCurrent;
            if (!_target.TryApplyDamage(damage, _health, DamageKind.Direct)) return;
            _hit = true;
            SuccessfulHits++;
            if (_target.ExactCurrent < before) _san?.EnemyHit(false);
        }

        private bool Blocked()
        {
            var delta = (Vector2)(_target.transform.position - transform.position);
            var count = Physics2D.Raycast(transform.position, delta.normalized,
                new ContactFilter2D { useTriggers = false }, _obstructions, delta.magnitude);
            for (var i = 0; i < count; i++)
                if (_obstructions[i].collider != null && _obstructions[i].collider.GetComponentInParent<Health>() == null) return true;
            return false;
        }

        private void ShowIdle()
        {
            if (!_configured) return;
            _movementDirection = WebbedJuvenileMotion.Direction(_idleFacing,_movementDirection);
            _renderer.sprite = WebbedJuvenileMotion.Idle(_movementDirection) ?? WebbedJuvenileFrames.Idle(_idleFacing);
            _renderer.flipX = !WebbedJuvenileMotion.Ready && Mathf.Abs(_idleFacing.x) >= Mathf.Abs(_idleFacing.y) && _idleFacing.x < 0;
            CurrentMotion = "idle_" + _movementDirection; DisplayedFrame = 0;
        }

        private void ShowLocomotion()
        {
            // FixedUpdate owns distance; extra render frames retain the walking
            // pose instead of inserting idle between physics steps.
            if (!WebbedJuvenileMotion.Ready || !_moving)
            { ShowIdle(); return; }
            DisplayedFrame = Mathf.FloorToInt(_stridePhase*WebbedJuvenileMotion.WalkFrameCount);
            _renderer.sprite = WebbedJuvenileMotion.Walk(_movementDirection,DisplayedFrame);
            _renderer.flipX = false; CurrentMotion = "walk_" + _movementDirection;
        }

        private void FixedUpdate()
        {
            if (!_configured) return;
            var position = _body != null ? _body.position : (Vector2)transform.position;
            var displacement = position - _lastPosition; _lastPosition = position;
            _moving = CanAct && !IsAttacking && displacement.sqrMagnitude >= .0000001f && displacement.sqrMagnitude <= .25f;
            if (!_moving) return;
            _movementDirection = WebbedJuvenileMotion.Direction(displacement,_movementDirection);
            _stridePhase = Mathf.Repeat(_stridePhase + displacement.magnitude/WebbedJuvenileMotion.StrideWorldUnits,1);
        }

        private void ShowAttackFrame()
        {
            _renderer.sprite = WebbedJuvenileFrames.Attack(LockedDirection,AnimationFrame);
            _renderer.flipX = LockedDirection.x < 0;
            DisplayedFrame = AnimationFrame;
            CurrentMotion = "attack_" + WebbedJuvenileMotion.Direction(LockedDirection);
        }

        private void OnDamaged(int amount) { CancelAttack(); _readyAt = Time.time + .45f; }
        private void CancelAttack()
        {
            IsAttacking = false;
            _moving = false;
            _lastPosition = transform.position;
            if (_chaser != null) _chaser.SetAttackMotionLocked(false);
            ShowIdle();
        }
        private void OnDisable()
        {
            CancelAttack();
            if (_chaser != null) _chaser.ClearAttackApproach();
        }
        private void OnDestroy() { if (_health != null && _configured) _health.Damaged -= OnDamaged; }
    }
}
