using System.Collections;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Levels;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class SanVisualFeedbackPlayModeTests
    {
        private Scene _scene;
        private DrownedPortCampaign _campaign;
        private SanEffectIntensity _setting;
        private bool _settingExisted;
        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _setting = PresentationSettings.SanIntensity;
            _settingExisted = PlayerPrefs.HasKey(PresentationSettings.Prefix + "San");
            PresentationSettings.SetSanIntensity(SanEffectIntensity.Medium);
            yield return SceneManager.LoadSceneAsync("Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity", LoadSceneMode.Single);
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = Object.FindAnyObjectByType<DrownedPortCampaign>();
            _campaign.StartSeededRun(20261005);
            var candidate = BlessingFlowTestSupport.OpenReward(_campaign).Candidates.Select((card, index) => new { card.SelectionSanCost, index })
                .OrderBy(card => card.SelectionSanCost).First();
            _campaign.TryChooseBlessing(candidate.index);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo("room-01"), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            _campaign.PlayerObject.GetComponent<Whisper.Player.PlayerController>().SetControlsEnabled(false);
            foreach (var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<Whisper.Enemy.EnemyChaser>()) enemy.enabled = false;
            foreach (var contact in _campaign.CurrentRoomObject.GetComponentsInChildren<Whisper.Enemy.ContactDamage>()) contact.enabled = false;
        }
        [UnityTearDown]
        public IEnumerator Teardown()
        {
            PresentationSettings.SetSanIntensity(_setting);
            if (!_settingExisted) PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "San");
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("San visual cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            Time.timeScale = 1;
        }
        [UnityTest]
        public IEnumerator LowSanShowsHarmlessArtAndOffOrModalClearsIt()
        {
            var effect = _campaign.GetComponentInChildren<SanVisualFeedback>();
            Assert.That(effect, Is.Not.Null);
            Assert.That(Resources.Load<Sprite>("SanVisions/drowned_ghost"), Is.Not.Null, "A generated apparition must actually ship in Resources.");
            Assert.That(Resources.Load<Sprite>("SanVisions/impossible_witness"), Is.Not.Null);
            _campaign.PlayerSan.Initialize(100, 24);
            // Use the real Update and camera placement; the private countdown only removes a long wait from the test.
            yield return null;
            typeof(SanVisualFeedback).GetField("_nextVision", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(effect, 0f);
            yield return null;
            yield return null;
            Assert.That(effect.ActiveVisionCount, Is.GreaterThan(0));
            Assert.That(effect.VignetteStrength, Is.GreaterThan(0));
            var ghosts = _campaign.GetComponentsInChildren<SpriteRenderer>(true).Where(renderer => renderer.name.StartsWith("Harmless San apparition")).ToArray();
            Assert.That(ghosts.Length, Is.EqualTo(2));
            foreach (var ghost in ghosts)
            {
                Assert.That(ghost.GetComponent<Collider2D>(), Is.Null);
                Assert.That(ghost.GetComponent<Whisper.Core.Health>(), Is.Null);
            }
            _campaign.PlayerSan.Initialize(100, 0);
            yield return null;
            yield return null;
            Assert.That(_campaign.SanCollapseActive, Is.True, "Zero San now interrupts combat with a short loss of awareness.");
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(20));
            Assert.That(effect.ActiveVisionCount, Is.Zero, "Collapse has its own quiet presentation; apparitions cannot keep simulating behind it.");
            _campaign.SetPresentationMenu(true);
            yield return null;
            Assert.That(effect.ActiveVisionCount, Is.Zero);
            Assert.That(effect.VignetteStrength, Is.Zero);
            _campaign.SetPresentationMenu(false);
            PresentationSettings.SetSanIntensity(SanEffectIntensity.Off);
            yield return null;
            Assert.That(effect.ActiveVisionCount, Is.Zero);
            Assert.That(effect.VignetteStrength, Is.Zero);
        }

        [UnityTest]
        public IEnumerator AuthoredViewsUseArticulatedBonesWithoutMutatingSourceSprites()
        {
            var go = new GameObject("Isolated apparition animation", typeof(SpriteRenderer));
            var renderer = go.GetComponent<SpriteRenderer>();
            var animation = go.AddComponent<SanApparitionAnimation>();
            var directions = new[] { "s", "sw", "w", "nw", "n", "ne", "e", "se" };
            var families = new[] { "drowned_ghost", "impossible_witness" };
            for (var type = 0; type < families.Length; type++)
            {
                animation.Initialize(renderer, type);
                for (var direction = 0; direction < directions.Length; direction++)
                {
                    var source = Resources.Load<Sprite>("SanVisions/" + families[type] + "_" + directions[direction]);
                    var originalVertices = source.vertices;
                    animation.SetView(source, direction);
                    Assert.That(animation.IsRigged, Is.True, source.name);
                    Assert.That(animation.SourceSprite, Is.SameAs(source));
                    Assert.That(renderer.sprite, Is.Not.SameAs(source));
                    Assert.That(renderer.flipX || renderer.flipY, Is.False);
                    animation.Tick(.2f, 1, 0, 0);
                    var walking = animation.Bones.Select(bone => bone.localRotation).ToArray();
                    animation.Tick(.2f, 0, 2, .85f);
                    Assert.That(animation.Bones.Where((bone, index) => Quaternion.Angle(walking[index], bone.localRotation) > .5f).Count(), Is.GreaterThan(4), "Multiple body parts must articulate independently, including the restrained shuffling gait.");
                    Assert.That(source.vertices, Is.EqualTo(originalVertices), "Never modify shared authored sprites.");
                }
            }
            animation.Skin.alwaysUpdate = true;
            animation.Tick(.2f, 1, 0, 0);
            yield return null; yield return null;
            Assert.That(animation.Skin.HasCurrentDeformedVertices(), Is.True);
            var walkingMesh = animation.Skin.GetDeformedVertexPositionData().ToArray();
            animation.Tick(.2f, 0, 2, .85f);
            yield return null; yield return null;
            var strikingMesh = animation.Skin.GetDeformedVertexPositionData().ToArray();
            Assert.That(strikingMesh.Length, Is.GreaterThan(1000));
            Assert.That(strikingMesh.Where((vertex, index) => Vector3.Distance(vertex, walkingMesh[index]) > .005f).Count(), Is.GreaterThan(100), "SpriteSkin must actually deform rendered vertices, not only move unused bones.");
            foreach (var side in new[] { (direction: 6, view: "e", tip: new Vector2(.8571f, .2292f)), (direction: 2, view: "w", tip: new Vector2(.3214f, .1667f)) })
            {
                var source = Resources.Load<Sprite>("SanVisions/impossible_witness_" + side.view);
                animation.SetView(source, side.direction);
                var tipLocal = (Vector2.Scale(side.tip, source.rect.size) - source.pivot) / source.pixelsPerUnit;
                var tipIndex = renderer.sprite.vertices.Select((point, index) => new { point, index })
                    .OrderBy(vertex => (vertex.point - tipLocal).sqrMagnitude).First().index;
                foreach (var bone in animation.Bones) bone.localRotation = Quaternion.identity;
                yield return null; yield return null;
                var restingTip = animation.Skin.GetDeformedVertexPositionData().ToArray()[tipIndex];
                animation.Bones[5].localRotation = Quaternion.Euler(0, 0, 30);
                yield return null; yield return null;
                var movingTip = animation.Skin.GetDeformedVertexPositionData().ToArray()[tipIndex];
                Assert.That(Vector3.Distance(restingTip, movingTip), Is.GreaterThan(.01f), side.view + " claw tip must follow the wrist, not be overwritten by leg weights.");
            }
            Object.Destroy(go);
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpaqueApparitionPursuesAndAttacksWithoutDamageOrCombatRewards()
        {
            var effect = _campaign.GetComponentInChildren<SanVisualFeedback>();
            _campaign.PlayerSan.Initialize(100, 49);
            _campaign.PlayerHealth.Initialize(_campaign.PlayerHealth.Max);
            Assert.That(_campaign.PlayerHealth.IsInvulnerable, Is.False, "Invulnerability must not conceal accidental apparition damage.");
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().simulated = false;
            yield return null;
            typeof(SanVisualFeedback).GetField("_nextVision", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(effect, 0f);
            yield return null; yield return null;
            var actor = _campaign.GetComponentsInChildren<SanApparitionActor>().FirstOrDefault(a => a.IsActive);
            Assert.That(actor, Is.Not.Null);
            var renderer = actor.GetComponentInChildren<SpriteRenderer>();
            var origin = actor.transform.position;
            var hp = _campaign.PlayerHealth.ExactCurrent;
            var san = _campaign.PlayerSan.Current;
            var enemies = _campaign.ActiveEnemyCount;
            var coins = _campaign.RunCoins;
            var target = _campaign.PlayerObject.transform.position;
            var approach = ((Vector2)(target - origin)).normalized;
            var close = (Vector2)origin + approach * 1.65f;
            Assert.That(effect.IsApparitionFloorWalkable(close), Is.True);
            _campaign.PlayerObject.transform.position = close;
            var seenWindup = false; var seenStrike = false; var seenRecover = false;
            var timeout = Time.time + 4f;
            while (Time.time < timeout && (!seenRecover || actor.AttackCount == 0))
            {
                seenWindup |= actor.State == SanApparitionState.Windup;
                seenStrike |= actor.State == SanApparitionState.Strike;
                seenRecover |= actor.State == SanApparitionState.Recover;
                Assert.That(renderer.color, Is.EqualTo(Color.white));
                yield return null;
            }
            Assert.That(seenWindup && seenStrike && seenRecover, Is.True);
            Assert.That(actor.AttackCount, Is.GreaterThan(0));
            Assert.That(Vector2.Distance(origin, actor.transform.position), Is.GreaterThan(.1f), "The committed strike advances visibly.");
            Assert.That(_campaign.PlayerHealth.ExactCurrent, Is.EqualTo(hp));
            Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(san));
            Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(enemies));
            Assert.That(_campaign.RunCoins, Is.EqualTo(coins));
            Assert.That(actor.GetComponentsInChildren<Collider2D>(true), Is.Empty);
            Assert.That(actor.GetComponentsInChildren<Whisper.Core.Health>(true), Is.Empty);
            _campaign.SetPresentationMenu(true);
            yield return null;
            Assert.That(effect.ActiveVisionCount, Is.Zero);
            Assert.That(actor.IsActive, Is.False);
            Assert.That(actor.AttackCount, Is.Zero);
            Assert.That(actor.gameObject.activeSelf, Is.False);
            Assert.That(actor.GetComponentInChildren<SanApparitionAnimation>(true).Skin.enabled, Is.False);
            _campaign.SetPresentationMenu(false);
            PresentationSettings.SetSanIntensity(SanEffectIntensity.Low);
            yield return null;
            typeof(SanVisualFeedback).GetField("_nextVision", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(effect, 0f);
            yield return null; yield return null;
            var low = _campaign.GetComponentsInChildren<SanApparitionActor>().FirstOrDefault(a => a.IsActive);
            Assert.That(low, Is.Not.Null, "Closing a menu must allow a fresh appearance.");
            Assert.That(low.GetComponentInChildren<SpriteRenderer>().color, Is.EqualTo(Color.white), "Reduced effects also retain opaque creatures.");
            PresentationSettings.SetSanIntensity(SanEffectIntensity.Off);
            yield return null;
            Assert.That(effect.ActiveVisionCount, Is.Zero);
            Assert.That(low.IsActive, Is.False);
            Assert.That(low.GetComponentInChildren<SanApparitionAnimation>(true).Skin.enabled, Is.False);
        }

        [UnityTest]
        public IEnumerator ApparitionsUseVisibleReachableFloorInLegacyCombatExpansionCombatEliteAndBoss()
        {
            var samples = new List<(int seed, string node)> { (20261005, "room-01"), (2, RoomGraph.BossId) };
            var foundCombat = false; var foundElite = false;
            for (var seed = 1; seed <= 80 && (!foundCombat || !foundElite); seed++)
                foreach (var node in RoomGraphGenerator.Generate(seed).Nodes)
                {
                    if (!foundCombat && node.Kind == RoomKind.Combat && node.Depth > 1)
                    { samples.Add((seed, node.Id)); foundCombat = true; }
                    if (!foundElite && node.Kind == RoomKind.Elite)
                    { samples.Add((seed, node.Id)); foundElite = true; }
                }
            Assert.That(foundCombat && foundElite, Is.True);
            var enter = typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic);
            var countdown = typeof(SanVisualFeedback).GetField("_nextVision", BindingFlags.Instance | BindingFlags.NonPublic);
            foreach (var sample in samples)
            {
                _campaign.StartSeededRun(sample.seed);
                enter.Invoke(_campaign, new object[] { sample.node });
                _campaign.PlayerSan.Initialize(105, 49);
                _campaign.PlayerObject.GetComponent<Whisper.Player.PlayerController>().SetControlsEnabled(false);
                foreach (var chaser in _campaign.CurrentRoomObject.GetComponentsInChildren<Whisper.Enemy.EnemyChaser>()) chaser.enabled = false;
                if (_campaign.ActiveBoss != null) _campaign.ActiveBoss.enabled = false;
                yield return null; yield return null;
                var effect = _campaign.GetComponentInChildren<SanVisualFeedback>();
                countdown.SetValue(effect, 0f);
                yield return null;
                yield return new WaitForSeconds(.45f);
                var ghost = _campaign.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(renderer => renderer.name.StartsWith("Harmless San apparition") && renderer.enabled);
                Assert.That(ghost, Is.Not.Null, _campaign.CurrentArtworkId + " must show an actual apparition, including the irregular Boss floor.");
                Assert.That(ghost.color.a, Is.GreaterThan(.35f), "A renderer enabled at zero alpha is not visible evidence.");
                Assert.That(ghost.color.a, Is.EqualTo(1f).Within(.001f), "Apparitions remain opaque throughout the encounter.");
                var material = Resources.Load<Material>("SanVisions/apparition_unlit");
                Assert.That(material, Is.Not.Null, "The dedicated Resources material must ship with its explicit shader reference.");
                Assert.That(ghost.sharedMaterial, Is.SameAs(material), "All apparition renderers reuse the resource material.");
                Assert.That(material.shader.name, Is.EqualTo("Whisper/Character Readability"));
                Assert.That(material.shader.isSupported, Is.True, "The actual render pipeline must support the readability shader.");
                Assert.That(new Vector3(ghost.color.r, ghost.color.g, ghost.color.b), Is.EqualTo(Vector3.one), "Cold room lighting must not erase the existing artwork.");
                Assert.That(effect.IsApparitionFloorWalkable(ghost.transform.position), Is.True, _campaign.CurrentArtworkId + " moving actor remains on walkable floor.");
                var nav = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
                if (nav != null) Assert.That(nav.IsWalkable(ghost.transform.position, SanVisualFeedback.ApparitionFootRadius), Is.True);
                var screenHead = _campaign.RoomCamera.WorldToViewportPoint(ghost.transform.position + Vector3.up * 3.4f);
                Assert.That(screenHead.y, Is.LessThanOrEqualTo(.74f), "The apparition's upper body stays below the HUD.");
                var outside = _campaign.RoomCamera.ViewportToWorldPoint(new Vector3(-.1f, -.1f, -_campaign.RoomCamera.transform.position.z));
                Assert.That(effect.CanPlaceApparition(outside), Is.False, "Outside-floor pixels must never count as a valid vision.");
            }
        }

        [UnityTest]
        public IEnumerator BlockedPlacementRetriesPromptlyAndRejectsForegroundCoveringTheGhost()
        {
            var effect = _campaign.GetComponentInChildren<SanVisualFeedback>();
            _campaign.PlayerSan.Initialize(100, 49);
            _campaign.PlayerObject.GetComponent<Rigidbody2D>().simulated = false;
            yield return null;
            var blocker = new GameObject("Temporary blocked apparition floor", typeof(BoxCollider2D));
            blocker.transform.SetParent(_campaign.CurrentRoomObject.transform, false);
            blocker.GetComponent<BoxCollider2D>().size = new Vector2(200, 200);
            Physics2D.SyncTransforms();
            var countdown = typeof(SanVisualFeedback).GetField("_nextVision", BindingFlags.Instance | BindingFlags.NonPublic);
            countdown.SetValue(effect, 0f);
            yield return null; yield return null;
            Assert.That(effect.ActiveVisionCount, Is.Zero);
            Assert.That((float)countdown.GetValue(effect), Is.LessThanOrEqualTo(.45f));
            Object.Destroy(blocker);
            yield return null;
            yield return new WaitForSeconds(.65f);
            var ghost = _campaign.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(renderer => renderer.name.StartsWith("Harmless San apparition") && renderer.enabled);
            Assert.That(ghost, Is.Not.Null, "Removing a temporary obstruction must retry within a second, not wait the full 7.5-second apparition interval.");
            Assert.That(effect.IsApparitionFloorWalkable(ghost.transform.position), Is.True);
            var texture = new Texture2D(4, 4);
            texture.SetPixels(Enumerable.Repeat(Color.white, 16).ToArray()); texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 1);
            var cover = new GameObject("Opaque ghost head cover", typeof(SpriteRenderer));
            cover.transform.SetParent(_campaign.CurrentRoomObject.transform, false);
            cover.transform.position = ghost.transform.position + Vector3.up * 1.7f;
            var renderer = cover.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = 9999;
            cover.AddComponent<EntranceLayerOccluder>();
            Assert.That(effect.CanPlaceApparition(ghost.transform.position), Is.False, "A walkable footpoint is insufficient when opaque foreground covers the upper body.");
            Object.Destroy(cover); Object.Destroy(sprite); Object.Destroy(texture);
        }
    }
}
