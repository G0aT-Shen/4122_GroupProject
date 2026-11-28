using System;
using System.Collections;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Narrative
{
    public sealed partial class CampaignNarrativeBridge
    {
        private Coroutine _movieRoutine;
        private int _movieOperation;
        private bool _committingMovie;
        private bool _localHomecoming;
        public MovementMoviePlayer Movies { get; private set; }
        public int InvestigationPanelsOpened { get; private set; }
        public bool MovieSequenceActive => _movieRoutine != null;

        public bool PresentInvestigation(Action reveal)
        {
            if (Travelling || reveal == null) return false;
            if (!InHome || Movies == null || !MovementMoviePlayer.Available("c02_investigate"))
            { InvestigationPanelsOpened++; reveal(); return true; }
            int operation = ++_movieOperation;
            _movieRoutine = StartCoroutine(InvestigateMovie(operation, reveal));
            _campaign.RefreshNarrativeControls(); return true;
        }
        private IEnumerator InvestigateMovie(int operation, Action reveal)
        {
            foreach (var visual in _campaign.PlayerObject.GetComponentsInChildren<CA01VideoMotionTrial>()) visual.PlayInteract();
            yield return Movies.Play("c02_investigate");
            if (operation != _movieOperation) yield break;
            _movieRoutine = null;
            // Clear the pending operation before opening any UI, which can synchronously raise MenuChanged.
            InvestigationPanelsOpened++; reveal(); _campaign.RefreshNarrativeControls(); _campaign.ConsumePresentationInput();
        }
        public void RequestReturnHome()
        {
            if (Travelling) return;
            if (InHome || Movies == null)
            { ReturnHome(); return; }
            if (!SettleRun(_pendingEndReason ?? NarrativeRunEndReason.Death)) return;
            int operation = ++_movieOperation;
            _movieRoutine = StartCoroutine(ReturnHomeMovie(operation));
            _campaign.RefreshNarrativeControls();
        }
        private IEnumerator ReturnHomeMovie(int operation)
        {
            _localHomecoming = true;
            yield return Movies.ChangeWorld(() => CommitMovie(() =>
            {
                ReturnHome();
                SetHomecomingPose(0);
            }));
            if (operation != _movieOperation) yield break;
            for (float t = 0; t < 1.1f && operation == _movieOperation; t += Time.unscaledDeltaTime)
            { SetHomecomingPose(t); yield return null; }
            if (operation != _movieOperation) yield break;
            ClearHomecomingPose();
            _movieRoutine = null; _campaign.RefreshNarrativeControls(); _campaign.ConsumePresentationInput();
        }
        private void SetHomecomingPose(float age)
        {
            foreach (var visual in _campaign.PlayerObject.GetComponentsInChildren<CA01VideoMotionTrial>())
                visual.SetCinematicPose("rise", Vector2.down, age);
        }
        private void ClearHomecomingPose()
        {
            if (!_localHomecoming) return;
            _localHomecoming = false;
            if (_campaign?.PlayerObject == null) return;
            foreach (var visual in _campaign.PlayerObject.GetComponentsInChildren<CA01VideoMotionTrial>())
                visual.ClearCinematicPose();
        }
        public bool PresentRoomTravel(string nodeId)
        {
            if (Travelling || Movies == null || !MovementMoviePlayer.Available("t02_room_tide")) return false;
            int operation = ++_movieOperation;
            _movieRoutine = StartCoroutine(TravelMovie(operation, nodeId));
            _campaign.RefreshNarrativeControls(); return true;
        }
        private IEnumerator TravelMovie(int operation, string nodeId)
        {
            bool travelled = false;
            _campaign.PreloadTravelEnemyTextures(nodeId);
            yield return Movies.Play("t02_room_tide", () => CommitMovie(() => travelled = _campaign.TryTravelTo(nodeId)), duration: .7f);
            if (operation != _movieOperation) yield break;
            if (!travelled) _campaign.ShowNotice("目的地当前不可进入，请重新选择。", 3);
            _movieRoutine = null; _campaign.RefreshNarrativeControls(); _campaign.ConsumePresentationInput();
        }
        public void CancelMovies()
        {
            ++_movieOperation;
            if (_movieRoutine != null) StopCoroutine(_movieRoutine);
            _movieRoutine = null; Movies?.Cancel();
            ClearHomecomingPose();
            if (_campaign != null) { _campaign.RefreshNarrativeControls(); _campaign.ConsumePresentationInput(); }
        }
        private void CommitMovie(Action commit)
        { _committingMovie = true; try { commit(); } finally { _committingMovie = false; } }
        private void CancelMoviesForWorldChange()
        { if (!_committingMovie) CancelMovies(); }
    }
}
