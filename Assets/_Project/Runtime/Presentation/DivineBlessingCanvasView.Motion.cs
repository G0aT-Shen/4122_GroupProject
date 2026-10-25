using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Whisper.Presentation
{
    public sealed partial class DivineBlessingCanvasView
    {
        public const float EntranceDuration = .36f, FocusDuration = .12f, AcceptanceDuration = .45f;
        private CanvasTransition _transition;
        private CanvasGroup _rootFade;
        private TextMeshProUGUI _flight;
        private readonly Dictionary<RectTransform, Vector2> _restPositions = new();
        private bool _entering, _feedback;
        private float _entryProgress = 1, _focusAge = FocusDuration;
        public bool FeedbackPlaying => _feedback;
        public bool CanAcceptChoice => IsVisible && !_isDialogue && !_entering && !_feedback;

        private CanvasTransition Transition => _transition != null ? _transition : _transition = gameObject.AddComponent<CanvasTransition>();
        private static CanvasGroup Fade(RectTransform target)
            => target.GetComponent<CanvasGroup>() ?? target.gameObject.AddComponent<CanvasGroup>();
        private void CaptureMotionPositions()
        {
            foreach (var card in _cards) _restPositions[card.Root] = card.Root.anchoredPosition;
            _restPositions[_detail] = _detail.anchoredPosition;
            _restPositions[_footer] = _footer.anchoredPosition;
        }
        private void BeginChoiceEntrance(bool dialogue)
        {
            _rootFade = Fade(Root); _rootFade.alpha = 1;
            _focusAge = FocusDuration;
            if (dialogue) { _entryProgress = 1; _entering = false; ApplyMotion(); return; }
            _entering = true;
            Transition.Play(EntranceDuration, progress => { _entryProgress = progress; ApplyMotion(); },
                () => { _entering = false; _entryProgress = 1; ApplyMotion(); });
        }
        private void BeginFocusMotion() { _focusAge = CombatEffects.ReducedMotion ? FocusDuration : 0; }
        private void ApplyMotion()
        {
            if (_feedback || Root == null || _detail == null) return;
            if (CombatEffects.ReducedMotion && _entering)
            { _entering = false; _entryProgress = 1; Transition.Complete(); return; }
            _focusAge = Mathf.Min(FocusDuration, _focusAge + Time.unscaledDeltaTime);
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                float progress = Mathf.Clamp01((_entryProgress * EntranceDuration - i * .06f) / .24f);
                MoveAndFade(card.Root, progress, 18);
                foreach (var border in card.Borders)
                    border.rectTransform.localScale = new Vector3(progress, 1, 1);
                card.Root.localScale = Vector3.one * (i == _selected ? Mathf.Lerp(.99f, 1, _focusAge / FocusDuration) : 1);
            }
            float details = Mathf.Clamp01((_entryProgress * EntranceDuration - .18f) / .18f);
            MoveAndFade(_detail, details, 8); MoveAndFade(_footer, details, 8);
            Fade(_detail).alpha *= Mathf.Lerp(.6f, 1, Mathf.Clamp01(_focusAge / FocusDuration));
            AcceptButton.interactable = !_isDialogue && !_entering;
        }
        private void MoveAndFade(RectTransform target, float progress, float offset)
        {
            float eased = 1 - (1 - progress) * (1 - progress);
            Fade(target).alpha = eased;
            if (_restPositions.TryGetValue(target, out var rest)) target.anchoredPosition = rest + Vector2.down * offset * (1 - eased);
        }
        public void PlayFeedback(bool accepted, Vector3 hudTarget, Action finished)
        {
            if (_feedback) return;
            Transition.Cancel(); _entering = false; _feedback = true;
            _rootFade = Fade(Root);
            foreach (var button in _cardButtons) button.interactable = false;
            AcceptButton.interactable = CancelButton.interactable = false;
            var origin = _cards[_selected].Symbol.transform.position;
            if (accepted)
            {
                if (_flight == null)
                {
                    _flight = CanvasUi.Text("ReceivedBlessing", Root, "", 42, Gold, true);
                    _flight.rectTransform.anchorMin = _flight.rectTransform.anchorMax = new Vector2(.5f, .5f);
                    _flight.rectTransform.sizeDelta = new Vector2(84, 84);
                    _flight.alignment = TextAlignmentOptions.Center;
                }
                _flight.text = _cards[_selected].Symbol.text;
                _flight.gameObject.SetActive(true);
            }
            Transition.Play(accepted ? AcceptanceDuration : .12f, progress =>
            {
                _rootFade.alpha = 1 - Mathf.Clamp01((progress - (accepted ? .4f : 0)) / (accepted ? .6f : 1));
                if (accepted)
                {
                    _flight.transform.position = Vector3.Lerp(origin, hudTarget, progress * progress);
                    _flight.transform.localScale = Vector3.one * Mathf.Lerp(1, .45f, progress);
                    _flight.color = new Color(Gold.r, Gold.g, Gold.b, 1 - Mathf.Clamp01((progress - .85f) / .15f));
                }
            }, () => { Hide(); finished?.Invoke(); });
        }
        public void FinishFeedback() { if (_feedback) Transition.Complete(); }
        private void ResetMotion()
        {
            _transition?.Cancel(); _feedback = _entering = false; _entryProgress = 1;
            if (_rootFade != null) _rootFade.alpha = 1;
            if (_flight != null) _flight.gameObject.SetActive(false);
            foreach (var pair in _restPositions)
                if (pair.Key != null) { pair.Key.anchoredPosition = pair.Value; Fade(pair.Key).alpha = 1; }
            if (CancelButton != null) CancelButton.interactable = true;
        }
    }
}
