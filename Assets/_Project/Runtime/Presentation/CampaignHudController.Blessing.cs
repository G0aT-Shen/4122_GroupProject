using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Whisper.Blessings;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    public sealed partial class CampaignHudController
    {
        private DivineBlessingCanvasView _blessingView;
        private BlessingOffer _displayedBlessing;
        private BlessingService _displayedBlessingService;
        private readonly HashSet<BlessingGod> _encounteredGods = new();
        private int _selectedBlessing, _blessingOpenedFrame;
        private bool _blessingDialogue, _confirmReleased, _stickHeld;
        private bool _usingGamepad;
        private bool _blessingFeedback;
        public DivineBlessingCanvasView BlessingView => _blessingView;
        public int SelectedBlessing => _selectedBlessing;
        public bool BlessingDialogue => _blessingDialogue;

        partial void InitializeBlessingView()
        {
            if (_blessingView != null) return;
            _blessingView = gameObject.AddComponent<DivineBlessingCanvasView>();
            _blessingView.Init(_root, SelectBlessing, AcceptBlessing, CancelBlessing, AdvanceBlessingDialogue);
        }

        partial void RefreshBlessingView(bool allowed)
        {
            if (_blessingFeedback)
            {
                if (!allowed) StopBlessingFeedback();
                return;
            }
            var offer = _binding.Offer;
            if (offer == null || !allowed) { _blessingView?.Hide(); return; }
            if (!ReferenceEquals(offer, _displayedBlessing) || !ReferenceEquals(_binding.Service, _displayedBlessingService))
            {
                if (!ReferenceEquals(_binding.Service, _displayedBlessingService)) _encounteredGods.Clear();
                _displayedBlessing = offer;
                _displayedBlessingService = _binding.Service;
                _selectedBlessing = 0;
                _blessingDialogue = _campaign.Narrative != null &&
                    !_campaign.Narrative.Progress.IsGodKnown(offer.God) && !_encounteredGods.Contains(offer.God);
                ArmBlessingInput();
            }
            else if (!_blessingView.IsVisible) ArmBlessingInput();
            var known = !_blessingDialogue && (_encounteredGods.Contains(offer.God) || _campaign.Narrative == null ||
                _campaign.Narrative.Progress.IsGodKnown(offer.God));
            _blessingView.Show(offer, _selectedBlessing, _campaign.PlayerSan.Current, _campaign.PlayerSan.Maximum,
                known ? NarrativeCatalog.GodName(offer.God) : "？？？", _blessingDialogue,
                _campaign.Narrative?.GodIntroductionText(offer.God) ?? "");
        }

        private void ArmBlessingInput()
        {
            _blessingOpenedFrame = Time.frameCount;
            _confirmReleased = false;
            _stickHeld = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            _campaign.ConsumePresentationInput();
        }

        partial void HideBlessingView() { StopBlessingFeedback(); _blessingView?.Hide(); }

        private void StopBlessingFeedback()
        {
            if (!_blessingFeedback) return;
            _blessingFeedback = false;
            _blessingView?.Hide();
            if (_campaign != null) _campaign.SetPresentationMenu(_menu != Menu.None);
        }
        private void BeginBlessingFeedback(bool accepted)
        {
            _blessingFeedback = true;
            _blessingView.PlayFeedback(accepted, _held.transform.position, () =>
            {
                _blessingFeedback = false; _displayedBlessing = null;
                if (_campaign != null)
                {
                    _campaign.ConsumePresentationInput();
                    _campaign.SetPresentationMenu(_menu != Menu.None);
                }
                MarkDirty();
            });
        }

        public void SelectBlessing(int index)
        {
            if (!Ready || _blessingDialogue || _binding.Offer == null || !_blessingView.IsVisible ||
                !ReferenceEquals(_binding.Offer, _displayedBlessing) || index < 0 || index >= _binding.Offer.Candidates.Count) return;
            _selectedBlessing = index;
            MarkDirty();
        }

        public void AdvanceBlessingDialogue()
        {
            if (!CanUseBlessing() || !_blessingDialogue || !Command()) return;
            _encounteredGods.Add(_displayedBlessing.God);
            _campaign.Narrative?.CompleteGodIntroduction(_displayedBlessing.God);
            _blessingDialogue = false;
            ArmBlessingInput();
            MarkDirty();
        }

        public void AcceptBlessing()
        {
            if (!CanUseBlessing() || !_blessingView.CanAcceptChoice || _blessingDialogue || !Command()) return;
            var offer = _displayedBlessing;
            if (_selectedBlessing < 0 || _selectedBlessing >= offer.Candidates.Count) return;
            // Acquire the presentation pause before the transaction releases the reward pause.
            _campaign.SetPresentationMenu(true);
            if (_binding.Confirm(_displayedBlessingService, offer, offer.Candidates[_selectedBlessing].Id))
            {
                BeginBlessingFeedback(true);
                _campaign.ConsumePresentationInput();
            }
            else _campaign.SetPresentationMenu(_menu != Menu.None);
            MarkDirty();
        }

        public void CancelBlessing()
        {
            if (!CanUseBlessing() || !Command()) return;
            _campaign.SetPresentationMenu(true);
            _binding.Cancel();
            BeginBlessingFeedback(false);
            _campaign.ConsumePresentationInput();
            MarkDirty();
        }

        private bool CanUseBlessing() => Ready && !_blessingFeedback && _blessingView != null && _blessingView.IsVisible &&
            _menu == Menu.None && !_campaign.DebugPanelOpen && !(_campaign.Narrative?.MenuOpen ?? false) &&
            !_campaign.InHome && !_campaign.PlayerHealth.IsDead && !_campaign.Victory &&
            Time.frameCount > _blessingOpenedFrame && ReferenceEquals(_binding.Service, _displayedBlessingService) &&
            ReferenceEquals(_binding.Offer, _displayedBlessing) && _displayedBlessing != null;

        partial void OnBlessingInput()
        {
            if (_blessingView == null || !_blessingView.IsVisible || _binding.Offer == null) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if (pad != null && (pad.dpad.ReadValue().sqrMagnitude > .1f || pad.leftStick.ReadValue().sqrMagnitude > .36f ||
                pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)) _usingGamepad = true;
            if ((keyboard?.anyKey.wasPressedThisFrame ?? false) || (Mouse.current?.delta.ReadValue().sqrMagnitude ?? 0) > 1 ||
                (Mouse.current?.leftButton.wasPressedThisFrame ?? false)) _usingGamepad = false;
            _blessingView.SetGamepadHints(_usingGamepad);
            var confirmHeld = (keyboard != null && (keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed || keyboard.eKey.isPressed || keyboard.spaceKey.isPressed)) ||
                (pad != null && pad.buttonSouth.isPressed);
            if (!confirmHeld && Time.frameCount > _blessingOpenedFrame) _confirmReleased = true;
            if (!CanUseBlessing()) return;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false))
            { CancelBlessing(); return; }
            var confirm = (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame)) ||
                (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (confirm && _confirmReleased)
            {
                _confirmReleased = false;
                if (_blessingDialogue) AdvanceBlessingDialogue(); else AcceptBlessing();
                return;
            }
            if (!_blessingDialogue)
            {
                for (var i = 0; i < _binding.Offer.Candidates.Count && i < 9; i++)
                    if (keyboard != null && keyboard[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) SelectBlessing(i);
                var direction = 0;
                if ((keyboard?.upArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.up.wasPressedThisFrame ?? false)) direction = -1;
                if ((keyboard?.downArrowKey.wasPressedThisFrame ?? false) || (pad?.dpad.down.wasPressedThisFrame ?? false)) direction = 1;
                var stick = pad?.leftStick.y.ReadValue() ?? 0;
                if (Mathf.Abs(stick) < .3f) _stickHeld = false;
                else if (Mathf.Abs(stick) > .6f && !_stickHeld) { direction = stick > 0 ? -1 : 1; _stickHeld = true; }
                if (direction != 0) SelectBlessing((_selectedBlessing + direction + _binding.Offer.Candidates.Count) % _binding.Offer.Candidates.Count);
            }
            // Do not let the campaign or narrative layers interpret these same keys.
            _campaign.ConsumePresentationInput();
        }
    }
}
