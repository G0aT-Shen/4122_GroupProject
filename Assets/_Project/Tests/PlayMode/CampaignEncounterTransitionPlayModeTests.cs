using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Narrative;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class CampaignEncounterTransitionPlayModeTests
    {
        private DrownedPortCampaign _campaign;
        private Scene _scene;
        private bool _narrative, _startMenu, _reduced;
        private bool _reducedPreferenceExisted;
        private int _reducedPreference;
        private const string ReducedPreferenceKey = "Whisper.ReducedCombatMotion";
        [UnitySetUp] public IEnumerator Setup()
        {
            _narrative=NarrativeRuntimeOptions.Enabled;_startMenu=NarrativeRuntimeOptions.ShowStartMenu;
            _reduced=CombatEffects.ReducedMotion;
            _reducedPreferenceExisted=PlayerPrefs.HasKey(ReducedPreferenceKey);
            _reducedPreference=PlayerPrefs.GetInt(ReducedPreferenceKey,0);
            NarrativeRuntimeOptions.Enabled=false;NarrativeRuntimeOptions.ShowStartMenu=false;
            CombatEffects.SetReducedMotion(false);Time.timeScale=1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity",LoadSceneMode.Single);
            yield return null;
            _scene=SceneManager.GetActiveScene();_campaign=Object.FindAnyObjectByType<DrownedPortCampaign>();
            _campaign.StartSeededRun(1);
        }
        [UnityTearDown] public IEnumerator Cleanup()
        {
            Time.timeScale=1;CombatEffects.SetReducedMotion(_reduced);
            if(_reducedPreferenceExisted)PlayerPrefs.SetInt(ReducedPreferenceKey,_reducedPreference);
            else PlayerPrefs.DeleteKey(ReducedPreferenceKey);
            PlayerPrefs.Save();
            NarrativeRuntimeOptions.Enabled=_narrative;NarrativeRuntimeOptions.ShowStartMenu=_startMenu;
            if(_scene.IsValid()&&_scene.isLoaded)
            {SceneManager.SetActiveScene(SceneManager.CreateScene("Encounter transition cleanup"));yield return SceneManager.UnloadSceneAsync(_scene);}
        }
        private IEnumerator EnterCombat()
        {
            var offer=BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0),Is.True);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(),Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]),Is.True);
        }
        private IEnumerator WaitForStage(CampaignEncounterTransition.Stage stage)
        {
            var deadline=Time.realtimeSinceStartup+4;
            while(_campaign.EncounterTransition.CurrentStage!=stage&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.That(_campaign.EncounterTransition.CurrentStage,Is.EqualTo(stage));
        }
        [UnityTest] public IEnumerator EntryWarningAndEmergenceHaveNoLiveCollidersOrContactDamage()
        {
            yield return EnterCombat();
            Assert.That(_campaign.EncounterPending,Is.True);Assert.That(_campaign.ActiveEnemyCount,Is.Zero);
            var hp=_campaign.PlayerHealth.ExactCurrent;
            yield return WaitForStage(CampaignEncounterTransition.Stage.Warning);
            Assert.That(_campaign.ActiveEnemyCount,Is.Zero);
            Assert.That(_campaign.CurrentRoomObject.GetComponentsInChildren<ContactDamage>(),Is.Empty);
            var points=_campaign.EncounterTransition.PlannedSpawns.Select(spawn=>spawn.Position).ToArray();
            yield return WaitForStage(CampaignEncounterTransition.Stage.Emerging);
            Assert.That(_campaign.ActiveEnemyCount,Is.Zero);
            foreach(var preview in _campaign.CurrentRoomObject.GetComponentsInChildren<SpriteRenderer>()
                .Where(renderer=>renderer.name=="Harmless emergence preview"))
                Assert.That(preview.GetComponents<Collider2D>(),Is.Empty);
            Assert.That(_campaign.PlayerHealth.ExactCurrent,Is.EqualTo(hp));
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.ActiveEnemyCount,Is.EqualTo(3));
            foreach(var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>())
                Assert.That(points.Min(point=>Vector2.Distance(point,enemy.transform.position)),Is.LessThan(.3f),"Bodies must use their warned foot points.");
        }
        [UnityTest] public IEnumerator PausingAndResumingRestartsTheWarningWithoutDuplicatingWaveNumbers()
        {
            yield return EnterCombat();yield return WaitForStage(CampaignEncounterTransition.Stage.Warning);
            int wave=_campaign.Wave;
            _campaign.SetPresentationMenu(true);yield return new WaitForSecondsRealtime(.8f);
            Assert.That(_campaign.ActiveEnemyCount,Is.Zero);Assert.That(_campaign.Wave,Is.EqualTo(wave));
            _campaign.SetPresentationMenu(false);yield return null;
            Assert.That(_campaign.EncounterTransition.CurrentStage,Is.EqualTo(CampaignEncounterTransition.Stage.Warning));
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.Wave,Is.EqualTo(wave));Assert.That(_campaign.ActiveEnemyCount,Is.EqualTo(3));
        }
        [UnityTest] public IEnumerator APlayerOnTheWarnedPointCannotReceiveAnOverlappingSpawn()
        {
            yield return EnterCombat();yield return WaitForStage(CampaignEncounterTransition.Stage.Emerging);
            var player=_campaign.PlayerObject;var original=player.transform.position;
            player.transform.position=_campaign.EncounterTransition.PlannedSpawns[0].Position;
            player.GetComponent<Rigidbody2D>().linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
            var hp=_campaign.PlayerHealth.ExactCurrent;
            yield return new WaitForSeconds(.4f);
            Assert.That(_campaign.ActiveEnemyCount,Is.Zero);Assert.That(_campaign.PlayerHealth.ExactCurrent,Is.EqualTo(hp));
            player.transform.position=original;Physics2D.SyncTransforms();
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.ActiveEnemyCount,Is.EqualTo(3));
        }
        [UnityTest] public IEnumerator DeathOrReplacingTheRoomCancelsAllPendingBirths()
        {
            yield return EnterCombat();_campaign.PlayerHealth.ApplyDamage(int.MaxValue);
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(_campaign.ActiveEnemyCount,Is.Zero);Assert.That(_campaign.EncounterPending,Is.False);
            _campaign.StartSeededRun(2);yield return new WaitForSecondsRealtime(1.5f);
            Assert.That(_campaign.CurrentRoom,Is.EqualTo("entrance"));Assert.That(_campaign.ActiveEnemyCount,Is.Zero);
            Assert.That(Object.FindObjectsByType<EnemyChaser>(FindObjectsSortMode.None),Is.Empty);
        }
        [UnityTest] public IEnumerator WaveGapKeepsMusicAndClearBeatPrecedesOneWorldReward()
        {
            yield return EnterCombat();yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            var source=_campaign.Music.ActiveSource;
            foreach(var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>())enemy.GetComponent<Health>().ApplyDamage(int.MaxValue);
            Assert.That(_campaign.ActiveEnemyCount,Is.Zero);Assert.That(_campaign.Wave,Is.EqualTo(1));
            Assert.That(_campaign.BlessingRewardReady,Is.False);
            yield return new WaitForSeconds(.15f);
            Assert.That(_campaign.Wave,Is.EqualTo(1));Assert.That(_campaign.Music.ActiveSource,Is.SameAs(source));
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.Wave,Is.EqualTo(2));
            foreach(var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>())enemy.GetComponent<Health>().ApplyDamage(int.MaxValue);
            Assert.That(_campaign.BlessingRewardReady,Is.False);
            yield return new WaitForSeconds(.2f);Assert.That(_campaign.BlessingRewardReady,Is.False);
            yield return EncounterFlowTestSupport.WaitForClear(_campaign);
            Assert.That(_campaign.BlessingRewardReady,Is.True);Assert.That(_campaign.BlessingChoiceOpen,Is.False);
            Assert.That(_campaign.CurrentRoomObject.GetComponentsInChildren<WorldBlessingPickup>(),Has.Length.EqualTo(1));
            var pickup=_campaign.CurrentRoomObject.GetComponentInChildren<WorldBlessingPickup>();
            yield return new WaitForSecondsRealtime(.65f);
            var position=pickup.IconRenderer.transform.localPosition;
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(pickup.IconRenderer.transform.localPosition,Is.EqualTo(position));
            Assert.That(pickup.AppearanceComplete,Is.True);
        }
        [UnityTest] public IEnumerator UnlockCompletesOnceAndReducedMotionStillReachesTheSameTerminalState()
        {
            yield return EnterCombat();_campaign.DebugDefeatEncounter();
            BlessingFlowTestSupport.OpenReward(_campaign);Assert.That(_campaign.TryChooseBlessing(0),Is.True);
            Assert.That(_campaign.ExitReady,Is.False);Assert.That(_campaign.TryOpenRoomChoice(),Is.False);
            CombatEffects.SetReducedMotion(true);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryChooseBlessing(0),Is.False);
            Assert.That(_campaign.TryOpenRoomChoice(),Is.True);_campaign.CancelRoomChoice();
            Assert.That(_campaign.ExitReady,Is.True);Assert.That(_campaign.EncounterTransition.CurrentStage,Is.EqualTo(CampaignEncounterTransition.Stage.Idle));
        }
    }
}
