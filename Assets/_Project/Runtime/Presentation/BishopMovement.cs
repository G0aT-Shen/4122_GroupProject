using UnityEngine;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Three authored directions per boss phase, driven by actual physics travel. W mirrors E.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(DrownedPortBoss), typeof(SpriteRenderer), typeof(EnemyChaser))]
    public sealed class BishopMovement : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float referenceSpeed = 1.5f;
        private DrownedPortBoss _boss;
        private EnemyChaser _chaser;
        private Health _health;
        private Rigidbody2D _body;
        private SpriteRenderer _renderer;
        private YSortRenderer _sorting;
        private BishopP1Attack _attacks;
        private BishopP2Attack _phaseTwoAttacks;
        private BishopP3Attack _phaseThreeAttacks;
        private Sprite _legacySprite;
        private bool _legacyFlip, _moving, _showingFrames;
        private int _displayPhase;
        private float _legacyFootOffset, _phase;
        private Vector2 _lastPosition;
        public string Facing { get; private set; } = "s";
        public int DisplayedFrame { get; private set; }
        public string CurrentMotion { get; private set; } = "idle_s";
        public int DisplayedPhase => _displayPhase;
        public void SetAttackPresentation(BishopP1Attack attacks) => _attacks = attacks;
        public void SetPhaseTwoAttackPresentation(BishopP2Attack attacks) => _phaseTwoAttacks = attacks;
        public void SetPhaseThreeAttackPresentation(BishopP3Attack attacks) => _phaseThreeAttacks = attacks;

        public static BishopMovement TryAttach(DrownedPortBoss boss)
        {
            if (boss == null || !BishopMovementFrames.IsReady(boss.Phase)) return null;
            return boss.GetComponent<BishopMovement>() ?? boss.gameObject.AddComponent<BishopMovement>();
        }

        private void Awake()
        {
            _boss = GetComponent<DrownedPortBoss>();
            _chaser = GetComponent<EnemyChaser>();
            _health = GetComponent<Health>();
            _body = GetComponent<Rigidbody2D>();
            _renderer = GetComponent<SpriteRenderer>();
            _sorting = GetComponent<YSortRenderer>();
            _legacySprite = _renderer.sprite;
            _legacyFlip = _renderer.flipX;
            _legacyFootOffset = _sorting != null ? _sorting.FootY - transform.position.y : 0;
        }

        private void OnEnable()
        {
            _lastPosition = _body != null ? _body.position : (Vector2)transform.position;
            _moving = false;
            _phase = 0;
            _displayPhase = 0;
        }

        private void FixedUpdate()
        {
            var position = _body != null ? _body.position : (Vector2)transform.position;
            var delta = position - _lastPosition;
            _lastPosition = position;
            _moving = !_health.IsDead && _chaser.isActiveAndEnabled && !_chaser.IsStaggered &&
                delta.sqrMagnitude >= .0000001f && delta.sqrMagnitude <= .25f;
            if (!_moving || _boss.ResourcesPreparing) return;
            Facing = BishopMovementFrames.Direction(delta, Facing);
            var count = BishopMovementFrames.FrameCount(_boss.Phase, Facing);
            if (count == 0) { _phase = 0; return; }
            var cycleDistance = referenceSpeed * count / BishopMovementFrames.FramesPerSecond;
            _phase = Mathf.Repeat(_phase + delta.magnitude / cycleDistance, 1);
        }

        private void LateUpdate()
        {
            if (_health.IsDead) { RestoreLegacy(); return; }
            if (_boss.ResourcesPreparing) return;
            var phase = _boss.Phase;
            if (!BishopMovementFrames.IsReady(phase)) { RestoreLegacy(); return; }
            if (!_showingFrames) { _showingFrames = true; _sorting?.SetFootOffsetY(0); }
            // Retain the same sprite during pause and between physics steps.
            var phaseChanged = _displayPhase != phase;
            if (Time.deltaTime <= 0 && !phaseChanged) return;
            if (phaseChanged) { _displayPhase = phase; _phase = 0; _moving = false; }
            if (_attacks != null && _attacks.IsAttacking && phase == 1)
            {
                _moving = false; _phase = 0;
                Facing = _attacks.Facing; DisplayedFrame = _attacks.AnimationFrame;
                _renderer.sprite = _attacks.CurrentSprite;
                _renderer.flipX = Facing == "w";
                CurrentMotion = _attacks.CurrentMotion;
                return;
            }
            if (_phaseTwoAttacks != null && _phaseTwoAttacks.IsAttacking && phase == 2)
            {
                _moving = false; _phase = 0;
                Facing = _phaseTwoAttacks.Facing; DisplayedFrame = _phaseTwoAttacks.AnimationFrame;
                _renderer.sprite = _phaseTwoAttacks.CurrentSprite;
                _renderer.flipX = Facing == "w";
                CurrentMotion = _phaseTwoAttacks.CurrentMotion;
                return;
            }
            if (_phaseThreeAttacks != null && _phaseThreeAttacks.IsAttacking && phase == 3)
            {
                _moving = false; _phase = 0;
                Facing = _phaseThreeAttacks.Facing; DisplayedFrame = _phaseThreeAttacks.AnimationFrame;
                _renderer.sprite = _phaseThreeAttacks.CurrentSprite;
                _renderer.flipX = Facing == "w";
                CurrentMotion = _phaseThreeAttacks.CurrentMotion;
                return;
            }
            if (!_moving) Facing = BishopMovementFrames.Direction(_chaser.Facing, Facing);
            var count = BishopMovementFrames.FrameCount(phase, Facing);
            DisplayedFrame = _moving && count > 0 ? Mathf.Min(count - 1, Mathf.FloorToInt(_phase * count)) : 0;
            _renderer.sprite = _moving && count > 0 ? BishopMovementFrames.Walk(phase, Facing, DisplayedFrame) : BishopMovementFrames.Idle(phase, Facing);
            _renderer.flipX = Facing == "w";
            CurrentMotion = (_moving && count > 0 ? "walk_" : "idle_") + Facing;
        }

        private void RestoreLegacy()
        {
            if (!_showingFrames) return;
            _renderer.sprite = _legacySprite;
            _renderer.flipX = _legacyFlip;
            _sorting?.SetFootOffsetY(_legacyFootOffset);
            _showingFrames = false;
            _displayPhase = 0;
            CurrentMotion = "legacy";
        }

        private void OnDisable() { RestoreLegacy(); _moving = false; }
    }
}
