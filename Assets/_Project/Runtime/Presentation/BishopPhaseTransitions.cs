using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Whisper.Core;
using Whisper.Levels;

namespace Whisper.Presentation
{
    /// <summary>Encounter-owned, once-only phase films; health and true-form rules remain on the Boss.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class BishopPhaseTransitions : MonoBehaviour
    {
        public const string ResourceRoot = "BishopPhaseTransitions/";
        public const float EdgeFadeSeconds = .12f;
        private readonly Queue<string> _pending = new();
        private DrownedPortCampaign _campaign;
        private DrownedPortBoss _boss;
        private Health _bossHealth, _playerHealth;
        private Coroutine _routine;
        private int _highestPhase;
        public bool Busy { get; private set; }
        public bool RevealingWorld { get; private set; }
        public int MusicPhase { get; private set; }
        public MovementMoviePlayer Movies { get; private set; }

        public static BishopPhaseTransitions Install(DrownedPortCampaign campaign)
        {
            var owner = new GameObject("Bishop phase cutscenes");
            owner.transform.SetParent(campaign.transform, false);
            var result = owner.AddComponent<BishopPhaseTransitions>();
            result._campaign = campaign;
            result.Movies = MovementMoviePlayer.Install(owner);
            return result;
        }

        public void Bind(DrownedPortBoss boss)
        {
            if (_boss == boss) return;
            Unbind();
            if (boss == null) return;
            _boss = boss;
            _highestPhase = boss.Phase;
            MusicPhase = boss.Phase;
            _bossHealth = boss.GetComponent<Health>();
            _playerHealth = _campaign.PlayerHealth;
            boss.PhaseChanged += OnPhaseChanged;
            _bossHealth.DamageResolving += ProtectCombat;
            _playerHealth.DamageResolving += ProtectCombat;
        }

        private void ProtectCombat(DamageRequest request)
        {
            if (Busy) request.Prevented = true;
        }

        private void OnPhaseChanged(int phase)
        {
            if (!isActiveAndEnabled) return;
            for (int crossed = _highestPhase + 1; crossed <= phase; crossed++)
                _pending.Enqueue(crossed == 2 ? "p1_to_p2" : "p2_to_p3");
            _highestPhase = Mathf.Max(_highestPhase, phase);
            if (Busy || _pending.Count == 0) return;
            // Own combat immediately, including subsequent damage in the same frame.
            Busy = true;
            Movies.Cover(true);
            _boss.ResumeAfterSanCollapse();
            _campaign.ConsumePresentationInput();
            _campaign.RefreshNarrativeControls();
            _routine = StartCoroutine(PlayPending());
        }

        private IEnumerator PlayPending()
        {
            // Allow the damage transaction to settle before preparing the first frame.
            yield return null;
            try
            {
                while (_pending.Count > 0)
                {
                    var movie = _pending.Dequeue();
                    MusicPhase = movie == "p2_to_p3" ? 3 : 2;
                    _campaign.Music?.RefreshEncounterCue();
                    yield return Movies.Play(movie, holdLast: true, resourceRoot: ResourceRoot, edgeFadeSeconds: EdgeFadeSeconds);
                    // Skip/failure also closes to black; queued movies never expose combat between films.
                    if (!Movies.Opaque) yield return Movies.FadeCover(1, EdgeFadeSeconds);
                    else yield return null;
                }
                RevealingWorld = true;
                _campaign.Narrative?.PresentBossPhaseAfterTransition();
                // Let the new phase dialogue render behind the opaque cut before revealing it.
                yield return null;
                yield return Movies.RevealCoveredWorld(EdgeFadeSeconds);
            }
            finally
            {
                _routine = null;
                if (Busy) Finish(true);
            }
        }

        private void Update()
        {
            if (!Busy) return;
            if (_boss == null || !_boss.isActiveAndEnabled || _bossHealth.IsDead || _playerHealth.IsDead)
                Unbind();
            else _campaign.ConsumePresentationInput();
        }

        public void Skip() => Movies.Skip();

        private void Finish(bool completed)
        {
            Busy = false;
            RevealingWorld = false;
            _pending.Clear();
            Movies.Cancel();
            if (_campaign == null || !_campaign.isActiveAndEnabled) return;
            _boss?.ResumeAfterSanCollapse();
            // Queue the new phase's words before refreshing controls: no one-frame combat gap.
            if (completed) _campaign.Narrative?.PresentBossPhaseAfterTransition();
            _campaign.ConsumePresentationInput();
            _campaign.RefreshNarrativeControls();
        }

        public void Unbind()
        {
            var routine = _routine;
            _routine = null;
            if (Busy) Finish(false);
            if (routine != null) StopCoroutine(routine);
            if (_boss != null) _boss.PhaseChanged -= OnPhaseChanged;
            if (_bossHealth != null) _bossHealth.DamageResolving -= ProtectCombat;
            if (_playerHealth != null) _playerHealth.DamageResolving -= ProtectCombat;
            _boss = null; _bossHealth = null; _playerHealth = null;
            _pending.Clear();
        }

        private void OnDisable() => Unbind();
    }
}
