using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Whisper.Core;
using Whisper.Enemy;
using Whisper.Levels;
using Whisper.Player;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    /// <summary>Exercises the registered campaign artwork, rather than the art preview scenes.</summary>
    public sealed class RoomExpansionGameplayPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/DrownedPortL01_25D/Playable.unity";
        private static readonly string[] NewArtworkIds =
        {
            "combat_01_drydock", "combat_02_chain_foundry", "combat_03_quarantine_market",
            "combat_04_tide_archive", "combat_05_broken_observatory", "blessing_01_sealed_sanctuary",
            "elite_01_bell_chapel", "rest_01_lamplit_basin", "shop_01_manifest_exchange",
            "treasure_01_sealed_reliquary", "boss_01_drowned_cathedral"
        };
        private static readonly MethodInfo EnterRoom = typeof(DrownedPortCampaign).GetMethod("EnterRoom", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo RewardInteraction = typeof(DrownedPortCampaign).GetMethod("TryRewardInteraction", BindingFlags.Instance | BindingFlags.NonPublic);

        [Serializable] private sealed class Marker { public int[] screenFootPx; }
        [Serializable] private sealed class Markers
        {
            public Marker player, arrival, reward, sanRestore, vendor, chest, elite, bishop;
            public Marker[] enemies;
        }
        [Serializable] private sealed class Door { public string to, from; public int[] screenEdgePx; }
        [Serializable] private sealed class Obstacle { public string name; public Vector2[] points; }
        [Serializable] private sealed class Room
        {
            public string id, type;
            public int[] canvasPx;
            public float artScale;
            public Markers markers;
            public Door[] doors;
            public Vector2[] walkablePolygonPx;
            public Obstacle[] obstaclePolygonsPx;
        }

        private DrownedPortCampaign _campaign;
        private GameObject _player, _fixture;
        private Scene _scene;
        private Keyboard _keyboard;
        private InputSettings.BackgroundBehavior _background;
        private bool _hadAmbiencePreference;
        private float _ambiencePreference;
#if UNITY_EDITOR
        private InputSettings.EditorInputBehaviorInPlayMode _editorInput;
#endif

        [UnitySetUp]
        public IEnumerator Setup()
        {
            Time.timeScale = 1;
            _hadAmbiencePreference = PlayerPrefs.HasKey(PresentationSettings.Prefix + "Ambience");
            _ambiencePreference = PlayerPrefs.GetFloat(PresentationSettings.Prefix + "Ambience");
            PresentationSettings.SetAmbienceVolume(.7f);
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
            Assert.That(_campaign.enabled, Is.True, "The registered playable scene must initialize all room references.");
            Assert.That(_player, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Time.timeScale = 1;
            if (_fixture != null) UnityEngine.Object.Destroy(_fixture);
            if (_scene.IsValid() && _scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Room expansion cleanup"));
                yield return SceneManager.UnloadSceneAsync(_scene);
            }
            if (_keyboard != null) InputSystem.RemoveDevice(_keyboard);
            if (_hadAmbiencePreference) PlayerPrefs.SetFloat(PresentationSettings.Prefix + "Ambience", _ambiencePreference);
            else PlayerPrefs.DeleteKey(PresentationSettings.Prefix + "Ambience");
            PresentationSettings.Apply();
            InputSystem.settings.backgroundBehavior = _background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = _editorInput;
#endif
            Time.timeScale = 1;
        }

        [UnityTest]
        public IEnumerator EveryNewArtworkHasLiveCollisionReachableContentAndOneSettlement()
        {
            // Use genuine generated nodes and the real room-entry implementation. The private
            // entry call isolates geometry coverage from the optional early-Boss choice.
            var examples = FindArtworkExamples();

            foreach (var artwork in NewArtworkIds)
            {
                var example = examples[artwork];
                _campaign.StartSeededRun(example.Key);
                EnterRoom.Invoke(_campaign, new object[] { example.Value });
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                yield return null;
                Assert.That(_campaign.CurrentArtworkId, Is.EqualTo(artwork));
                var room = ReadRoom();
                Assert.That(_campaign.CurrentRoom, Is.EqualTo(room.type), artwork);
                Assert.That(_campaign.CurrentRoomObject, Is.Not.Null, artwork);
                var nav = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
                Assert.That(nav, Is.Not.Null, artwork + " must install gameplay navigation.");
                var solids = _campaign.CurrentRoomObject.GetComponentsInChildren<Collider2D>()
                    .Where(collider => !collider.isTrigger).ToArray();
                Assert.That(solids.OfType<EdgeCollider2D>().Count(), Is.EqualTo(1), artwork);
                var hardwareFootprints = artwork == ChapelPipeNetwork.RoomId ? 1 : 0;
                Assert.That(solids.OfType<PolygonCollider2D>().Count(),
                    Is.EqualTo((room.obstaclePolygonsPx?.Length ?? 0) + hardwareFootprints), artwork);
                if (hardwareFootprints > 0)
                    Assert.That(solids.Count(collider => collider.name == "钟座石基碰撞"), Is.EqualTo(1));

                var arrival = ToWorld(room, (room.markers.player ?? room.markers.arrival).screenFootPx);
                var playerRadius = Radius(_player.GetComponent<CircleCollider2D>());
                Assert.That(Vector2.Distance(_player.transform.position, arrival), Is.LessThan(.08f), artwork);
                Assert.That(nav.IsWalkable(arrival, playerRadius), Is.True, artwork + " player arrival");
                var exits = room.doors.Where(door => !string.IsNullOrEmpty(door.to)).ToArray();
                if (exits.Length == 0) exits = room.doors.Where(door => !string.IsNullOrEmpty(door.from)).ToArray();
                foreach (var door in exits)
                    AssertClearPath(room, nav, arrival, ToWorld(room, door.screenEdgePx), playerRadius, artwork + " exit");
                Assert.That(exits.Length, Is.GreaterThan(0), artwork + " must expose a doorway for forward navigation.");

                var interaction = InteractionMarker(room);
                if (interaction != null)
                    AssertClearPath(room, nav, arrival, ToWorld(room, interaction.screenFootPx), playerRadius, artwork + " interaction");
                var enemies = _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>()
                    .Where(enemy => !enemy.GetComponent<Health>().IsDead).ToArray();
                if (room.type == "combat" || room.type == "elite" || room.type == "boss")
                {
                    var plan = EncounterPlan.Create(_campaign.RunSeed, _campaign.Graph.GetNode(_campaign.CurrentNodeId));
                    Assert.That(enemies.Length, Is.EqualTo(plan.Waves[0]), artwork + " must spawn its seeded opening wave");
                    Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(enemies.Length), artwork);
                    foreach (var enemy in enemies)
                    {
                        var radius = Radius(enemy.GetComponent<CircleCollider2D>());
                        Assert.That(nav.IsWalkable(enemy.transform.position, radius), Is.True, artwork + " enemy spawn");
                        AssertClearPath(room, nav, enemy.transform.position, arrival, radius, artwork + " pursuit");
                    }
                }
                else Assert.That(_campaign.ActiveEnemyCount, Is.Zero, artwork);

                if (interaction != null && room.type != "blessing")
                {
                    _campaign.PlayerHealth.Initialize(100);
                    _campaign.PlayerHealth.ApplyDamage(40);
                    if (room.type == "rest") _campaign.PlayerSan.Initialize(100, 20);
                }
                yield return SettleCurrentRoom(true);
                // Encounters settle before walking so live enemies cannot push the probe.
                // Service rooms walk from their actual arrival before the E interaction.
                if (artwork == "combat_03_quarantine_market")
                {
                    // The enemy grid deliberately adds clearance and is coarser than
                    // this optional player aisle. Exercise its authored safe centreline
                    // with the real body instead of using enemy A* as a player motor.
                    foreach (var point in new[] { new Vector2(294, 314), new Vector2(97, 253),
                        new Vector2(98, 202), new Vector2(107, 196), new Vector2(131, 187), new Vector2(170, 189) })
                        yield return WalkPlayerSegment(ToWorld(room, point), artwork + " left narrow passage");
                    // Return by the same narrow aisle before using the broad main route.
                    foreach (var point in new[] { new Vector2(131, 187), new Vector2(107, 196),
                        new Vector2(98, 202), new Vector2(97, 253), new Vector2(294, 314) })
                        yield return WalkPlayerSegment(ToWorld(room, point), artwork + " left narrow passage return");
                }
                if (interaction == null && room.markers.reward?.screenFootPx != null)
                    yield return WalkPlayerTo(ToWorld(room, room.markers.reward.screenFootPx), artwork + " reward");
                Assert.That(_campaign.RoomCleared, Is.True, artwork);
                if (room.type == "rest")
                {
                    Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(68), artwork + " rest healing");
                    Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(50), artwork + " rest San recovery");
                }
                if (room.type == "shop") Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(60), artwork + " visiting without coins grants no free medicine");
                if (room.type == "treasure") Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(66), artwork + " treasure interaction");
                var health = _campaign.PlayerHealth.Current;
                var san = _campaign.PlayerSan.Current;
                var claims = Claims();
                var cleared = _campaign.ClearedNormalRooms;
                Assert.That(_campaign.OpenBlessingReward(), Is.False, artwork + " reward cannot reopen after settlement.");
                if (interaction != null)
                {
                    Assert.That(Vector2.Distance(_player.GetComponent<Rigidbody2D>().position,
                        ToWorld(room, interaction.screenFootPx)), Is.LessThan(.06f), artwork + " remains at its real interaction point");
                    Assert.That((bool)RewardInteraction.Invoke(_campaign, null), Is.False, artwork + " completed interaction must be rejected.");
                }
                Assert.That(_campaign.PlayerHealth.Current, Is.EqualTo(health), artwork + " repeated interaction");
                Assert.That(_campaign.PlayerSan.Current, Is.EqualTo(san), artwork + " repeated interaction");
                Assert.That(Claims(), Is.EqualTo(claims), artwork + " repeated reward");
                Assert.That(_campaign.ClearedNormalRooms, Is.EqualTo(cleared), artwork + " repeated settlement");
                Assert.That(_campaign.Victory, Is.EqualTo(room.type == "boss"), artwork);

                if (room.type == "boss")
                {
                    Assert.That(_campaign.Narrative, Is.Null, "This fixture covers the immediate-run mode.");
                    Assert.That(_campaign.BeginPostVictoryInvestigation(), Is.True);
                    yield return PresentationFlowTestSupport.WaitForSettled();
                    var mechanism = _campaign.CurrentRoomObject.GetComponent<ChapelPipeNetwork>().Mechanism;
                    _player.transform.position = mechanism.transform.position;
                    _player.GetComponent<Rigidbody2D>().position = mechanism.transform.position;
                    yield return null; yield return null;
                    Assert.That(mechanism.PipeSource.isPlaying, Is.True, "Pipe audio also works without the narrative bridge.");
                    Assert.That(mechanism.PipeSource.volume, Is.GreaterThan(0));
                }

                foreach (var door in exits)
                    yield return WalkPlayerTo(ToWorld(room, door.screenEdgePx), artwork + " exit");
                if (room.type != "boss")
                {
                    var oldNode = _campaign.CurrentNodeId;
                    var depth = _campaign.Graph.GetNode(oldNode).Depth;
                    yield return Press(Key.E);
                    Assert.That(_campaign.RoomChoiceOpen, Is.True, artwork + " physical door must react to E");
                    Assert.That(_campaign.RoomChoices, Is.Not.Empty, artwork + " must offer a successor");
                    Assert.That(_campaign.RoomChoices, Does.Not.Contain(oldNode));
                    Assert.That(_campaign.RoomChoices, Does.Not.Contain(RoomGraph.EntranceId));
                    Assert.That(_campaign.RoomChoices.All(id => _campaign.Graph.GetNode(id).Depth > depth), Is.True, artwork);
                    var expected = _campaign.RoomChoices[0];
                    yield return Press(Key.Digit1);
                    Assert.That(_campaign.CurrentNodeId, Is.EqualTo(expected), artwork + " digit 1 must travel exactly once");
                    Assert.That(_campaign.RoomChoiceOpen, Is.False, artwork);
                    Assert.That(_campaign.TryTravelTo(oldNode), Is.False, artwork + " cannot return to the completed room");
                    Assert.That(_campaign.TryTravelTo(RoomGraph.EntranceId), Is.False, artwork + " cannot return to the entrance");
                }
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator MainAndAlternativeRoutesCompleteSixToEightRoomsWithoutReturning()
        {
            foreach (var seed in new[] { 0, -123, 20261005 })
            foreach (var useBranch in new[] { false, true })
            {
                _campaign.StartSeededRun(seed);
                ClaimPending();
                var graph = _campaign.Graph;
                Assert.That(graph.MainPath.Count, Is.InRange(6, 8));
                var route = graph.MainPath.ToArray();
                if (useBranch)
                {
                    var branch = graph.Nodes.Single(node => node.Id.StartsWith("branch-", StringComparison.Ordinal));
                    route[branch.Depth - 1] = branch.Id;
                }
                var visited = new HashSet<string> { RoomGraph.EntranceId };
                foreach (var next in route)
                {
                    yield return EncounterFlowTestSupport.WaitForExit(_campaign);
                    Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                    foreach (var old in visited)
                    {
                        Assert.That(_campaign.RoomChoices, Does.Not.Contain(old));
                        Assert.That(_campaign.TryTravelTo(old), Is.False);
                    }
                    Assert.That(_campaign.TryTravelTo(next), Is.True, "seed " + seed + " next " + next);
                    yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                    Assert.That(visited.Add(next), Is.True);
                    Assert.That(_campaign.CurrentArtworkId, Is.EqualTo(CampaignRoomCatalog.ResolveArtworkId(graph, graph.GetNode(next))));
                    yield return SettleCurrentRoom();
                    Assert.That(_campaign.RoomCleared, Is.True);
                    Assert.That(_campaign.Victory, Is.False, "The normal route must continue until the player chooses the Boss.");
                }
                Assert.That(_campaign.ClearedNormalRooms, Is.EqualTo(route.Length));
                _campaign.PlayerSan.Initialize(100, 100);
                yield return EncounterFlowTestSupport.WaitForExit(_campaign);
                Assert.That(_campaign.TryOpenRoomChoice(), Is.True);
                Assert.That(_campaign.RoomChoices, Is.EqualTo(new[] { RoomGraph.BossId }));
                Assert.That(_campaign.TryTravelTo(RoomGraph.BossId), Is.True);
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                yield return SettleCurrentRoom();
                Assert.That(_campaign.Victory, Is.True, "seed " + seed + " branch " + useBranch);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RigidbodyEnemyRoundsAnObstacleInsteadOfStickingToItsFront()
        {
            _campaign.gameObject.SetActive(false);
            Time.timeScale = 4;
            _fixture = new GameObject("Navigation pursuit fixture");
            var origin = new Vector2(1000, 1000);
            _fixture.transform.position = origin;
            var outer = new[] { new Vector2(-8, -5), new Vector2(8, -5), new Vector2(8, 5), new Vector2(-8, 5) };
            var obstaclePoints = new[] { new Vector2(-1, -2), new Vector2(1, -2), new Vector2(1, 2), new Vector2(-1, 2) };
            var nav = _fixture.AddComponent<RoomNavigation2D>();
            nav.Configure(outer.Select(point => point + origin).ToArray(),
                new[] { obstaclePoints.Select(point => point + origin).ToArray() });
            var wall = _fixture.AddComponent<BoxCollider2D>();
            wall.size = new Vector2(2, 4);
            var boundary = _fixture.AddComponent<EdgeCollider2D>();
            boundary.points = outer.Concat(new[] { outer[0] }).ToArray();
            var target = new GameObject("Pursuit target");
            target.transform.SetParent(_fixture.transform, false);
            target.transform.localPosition = new Vector3(5, 0, 0);
            var targetHealth = target.AddComponent<Health>();
            var actor = new GameObject("Rigidbody pursuit actor");
            actor.SetActive(false);
            actor.transform.SetParent(_fixture.transform, false);
            actor.transform.localPosition = new Vector3(-5, 0, 0);
            actor.AddComponent<Health>();
            var body = actor.AddComponent<Rigidbody2D>();
            body.gravityScale = 0;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var circle = actor.AddComponent<CircleCollider2D>();
            circle.radius = .42f;
            var chaser = actor.AddComponent<EnemyChaser>();
            SetField(chaser, "target", target.transform);
            SetField(chaser, "targetHealth", targetHealth);
            SetField(chaser, "moveSpeed", 4f);
            actor.SetActive(true);
            Physics2D.SyncTransforms();
            Assert.That(nav.HasLineOfSight(body.position, target.transform.position, circle.radius), Is.False);
            // PhysX can leave a shallow contact penetration after knockback. Pursuit must
            // recover from that real contact instead of permanently rejecting its own start.
            body.position = origin + new Vector2(-1.415f, 0);
            Physics2D.SyncTransforms();
            chaser.ReceiveImpact(Vector2.right, 3f, .12f);
            for (var contactStep = 0; contactStep < 10; contactStep++) yield return new WaitForFixedUpdate();
            Assert.That(body.position.x, Is.LessThan(origin.x - 1f), "Knockback must remain on the physical near side of the wall.");
            var maxDetour = 0f;
            for (var step = 0; step < 500 && Vector2.Distance(body.position, target.transform.position) > .85f; step++)
            {
                yield return new WaitForFixedUpdate();
                maxDetour = Mathf.Max(maxDetour, Mathf.Abs(body.position.y - origin.y));
                Assert.That(circle.Distance(wall).distance, Is.GreaterThanOrEqualTo(-.015f), "The actor must go around the physical wall.");
            }
            Assert.That(maxDetour, Is.GreaterThan(2.35f), "The body must clear a wall endpoint with its full radius.");
            Assert.That(Vector2.Distance(body.position, target.transform.position), Is.LessThanOrEqualTo(.85f),
                "Straight-line pursuit stalls at the wall; a live Rigidbody must complete the detour.");
            Time.timeScale = 1;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DrydockUpperAndLowerBridgesCarryTheRealPlayerBodyInBothDirections()
        {
            var example = FindArtworkExamples()["combat_01_drydock"];
            _campaign.StartSeededRun(example.Key);
            EnterRoom.Invoke(_campaign, new object[] { example.Value });
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            yield return null;
            yield return SettleCurrentRoom();
            var room = ReadRoom();
            // Each route forces the body through its own deck, rather than allowing
            // A* to satisfy a left/right crossing by detouring around the other bridge.
            var upper = new[] { new Vector2(180, 139), new Vector2(190, 139),
                new Vector2(200, 137), new Vector2(220, 137), new Vector2(240, 143),
                new Vector2(260, 151), new Vector2(280, 158), new Vector2(300, 166),
                new Vector2(320, 173), new Vector2(340, 179), new Vector2(360, 181) };
            var lower = new[] { new Vector2(200, 255), new Vector2(220, 255),
                new Vector2(260, 236), new Vector2(300, 220), new Vector2(340, 220) };
            foreach (var route in new[] { upper, lower })
            {
                var label = ReferenceEquals(route, upper) ? "upper bridge" : "lower bridge";
                // Place the body at a clear bank for this isolated crossing. The
                // 11-room test separately walks from each genuine arrival to its exit.
                _player.GetComponent<Rigidbody2D>().position = ToWorld(room, route[0]);
                _player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                Physics2D.SyncTransforms();
                yield return null;
                for (var i = 1; i < route.Length; i++)
                    yield return WalkPlayerSegment(ToWorld(room, route[i]), label + " outward");
                for (var i = route.Length - 2; i >= 0; i--)
                    yield return WalkPlayerSegment(ToWorld(room, route[i]), label + " return");
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DrydockCargoSortsAndOccludesTheActualPlayerSilhouetteOpaquely()
        {
            var example = FindArtworkExamples()["combat_01_drydock"];
            _campaign.StartSeededRun(example.Key);
            EnterRoom.Invoke(_campaign, new object[] { example.Value });
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
            yield return null;
            yield return SettleCurrentRoom();
            var room = ReadRoom();
            var part = _campaign.CurrentRoomObject.transform.Find("back_cargo");
            Assert.That(part, Is.Not.Null);
            var renderer = part.GetComponent<SpriteRenderer>();
            var occluder = part.GetComponent<EntranceLayerOccluder>();
            var fade = part.GetComponent<ForegroundOccluder2D>();
            var group = _player.GetComponent<SortingGroup>();
            Assert.That(occluder, Is.Not.Null);
            Assert.That(fade, Is.Not.Null);
            Assert.That(group, Is.Not.Null);
            var nav = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
            var circle = _player.GetComponent<CircleCollider2D>();
            var body = _player.GetComponent<Rigidbody2D>();
            var controller = _player.GetComponent<PlayerController>();
            var wasEnabled = controller.enabled;
            controller.enabled = false;
            try
            {
                // Search the cargo's accessible northwest edge; its rear centre
                // meets the outer wall and cannot fit the player's full body.
                // The actual imported
                // hero sprite and cargo alpha decide coverage; no synthetic silhouette.
                var foundCoverage = false;
                for (var y = 150; y <= 164 && !foundCoverage; y += 2)
                for (var x = 466; x <= 500 && !foundCoverage; x += 2)
                {
                    var point = ToWorld(room, new Vector2(x, y));
                    if (!nav.IsWalkable(point, Radius(circle))) continue;
                    body.position = point;
                    body.linearVelocity = Vector2.zero;
                    Physics2D.SyncTransforms();
                    yield return new WaitForFixedUpdate();
                    yield return new WaitForFixedUpdate();
                    yield return null;
                    yield return null;
                    if (!occluder.CoversPlayer()) continue;
                    Assert.That(group.sortingOrder, Is.LessThan(renderer.sortingOrder), "Cargo must draw in front of a player behind its foot line.");
                    Assert.That(fade.IsOccluded, Is.True);
                    Assert.That(renderer.color.a, Is.EqualTo(1), "Cargo stays opaque while it draws in front of the player.");
                    foundCoverage = true;
                }
                Assert.That(foundCoverage, Is.True, "The real player must be able to stand on the cargo's clear back edge and trigger silhouette occlusion.");
                var front = ToWorld(room, new Vector2(529, 213));
                Assert.That(nav.IsWalkable(front, Radius(circle)), Is.True);
                body.position = front;
                body.linearVelocity = Vector2.zero;
                Physics2D.SyncTransforms();
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                yield return null;
                yield return null;
                Assert.That(group.sortingOrder, Is.GreaterThan(renderer.sortingOrder), "The player must draw in front of the same cargo after crossing its foot line.");
                Assert.That(fade.IsOccluded, Is.False);
                yield return new WaitForSeconds(.2f);
                Assert.That(renderer.color.a, Is.EqualTo(1).Within(.001f));
            }
            finally { controller.enabled = wasEnabled; }
            LogAssert.NoUnexpectedReceived();
        }

        private static Dictionary<string, KeyValuePair<int, string>> FindArtworkExamples()
        {
            var examples = new Dictionary<string, KeyValuePair<int, string>>();
            for (var seed = 0; seed < 512 && examples.Count < NewArtworkIds.Length; seed++)
            {
                var graph = RoomGraphGenerator.Generate(seed);
                foreach (var node in graph.Nodes)
                {
                    var artwork = CampaignRoomCatalog.ResolveArtworkId(graph, node);
                    // Non-Boss samples need an ordinary successor so the physical-door
                    // test does not depend on bypassing the three-room Boss entry policy.
                    var canAdvance = node.Kind == RoomKind.Boss || node.Neighbors.Any(id =>
                        graph.GetNode(id).Kind != RoomKind.Boss && graph.GetNode(id).Depth > node.Depth);
                    if (canAdvance && Array.IndexOf(NewArtworkIds, artwork) >= 0 && !examples.ContainsKey(artwork))
                        examples.Add(artwork, new KeyValuePair<int, string>(seed, node.Id));
                }
            }
            CollectionAssert.AreEquivalent(NewArtworkIds, examples.Keys,
                "Every delivered artwork must be reachable through the seeded campaign catalog.");
            return examples;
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

        private IEnumerator WalkPlayerTo(Vector2 target, string reason)
        {
            var nav = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
            var circle = _player.GetComponent<CircleCollider2D>();
            var path = new List<Vector2>();
            Assert.That(nav.TryFindPath(_player.GetComponent<Rigidbody2D>().position, target, Radius(circle), path), Is.True, reason);
            Assert.That(path, Is.Not.Empty, reason);
            foreach (var point in path) yield return WalkPlayerSegment(point, reason);
            Assert.That(Vector2.Distance(_player.GetComponent<Rigidbody2D>().position, target), Is.LessThan(.06f), reason + " physically reaches destination");
        }

        private IEnumerator WalkPlayerSegment(Vector2 target, string reason)
        {
            var body = _player.GetComponent<Rigidbody2D>();
            var circle = _player.GetComponent<CircleCollider2D>();
            var controller = _player.GetComponent<PlayerController>();
            var nav = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
            var solids = _campaign.CurrentRoomObject.GetComponentsInChildren<Collider2D>()
                .Where(collider => !collider.isTrigger && collider.enabled).ToArray();
            var radius = Radius(circle);
            var start = body.position;
            Assert.That(circle.offset.sqrMagnitude, Is.LessThan(.00001f), "Navigation paths use the player's actual centred foot collider.");
            Assert.That(nav.HasLineOfSight(start, target, radius), Is.True, reason + " full body must fit this segment");
            var wasEnabled = controller.enabled;
            var timeScale = Time.timeScale;
            controller.enabled = false; // The production motor must not overwrite MovePosition.
            Time.timeScale = 6;
            try
            {
                var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(start, target) / .075f));
                for (var i = 1; i <= steps; i++)
                {
                    var next = Vector2.Lerp(start, target, i / (float)steps);
                    body.linearVelocity = Vector2.zero;
                    body.MovePosition(next);
                    yield return new WaitForFixedUpdate();
                    Assert.That(Vector2.Distance(body.position, next), Is.LessThan(.035f),
                        reason + " live Rigidbody is blocked before its requested step " + i + "/" + steps +
                        "; actual=" + body.position + "; requested=" + next + "; scale=" + Time.timeScale +
                        "; contacts=" + string.Join(", ", solids.Select(solid => solid.name + ":" + circle.Distance(solid).distance)));
                    Assert.That(nav.IsWalkable(body.position, Mathf.Max(0, radius - .025f)), Is.True, reason + " body left the playable floor");
                    foreach (var solid in solids)
                    {
                        var separation = circle.Distance(solid);
                        Assert.That(separation.isValid, Is.True, reason + " collider distance");
                        Assert.That(separation.distance, Is.GreaterThanOrEqualTo(-.025f), reason + " body penetrated " + solid.name);
                    }
                }
                body.linearVelocity = Vector2.zero;
                Assert.That(Vector2.Distance(body.position, target), Is.LessThan(.035f), reason + " segment destination");
            }
            finally
            {
                body.linearVelocity = Vector2.zero;
                controller.enabled = wasEnabled;
                Time.timeScale = timeScale;
            }
        }

        private Room ReadRoom()
        {
            Assert.That(_campaign.CurrentRoomMetadata, Is.Not.Null);
            return JsonUtility.FromJson<Room>(_campaign.CurrentRoomMetadata.text);
        }

        private IEnumerator SettleCurrentRoom(bool physicalInteraction = false)
        {
            var room = ReadRoom();
            var kind = _campaign.Graph.GetNode(_campaign.CurrentNodeId).Kind;
            var claims = Claims();
            if (kind == RoomKind.Combat || kind == RoomKind.Elite || kind == RoomKind.Boss)
            {
                yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                Assert.That(_campaign.ActiveEnemyCount, Is.GreaterThan(0));
                Assert.That(_campaign.OpenBlessingReward(), Is.False, "A live encounter cannot be skipped.");
                if (kind != RoomKind.Boss)
                {
                    var firstWave = _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>()
                        .Select(enemy => enemy.GetComponent<Health>()).Where(health => !health.IsDead).ToArray();
                    foreach (var enemy in firstWave) enemy.ApplyDamage(int.MaxValue);
                    yield return null;
                    yield return EncounterFlowTestSupport.WaitForWave(_campaign);
                    Assert.That(_campaign.Wave, Is.EqualTo(2));
                    var plan = EncounterPlan.Create(_campaign.RunSeed, _campaign.Graph.GetNode(_campaign.CurrentNodeId));
                    Assert.That(_campaign.ActiveEnemyCount, Is.EqualTo(plan.Waves[1]), "The second wave must follow the seeded encounter.");
                    Assert.That(_campaign.BlessingChoiceOpen, Is.False);
                    var nav = _campaign.CurrentRoomObject.GetComponent<RoomNavigation2D>();
                    if (nav != null)
                    {
                        foreach (var enemy in _campaign.CurrentRoomObject.GetComponentsInChildren<EnemyChaser>())
                        {
                            var radius = Radius(enemy.GetComponent<CircleCollider2D>());
                            Assert.That(nav.IsWalkable(enemy.transform.position, radius), Is.True, room.id + " second-wave spawn");
                            AssertClearPath(room, nav, enemy.transform.position, _player.transform.position, radius, room.id + " second-wave pursuit");
                        }
                    }
                }
                _campaign.DebugDefeatEncounter();
                yield return null;
                Assert.That(_campaign.ActiveEnemyCount, Is.Zero);
                Assert.That(_campaign.Wave, Is.EqualTo(_campaign.TotalWaves));
                Assert.That(_campaign.RoomCleared, Is.False, "The reward still has to be claimed.");
                Assert.That(_campaign.BlessingRewardReady, Is.True);
                Assert.That(_campaign.BlessingChoiceOpen, Is.False);
            }
            else
            {
                var marker = InteractionMarker(room);
                Assert.That(marker?.screenFootPx, Is.Not.Null, room.id);
                if (physicalInteraction)
                {
                    yield return WalkPlayerTo(ToWorld(room, marker.screenFootPx), room.id + " interaction");
                    yield return Press(Key.E);
                    Assert.That(_campaign.RoomCleared || _campaign.BlessingChoiceOpen || _campaign.RoomSupplyOpen, Is.True, room.id + " E interaction");
                }
                else
                {
                    _player.transform.position = ToWorld(room, marker.screenFootPx);
                    _player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
                    Physics2D.SyncTransforms();
                    Assert.That((bool)RewardInteraction.Invoke(_campaign, null), Is.True, room.id);
                }
            }
            if (_campaign.RoomSupplyOpen)
                Assert.That(_campaign.TryChooseSupply(_campaign.CanChooseSupply("bandage") ? "bandage" : "leave"), Is.True);
            if (_campaign.BlessingChoiceOpen || _campaign.BlessingRewardReady)
            {
                ClaimPending();
                Assert.That(Claims(), Is.EqualTo(claims + 1));
            }
            Assert.That(_campaign.RoomCleared, Is.True, room.id);
            yield return null;
        }

        private void ClaimPending()
        {
            var offer = BlessingFlowTestSupport.OpenReward(_campaign);
            Assert.That(offer, Is.Not.Null);
            _campaign.PlayerSan.Initialize(100, 100);
            var index = Enumerable.Range(0, offer.Candidates.Count)
                .OrderBy(candidate => offer.Candidates[candidate].SelectionSanCost).First();
            Assert.That(_campaign.TryChooseBlessing(index), Is.True);
            Assert.That(_campaign.TryChooseBlessing(index), Is.False, "A claimed offer cannot be applied twice.");
        }

        private int Claims() => _campaign.Blessings.Owned.Sum(card => _campaign.Blessings.SelectionCount(card.Id));

        private static Marker InteractionMarker(Room room) => room.type switch
        {
            "blessing" => room.markers.reward, "rest" => room.markers.sanRestore,
            "shop" => room.markers.vendor, "treasure" => room.markers.chest, _ => null
        };

        private static float Radius(CircleCollider2D circle)
        {
            Assert.That(circle, Is.Not.Null);
            return circle.radius * Mathf.Max(Mathf.Abs(circle.transform.lossyScale.x), Mathf.Abs(circle.transform.lossyScale.y));
        }

        private static Vector2 ToWorld(Room room, int[] pixel) => ToWorld(room, new Vector2(pixel[0], pixel[1]));
        private static Vector2 ToWorld(Room room, Vector2 pixel)
        {
            var scale = room.artScale > 0 ? room.artScale : 1f;
            return new Vector2((pixel.x - room.canvasPx[0] * .5f) * scale / 16f,
                (room.canvasPx[1] * .5f - pixel.y) * scale / 16f);
        }

        private static void AssertClearPath(Room room, RoomNavigation2D nav, Vector2 from, Vector2 to, float radius, string reason)
        {
            var path = new List<Vector2>();
            Assert.That(nav.TryFindPath(from, to, radius, path), Is.True, reason);
            Assert.That(path, Is.Not.Empty, reason);
            Assert.That(Vector2.Distance(path[path.Count - 1], to), Is.LessThan(.06f), reason + " reaches destination");
            var outer = room.walkablePolygonPx.Select(pixel => ToWorld(room, pixel)).ToArray();
            var obstacles = (room.obstaclePolygonsPx ?? Array.Empty<Obstacle>())
                .Select(obstacle => obstacle.points.Select(pixel => ToWorld(room, pixel)).ToArray()).ToArray();
            var previous = from;
            foreach (var next in path)
            {
                Assert.That(nav.HasLineOfSight(previous, next, radius), Is.True, reason + " segment");
                var samples = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(previous, next) / .08f));
                for (var sample = 0; sample <= samples; sample++)
                {
                    var point = Vector2.Lerp(previous, next, sample / (float)samples);
                    Assert.That(Contains(outer, point), Is.True, reason + " leaves walkable floor");
                    Assert.That(EdgeDistance(outer, point), Is.GreaterThanOrEqualTo(radius - .025f), reason + " cuts the room boundary");
                    foreach (var polygon in obstacles)
                    {
                        Assert.That(Contains(polygon, point), Is.False, reason + " enters an obstacle");
                        Assert.That(EdgeDistance(polygon, point), Is.GreaterThanOrEqualTo(radius - .025f), reason + " cuts an obstacle corner");
                    }
                }
                previous = next;
            }
        }

        private static bool Contains(Vector2[] polygon, Vector2 point)
        {
            var inside = false;
            for (int i = 0, previous = polygon.Length - 1; i < polygon.Length; previous = i++)
            {
                var a = polygon[i];
                var b = polygon[previous];
                if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        private static float EdgeDistance(Vector2[] polygon, Vector2 point)
        {
            var result = float.PositiveInfinity;
            for (int i = 0, previous = polygon.Length - 1; i < polygon.Length; previous = i++)
            {
                var a = polygon[previous];
                var edge = polygon[i] - a;
                var t = edge.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(point - a, edge) / edge.sqrMagnitude) : 0;
                result = Mathf.Min(result, Vector2.Distance(point, a + edge * t));
            }
            return result;
        }

        private static void SetField(object instance, string name, object value) =>
            instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value);
    }
}
