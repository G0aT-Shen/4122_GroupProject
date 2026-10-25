using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Enemy;

namespace Whisper.Blessings
{
    /// <summary>
    /// A small combat-only mist encounter. The latent enemy always has a readable silhouette,
    /// pursues without dealing contact damage while concealed, and cycles through a warned, hittable reveal.
    /// Breaking mist permanently ends that cycle for the room.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MistRevealRoomContent : MonoBehaviour
    {
        public const float ConcealSeconds = 4f;
        public const float ExposedSeconds = 2.6f;
        public const float RevealGraceSeconds = .8f;
        private const float ClearRadius = 3.2f;
        private const float EffectPixelsPerUnit = 128f;
        private Health _enemy, _player;
        private Rigidbody2D _body;
        private SpriteRenderer _original, _silhouette, _fog, _warning;
        private bool _originalEnabled;
        private readonly List<Behaviour> _threats = new();
        private readonly List<bool> _threatEnabled = new();
        private readonly List<Texture2D> _textures = new();
        private readonly List<Sprite> _sprites = new();
        private Vector2[] _clearPoints;
        private float _phaseUntil, _readyAt;
        private bool _configured, _approachRevealed, _threatsRestored;
        public bool IsConcealed { get; private set; }
        public bool PermanentlyRevealed { get; private set; }
        public bool ThreatsActive => _threatsRestored;
        public bool FogVisible => _fog != null && _fog.gameObject.activeSelf;
        public SpriteRenderer SilhouetteRenderer => _silhouette;
        public int RevealCount { get; private set; }

        public static MistRevealRoomContent ConfigureEnemy(Transform roomRoot, Health enemy, Health player,
            int wave, int enemyIndex, bool isCombatRoom, string nodeId, Vector2[] clearPoints = null)
        {
            // isCombatRoom is supplied only for the ordinary combat type by the campaign.
            // Never add this content to shops, rest rooms, treasure, entrance or the boss arena.
            if (!isCombatRoom || wave != 1 || roomRoot == null || enemy == null || player == null)
                return null;
            if (enemy.GetComponent<MistRevealRoomContent>() != null) return enemy.GetComponent<MistRevealRoomContent>();
            // Pick the first safe spawn, since a fixed index can overlap an arrival or interaction area.
            // Include inactive enemies so a cleared mist enemy does not allow a second placement.
            if (roomRoot.GetComponentInChildren<MistRevealRoomContent>(true) != null) return null;
            if (clearPoints != null)
                foreach (var point in clearPoints)
                    if (Vector2.Distance(enemy.transform.position, point) < ClearRadius) return null;
            var content = enemy.gameObject.AddComponent<MistRevealRoomContent>();
            content.Configure(player, clearPoints);
            return content;
        }

        private void Configure(Health player, Vector2[] clearPoints)
        {
            _enemy = GetComponent<Health>(); _player = player; _body = GetComponent<Rigidbody2D>();
            _original = GetComponent<SpriteRenderer>();
            _originalEnabled = _original != null && _original.enabled;
            _clearPoints = clearPoints == null ? new Vector2[0] : (Vector2[])clearPoints.Clone();
            // This includes the chase and the current/future ordinary attack component together.
            // Health and presentation components are deliberately left running.
            foreach (var behaviour in GetComponents<MonoBehaviour>())
                if (behaviour.GetType().Namespace == "Whisper.Enemy")
                { _threats.Add(behaviour); _threatEnabled.Add(behaviour.enabled); }

            var revealable = GetComponent<BlessingRevealable>();
            if (revealable == null) revealable = gameObject.AddComponent<BlessingRevealable>();
            revealable.Configure(BlessingRevealable.RevealKind.HiddenEnemy);
            CreateVisuals();
            _enemy.Damaged += OnDamaged;
            _configured = true;
            EnterConcealment();
        }

        private SpriteRenderer Child(string label, int order)
        {
            var go = new GameObject(label); go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = (_original != null ? _original.sortingOrder : 0) + order;
            if (_original != null) renderer.sortingLayerID = _original.sortingLayerID;
            return renderer;
        }

        private void CreateVisuals()
        {
            _fog = Child("Local combat mist", 1);
            _fog.transform.localPosition = Vector3.up * .65f;
            _fog.sprite = BuildMist();
            _fog.gameObject.AddComponent<BlessingRevealable>().Configure(BlessingRevealable.RevealKind.FogLayer);
            // This clone remains visible above the fog, including throughout the concealed phase.
            _silhouette = Child("Readable latent enemy silhouette", 2);
            if (_original != null)
            {
                _silhouette.sprite = _original.sprite;
                _silhouette.flipX = _original.flipX; _silhouette.flipY = _original.flipY;
            }
            _silhouette.color = new Color(.58f, .76f, .75f, .72f);
            _warning = Child("Mist emergence warning", 3);
            _warning.sprite = BuildWarning();
            var top = _original != null && _original.sprite != null
                ? _original.sprite.bounds.max.y : 1.8f;
            _warning.transform.localPosition = Vector3.up * (top + .22f);
        }

        private Sprite MakeSprite(string label, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            { name = label, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels); texture.Apply(false, true); _textures.Add(texture);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, .5f), EffectPixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = label; sprite.hideFlags = HideFlags.HideAndDontSave; _sprites.Add(sprite);
            return sprite;
        }

        private Sprite BuildMist()
        {
            const int width = 480, height = 320;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                // Soft painterly density; the texture is static, so there is no flicker or crawling noise.
                var px = (x + .5f - width * .5f) / (width * .48f);
                var py = (y + .5f - height * .5f) / (height * .46f);
                var noise = Mathf.PerlinNoise(px * 1.7f + 3.1f, py * 2.1f + 6.7f);
                var edge = px * px + py * py + (noise - .5f) * .20f;
                var opacity = (1f - Fade(.35f, 1f, edge)) * Mathf.Lerp(.38f, .72f, noise);
                var shade = Color.Lerp(new Color(.17f, .25f, .29f), new Color(.35f, .45f, .48f), noise);
                shade.a = opacity;
                pixels[y * width + x] = shade;
            }
            return MakeSprite("Soft local mist", width, height, pixels);
        }

        private Sprite BuildWarning()
        {
            const int width = 48, height = 64;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var px = (x + .5f - width * .5f) / width;
                var py = (y + .5f) / height;
                var stem = Mathf.Max(Mathf.Abs(px) - .055f, Mathf.Abs(py - .64f) - .22f);
                var dot = new Vector2(px, py - .21f).magnitude - .055f;
                var distance = Mathf.Min(stem, dot);
                var opacity = 1f - Fade(0, .025f, distance);
                var core = 1f - Fade(-.025f, 0, distance);
                var shade = Color.Lerp(new Color(.09f, .13f, .16f), Color.white, core);
                shade.a = opacity;
                pixels[y * width + x] = shade;
            }
            return MakeSprite("Mist warning marker", width, height, pixels);
        }

        private static float Fade(float from, float to, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        private void SetThreats(bool enabled, bool allowMovement = false)
        {
            for (var i = 0; i < _threats.Count; i++)
                if (_threats[i] != null)
                    _threats[i].enabled = _threatEnabled[i] &&
                        (enabled || (allowMovement && _threats[i] is EnemyChaser));
            _threatsRestored = enabled;
            if (!enabled && !allowMovement && _body != null) _body.linearVelocity = Vector2.zero;
        }

        private void EnterConcealment()
        {
            IsConcealed = true;
            _phaseUntil = Time.time + ConcealSeconds;
            // Concealment hides the body, not its movement. Damage stays disabled while it pursues.
            SetThreats(false, allowMovement: true);
            if (_original != null) _original.enabled = false;
            _silhouette.enabled = true;
            _fog.gameObject.SetActive(true);
            _warning.enabled = true;
            _warning.color = new Color(.64f, .81f, .80f, 1);
        }

        private void EnterVisible()
        {
            IsConcealed = false;
            RevealCount++;
            _phaseUntil = PermanentlyRevealed ? float.PositiveInfinity : Time.time + ExposedSeconds;
            _readyAt = Time.time + RevealGraceSeconds;
            SetThreats(false);
            if (_original != null) _original.enabled = _originalEnabled;
            _silhouette.enabled = false;
            _fog.gameObject.SetActive(false);
            _warning.enabled = true;
            _warning.color = new Color(.98f, .73f, .32f, 1);
        }

        public void Reveal()
        {
            if (!_configured || PermanentlyRevealed) return;
            PermanentlyRevealed = true;
            EnterVisible();
        }

        private void OnDamaged(int amount)
        {
            if (IsConcealed && !_enemy.IsDead) EnterVisible();
        }

        private bool InClearZone()
        {
            foreach (var point in _clearPoints)
                if (Vector2.Distance(transform.position, point) < ClearRadius) return true;
            return false;
        }

        private void Update()
        {
            if (!_configured || _enemy.IsDead || _player == null || _player.IsDead) return;
            if (!PermanentlyRevealed && InClearZone())
            {
                if (IsConcealed) EnterVisible();
                _phaseUntil = Time.time + ExposedSeconds;
            }
            if (IsConcealed)
            {
                var close = !_approachRevealed && Vector2.Distance(transform.position, _player.transform.position) < 2.6f;
                if (Time.time >= _phaseUntil || close)
                {
                    if (close) _approachRevealed = true;
                    EnterVisible();
                }
                return;
            }
            if (!_threatsRestored && Time.time >= _readyAt)
            { SetThreats(true); _warning.enabled = false; }
            if (!PermanentlyRevealed && Time.time >= _phaseUntil) EnterConcealment();
        }

        private void FixedUpdate()
        {
            // Only the emergence warning pauses movement; concealed enemies keep pursuing.
            if (_configured && !IsConcealed && !_threatsRestored && _body != null)
                _body.linearVelocity = Vector2.zero;
        }

        private void OnDisable()
        {
            if (!_configured) return;
            if (_original != null) _original.enabled = _originalEnabled;
            if (_silhouette != null) _silhouette.enabled = false;
            if (_warning != null) _warning.enabled = false;
            if (_fog != null) _fog.gameObject.SetActive(false);
            SetThreats(true);
        }

        private void OnDestroy()
        {
            if (_enemy != null) _enemy.Damaged -= OnDamaged;
            foreach (var sprite in _sprites) if (sprite != null) Destroy(sprite);
            foreach (var texture in _textures) if (texture != null) Destroy(texture);
        }
    }
}
