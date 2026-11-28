using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Whisper.Blessings;
using Whisper.Narrative;

namespace Whisper.Presentation
{
    public enum BlessingEncounterPhase { Hidden, Dialogue, Transition, Choosing, Acquired, AcquisitionDialogue }

    public sealed partial class CampaignHudController
    {
        private DivineBlessingCanvasView _blessingView;
        private BlessingOffer _displayedBlessing;
        private BlessingService _displayedBlessingService;
        private readonly HashSet<BlessingGod> _encounteredGods = new();
        private readonly HashSet<BlessingOffer> _heardBlessingOffers = new();
        private sealed class GodEncounter
        {
            public GodConversation Conversation;
            public int LineIndex;
        }
        private sealed class EncounterProgressStore : INarrativeProgressStore
        {
            private NarrativeProgress _state = new();
            public NarrativeProgress Load() => _state;
            public bool TrySave(NarrativeProgress progress, out string error)
            { _state = progress; error = ""; return true; }
        }
        private readonly Dictionary<BlessingOffer, GodEncounter> _godEncounters = new();
        private GodEncounter _godEncounter;
        private GodConversation _pendingAcquisitionConversation, _acquisitionConversation;
        private int _acquisitionLineIndex;
        private string _acquisitionRoom, _acquisitionBaseId;
        private NarrativeCatalog _godCatalog;
        private NarrativeProgressService _localGodProgress;
        private int _selectedBlessing, _blessingOpenedFrame;
        private bool _blessingDialogue, _confirmReleased, _stickHeld;
        private bool _usingGamepad;
        private float _blessingReadyAt;
        public DivineBlessingCanvasView BlessingView => _blessingView;
        public int SelectedBlessing => _selectedBlessing;
        public bool BlessingDialogue => _blessingDialogue;
        public GodConversation CurrentGodConversation => _acquisitionConversation ?? _godEncounter?.Conversation;
        public int CurrentGodDialogueIndex => _acquisitionConversation != null ? _acquisitionLineIndex : _godEncounter?.LineIndex ?? 0;
        public GodDialogueLine CurrentGodDialogueLine => CurrentGodConversation?.Lines[CurrentGodDialogueIndex];
        private NarrativeProgressService GodProgress => _campaign.Narrative?.CurrentGodProgress ?? _localGodProgress;
        public BlessingEncounterPhase BlessingPhase { get; private set; }
        public bool BlessingTransitionBusy => BlessingPhase == BlessingEncounterPhase.Transition || BlessingPhase == BlessingEncounterPhase.Acquired;
        public bool AcquisitionDialogue => BlessingPhase == BlessingEncounterPhase.AcquisitionDialogue;
        private bool BlessingAcquisitionActive => BlessingPhase == BlessingEncounterPhase.Acquired || AcquisitionDialogue;

        partial void InitializeBlessingView()
        {
            if (_blessingView != null) return;
            _blessingView = gameObject.AddComponent<DivineBlessingCanvasView>();
            _blessingView.Init(_root, SelectBlessing, AcceptBlessing, CancelBlessing, AdvanceBlessingDialogue, CommitBlessingCard);
        }

        partial void RefreshBlessingView(bool allowed)
        {
            if (BlessingAcquisitionActive)
            {
                if (!ReferenceEquals(_binding.Service, _displayedBlessingService) || _campaign.InHome || _campaign.PlayerHealth.IsDead ||
                    _campaign.SanCollapseActive || _campaign.SanRecoveryVisit || _campaign.CurrentNodeId != _acquisitionRoom ||
                    (_binding.Offer != null && !ReferenceEquals(_binding.Offer, _displayedBlessing)))
                    FinishBlessingEncounter();
                else if (!allowed) { _blessingView?.Hide(); _campaign.ConsumePresentationInput(); return; }
                else if (AcquisitionDialogue) { ShowAcquisitionDialogue(); return; }
                else if (Time.unscaledTime < _blessingReadyAt) { _campaign.ConsumePresentationInput(); return; }
                else if (_pendingAcquisitionConversation != null)
                {
                    _acquisitionConversation = _pendingAcquisitionConversation;
                    _pendingAcquisitionConversation = null;
                    _acquisitionLineIndex = 0;
                    _blessingDialogue = true;
                    BlessingPhase = BlessingEncounterPhase.AcquisitionDialogue;
                    _blessingReadyAt = Time.unscaledTime + DivineBlessingCanvasView.ChoiceTransitionDuration;
                    ArmBlessingInput();
                    PlayCurrentGodLine();
                    ShowAcquisitionDialogue();
                    MarkDirty();
                    return;
                }
                else FinishBlessingEncounter();
            }
            var offer = _binding.Offer;
            if (offer == null)
            {
                if (BlessingPhase != BlessingEncounterPhase.Hidden) FinishBlessingEncounter();
                else _blessingView?.Hide();
                return;
            }
            if (!allowed)
            {
                if (_campaign.InHome || _campaign.PlayerHealth.IsDead) FinishBlessingEncounter();
                else _blessingView?.Hide();
                return;
            }
            var changed = !ReferenceEquals(offer, _displayedBlessing) || !ReferenceEquals(_binding.Service, _displayedBlessingService);
            if (changed)
            {
                if (!ReferenceEquals(_binding.Service, _displayedBlessingService))
                {
                    _encounteredGods.Clear(); _heardBlessingOffers.Clear(); _godEncounters.Clear();
                    _localGodProgress ??= new NarrativeProgressService(new EncounterProgressStore());
                }
                _displayedBlessing = offer;
                _displayedBlessingService = _binding.Service;
                _selectedBlessing = 0;
                // Every new gift has a divine encounter. Cancelling an already heard gift does not replay it.
                _blessingDialogue = !_heardBlessingOffers.Contains(offer);
                if (!_godEncounters.TryGetValue(offer, out _godEncounter) ||
                    (_blessingDialogue && !GodProgress.IsCurrentGodConversationOffer(_godEncounter.Conversation)))
                {
                    _godCatalog ??= NarrativeCatalog.LoadDefault();
                    var conversation = _campaign.Narrative != null ? _campaign.Narrative.NextGodConversation(offer.God) :
                        _godCatalog.NextGodConversation(offer.God, _localGodProgress.State);
                    _godEncounter = new GodEncounter { Conversation = conversation };
                    _godEncounters[offer] = _godEncounter;
                }
                if (_godEncounter.Conversation == null) _blessingDialogue = false;
            }
            if (changed || !_blessingView.IsVisible)
            {
                var startVoice = changed || BlessingPhase == BlessingEncounterPhase.Hidden;
                BlessingPhase = _blessingDialogue ? BlessingEncounterPhase.Dialogue : BlessingEncounterPhase.Transition;
                _blessingReadyAt = Time.unscaledTime + DivineBlessingCanvasView.ChoiceTransitionDuration;
                ArmBlessingInput();
                if (_blessingDialogue && startVoice) PlayCurrentGodLine();
            }
            if (BlessingPhase == BlessingEncounterPhase.Transition && Time.unscaledTime >= _blessingReadyAt)
                BlessingPhase = BlessingEncounterPhase.Choosing;
            var known = _encounteredGods.Contains(offer.God) || GodProgress.IsGodKnown(offer.God);
            var line = CurrentGodDialogueLine;
            var words = line?.Text ?? "";
            var godName = known ? NarrativeCatalog.GodName(offer.God) : "？？？";
            _blessingView.Show(offer, _selectedBlessing, _campaign.PlayerSan.Current, _campaign.PlayerSan.Maximum,
                godName, _blessingDialogue, words);
            _blessingView.SetDialogueSpeaker(line?.IsPlayer == true ? "奈特·沃德" : godName,
                line?.IsPlayer == true, _godEncounter.Conversation == null ||
                _godEncounter.LineIndex == _godEncounter.Conversation.Lines.Count - 1);
            _blessingView.SetInteractionEnabled(!BlessingTransitionBusy && Time.unscaledTime >= _blessingReadyAt);
        }

        private void ShowAcquisitionDialogue()
        {
            if (!_blessingView.IsVisible)
            {
                _blessingReadyAt = Time.unscaledTime + DivineBlessingCanvasView.ChoiceTransitionDuration;
                ArmBlessingInput();
            }
            var known = _encounteredGods.Contains(_displayedBlessing.God) || GodProgress.IsGodKnown(_displayedBlessing.God);
            var godName = known ? NarrativeCatalog.GodName(_displayedBlessing.God) : "？？？";
            var line = CurrentGodDialogueLine;
            _blessingView.Show(_displayedBlessing, _selectedBlessing, _campaign.PlayerSan.Current, _campaign.PlayerSan.Maximum,
                godName, true, AcquisitionLineText(line), true);
            _blessingView.SetDialogueSpeaker(line.IsPlayer ? "奈特·沃德" : godName, line.IsPlayer,
                _acquisitionLineIndex == _acquisitionConversation.Lines.Count - 1);
            _blessingView.SetInteractionEnabled(Time.unscaledTime >= _blessingReadyAt);
            _campaign.ConsumePresentationInput();
        }

        private void ArmBlessingInput()
        {
            _blessingOpenedFrame = Time.frameCount;
            _confirmReleased = false;
            _stickHeld = true;
            EventSystem.current?.SetSelectedGameObject(null);
            _campaign.ConsumePresentationInput();
        }

        partial void HideBlessingView()
        {
            FinishBlessingEncounter();
            _displayedBlessing = null;
            _displayedBlessingService = null;
            _encounteredGods.Clear();
            _heardBlessingOffers.Clear();
            _godEncounters.Clear();
            _godEncounter = null;
        }

        private void FinishBlessingEncounter()
        {
            _campaign?.Soundscape?.EndDivineEncounter();
            _blessingView?.Hide();
            BlessingPhase = BlessingEncounterPhase.Hidden;
            _blessingDialogue = false;
            _pendingAcquisitionConversation = _acquisitionConversation = null;
            _acquisitionLineIndex = 0;
            _acquisitionRoom = _acquisitionBaseId = null;
            if (_campaign != null)
            {
                _campaign.SetBlessingPresentation(false);
                _campaign.ConsumePresentationInput();
            }
            MarkDirty();
        }

        public void SelectBlessing(int index)
        {
            if (!CanUseBlessing() || _blessingDialogue || index < 0 || index >= _binding.Offer.Candidates.Count) return;
            _selectedBlessing = index;
            MarkDirty();
        }

        public void CommitBlessingCard(int index)
        {
            if (!CanUseBlessing() || _blessingDialogue || index < 0 || index >= _binding.Offer.Candidates.Count) return;
            _selectedBlessing = index;
            AcceptBlessing();
        }

        public void AdvanceBlessingDialogue()
        {
            if (!CanUseBlessing() || !_blessingDialogue || !Command()) return;
            if (AcquisitionDialogue)
            {
                if (_acquisitionLineIndex + 1 >= _acquisitionConversation.Lines.Count)
                {
                    if (!GodProgress.State.CompletedAcquisitionExchanges.Contains(_acquisitionBaseId) &&
                        !GodProgress.RecordAcquisitionExchange(_acquisitionBaseId))
                    {
                        _campaign.Narrative?.ReportAcquisitionSaveError();
                        return;
                    }
                    FinishBlessingEncounter(); return;
                }
                _acquisitionLineIndex++;
                PlayCurrentGodLine();
                ArmBlessingInput();
                MarkDirty();
                return;
            }
            if (_godEncounter.LineIndex + 1 < _godEncounter.Conversation.Lines.Count)
            {
                _godEncounter.LineIndex++;
                PlayCurrentGodLine();
                ArmBlessingInput();
                MarkDirty();
                return;
            }
            var completed = _campaign.Narrative != null ? _campaign.Narrative.CompleteGodConversation(_godEncounter.Conversation) :
                _localGodProgress.CompleteGodConversation(_godEncounter.Conversation);
            if (!completed)
            {
                if (!GodProgress.IsCurrentGodConversationOffer(_godEncounter.Conversation) &&
                    string.IsNullOrEmpty(GodProgress.LastError))
                {
                    _godEncounter.Conversation = _campaign.Narrative != null ?
                        _campaign.Narrative.NextGodConversation(_displayedBlessing.God) :
                        _godCatalog.NextGodConversation(_displayedBlessing.God, GodProgress.State);
                    _godEncounter.LineIndex = 0;
                    if (_godEncounter.Conversation != null) PlayCurrentGodLine();
                    ArmBlessingInput();
                    MarkDirty();
                }
                return;
            }
            foreach (var line in _godEncounter.Conversation.Lines)
                if (line.RevealsName) _encounteredGods.Add(_displayedBlessing.God);
            _heardBlessingOffers.Add(_displayedBlessing);
            _campaign.Soundscape?.EndDivineEncounter();
            _blessingDialogue = false;
            BlessingPhase = BlessingEncounterPhase.Transition;
            _blessingReadyAt = Time.unscaledTime + DivineBlessingCanvasView.ChoiceTransitionDuration;
            ArmBlessingInput();
            MarkDirty();
        }

        private void PlayCurrentGodLine()
        {
            var line = CurrentGodDialogueLine;
            var text = AcquisitionDialogue && line != null ? AcquisitionLineText(line) : line?.Text;
            _campaign.Soundscape?.BeginDivineEncounter(_displayedBlessing.God, _displayedBlessing.RewardId,
                text == line?.Text ? line?.VoiceResource : null, text, line?.IsPlayer == true);
        }

        private string AcquisitionLineText(GodDialogueLine line)
        {
            var text = line.Text;
            var localized = GameLocalization.Translate(text);
            HideUnknownName(BlessingGod.KindledSun, "光中的那位", "the one in the light");
            HideUnknownName(BlessingGod.MutedNight, "留下寒意的那位", "the one who left the cold");
            HideUnknownName(BlessingGod.DevouringMaw, "低吟的那位", "the one who whispers");
            return GameLocalization.IsEnglish && localized != GameLocalization.Translate(line.Text) ? localized : text;

            void HideUnknownName(BlessingGod god, string alias, string englishAlias)
            {
                if (GodProgress.IsGodKnown(god)) return;
                var name = NarrativeCatalog.GodName(god);
                text = text.Replace(name, alias);
                localized = localized.Replace(name, GameLocalization.IsEnglish ? englishAlias : alias);
                if (!GameLocalization.IsEnglish) return;
                var englishName = GameLocalization.Translate(name);
                if (englishName.StartsWith("The ", System.StringComparison.Ordinal)) englishName = englishName.Substring(4);
                localized = Regex.Replace(localized, @"\b(?:the )?" + Regex.Escape(englishName) + @"\b",
                    match => match.Index == 0 ? "T" + englishAlias.Substring(1) : englishAlias,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
        }

        public void AcceptBlessing()
        {
            if (!CanUseBlessing() || _blessingDialogue || !Command()) return;
            var offer = _displayedBlessing;
            if (_selectedBlessing < 0 || _selectedBlessing >= offer.Candidates.Count) return;
            // Claim before the service closes PendingOffer, so no frame of gameplay leaks through settlement.
            _campaign.SetBlessingPresentation(true);
            var definition = offer.Candidates[_selectedBlessing];
            if (_binding.Confirm(_displayedBlessingService, offer, definition.Id))
            {
                _campaign.Soundscape?.EndDivineEncounter();
                var exchange = _godCatalog.FindBlessingAcquisitionConversation(_displayedBlessingService.LastAcquisitionContext);
                _acquisitionBaseId = exchange?.Dialogue.Id;
                _pendingAcquisitionConversation = exchange?.SelectDialogue(GodProgress.State);
                _acquisitionRoom = _campaign.CurrentNodeId;
                // A paid gift can synchronously reach San zero. Its receipt remains valid, but collapse owns presentation.
                if (_campaign.SanCollapseActive || _campaign.SanRecoveryVisit || _campaign.InHome || _campaign.PlayerHealth.IsDead)
                { FinishBlessingEncounter(); return; }
                BlessingPhase = BlessingEncounterPhase.Acquired;
                _blessingReadyAt = Time.unscaledTime + DivineBlessingCanvasView.AcquiredDuration;
                var known = _encounteredGods.Contains(offer.God) || GodProgress.IsGodKnown(offer.God);
                _blessingView.ShowAcquired(definition, known ? NarrativeCatalog.GodName(offer.God) : "？？？");
                _blessingView.SetInteractionEnabled(false);
                _campaign.ConsumePresentationInput();
            }
            else _campaign.SetBlessingPresentation(false);
            MarkDirty();
        }

        public void CancelBlessing()
        {
            if (!CanUseBlessing() || !Command()) return;
            if (AcquisitionDialogue) { FinishBlessingEncounter(); return; }
            _binding.Cancel();
            _campaign.Soundscape?.EndDivineEncounter();
            _blessingView.Hide();
            BlessingPhase = BlessingEncounterPhase.Hidden;
            _campaign.ConsumePresentationInput();
            MarkDirty();
        }

        private bool CanUseBlessing() => Ready && !BlessingTransitionBusy && Time.unscaledTime >= _blessingReadyAt &&
            _blessingView != null && _blessingView.IsVisible && _menu == Menu.None && !_campaign.DebugPanelOpen &&
            !(_campaign.Narrative?.MenuOpen ?? false) && !_campaign.InHome && !_campaign.PlayerHealth.IsDead &&
            !_campaign.SanCollapseActive && !_campaign.SanRecoveryVisit && (!_campaign.Victory || AcquisitionDialogue) &&
            Time.frameCount > _blessingOpenedFrame && ReferenceEquals(_binding.Service, _displayedBlessingService) &&
            _displayedBlessing != null && (AcquisitionDialogue
                ? _binding.Offer == null && _acquisitionConversation != null
                : ReferenceEquals(_binding.Offer, _displayedBlessing));

        partial void OnBlessingInput()
        {
            if (_blessingView == null || !_blessingView.IsVisible) return;
            if (BlessingTransitionBusy) { _campaign.ConsumePresentationInput(); return; }
            if (_binding.Offer == null && !AcquisitionDialogue) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            _blessingView.SetGamepadHints(_usingGamepad);
            // Explicit navigation owns submit; the EventSystem must not also submit a selected button.
            EventSystem.current?.SetSelectedGameObject(null);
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
                if ((keyboard?.upArrowKey.wasPressedThisFrame ?? false) || (keyboard?.leftArrowKey.wasPressedThisFrame ?? false) ||
                    (pad?.dpad.up.wasPressedThisFrame ?? false) || (pad?.dpad.left.wasPressedThisFrame ?? false)) direction = -1;
                if ((keyboard?.downArrowKey.wasPressedThisFrame ?? false) || (keyboard?.rightArrowKey.wasPressedThisFrame ?? false) ||
                    (pad?.dpad.down.wasPressedThisFrame ?? false) || (pad?.dpad.right.wasPressedThisFrame ?? false)) direction = 1;
                var axis = pad?.leftStick.ReadValue() ?? Vector2.zero;
                var stick = Mathf.Abs(axis.x) > Mathf.Abs(axis.y) ? -axis.x : axis.y;
                if (Mathf.Abs(stick) < .3f) _stickHeld = false;
                else if (Mathf.Abs(stick) > .6f && !_stickHeld) { direction = stick > 0 ? -1 : 1; _stickHeld = true; }
                if (direction != 0) SelectBlessing((_selectedBlessing + direction + _binding.Offer.Candidates.Count) % _binding.Offer.Candidates.Count);
            }
            _campaign.ConsumePresentationInput();
        }
    }
}
