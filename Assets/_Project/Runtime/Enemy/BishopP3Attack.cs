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
        private SpriteRenderer _gazeBeam, _secondGazeBeam;
        private MeshRenderer _gazeSector;
        private Mesh _sectorMesh;
        private Sprite[] _beamFrames;
        private const float GazeHalfAngle = 45f;
        private Material _material;
        private GameObject _effectRoot;
        private float _elapsed, _readyAt, _lastGaze = -20, _gazeDebt, _impactAge = -1, _heartPulseUntil;
        private bool _firstHit, _secondHit, _ownsLock, _landed, _impactStarted, _ignoringPlayer, _ownedIgnore;
        private int _selection, _meleesSinceWindow, _gazeLoss;
        private Vector2 _launch;
        public bool HandlesPhaseThree => isActiveAndEnabled && _boss != null && _boss.Phase == 3 && !_boss.ResourcesPreparing && BishopP3AttackFrames.Ready;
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
        public static BishopP3Attack TryAttach(DrownedPortBoss boss, Health target, bool prepareResources = true)
        {
            if (boss == null || !boss.TryGetComponent<EnemyChaser>(out _) || prepareResources && !BishopP3AttackFrames.Ready) return null;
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
            root.AddComponent<PixelFxLine>();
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
            if (kind == BishopP3AttackKind.Gaze) { _lastGaze = Time.time; PrepareGaze(); }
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
                PlaceEffect(BishopP3AttackFrames.Effect("impact"), _body.position, LandingRadius * 2 * 1.2f);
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
            var blow = CurrentAttack switch
            {
                BishopP3AttackKind.ClawRend => FatalAttack.BishopClaw,
                BishopP3AttackKind.Pounce => FatalAttack.BishopPounce,
                _ => FatalAttack.BishopSweep
            };
            if (!_target.TryApplyDamage(damage, _health, DamageKind.Direct, blow)) return;
            hit = true; SuccessfulHits++;
            if (san > 0 && _target.ExactCurrent < before) _san?.ApplyEnvironmentLoss(san, SanSource.EliteHit);
        }
        public bool IsPlayerExposed()
        {
            if (_target == null || _target.IsDead || !IsAttacking || CurrentAttack != BishopP3AttackKind.Gaze) return false;
            var origin = (Vector2)transform.position;
            var target = (Vector2)_target.transform.position;
            var delta = target - origin;
            return delta.sqrMagnitude <= DrownedPortBoss.GazeRange * DrownedPortBoss.GazeRange &&
                Vector2.Angle(LockedDirection, delta) <= GazeHalfAngle && !_arena.Blocked(origin, target);
        }

        private void PrepareGaze()
        {
            if (_gazeSector == null)
            {
                var sector = new GameObject("Gaze footprint");
                sector.transform.SetParent(transform, false);
                _sectorMesh = new Mesh { name = "Gaze field" };
                sector.AddComponent<MeshFilter>().sharedMesh = _sectorMesh;
                _gazeSector = sector.AddComponent<MeshRenderer>();
                _gazeSector.sharedMaterial = _material;
                _gazeSector.sortingLayerID = _renderer.sortingLayerID;
                _gazeBeam = CreateGazeBeam("Gaze beam");
                _secondGazeBeam = CreateGazeBeam("Gaze beam opposite shoulder");
                _beamFrames = PixelVfxLibrary.Load("boss_gaze");
            }
            const int segments = 48;
            var points = new Vector3[segments + 2];
            var colors = new Color32[points.Length];
            var indices = new int[segments * 3];
            Vector2 origin = transform.position;
            colors[0] = new Color32(186, 88, 139, 48);
            for (int i = 0; i <= segments; i++)
            {
                float angle = Mathf.Lerp(-GazeHalfAngle, GazeHalfAngle, i / (float)segments);
                Vector2 ray = Quaternion.Euler(0, 0, angle) * LockedDirection;
                float range = _arena.VisibleRange(origin, ray, DrownedPortBoss.GazeRange);
                points[i + 1] = transform.InverseTransformPoint(origin + ray * range);
                colors[i + 1] = new Color32(189, 93, 155, 32);
                if (i == segments) break;
                indices[3 * i] = 0;
                indices[3 * i + 1] = i + 2;
                indices[3 * i + 2] = i + 1;
            }
            _sectorMesh.vertices = points;
            _sectorMesh.colors32 = colors;
            _sectorMesh.triangles = indices;
            _sectorMesh.RecalculateBounds();
            _gazeSector.sortingOrder = _renderer.sortingOrder - 1;
            _gazeSector.enabled = true;
            if (Facing == "s")
            {
                PlaceGazeBeam(_gazeBeam, new Vector2(195, 212), -15f);
                PlaceGazeBeam(_secondGazeBeam, new Vector2(317, 207), 15f);
            }
            else if (Facing == "n")
            {
                PlaceGazeBeam(_gazeBeam, new Vector2(229, 176), 18f);
                PlaceGazeBeam(_secondGazeBeam, new Vector2(278, 184), -18f);
            }
            else PlaceGazeBeam(_gazeBeam, new Vector2(298, 196), 0f);
        }

        private SpriteRenderer CreateGazeBeam(string name)
        {
            var beam = new GameObject(name);
            beam.transform.SetParent(transform, false);
            var renderer = beam.AddComponent<SpriteRenderer>();
            renderer.sortingLayerID = _renderer.sortingLayerID;
            renderer.enabled = false;
            return renderer;
        }

        private void PlaceGazeBeam(SpriteRenderer renderer, Vector2 eyePixel, float angle)
        {
            var frame = _clip.Frames[0];
            var local = (new Vector2(eyePixel.x, frame.rect.height - eyePixel.y) - frame.pivot) / frame.pixelsPerUnit;
            if (Facing == "w") local.x = -local.x;
            Vector2 eye = transform.TransformPoint(local);
            Vector2 direction = Quaternion.Euler(0, 0, angle) * LockedDirection;
            Vector2 foot = transform.position;
            float range = _arena.VisibleRange(foot, direction, DrownedPortBoss.GazeRange);
            // The light runs from the registered shoulder eye to the ground at the cover edge.
            var tip = foot + direction * range;
            var delta = tip - eye;
            renderer.transform.position = (eye + tip) * .5f;
            renderer.transform.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.right, delta));
            // The registered beam has a 162 px luminous span inside its 256 px cell at 48 PPU.
            renderer.transform.localScale = new Vector3(delta.magnitude * 48f / (162f * transform.lossyScale.x), 1.2f / transform.lossyScale.y, 1);
            renderer.sortingOrder = _renderer.sortingOrder + (Facing == "n" ? -1 : 1);
        }

        private void UpdateGaze(float previous)
        {
            _gazeBeam.enabled = IsGazing && _beamFrames?.Length > 0;
            _gazeSector.enabled = _elapsed < _clip.Start(2);
            _secondGazeBeam.enabled = _gazeBeam.enabled && (Facing == "n" || Facing == "s");
            if (_gazeBeam.enabled)
            {
                var frame = _beamFrames[(int)((_elapsed - Windup) * 30) % _beamFrames.Length];
                _gazeBeam.sprite = frame;
                _secondGazeBeam.sprite = frame;
            }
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
            if (_gazeBeam != null) _gazeBeam.enabled = false;
            if (_secondGazeBeam != null) _secondGazeBeam.enabled = false;
            if (_gazeSector != null) _gazeSector.enabled = false;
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
            if (_sectorMesh != null) Destroy(_sectorMesh);
            if (_material != null) Destroy(_material);
        }
    }
}
