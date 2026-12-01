using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Blessings;
using Whisper.Levels;

namespace Whisper.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    public sealed class EnemyChaser : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Health targetHealth;
        [SerializeField, Min(0f)] private float moveSpeed = 2.25f;
        [SerializeField, Min(0f)] private float stoppingDistance = 0.75f;

        private Rigidbody2D _body;
        private Health _health;
        private BlessingCombatRuntime _targetBlessings;
        private Collider2D _footCollider;
        private CircleCollider2D _circle;
        private RoomNavigation2D _navigation;
        private readonly List<Vector2> _path = new();
        private int _waypoint;
        private float _nextRepath;
        private float _pathRadius;
        public Vector2 Facing { get; private set; } = Vector2.down;
        private Vector2 _knockback;
        private float _staggerUntil;
        private SanState _targetSan;
        private bool _usesAwareness, _alerted;
        public float AlertRadius => 12f * SanGameplayRules.AlertRadiusMultiplier(_targetSan != null ? _targetSan.Current : 100);
        public bool IsAlerted => _alerted;
        private bool _attackMotionLocked;
        private bool _hasSuperArmor;
        private float _retreatDistance;
        private Vector2 _attackApproach;
        private bool _usesAttackApproach;
        private readonly Collider2D[] _approachColliders = new Collider2D[24];
        private readonly RaycastHit2D[] _approachWalls = new RaycastHit2D[24];
        public bool IsStaggered => Time.time < _staggerUntil;

        public void SetAttackMotionLocked(bool locked)
        {
            _attackMotionLocked = locked;
            if (locked && _body != null) _body.linearVelocity = Vector2.zero;
        }
        public bool TrySetAttackApproach(Vector2 offset)
        {
            if (target == null) return false;
            var goal = (Vector2)target.position + offset;
            if (_navigation != null && _navigation.IsConfigured &&
                (!_navigation.IsWalkable(goal, CollisionRadius()) ||
                 !_navigation.HasLineOfSight(goal, target.position, 0))) return false;
            if (_navigation == null || !_navigation.IsConfigured)
            {
                var filter = new ContactFilter2D { useTriggers = false };
                var count = Physics2D.OverlapCircle(goal, CollisionRadius(), filter, _approachColliders);
                for (var i = 0; i < count; i++)
                    if (_approachColliders[i].GetComponentInParent<Health>() == null) return false;
                count = Physics2D.Raycast(target.position, offset.normalized, filter, _approachWalls, offset.magnitude);
                for (var i = 0; i < count; i++)
                    if (_approachWalls[i].collider.GetComponentInParent<Health>() == null) return false;
            }
            _attackApproach = offset; _usesAttackApproach = true;
            return true;
        }
        public void ClearAttackApproach() { _attackApproach = Vector2.zero; _usesAttackApproach = false; }

        public void ConfigureSanAwareness(SanState san, bool enabled)
        { _targetSan = san; _usesAwareness = enabled; _alerted = false; }

        internal void SetSuperArmor() => _hasSuperArmor = true;

        internal void SetRangedSpacing(float preferredRange, float retreatDistance)
        {
            stoppingDistance = preferredRange;
            _retreatDistance = retreatDistance;
        }

        public void ReceiveImpact(Vector2 direction, float force, float stagger)
        {
            if (_hasSuperArmor || _health == null || _health.IsDead) return;
            _knockback = direction.normalized * force;
            _staggerUntil = Mathf.Max(_staggerUntil, Time.time + stagger);
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _footCollider = GetComponent<Collider2D>();
            _circle = _footCollider as CircleCollider2D;
            _navigation = GetComponentInParent<RoomNavigation2D>();
            _targetBlessings=targetHealth!=null?targetHealth.GetComponent<BlessingCombatRuntime>():null;
        }

        private void FixedUpdate()
        {
            if (!CanPursue())
            {
                _body.linearVelocity = Vector2.zero;
                _path.Clear();
                _nextRepath = 0f;
                return;
            }

            var position = _footCollider != null
                ? (Vector2)_footCollider.transform.TransformPoint(_footCollider.offset)
                : _body.position;
            var goal = (Vector2)target.position + (_usesAttackApproach ? _attackApproach : Vector2.zero);
            var offset = goal - position;
            if(offset.sqrMagnitude>.01f) Facing=offset.normalized;
            if (_attackMotionLocked) { _body.linearVelocity = Vector2.zero; return; }
            if (Time.time < _staggerUntil)
            {
                _body.linearVelocity = _knockback;
                _knockback = Vector2.MoveTowards(_knockback, Vector2.zero, 35f * Time.fixedDeltaTime);
                return;
            }
            var hasNavigation = _navigation != null && _navigation.IsConfigured;
            if (!_usesAttackApproach && _retreatDistance > 0 && offset.sqrMagnitude > .01f &&
                offset.sqrMagnitude < _retreatDistance * _retreatDistance)
            {
                var step = offset.normalized * Mathf.Min(moveSpeed * Time.fixedDeltaTime, _retreatDistance - offset.magnitude);
                if (!hasNavigation || _navigation.HasLineOfSight(position, position - step, CollisionRadius()))
                {
                    _body.linearVelocity = -step / Time.fixedDeltaTime;
                    return;
                }
            }
            if (offset.magnitude <= (_usesAttackApproach ? .15f : stoppingDistance) &&
                (!hasNavigation || _navigation.HasLineOfSight(position, goal, 0f)))
            {
                _body.linearVelocity = Vector2.zero;
                return;
            }
            var steering = hasNavigation ? NavigationOffset(position, goal) : offset;
            if (steering.sqrMagnitude > .0001f) Facing = steering.normalized;
            // Clamp travel to the waypoint, so a fixed step cannot overshoot a safe corner.
            _body.linearVelocity = steering.normalized * Mathf.Min(moveSpeed, steering.magnitude / Time.fixedDeltaTime);
        }

        private Vector2 NavigationOffset(Vector2 position, Vector2 goal)
        {
            var radius = CollisionRadius();
            if (!_navigation.IsWalkable(position, radius))
            {
                _path.Clear();
                _nextRepath = 0f;
                return _navigation.TryGetRecoveryPoint(position, radius, out var recovery) ? recovery - position : Vector2.zero;
            }
            if (_navigation.HasLineOfSight(position, goal, radius))
            {
                _path.Clear();
                return goal - position;
            }
            if (Time.time >= _nextRepath || Mathf.Abs(radius - _pathRadius) > .01f)
            {
                _navigation.TryFindPath(position, goal, radius, _path);
                _waypoint = 0;
                _pathRadius = radius;
                _nextRepath = Time.time + .4f;
            }
            if (_waypoint >= _path.Count) return Vector2.zero;
            // Only skip a corner when the entire body can reach the following waypoint.
            while (_waypoint + 1 < _path.Count && _navigation.HasLineOfSight(position, _path[_waypoint + 1], radius))
                _waypoint++;
            if (!_navigation.HasLineOfSight(position, _path[_waypoint], radius))
            {
                _path.Clear();
                return Vector2.zero;
            }
            var offset = _path[_waypoint] - position;
            if (offset.sqrMagnitude < .0004f && _waypoint + 1 == _path.Count) return Vector2.zero;
            return offset;
        }

        private float CollisionRadius()
        {
            if (_circle != null)
            {
                var scale = _circle.transform.lossyScale;
                return _circle.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y));
            }
            return _footCollider != null ? ((Vector2)_footCollider.bounds.extents).magnitude : .3f;
        }

        private void OnTransformParentChanged()
        {
            _navigation = GetComponentInParent<RoomNavigation2D>();
            _path.Clear();
            _nextRepath = 0f;
        }

        private void OnDisable()
        {
            _attackMotionLocked = false;
            ClearAttackApproach();
            _staggerUntil = 0; _knockback = Vector2.zero;
            _path.Clear();
            _nextRepath = 0f;
            if (_body == null)
            {
                _body = GetComponent<Rigidbody2D>();
            }

            if (_body != null)
            {
                _body.linearVelocity = Vector2.zero;
            }
        }

        private bool CanPursue()
        {
            if (target == null || targetHealth == null || _health.IsDead || targetHealth.IsDead ||
                (_targetBlessings != null && _targetBlessings.IsHidden)) return false;
            if (!_usesAwareness || _alerted) return true;
            // Once combat starts the enemy keeps pursuing; low San only broadens initial detection.
            if (_health.Current < _health.Max || Vector2.Distance(transform.position, target.position) <= AlertRadius)
                _alerted = true;
            return _alerted;
        }
    }
}
