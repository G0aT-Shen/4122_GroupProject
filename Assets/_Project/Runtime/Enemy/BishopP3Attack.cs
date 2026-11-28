using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    public enum BishopP3AttackKind { Sweep, ClawRend, Pounce, Gaze }

    [DefaultExecutionOrder(50)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DrownedPortBoss), typeof(EnemyChaser), typeof(Health))]
    public sealed class BishopP3Attack : MonoBehaviour
    {
        [SerializeField] private bool automaticAttacks = true;
        [SerializeField, Min(.1f)] private float sweepReach = 3.2f, clawReach = 2.2f;
        private const float LandingRadius = 1.25f;
        private DrownedPortBoss _boss;
        private EnemyChaser _chaser;
        private Health _health, _target;
        private Collider2D _collider, _targetCollider;
        private Rigidbody2D _body;

        private SanState _san;
        private BlessingCombatRuntime _blessings;
        private ContactDamage _contact;
        private SpriteRenderer _renderer, _effect;
        private BishopArenaSafety _arena;
        private BishopP3AttackFrames.Clip _clip;
        private LineRenderer _heart;
        private Material _material;
        private GameObject _effectRoot;
        private float _elapsed, _readyAt, _lastGaze = -20, _gazeDebt, _impactAge = -1, _heartPulseUntil;
        private bool _firstHit, _secondHit, _ownsLock, _landed, _impactStarted, _ignoringPlayer, _ownedIgnore;
        private int _selection, _meleesSinceWindow, _gazeLoss;
        private Vector2 _launch;
        public bool HandlesPhaseThree => isActiveAndEnabled && BishopP3AttackFrames.Ready && _boss != null && _boss.Phase == 3;
        public bool IsAttacking { get; private set; }
        public BishopP3AttackKind CurrentAttack { get; private set; }
        public string Facing { get; private set; } = "s";
        public Vector2 LockedDirection { get; private set; } = Vector2.down;
        public Vector2 LockedTarget { get; private set; }
        public Vector2 LockedLanding { get; private set; }
        public bool UsedStationaryPounce { get; private set; }
        public int AttackCount { get; private set; }
        public int SuccessfulHits { get; private set; }
        public int HeartHits { get; private set; }
        public int GazeLossThisAttack => _gazeLoss;
        public float Elapsed => _elapsed;
        public float Duration => _clip?.Duration() ?? 0;
        public float Windup => _clip?.parts[0].duration ?? 0;
        public bool HeartOpen => IsAttacking && CurrentAttack == BishopP3AttackKind.Pounce &&
            _elapsed >= _clip.Start(5) && _elapsed < _clip.Start(6);
        public bool IsGazing => IsAttacking && CurrentAttack == BishopP3AttackKind.Gaze &&
            _elapsed >= Windup && _elapsed < _clip.Start(2);
        public bool HasEffect => _effect != null && _effect.enabled;
        public int AnimationFrame => _clip?.FrameAt(_elapsed) ?? 0;
        public Sprite CurrentSprite => IsAttacking ? _clip.Frames[AnimationFrame] : null;
        public string CurrentMotion { get; private set; } = "idle_s";
        // Combat is on the foot plane; this is the ground projection of the front chest.
        public Vector2 HeartContactPoint => (Vector2)transform.position + LockedDirection * .55f;
        public Vector2 HeartVisualPoint => transform.TransformPoint(new Vector3(Facing == "e" ? 32f / 96 : Facing == "w" ? -32f / 96 : 0, 72f / 96, 0));
        public static BishopP3Attack TryAttach(DrownedPortBoss boss, Health target)
        {
            if (boss == null || !BishopP3AttackFrames.Ready || !boss.TryGetComponent<EnemyChaser>(out _)) return null;
            var action = boss.GetComponent<BishopP3Attack>() ?? boss.gameObject.AddComponent<BishopP3Attack>();
            action._target = target;
            action._targetCollider = target != null ? target.GetComponent<Collider2D>() : null;

            action._san = target != null ? target.GetComponent<SanState>() : null;
            action._blessings = target != null ? target.GetComponent<BlessingCombatRuntime>() : null;
            action._contact?.SetBossPhaseThreeAttackOwner(action);
            boss.GetComponent<BishopMovement>()?.SetPhaseThreeAttackPresentation(action);
            action._readyAt = Time.time + 2;
            return action;
        }
        private void Awake()
        {
            _boss = GetComponent<DrownedPortBoss>(); _health = GetComponent<Health>(); _chaser = GetComponent<EnemyChaser>();
            _body = GetComponent<Rigidbody2D>(); _collider = GetComponent<Collider2D>();
            _contact = GetComponent<ContactDamage>(); _renderer = GetComponent<SpriteRenderer>();
            _arena = new BishopArenaSafety(GetComponentInParent<RoomNavigation2D>());
            _material = new Material(Shader.Find("Sprites/Default"));

            _heart = CreateLine("P3 visible heart window", .035f);
            _effectRoot = new GameObject("Bishop P3 fixed landing effect"); _effectRoot.transform.SetParent(transform.parent, false);
            _effect = _effectRoot.AddComponent<SpriteRenderer>(); _effect.sortingLayerID = _renderer.sortingLayerID; _effect.enabled = false;
        }
        private LineRenderer CreateLine(string name, float width)
        {
            var root = new GameObject(name); root.transform.SetParent(transform, false);
            var line = root.AddComponent<LineRenderer>(); line.useWorldSpace = true; line.loop = true;
            line.startWidth = line.endWidth = width; line.sharedMaterial = _material;
            line.sortingLayerID = _renderer.sortingLayerID; line.enabled = false;
            line.startColor = line.endColor = new Color(.85f, .57f, .28f, .85f);
            return line;
        }
        private void OnEnable()
        { _boss.PhaseChanged += PhaseChanged; _health.Died += Suspend; _readyAt = Time.time + 2; }
        private void PhaseChanged(int phase) { Suspend(); _meleesSinceWindow = 0; }
        private bool CanAct => HandlesPhaseThree && _boss.isActiveAndEnabled && _chaser.isActiveAndEnabled && !_health.IsDead &&
            _target != null && !_target.IsDead && _target.gameObject.activeInHierarchy && (_san == null || _san.Current > 0) &&
            (_blessings == null || !_blessings.IsHidden);
        private float BodyRadius => _collider != null ? Mathf.Max(_collider.bounds.extents.x, _collider.bounds.extents.y) : .8f;
        private float TargetRadius => _targetCollider != null ? Mathf.Min(_targetCollider.bounds.extents.x, _targetCollider.bounds.extents.y) : .48f;
        public float LandingHalfHeight
        {
            get
            {
                var warning = BishopP3AttackFrames.Effect("warning");
                return LandingRadius * warning.heightPixels / Mathf.Max(1, warning.widthPixels);
            }
        }
        private void Update()
        {
            if (!CanAct) { Suspend(); return; }
            if (Time.deltaTime <= 0) return;
            UpdateImpact();
            if (!IsAttacking)
            {
                if (!automaticAttacks || Time.time < _readyAt || _chaser.IsStaggered || HasEffect) return;
                float distance = Vector2.Distance(transform.position, _target.transform.position);
                var kind = _meleesSinceWindow >= 2 ? BishopP3AttackKind.Pounce :
                    _selection % 4 == 3 && Time.time - _lastGaze >= 8 ? BishopP3AttackKind.Gaze :
                    distance <= 2.5f && _selection % 2 == 1 ? BishopP3AttackKind.ClawRend :
                    distance <= 3.4f ? BishopP3AttackKind.Sweep : BishopP3AttackKind.Pounce;
                if (TryAttack(kind)) _selection++; else _readyAt = Time.time + .35f;
                return;
            }
            float previous = _elapsed; _elapsed += Time.deltaTime;

            if (CurrentAttack == BishopP3AttackKind.Sweep) Melee(previous, 1, sweepReach, 85, false, ref _firstHit, 3, 5);
            else if (CurrentAttack == BishopP3AttackKind.ClawRend)
            {
                Melee(previous, 1, clawReach, 65, false, ref _firstHit, 2, 0);
                if (IsAttacking && CanAct) Melee(previous, 3, clawReach, 65, true, ref _secondHit, 2, 0);
            }
            else if (CurrentAttack == BishopP3AttackKind.Pounce) UpdatePounce(previous);
            else UpdateGaze(previous);
            if (!IsAttacking || !CanAct) return;
            UpdateHeart();
            if (_elapsed >= Duration)
            {
                if (CurrentAttack == BishopP3AttackKind.Sweep || CurrentAttack == BishopP3AttackKind.ClawRend) _meleesSinceWindow++;
                if (CurrentAttack == BishopP3AttackKind.Pounce) _meleesSinceWindow = 0;
                EndAction(); _readyAt = Time.time + .7f;
            }
        }
        public bool TryAttack(BishopP3AttackKind kind)
        {
            if (!CanAct || IsAttacking || Time.time < _readyAt || HasEffect) return false;
            var offset = (Vector2)(_target.transform.position - transform.position);
            float range = kind == BishopP3AttackKind.Sweep ? sweepReach + .2f : kind == BishopP3AttackKind.ClawRend ? clawReach + .2f : DrownedPortBoss.GazeRange;
            if (offset.sqrMagnitude > range * range || _arena.Blocked(transform.position, _target.transform.position)) return false;
            if (kind == BishopP3AttackKind.Gaze && (_san == null || Time.time - _lastGaze < 8)) return false;
            Facing = BishopMovementFrames.Direction(offset, null);
            LockedDirection = Facing == "n" ? Vector2.up : Facing == "s" ? Vector2.down : Facing == "e" ? Vector2.right : Vector2.left;
            _clip = BishopP3AttackFrames.Get(kind, Facing); if (_clip == null) return false;
            CurrentAttack = kind; CurrentMotion = BishopP3AttackFrames.Name(kind) + "_" + Facing;
            LockedTarget = _target.transform.position; _launch = _body.position;
            LockedLanding = _launch; UsedStationaryPounce = false;
            if (kind == BishopP3AttackKind.Pounce)
            {
                UsedStationaryPounce = !_arena.TryPounce(_launch, LockedTarget, BodyRadius, out var landing);
                LockedLanding = UsedStationaryPounce ? _launch : landing;

            }
            if (kind == BishopP3AttackKind.Gaze) _lastGaze = Time.time;
            _elapsed = 0; _gazeDebt = 0; _gazeLoss = 0; _firstHit = _secondHit = _landed = _impactStarted = false;
            IsAttacking = true; AttackCount++; _chaser.SetAttackMotionLocked(true); _ownsLock = true;
            return true;
        }
        private void FixedUpdate()
        {
            if (!CanAct || !IsAttacking || CurrentAttack != BishopP3AttackKind.Pounce || _landed || _elapsed < Windup) return;
            IgnorePlayer();
            float t = Mathf.Clamp01((_elapsed + Time.fixedDeltaTime - Windup) / _clip.parts[1].duration);
            var desired = Vector2.Lerp(_launch, LockedLanding, t);
            var safe = _arena.SafePounceStep(_body.position, desired, BodyRadius);
            if (Vector2.Distance(safe, desired) > .015f) { LockedLanding = safe; _landed = true; }
            _body.MovePosition(safe);
            if (t >= 1) _landed = true;
        }
        private void IgnorePlayer()
        {
            if (_ignoringPlayer || _collider == null || _targetCollider == null) return;
            _ownedIgnore = !Physics2D.GetIgnoreCollision(_collider, _targetCollider);
            if (_ownedIgnore) Physics2D.IgnoreCollision(_collider, _targetCollider, true);
            _ignoringPlayer = true;
        }
        private void RestoreCollision()
        {
            if (_ignoringPlayer && _ownedIgnore && _collider != null && _targetCollider != null) Physics2D.IgnoreCollision(_collider, _targetCollider, false);
            _ignoringPlayer = _ownedIgnore = false;
        }
        private void UpdatePounce(float previous)
        {
            float landingAt = _clip.Start(2);
            if (_elapsed < landingAt || !_landed) return;
            if (!_impactStarted)
            {
                _impactStarted = true; _impactAge = 0; RestoreCollision();
                PlaceEffect(BishopP3AttackFrames.Effect("impact"), _body.position, LandingRadius * 2);
            }
            if (_firstHit || previous >= landingAt + _clip.parts[2].duration) return;
            var nearest = _targetCollider != null ? _targetCollider.ClosestPoint(_body.position) : (Vector2)_target.transform.position;
            var distance = nearest - _body.position;
            var ellipse = new Vector2(distance.x / LandingRadius, distance.y / Mathf.Max(.1f, LandingHalfHeight));
            if (ellipse.sqrMagnitude <= 1 && !_arena.Blocked(_body.position, _target.transform.position)) Hit(ref _firstHit, 3, 0);
        }
        private void Melee(float previous, int part, float reach, float halfAngle, bool reverse, ref bool hit, int damage, int san)
        {
            float start = _clip.Start(part), duration = _clip.parts[part].duration;
            if (hit || previous >= start + duration || _elapsed < start) return;
            var origin = (Vector2)transform.position; var target = (Vector2)_target.transform.position;
            var nearest = _targetCollider != null ? _targetCollider.ClosestPoint(origin) : target;
            if (Vector2.Distance(origin, nearest) > reach || Vector2.Angle(LockedDirection, target - origin) > halfAngle || _arena.Blocked(origin, target)) return;
            float mirror = (Facing == "w" ? -1 : 1) * (reverse ? -1 : 1);
            float a = Mathf.Lerp(halfAngle, -halfAngle, Mathf.Clamp01((previous - start) / duration)) * mirror;
            float b = Mathf.Lerp(halfAngle, -halfAngle, Mathf.Clamp01((_elapsed - start) / duration)) * mirror;
            float padding = Mathf.Atan2(TargetRadius, Mathf.Max(.1f, Vector2.Distance(origin, target))) * Mathf.Rad2Deg;
            float angle = Vector2.SignedAngle(LockedDirection, target - origin);
            if (angle >= Mathf.Min(a, b) - padding && angle <= Mathf.Max(a, b) + padding) Hit(ref hit, damage, san);
        }
        private void Hit(ref bool hit, int damage, int san)
        {
            float before = _target.ExactCurrent;
            if (!_target.TryApplyDamage(damage, _health, DamageKind.Direct)) return;
            hit = true; SuccessfulHits++;
            if (san > 0 && _target.ExactCurrent < before) _san?.ApplyEnvironmentLoss(san, SanSource.EliteHit);
        }
        public bool IsPlayerExposed()
        {
            if (_target == null || _target.IsDead || !IsAttacking || CurrentAttack != BishopP3AttackKind.Gaze) return false;
            var foot = (Vector2)_target.transform.position;
            if (_arena.Blocked(transform.position, foot)) return false;

            // Centerlines of the rendered gaze beams in the 512px animation canvas.
            return Facing switch
            {
                "n" => HitsBeam(foot, new Vector2(229, 176), new Vector2(169, 1)) ||
                       HitsBeam(foot, new Vector2(278, 184), new Vector2(344, 1)),
                "s" => HitsBeam(foot, new Vector2(195, 212), new Vector2(126, 504)) ||
                       HitsBeam(foot, new Vector2(317, 207), new Vector2(388, 506)),
                _ => HitsBeam(foot, new Vector2(298, 196), new Vector2(510, 164))
            };
        }

        private bool HitsBeam(Vector2 foot, Vector2 startPixel, Vector2 endPixel)
        {
            var sprite = _clip.Frames[AnimationFrame];
            var start = BeamWorld(startPixel, sprite);
            var end = BeamWorld(endPixel, sprite);
            // Use the visible body above the foot collider so crossing the painted beam reads correctly.
            float radius = Mathf.Min(.31f, TargetRadius) + .09f * Mathf.Abs(transform.lossyScale.x);
            for (int sample = 0; sample < 4; sample++)
            {
                var bodyPoint = foot + Vector2.up * (.2f + sample * .28f);
                if (DistanceToBeamSquared(bodyPoint, start, end) <= radius * radius) return true;
            }
            return false;
        }

        private Vector2 BeamWorld(Vector2 pixel, Sprite sprite)
        {
            var local = (new Vector2(pixel.x, sprite.rect.height - pixel.y) - sprite.pivot) / sprite.pixelsPerUnit;
            if (Facing == "w") local.x = -local.x;
            return transform.TransformPoint(local);
        }

        internal static float DistanceToBeamSquared(Vector2 point, Vector2 start, Vector2 end)
        {
            var delta = end - start;
            float t = Mathf.Clamp01(Vector2.Dot(point - start, delta) / Mathf.Max(.0001f, delta.sqrMagnitude));
            return (point - (start + delta * t)).sqrMagnitude;
        }
        private void UpdateGaze(float previous)
        {
            float duration = Mathf.Max(0, Mathf.Min(_elapsed, _clip.Start(2)) - Mathf.Max(previous, Windup));
            if (duration <= 0 || !IsPlayerExposed() || _gazeLoss >= 30) return;
            _gazeDebt += duration * 10;
            int loss = Mathf.Min(30 - _gazeLoss, Mathf.FloorToInt(_gazeDebt + .0001f));
            if (loss == 0) return;
            _gazeDebt -= loss; _gazeLoss += loss; _san.ApplyEnvironmentLoss(loss, SanSource.Anomaly);
        }
        public bool CanHitHeart(Vector2 origin, Vector2 attackCenter, float radius)
        {
            if (!HeartOpen) return false;
            var offset = origin - (Vector2)transform.position;
            return Vector2.Dot(offset.normalized, LockedDirection) > .5f &&
                (HeartContactPoint - attackCenter).sqrMagnitude <= radius * radius && !_arena.Blocked(origin, HeartContactPoint);
        }
        public void ConfirmHeartHit() { if (HeartOpen) { HeartHits++; _heartPulseUntil = Time.time + .15f; } }
        private void UpdateHeart()
        {
            _heart.enabled = HeartOpen && Facing != "n";
            if (!_heart.enabled) return;
            _heart.sortingOrder = _renderer.sortingOrder + 1; _heart.positionCount = 20;
            _heart.startColor = _heart.endColor = Time.time < _heartPulseUntil ? new Color(1, .9f, .55f) : new Color(.9f, .62f, .22f, .8f);
            var center = HeartVisualPoint;
            for (int i = 0; i < 20; i++)
            { float a = i * Mathf.PI * 2 / 20; _heart.SetPosition(i, center + new Vector2(Mathf.Cos(a) * .24f, Mathf.Sin(a) * .34f)); }
        }
        private void PlaceEffect(BishopP3AttackFrames.Clip clip, Vector2 position, float width)
        {
            _effectRoot.transform.position = position;
            _effectRoot.transform.localScale = Vector3.one * (width / Mathf.Max(.1f, clip.widthPixels / 96));
            _effect.sortingOrder = YSortRenderer.CalculateSortingOrder(position.y, 1000, 100) - 1;
            _effect.sprite = clip.Frames[0]; _effect.enabled = true;
        }
        private void UpdateImpact()
        {
            if (_impactAge < 0) return;
            _impactAge += Time.deltaTime; var clip = BishopP3AttackFrames.Effect("impact");
            if (_impactAge >= clip.Duration()) { _impactAge = -1; _effect.enabled = false; }
            else _effect.sprite = clip.Frames[clip.FrameAt(_impactAge)];
        }
        private void EndAction()
        {
            IsAttacking = false; RestoreCollision();

            if (_heart != null) _heart.enabled = false;
            if (_ownsLock && _chaser != null) _chaser.SetAttackMotionLocked(false);
            _ownsLock = false;
        }
        public void Suspend()
        {
            if (_body != null && _ownsLock) _body.linearVelocity = Vector2.zero;
            EndAction(); _impactAge = -1;
            if (_effect != null) _effect.enabled = false;
            _readyAt = Mathf.Max(_readyAt, Time.time + 2);
        }
        private void OnDisable() { _boss.PhaseChanged -= PhaseChanged; _health.Died -= Suspend; Suspend(); }
        private void OnDestroy()
        {
            if (_contact != null) _contact.SetBossPhaseThreeAttackOwner(null);
            if (_effectRoot != null) Destroy(_effectRoot);
            if (_material != null) Destroy(_material);
        }
    }
}
