using UnityEngine;
using UnityEngine.Rendering;

namespace Whisper.Presentation
{
    /// <summary>Fade artwork covering the visible upper silhouette, using its effective scene sorting.</summary>
    [DefaultExecutionOrder(300)]
    [RequireComponent(typeof(SpriteRenderer), typeof(ForegroundOccluder2D))]
    public sealed class EntranceLayerOccluder : MonoBehaviour
    {
        [SerializeField] private float footY;
        [SerializeField] private bool alwaysInFront;
        private Transform _player;
        private SpriteRenderer _renderer;
        private ForegroundOccluder2D _fade;
        private SpriteRenderer _playerRenderer;
        private SortingGroup _playerGroup;
        public bool FadeEnabled { get; private set; } = true;

        public void SetFadeEnabled(bool value)
        {
            FadeEnabled = value;
            if (_fade == null) _fade = GetComponent<ForegroundOccluder2D>();
            _fade.Configure(1, value ? .42f : 1f, 6);
            if (!value) _fade.SetOccluded(false, true);
        }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _fade = GetComponent<ForegroundOccluder2D>();
            _fade.Configure(1, .42f, 6);
        }

        public void Configure(float authoredFootY, bool fixedForeground)
        {
            footY = authoredFootY;
            alwaysInFront = fixedForeground;
        }

        public void BindPlayer(Transform player)
        {
            _player = player;
            _playerRenderer = null;
            _playerGroup = null;
            if (player == null) return;
            var visual = player.GetComponentInChildren<CA01CharacterVisual>();
            _playerRenderer = visual != null ? visual.GetComponent<SpriteRenderer>() : player.GetComponent<SpriteRenderer>();
            if (_playerRenderer != null)
                _playerGroup = _playerRenderer.GetComponentInParent<SortingGroup>();
        }

        private void LateUpdate()
        {
            bool occluded = FadeEnabled && _player != null && IsInFrontOfPlayer() && CoversPlayer();
            // A fast dash must not spend its first covered frame fully hidden.
            // Uncovering still uses the normal smooth restoration in the fade component.
            _fade.SetOccluded(occluded, occluded && !_fade.IsOccluded);
        }

        private bool IsInFrontOfPlayer()
        {
            if (_playerRenderer != null)
            {
                bool grouped = _playerGroup != null && _playerGroup.enabled && _playerGroup.gameObject.activeInHierarchy;
                int playerLayer = grouped ? _playerGroup.sortingLayerID : _playerRenderer.sortingLayerID;
                int playerOrder = grouped ? _playerGroup.sortingOrder : _playerRenderer.sortingOrder;
                int layer = SortingLayer.GetLayerValueFromID(_renderer.sortingLayerID);
                int targetLayer = SortingLayer.GetLayerValueFromID(playerLayer);
                return layer > targetLayer || (layer == targetLayer && _renderer.sortingOrder > playerOrder);
            }
            return alwaysInFront || _player.position.y >= (transform.parent != null ? transform.parent.position.y : 0) + footY;
        }

        public bool CoversPlayer()
        {
            if (_playerRenderer == null)
                return _player != null && (Covers(_player.position + Vector3.up * 1.4f) ||
                                           Covers(_player.position + Vector3.up * .8f));
            var sprite = _playerRenderer.sprite;
            if (!_playerRenderer.enabled || !_playerRenderer.gameObject.activeInHierarchy || sprite == null ||
                !_renderer.bounds.Intersects(_playerRenderer.bounds)) return false;
            int covered = 0;
            foreach (var point in SpriteOcclusionProfile.Samples(sprite))
            {
                var local = new Vector3(_playerRenderer.flipX ? -point.x : point.x,
                    _playerRenderer.flipY ? -point.y : point.y, 0);
                if (Covers(_playerRenderer.transform.TransformPoint(local)) && ++covered >= 2) return true;
            }
            return false;
        }

        public bool Covers(Vector3 point)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            var sprite = _renderer.sprite;
            var bounds = _renderer.bounds;
            if (sprite == null || point.x < bounds.min.x || point.x > bounds.max.x ||
                point.y < bounds.min.y || point.y > bounds.max.y) return false;
            var local = transform.InverseTransformPoint(point);
            if (_renderer.flipX) local.x = -local.x;
            if (_renderer.flipY) local.y = -local.y;
            var rect = sprite.rect;
            int x = Mathf.FloorToInt(local.x * sprite.pixelsPerUnit + sprite.pivot.x);
            int y = Mathf.FloorToInt(local.y * sprite.pixelsPerUnit + sprite.pivot.y);
            if (x < 0 || y < 0 || x >= rect.width || y >= rect.height) return false;
            return sprite.texture.GetPixel(x + (int)rect.x, y + (int)rect.y).a > .5f;
        }
    }
}
