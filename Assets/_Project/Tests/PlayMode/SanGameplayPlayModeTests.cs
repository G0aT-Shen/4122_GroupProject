using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class SanGameplayPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private Scene _scene;
        private bool _narrative, _startMenu;
        private SanEffectIntensity _intensity;
        private bool _sanSettingExisted;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _narrative = NarrativeRuntimeOptions.Enabled; _startMenu = NarrativeRuntimeOptions.ShowStartMenu;
            _intensity = PresentationSettings.SanIntensity; _sanSettingExisted = PlayerPrefs.HasKey(PresentationSettings.Prefix + "San");
            NarrativeRuntimeOptions.Enabled = false; NarrativeRuntimeOptions.ShowStartMenu = false;
            PresentationSettings.SetSanIntensity(SanEffectIntensity.Medium);
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity", LoadSceneMode.Single);
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            _campaign.StartSeededRun(20261005);
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            NarrativeRuntimeOptions.Enabled = _narrative; NarrativeRuntimeOptions.ShowStartMenu = _startMenu;
            PresentationSettings.SetSanIntensity(_intensity);
            if (!_sanSettingExisted) PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "San");
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("San gameplay cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            Time.timeScale = 1;
        }

        [UnityTest]
        public IEnumerator BossZeroSanReturnsToRestAndResumesSameTrueFormWithoutResetOrGate()
        {
            _campaign.DebugPrepareBossBoundary(40);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            var boss = _campaign.ActiveBoss; var health = boss.GetComponent<Health>();
            health.ApplyDamage(480); Assert.That(boss.Phase, Is.EqualTo(3));
            boss.enabled = false;
            foreach (var chaser in _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>()) chaser.enabled = false;
            var root = _campaign.CurrentRoomObject; var wave = _campaign.Wave; var hp = health.Current;
            _campaign.PlayerSan.ChangeBy(-100, SanChangeReason.Environment, SanSource.Anomaly);
            Assert.That(_campaign.SanCollapseActive, Is.True);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.False);
            yield return null; yield return null;
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("rest"));
            Assert.That(_campaign.SanRecoveryVisit, Is.True);
            Assert.That(root.activeSelf, Is.False);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            Assert.That(_campaign.OpenRoomSupply(), Is.False);
            Assert.That(_campaign.RoomInteractionAvailable, Is.False, "Landing is not a new +30 rest-room claim.");
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(_campaign.SanCollapseActive, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1));
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.RoomChoices, Is.EqualTo(new[] { RoomGraph.BossId }));
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True, "Resuming an existing Boss fight must not recheck San40 entry.");
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.CurrentRoomObject, Is.SameAs(root));
            Assert.That(_campaign.ActiveBoss, Is.SameAs(boss));
            Assert.That(health.Current, Is.EqualTo(hp)); Assert.That(boss.Phase, Is.EqualTo(3));
            Assert.That(_campaign.Wave, Is.EqualTo(wave)); Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(1));
            Assert.That(_campaign.SanCollapseCount, Is.EqualTo(1));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            Assert.That(_campaign.PlayerHealth.IsInvulnerable, Is.True);
            _campaign.PlayerSan.ChangeBy(-100, SanChangeReason.Environment, SanSource.Anomaly);
            yield return null; yield return null;
            Assert.That(root.activeSelf, Is.False);
            _campaign.StartSeededRun(54321);
            yield return null;
            Assert.That(_campaign.SanRecoveryVisit, Is.False);
            Assert.That(root == null, Is.True, "Starting a new run must destroy the parked encounter.");
        }

        [UnityTest]
        public IEnumerator BlessingPriceReachingZeroCompletesOnceBeforeRecoveryAndNeverReoffersClaim()
        {
            Whisper.Blessings.BlessingOffer offer = null;
            var index = -1;
            for (var seed = 1; seed <= 100 && index < 0; seed++)
            {
                _campaign.StartSeededRun(seed);
                offer = BlessingFlowTestSupport.OpenReward(_campaign);
                index = Enumerable.Range(0, offer.Candidates.Count).Where(i => offer.Candidates[i].SelectionSanCost > 0).DefaultIfEmpty(-1).First();
            }
            Assert.That(index, Is.GreaterThanOrEqualTo(0));
            _campaign.PlayerSan.Initialize(100, offer.Candidates[index].SelectionSanCost);
            Assert.That(_campaign.TryChooseBlessing(index), Is.True);
            Assert.That(_campaign.Blessings.IsClaimed(RoomGraph.EntranceId), Is.True);
            var count = _campaign.Blessings.Owned.Count;
            yield return null; yield return null;
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("rest"));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            yield return new WaitForSecondsRealtime(1.8f);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(RoomGraph.EntranceId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.RoomCleared, Is.True);
            Assert.That(_campaign.Blessings.Owned.Count, Is.EqualTo(count));
            Assert.That(_campaign.OpenBlessingReward(), Is.False);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.RoomChoices, Does.Not.Contain(RoomGraph.EntranceId));
        }

        [UnityTest]
        public IEnumerator StageThresholdsReachAwarenessApparitionsAndNarrowedFieldAtAbsoluteSan()
        {
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0), Is.True);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo("room-01"), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            _campaign.PlayerObject.GetComponent<PlayerController>().SetControlsEnabled(false);
            var chaser = _campaign.CurrentRoomObject.GetComponentInChildren<EnemyChaser>();
            foreach (var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>()) enemy.enabled = false;
            var effect = _campaign.GetComponentInChildren<SanVisualFeedback>();
            _campaign.PlayerSan.Initialize(105, 75);
            Assert.That(chaser.AlertRadius, Is.EqualTo(12));
            _campaign.PlayerSan.Initialize(105, 74);
            Assert.That(chaser.AlertRadius, Is.EqualTo(13.2f).Within(.001f));
            _campaign.PlayerSan.Initialize(105, 49);
            yield return null;
            typeof(SanVisualFeedback).GetField("_nextVision", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(effect, 0f);
            yield return null; yield return null;
            Assert.That(effect.ActiveVisionCount, Is.GreaterThan(0));
            Assert.That(effect.TunnelStrength, Is.Zero);
            _campaign.PlayerSan.Initialize(105, 24);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(effect.TunnelStrength, Is.GreaterThan(.5f), "Madness must narrow the visible field, in addition to the existing vignette.");
            PresentationSettings.SetSanIntensity(SanEffectIntensity.Low);
            yield return null;
            Assert.That(effect.TunnelStrength, Is.Zero);
            Assert.That(chaser.AlertRadius, Is.EqualTo(13.2f).Within(.001f), "Accessibility never turns off gameplay thresholds.");
        }

        [UnityTest]
        public IEnumerator TrueFormGazeTicksThreeTimesAndCanBeBrokenByFacingOrCover()
        {
            var target = _campaign.PlayerObject;
            var enemy = new GameObject("Isolated true form gaze", typeof(Health));
            var health = enemy.GetComponent<Health>(); health.Initialize(720);
            enemy.transform.position = new Vector3(100, 105, 0);
            var boss = enemy.AddComponent<DrownedPortBoss>(); boss.Initialize(_campaign.PlayerHealth);
            var player = target.GetComponent<PlayerController>(); player.SetControlsEnabled(false);
            target.transform.position = new Vector3(100, 100, 0); player.Face(Vector2.up);
            health.ApplyDamage(480);
            _campaign.PlayerSan.Initialize(100, 100);
            typeof(DrownedPortBoss).GetField("_nextGaze", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(boss, Time.time);
            Assert.That(boss.PlayerExposedToGaze(), Is.True);
            yield return new WaitForSeconds(3.2f);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(70));
            Assert.That(boss.IsGazing, Is.False);
            player.Face(Vector2.down); Assert.That(boss.PlayerExposedToGaze(), Is.False);
            player.Face(Vector2.up);
            var cover = new GameObject("Gaze cover", typeof(BoxCollider2D)); cover.transform.position = new Vector3(100, 102.5f, 0);
            Physics2D.SyncTransforms(); Assert.That(boss.PlayerExposedToGaze(), Is.False);
            Object.Destroy(cover); Object.Destroy(enemy);
        }

        [UnityTest]
        public IEnumerator VisitedRestIsPreferredAndCollapsingThereNeverRepeatsItsReward()
        {
            var enter = typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic);
            var rest = _campaign.Graph.Nodes.First(node => node.Kind == RoomKind.Rest);
            enter.Invoke(_campaign, new object[] { rest.Id });
            typeof(DrownedPortCampaign).GetMethod("ClearRoom", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_campaign, null);
            Assert.That(_campaign.RoomCleared, Is.True);
            var cleared = _campaign.ClearedNormalRooms;
            var restObject = _campaign.CurrentRoomObject;
            _campaign.PlayerSan.Initialize(100, 0);
            yield return null; yield return null;
            Assert.That(_campaign.CurrentRoomObject, Is.SameAs(restObject));
            Assert.That(_campaign.SanRecoveryVisit, Is.False);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(_campaign.ClearedNormalRooms, Is.EqualTo(cleared));
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            var onward = _campaign.RoomChoices.First(id => id != RoomGraph.BossId);
            Assert.That(_campaign.TryTravelTo(onward), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            _campaign.PlayerSan.Initialize(100, 0);
            yield return null; yield return null;
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(rest.Id));
            Assert.That(_campaign.SanRecoveryVisit, Is.True);
            Assert.That(_campaign.RoomCleared, Is.True);
            Assert.That(_campaign.RoomInteractionAvailable, Is.False);
            Assert.That(_campaign.ClearedNormalRooms, Is.EqualTo(cleared));
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.RoomChoices, Is.EqualTo(new[] { onward }));
            Assert.That(_campaign.TryTravelTo(onward), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
        }
    }
}
