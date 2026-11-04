using System;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    /// <summary>Samples the current CA01 frames against the combat simulation and preview Animator.</summary>
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class CA01VideoMotionTrial : MonoBehaviour
    {
        public const string ManifestResource = "CA01VideoTrial/manifest";

        [Serializable]
        public sealed class Manifest
        {
            public int version, frameWidth, frameHeight;
            public float pixelsPerUnit;
            public ClipSpec[] clips;
        }

        [Serializable]
        public sealed class ClipSpec
        {
            public string name, resource, source, notes;
            public int width, height, columns, count;
            public float pivotX, pivotY, fps;
            public bool loop;
            public float[] sourceTimes;
        }

        private sealed class Frames
        {
            public ClipSpec spec;
            public Sprite[] sprites;
            public float Duration => sprites.Length / Mathf.Max(1f, spec.fps);
        }

        private static readonly string[] Actions =
        { "idle", "walk", "run", "attack", "attack2", "attack3", "dash", "hit", "death", "interact", "charge", "charge_release" };
        private static readonly string[] Directions = { "f", "b", "s" };
        private static Dictionary<string, Frames> _clips;
        private static bool _loadAttempted;
        private static string _resourceIssue;

        private Animator _animator;
        private SpriteRenderer _renderer;
        private PlayerController _player;
        private PlayerAttack _attack;
        private Health _health;
        private Rigidbody2D _body;
        private Sprite _sampledSprite;
        private bool _sampledFlip, _lockedFlip, _dead, _sampledEightDirection;
        private string _lockedDirection = "s", _oneShot, _attackAction = "attack";
        private float _oneShotAge, _dashAge;
        private int _oneShotFrame, _dashFrame;
        private string _locomotion = "idle";
        private CA01EightDirectionLibrary.Clip _eightDirectionAttack, _previewAttackClip;
        private Vector2 _previewFacing = Vector2.down;
        private bool _hasPreviewFacing;
        private string _previewAttackState;
        private float _previewAttackNormalized;

        public bool ResourcesReady => _clips != null;
        public bool Available => ResourcesReady;
        public int LoadedClipCount => _clips?.Count ?? 0;
        public string ResourceIssue => _resourceIssue;
        public bool EightDirectionReady => CA01EightDirectionLibrary.Ready;
        public string EightDirectionIssue => CA01EightDirectionLibrary.NotReadyReason;
        public string CurrentClip { get; private set; }
        public int CurrentFrame { get; private set; }
        private string _cinematicAction;
        private Vector2 _cinematicFacing;
        private float _cinematicAge;

        public void SetCinematicPose(string action, Vector2 facing, float age)
        { _cinematicAction = action; _cinematicFacing = facing; _cinematicAge = age; }

        public void ClearCinematicPose() { _cinematicAction = null; }

        /// <summary>Preserves diagonals which the legacy preview Animator's Facing integer cannot represent.</summary>
        public void SetPreviewFacing(Vector2 facing)
        {
            if (float.IsNaN(facing.x) || float.IsNaN(facing.y) || float.IsInfinity(facing.x) || float.IsInfinity(facing.y))
                throw new ArgumentOutOfRangeException(nameof(facing));
            if (facing.sqrMagnitude > .00000001f) { _previewFacing = facing; _hasPreviewFacing = true; }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _clips = null; _loadAttempted = false;
            _resourceIssue = null;
        }

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _renderer = GetComponent<SpriteRenderer>();
            EnsureResources();
        }

        private void OnEnable()
        {
            _player = GetComponentInParent<PlayerController>();
            _attack = GetComponentInParent<PlayerAttack>();
            _health = GetComponentInParent<Health>();
            _body = GetComponentInParent<Rigidbody2D>();
            if (_attack != null)
            {
                _attack.Attacked += OnAttack; _attack.AttackEnded += OnAttackEnded;
                _attack.ChargeStarted += OnCharge; _attack.ActiveWindowOpened += OnStrike;
            }
            if (_player != null) { _player.DashStarted += OnDash; _player.DashEnded += OnDashEnded; }
            if (_health != null) { _health.Damaged += OnDamaged; _health.Died += OnDeath; }
            ResynchronizeVisibleState();
        }

        private void OnDisable()
        {
            if (_attack != null)
            {
                _attack.Attacked -= OnAttack; _attack.AttackEnded -= OnAttackEnded;
                _attack.ChargeStarted -= OnCharge; _attack.ActiveWindowOpened -= OnStrike;
            }
            if (_player != null) { _player.DashStarted -= OnDash; _player.DashEnded -= OnDashEnded; }
            if (_health != null) { _health.Damaged -= OnDamaged; _health.Died -= OnDeath; }
            ResetMotionState(false);
            _cinematicAction = null;
        }

        private void ResynchronizeVisibleState()
        {
            // Attack events may have happened while this visual was disabled. Rebuild its state from
            // the simulation, rather than freezing an old locked clip (or a new clip's first frame).
            ResetMotionState(false);
            EnsureResources();
            _dead = _health != null && _health.IsDead;
            if (_dead)
            {
                LockDirection(_player != null ? _player.Facing : Vector2.down);
                BeginOneShot("death");
            }
            else if (_player != null)
            {
                if (_attack != null && _attack.IsAttacking)
                {
                    if (_attack.IsCharging) OnCharge();
                    else OnAttack();
                }
                else LockDirection(_player.Facing);
                if (ResourcesReady)
                {
                    // ChargeProgress and Elapsed continue to describe the actual simulation state.
                    SampleGameplay();
                    if (_attack != null && _attack.IsAttacking && !_attack.IsCharging &&
                        _player.IsImpactPaused && _attack.Elapsed >= _attack.CurrentMove.windup)
                        SampleContactPose();
                }
            }
            else if (ResourcesReady) SamplePreviewAnimator();
            ApplyVideoSprite();
        }

        private static void EnsureResources()
        {
            if (_loadAttempted) return;
            _loadAttempted = true;
            try
            {
                var json = Resources.Load<TextAsset>(ManifestResource);
                if (json == null) throw new InvalidOperationException("视频动作 manifest 尚未导入。");
                var manifest = JsonUtility.FromJson<Manifest>(json.text);
                if (manifest == null || manifest.version != 1 || manifest.clips == null || manifest.clips.Length != 36)
                    throw new InvalidOperationException("视频动作清单需要完整的 36 段动作。");
                var loaded = new Dictionary<string, Frames>(StringComparer.Ordinal);
                foreach (var spec in manifest.clips)
                {
                    if (spec == null || string.IsNullOrEmpty(spec.name) || spec.count < 1 || spec.fps <= 0 ||
                        string.IsNullOrEmpty(spec.resource) || !spec.resource.StartsWith("CA01VideoTrial/", StringComparison.Ordinal))
                        throw new InvalidOperationException("视频动作清单存在无效条目。");
                    var sprites = Resources.LoadAll<Sprite>(spec.resource);
                    Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
                    if (sprites.Length != spec.count)
                        throw new InvalidOperationException(spec.name + " 未完成切片（" + sprites.Length + "/" + spec.count + "）。");
                    loaded.Add(spec.name, new Frames { spec = spec, sprites = sprites });
                }
                foreach (var action in Actions)
                    foreach (var direction in Directions)
                        if (!loaded.ContainsKey(action + "_" + direction))
                            throw new InvalidOperationException("缺少视频动作：" + action + "_" + direction);
                _clips = loaded;
            }
            catch (Exception error)
            {
                _resourceIssue = error.Message;
                Debug.LogError("[CA01 Motion] " + _resourceIssue);
            }
        }

        private void LateUpdate()
        {
            if (!ResourcesReady) return;
            if (!string.IsNullOrEmpty(_cinematicAction))
            {
                if (IsNormalAttackAction(_cinematicAction) &&
                    CA01EightDirectionLibrary.TryGetClip(_cinematicAction, _cinematicFacing, out var cinematicAttack))
                    SampleEight(cinematicAttack, Mathf.FloorToInt(Mathf.Max(0f, _cinematicAge) * cinematicAttack.spec.fps));
                else
                {
                    GetDirection(_cinematicFacing, out var direction, out var flip);
                    SampleTimed(_cinematicAction, direction, flip, _cinematicAge, _cinematicAction != "interact");
                }
                ApplyVideoSprite();
                return;
            }
            // Freeze the visible frame as well as its clock during pause and impact stop.
            if (_sampledSprite != null && (Time.deltaTime <= 0 || (_player != null && _player.IsImpactPaused)))
            {
                ApplyVideoSprite();
                return;
            }
            if (_player == null) SamplePreviewAnimator();
            else SampleGameplay();
            ApplyVideoSprite();
        }

        private void SampleGameplay()
        {
            if (_health != null && _health.IsDead && !_dead) OnDeath();
            var delta = Time.deltaTime;
            if (_oneShotFrame != Time.frameCount) _oneShotAge += delta;
            if (_dashFrame != Time.frameCount) _dashAge += delta;
            if (_dead)
            {
                SampleTimed("death", _lockedDirection, _lockedFlip, _oneShotAge, false);
                return;
            }
            if (_player.IsDashing && (_attack == null || !_attack.IsAttacking))
            {
                var frames = _clips["dash_" + _lockedDirection];
                var duration = _attack != null && _attack.Profile != null ? _attack.Profile.dashDuration : frames.Duration;
                Sample("dash_" + _lockedDirection, _lockedFlip,
                    Mathf.FloorToInt(Mathf.Clamp01(_dashAge / Mathf.Max(.01f, duration)) * frames.sprites.Length));
                return;
            }
            if (_attack != null && _attack.IsAttacking)
            {
                if (_attack.IsCharging)
                {
                    var frames = _clips["charge_" + _lockedDirection];
                    var elapsed = _attack.ChargeProgress * _attack.Profile.chargeDuration;
                    var settle = Mathf.Min(.32f, frames.Duration);
                    Sample("charge_" + _lockedDirection, _lockedFlip,
                        Mathf.FloorToInt(Mathf.Clamp01(elapsed / Mathf.Max(.01f, settle)) * frames.sprites.Length));
                }
                else if (_eightDirectionAttack != null)
                {
                    var move = _attack.CurrentMove;
                    SampleEight(_eightDirectionAttack, CA01EightDirectionLibrary.SampleFrame(
                        _eightDirectionAttack.spec, _attack.Elapsed, move.windup, move.active, move.recovery));
                }
                else
                {
                    var move = _attack.CurrentMove;
                    var frames = _clips[_attackAction + "_" + _lockedDirection];
                    var time = _attack.Elapsed;
                    var contact = Mathf.Min(6, frames.sprites.Length - 1);
                    var followThrough = Mathf.Min(8, frames.sprites.Length - 1);
                    float frame = time < move.windup ? Mathf.Lerp(0, contact, time / Mathf.Max(.001f, move.windup)) :
                        time < move.windup + move.active ? Mathf.Lerp(contact, followThrough, (time - move.windup) / Mathf.Max(.001f, move.active)) :
                        Mathf.Lerp(followThrough, frames.sprites.Length - 1, (time - move.windup - move.active) / Mathf.Max(.001f, move.recovery));
                    Sample(_attackAction + "_" + _lockedDirection, _lockedFlip, Mathf.FloorToInt(frame));
                }
                return;
            }
            if (!string.IsNullOrEmpty(_oneShot))
            {
                var frames = _clips[_oneShot + "_" + _lockedDirection];
                var duration = _oneShot == "hit" && _attack != null && _attack.Profile != null ?
                    Mathf.Max(.12f, _attack.Profile.hurtStun) : frames.Duration;
                if (_oneShotAge < duration && (_oneShot != "interact" || Speed < .2f))
                {
                    Sample(_oneShot + "_" + _lockedDirection, _lockedFlip,
                        Mathf.FloorToInt(_oneShotAge / duration * frames.sprites.Length));
                    return;
                }
                _oneShot = null;
            }
            // Hysteresis prevents collision jitter and gentle braking from flipping idle/walk/run every frame.
            var speed = Speed;
            if (speed < .12f) _locomotion = "idle";
            else if (speed > .22f)
            {
                var topSpeed = Mathf.Max(.1f, _player.MoveSpeed);
                if (_locomotion == "run" ? speed < topSpeed * .62f : speed < topSpeed * .76f) _locomotion = "walk";
                else _locomotion = "run";
            }
            GetDirection(_player.Facing, out var direction, out var flip);
            var key = _locomotion + "_" + direction;
            if (CurrentClip != key) _locomotionAge = 0;
            else _locomotionAge += delta;
            SampleTimed(_locomotion, direction, flip, _locomotionAge, true);
        }

        private float _locomotionAge;
        private float Speed => _body != null ? _body.linearVelocity.magnitude : 0;

        private void SamplePreviewAnimator()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            foreach (var entry in _clips)
            {
                if (!state.IsName(entry.Key)) continue;
                float normalized = entry.Value.spec.loop ? Mathf.Repeat(state.normalizedTime, 1f) : Mathf.Clamp01(state.normalizedTime);
                int separator = entry.Key.LastIndexOf('_');
                string action = entry.Key.Substring(0, separator);
                if (IsNormalAttackAction(action))
                {
                    if (_previewAttackState != entry.Key || normalized < _previewAttackNormalized)
                    {
                        var facing = _hasPreviewFacing ? _previewFacing :
                            entry.Key.EndsWith("_b", StringComparison.Ordinal) ? Vector2.up :
                            entry.Key.EndsWith("_f", StringComparison.Ordinal) ? Vector2.down :
                            _renderer.flipX ? Vector2.left : Vector2.right;
                        CA01EightDirectionLibrary.TryGetClip(action, facing, out _previewAttackClip);
                    }
                    _previewAttackState = entry.Key; _previewAttackNormalized = normalized;
                    if (_previewAttackClip != null)
                    {
                        SampleEight(_previewAttackClip, Mathf.FloorToInt(normalized * _previewAttackClip.sprites.Length));
                        return;
                    }
                }
                else { _previewAttackState = null; _previewAttackClip = null; }
                Sample(entry.Key, _renderer.flipX, Mathf.FloorToInt(normalized * entry.Value.sprites.Length));
                return;
            }
        }

        private void SampleTimed(string action, string direction, bool flip, float age, bool loop)
        {
            var key = action + "_" + direction;
            var frames = _clips[key];
            int frame = Mathf.FloorToInt(age * frames.spec.fps);
            Sample(key, flip, loop ? frame % frames.sprites.Length : frame);
        }

        private void Sample(string key, bool flip, int frame)
        {
            var frames = _clips[key];
            CurrentClip = key;
            CurrentFrame = Mathf.Clamp(frame, 0, frames.sprites.Length - 1);
            _sampledSprite = frames.sprites[CurrentFrame];
            _sampledFlip = flip;
            _sampledEightDirection = false;
        }

        private static bool IsNormalAttackAction(string action) =>
            action == "attack" || action == "attack2" || action == "attack3";

        private void SampleEight(CA01EightDirectionLibrary.Clip clip, int frame)
        {
            CurrentClip = clip.spec.name;
            CurrentFrame = Mathf.Clamp(frame, 0, clip.sprites.Length - 1);
            _sampledSprite = clip.sprites[CurrentFrame];
            _sampledFlip = false;
            _sampledEightDirection = true;
        }

        private void ApplyVideoSprite()
        {
            if (_renderer == null || _sampledSprite == null) return;
            _renderer.sprite = _sampledSprite;
            _renderer.flipX = _sampledFlip;
            // Every new direction is authored independently; no horizontal or vertical mirroring is allowed.
            if (_sampledEightDirection) _renderer.flipY = false;
        }

        private void LockDirection(Vector2 facing) => GetDirection(facing, out _lockedDirection, out _lockedFlip);
        private static void GetDirection(Vector2 facing, out string direction, out bool flip)
        {
            direction = Mathf.Abs(facing.x) > Mathf.Abs(facing.y) ? "s" : facing.y > 0 ? "b" : "f";
            flip = direction == "s" && facing.x < 0;
        }

        private void OnAttack()
        {
            LockDirection(_attack.AttackDirection);
            _oneShot = null;
            _attackAction = _attack.IsSkill ? "charge_release" : _attack.ComboIndex == 0 ? "attack" : _attack.ComboIndex == 1 ? "attack2" : "attack3";
            _eightDirectionAttack = null;
            if (!_attack.IsSkill && !_attack.IsProstheticSkill && !_attack.IsDashAttack)
                CA01EightDirectionLibrary.TryGetClip(_attackAction, _attack.AttackDirection, out _eightDirectionAttack);
            // A slow frame can confirm a hit and start the buffered next attack in the same Update.
            // Keep the displayed contact pose while hit stop runs; the next clip is already locked above.
            if (ResourcesReady && !(_sampledSprite != null && _player != null && _player.IsImpactPaused))
            {
                if (_eightDirectionAttack != null) SampleEight(_eightDirectionAttack, 0);
                else Sample(_attackAction + "_" + _lockedDirection, _lockedFlip, 0);
            }
        }
        private void OnCharge()
        {
            _eightDirectionAttack = null;
            LockDirection(_attack.AttackDirection); _oneShot = null;
            if (ResourcesReady) Sample("charge_" + _lockedDirection, _lockedFlip, 0);
        }
        private void OnStrike()
        {
            // The impact callback can start hit stop before LateUpdate. Show contact immediately, then hold it.
            SampleContactPose();
        }
        private void SampleContactPose()
        {
            if (!ResourcesReady) return;
            if (_eightDirectionAttack != null)
            {
                SampleEight(_eightDirectionAttack, _eightDirectionAttack.spec.contactFrame);
                ApplyVideoSprite();
            }
            else Sample(_attackAction + "_" + _lockedDirection, _lockedFlip, 6);
        }
        private void OnAttackEnded() { _eightDirectionAttack = null; _locomotionAge = 0; }
        private void OnDash()
        {
            _eightDirectionAttack = null;
            LockDirection(_player.Facing); _dashAge = 0; _dashFrame = Time.frameCount; _oneShot = null;
            if (ResourcesReady) Sample("dash_" + _lockedDirection, _lockedFlip, 0);
        }
        private void OnDashEnded() { _locomotionAge = 0; }
        private void OnDamaged(int amount)
        {
            if (_health != null && _health.IsDead) { OnDeath(); return; }
            LockDirection(_player != null ? _player.Facing : Vector2.down);
            BeginOneShot("hit");
        }
        private void OnDeath()
        {
            if (_dead) return;
            _dead = true;
            LockDirection(_player != null ? _player.Facing : Vector2.down);
            BeginOneShot("death");
        }
        private void BeginOneShot(string action)
        {
            _eightDirectionAttack = null;
            _oneShot = action; _oneShotAge = 0; _oneShotFrame = Time.frameCount;
            if (ResourcesReady) Sample(action + "_" + _lockedDirection, _lockedFlip, 0);
        }

        public void PlayInteract()
        {
            if (_dead || (_attack != null && _attack.IsAttacking) || (_player != null && _player.IsDashing)) return;
            LockDirection(_player != null ? _player.Facing : Vector2.down);
            BeginOneShot("interact");
        }

        public void ResetPreview() => ResetMotionState(true);

        private void ResetMotionState(bool resetDashClock)
        {
            _dead = false; _oneShot = null; _oneShotAge = 0; _locomotionAge = 0;
            // PlayerController exposes no dash phase. Lifecycle resync must not restart the old
            // visual clock; time and dash events missed while disabled remain an explicit limitation.
            if (resetDashClock) _dashAge = 0;
            _locomotion = "idle"; _sampledSprite = null; CurrentClip = null; CurrentFrame = 0;
            _eightDirectionAttack = null; _previewAttackClip = null; _previewAttackState = null;
            _previewAttackNormalized = 0; _hasPreviewFacing = false; _previewFacing = Vector2.down;
            _sampledEightDirection = false;
            _sampledFlip = false; _lockedFlip = false; _lockedDirection = "s"; _attackAction = "attack";
        }

    }
}
