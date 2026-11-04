using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class CombatArtworkPlayModeTests
    {
        [UnityTest]
        public IEnumerator ActualCombatRoomKeepsCollisionAndOpensGateOnlyAfterReward()
        {
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null;
            var scene = SceneManager.GetActiveScene();
            var campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            BlessingFlowTestSupport.OpenReward(campaign);
            Assert.That(campaign.TryChooseBlessing(0), Is.True);
            yield return EncounterFlowTestSupport.WaitForExit(campaign);
            Assert.That(campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(campaign.TryTravelTo(campaign.Graph.MainPath[0]), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(campaign);
            yield return null;
            var artwork = Object.FindAnyObjectByType<CombatRoomArtwork>();
            Assert.That(artwork, Is.Not.Null);
            Assert.That(campaign.CurrentRoom, Is.EqualTo("combat"));
            Assert.That(campaign.ActiveEnemyCount, Is.EqualTo(3));
            Assert.That(artwork.ArtworkBounds.size, Is.EqualTo(new Vector3(40, 28, 0)));
            Assert.That(artwork.GetComponentsInChildren<PolygonCollider2D>().Length, Is.EqualTo(6));
            Assert.That(artwork.GetComponentsInChildren<EdgeCollider2D>().Length, Is.EqualTo(1));
            Assert.That(GameObject.Find("Player").transform.position.x, Is.EqualTo(-4).Within(.05f));
            Assert.That(artwork.ExitOpen, Is.False);
            var gate = artwork.transform.Find("exit_gate").GetComponent<SpriteRenderer>();
            Assert.That(gate.sprite.name, Is.EqualTo("gate_closed"));
            campaign.DebugDefeatEncounter();
            yield return null;
            Assert.That(campaign.BlessingRewardReady, Is.True);
            Assert.That(campaign.BlessingChoiceOpen, Is.False);
            Assert.That(artwork.ExitOpen, Is.False, "Unclaimed reward must keep the exit closed.");
            BlessingFlowTestSupport.OpenReward(campaign);
            Assert.That(campaign.TryChooseBlessing(0), Is.True);
            yield return null;
            yield return EncounterFlowTestSupport.WaitForExit(campaign);
            Assert.That(artwork.ExitOpen, Is.True);
            Assert.That(gate.sprite.name, Is.EqualTo("gate_open"));
            yield return EncounterFlowTestSupport.WaitForExit(campaign);
            Assert.That(campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(campaign.TryTravelTo(campaign.Graph.MainPath[1]), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(campaign);
            yield return null;
            Assert.That(Object.FindAnyObjectByType<CombatRoomArtwork>(), Is.Null,
                "Combat artwork and its state must leave with the room.");
            Assert.That(Time.timeScale, Is.EqualTo(1));
            SceneManager.SetActiveScene(SceneManager.CreateScene("Combat artwork cleanup"));
            yield return SceneManager.UnloadSceneAsync(scene);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
