using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Levels;

namespace Whisper.Presentation
{
    public enum SanApparitionState
    {
        Hidden = -1,
        Approach = 0,
        Windup = 1,
        Strike = 2,
        Recover = 3
    }

    /// <summary>
    /// A visibly physical but harmless threat. It navigates and commits to attacks without
    /// joining the combat, physics, health, damage or room-wave systems.
    /// The presentation host ticks it and owns its lifetime and visibility.
    /// </summary>
    public sealed class SanApparitionActor : MonoBehaviour
    {
        public const float BodyRadius = .55f;
        public const float AttackRange = 1.8f;
        public const float MinimumPlayerDistance = .78f;
        private const float RepathSeconds = .35f;
        private const float MaximumStepSeconds = .05f;

        private readonly List<Vector2> _path = new();
        private RoomNavigation2D _navigation;
        private RoomPathfinder _fallbackFloor;
        private Transform _root;
        private Func<Vector2, bool> _destinationClear;
        private int _waypoint;
        private float _nextRepath;
        private float _stateTime;
        private float _moveSpeed = 2.1f;
        private float _windupSeconds = .65f;
        private float _strikeSeconds = .28f;
        private float _recoverSeconds = .8f;
        private float _strikeDistance = .72f;
        private float _strikeTravel;
        private Vector2 _lockedFacing = Vector2.down;

        public SanApparitionState State { get; private set; } = SanApparitionState.Hidden;
        public float ActionProgress { get; private set; }
        public float MoveSpeed01 { get; private set; }
        public Vector2 Facing { get; private set; } = Vector2.down;
        public int AttackCount { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public bool IsActive => State != SanApparitionState.Hidden;

        public void Initialize(RoomNavigation2D navigation, RoomPathfinder fallbackFloor,
            Transform root, int creatureType, Func<Vector2, bool> destinationClear = null)
        {
            ResetActor();
            _navigation = navigation;
            _fallbackFloor = fallbackFloor;
            _root = root != null ? root : transform;
            _destinationClear = destinationClear;
            // The drowned form shambles; the witness pauses longer before a faster reach.
            var witness = creatureType == 1;
            _moveSpeed = witness ? 1.9f : 2.15f;
            _windupSeconds = witness ? .82f : .65f;
            _strikeSeconds = witness ? .24f : .3f;
            _recoverSeconds = witness ? .95f : .8f;
            _strikeDistance = witness ? .8f : .68f;
        }

        public void Begin(Vector2 worldPosition, Vector2 targetPosition)
        {
            ResetActor();
            if (_root == null) _root = transform;
            SetPosition(worldPosition);
            var offset = targetPosition - worldPosition;
            if (offset.sqrMagnitude > .0001f) Facing = offset.normalized;
            _lockedFacing = Facing;
            State = SanApparitionState.Approach;
        }

        public void Tick(float deltaTime, Vector2 targetPosition)
        {
            if (!IsActive || _root == null || deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            var start = (Vector2)_root.position;
            var remaining = deltaTime;
            // Check the full foot segment at small steps, including during a long rendered frame.
            while (remaining > .00001f)
            {
                var step = Mathf.Min(remaining, MaximumStepSeconds);
                ElapsedSeconds += step;
                _stateTime += step;
                Step(step, targetPosition);
                remaining -= step;
            }
            var speed = Vector2.Distance(start, _root.position) / deltaTime;
            MoveSpeed01 = Mathf.Clamp01(speed / _moveSpeed);
        }

        public void ResetActor()
        {
            State = SanApparitionState.Hidden;
            ActionProgress = MoveSpeed01 = ElapsedSeconds = 0f;
            AttackCount = 0;
            _stateTime = _nextRepath = _strikeTravel = 0f;
            _waypoint = 0;
            _path.Clear();
            Facing = _lockedFacing = Vector2.down;
        }

        private void Step(float deltaTime, Vector2 target)
        {
            var position = (Vector2)_root.position;
            switch (State)
            {
                case SanApparitionState.Approach:
                    ActionProgress = 0f;
                    var offset = target - position;
                    if (offset.sqrMagnitude <= AttackRange * AttackRange && HasLineOfSight(position, target, 0f))
                    {
                        if (offset.sqrMagnitude > .0001f) Facing = offset.normalized;
                        _lockedFacing = Facing;
                        ChangeState(SanApparitionState.Windup);
                        break;
                    }
                    var steering = NavigationOffset(position, target);
                    if (steering.sqrMagnitude <= .000001f) break;
                    Facing = steering.normalized;
                    var advance = Mathf.Min(_moveSpeed * deltaTime, steering.magnitude);
                    if (HasLineOfSight(position, target, 0f))
                    {
                        var approachRoom = Mathf.Max(0f, offset.magnitude - AttackRange * .9f);
                        advance = Mathf.Min(advance, approachRoom);
                    }
                    if (advance > .00001f) TryMove(Facing * advance, target, true);
                    break;

                case SanApparitionState.Windup:
                    Facing = _lockedFacing;
                    ActionProgress = Mathf.Clamp01(_stateTime / _windupSeconds);
                    if (_stateTime >= _windupSeconds)
                    {
                        _strikeTravel = 0f;
                        AttackCount++;
                        ChangeState(SanApparitionState.Strike);
                    }
                    break;

                case SanApparitionState.Strike:
                    Facing = _lockedFacing;
                    ActionProgress = Mathf.Clamp01(_stateTime / _strikeSeconds);
                    // A committed forward reach gives the swing weight; it cannot carry the
                    // apparition through the player, an interactable or the room geometry.
                    var desiredTravel = _strikeDistance * (1f - Mathf.Pow(1f - ActionProgress, 2f));
                    var travel = Mathf.Max(0f, desiredTravel - _strikeTravel);
                    if (travel > .00001f) TryMove(_lockedFacing * travel, target, false);
                    _strikeTravel = desiredTravel;
                    if (_stateTime >= _strikeSeconds) ChangeState(SanApparitionState.Recover);
                    break;

                case SanApparitionState.Recover:
                    Facing = _lockedFacing;
                    ActionProgress = Mathf.Clamp01(_stateTime / _recoverSeconds);
                    if (_stateTime >= _recoverSeconds) ChangeState(SanApparitionState.Approach);
                    break;
            }
        }

        private Vector2 NavigationOffset(Vector2 position, Vector2 target)
        {
            if (!IsWalkable(position, BodyRadius))
            {
                ClearPath();
                return Vector2.zero;
            }
            if (HasLineOfSight(position, target, BodyRadius))
            {
                _path.Clear();
                return target - position;
            }
            if (ElapsedSeconds >= _nextRepath)
            {
                FindPath(position, target);
                _waypoint = 0;
                _nextRepath = ElapsedSeconds + RepathSeconds;
            }
            if (_waypoint >= _path.Count) return Vector2.zero;
            while (_waypoint + 1 < _path.Count && HasLineOfSight(position, _path[_waypoint + 1], BodyRadius))
                _waypoint++;
            if (!HasLineOfSight(position, _path[_waypoint], BodyRadius))
            {
                ClearPath();
                return Vector2.zero;
            }
            var offset = _path[_waypoint] - position;
            if (offset.sqrMagnitude < .0004f && _waypoint + 1 == _path.Count) return Vector2.zero;
            return offset;
        }

        private bool TryMove(Vector2 displacement, Vector2 player, bool allowSidestep)
        {
            var position = (Vector2)_root.position;
            if (TryMoveTo(position + displacement, player)) return true;
            if (!allowSidestep) return false;
            // Real enemies and investigation objects may temporarily occupy the cached path.
            // Try a local shoulder step without changing any physical collision state.
            var sign = Vector2.Dot(new Vector2(-displacement.y, displacement.x), player - position) >= 0f ? 1f : -1f;
            for (var attempt = 0; attempt < 4; attempt++)
            {
                var angle = (attempt < 2 ? 55f : 85f) * (attempt % 2 == 0 ? sign : -sign) * Mathf.Deg2Rad;
                var cosine = Mathf.Cos(angle);
                var sine = Mathf.Sin(angle);
                var side = new Vector2(displacement.x * cosine - displacement.y * sine,
                    displacement.x * sine + displacement.y * cosine);
                if (!TryMoveTo(position + side, player)) continue;
                Facing = side.normalized;
                return true;
            }
            return false;
        }

        private bool TryMoveTo(Vector2 destination, Vector2 player)
        {
            var origin = (Vector2)_root.position;
            if (Vector2.Distance(destination, player) < MinimumPlayerDistance ||
                !IsWalkable(destination, BodyRadius) || !HasLineOfSight(origin, destination, BodyRadius) ||
                (_destinationClear != null && !_destinationClear(destination))) return false;
            SetPosition(destination);
            return true;
        }

        private bool IsWalkable(Vector2 point, float radius)
            => _navigation != null && _navigation.IsConfigured
                ? _navigation.IsWalkable(point, radius)
                : _fallbackFloor?.IsWalkable(point, radius) == true;

        private bool HasLineOfSight(Vector2 from, Vector2 to, float radius)
            => _navigation != null && _navigation.IsConfigured
                ? _navigation.HasLineOfSight(from, to, radius)
                : _fallbackFloor?.HasLineOfSight(from, to, radius) == true;

        private void FindPath(Vector2 from, Vector2 to)
        {
            if (_navigation != null && _navigation.IsConfigured)
                _navigation.TryFindPath(from, to, BodyRadius, _path);
            else if (_fallbackFloor != null)
                _fallbackFloor.TryFindPath(from, to, BodyRadius, _path);
            else _path.Clear();
        }

        private void ClearPath()
        {
            _path.Clear();
            _waypoint = 0;
            _nextRepath = 0f;
        }

        private void ChangeState(SanApparitionState state)
        {
            State = state;
            _stateTime = 0f;
            ActionProgress = 0f;
            if (state == SanApparitionState.Approach) ClearPath();
        }

        private void SetPosition(Vector2 position)
            => _root.position = new Vector3(position.x, position.y, _root.position.z);

        private void OnDisable() => ResetActor();
    }
}
