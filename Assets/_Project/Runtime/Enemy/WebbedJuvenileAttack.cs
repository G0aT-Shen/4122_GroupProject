using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    /// <summary>Foot-aligned locomotion and a locked four-way single-claw attack.</summary>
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
        private HarborEnemyFrames _frames;
        private HarborEnemyFrames.Clip _attackClip;
        private Vector2 _idleFacing = Vector2.down, _movementFacing = Vector2.down;
        private float _elapsed, _readyAt, _stridePhase;
        private Vector2 _lastPosition;
        private const float StrideWorldUnits = .9f;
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
            if (owner == null || target == null) return null;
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
            _frames = HarborEnemyFrames.Load("webbed");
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
            if (delta.sqrMagnitude > .0001f) _idleFacing = Cardinal(delta);
            ShowLocomotion();
            if (Time.time >= _readyAt && delta.sqrMagnitude <= 1.65f*1.65f) TryAttack();
        }

        private void AdvanceAttack(float deltaTime)
        {
            var previous = _elapsed;
            _elapsed += deltaTime;
            AnimationFrame = Mathf.Min(_attackClip.count - 1, Mathf.FloorToInt(_elapsed * _frames.Fps));
            Show(_attackClip, AnimationFrame, LockedDirection);
            if (!_hit && previous < (_attackClip.hit + 1f) / _frames.Fps && AnimationFrame >= _attackClip.hit)
                TryHit();
            if (_elapsed >= (float)_attackClip.count / _frames.Fps)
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
            LockedDirection = delta.sqrMagnitude < .0001f ? _idleFacing : Cardinal(delta);
            _idleFacing = LockedDirection;
            _attackClip = _frames.Get("attack_" + Suffix(LockedDirection));
            IsAttacking = true; _elapsed = 0; _hit = false; AnimationFrame = 0; AttackCount++;
            _chaser.SetAttackMotionLocked(true);
            _lastPosition = transform.position;
            Show(_attackClip, 0, LockedDirection);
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
            if (!_target.TryApplyDamage(damage, _health, DamageKind.Direct, FatalAttack.JuvenileClaw)) return;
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
            Show(_frames.Get("idle_" + Suffix(_idleFacing)), 0, _idleFacing);
        }

        private void ShowLocomotion()
        {
            // FixedUpdate owns distance; extra render frames retain the walking
            // pose instead of inserting idle between physics steps.
            if (!_moving)
            {
                ShowIdle();
                return;
            }
            var walk = _frames.Get("walk_" + Suffix(_movementFacing));
            Show(walk, Mathf.FloorToInt(_stridePhase * walk.count), _movementFacing);
        }

        private void FixedUpdate()
        {
            if (!_configured) return;
            var position = _body != null ? _body.position : (Vector2)transform.position;
            var displacement = position - _lastPosition; _lastPosition = position;
            _moving = CanAct && !IsAttacking && displacement.sqrMagnitude >= .0000001f && displacement.sqrMagnitude <= .25f;
            if (!_moving) return;
            _movementFacing = Cardinal(displacement);
            _stridePhase = Mathf.Repeat(_stridePhase + displacement.magnitude / StrideWorldUnits, 1);
        }

        private void Show(HarborEnemyFrames.Clip clip, int frame, Vector2 facing)
        {
            _renderer.sprite = _frames.Frame(clip, frame);
            _renderer.flipX = facing.x < 0;
            DisplayedFrame = frame;
            CurrentMotion = clip.name;
        }

        private static Vector2 Cardinal(Vector2 direction) => Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
            ? (direction.x >= 0 ? Vector2.right : Vector2.left)
            : (direction.y >= 0 ? Vector2.up : Vector2.down);

        private static string Suffix(Vector2 facing) => facing.y > 0 ? "n" : facing.y < 0 ? "s" : "e";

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
