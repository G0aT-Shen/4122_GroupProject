using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Tracks foreground coverage without fading the authored artwork.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ForegroundOccluder2D : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private int _playerOverlapCount;
        private bool _isOccluded;

        public bool IsOccluded => _isOccluded;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            SetOpaque();
        }

        private void OnEnable()
        {
            SetOpaque();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            _playerOverlapCount++;
            SetOccluded(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
            {
                return;
            }

            _playerOverlapCount = Mathf.Max(0, _playerOverlapCount - 1);
            if (_playerOverlapCount == 0)
            {
                SetOccluded(false);
            }
        }

        private void OnDisable()
        {
            _playerOverlapCount = 0;
            SetOccluded(false, true);
        }

        public void Configure(float fullAlpha, float fadedAlpha, float speed)
        {
            // Retain the legacy API for existing builders. No configuration may
            // re-enable fading; spatial sorting and the PNG cutout decide visibility.
            SetOpaque();
        }

        public void SetOccluded(bool occluded, bool immediate = false)
        {
            _isOccluded = occluded;
            SetOpaque();
        }

        public static float ResolveAlpha(bool occluded, float fullAlpha, float fadedAlpha)
        {
            return 1f;
        }

        private void SetOpaque()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            var color = _renderer.color;
            color.a = 1f;
            _renderer.color = color;
        }
    }
}
