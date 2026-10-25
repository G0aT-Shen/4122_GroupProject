using UnityEngine;
using Whisper.Core;
using Whisper.Player;

namespace Whisper.Presentation
{
    /// <summary>
    /// Short, soft-edged ground discharges for the added prosthetic hit shapes.
    /// The authored body and frame-locked weapon stay intact; these are energy effects,
    /// not a stretched or detached replacement weapon.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerAttack), typeof(Health))]
    public sealed class ProstheticStrikeEffects : MonoBehaviour
    {
        public const float EffectPixelsPerUnit = 128f;
        private const float Ppu = EffectPixelsPerUnit;
        private PlayerAttack _attack;
        private Health _health;
        private SpriteRenderer _renderer;
        private Texture2D _texture;
        private Sprite _sprite;
        private Color32[] _pixels;
        private float _age, _duration;
        private bool _visible;
        private bool _painted, _paintedWhirl;
        private float _paintedReach, _paintedRadius, _paintedArc;
        private Vector2 _paintedDirection;
        public bool Visible => _visible && _renderer != null && _renderer.enabled;
        public bool IsWhirl { get; private set; }
        public float OuterRadius { get; private set; }
        public SpriteRenderer EffectRenderer => _renderer;

        private void Awake()
        {
            _attack = GetComponent<PlayerAttack>();
            _health = GetComponent<Health>();
            var go = new GameObject("Prosthetic strike footprint");
            go.transform.SetParent(transform, false);
            _renderer = go.AddComponent<SpriteRenderer>();
            _renderer.sortingOrder = -2;
            _renderer.enabled = false;
        }

        private void OnEnable()
        {
            _attack.ActiveWindowOpened += OnStrike;
            _attack.AttackEnded += Clear;
            _health.Damaged += OnHurt;
        }

        private void OnDisable()
        {
            _attack.ActiveWindowOpened -= OnStrike;
            _attack.AttackEnded -= Clear;
            _health.Damaged -= OnHurt;
            Clear();
        }

        private void OnHurt(int amount) => Clear();

        private void OnStrike()
        {
            if (!_attack.IsWhirlFinisher && !_attack.IsProstheticSkill) return;
            IsWhirl = _attack.IsWhirlFinisher;
            var move = _attack.CurrentMove;
            OuterRadius = move.reach + move.radius;
            var direction = _attack.AttackDirection.normalized;
            var size = Mathf.CeilToInt((OuterRadius + .1f) * Ppu) * 2;
            EnsureCanvas(size);
            var copper = new Color32(204, 129, 66, 255);
            var light = new Color32(248, 211, 133, 255);
            var dark = new Color32(112, 64, 43, 255);
            var empty = new Color32(0, 0, 0, 0);
            var perpendicular = new Vector2(-direction.y, direction.x);
            // Reuse a painted footprint for repeated attacks in the same direction.
            // The higher-resolution texture is not rebuilt every frame or every combo.
            var repaint = !_painted || _paintedWhirl != IsWhirl || _paintedReach != move.reach ||
                _paintedRadius != move.radius || _paintedArc != move.arcDegrees ||
                (!IsWhirl && (_paintedDirection - direction).sqrMagnitude > .000001f);
            if (repaint)
            {
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var point = new Vector2((x + .5f - size * .5f) / Ppu, (y + .5f - size * .5f) / Ppu);
                var distance = point.magnitude;
                var pixel = empty;
                if (IsWhirl)
                {
                    // The full circumference is visible on the same frame as the full-circle hit.
                    var rim = OuterRadius - distance;
                    var angle = Mathf.Atan2(point.y, point.x);
                    var curl = Mathf.Repeat(angle * 4f + distance * 3f, Mathf.PI * 2f);
                    var rimAlpha = SoftBand(rim - .035f, .045f, .025f);
                    var shadowAlpha = SoftBand(rim - .09f, .045f, .035f) * .7f;
                    var curlAlpha = (1f - Fade(.06f, .32f, curl)) *
                        Fade(OuterRadius * .50f, OuterRadius * .60f, distance) *
                        (1f - Fade(OuterRadius * .78f, OuterRadius * .88f, distance));
                    pixel = rimAlpha > .01f ? WithAlpha(light, rimAlpha) :
                        shadowAlpha > .01f ? WithAlpha(dark, shadowAlpha) : WithAlpha(copper, curlAlpha * .8f);
                }
                else
                {
                    var fromCircle = (point - direction * move.reach).magnitude;
                    var angle = Vector2.Angle(direction, point);
                    if (fromCircle <= move.radius + .015f && angle <= move.arcDegrees * .5f + .5f)
                    {
                        var ahead = Vector2.Dot(point, direction);
                        var across = Vector2.Dot(point, perpendicular);
                        var edge = move.radius - fromCircle;
                        var scratch = across - Mathf.Sin(ahead * 2f) * .10f;
                        var boundary = Mathf.Max(SoftBand(edge - .035f, .045f, .025f),
                            SoftBand(angle - move.arcDegrees * .5f + 1f, 1.5f, 1f));
                        var cut = Mathf.Max(SoftBand(scratch, .055f, .035f),
                            SoftBand(Mathf.Abs(scratch) - .38f, .055f, .035f));
                        cut *= Fade(move.reach * .42f, move.reach * .62f, ahead);
                        pixel = boundary > .01f ? WithAlpha(light, boundary) : WithAlpha(copper, cut * .9f);
                    }
                }
                _pixels[y * size + x] = pixel;
            }
            _texture.SetPixels32(_pixels);
            _texture.Apply(false, false);
            _painted = true; _paintedWhirl = IsWhirl; _paintedDirection = direction;
            _paintedReach = move.reach; _paintedRadius = move.radius; _paintedArc = move.arcDegrees;
            }
            _renderer.sprite = _sprite;
            _renderer.color = Color.white;
            _renderer.enabled = _visible = true;
            _age = 0;
            _duration = Mathf.Max(.12f, move.active + move.recovery);
            RefreshPosition();
        }

        private static float SoftBand(float distance, float width, float feather) =>
            1f - Fade(Mathf.Max(0, width - feather), width, Mathf.Abs(distance));

        private static float Fade(float from, float to, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        private static Color32 WithAlpha(Color32 color, float alpha)
        {
            color.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255);
            return color;
        }

        private void EnsureCanvas(int size)
        {
            if (_texture != null && _texture.width == size) return;
            if (_sprite != null) Destroy(_sprite);
            if (_texture != null) Destroy(_texture);
            _texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Prosthetic soft strike", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
            };
            _pixels = new Color32[size * size];
            _painted = false;
            _sprite = Sprite.Create(_texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), Ppu, 0, SpriteMeshType.FullRect);
            _sprite.name = "Prosthetic strike area";
            _sprite.hideFlags = HideFlags.HideAndDontSave;
        }

        private void LateUpdate()
        {
            if (!_visible) return;
            if (_health.IsDead || !_attack.IsAttacking) { Clear(); return; }
            _age += Time.deltaTime;
            if (_age >= _duration) { Clear(); return; }
            // The flash has a finite lifetime, without idle movement or additive bloom.
            var alpha = 1f - Mathf.InverseLerp(_duration * .6f, _duration, _age);
            _renderer.color = new Color(1, 1, 1, alpha);
            RefreshPosition();
        }

        private void RefreshPosition()
        {
            var position = transform.position;
            _renderer.transform.position = position;
            var scale = transform.lossyScale;
            _renderer.transform.localScale = new Vector3(1f / Mathf.Max(.001f, Mathf.Abs(scale.x)),
                1f / Mathf.Max(.001f, Mathf.Abs(scale.y)), 1);
        }

        public void Clear()
        {
            _visible = false;
            if (_renderer != null) _renderer.enabled = false;
        }

        private void OnDestroy()
        {
            if (_sprite != null) Destroy(_sprite);
            if (_texture != null) Destroy(_texture);
        }
    }
}
