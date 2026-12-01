using UnityEngine;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    /// <summary>PixelFX flipbooks driven by the actual prosthetic damage window.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerAttack), typeof(Health))]
    public sealed class ProstheticStrikeEffects : MonoBehaviour
    {
        public const float EffectPixelsPerUnit = 48f;
        private PlayerAttack _attack;
        private Health _health;
        private SpriteRenderer _renderer;
        private Sprite[] _frames;
        private Material _defaultMaterial, _rendMaterial;
        private MaterialPropertyBlock _footprintProperties;
        private float _age, _duration, _worldScale, _contactElapsed;
        private float _reach, _radius, _cosHalfArc;
        private Vector2 _direction;
        public bool Visible => _renderer != null && _renderer.enabled;
        public bool IsWhirl { get; private set; }
        public float OuterRadius { get; private set; }
        public SpriteRenderer EffectRenderer => _renderer;

        private void Awake()
        {
            _attack = GetComponent<PlayerAttack>(); _health = GetComponent<Health>();
            var go = new GameObject("Prosthetic strike footprint"); go.transform.SetParent(transform, false);
            _renderer = go.AddComponent<SpriteRenderer>(); _renderer.enabled = false;
            _defaultMaterial = _renderer.sharedMaterial;
            var shader = Resources.Load<Shader>("Presentation/RendFootprint");
            if (shader != null) _rendMaterial = new Material(shader) { name = "Rend actual damage footprint" };
            _footprintProperties = new MaterialPropertyBlock();
        }
        private void OnEnable()
        {
            _attack.ActiveWindowOpened += OnStrike; _attack.AttackEnded += Clear; _health.Damaged += OnHurt;
        }
        private void OnDisable()
        {
            _attack.ActiveWindowOpened -= OnStrike; _attack.AttackEnded -= Clear; _health.Damaged -= OnHurt; Clear();
        }
        private void OnHurt(int amount) => Clear();
        private void OnDestroy() { if (_rendMaterial != null) Destroy(_rendMaterial); }
        private void OnStrike()
        {
            if (!_attack.IsWhirlFinisher && !_attack.IsProstheticSkill) return;
            IsWhirl = _attack.IsWhirlFinisher;
            _frames = PixelVfxLibrary.Load(IsWhirl ? "prosthetic_whirl" : "prosthetic_rend");
            if (_frames == null || _frames.Length == 0) { Clear(); return; }
            var move = _attack.CurrentMove;
            OuterRadius = move.reach + move.radius; _direction = _attack.AttackDirection.normalized;
            _reach = move.reach; _radius = move.radius;
            _cosHalfArc = Mathf.Cos(move.arcDegrees * .5f * Mathf.Deg2Rad);
            _worldScale = OuterRadius / ((IsWhirl ? 120f : 110f) / EffectPixelsPerUnit);
            _renderer.sharedMaterial = IsWhirl || _rendMaterial == null ? _defaultMaterial : _rendMaterial;
            if (IsWhirl) _renderer.SetPropertyBlock(null);
            // Start on the actual contact event, including a slow frame that skips
            // the active window. Remaining time stays in attack-progress units:
            // Elapsed already includes speed changes and excludes impact pauses.
            _contactElapsed = _attack.Elapsed;
            _age = 0; _duration = Mathf.Max(.001f, move.Duration - _contactElapsed);
            _renderer.sprite = _frames[0]; _renderer.color = Color.white; _renderer.enabled = true;
            RefreshPosition();
        }
        private void LateUpdate()
        {
            if (!Visible) return;
            if (_health.IsDead || !_attack.IsAttacking) { Clear(); return; }
            _age = Mathf.Max(0, _attack.Elapsed - _contactElapsed);
            if (_age >= _duration) { Clear(); return; }
            _renderer.sprite = _frames[Mathf.Min(_frames.Length - 1, (int)(_age / _duration * _frames.Length))];
            RefreshPosition();
        }
        private void RefreshPosition()
        {
            var position = transform.position;
            position.x = Mathf.Round(position.x * 48) / 48; position.y = Mathf.Round(position.y * 48) / 48;
            _renderer.transform.position = position;
            _renderer.transform.rotation = IsWhirl ? Quaternion.identity : Quaternion.Euler(0,0,Mathf.Atan2(_direction.y,_direction.x)*Mathf.Rad2Deg);
            var scale = transform.lossyScale;
            _renderer.transform.localScale = new Vector3(_worldScale / Mathf.Max(.001f,Mathf.Abs(scale.x)),
                _worldScale / Mathf.Max(.001f,Mathf.Abs(scale.y)),1);
            _renderer.sortingOrder = YSortRenderer.CalculateSortingOrder(transform.position.y,1000,100) - 1;
            if (!IsWhirl)
            {
                // The art is authored around the player. Clip its visible pixels to
                // the same forward circle/cone intersection as PlayerAttack, even
                // when a profile changes or pixel snapping shifts the renderer.
                var origin = transform.position;
                _footprintProperties.SetVector("_StrikeOrigin", new Vector4(origin.x,origin.y,0,0));
                _footprintProperties.SetVector("_StrikeDirection", new Vector4(_direction.x,_direction.y,0,0));
                _footprintProperties.SetFloat("_StrikeReach", _reach);
                _footprintProperties.SetFloat("_StrikeRadius", _radius);
                _footprintProperties.SetFloat("_CosHalfArc", _cosHalfArc);
                _renderer.SetPropertyBlock(_footprintProperties);
            }
        }
        public void Clear() { if (_renderer != null) _renderer.enabled = false; }
    }
}
