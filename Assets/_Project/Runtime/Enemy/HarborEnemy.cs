using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Blessings;
using Whisper.Core;
using Whisper.Presentation;

namespace Whisper.Enemy
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyChaser), typeof(Health), typeof(SpriteRenderer))]
    public sealed class HarborEnemy : MonoBehaviour
    {
        private enum ActionState { None, Attack, Transform, Birth }

        private HarborEnemyFrames _frames, _secondForm;
        private HarborEnemyFrames.Clip _clip;
        private ActionState _action;
        private EnemyChaser _chaser;
        public const float BirthInterval = 3f;
        public const int MaxLivingOffspring = 5;

        private Health _health, _target;
        private readonly List<Health> _children = new(MaxLivingOffspring);
        private Collider2D _foot, _targetCollider;
        private Rigidbody2D _body;
        private SpriteRenderer _renderer;
        private BlessingCombatRuntime _targetBlessings;
        private SanTransactions _san;
        private Func<HarborEnemy, Vector2, Health> _produce;
        private Vector2 _birthOffset, _lockedFacing = Vector2.down;
        private Vector2 _lockedAim;
        private bool _echoUsesSoundWave;
        private SpriteRenderer _echoCue;
        private Sprite[] _echoFrames;
        private Vector2 EchoMuzzle => _lockedFacing.y > 0 ? new Vector2(.4f, 1.14f) :
            _lockedFacing.y < 0 ? new Vector2(.2f, .68f) : new Vector2(.6f * _lockedFacing.x, .56f);
        private readonly RaycastHit2D[] _walls = new RaycastHit2D[24];
        private float _elapsed, _recovery, _walkDistance;
        private float _walkCycleDistance = .9f;
        private Vector2 _lastPosition;
        private int _secondHealth, _damage;
        private float _reach;
        private bool _resolved;

        public string Kind { get; private set; }
        public int Phase { get; private set; } = 1;
        public bool IsTransforming => _action == ActionState.Transform;
        public bool IsProducing => _action == ActionState.Birth;
        public bool IsAttacking => _action == ActionState.Attack;
        public Health Offspring => _children.Count > 0 ? _children[_children.Count - 1] : null;
        public int DisplayedFrame { get; private set; }

        public void Configure(string kind, Health target, Func<HarborEnemy, Vector2, Health> produce = null)
        {
            Kind = kind;
            _health = GetComponent<Health>();
            _body = GetComponent<Rigidbody2D>();
            _chaser = GetComponent<EnemyChaser>();
            _renderer = GetComponent<SpriteRenderer>();
            _foot = GetComponent<Collider2D>();
            _target = target;
            _targetCollider = target.GetComponent<Collider2D>();
            _targetBlessings = target.GetComponent<BlessingCombatRuntime>();
            if (target.TryGetComponent<SanState>(out var san)) _san = new SanTransactions(san);
            _frames = HarborEnemyFrames.Load(kind == "gold" ? "gold1" : kind);
            if (kind == "gold")
            {
                _secondForm = HarborEnemyFrames.Load("gold2");
                _secondHealth = _health.BaseMaximum;
                _walkCycleDistance = 1.5f;
            }
            _produce = produce;
            _reach = kind == "gold" ? 1.8f : kind == "dream" ? 1.1f : 1.45f;
            _damage = kind == "gold" ? 2 : 1;
            if (kind == "echo")
            {
                var cue = new GameObject("Echo mouth windup");
                cue.transform.SetParent(transform, false);
                _echoCue = cue.AddComponent<SpriteRenderer>();
                _echoCue.sortingLayerID = _renderer.sortingLayerID;
                _echoCue.enabled = false;
                _reach = 5.5f;
                _chaser.SetRangedSpacing(4.5f, 2.8f);
            }
            else if (kind == "drowned") _chaser.SetSuperArmor();

            if (TryGetComponent<ContactDamage>(out var contact)) contact.enabled = false;
            transform.localScale = Vector3.one;
            _renderer.color = Color.white;
            GetComponent<YSortRenderer>()?.SetFootOffsetY(0);
            if (_foot is CircleCollider2D circle)
            {
                circle.radius = kind == "mother" ? .5f : kind == "gold" ? .36f : kind == "dream" ? .18f : .3f;
                circle.offset = Vector2.up * .08f;
            }
            if (kind == "mother")
            {
                _chaser.enabled = false;
                _body.bodyType = RigidbodyType2D.Static;
                var offset = Resources.Load<TextAsset>("HarborEnemies/birth-offset");
                _birthOffset = JsonUtility.FromJson<Vector2>(offset.text);
                var birth = _frames.Get("birth");
                _recovery = BirthInterval * (1f - birth.hit / (float)birth.count);
            }
            _lastPosition = _body.position;
            _health.Damaged += OnDamaged;
            Show(_frames.Get("idle_s"), 0, Vector2.down);
        }

        public bool BeginTransformation()
        {
            if (!_health.IsDead || _secondForm == null || Phase != 1 || IsTransforming) return false;
            _body.linearVelocity = Vector2.zero;
            _body.simulated = false;
            StartAction(ActionState.Transform, _frames.Get("change"), Vector2.down);
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void FinishTransformationForDebugClear()
        {
            if (IsTransforming) CompleteTransformation();
        }
#endif

        private void CompleteTransformation()
        {
            _frames = _secondForm;
            Phase = 2;
            _walkCycleDistance = 1.7f;
            _reach = 1.65f;
            _damage = 3;
            _body.simulated = true;
            _lastPosition = _body.position;
            _health.Initialize(_secondHealth);
            gameObject.name = "金冠执事 · 二阶段";
            FinishAction(.45f);
        }

        private void Update()
        {
            if (_frames == null || Time.deltaTime <= 0) return;
            if (_action == ActionState.Transform)
            {
                if (AdvanceClip()) CompleteTransformation();
                return;
            }
            if (_health.IsDead || _target.IsDead)
            {
                if (_echoCue != null) _echoCue.enabled = false;
                return;
            }

            if (_action == ActionState.Birth)
            {
                bool finished = AdvanceClip(_clip.count / BirthInterval);
                if (!_resolved && DisplayedFrame >= _clip.hit)
                {
                    _resolved = true;
                    var child = _produce?.Invoke(this, (Vector2)transform.position + _birthOffset);
                    if (child != null) _children.Add(child);
                }
                if (finished)
                {
                    FinishAction(0);
                    TryStartBirth();
                }
                return;
            }

            if (_action == ActionState.Attack)
            {
                bool finished = AdvanceClip();
                if (Kind == "echo") UpdateEchoCue();
                if (!_resolved && DisplayedFrame >= _clip.hit)
                {
                    _resolved = true;
                    if (Kind == "echo") ReleaseEchoAttack();
                    else TryHit();
                }
                if (finished) FinishAction(.55f);
                return;
            }

            _recovery -= Time.deltaTime;
            if (Kind == "mother")
            {
                TryStartBirth();
                return;
            }

            Vector2 delta = (Vector2)_target.transform.position - _body.position;
            Vector2 facing = Cardinal(_chaser.Facing);
            string direction = Suffix(facing);
            var movement = _body.position - _lastPosition;
            _lastPosition = _body.position;
            if (Kind == "gold" && movement.sqrMagnitude > .0001f)
            {
                facing = Cardinal(movement);
                direction = Suffix(facing);
            }
            if (_body.linearVelocity.sqrMagnitude > .0025f && !_chaser.IsStaggered)
            {
                _walkDistance = Mathf.Repeat(_walkDistance + movement.magnitude / _walkCycleDistance, 1);
                var walk = _frames.Get("walk_" + direction);
                Show(walk, (int)(_walkDistance * walk.count), facing);
            }
            else
            {
                Show(_frames.Get("idle_" + direction), 0, facing);
            }
            if (_recovery <= 0 && _chaser.enabled && !_chaser.IsStaggered &&
                (_targetBlessings == null || !_targetBlessings.IsHidden) && delta.sqrMagnitude <= _reach * _reach &&
                !Blocked(delta))
            {
                var aim = delta.sqrMagnitude > .0001f ? Cardinal(delta) : facing;
                if (Kind == "echo")
                {
                    _lockedAim = delta.sqrMagnitude > .0001f ? delta.normalized : aim;
                    _echoUsesSoundWave = UnityEngine.Random.value < .5f;
                    _echoFrames = PixelVfxLibrary.Load(_echoUsesSoundWave ? "echo_wave" : "brine_orb");
                }
                StartAction(ActionState.Attack, _frames.Get("attack_" + Suffix(aim)), aim);
            }
        }

        private void TryStartBirth()
        {
            if (_recovery > 0) return;
            _children.RemoveAll(child => child == null || child.IsDead);
            if (_children.Count < MaxLivingOffspring)
                StartAction(ActionState.Birth, _frames.Get("birth"), Vector2.down);
        }

        private void StartAction(ActionState action, HarborEnemyFrames.Clip clip, Vector2 facing)
        {
            _action = action;
            _clip = clip;
            _lockedFacing = facing;
            _elapsed = 0;
            _resolved = false;
            if (action != ActionState.Birth) _chaser.SetAttackMotionLocked(true);
            Show(clip, 0, facing);
        }

        private bool AdvanceClip(float fps = 0)
        {
            _elapsed += Time.deltaTime;
            int frame = Mathf.FloorToInt(_elapsed * (fps > 0 ? fps : _frames.Fps));
            Show(_clip, Mathf.Min(frame, _clip.count - 1), _lockedFacing);
            return frame >= _clip.count;
        }

        private void FinishAction(float recovery)
        {
            _action = ActionState.None;
            if (_echoCue != null) _echoCue.enabled = false;
            _recovery = recovery;
            _lastPosition = _body.position;
            _chaser.SetAttackMotionLocked(false);
            Show(_frames.Get("idle_" + Suffix(_lockedFacing)), 0, _lockedFacing);
        }

        private void TryHit()
        {
            Vector2 origin = _body.position;
            Vector2 delta = (Vector2)_target.transform.position - origin;
            Vector2 nearest = _targetCollider != null ? _targetCollider.ClosestPoint(origin) : origin + delta;
            if (Vector2.Angle(_lockedFacing, delta) > 47f || Vector2.Distance(origin, nearest) > _reach ||
                (_targetBlessings != null && _targetBlessings.IsHidden) || Blocked(delta)) return;
            var blow = Kind switch
            {
                "drowned" => FatalAttack.DrownedStrike,
                "dream" => FatalAttack.DreamBite,
                "gold" => Phase == 1 ? FatalAttack.GoldFirst : FatalAttack.GoldSecond,
                _ => FatalAttack.Contact
            };
            ApplyDamageAndSan(blow, Kind == "gold");
        }

        private void UpdateEchoCue()
        {
            int remaining = _clip.hit - DisplayedFrame;
            _echoCue.enabled = remaining > 0 && remaining <= 6 && _echoFrames?.Length > 0;
            if (!_echoCue.enabled) return;
            float progress = (7 - remaining) / 6f;
            _echoCue.sprite = _echoFrames[Mathf.Min(_echoFrames.Length - 1, (int)(progress * (_echoFrames.Length - 1)))];
            _echoCue.sortingOrder = _renderer.sortingOrder + 1;
            _echoCue.transform.localPosition = EchoMuzzle;
            _echoCue.transform.localRotation = Quaternion.Euler(0, 0, _echoUsesSoundWave ? Vector2.SignedAngle(Vector2.right, _lockedAim) : 0);
            _echoCue.transform.localScale = Vector3.one * Mathf.Lerp(.16f, .5f, progress);
        }

        private void OnDisable() { if (_echoCue != null) _echoCue.enabled = false; }

        private void ReleaseEchoAttack()
        {
            if (!CanFireEcho()) return;
            var blow = _echoUsesSoundWave ? FatalAttack.EchoWave : FatalAttack.EchoOrb;
            Vector2 launchOffset = _lockedAim * .28f;
            if (Blocked(launchOffset)) return;
            BishopBrineProjectile.Create(this, _health, _target, _body.position + launchOffset,
                _lockedAim, EchoMuzzle - launchOffset, _echoUsesSoundWave, CanFireEcho, () => ApplyEchoHit(blow));
        }

        private bool CanFireEcho() => this != null && isActiveAndEnabled && _chaser.isActiveAndEnabled &&
            _target != null && _target.gameObject.activeInHierarchy &&
            (_targetBlessings == null || !_targetBlessings.IsHidden);

        private void ApplyEchoHit(FatalAttack blow)
        {
            ApplyDamageAndSan(blow, false);
        }

        private void ApplyDamageAndSan(FatalAttack blow, bool elite)
        {
            var before = _target.ExactCurrent;
            if (_target.TryApplyDamage(_damage, _health, DamageKind.Direct, blow) && _target.ExactCurrent < before)
                _san?.EnemyHit(elite);
        }

        private bool Blocked(Vector2 delta)
        {
            var count = Physics2D.Raycast(_body.position, delta.normalized,
                new ContactFilter2D { useTriggers = false }, _walls, delta.magnitude);
            for (int i = 0; i < count; i++)
                if (_walls[i].collider != null && _walls[i].collider.GetComponentInParent<Health>() == null) return true;
            return false;
        }

        private void Show(HarborEnemyFrames.Clip clip, int frame, Vector2 facing)
        {
            DisplayedFrame = frame;
            _renderer.sprite = _frames.Frame(clip, frame);
            _renderer.flipX = facing.x < 0;
        }

        private static Vector2 Cardinal(Vector2 aim) => Mathf.Abs(aim.x) > Mathf.Abs(aim.y)
            ? (aim.x < 0 ? Vector2.left : Vector2.right)
            : (aim.y > 0 ? Vector2.up : Vector2.down);

        private static string Suffix(Vector2 facing) => facing.y > 0 ? "n" : facing.y < 0 ? "s" : "e";

        private void OnDamaged(int _)
        {
            if (Kind != "drowned" && IsAttacking) FinishAction(.45f);
        }

        private void OnEnable()
        {
            if (_chaser != null && (IsAttacking || IsTransforming)) _chaser.SetAttackMotionLocked(true);
        }

        private void OnDestroy()
        {
            if (_health != null) _health.Damaged -= OnDamaged;
        }
    }
}
