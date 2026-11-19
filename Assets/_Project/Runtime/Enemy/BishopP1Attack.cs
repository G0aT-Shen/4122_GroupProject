using System.Collections.Generic;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    public enum BishopAttackKind { Sweep, Thrust, BrineCast }

    /// <summary>One action owns its facing, motion lock, hit window and recovery.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DrownedPortBoss), typeof(EnemyChaser), typeof(Health))]
    public sealed class BishopP1Attack : MonoBehaviour
    {
        [SerializeField] private bool automaticAttacks = true;
        [SerializeField, Min(.1f)] private float sweepReach = 2.5f;
        [SerializeField, Min(.1f)] private float thrustReach = 2.75f;
        [SerializeField, Min(.1f)] private float thrustWidth = .7f;
        [SerializeField, Min(.1f)] private float repeatDelay = .75f;
        [SerializeField, Min(1)] private int meleeDamage = 2;
        private DrownedPortBoss _boss;
        private EnemyChaser _chaser;
        private Health _health, _target;
        private Collider2D _targetCollider;
        private SanState _targetSan;
        private BlessingCombatRuntime _blessings;
        private ContactDamage _contact;
        private BishopAttackFrames.Clip _clip;
        private float _elapsed, _readyAt;
        private bool _hit, _released, _ownsMotionLock;
        private int _meleeCount;
        private LineRenderer _warning;
        private Material _warningMaterial;
        private readonly List<RaycastHit2D> _walls = new();
        private readonly List<BishopBrineProjectile> _projectiles = new();
        public bool HandlesPhaseOne => isActiveAndEnabled && Ready && _boss != null && _boss.Phase == 1;
        public bool Ready => BishopAttackFrames.Ready;
        public bool IsAttacking { get; private set; }
        public BishopAttackKind CurrentAttack { get; private set; }
        public string Facing { get; private set; } = "s";
        public Vector2 LockedDirection { get; private set; } = Vector2.down;
        public Vector2 LockedAim { get; private set; } = Vector2.down;
        public int AnimationFrame => _clip != null ? _clip.FrameAt(_elapsed) : 0;
        public Sprite CurrentSprite => IsAttacking && _clip != null ? _clip.Frames[AnimationFrame] : null;
        public string CurrentMotion => BishopAttackFrames.Name(CurrentAttack) + "_" + Facing;
        public int AttackCount { get; private set; }
        public int SuccessfulHits { get; private set; }
        public int ProjectileCount => _projectiles.Count;
        public float Elapsed => _elapsed;
        public float Windup => _clip?.windup ?? 0;
        public float ActiveDuration => _clip?.active ?? 0;
        public float Duration => _clip?.Duration ?? 0;

        public static BishopP1Attack TryAttach(DrownedPortBoss boss, Health target)
        {
            if (boss == null || !BishopAttackFrames.Ready || boss.GetComponent<EnemyChaser>() == null) return null;
            var result = boss.GetComponent<BishopP1Attack>() ?? boss.gameObject.AddComponent<BishopP1Attack>();
            result._target = target;
            result._targetCollider = target != null ? target.GetComponent<Collider2D>() : null;
            result._targetSan = target != null ? target.GetComponent<SanState>() : null;
            result._blessings = target != null ? target.GetComponent<BlessingCombatRuntime>() : null;
            result._readyAt = Time.time + 2;
            result._contact?.SetBossAttackOwner(result);
            boss.GetComponent<BishopMovement>()?.SetAttackPresentation(result);
            return result;
        }
        private void Awake()
        {
            _boss = GetComponent<DrownedPortBoss>(); _chaser = GetComponent<EnemyChaser>();
            _health = GetComponent<Health>(); _contact = GetComponent<ContactDamage>();
            var owner = new GameObject("Bishop directional attack warning");
            owner.transform.SetParent(transform, false);
            _warning = owner.AddComponent<LineRenderer>();
            _warning.useWorldSpace = true; _warning.loop = true;
            _warning.startWidth = _warning.endWidth = .035f;
            _warningMaterial = new Material(Shader.Find("Sprites/Default"));
            _warning.sharedMaterial = _warningMaterial;
            _warning.startColor = _warning.endColor = new Color(.88f, .54f, .25f, .85f);
            _warning.enabled = false;
        }
        private void OnEnable() { _boss.PhaseChanged += OnPhaseChanged; _health.Died += Suspend; }
        private void OnPhaseChanged(int phase) { if (phase != 1) Suspend(); }
        private bool CanAct => HandlesPhaseOne && _boss.isActiveAndEnabled && _chaser.isActiveAndEnabled &&
            !_health.IsDead && _target != null && !_target.IsDead && _target.gameObject.activeInHierarchy &&
            (_targetSan == null || _targetSan.Current > 0) && (_blessings == null || !_blessings.IsHidden);
        private void Update()
        {
            if (!CanAct) { Suspend(); return; }
            if (Time.deltaTime <= 0) return;
            if (IsAttacking)
            {
                var before = _elapsed;
                _elapsed += Time.deltaTime;
                _warning.enabled = _elapsed < _clip.windup;
                // Crossing checks also preserve the hit event on a long render frame.
                if (before < _clip.windup + _clip.active && _elapsed >= _clip.windup)
                {
                    if (CurrentAttack == BishopAttackKind.BrineCast)
                    { if (!_released) ReleaseBrine(); }
                    else if (!_hit) TryMeleeHit(before, _elapsed);
                }
                if (_elapsed >= _clip.Duration)
                {
                    EndAction();
                    _readyAt = Time.time + repeatDelay;
                }
                return;
            }
            if (!automaticAttacks || Time.time < _readyAt || _projectiles.Count > 0 || _chaser.IsStaggered) return;
            var offset = (Vector2)(_target.transform.position - transform.position);
            if (offset.magnitude > 3.1f || _meleeCount >= 2)
            { if (TryAttack(BishopAttackKind.BrineCast)) _meleeCount = 0; return; }
            var kind = _meleeCount % 2 == 0 ? BishopAttackKind.Sweep : BishopAttackKind.Thrust;
            if (TryAttack(kind) || kind == BishopAttackKind.Thrust && TryAttack(BishopAttackKind.Sweep)) _meleeCount++;
        }
        public bool TryAttack(BishopAttackKind kind)
        {
            if (!CanAct || IsAttacking || Time.time < _readyAt || _projectiles.Count > 0) return false;
            var offset = (Vector2)(_target.transform.position - transform.position);
            var direction = BishopMovementFrames.Direction(offset, null);
            var axis = direction == "n" ? Vector2.up : direction == "s" ? Vector2.down : direction == "w" ? Vector2.left : Vector2.right;
            var reach = kind == BishopAttackKind.Sweep ? sweepReach + .25f : kind == BishopAttackKind.Thrust ? thrustReach : 8;
            if (offset.sqrMagnitude > reach * reach || Blocked(transform.position, _target.transform.position) ||
                kind == BishopAttackKind.Thrust && Vector2.Angle(axis, offset) > 20) return false;
            CurrentAttack = kind; Facing = direction; LockedDirection = axis;
            LockedAim = offset.sqrMagnitude > .0001f ? offset.normalized : axis;
            _clip = BishopAttackFrames.Get(kind, direction);
            if (_clip == null) return false;
            _elapsed = 0; _hit = false; _released = false; IsAttacking = true; AttackCount++;
            _chaser.SetAttackMotionLocked(true); _ownsMotionLock = true;
            ShowWarning();
            return true;
        }
        private void TryMeleeHit(float previousElapsed, float elapsed)
        {
            var origin = (Vector2)transform.position;
            var target = (Vector2)_target.transform.position;
            var closest = _targetCollider != null ? _targetCollider.ClosestPoint(origin) : target;
            if (CurrentAttack == BishopAttackKind.Sweep)
            {
                if (Vector2.Distance(origin, closest) > sweepReach || Vector2.Angle(LockedDirection, target - origin) > 75) return;
                var previous = Mathf.Clamp01((previousElapsed - _clip.windup) / _clip.active);
                var current = Mathf.Clamp01((elapsed - _clip.windup) / _clip.active);
                var mirror = Facing == "w" ? -1 : 1;
                var from = Mathf.Lerp(75, -75, previous) * mirror;
                var to = Mathf.Lerp(75, -75, current) * mirror;
                var angle = Vector2.SignedAngle(LockedDirection, target - origin);
                // Sweep a narrow angular slice between frames, including the player's footprint.
                var padding = _targetCollider != null ? Mathf.Atan2(_targetCollider.bounds.extents.magnitude,
                    Mathf.Max(.1f, Vector2.Distance(origin, target))) * Mathf.Rad2Deg : 5;
                if (angle < Mathf.Min(from, to) - padding || angle > Mathf.Max(from, to) + padding) return;
            }
            else
            {
                var forward = Vector2.Dot(target - origin, LockedDirection);
                if (forward < 0 || forward > thrustReach + .2f) return;
                var point = origin + LockedDirection * Mathf.Clamp(forward, 0, thrustReach);
                closest = _targetCollider != null ? _targetCollider.ClosestPoint(point) : target;
                if (Vector2.Distance(point, closest) > thrustWidth * .5f) return;
            }
            if (Blocked(origin, target)) return;
            var before = _target.ExactCurrent;
            if (!_target.TryApplyDamage(meleeDamage, _health, DamageKind.Direct)) return;
            _hit = true; SuccessfulHits++;
            if (CurrentAttack == BishopAttackKind.Sweep && _target.ExactCurrent < before)
                _targetSan?.ApplyEnvironmentLoss(5, SanSource.EliteHit);
        }
        private bool Blocked(Vector2 from, Vector2 to)
        {
            var offset = to - from;
            Physics2D.Raycast(from, offset.normalized, new ContactFilter2D { useTriggers = false }, _walls, offset.magnitude);
            foreach (var hit in _walls)
                if (hit.collider != null && hit.collider.GetComponentInParent<Health>() == null) return true;
            return false;
        }
        private void ReleaseBrine()
        {
            _released = true;
            var origin = (Vector2)transform.position + LockedDirection * .65f;
            if (Blocked(transform.position, origin)) return;
            var volley = new BishopBrineProjectile.Volley();
            foreach (var angle in new[] { -22f, 0, 22f })
            {
                var direction = (Vector2)(Quaternion.Euler(0, 0, angle) * LockedAim);
                _projectiles.Add(BishopBrineProjectile.Create(this, _health, _target, volley, origin, direction));
            }
        }
        internal void ProjectileEnded(BishopBrineProjectile projectile) => _projectiles.Remove(projectile);
        internal bool ProjectileHit(Health target, BishopBrineProjectile.Volley volley)
        {
            if (!CanAct || volley.Hit) return false;
            if (!target.TryApplyDamage(2, _health, DamageKind.Direct)) return false;
            volley.Hit = true; SuccessfulHits++;
            return true;
        }
        private void ShowWarning()
        {
            var renderer = GetComponent<SpriteRenderer>();
            _warning.sortingLayerID = renderer.sortingLayerID;
            _warning.sortingOrder = renderer.sortingOrder - 1;
            var origin = (Vector2)transform.position;
            if (CurrentAttack == BishopAttackKind.Thrust)
            {
                var side = new Vector2(-LockedDirection.y, LockedDirection.x) * thrustWidth * .5f;
                _warning.positionCount = 4;
                _warning.SetPositions(new[] { (Vector3)(origin + side), (Vector3)(origin + LockedDirection * thrustReach + side),
                    (Vector3)(origin + LockedDirection * thrustReach - side), (Vector3)(origin - side) });
            }
            else
            {
                var angle = CurrentAttack == BishopAttackKind.Sweep ? 75 : 22;
                var axis = CurrentAttack == BishopAttackKind.Sweep ? LockedDirection : LockedAim;
                var reach = CurrentAttack == BishopAttackKind.Sweep ? sweepReach : 1.6f;
                _warning.positionCount = 26;
                _warning.SetPosition(0, origin);
                for (int i = 0; i < 25; i++)
                    _warning.SetPosition(i + 1, origin + (Vector2)(Quaternion.Euler(0, 0, Mathf.Lerp(-angle, angle, i / 24f)) * axis) * reach);
            }
            _warning.enabled = true;
        }
        private void EndAction()
        {
            IsAttacking = false;
            if (_warning != null) _warning.enabled = false;
            if (_ownsMotionLock && _chaser != null) _chaser.SetAttackMotionLocked(false);
            _ownsMotionLock = false;
        }
        public void Suspend()
        {
            EndAction();
            for (int i = _projectiles.Count - 1; i >= 0; i--)
                if (_projectiles[i] != null) _projectiles[i].Cancel();
            _projectiles.Clear();
            _readyAt = Mathf.Max(_readyAt, Time.time + 1.2f);
        }
        private void OnDisable()
        {
            _boss.PhaseChanged -= OnPhaseChanged; _health.Died -= Suspend;
            Suspend();
        }
        private void OnDestroy()
        {
            if (_contact != null) _contact.SetBossAttackOwner(null);
            if (_warningMaterial != null) Destroy(_warningMaterial);
        }
    }
}
