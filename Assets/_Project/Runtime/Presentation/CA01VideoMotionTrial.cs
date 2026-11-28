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
        private bool _sampledFlip, _lockedFlip, _dead;
        private string _lockedDirection = "s", _oneShot, _attackAction = "attack";
        private float _oneShotAge, _dashAge;
        private int _oneShotFrame, _dashFrame;
        private string _locomotion = "idle";
        private Vector2 _lockedFacing = Vector2.down;

        public bool ResourcesReady => _clips != null;
        public bool Available => ResourcesReady;
        public int LoadedClipCount => _clips?.Count ?? 0;
        public string ResourceIssue => _resourceIssue;
        public string CurrentClip { get; private set; }
        public int CurrentFrame { get; private set; }
        public Sprite SampledSprite => _sampledSprite;
        private string _cinematicAction;
        private Vector2 _cinematicFacing;
        private float _cinematicAge;
        public void SetCinematicPose(string action, Vector2 facing, float age)
        { _cinematicAction = action; _cinematicFacing = facing; _cinematicAge = age; }

        public void ClearCinematicPose() { _cinematicAction = null; }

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
            _dead = _health != null && _health.IsDead;
            if (_dead) { LockDirection(_player != null ? _player.Facing : Vector2.down); BeginOneShot("death"); }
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
                if (_cinematicAction == "rise")
                {
                    GetDirection(_cinematicFacing, out var riseDirection, out var riseFlip);
                    var key = "death_" + riseDirection;
                    var frames = _clips[key];
                    Sample(key, riseFlip, Mathf.RoundToInt((1 - Mathf.Clamp01(_cinematicAge / 1.1f)) * (frames.sprites.Length - 1)));
                    ApplyVideoSprite(); return;
                }
                if (TrySampleDiagonal(_cinematicAction, _cinematicFacing, _cinematicAge) ||
                    TrySamplePack04(_cinematicAction, _cinematicFacing, _cinematicAge)) { ApplyVideoSprite(); return; }
                GetDirection(_cinematicFacing, out var direction, out var flip);
                SampleTimed(_cinematicAction, direction, flip, _cinematicAge, _cinematicAction != "interact");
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
                if (TrySamplePack04("death", _lockedFacing, _oneShotAge)) return;
                SampleTimed("death", _lockedDirection, _lockedFlip, _oneShotAge, false);
                return;
            }
            if (_player.IsDashing && (_attack == null || !_attack.IsAttacking))
            {
                if (TrySampleMovement("dash", _lockedFacing, _dashAge, DashDuration)) return;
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
                    LockDirection(_player.Facing);
                    var frames = _clips["charge_" + _lockedDirection];
                    var elapsed = _attack.ChargeProgress * _attack.Profile.chargeDuration;
                    var settle = Mathf.Min(.32f, frames.Duration);
                    if (TrySampleDiagonal("charge", _lockedFacing, elapsed, settle)) return;
                    Sample("charge_" + _lockedDirection, _lockedFlip,
                        Mathf.FloorToInt(Mathf.Clamp01(elapsed / Mathf.Max(.01f, settle)) * frames.sprites.Length));
                }
                else
                {
                    var move = _attack.CurrentMove;
                    if (!move.aim.snapOnFire) LockDirection(_player.Facing);
                    var taskAction = _attack.IsProstheticSkill ? "rend" : _attack.IsWhirlFinisher ? "whirl" : null;
                    if (taskAction != null && TrySamplePack04(taskAction, _lockedFacing, _attack.Elapsed, true)) return;
                    if (TrySampleDiagonal(_attackAction, _lockedFacing, _attack.Elapsed, attack: true)) return;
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
                if (_oneShot == "interact" && ActionPack04Library.TryGet("interact", _lockedFacing, out var interaction))
                {
                    if (_oneShotAge < interaction.Duration && Speed < .2f)
                    { TrySamplePack04("interact", _lockedFacing, _oneShotAge); return; }
                    _oneShot = null;
                }
            }
            if (!string.IsNullOrEmpty(_oneShot))
            {
                var frames = _clips[_oneShot + "_" + _lockedDirection];
                var duration = _oneShot == "hit" && _attack != null && _attack.Profile != null ?
                    Mathf.Max(.12f, _attack.Profile.hurtStun) : frames.Duration;
                if (_oneShotAge < duration && (_oneShot != "interact" || Speed < .2f))
                {
                    if (TrySampleDiagonal(_oneShot, _lockedFacing, _oneShotAge, duration)) return;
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
            var hasMovement = MovementAnimationLibrary.TryGet(_locomotion, _player.Facing, out var movement);
            var key = hasMovement ? "movement/" + _locomotion + "_" + movement.Spec.direction : _locomotion + "_" + direction;
            if (CurrentClip != key) _locomotionAge = 0;
            else _locomotionAge += delta;
            if (hasMovement && TrySampleMovement(_locomotion, _player.Facing, _locomotionAge)) return;
            SampleTimed(_locomotion, direction, flip, _locomotionAge, true);
        }

        private float _locomotionAge;
        private float DashDuration => _attack != null && _attack.Profile != null ? _attack.Profile.dashDuration : .21f;
        private float Speed => _body != null ? _body.linearVelocity.magnitude : 0;

        private bool TrySampleMovement(string action, Vector2 facing, float age, float duration = 0)
        {
            if (!MovementAnimationLibrary.TryGet(action, facing, out var clip)) return false;
            CurrentClip = "movement/" + action + "_" + clip.Spec.direction;
            CurrentFrame = clip.Frame(age, duration);
            _sampledSprite = clip.Frames[CurrentFrame]; _sampledFlip = false;
            return true;
        }

        private void SamplePreviewAnimator()
        {
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            var state = _animator.GetCurrentAnimatorStateInfo(0);
            foreach (var entry in _clips)
            {
                if (!state.IsName(entry.Key)) continue;
                float normalized = entry.Value.spec.loop ? Mathf.Repeat(state.normalizedTime, 1f) : Mathf.Clamp01(state.normalizedTime);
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
        }

        private void ApplyVideoSprite()
        {
            if (_renderer == null || _sampledSprite == null) return;
            _renderer.sprite = _sampledSprite;
            _renderer.flipX = _sampledFlip;
        }

        private void LockDirection(Vector2 facing)
        { _lockedFacing = facing.sqrMagnitude > .001f ? facing : Vector2.down; GetDirection(facing, out _lockedDirection, out _lockedFlip); }

        private bool TrySampleDiagonal(string action, Vector2 facing, float age, float duration = 0, bool attack = false, bool contact = false)
        {
            if (!M2CharacterDiagonals.TryGet(action, facing, out var clip)) return false;
            var frame = contact ? clip.Spec.contactFrame : clip.Frame(age, duration);
            if (attack && !contact && _attack != null)
            {
                var move = _attack.CurrentMove;
                frame = clip.AttackFrame(age, move.windup, move.active, move.recovery);
            }
            CurrentClip = "m2/" + action + "_" + clip.Spec.direction;
            CurrentFrame = frame; _sampledSprite = clip.Frames[frame]; _sampledFlip = false;
            return true;
        }

        private bool TrySamplePack04(string action, Vector2 facing, float age, bool attack = false, bool contact = false)
        {
            if (!ActionPack04Library.TryGet(action, facing, out var clip)) return false;
            var frame = ActionPack04Sampling.TimedFrame(clip.Spec, age);
            if (attack && _attack != null)
            {
                var move = _attack.CurrentMove;
                frame = contact ? clip.Spec.contactFrame : ActionPack04Sampling.AttackFrame(clip.Spec, age, move.windup, move.active, move.recovery);
            }
            CurrentClip = "pack04/" + action + "_" + ActionPack04Library.Direction(facing.x, facing.y);
            CurrentFrame = Mathf.Clamp(frame, 0, clip.Frames.Length - 1);
            _sampledSprite = clip.Frames[CurrentFrame]; _sampledFlip = false;
            return true;
        }
        private static void GetDirection(Vector2 facing, out string direction, out bool flip)
        {
            direction = Mathf.Abs(facing.x) > Mathf.Abs(facing.y) ? "s" : facing.y > 0 ? "b" : "f";
            flip = direction == "s" && facing.x < 0;
        }

        private void OnAttack()
        {
            LockDirection(_attack.CurrentMove.aim.snapOnFire ? _attack.AttackDirection : _player.Facing);
            _oneShot = null;
            if (_attack.IsProstheticSkill && TrySamplePack04("rend", _lockedFacing, 0, true)) return;
            if (_attack.IsWhirlFinisher && TrySamplePack04("whirl", _lockedFacing, 0, true)) return;
            _attackAction = _attack.IsSkill ? "charge_release" : _attack.ComboIndex == 0 ? "attack" : _attack.ComboIndex == 1 ? "attack2" : "attack3";
            if (TrySampleDiagonal(_attackAction, _lockedFacing, 0, attack: true)) return;
            if (ResourcesReady) Sample(_attackAction + "_" + _lockedDirection, _lockedFlip, 0);
        }
        private void OnCharge()
        {
            LockDirection(_player.Facing); _oneShot = null;
            if (TrySampleDiagonal("charge", _lockedFacing, 0)) return;
            if (ResourcesReady) Sample("charge_" + _lockedDirection, _lockedFlip, 0);
        }
        private void OnStrike()
        {
            if (!_attack.CurrentMove.aim.snapOnFire) LockDirection(_player.Facing);
            if (_attack.IsProstheticSkill && TrySamplePack04("rend", _lockedFacing, 0, true, true)) return;
            if (_attack.IsWhirlFinisher && TrySamplePack04("whirl", _lockedFacing, 0, true, true)) return;
            if (TrySampleDiagonal(_attackAction, _lockedFacing, 0, attack: true, contact: true)) return;
            // The impact callback can start hit stop before LateUpdate. Show contact immediately, then hold it.
            if (ResourcesReady) Sample(_attackAction + "_" + _lockedDirection, _lockedFlip, 6);
        }
        private void OnAttackEnded() { _locomotionAge = 0; }
        private void OnDash()
        {
            LockDirection(_player.Facing); _dashAge = 0; _dashFrame = Time.frameCount; _oneShot = null;
            if (TrySampleMovement("dash", _lockedFacing, 0, DashDuration)) return;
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
            _oneShot = action; _oneShotAge = 0; _oneShotFrame = Time.frameCount;
            if (TrySampleDiagonal(action, _lockedFacing, 0)) return;
            if (TrySamplePack04(action, _lockedFacing, 0)) return;
            if (ResourcesReady) Sample(action + "_" + _lockedDirection, _lockedFlip, 0);
        }

        public void PlayInteract()
        {
            if (_dead || (_attack != null && _attack.IsAttacking) || (_player != null && _player.IsDashing)) return;
            LockDirection(_player != null ? _player.Facing : Vector2.down);
            BeginOneShot("interact");
        }

        public void ResetPreview()
        {
            _dead = false; _oneShot = null; _oneShotAge = 0; _dashAge = 0; _locomotionAge = 0;
            _locomotion = "idle"; _sampledSprite = null; CurrentClip = null; CurrentFrame = 0;
        }

    }
}
