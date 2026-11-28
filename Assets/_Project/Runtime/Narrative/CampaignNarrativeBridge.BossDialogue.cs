using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Whisper.Presentation;

namespace Whisper.Narrative
{
    public sealed partial class CampaignNarrativeBridge
    {
        public const string BossDialogueCategory = "BossDialogue";
        private int _bossDialoguePhase;
        private NarrativeStoryStage _bossExchangeStage;
        private bool _bossPauseApplied, _bossConfirmReleased;
        private int _bossOpenedFrame, _bossCommandFrame = -1;
        private float _bossReadyAt;
        public bool BossDialogueActive => isActiveAndEnabled && !InHome && _campaign != null &&
            _campaign.CurrentRoom == "boss" && _campaign.PlayerHealth != null && !_campaign.PlayerHealth.IsDead &&
            !_campaign.SanRecoveryVisit && (IsBossLine(_current) || _queue.Exists(IsBossLine));

        private static bool IsBossLine(PendingLine line) => line?.Entry.Category == BossDialogueCategory;

        private void RefreshBossDialoguePause()
        {
            var active = BossDialogueActive;
            if (_bossPauseApplied == active) return;
            _bossPauseApplied = active;
            _campaign?.RefreshNarrativeControls();
        }

        private void QueueBossBeat(string beat)
        {
            var trigger = _bossExchangeStage switch
            {
                NarrativeStoryStage.Sealed => "BossDialogueSealed" + beat,
                NarrativeStoryStage.FatherDeath => beat == "Arrival" ? "BossDialogueReturn" : "BossDialogueKnownDeath" + beat,
                NarrativeStoryStage.FirstVictory => "BossDialogueRepeat" + beat,
                _ => "BossDialogue" + beat
            };
            QueueBossExchange(trigger);
        }

        private void QueueBossExchange(string trigger)
        {
            if (!_seenThisRun.Add("boss-exchange:" + trigger)) return;
            // A new phase supersedes unfinished words from the old phase. Never let a
            // dead bishop continue an arrival speech while the player investigates.
            _queue.RemoveAll(line => line.Entry.Category == BossDialogueCategory);
            if (_current?.Entry.Category == BossDialogueCategory) ClearCurrent();
            var lines = new List<PendingLine>();
            foreach (var entry in _catalog.Lines)
                if (entry.Category == BossDialogueCategory && entry.Trigger == trigger)
                    lines.Add(new PendingLine { Entry = entry, Node = _campaign.CurrentNodeId, Important = true });
            _queue.InsertRange(0, lines);
            if (lines.Count > 0 && _current != null)
            {
                // A phase exchange owns the screen immediately; deferred important narration follows it.
                if (_current.Important) _queue.Insert(lines.Count, _current);
                ClearCurrent();
            }
            RefreshBossDialoguePause();
        }

        private void UpdateBossExchange(bool afterTransition = false)
        {
            if ((_campaign.BossTransitionActive && !afterTransition) || InHome || _campaign.PlayerHealth.IsDead || _campaign.Victory || _campaign.SanRecoveryVisit || _campaign.CurrentRoom != "boss" ||
                _campaign.ActiveBoss == null || _campaign.ActiveBoss.GetComponent<Whisper.Core.Health>().IsDead) return;
            var phase = _campaign.ActiveBoss.Phase;
            if (phase <= _bossDialoguePhase) return;
            _bossDialoguePhase = phase;
            if (phase >= 3) QueueBossBeat("TrueForm");
            else if (phase == 2) QueueBossBeat("Phase2");
        }

        public void PresentBossPhaseAfterTransition() => UpdateBossExchange(true);

        private void PresentStoryLine(PendingLine line)
        {
            if (IsBossLine(line))
            {
                Presenter.ShowBossDialogue(line.Entry.Speaker, line.Entry.Text, !_queue.Exists(IsBossLine), _bossDialoguePhase);
                Presenter.BossDialogueView.SetInteractionEnabled(Time.unscaledTime >= _bossReadyAt);
                return;
            }
            Presenter.SetSubtitle(line.Introduction.HasValue ? "？？？" : line.Entry.Speaker, line.Entry.Text, true);
        }

        private void StartStoryVoice(PendingLine line)
        {
            var duration = _campaign.Soundscape?.PlayStoryDialogue(line.Entry.Speaker, line.Entry.Text, line.Entry.VoiceResource) ?? 0;
            _remaining = UnityEngine.Mathf.Max(_remaining, duration + .35f);
            if (IsBossLine(line))
            {
                _bossOpenedFrame = Time.frameCount;
                _bossReadyAt = Time.unscaledTime + DivineBlessingCanvasView.ChoiceTransitionDuration;
                _bossConfirmReleased = false;
                Presenter.BossDialogueView.SetInteractionEnabled(false);
            }
        }

        private void HandleBossDialogueInput(Keyboard keyboard)
        {
            if (!BossDialogueActive || !IsBossLine(_current) || !Presenter.BossDialogueVisible) return;
            var pad = Gamepad.current;
            EventSystem.current?.SetSelectedGameObject(null);
            var held = (keyboard?.enterKey.isPressed ?? false) || (keyboard?.numpadEnterKey.isPressed ?? false) ||
                (keyboard?.eKey.isPressed ?? false) || (keyboard?.spaceKey.isPressed ?? false) || (pad?.buttonSouth.isPressed ?? false);
            if (!held && Time.frameCount > _bossOpenedFrame) _bossConfirmReleased = true;
            if ((keyboard?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false) ||
                (pad?.startButton.wasPressedThisFrame ?? false))
            {
                OnAction("settings");
                return;
            }
            var confirm = (keyboard?.enterKey.wasPressedThisFrame ?? false) || (keyboard?.numpadEnterKey.wasPressedThisFrame ?? false) ||
                (keyboard?.eKey.wasPressedThisFrame ?? false) || (keyboard?.spaceKey.wasPressedThisFrame ?? false) ||
                (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (confirm && _bossConfirmReleased) AdvanceBossDialogue();
            _campaign.ConsumePresentationInput();
        }

        public bool AdvanceBossDialogue()
        {
            if (_campaign.BossTransitionActive || !BossDialogueActive || !IsBossLine(_current) || Presenter == null || !Presenter.BossDialogueVisible ||
                MenuOpen || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen || _campaign.BlessingChoiceOpen ||
                _campaign.BlessingPresentationActive || Time.frameCount <= _bossOpenedFrame || Time.unscaledTime < _bossReadyAt ||
                _bossCommandFrame == Time.frameCount) return false;
            _bossCommandFrame = Time.frameCount;
            _bossConfirmReleased = false;
            ClearCurrent();
            _campaign.ConsumePresentationInput();
            return true;
        }

        private void ClearBossWords()
        {
            _queue.RemoveAll(line => line.Entry.Category == BossDialogueCategory);
            if (_current?.Entry.Category == BossDialogueCategory) ClearCurrent();
            RefreshBossDialoguePause();
        }
    }
}
