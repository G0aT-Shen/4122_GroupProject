using UnityEngine;

namespace Whisper.Presentation
{
    [DefaultExecutionOrder(200)]
    public sealed class CombatCameraImpulse : MonoBehaviour
    {
        private float _strength;
        private Vector3 _offset;
        // Remove last frame's presentation offset before the map camera frames its bounds.
        private void Update() { transform.position -= _offset; _offset = Vector3.zero; }
        public void AddImpact(float strength) { _strength = Mathf.Min(.13f, _strength + strength); }
        private void LateUpdate()
        {
            _strength = Mathf.MoveTowards(_strength, 0, Time.deltaTime * .85f);
            if (CombatEffects.ReducedMotion || !PresentationSettings.ScreenShake || Time.timeScale == 0) return;
            var phase = Time.time * 65f;
            _offset = new Vector3(Mathf.Sin(phase), Mathf.Sin(phase * 1.27f), 0) * _strength;
            transform.position += _offset;
        }
        private void OnDisable() { transform.position -= _offset; _offset = Vector3.zero; _strength = 0; }
    }
}
