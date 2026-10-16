using UnityEngine;

namespace Whisper.Presentation
{
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField, Range(0f, 1f)] private float smoothing = 0.16f;
        private float _impact;
        private Vector3 _lastOffset;
        public void AddImpact(float strength) { _impact = Mathf.Min(.12f, _impact + strength); }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            var current = transform.position - _lastOffset;
            var desired = new Vector3(target.position.x, target.position.y, current.z);
            _impact = Mathf.MoveTowards(_impact,0,Time.unscaledDeltaTime*.7f);
            float phase=Time.unscaledTime*70f;
            _lastOffset = CombatEffects.ReducedMotion || !PresentationSettings.ScreenShake || Time.timeScale == 0
                ? Vector3.zero : new Vector3(Mathf.Sin(phase),Mathf.Sin(phase*1.3f),0)*_impact;
            transform.position = Vector3.Lerp(current, desired, 1f - Mathf.Pow(smoothing, Time.deltaTime * 60f)) + _lastOffset;
        }

        private void OnDisable() { transform.position -= _lastOffset; _lastOffset=Vector3.zero; _impact=0; }
    }
}
