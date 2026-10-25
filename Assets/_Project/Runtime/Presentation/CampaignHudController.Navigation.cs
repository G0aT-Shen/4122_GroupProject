using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Whisper.Presentation
{
    public sealed partial class CampaignHudController
    {
        private readonly List<Button> _navigationButtons = new();
        private readonly List<string> _navigationChoices = new();
        private readonly List<RectTransform> _navigationPaths = new();
        private CanvasTransition _navigationMotion;
        private Image _navigationCurtain;
        private RectTransform _exitPointer;
        private CanvasGroup _navigationFade;
        private string _navigationNode;
        private int _navigationIndex, _navigationFrame;
        private bool _navigationBusy, _navigationClosing, _navigationReleased, _navigationStick;
        private Vector2 _navigationRest;
        public bool NavigationAnimating => _navigationBusy;
        public int SelectedRoomIndex => _navigationIndex;

        private bool NavigationContextValid => Ready && _navigationNode != null &&
            _navigationNode == _campaign.CurrentNodeId && _campaign.RoomChoiceOpen &&
            !_campaign.InHome && !_campaign.PlayerHealth.IsDead && !_campaign.Victory &&
            !_campaign.DebugPanelOpen && !(_campaign.Narrative?.MenuOpen ?? false) && _menu == Menu.None && _binding.Offer == null;

        private void BeginRoomNavigation(string node)
        {
            if (_navigationButtons.Count == 0) return;
            _navigationMotion ??= gameObject.AddComponent<CanvasTransition>();
            _navigationFade = _modalPanel.GetComponent<CanvasGroup>() ?? _modalPanel.gameObject.AddComponent<CanvasGroup>();
            _navigationNode = node; _navigationIndex = 0; _navigationFrame = Time.frameCount;
            _navigationReleased = false; _navigationStick = true; _navigationClosing = false;
            _navigationRest = _modalPanel.anchoredPosition;
            _navigationCurtain ??= CanvasUi.Image("NavigationCover", _root, Color.clear);
            _navigationCurtain.raycastTarget = true;
            _navigationCurtain.gameObject.SetActive(false);
            _navigationPaths.Clear();
            foreach (var button in _navigationButtons)
            {
                var path = CanvasUi.Image("LegalSuccessorPath", button.transform, CanvasUi.Brass);
                CanvasUi.Place(path.rectTransform, new Vector2(0, .5f), new Vector2(.04f, .5f), new Vector2(2, -2), new Vector2(0, 2));
                path.rectTransform.pivot = new Vector2(0, .5f);
                _navigationPaths.Add(path.rectTransform);
            }
            _navigationBusy = true;
            _navigationMotion.Play(.18f, progress =>
            {
                _navigationFade.alpha = progress;
                _modalPanel.anchoredPosition = _navigationRest + Vector2.down * (12 * (1 - progress));
                foreach (var path in _navigationPaths) path.localScale = new Vector3(Mathf.Clamp01((progress - .25f) / .75f), 1, 1);
            }, () => { _navigationBusy = false; SelectRoomNavigation(_navigationIndex); });
        }

        public void SelectRoomNavigation(int index)
        {
            if (!NavigationContextValid || _navigationClosing || index < 0 || index >= _navigationButtons.Count) return;
            _navigationIndex = index;
            for (int i = 0; i < _navigationButtons.Count; i++)
                if (_navigationButtons[i] != null)
                    _navigationButtons[i].targetGraphic.color = i == index ? new Color32(68, 65, 49, 255) : new Color32(40, 48, 50, 255);
        }

        public void ConfirmRoomNavigation(int index)
        {
            if (!NavigationContextValid || _navigationBusy || index < 0 || index >= _navigationChoices.Count || !Command()) return;
            SelectRoomNavigation(index);
            var destination = _navigationChoices[index]; var node = _navigationNode;
            _navigationBusy = _navigationClosing = true;
            _navigationCurtain.transform.SetAsLastSibling();
            _navigationCurtain.gameObject.SetActive(true);
            if (_campaign.TryGetNavigationExit(out var exit) && Camera.main != null)
            {
                if (_exitPointer == null)
                {
                    var pointer = CanvasUi.Text("PhysicalExitPointer", _root, "出口", 24, CanvasUi.Brass);
                    _exitPointer = pointer.rectTransform; _exitPointer.sizeDelta = new Vector2(100, 48);
                    _exitPointer.anchorMin = _exitPointer.anchorMax = new Vector2(.5f, .5f);
                }
                _exitPointer.gameObject.SetActive(true); _exitPointer.SetAsLastSibling();
                _exitPointer.position = Camera.main.WorldToScreenPoint(exit);
            }
            _navigationMotion.Play(.22f, progress =>
            {
                _navigationFade.alpha = 1 - .7f * progress;
                _navigationCurtain.color = new Color(0, 0, 0, Mathf.Clamp01((progress - .5f) * 2));
                for (int i = 0; i < _navigationButtons.Count; i++)
                    if (_navigationButtons[i] != null)
                    {
                        _navigationButtons[i].interactable = false;
                        _navigationButtons[i].transform.localScale = Vector3.one * (i == index ? 1 + progress * .02f : 1 - progress * .2f);
                        var fade = _navigationButtons[i].GetComponent<CanvasGroup>() ?? _navigationButtons[i].gameObject.AddComponent<CanvasGroup>();
                        fade.alpha = i == index ? 1 : 1 - progress;
                    }
            }, () =>
            {
                var valid = NavigationContextValid && node == _campaign.CurrentNodeId;
                StopRoomNavigation(); // RoomChoiceOpen still holds the campaign's pause.
                _campaign.ConsumePresentationInput();
                if (valid && _campaign.TryTravelTo(destination)) _audio.Confirm();
                MarkDirty();
            });
        }

        private void CancelRoomNavigation()
        {
            if (_navigationNode == null || _navigationClosing) return;
            if (!Command()) return;
            _navigationBusy = _navigationClosing = true;
            var node = _navigationNode;
            var initialAlpha = _navigationFade.alpha;
            _navigationMotion.Play(.15f, progress => _navigationFade.alpha = initialAlpha * (1 - progress), () =>
            {
                var same = node == _campaign.CurrentNodeId;
                StopRoomNavigation();
                if (same) _campaign.CancelRoomChoice();
                _campaign.ConsumePresentationInput(); _audio.Cancel(); MarkDirty();
            });
        }

        private void StopRoomNavigation()
        {
            if (_navigationNode == null) return;
            _navigationMotion?.Cancel();
            if (_navigationCurtain != null) _navigationCurtain.gameObject.SetActive(false);
            if (_exitPointer != null) _exitPointer.gameObject.SetActive(false);
            _navigationNode = null; _navigationBusy = _navigationClosing = false;
            if (_navigationFade != null) _navigationFade.alpha = 1;
            if (_modalPanel != null) _modalPanel.anchoredPosition = _navigationRest;
            _navigationButtons.Clear(); _navigationChoices.Clear(); _navigationPaths.Clear();
        }

        private bool OnRoomNavigationInput()
        {
            if (_navigationNode == null) return false;
            if (!NavigationContextValid) { StopRoomNavigation(); MarkDirty(); return false; }
            _campaign.ConsumePresentationInput();
            var key = Keyboard.current; var pad = Gamepad.current;
            if ((key?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false))
            { CancelRoomNavigation(); return true; }
            bool held = (key != null && (key.enterKey.isPressed || key.eKey.isPressed || key.numpadEnterKey.isPressed)) ||
                (pad?.buttonSouth.isPressed ?? false);
            if (!held && Time.frameCount > _navigationFrame) _navigationReleased = true;
            if (_navigationBusy) return true;
            int step = 0;
            if ((key?.upArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false)) step = -1;
            if ((key?.downArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false)) step = 1;
            var stick = pad?.leftStick.y.ReadValue() ?? 0;
            if (Mathf.Abs(stick) < .3f) _navigationStick = false;
            else if (Mathf.Abs(stick) > .6f && !_navigationStick) { step = stick > 0 ? -1 : 1; _navigationStick = true; }
            if (step != 0) SelectRoomNavigation((_navigationIndex + step + _navigationChoices.Count) % _navigationChoices.Count);
            for (int i = 0; i < _navigationChoices.Count && i < 9; i++)
                if (key != null && key[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { ConfirmRoomNavigation(i); return true; }
            if (_navigationReleased && ((key?.enterKey.wasPressedThisFrame ?? false) || (key?.eKey.wasPressedThisFrame ?? false) ||
                (key?.numpadEnterKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false)))
            { _navigationReleased = false; ConfirmRoomNavigation(_navigationIndex); }
            return true;
        }
    }

    internal sealed class RoomChoiceHover : MonoBehaviour, IPointerEnterHandler
    {
        public Action Entered;
        public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();
    }
}
