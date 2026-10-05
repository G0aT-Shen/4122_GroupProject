using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Only fade opaque artwork covering the player's head/torso, not its transparent rectangle.</summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(ForegroundOccluder2D))]
    public sealed class EntranceLayerOccluder : MonoBehaviour
    {
        [SerializeField] private float footY;
        [SerializeField] private bool alwaysInFront;
        private Transform _player;
        private SpriteRenderer _renderer;
        private ForegroundOccluder2D _fade;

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

        public void BindPlayer(Transform player) => _player = player;

        private void LateUpdate()
        {
            if (_player == null) return;
            bool behind = alwaysInFront || _player.position.y > transform.parent.position.y + footY;
            _fade.SetOccluded(behind && (Covers(_player.position + Vector3.up * 1.4f) ||
                                         Covers(_player.position + Vector3.up * .8f)));
        }

        public bool Covers(Vector3 point)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            var sprite = _renderer.sprite;
            if (sprite == null || !_renderer.bounds.Contains(point)) return false;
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
