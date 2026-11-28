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

namespace Whisper.Tests.PlayMode
{
    public sealed class HarborEnemyPlayModeTests
    {
        private DrownedPortCampaign _campaign;

        [UnitySetUp]
        public IEnumerator EnterFirstCombat()
        {
            Time.timeScale = 1;
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity");
            yield return null;
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            _campaign.StartSeededRun(5);
            ClaimReward();
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(_campaign.Graph.MainPath[0]), Is.True);
            _campaign.Narrative?.SuppressDebugProgress();
            _campaign.PlayerObject.GetComponent<Health>().Initialize(1000);
        }

        [UnityTearDown]
        public IEnumerator UnloadRoom()
        {
            Time.timeScale = 1;
            var scene = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Harbor enemy test cleanup"));
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTest]
        public IEnumerator MotherProducesUpToFiveMaggotsAtThreeSecondIntervals()
        {
            Assert.That(Find("dream"), Is.Null);
            Assert.That(Find("mother"), Is.Null);
            foreach (var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<Health>())
                enemy.ApplyDamage(int.MaxValue);

            var mother = Find("mother");
            Assert.That(mother, Is.Not.Null);
            Assert.That(mother.GetComponent<Rigidbody2D>().bodyType, Is.EqualTo(RigidbodyType2D.Static));
            var position = mother.transform.position;
            int count = _campaign.ActiveEnemyCount;
            yield return new WaitForSeconds(1.2f);
            Assert.That(mother.IsProducing, Is.True);
            Assert.That(Find("dream"), Is.Null, "A wave marker cannot directly spawn a maggot.");
            yield return WaitUntil(() => mother.Offspring != null);
            var child = mother.Offspring;
            Assert.That(child, Is.Not.Null);
            Assert.That(child.GetComponent<HarborEnemy>().Kind, Is.EqualTo("dream"));
            Assert.That(child.Max, Is.EqualTo(8));
            Assert.That(child.GetComponent<EnemyChaser>().enabled, Is.True);
            Assert.That(child.transform.parent, Is.SameAs(mother.transform.parent));
            Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(count + 1));
            Assert.That(mother.transform.position, Is.EqualTo(position));
            float firstBirth = Time.time;
            yield return WaitUntil(() => mother.Offspring != child);
            Assert.That(Time.time - firstBirth, Is.EqualTo(3f).Within(.16f));
            int LivingMaggots() => _campaign.CurrentRoomObject.GetComponentsInChildren<HarborEnemy>()
                .Count(enemy => enemy.Kind == "dream");
            while (LivingMaggots() < 5 && Time.time < firstBirth + 14f) yield return null;
            Assert.That(LivingMaggots(), Is.EqualTo(5));
            yield return new WaitForSeconds(3.2f);
            Assert.That(LivingMaggots(), Is.EqualTo(5));
            child.ApplyDamage(int.MaxValue);
            yield return WaitUntil(() => LivingMaggots() == 5);
            var survivor = mother.Offspring;
            mother.GetComponent<Health>().ApplyDamage(int.MaxValue);
            Assert.That(survivor.gameObject.activeInHierarchy, Is.True);
            Assert.That(mother.transform.position, Is.EqualTo(position));
        }

        [UnityTest]
        public IEnumerator GoldFirstDeathPlaysInPlaceAndSecondFormResumesCombat()
        {
            _campaign.DebugDefeatEncounter();
            ClaimReward();
            var eliteId = _campaign.Graph.MainPath.Skip(1)
                .First(id => _campaign.Graph.GetNode(id).Kind == RoomKind.Elite);
            // Select a real elite room even when this seed exposes a different fork in the reward UI.
            typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_campaign, new object[] { eliteId });
            Assert.That(_campaign.CurrentRoom, Is.EqualTo("elite"));
            _campaign.Narrative?.SuppressDebugProgress();
            var gold = Find("gold");
            Assert.That(gold, Is.Not.Null);
            var health = gold.GetComponent<Health>();
            int count = _campaign.ActiveEnemyCount;
            var position = gold.transform.position;

            Assert.That(health.TryApplyDamage(int.MaxValue), Is.True);
            Assert.That(gold.IsTransforming, Is.True);
            Assert.That(health.IsDead, Is.True);
            Assert.That(gold.gameObject.activeInHierarchy, Is.True);
            Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(count));
            Assert.That(gold.GetComponent<Rigidbody2D>().simulated, Is.False);
            Assert.That(health.TryApplyDamage(int.MaxValue), Is.False);
            yield return new WaitForSeconds(.36f);
            Assert.That(gold.DisplayedFrame, Is.GreaterThan(0));
            Assert.That(gold.transform.position, Is.EqualTo(position));
            yield return WaitUntil(() => gold.Phase == 2);
            Assert.That(gold.Phase, Is.EqualTo(2));
            Assert.That(gold.IsTransforming, Is.False);
            Assert.That(health.Current, Is.EqualTo(health.Max));
            Assert.That(gold.GetComponent<SpriteRenderer>().sprite.name, Does.StartWith("gold2_"));
            Assert.That(gold.GetComponent<Rigidbody2D>().simulated, Is.True);
            Assert.That(gold.GetComponent<EnemyChaser>().enabled, Is.True);
            Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(count));

            var playerBody = _campaign.PlayerObject.GetComponent<Rigidbody2D>();
            var goldBody = gold.GetComponent<Rigidbody2D>();
            var nav = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
            var origin = goldBody.position;
            var directions = new[] { Vector2.up, Vector2.down, Vector2.right, Vector2.left };
            var direction = directions.First(d => nav == null || !nav.IsConfigured ||
                nav.HasLineOfSight(origin, origin + d * 3f, .4f));
            playerBody.position = origin + direction * 3f;
            Physics2D.SyncTransforms();
            yield return WaitUntil(() => gold.GetComponent<SpriteRenderer>().sprite.name.StartsWith("gold2_walk_"));
            Assert.That(Vector2.Distance(goldBody.position, origin), Is.GreaterThan(.02f));

            playerBody.position = goldBody.position + direction * 1.1f;
            Physics2D.SyncTransforms();
            yield return WaitUntil(() => gold.IsAttacking);
            Assert.That(gold.GetComponent<SpriteRenderer>().sprite.name, Does.StartWith("gold2_attack_"));

            Assert.That(health.TryApplyDamage(int.MaxValue), Is.True);
            Assert.That(gold.gameObject.activeSelf, Is.False);
            Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(count - 1));
        }

        private void ClaimReward()
        {
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(offer, Is.Not.Null);
            int cheapest = Enumerable.Range(0, offer.Candidates.Count)
                .OrderBy(i => offer.Candidates[i].SelectionSanCost).First();
            Assert.That(_campaign.TryChooseBlessing(cheapest), Is.True);
        }

        private HarborEnemy Find(string kind) => _campaign.CurrentRoomObject.GetComponentsInChildren<HarborEnemy>()
            .FirstOrDefault(actor => actor.Kind == kind);

        private static IEnumerator WaitUntil(System.Func<bool> condition)
        {
            float timeout = Time.realtimeSinceStartup + 9;
            while (!condition() && Time.realtimeSinceStartup < timeout) yield return null;
        }
    }
}
