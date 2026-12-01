using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Narrative
{
    public sealed class InvestigationPoint
    {
        public InvestigationClue Clue { get; }
        public Vector3 Position { get; }
        public GameObject Object { get; }
        internal InvestigationPoint(InvestigationClue clue, Vector3 position, GameObject owner)
        { Clue = clue; Position = position; Object = owner; }
    }

    public sealed partial class CampaignNarrativeBridge
    {
        private InvestigationCatalog _investigations;
        private readonly List<InvestigationPoint> _investigationPoints = new();
        private ReadOnlyCollection<InvestigationPoint> _investigationView;
        private readonly HashSet<string> _inspectedInRoom = new();
        private readonly List<Vector2> _investigationPath = new();
        private bool _lastPostVictory;
        private int _lastInvestigationArchiveCount = -1;
        private GameObject _listeningSeal;
        public IReadOnlyList<InvestigationPoint> InvestigationPoints => _investigationView ??= _investigationPoints.AsReadOnly();
        public bool ListeningWindowClosed => Progress.HasArchive(InvestigationCatalog.FinalSeal);
        private string InvestigationInteractionHint
        {
            get
            {
                foreach (var point in _investigationPoints)
                    if (Vector2.Distance(_campaign.PlayerObject.transform.position, point.Position) <= 1.9f)
                        return point.Clue.ClosesListeningWindow ? "E · 取出卡件" : "E · 调查遗留物";
                return "";
            }
        }

        private void ResetInvestigationRoom()
        {
            foreach (var point in _investigationPoints)
                if (point.Object != null && !IsPermanentInvestigationObject(point.Object)) Destroy(point.Object);
            _investigationPoints.Clear(); _inspectedInRoom.Clear();
            if (_listeningSeal != null && !IsPermanentInvestigationObject(_listeningSeal)) Destroy(_listeningSeal);
            _listeningSeal = null;
            _lastPostVictory = false;
        }

        private static bool IsPermanentInvestigationObject(GameObject owner)
        {
            var network = owner.GetComponentInParent<ChapelPipeNetwork>();
            return network != null && network.Mechanism != null && network.Mechanism.gameObject == owner;
        }

        private void UpdateInvestigationAvailability()
        {
            if (InHome || _campaign.SanRecoveryVisit) return;
            if (_lastPostVictory == _campaign.PostVictoryInvestigation && _lastInvestigationArchiveCount == Progress.State.Archives.Count) return;
            RefreshInvestigationClues();
        }

        public void RefreshInvestigationClues()
        {
            if (InHome || _campaign.CurrentRoomObject == null || _campaign.SanRecoveryVisit) return;
            if (_roomClue == NarrativeCatalog.MedicalNotes && Progress.HasArchive(_roomClue))
                ClearRoomClue();
            _investigations ??= InvestigationCatalog.LoadDefault(_catalog);
            _lastPostVictory = _campaign.PostVictoryInvestigation;
            var network = _campaign.CurrentRoomObject.GetComponent<ChapelPipeNetwork>();
            _lastInvestigationArchiveCount = Progress.State.Archives.Count;
            for (var i = _investigationPoints.Count - 1; i >= 0; i--)
                if (Progress.HasArchive(_investigationPoints[i].Clue.Id))
                {
                    if (_investigationPoints[i].Object != null && !IsPermanentInvestigationObject(_investigationPoints[i].Object))
                        Destroy(_investigationPoints[i].Object);
                    _investigationPoints.RemoveAt(i);
                }
            foreach (var clue in _investigations.Clues)
            {
                if (_inspectedInRoom.Contains(clue.Id) || !clue.IsAvailable(Progress.State, _campaign.CurrentRoom,
                    _campaign.RoomCleared, _campaign.PostVictoryInvestigation)) continue;
                var exists = false;
                foreach (var point in _investigationPoints) exists |= point.Clue.Id == clue.Id;
                if (exists || !TryPlaceInvestigation(clue, out var position)) continue;
                var owner = clue.ClosesListeningWindow && network != null ? network.Mechanism.gameObject : null;
                if (owner == null)
                {
                    owner = new GameObject("遗留物 · " + clue.Id);
                    owner.transform.SetParent(_campaign.CurrentRoomObject.transform, false);
                    owner.transform.position = position;
                    InvestigationArtifactView.Install(owner, clue.Artifact, false, _campaign, clue.Id);
                }
                _investigationPoints.Add(new InvestigationPoint(clue, position, owner));
            }
            if (network != null) _listeningSeal = network.Mechanism.gameObject;
            if (network == null && _campaign.CurrentRoom == "boss" && ListeningWindowClosed && _listeningSeal == null &&
                TryPlaceInvestigation(_investigations.Get(InvestigationCatalog.FinalSeal), out var sealPoint))
            {
                _listeningSeal = new GameObject("闭合的听窗");
                _listeningSeal.transform.SetParent(_campaign.CurrentRoomObject.transform, false);
                _listeningSeal.transform.position = sealPoint;
                InvestigationArtifactView.Install(_listeningSeal, "seal", true, _campaign);
            }
        }

        private bool TryPlaceInvestigation(InvestigationClue clue, out Vector3 point)
        {
            point = default;
            if (clue == null) return false;
            var navigation = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
            var origin = (Vector2)_campaign.PlayerObject.transform.position;
            var network = _campaign.CurrentRoomObject.GetComponent<ChapelPipeNetwork>();
            if (network != null && network.TryGetAnchor(clue.Id, out point))
                return navigation != null && navigation.IsConfigured && navigation.IsWalkable(point, .38f) &&
                    navigation.TryFindPath(origin, point, .38f, _investigationPath);
            var anchor = (Vector2)_campaign.RoomCluePosition + clue.Offset;
            // Fixed anchors are chosen once, with actual foot clearance and connectivity.
            // Search only at room entry/unlock, never move an existing clue with the player.
            for (var ring = 0; ring < 18; ring++)
            for (var direction = 0; direction < (ring == 0 ? 1 : 16); direction++)
            {
                var angle = direction * Mathf.PI / 8;
                var candidate = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * .65f);
                if (Vector2.Distance(candidate, _campaign.RoomInteractionPosition) < 3.8f ||
                    (!string.IsNullOrEmpty(_roomClue) && Vector2.Distance(candidate, _cluePoint) < 3.8f)) continue;
                var overlaps = false;
                if (network != null)
                    foreach (var reserved in network.ReservedAnchors) overlaps |= Vector2.Distance(candidate, reserved) < 3.9f;
                foreach (var other in _investigationPoints) overlaps |= Vector2.Distance(candidate, other.Position) < 3.9f;
                var courtyard = _campaign.CurrentRoomObject.GetComponent<CourtyardPresentation>();
                if (courtyard != null)
                    foreach (var interaction in courtyard.InteractionPoints)
                        overlaps |= Vector2.Distance(candidate, interaction.Position) < interaction.Radius + 2f;
                foreach (var exit in _campaign.CurrentRoomObject.GetComponentsInChildren<BoxCollider2D>())
                    if (exit.name == "Room navigation exit")
                        overlaps |= Vector2.Distance(candidate, exit.ClosestPoint(candidate)) < 2.4f;
                if (overlaps) continue;
                if (navigation != null && navigation.IsConfigured && (!navigation.IsWalkable(candidate, .38f) ||
                    !navigation.TryFindPath(origin, candidate, .38f, _investigationPath))) continue;
                if (navigation == null || !navigation.IsConfigured) continue;
                point = candidate; return true;
            }
            return false;
        }

        private bool TryInvestigationInteraction()
        {
            if (InHome || MenuOpen || Travelling || _campaign.SanRecoveryVisit || _campaign.SanCollapseActive ||
                _campaign.PlayerHealth.IsDead || (_campaign.Victory && !_campaign.PostVictoryInvestigation)) return false;
            InvestigationPoint nearest = null;
            var distance = 1.9f;
            foreach (var point in _investigationPoints)
            {
                var next = Vector2.Distance(_campaign.PlayerObject.transform.position, point.Position);
                if (next > distance || !point.Clue.IsAvailable(Progress.State, _campaign.CurrentRoom,
                    _campaign.RoomCleared, _campaign.PostVictoryInvestigation)) continue;
                nearest = point; distance = next;
            }
            if (nearest == null) return false;
            var added = Collect(nearest.Clue.Id);
            if (!nearest.Clue.ClosesListeningWindow && (added || _seenThisRun.Add("examine:" + nearest.Clue.Id)))
                Queue(nearest.Clue.Id, false);
            if (!Progress.HasArchive(nearest.Clue.Id)) return true;
            if (!nearest.Clue.ClosesListeningWindow)
            {
                var archiveId = nearest.Clue.Id;
                PresentInvestigation(() => OpenArchive(archiveId));
            }
            _inspectedInRoom.Add(nearest.Clue.Id);
            if (nearest.Clue.ClosesListeningWindow)
            {
                // The persistent archive is the transaction receipt: no closure on a failed save.
                _listeningSeal = nearest.Object;
                _listeningSeal.name = "闭合的听窗";
                var mechanism = _listeningSeal.GetComponent<InvestigationArtifactView>();
                ClearBossWords();
                mechanism.CloseListeningWindow();
                StartCoroutine(ShowClosureAfterMotion(mechanism));
            }
            else if (nearest.Object != null) Destroy(nearest.Object);
            _investigationPoints.Remove(nearest);
            RefreshInvestigationClues();
            return true;
        }

        private System.Collections.IEnumerator ShowClosureAfterMotion(InvestigationArtifactView mechanism)
        {
            // Keep the mechanism visible until the copper plate lands; its receipt has
            // already saved atomically, so leaving the room restores the closed state.
            while (mechanism != null && _campaign.PostVictoryInvestigation && !InHome &&
                (mechanism.IsClosing || MenuOpen || _campaign.PresentationMenuOpen || _campaign.DebugPanelOpen))
                yield return null;
            if (mechanism != null && _campaign.PostVictoryInvestigation && !InHome)
            {
                Queue(InvestigationCatalog.FinalSeal, false);
                OpenArchive(InvestigationCatalog.FinalSeal);
            }
        }
    }
}
