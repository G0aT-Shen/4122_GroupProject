using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Levels;
using Whisper.Player;

namespace Whisper.Tests.PlayMode
{
    public sealed class Week3CampaignPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private DrownedPortCampaign _campaign;
        private SanState _san;
        private GameObject _player;
        private Keyboard _keyboard;
        private Scene _scene;
        private InputSettings.BackgroundBehavior _background;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif
        [Serializable] private sealed class Marker { public int[] screenFootPx; }
        [Serializable] private sealed class Markers { public Marker reward, sanRestore, vendor, chest; }
        [Serializable] private sealed class Door { public string to, from; public int[] screenEdgePx; }
        [Serializable] private sealed class Room { public int[] canvasPx; public float artScale; public Markers markers; public Door[] doors; }

        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            _editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            _keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            yield return null;
            _scene = SceneManager.GetActiveScene();
            _campaign = UnityEngine.Object.FindAnyObjectByType<DrownedPortCampaign>();
            _player = GameObject.Find("Player");
            Assert.That(_campaign, Is.Not.Null);
            Assert.That(_player, Is.Not.Null);
            _san = _player.GetComponent<SanState>();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            if (_scene.IsValid() && _scene.isLoaded)
            {
                var empty = SceneManager.CreateScene("Week3 Test Cleanup");
                SceneManager.SetActiveScene(empty);
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
            Time.timeScale = 1;
        }

        private IEnumerator Press(Key key)
        {
            yield return PresentationFlowTestSupport.WaitForSettled();
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
            yield return null;
            yield return PresentationFlowTestSupport.WaitForSettled();
        }

        private int TotalClaims() => _campaign.Blessings.Owned.Sum(card => _campaign.Blessings.SelectionCount(card.Id));

        private IEnumerator ClaimPending()
        {
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            var offer = _campaign.Blessings.PendingOffer;
            Assert.That(offer, Is.Not.Null);
            var san = _san.Current;
            var claims = TotalClaims();
            yield return Press(Key.Digit1);
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(offer), "Numeric keys browse without accepting a reward.");
            Assert.That(_campaign.BlessingChoiceOpen, Is.True);
            Assert.That(TotalClaims(), Is.EqualTo(claims));
            Assert.That(_san.Current, Is.EqualTo(san));
            yield return Press(Key.Enter);
            yield return BlessingFlowTestSupport.FinishAcceptance(_campaign);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.RoomCleared, Is.True);
            var recovery = _campaign.CurrentRoom == "elite" ? 5 : 0;
            Assert.That(_san.Current, Is.EqualTo(Math.Min(_san.Maximum, Math.Max(0, san - offer.Candidates[0].SelectionSanCost) + recovery)));
            Assert.That(_campaign.TryChooseBlessing(0), Is.False);
        }

        private IEnumerator InteractAtReward()
        {
#if UNITY_EDITOR
            var asset = _campaign.CurrentRoomMetadata;
            var room = JsonUtility.FromJson<Room>(asset.text);
            var marker = _campaign.CurrentRoom switch
            {
                "rest" => room.markers.sanRestore, "shop" => room.markers.vendor,
                "treasure" => room.markers.chest, _ => room.markers.reward
            };
            var scale = room.artScale > 0 ? room.artScale : 1f;
            _player.transform.position = new Vector2((marker.screenFootPx[0] - room.canvasPx[0] * .5f) * scale / 16f,
                (room.canvasPx[1] * .5f - marker.screenFootPx[1]) * scale / 16f);
            _player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
#endif
            yield return Press(Key.E);
            if (_campaign.RoomSupplyOpen)
                Assert.That(_campaign.TryChooseSupply(_campaign.CanChooseSupply("bandage") ? "bandage" : "leave"), Is.True);
        }

        private IEnumerator InteractAtExit()
        {
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
#if UNITY_EDITOR
            var asset = _campaign.CurrentRoomMetadata;
            var room = JsonUtility.FromJson<Room>(asset.text);
            var door = room.doors.FirstOrDefault(entry => !string.IsNullOrEmpty(entry.to)) ??
                room.doors.First(entry => !string.IsNullOrEmpty(entry.from));
            var scale = room.artScale > 0 ? room.artScale : 1f;
            _player.transform.position = new Vector2((door.screenEdgePx[0] - room.canvasPx[0] * .5f) * scale / 16f,
                (room.canvasPx[1] * .5f - door.screenEdgePx[1]) * scale / 16f);
            _player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
#endif
            yield return Press(Key.E);
            Assert.That(_campaign.RoomChoiceOpen, Is.True,
                $"Seed {_campaign.Graph.Seed}, {_campaign.CurrentNodeId}: a cleared room must expose navigation at its door.");
        }

        [UnityTest]
        public IEnumerator TreasureDoorOnlyAdvancesAndRepeatedInteractionCannotRepeatReward()
        {
            foreach (var seed in new[] { -1, 5, 10, 19 })
            {
                _campaign.StartSeededRun(seed);
                yield return ClaimPending();
                yield return InteractAtExit();
                var combatId = _campaign.Graph.MainPath[0];
                var treasureId = _campaign.Graph.MainPath[1];
                Assert.That(_campaign.Graph.GetNode(treasureId).Kind, Is.EqualTo(RoomKind.Treasure));
                Assert.That(_campaign.TryTravelTo(combatId), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                _campaign.DebugDefeatEncounter();
                yield return null;
                yield return ClaimPending();
                yield return InteractAtExit();
                Assert.That(_campaign.TryTravelTo(treasureId), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                yield return null;

                _campaign.PlayerHealth.Initialize(100);
                _campaign.PlayerHealth.ApplyDamage(40);
                var before = _campaign.PlayerHealth.Current;
                yield return InteractAtReward();
                Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(before + 6));
                Assert.That(_campaign.RoomCleared, Is.True);
                Assert.That(_campaign.ClearedNormalRooms, Is.EqualTo(2));
                var after = _campaign.PlayerHealth.Current;
                var claims = TotalClaims();
                var san = _san.Current;
                yield return InteractAtReward();
                Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(after), "A completed chest cannot heal again.");
                Assert.That(TotalClaims(), Is.EqualTo(claims));
                Assert.That(_san.Current, Is.EqualTo(san));
                Assert.That(_campaign.ClearedNormalRooms, Is.EqualTo(2));
                yield return InteractAtExit();
                Assert.That(_campaign.RoomChoices, Does.Contain(_campaign.Graph.MainPath[2]));
                Assert.That(_campaign.RoomChoices, Does.Not.Contain(combatId));
                Assert.That(_campaign.TryTravelTo(combatId), Is.False);
                Assert.That(_campaign.TryTravelTo(RoomGraph.EntranceId), Is.False);
                Assert.That(_campaign.CurrentNodeId, Is.EqualTo(treasureId));
                yield return Press(Key.Digit1);
                Assert.That(_campaign.CurrentNodeId, Is.EqualTo(_campaign.Graph.MainPath[2]));
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator EntranceAndCombatAwardOnceAndPreviousRoomsCannotBeSelected()
        {
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(RoomGraph.EntranceId));
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.RoomCleared, Is.False);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.False);
            yield return ClaimPending();
            Assert.That(_campaign.ClearedNormalRooms, Is.Zero);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            var combatId = _campaign.Graph.MainPath[0];
            Assert.That(_campaign.TryTravelTo(combatId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_campaign.OpenBlessingReward(), Is.False, "Cannot claim before fighting.");
            _campaign.DebugDefeatEncounter();
            yield return null;
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            yield return BlessingFlowTestSupport.ShowCandidates(_campaign);
            var offer = _campaign.Blessings.PendingOffer;
            Assert.That(offer.RewardId, Is.EqualTo(combatId));
            var san = _san.Current;
            yield return Press(Key.Escape);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.RoomCleared, Is.False);
            Assert.That(_san.Current, Is.EqualTo(san));
            _player.transform.position = _campaign.RoomInteractionPosition;
            _player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            yield return Press(Key.E);
            Assert.That(_campaign.Blessings.PendingOffer, Is.SameAs(offer));
            yield return ClaimPending();
            Assert.That(TotalClaims(), Is.EqualTo(2));
            var after = _san.Current;
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.RoomChoices, Does.Not.Contain(RoomGraph.EntranceId));
            Assert.That(_campaign.TryTravelTo(RoomGraph.EntranceId), Is.False);
            Assert.That(_campaign.TryTravelTo(combatId), Is.False);
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.CurrentNodeId, Is.EqualTo(combatId));
            Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
            Assert.That(_campaign.RoomCleared, Is.True);
            Assert.That(_campaign.OpenBlessingReward(), Is.False);
            Assert.That(TotalClaims(), Is.EqualTo(2));
            Assert.That(_san.Current, Is.EqualTo(after));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MainRouteAndBossFinishWithOneRewardPerEncounter()
        {
            _campaign.StartSeededRun(20261005);
            yield return ClaimPending();
            var rewards = 1;
            var visited = new HashSet<string> { RoomGraph.EntranceId };
            foreach (var nodeId in _campaign.Graph.MainPath)
            {
                yield return EncounterFlowTestSupport.WaitForExit(_campaign);
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                var depth = _campaign.Graph.GetNode(_campaign.CurrentNodeId).Depth;
                Assert.That(_campaign.RoomChoices.All(id => _campaign.Graph.GetNode(id).Depth > depth), Is.True);
                foreach (var old in visited)
                {
                    Assert.That(_campaign.RoomChoices, Does.Not.Contain(old));
                    Assert.That(_campaign.TryTravelTo(old), Is.False);
                }
                Assert.That(_campaign.TryTravelTo(nodeId), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                Assert.That(visited.Add(nodeId), Is.True);
                yield return null;
                var kind = _campaign.Graph.GetNode(nodeId).Kind;
                if (kind == RoomKind.Combat || kind == RoomKind.Elite)
                {
                    _campaign.DebugDefeatEncounter();
                    yield return null;
                    yield return ClaimPending();
                    rewards++;
                }
                else if (kind == RoomKind.Blessing)
                {
                    yield return InteractAtReward();
                    yield return ClaimPending();
                    rewards++;
                }
                else
                {
                    yield return InteractAtReward();
                    Assert.That(_campaign.RoomCleared, Is.True);
                    Assert.That(_campaign.BlessingChoiceOpen, Is.False);
                }
                Assert.That(TotalClaims(), Is.EqualTo(rewards));
            }
            Assert.That(_campaign.ClearedNormalRooms, Is.EqualTo(_campaign.Graph.MainPath.Count));
            _san.Initialize(100, 100);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            _campaign.DebugDefeatEncounter();
            yield return null;
            Assert.That(_campaign.Victory, Is.False, "The boss reward must be claimed before victory.");
            yield return ClaimPending();
            Assert.That(_campaign.Victory, Is.True);
            Assert.That(TotalClaims(), Is.EqualTo(rewards + 1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ForwardBranchRejoinsWithoutOfferingTheSkippedSibling()
        {
            _campaign.StartSeededRun(20261005);
            yield return ClaimPending();
            var branch = _campaign.Graph.Nodes.Single(node => node.Id.StartsWith("branch-", StringComparison.Ordinal));
            var skipped = _campaign.Graph.MainPath[branch.Depth - 1];
            var route = _campaign.Graph.MainPath.Take(branch.Depth - 1).Concat(new[] { branch.Id })
                .Concat(_campaign.Graph.MainPath.Skip(branch.Depth)).ToArray();
            var visited = new HashSet<string> { RoomGraph.EntranceId };
            foreach (var id in route)
            {
                yield return EncounterFlowTestSupport.WaitForExit(_campaign);
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                var depth = _campaign.Graph.GetNode(_campaign.CurrentNodeId).Depth;
                Assert.That(_campaign.RoomChoices.All(next => _campaign.Graph.GetNode(next).Depth > depth), Is.True);
                foreach (var old in visited) Assert.That(_campaign.TryTravelTo(old), Is.False);
                if (_campaign.CurrentNodeId == branch.Id || depth > branch.Depth)
                    Assert.That(_campaign.RoomChoices, Does.Not.Contain(skipped));
                Assert.That(_campaign.TryTravelTo(id), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                Assert.That(visited.Add(id), Is.True);
                yield return null;
                var kind = _campaign.Graph.GetNode(id).Kind;
                if (kind == RoomKind.Combat || kind == RoomKind.Elite)
                {
                    _campaign.DebugDefeatEncounter();
                    yield return null;
                    yield return ClaimPending();
                }
                else
                {
                    yield return InteractAtReward();
                    if (kind == RoomKind.Blessing) yield return ClaimPending();
                }
                Assert.That(_campaign.RoomCleared, Is.True);
            }
            Assert.That(visited, Does.Contain(branch.Id));
            Assert.That(visited, Does.Not.Contain(skipped));
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.RoomChoices, Is.EqualTo(new[] { RoomGraph.BossId }));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Boss39And40SnapshotsRestRecoveryAndOneTimeFallbackUseRealCampaign()
        {
            _campaign.DebugPrepareBossBoundary(39);
            Assert.That(_campaign.BossChoiceVisible, Is.False);
            Assert.That(_san.Current, Is.EqualTo(39));
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.False);
            _san.ChangeBy(1, SanChangeReason.Recovery);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.False, "Repeated UI-open calls must keep the snapshot.");
            yield return Press(Key.Escape);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            _san.ChangeBy(-1, SanChangeReason.Environment);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            yield return Press(Key.Escape);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.False);
            var restId = _campaign.Graph.MainPath[3];
            Assert.That(_campaign.TryTravelTo(restId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            yield return InteractAtReward();
            Assert.That(_san.Current, Is.EqualTo(69));
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            yield return Press(Key.Escape);
            _san.Initialize(100, 39);
            var recoveries = 0;
            _san.SanChanged += change => { if (change.Source == SanSource.FallbackRecovery) recoveries++; };
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_san.Current, Is.EqualTo(39), "Opening the menu reserves recovery without consuming it.");
            Assert.That(_campaign.BossChoiceVisible, Is.True);
            _san.ChangeBy(-1, SanChangeReason.Environment);
            yield return Press(Key.Escape);
            yield return EncounterFlowTestSupport.WaitForExit(_campaign);
            Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
            Assert.That(_san.Current, Is.EqualTo(38));
            Assert.That(recoveries, Is.Zero);
            Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
            yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            Assert.That(_san.Current, Is.EqualTo(40));
            Assert.That(recoveries, Is.EqualTo(1));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DeathAndRestartRestoreSameSeedFreshRewardsAndLivePlayer()
        {
            var runNotifications = 0;
            _campaign.RunStarted += () =>
            {
                runNotifications++;
                Assert.That(_campaign.PreparedBlessingReward, Is.Not.Null, "The replacement service prepares the initial world reward.");
                Assert.That(_campaign.Blessings.PendingOffer, Is.Null);
            };
            _campaign.StartSeededRun(-123);
            var firstIds = _campaign.PreparedBlessingReward.Candidates.Select(card => card.Id).ToArray();
            _player.GetComponent<Health>().ApplyDamage(int.MaxValue);
            yield return Press(Key.R);
            Assert.That(_campaign.Graph.Seed, Is.EqualTo(-123));
            Assert.That(_player.GetComponent<Health>().IsDead, Is.False);
            Assert.That(_san.Current, Is.EqualTo(100));
            Assert.That(_campaign.ClearedNormalRooms, Is.Zero);
            Assert.That(runNotifications, Is.EqualTo(2));
            Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            Assert.That(_campaign.BlessingRewardReady, Is.True);
            CollectionAssert.AreEqual(firstIds, _campaign.PreparedBlessingReward.Candidates.Select(card => card.Id));
            Assert.That(_player.GetComponent<PlayerAttack>().IsAttacking, Is.False);
            yield return ClaimPending();
            Assert.That(_player.GetComponent<PrototypeInput>().GameplayActive, Is.True);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
