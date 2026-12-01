using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    public enum BishopP2AttackKind { DoubleSweep, Tentacle, Tide, Bell }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(DrownedPortBoss), typeof(EnemyChaser), typeof(Health))]
    public sealed class BishopP2Attack : MonoBehaviour
    {
        [SerializeField] private bool automaticAttacks = true;
        [SerializeField, Min(.1f)] private float sweepReach = 2.7f;
        [SerializeField, Min(.1f)] private float repeatDelay = .7f;
        private static readonly Vector3 TentacleEruptionScale = new(1.7f, 2.6f, 1f);
        private const float TentacleRadius = .65f, BellRange = 8f;
        // The cathedral ground details end at -4800; water stays below foot-sorted actors and columns.
        private const int WaterSortingOrder = -4700;
        private DrownedPortBoss _boss;
        private EnemyChaser _chaser;
        private Health _health, _target;
        private Collider2D _targetCollider;
        private PlayerController _controller;
        private SanState _san;
        private BlessingCombatRuntime _blessings;
        private ContactDamage _contact;
        private SpriteRenderer _renderer;
        private BishopArenaSafety _arena;
        private BishopP2AttackFrames.Clip _clip;
        private float _elapsed, _windup, _readyAt, _lastTide = -20, _lastBell = -20;
        private float _tideAge = -1, _tentacleAge = -1, _bellAge = -1;
        private bool _firstHit, _secondHit, _released, _ownsMotionLock, _slowing;
        private int _selection;
        private LineRenderer _warning;
        private Material _material;
        private WorldEffect _tentacle, _tide, _bell;
        private Rect _plannedTide;
        private sealed class WorldEffect
        {
            public float Scale;
            public GameObject Root;
            public SpriteRenderer Renderer;
            public BishopP2AttackFrames.Clip Clip;
            public string Name;
            public BishopWaterSurface Water;
            public bool UsesWater;
        }
        public bool HandlesPhaseTwo => isActiveAndEnabled && _boss != null && _boss.Phase == 2 && !_boss.ResourcesPreparing && BishopP2AttackFrames.Ready;
        public bool IsAttacking { get; private set; }
        public BishopP2AttackKind CurrentAttack { get; private set; }
        public string Facing { get; private set; } = "s";
        public Vector2 LockedDirection { get; private set; } = Vector2.down;
        public Vector2 LockedTarget { get; private set; }
        public Vector2 BellCoverPosition { get; private set; }
        public Rect TideRect { get; private set; }
        public bool HasTide => _tideAge >= 0;
        public bool HasTentacle => _tentacleAge >= 0;
        public int ActiveEffects => (_tentacleAge >= 0 ? 1 : 0) + (_tideAge >= 0 ? 1 : 0) + (_bellAge >= 0 ? 1 : 0);
        public int AttackCount { get; private set; }
        public int SuccessfulHits { get; private set; }
        public float Elapsed => _elapsed;
        public float Windup => _windup;
        public float Duration => _clip?.Duration(_windup) ?? 0;
        public int AnimationFrame => _clip?.FrameAt(_elapsed, _windup) ?? 0;
        public Sprite CurrentSprite => IsAttacking ? _clip.Frames[AnimationFrame] : null;
        public string CurrentMotion => BishopP2AttackFrames.Name(CurrentAttack) + "_" + Facing;
        public static BishopP2Attack TryAttach(DrownedPortBoss boss, Health target, bool prepareResources = true)
        {
            if (boss == null || !boss.TryGetComponent<EnemyChaser>(out _) || prepareResources && !BishopP2AttackFrames.Ready) return null;
            var attack = boss.GetComponent<BishopP2Attack>() ?? boss.gameObject.AddComponent<BishopP2Attack>();
            attack._target = target;
            attack._targetCollider = target != null ? target.GetComponent<Collider2D>() : null;
            attack._controller = target != null ? target.GetComponent<PlayerController>() : null;
            attack._san = target != null ? target.GetComponent<SanState>() : null;
            attack._blessings = target != null ? target.GetComponent<BlessingCombatRuntime>() : null;
            attack._contact?.SetBossPhaseTwoAttackOwner(attack);
            boss.GetComponent<BishopMovement>()?.SetPhaseTwoAttackPresentation(attack);
            attack._readyAt = Time.time + 2;
            return attack;
        }
        private void Awake()
        {
            _boss = GetComponent<DrownedPortBoss>(); _chaser = GetComponent<EnemyChaser>();
            _health = GetComponent<Health>(); _contact = GetComponent<ContactDamage>(); _renderer = GetComponent<SpriteRenderer>();
            _arena = new BishopArenaSafety(GetComponentInParent<RoomNavigation2D>());
            _tentacle = CreateEffect("tentacle"); _tide = CreateEffect("tide"); _bell = CreateEffect("bell");
            var warning = new GameObject("Bishop P2 action warning"); warning.transform.SetParent(transform, false);
            _warning = warning.AddComponent<LineRenderer>();
            _warning.useWorldSpace = true; _warning.loop = true; _warning.positionCount = 26;
            _warning.startWidth = _warning.endWidth = .10f;
            _material = new Material(Shader.Find("Sprites/Default")); _warning.sharedMaterial = _material;
            _warning.startColor = _warning.endColor = new Color(.88f, .57f, .3f, .85f);
            _warning.sortingLayerID = _renderer.sortingLayerID; _warning.enabled = false;
            warning.AddComponent<PixelFxLine>();
        }
        private WorldEffect CreateEffect(string name)
        {
            var root = new GameObject("Bishop P2 " + name + " effect");
            root.transform.SetParent(transform.parent, false);
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = _renderer.sortingLayerID; renderer.enabled = false;
            return new WorldEffect { Root = root, Renderer = renderer, Name = name,
                Water = name == "tide" || name == "bell" ? root.AddComponent<BishopWaterSurface>() : null };
        }
        private void OnEnable() { _boss.PhaseChanged += PhaseChanged; _health.Died += Suspend; }
        private void PhaseChanged(int phase) { Suspend(); }
        private bool CanAct => HandlesPhaseTwo && _boss.isActiveAndEnabled && _chaser.isActiveAndEnabled && !_health.IsDead &&
            _target != null && !_target.IsDead && _target.gameObject.activeInHierarchy && (_san == null || _san.Current > 0) &&
            (_blessings == null || !_blessings.IsHidden);
        private void Update()
        {
            if (!CanAct) { Suspend(); return; }
            if (Time.deltaTime <= 0) return;
            UpdateEffects(Time.deltaTime);
            if (IsAttacking)
            {
                var previous = _elapsed; _elapsed += Time.deltaTime;
                _warning.enabled = ShowsRangeWarning && _elapsed < _windup;
                if (CurrentAttack == BishopP2AttackKind.DoubleSweep)
                {
                    Sweep(previous, _elapsed, 1, ref _firstHit, false);
                    if (!IsAttacking || !CanAct) return;
                    Sweep(previous, _elapsed, 3, ref _secondHit, true);
                }
                else if (CurrentAttack == BishopP2AttackKind.Tentacle)
                {
                    float start = _windup + .2f;
                    if (!_firstHit && previous < start + .18f && _elapsed >= start)
                    {
                        var nearest = _targetCollider != null ? _targetCollider.ClosestPoint(LockedTarget) : (Vector2)_target.transform.position;
                        if (Vector2.Distance(nearest, LockedTarget) <= TentacleRadius && !_arena.Blocked(LockedTarget, _target.transform.position))
                            Hit(ref _firstHit, 6);
                    }
                }
                else if (!_released && _elapsed >= _windup)
                {
                    _released = true;
                    if (CurrentAttack == BishopP2AttackKind.Tide)
                    {
                        // Recheck geometry after the windup; newly occupied or blocked areas are discarded.
                        if (_arena.TryTide(transform.position, LockedTarget, LockedDirection, TargetRadius, out var rect))
                        { TideRect = rect; _tideAge = 0; PlaceWater(_tide, rect, false); }
                    }
                    else
                    {
                        _bellAge = 0;
                        PlaceWater(_bell, new Rect((Vector2)transform.position - Vector2.one * BellRange,
                            Vector2.one * (BellRange * 2)), true);
                        if (_san != null && Vector2.Distance(transform.position, _target.transform.position) <= BellRange &&
                            !_arena.Blocked(transform.position, _target.transform.position))
                        { _san.ApplyEnvironmentLoss(8, SanSource.Anomaly); SuccessfulHits++; }
                    }
                }
                if (!IsAttacking || !CanAct) return;
                if (_elapsed >= Duration) { EndAction(); _readyAt = Time.time + repeatDelay; }
                return;
            }
            if (!automaticAttacks || Time.time < _readyAt || _tentacleAge >= 0 || _bellAge >= 0 || _chaser.IsStaggered) return;
            float distance = Vector2.Distance(transform.position, _target.transform.position);
            var preferred = distance < 2.9f && _selection % 2 == 0 ? BishopP2AttackKind.DoubleSweep :
                _selection % 3 == 0 ? BishopP2AttackKind.Tide : _selection % 3 == 1 ? BishopP2AttackKind.Tentacle : BishopP2AttackKind.Bell;
            if (TryAttack(preferred) || preferred != BishopP2AttackKind.Tentacle && TryAttack(BishopP2AttackKind.Tentacle) ||
                distance < 2.9f && TryAttack(BishopP2AttackKind.DoubleSweep)) _selection++;
            else _readyAt = Time.time + .35f;
        }
        private float TargetRadius => _targetCollider != null ? Mathf.Max(.15f, Mathf.Min(_targetCollider.bounds.extents.x, _targetCollider.bounds.extents.y)) : .25f;
        public bool TryAttack(BishopP2AttackKind kind)
        {
            if (!CanAct || IsAttacking || Time.time < _readyAt || _tentacleAge >= 0 || _bellAge >= 0) return false;
            var offset = (Vector2)(_target.transform.position - transform.position);
            float reach = kind == BishopP2AttackKind.DoubleSweep ? sweepReach + .2f : 8;
            if (offset.sqrMagnitude > reach * reach || _arena.Blocked(transform.position, _target.transform.position)) return false;
            string facing = BishopMovementFrames.Direction(offset, null);
            var axis = facing == "n" ? Vector2.up : facing == "s" ? Vector2.down : facing == "w" ? Vector2.left : Vector2.right;
            var clip = BishopP2AttackFrames.Get(kind, facing);
            if (clip == null) return false;
            float windup = clip.parts[0].duration;
            if (kind == BishopP2AttackKind.Tide)
            {
                if (HasTide || Time.time - _lastTide < 8 || !_arena.TryTide(transform.position, _target.transform.position, axis, TargetRadius, out _plannedTide)) return false;
                _lastTide = Time.time;
            }
            if (kind == BishopP2AttackKind.Bell)
            {
                float speed = _controller != null ? _controller.MoveSpeed * Mathf.Min(_controller.EnvironmentMoveMultiplier, HasTide ? .75f : 1f) : 5;
                if (Time.time - _lastBell < 8 || !_arena.TryCover(transform.position, _target.transform.position, TargetRadius,
                    speed, HasTide ? TideRect : null, out var cover, out windup)) return false;
                BellCoverPosition = cover; _lastBell = Time.time;
            }
            CurrentAttack = kind; Facing = facing; LockedDirection = axis; LockedTarget = _target.transform.position;
            _clip = clip; _windup = windup; _elapsed = 0; _firstHit = _secondHit = _released = false;
            IsAttacking = true; AttackCount++;
            _chaser.SetAttackMotionLocked(true); _ownsMotionLock = true;
            if (kind == BishopP2AttackKind.Tentacle) { _tentacleAge = 0; Place(_tentacle, LockedTarget, TentacleRadius * 2); }
            ShowWarning(); return true;
        }
        private void Sweep(float previous, float elapsed, int part, ref bool hit, bool reverse)
        {
            float start = _clip.Start(part, _windup), duration = _clip.parts[part].duration;
            if (hit || previous >= start + duration || elapsed < start) return;
            var origin = (Vector2)transform.position;
            var target = (Vector2)_target.transform.position;
            var closest = _targetCollider != null ? _targetCollider.ClosestPoint(origin) : target;
            if (Vector2.Distance(origin, closest) > sweepReach || Vector2.Angle(LockedDirection, target - origin) > 75 || _arena.Blocked(origin, target)) return;
            float mirror = (Facing == "w" ? -1 : 1) * (reverse ? -1 : 1);
            float a = Mathf.Lerp(75, -75, Mathf.Clamp01((previous - start) / duration)) * mirror;
            float b = Mathf.Lerp(75, -75, Mathf.Clamp01((elapsed - start) / duration)) * mirror;
            float padding = Mathf.Atan2(TargetRadius, Mathf.Max(.1f, Vector2.Distance(origin, target))) * Mathf.Rad2Deg;
            float angle = Vector2.SignedAngle(LockedDirection, target - origin);
            if (angle >= Mathf.Min(a, b) - padding && angle <= Mathf.Max(a, b) + padding) Hit(ref hit, 5);
        }
        private void Hit(ref bool hit, int san)
        {
            float before = _target.ExactCurrent;
            if (!_target.TryApplyDamage(2, _health, DamageKind.Direct,
                CurrentAttack == BishopP2AttackKind.Tentacle ? FatalAttack.BishopTentacle : FatalAttack.BishopDoubleSweep)) return;
            hit = true; SuccessfulHits++;
            if (_target.ExactCurrent < before) _san?.ApplyEnvironmentLoss(san, SanSource.EliteHit);
        }
        private void Place(WorldEffect effect, Vector2 position, float width)
        {
            effect.Clip ??= BishopP2AttackFrames.Effect(effect.Name);
            effect.Root.transform.position = position;
            float scale = width / Mathf.Max(.1f, effect.Clip.widthPixels / 96f);
            effect.Scale = scale;
            effect.Root.transform.localScale = Vector3.one * scale;
            effect.Renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(position.y, 1000, 100) - 1;
            effect.Renderer.enabled = true; effect.Renderer.sprite = effect.Clip.Frames[0];
        }
        private void PlaceWater(WorldEffect effect, Rect footprint, bool bell)
        {
            effect.Clip ??= BishopP2AttackFrames.Effect(effect.Name);
            int order = WaterSortingOrder;
            effect.UsesWater = bell
                ? effect.Water.ShowBell(footprint.center, BellRange, effect.Clip.Duration(), _renderer.sortingLayerID, order)
                : effect.Water.ShowTide(footprint, LockedDirection, _renderer.sortingLayerID, order);
            if (effect.UsesWater) effect.Renderer.enabled = false;
            else
            {
                Place(effect, footprint.center, footprint.width);
                effect.Renderer.sortingOrder = order;
            }
        }
        private static void HideEffect(WorldEffect effect)
        {
            if (effect == null) return;
            effect.Renderer.enabled = false;
            effect.Water?.Hide();
        }
        private void UpdateEffects(float delta)
        {
            if (_tentacleAge >= 0)
            {
                _tentacleAge += delta;
                if (_tentacleAge >= _tentacle.Clip.Duration()) { _tentacleAge = -1; _tentacle.Renderer.enabled = false; }
                else
                {
                    int frame = _tentacle.Clip.FrameAt(_tentacleAge);
                    // Eruption frames share the ground pivot with the locked warning ring.
                    bool erupting = frame >= _tentacle.Clip.parts[0].frames;
                    _tentacle.Root.transform.localScale = (erupting ? TentacleEruptionScale : Vector3.one) * _tentacle.Scale;
                    _tentacle.Renderer.sprite = _tentacle.Clip.Frames[frame];
                }
            }
            if (_bellAge >= 0)
            {
                _bellAge += delta;
                if (_bellAge >= _bell.Clip.Duration()) { _bellAge = -1; HideEffect(_bell); }
                else if (_bell.UsesWater) _bell.Water.SetAge(_bellAge);
                else _bell.Renderer.sprite = _bell.Clip.Frames[_bell.Clip.FrameAt(_bellAge)];
            }
            if (_tideAge >= 0)
            {
                _tideAge += delta;
                if (_tideAge >= 5) { _tideAge = -1; HideEffect(_tide); }
                else if (_tide.UsesWater) _tide.Water.SetAge(_tideAge);
                else
                {
                    float age = _tideAge < .4f ? _tideAge : _tideAge < 4.6f ? .41f : 1.4f + _tideAge - 4.6f;
                    _tide.Renderer.sprite = _tide.Clip.Frames[_tide.Clip.FrameAt(age)];
                }
            }
            bool slowing = _tideAge >= .4f && _tideAge < 4.6f && TideRect.Contains(_target.transform.position);
            if (_controller != null && slowing != _slowing)
            { if (slowing) _controller.SetMoveSpeedModifier(this, .75f); else _controller.RemoveMoveSpeedModifier(this); }
            _slowing = slowing;
        }
        private bool ShowsRangeWarning => CurrentAttack == BishopP2AttackKind.Bell || CurrentAttack == BishopP2AttackKind.Tide;

        private void ShowWarning()
        {
            if (!ShowsRangeWarning) return;
            _warning.sortingOrder = WaterSortingOrder + 1;
            if (CurrentAttack == BishopP2AttackKind.Tide)
            {
                _warning.positionCount = 4;
                _warning.SetPosition(0, _plannedTide.min);
                _warning.SetPosition(1, new Vector2(_plannedTide.xMax, _plannedTide.yMin));
                _warning.SetPosition(2, _plannedTide.max);
                _warning.SetPosition(3, new Vector2(_plannedTide.xMin, _plannedTide.yMax));
            }
            else
            {
                _warning.positionCount = 48;
                for (int i = 0; i < _warning.positionCount; i++)
                {
                    float angle = i * 2f * Mathf.PI / _warning.positionCount;
                    _warning.SetPosition(i, (Vector2)transform.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * BellRange);
                }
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
            EndAction(); _tentacleAge = _tideAge = _bellAge = -1;
            HideEffect(_tentacle); HideEffect(_tide); HideEffect(_bell);
            _controller?.RemoveMoveSpeedModifier(this); _slowing = false;
            _readyAt = Mathf.Max(_readyAt, Time.time + 1.2f);
        }
        private void OnDisable() { _boss.PhaseChanged -= PhaseChanged; _health.Died -= Suspend; Suspend(); }
        private void OnDestroy()
        {
            if (_contact != null) _contact.SetBossPhaseTwoAttackOwner(null);
            if (_tentacle != null) Destroy(_tentacle.Root);
            if (_tide != null) Destroy(_tide.Root);
            if (_bell != null) Destroy(_bell.Root);
            if (_material != null) Destroy(_material);
        }
    }
}
