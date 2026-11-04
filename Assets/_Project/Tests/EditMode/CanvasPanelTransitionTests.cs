using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class CanvasPanelTransitionTests
    {
        private const string ReducedMotionKey = "Whisper.ReducedCombatMotion";
        private GameObject _root;
        private RectTransform _panel;
        private CanvasGroup _group;
        private CanvasPanelTransition _transition;
        private bool _oldReducedMotion, _hadReducedMotionPreference;
        private int _oldReducedMotionPreference;
        private float _oldTimeScale;
        private readonly Vector2 _rest = new Vector2(40, 20);

        [SetUp]
        public void SetUp()
        {
            _oldTimeScale = Time.timeScale;
            _oldReducedMotion = CombatEffects.ReducedMotion;
            _hadReducedMotionPreference = PlayerPrefs.HasKey(ReducedMotionKey);
            _oldReducedMotionPreference = PlayerPrefs.GetInt(ReducedMotionKey);
            CombatEffects.SetReducedMotion(false);
            _root = new GameObject("Panel transition test", typeof(RectTransform));
            _panel = (RectTransform)new GameObject("Moving panel", typeof(RectTransform)).transform;
            _panel.SetParent(_root.transform, false);
            _panel.anchoredPosition = _rest;
            _transition = CanvasPanelTransition.Attach((RectTransform)_root.transform, _panel);
            _transition.SetVisible(false, immediate: true);
            _group = _root.GetComponent<CanvasGroup>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            Time.timeScale = _oldTimeScale;
            CombatEffects.SetReducedMotion(_oldReducedMotion);
            if (_hadReducedMotionPreference) PlayerPrefs.SetInt(ReducedMotionKey, _oldReducedMotionPreference);
            else PlayerPrefs.DeleteKey(ReducedMotionKey);
        }

        [Test]
        public void OpeningUsesShortOffsetAndOnlyEnablesInteractionAtTheEnd()
        {
            _transition.SetVisible(true);
            Assert.That(_root.activeSelf, Is.True);
            Assert.That(_group.blocksRaycasts, Is.True);
            Assert.That(_transition.CanInteract, Is.False);
            _transition.Advance(.06f);
            Assert.That(_group.alpha, Is.EqualTo(.5f).Within(.001f));
            Assert.That(_panel.anchoredPosition.y, Is.EqualTo(_rest.y - 6).Within(.001f));
            _transition.Advance(.06f);
            Assert.That(_transition.CanInteract, Is.True);
            Assert.That(_group.interactable, Is.True);
            Assert.That(_panel.anchoredPosition, Is.EqualTo(_rest));
        }

        [Test]
        public void ClosingKeepsTheBackdropUntilTheLastUnscaledStep()
        {
            _transition.SetVisible(true, immediate: true);
            int hidden = 0;
            _transition.Hidden += () => hidden++;
            _transition.SetVisible(false);
            _transition.Advance(.06f);
            Assert.That(_root.activeSelf, Is.True);
            Assert.That(_group.blocksRaycasts, Is.True);
            Assert.That(_group.interactable, Is.False);
            Assert.That(hidden, Is.Zero);
            _transition.Advance(.06f);
            Assert.That(_root.activeSelf, Is.False);
            Assert.That(_group.blocksRaycasts, Is.False);
            Assert.That(hidden, Is.EqualTo(1));
        }

        [Test]
        public void PausedGameDoesNotPreventAnUnscaledTransition()
        {
            Time.timeScale = 0;
            _transition.SetVisible(true);
            _transition.Advance(CanvasPanelTransition.Duration);
            Assert.That(_transition.CanInteract, Is.True);
            _transition.SetVisible(false);
            _transition.Advance(CanvasPanelTransition.Duration);
            Assert.That(_root.activeSelf, Is.False);
        }

        [Test]
        public void RepeatedSameTargetDoesNotRestartTheTransition()
        {
            _transition.SetVisible(true);
            _transition.Advance(.08f);
            _transition.SetVisible(true);
            _transition.Advance(.04f);
            Assert.That(_transition.IsTransitioning, Is.False);
            Assert.That(_transition.CanInteract, Is.True);
            _transition.SetVisible(false);
            _transition.Advance(.08f);
            _transition.SetVisible(false);
            _transition.Advance(.04f);
            Assert.That(_root.activeSelf, Is.False);
        }

        [Test]
        public void RapidReversalCompletesOnlyTheLatestTarget()
        {
            int hidden = 0, shown = 0;
            _transition.Hidden += () => hidden++;
            _transition.Shown += () => shown++;
            _transition.SetVisible(true);
            _transition.Advance(.06f);
            _transition.SetVisible(false);
            _transition.Advance(.03f);
            _transition.SetVisible(true);
            _transition.Advance(CanvasPanelTransition.Duration);
            Assert.That(_transition.CanInteract, Is.True);
            Assert.That(_group.alpha, Is.EqualTo(1));
            Assert.That(_panel.anchoredPosition, Is.EqualTo(_rest));
            Assert.That(hidden, Is.Zero);
            Assert.That(shown, Is.EqualTo(1));
        }

        [Test]
        public void ReducedMotionCompletesBothTargetsAndInterruptsMotion()
        {
            _transition.SetVisible(true);
            _transition.Advance(.03f);
            CombatEffects.SetReducedMotion(true);
            _transition.Advance(0);
            Assert.That(_transition.CanInteract, Is.True);
            Assert.That(_panel.anchoredPosition, Is.EqualTo(_rest));
            _transition.SetVisible(false);
            Assert.That(_transition.IsTransitioning, Is.False);
            Assert.That(_root.activeSelf, Is.False);
            Assert.That(_group.alpha, Is.Zero);
        }

        [Test]
        public void RebasedRestingLayoutDoesNotAccumulateSlideOffsets()
        {
            _transition.SetVisible(true, immediate: true);
            _transition.SetVisible(false);
            _transition.Advance(.06f);
            var newRest = new Vector2(100, 80);
            _panel.anchoredPosition = newRest;
            _transition.RebaseLayout();
            Assert.That(_panel.anchoredPosition.y, Is.EqualTo(74).Within(.001f));
            _transition.SetVisible(true);
            _transition.Advance(CanvasPanelTransition.Duration);
            Assert.That(_panel.anchoredPosition, Is.EqualTo(newRest));
            _transition.SetVisible(false, immediate: true);
            _panel.anchoredPosition = newRest;
            _transition.RebaseLayout();
            _transition.SetVisible(true);
            _transition.Advance(CanvasPanelTransition.Duration);
            Assert.That(_panel.anchoredPosition, Is.EqualTo(newRest));
        }

        [Test]
        public void FocusRelayRebindsWithoutSubmittingOrFocusingDisabledControls()
        {
            var button = new GameObject("Focus button", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
            button.transform.SetParent(_root.transform, false);
            _transition.SetVisible(true, immediate: true);
            int oldFocus = 0, focus = 0, submitted = 0;
            button.onClick.AddListener(() => submitted++);
            CanvasPanelFocusRelay.Bind(button, () => oldFocus++);
            CanvasPanelFocusRelay.Bind(button, () => focus++);
            var relay = button.GetComponent<CanvasPanelFocusRelay>();
            relay.OnPointerEnter(null);
            relay.OnSelect(null);
            Assert.That(oldFocus, Is.Zero);
            Assert.That(focus, Is.EqualTo(2));
            Assert.That(submitted, Is.Zero);
            button.interactable = false;
            relay.OnPointerEnter(null);
            Assert.That(focus, Is.EqualTo(2));
        }

    }
}
