using System;
using UnityEngine;

namespace Whisper.Presentation
{
    /// <summary>Small, interruptible Canvas transition. Hosts retain their existing menu and input ownership.</summary>
    [DefaultExecutionOrder(-230)]
    [DisallowMultipleComponent]
    public sealed class CanvasPanelTransition : MonoBehaviour
    {
        public const float Duration = .12f;
        private static readonly Vector2 HiddenOffset = new Vector2(0, -12);
        private RectTransform _panel;
        private CanvasGroup _group;
        private Vector2 _restPosition, _offset, _fromOffset;
        private float _fromAlpha, _age;
        private bool _initialized, _applying, _completedVisible;
        public bool TargetVisible { get; private set; }
        public bool IsTransitioning { get; private set; }
        public bool IsClosing => IsTransitioning && !TargetVisible;
        public bool CanInteract => TargetVisible && !IsTransitioning && gameObject.activeInHierarchy;
        public event Action Hidden;
        public event Action Shown;

        public static CanvasPanelTransition Attach(RectTransform root, RectTransform movingPanel)
        {
            if (root == null || movingPanel == null) throw new ArgumentNullException();
            var transition = root.GetComponent<CanvasPanelTransition>();
            if (transition == null) transition = root.gameObject.AddComponent<CanvasPanelTransition>();
            transition.Initialize(movingPanel);
            return transition;
        }

        private void Initialize(RectTransform movingPanel)
        {
            if (_initialized)
            {
                if (_panel != movingPanel) throw new InvalidOperationException("A panel transition cannot change its moving panel.");
                return;
            }
            _panel = movingPanel;
            _group = GetComponent<CanvasGroup>();
            if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();
            _restPosition = _panel.anchoredPosition;
            TargetVisible = gameObject.activeSelf;
            _completedVisible = TargetVisible;
            _offset = TargetVisible ? Vector2.zero : HiddenOffset;
            _group.alpha = TargetVisible ? 1 : 0;
            _group.blocksRaycasts = _group.interactable = TargetVisible;
            _initialized = true;
            ApplyOffset();
        }

        /// <summary>Call after the host assigns a new resting layout; animation never moves long-list contents.</summary>
        public void RebaseLayout()
        {
            if (!_initialized) return;
            _restPosition = _panel.anchoredPosition;
            ApplyOffset();
        }

        public void SetVisible(bool visible, bool immediate = false)
        {
            if (!_initialized) throw new InvalidOperationException("Attach a moving panel first.");
            if (visible == TargetVisible)
            {
                if (IsTransitioning && (immediate || CombatEffects.ReducedMotion || !isActiveAndEnabled)) Complete();
                return;
            }
            TargetVisible = visible;
            _fromAlpha = _group.alpha;
            _fromOffset = _offset;
            _age = 0;
            IsTransitioning = true;
            if (visible) gameObject.SetActive(true);
            // The full backdrop keeps intercepting pointer input throughout either transition.
            _group.blocksRaycasts = true;
            _group.interactable = false;
            if (immediate || CombatEffects.ReducedMotion || !isActiveAndEnabled) Complete();
        }

        private void Update() => Advance(Time.unscaledDeltaTime);

        /// <summary>Advance using an unscaled delta. Exposed for deterministic transition verification.</summary>
        public void Advance(float unscaledDeltaTime)
        {
            if (float.IsNaN(unscaledDeltaTime) || float.IsInfinity(unscaledDeltaTime) || unscaledDeltaTime < 0)
                throw new ArgumentOutOfRangeException(nameof(unscaledDeltaTime));
            if (!IsTransitioning) return;
            if (CombatEffects.ReducedMotion) { Complete(); return; }
            _age += unscaledDeltaTime;
            float t = Mathf.Clamp01(_age / Duration);
            float eased = t * t * (3 - 2 * t);
            _group.alpha = Mathf.Lerp(_fromAlpha, TargetVisible ? 1 : 0, eased);
            _offset = Vector2.Lerp(_fromOffset, TargetVisible ? Vector2.zero : HiddenOffset, eased);
            ApplyOffset();
            if (t >= 1) Complete();
        }

        private void Complete(bool notify = true)
        {
            bool changed = IsTransitioning || _completedVisible != TargetVisible;
            IsTransitioning = false;
            _completedVisible = TargetVisible;
            _group.alpha = TargetVisible ? 1 : 0;
            _offset = TargetVisible ? Vector2.zero : HiddenOffset;
            _group.blocksRaycasts = _group.interactable = TargetVisible;
            ApplyOffset();
            if (!TargetVisible && gameObject.activeSelf)
            {
                _applying = true;
                gameObject.SetActive(false);
                _applying = false;
            }
            if (notify && changed)
            {
                if (TargetVisible) Shown?.Invoke();
                else Hidden?.Invoke();
            }
        }

        private void ApplyOffset()
        {
            if (_panel != null) _panel.anchoredPosition = _restPosition + _offset;
        }

        private void OnEnable()
        {
            if (_initialized && TargetVisible && !IsTransitioning) Shown?.Invoke();
            else if (_initialized && !TargetVisible && !IsTransitioning && gameObject.activeSelf)
            {
                // External activation must not leave an invisible root claiming menu ownership.
                _applying = true;
                gameObject.SetActive(false);
                _applying = false;
            }
        }

        private void OnDisable()
        {
            if (!_initialized || _applying) return;
            if (!gameObject.activeSelf) TargetVisible = false;
            // A disabled owner cannot tick a coroutine. Finish its latest target deterministically.
            Complete(notify: !TargetVisible);
        }
    }
}
