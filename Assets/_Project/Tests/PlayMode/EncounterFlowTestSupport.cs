using System.Collections;
using NUnit.Framework;
using UnityEngine;
using Whisper.Levels;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Bounded waits for actual production transitions; never advances or bypasses them.</summary>
    internal static class EncounterFlowTestSupport
    {
        internal static IEnumerator WaitForExit(DrownedPortCampaign campaign)
        {
            var deadline = Time.realtimeSinceStartup + 4;
            while (!campaign.ExitReady && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(campaign.ExitReady, Is.True, "A settled room must complete its real exit-unlock transition.");
            yield return null; // The artwork runs in LateUpdate after the state-machine handoff.
        }
        internal static IEnumerator WaitForWave(DrownedPortCampaign campaign)
        {
            var deadline = Time.realtimeSinceStartup + 5;
            while (campaign.EncounterTransition != null && campaign.EncounterTransition.WavePending &&
                   Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(campaign.EncounterTransition == null || !campaign.EncounterTransition.WavePending, Is.True,
                "The real entry, warning and harmless emergence must finish within their bounded budget.");
        }
        internal static IEnumerator WaitForClear(DrownedPortCampaign campaign)
        {
            var deadline = Time.realtimeSinceStartup + 4;
            while (campaign.EncounterPending && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(campaign.EncounterPending, Is.False, "The genuine clear beat must finish before claiming its reward.");
        }
        internal static IEnumerator DefeatLiveEncounter(DrownedPortCampaign campaign)
        {
            // Health.Died, narrative writes and real wave transitions remain the subjects under test.
            // Unlike DebugDefeatEncounter, this helper never suppresses permanent progression.
            for (int pass = 0; pass < campaign.TotalWaves + 4; pass++)
            {
                yield return BlessingFlowTestSupport.FinishBossDialogue(campaign);
                yield return WaitForWave(campaign);
                yield return BlessingFlowTestSupport.FinishBossDialogue(campaign);
                if (campaign.ActiveEnemyCount == 0) break;
                foreach (var health in campaign.CurrentRoomObject.GetComponentsInChildren<Whisper.Core.Health>())
                    if (health != campaign.PlayerHealth && !health.IsDead) health.ApplyDamage(int.MaxValue);
            }
            yield return BlessingFlowTestSupport.FinishBossDialogue(campaign);
            yield return WaitForClear(campaign);
            Assert.That(campaign.ActiveEnemyCount, Is.Zero);
        }
    }
}
