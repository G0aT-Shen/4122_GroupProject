using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Whisper.Levels;

namespace Whisper.Tests.EditMode
{
    public sealed class RoomNavigation2DTests
    {
        private static Vector2[] Rectangle(float left, float bottom, float right, float top) => new[]
        {
            new Vector2(left, bottom), new Vector2(right, bottom),
            new Vector2(right, top), new Vector2(left, top)
        };

        private static void AssertSafePath(RoomPathfinder paths, Vector2 start, List<Vector2> path, float radius)
        {
            Assert.That(path, Is.Not.Empty);
            foreach (var waypoint in path)
            {
                Assert.That(paths.IsWalkable(waypoint, radius), Is.True, $"Unsafe waypoint {waypoint} for radius {radius}.");
                Assert.That(paths.HasLineOfSight(start, waypoint, radius), Is.True, $"Unsafe corner from {start} to {waypoint}.");
                start = waypoint;
            }
        }

        [Test]
        public void ClearFloorUsesOneDirectWaypoint()
        {
            var paths = new RoomPathfinder(Rectangle(-5, -5, 5, 5), null);
            var path = new List<Vector2>();
            var goal = new Vector2(4, 3);
            Assert.That(paths.TryFindPath(new Vector2(-4, -3), goal, .45f, path), Is.True);
            Assert.That(path, Is.EqualTo(new[] { goal }));
        }

        [TestCase(.3f)]
        [TestCase(.6f)]
        [TestCase(.85f)]
        public void WaterBasinRequiresGoingAroundWithTheWholeBodyClear(float radius)
        {
            var paths = new RoomPathfinder(Rectangle(-8, -5, 8, 5), new[] { Rectangle(-2, -3, 2, 3) });
            var start = new Vector2(-5, 0);
            var goal = new Vector2(5, 0);
            var path = new List<Vector2>();
            Assert.That(paths.HasLineOfSight(start, goal, radius), Is.False);
            Assert.That(paths.TryFindPath(start, goal, radius, path), Is.True);
            Assert.That(path.Count, Is.GreaterThan(1));
            Assert.That(path.Any(point => Mathf.Abs(point.y) >= 3 + radius), Is.True);
            Assert.That(path[path.Count - 1], Is.EqualTo(goal));
            AssertSafePath(paths, start, path, radius);
        }

        [Test]
        public void ConcaveFloorCannotBeShortcuttedThroughTheOutsideCorner()
        {
            var outer = new[] { new Vector2(-6, -6), new Vector2(6, -6), new Vector2(6, 0),
                new Vector2(0, 0), new Vector2(0, 6), new Vector2(-6, 6) };
            var paths = new RoomPathfinder(outer, null);
            var start = new Vector2(-4, 4);
            var goal = new Vector2(4, -4);
            var path = new List<Vector2>();
            Assert.That(paths.HasLineOfSight(start, goal, .5f), Is.False);
            Assert.That(paths.TryFindPath(start, goal, .5f, path), Is.True);
            AssertSafePath(paths, start, path, .5f);
        }

        [Test]
        public void NarrowBridgeLetsSmallEnemiesThroughAndRejectsLargeBodies()
        {
            var paths = new RoomPathfinder(Rectangle(-5, -5, 5, 5), new[]
                { Rectangle(-1, -6, 1, -.5f), Rectangle(-1, .5f, 1, 6) });
            var start = new Vector2(-3, 0);
            var goal = new Vector2(3, 0);
            var path = new List<Vector2>();
            Assert.That(paths.TryFindPath(start, goal, .35f, path), Is.True);
            AssertSafePath(paths, start, path, .35f);
            Assert.That(paths.TryFindPath(start, goal, .6f, path), Is.False);
            Assert.That(path, Is.Empty, "Failure must not leave a stale route that enters the bridge.");
        }

        [Test]
        public void DiagonalVisibilityRejectsGrazingAnObstacleCorner()
        {
            var paths = new RoomPathfinder(Rectangle(-5, -5, 5, 5), new[] { Rectangle(-1, -1, 1, 1) });
            Assert.That(paths.HasLineOfSight(new Vector2(-2, 0), new Vector2(0, 2), .35f), Is.False);
            Assert.That(paths.IsWalkable(new Vector2(-1.1f, 1.1f), .35f), Is.False);
        }

        [Test]
        public void DisconnectedFloorReturnsNoPathInsteadOfDrivingIntoTheWall()
        {
            var paths = new RoomPathfinder(Rectangle(-5, -5, 5, 5), new[] { Rectangle(-.5f, -6, .5f, 6) });
            var path = new List<Vector2> { new Vector2(99, 99) };
            Assert.That(paths.TryFindPath(new Vector2(-3, 0), new Vector2(3, 0), .45f, path), Is.False);
            Assert.That(path, Is.Empty);
        }

        [Test]
        public void ShallowKnockbackContactRecoversOutwardAndThenCanPursue()
        {
            var paths = new RoomPathfinder(Rectangle(-5, -5, 5, 5), new[] { Rectangle(-1, -2, 1, 2) });
            var touching = new Vector2(-1.49f, 0);
            Assert.That(paths.IsWalkable(touching, .5f), Is.False);
            Assert.That(paths.TryGetRecoveryPoint(touching, .5f, out var recovery), Is.True);
            Assert.That(recovery.x, Is.LessThan(touching.x), "Recovery must move away from the obstacle, never through it.");
            Assert.That(Vector2.Distance(touching, recovery), Is.LessThanOrEqualTo(.161f));
            Assert.That(paths.IsWalkable(recovery, .5f), Is.True);
            var route = new List<Vector2>();
            Assert.That(paths.TryFindPath(recovery, new Vector2(3, 0), .5f, route), Is.True);
            AssertSafePath(paths, recovery, route, .5f);
        }

        [Test]
        public void ShallowOuterWallContactRecoversInsideWhileDeepWaterContactIsRejected()
        {
            var paths = new RoomPathfinder(Rectangle(-5, -5, 5, 5), new[] { Rectangle(-1, -2, 1, 2) });
            var touching = new Vector2(-4.51f, -3);
            Assert.That(paths.TryGetRecoveryPoint(touching, .5f, out var recovery), Is.True);
            Assert.That(recovery.x, Is.GreaterThan(touching.x));
            Assert.That(paths.IsWalkable(recovery, .5f), Is.True);
            Assert.That(paths.TryGetRecoveryPoint(new Vector2(-1.4f, 0), .5f, out _), Is.False,
                "Recovery may only repair contact slop, not pull an enemy through an obstacle.");
            Assert.That(paths.TryGetRecoveryPoint(new Vector2(0, 0), .5f, out _), Is.False);
        }

        [Test]
        public void LargerBodyApproachesAnEdgeTargetWithoutLeavingTheFloor()
        {
            var paths = new RoomPathfinder(Rectangle(-5, -5, 5, 5), null);
            var start = new Vector2(-4, 0);
            var goal = new Vector2(4.8f, 0);
            var path = new List<Vector2>();
            Assert.That(paths.IsWalkable(goal, .65f), Is.False);
            Assert.That(paths.TryFindPath(start, goal, .65f, path), Is.True);
            AssertSafePath(paths, start, path, .65f);
            Assert.That(Vector2.Distance(path[path.Count - 1], goal), Is.LessThan(1f));
        }

        [Test]
        public void RepeatedQueriesAndDifferentBodySizesKeepIndependentCachedGrids()
        {
            var boundary = Rectangle(-8, -5, 8, 5);
            var obstacle = Rectangle(-2, -3, 2, 3);
            var paths = new RoomPathfinder(boundary, new[] { obstacle });
            var start = new Vector2(-5, 0);
            var goal = new Vector2(5, 0);
            var first = new List<Vector2>();
            Assert.That(paths.TryFindPath(start, goal, .3f, first), Is.True);
            boundary[0] = new Vector2(999, 999);
            obstacle[0] = new Vector2(999, 999);
            var larger = new List<Vector2>();
            Assert.That(paths.TryFindPath(start, goal, .85f, larger), Is.True);
            AssertSafePath(paths, start, larger, .85f);
            var repeated = new List<Vector2>();
            Assert.That(paths.TryFindPath(start, goal, .3f, repeated), Is.True);
            Assert.That(repeated, Is.EqualTo(first), "Room inputs are copied, and searches cannot corrupt another size's cache.");
        }

        [Serializable] private sealed class Polygon { public Vector2[] points; }
        [Serializable] private sealed class Marker { public int[] screenFootPx; }
        [Serializable] private sealed class Markers { public Marker player; public Marker[] enemies; public Marker elite; public Marker bishop; }
        [Serializable] private sealed class Room
        {
            public int[] canvasPx;
            public float artScale;
            public Vector2[] walkablePolygonPx;
            public Polygon[] obstaclePolygonsPx;
            public Markers markers;
        }

        [TestCase("combat_01_drydock")]
        [TestCase("combat_02_chain_foundry")]
        [TestCase("combat_03_quarantine_market")]
        [TestCase("combat_04_tide_archive")]
        [TestCase("combat_05_broken_observatory")]
        [TestCase("elite_01_bell_chapel")]
        [TestCase("boss_01_drowned_cathedral")]
        public void AuthoredEnemySpawnsReachThePlayerWithTheirActualBodySize(string roomId)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(
                "Assets/_Project/Art/Environment/RoomExpansion48/" + roomId + "/room.json");
            Assert.That(asset, Is.Not.Null);
            var room = JsonUtility.FromJson<Room>(asset.text);
            Vector2 World(Vector2 point) => new Vector2((point.x - room.canvasPx[0] * .5f) * room.artScale / 16f,
                (room.canvasPx[1] * .5f - point.y) * room.artScale / 16f);
            Vector2 Foot(Marker marker)
            {
                Assert.That(marker?.screenFootPx, Has.Length.EqualTo(2), roomId + " must supply a complete spawn marker.");
                return World(new Vector2(marker.screenFootPx[0], marker.screenFootPx[1]));
            }
            var paths = new RoomPathfinder(room.walkablePolygonPx.Select(World).ToArray(),
                room.obstaclePolygonsPx.Select(polygon => polygon.points.Select(World).ToArray()).ToArray());
            const float enemyRadius = .48f * .86f;
            void Validate(Marker spawn, float radius)
            {
                var path = new List<Vector2>();
                Assert.That(paths.TryFindPath(Foot(spawn), Foot(room.markers.player), radius, path), Is.True,
                    $"{roomId} spawn {Foot(spawn)} must reach the player around its authored footprints at radius {radius}.");
                AssertSafePath(paths, Foot(spawn), path, radius);
            }
            foreach (var spawn in room.markers.enemies) Validate(spawn, enemyRadius);
            // JsonUtility creates empty nested marker objects for omitted JSON members.
            if (room.markers.elite?.screenFootPx != null) Validate(room.markers.elite, enemyRadius * 1.45f);
            if (room.markers.bishop?.screenFootPx != null) Validate(room.markers.bishop, enemyRadius * 2f);
        }
    }
}
