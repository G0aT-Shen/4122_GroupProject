using UnityEngine;

namespace Whisper.Presentation
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ForegroundOccluder2D : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float normalAlpha = 1f;
        [SerializeField, Range(0f, 1f)] private float occludedAlpha = 0.28f;
        [SerializeField, Min(0f)] private float fadeSpeed = 7f;

        private SpriteRenderer _renderer;
        private int _playerOverlapCount;
        private float _targetAlpha;
        private bool _isOccluded;

        public bool IsOccluded => _isOccluded;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _targetAlpha = normalAlpha;
            SetRendererAlpha(normalAlpha);
        }

        private void Update()
        {
            var color = _renderer.color;
            color.a = Mathf.MoveTowards(color.a, _targetAlpha, fadeSpeed * Time.deltaTime);
            _renderer.color = color;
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
            normalAlpha = Mathf.Clamp01(fullAlpha);
            occludedAlpha = Mathf.Clamp01(fadedAlpha);
            fadeSpeed = Mathf.Max(0f, speed);
            SetOccluded(IsOccluded, true);
        }

        public void SetOccluded(bool occluded, bool immediate = false)
        {
            _isOccluded = occluded;
            _targetAlpha = ResolveAlpha(occluded, normalAlpha, occludedAlpha);
            if (immediate)
            {
                SetRendererAlpha(_targetAlpha);
            }
        }

        public static float ResolveAlpha(bool occluded, float fullAlpha, float fadedAlpha)
        {
            return Mathf.Clamp01(occluded ? fadedAlpha : fullAlpha);
        }

        private void SetRendererAlpha(float alpha)
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<SpriteRenderer>();
            }

            var color = _renderer.color;
            color.a = alpha;
            _renderer.color = color;
        }
    }
}
