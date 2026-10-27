using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Whisper.Presentation;

namespace Whisper.Tests.PlayMode
{
    public sealed class HomeWhiteboxPlayModeTests
    {
        private GameObject _root;
        private Transform _player;
        private HomeWhitebox _home;
        // Matches the actual Playable scene's unscaled player CircleCollider2D.
        private const float Clearance = .48f;
        private const float GridStep = .25f;
        private readonly List<Collider2D> _overlaps = new();
        private readonly List<RaycastHit2D> _casts = new();
        private readonly ContactFilter2D _solids = new() { useTriggers = false };

        [SetUp]
        public void Setup()
        {
            _root = new GameObject("Home whitebox test");
            _root.transform.position = new Vector3(500f, 500f, 0f);
            _player = new GameObject("Test walker").transform;
            _player.SetParent(_root.transform, false);
            _home = HomeWhitebox.Create(_root.transform, _player);
            _player.position = _home.ArrivalPoint;
            Physics2D.SyncTransforms();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            Object.Destroy(_root);
            yield return null;
        }

        [Test]
        public void AllTenAuthoredStationsAndBoardingPointAreReachableThroughRealFootColliders()
        {
            var bounds = _home.WorldBounds;
            var width = Mathf.FloorToInt(bounds.size.x / GridStep) + 1;
            var height = Mathf.FloorToInt(bounds.size.y / GridStep) + 1;
            Assert.That(_home.GetComponentsInChildren<EdgeCollider2D>().Length, Is.EqualTo(1));
            Assert.That(_home.GetComponentsInChildren<PolygonCollider2D>().Length, Is.GreaterThan(0));
            var free = new bool[width, height];
            for (var x = 0; x < width; x++)
                for (var y = 0; y < height; y++) free[x, y] = IsClear(World(new Vector2Int(x, y), bounds));
            var start = Cell(_home.ArrivalPoint, bounds, GridStep);
            Assert.That(free[start.x, start.y], Is.True, "Arrival must connect to the navigation grid with the real body radius.");
            Assert.That(SegmentClear(_home.ArrivalPoint, World(start, bounds)), Is.True);
            var visited = new HashSet<Vector2Int> { start };
            var pending = new Queue<Vector2Int>();
            pending.Enqueue(start);
            var directions = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
            while (pending.Count > 0)
            {
                var point = pending.Dequeue();
                foreach (var direction in directions)
                {
                    var next = point + direction;
                    if (next.x < 0 || next.x >= width || next.y < 0 || next.y >= height || visited.Contains(next)) continue;
                    if (!free[next.x, next.y] || !SegmentClear(World(point, bounds), World(next, bounds))) continue;
                    visited.Add(next);
                    pending.Enqueue(next);
                }
            }

            Assert.That(_home.Stations.Select(station => station.Id), Is.EquivalentTo(new[]
                { "arrival", "clinic", "parts_cabinet", "shrine", "study", "bookshelf", "lamp", "pier" }));
            foreach (var station in _home.Stations)
                AssertReachable(station.Position, station.Name, visited, bounds);
            AssertReachable(_home.BoardingPoint, "Boarding point", visited, bounds);
            // The furnished source has bends and furniture. Connected swept paths, rather than
            // the old blockout's straight 30-unit promenade, are the requirement.
        }

        [Test]
        public void InteractionUsesTheCurrentPlayerPositionAndStopsWhenHomeIsHidden()
        {
            var selected = new List<string>();
            _home.Interacted += selected.Add;
            foreach (var station in _home.Stations)
            {
                _player.position = station.Position;
                Assert.That(_home.NearestStationId, Is.EqualTo(station.Id));
                Assert.That(_home.InteractionHint, Does.StartWith("E · "));
                Assert.That(_home.TryInteract(), Is.True);
                Assert.That(selected[selected.Count - 1], Is.EqualTo(station.Id));
            }
            _player.position = _home.WorldBounds.max + Vector3.one * 10f;
            Assert.That(_home.NearestStationId, Is.Null);
            Assert.That(_home.TryInteract(), Is.False);
            _player.position = _home.ArrivalPoint;
            _home.gameObject.SetActive(false);
            Assert.That(_home.TryInteract(), Is.False);
            Assert.That(selected.Count, Is.EqualTo(8));
        }

        [UnityTest]
        public IEnumerator OwnedWallSlicesAreReleasedWhileSharedHomeResourcesSurvive()
        {
            var lamp = _home.transform.Find("Repaired lamp bracket").gameObject;
            var relic = _home.transform.Find("Bishop relic").gameObject;
            Assert.That(lamp.activeSelf, Is.False);
            Assert.That(relic.activeSelf, Is.False);
            // The two starting records do not create collectible evidence tokens.
            _home.SetProgress(true, 4, true);
            Assert.That(lamp.activeSelf, Is.True);
            Assert.That(relic.activeSelf, Is.True);
            Assert.That(_home.transform.Find("Filed evidence 1").gameObject.activeSelf, Is.True);
            Assert.That(_home.transform.Find("Filed evidence 2").gameObject.activeSelf, Is.True);
            Assert.That(_home.transform.Find("Filed evidence 3").gameObject.activeSelf, Is.False);

            var layoutAsset = Resources.Load<TextAsset>("Home/layout");
            Assert.That(layoutAsset, Is.Not.Null);
            var layout = JsonUtility.FromJson<HomeWhitebox.Layout>(layoutAsset.text);
            var renderers = _home.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var layer in layout.layers)
            {
                var shared = Resources.Load<Sprite>(layer.resource);
                Assert.That(shared, Is.Not.Null, layer.resource + " must import as a sprite.");
                var matches = renderers.Where(renderer => renderer.sprite == shared).ToArray();
                if(layer.sorting=="wall")
                {
                    Assert.That(matches, Is.Empty, "Render disjoint wall slices, without duplicating the original wall.");
                    var strips=_home.transform.Find(layer.id).GetComponentsInChildren<SpriteRenderer>()
                        .OrderBy(renderer=>renderer.sprite.rect.x).ToArray();
                    Assert.That(strips.Length, Is.GreaterThan(1));
                    var next=shared.rect.xMin;
                    foreach(var strip in strips)
                    {
                        Assert.That(strip.sprite.texture, Is.SameAs(shared.texture), "Never copy or destroy the shared wall texture.");
                        Assert.That(strip.sprite.rect.xMin, Is.EqualTo(next), "No missing or duplicated source columns.");
                        Assert.That(strip.sprite.rect.y, Is.EqualTo(shared.rect.y));
                        Assert.That(strip.sprite.rect.height, Is.EqualTo(shared.rect.height));
                        next=strip.sprite.rect.xMax;
                    }
                    Assert.That(next, Is.EqualTo(shared.rect.xMax));
                    continue;
                }
                Assert.That(matches.Length, Is.EqualTo(1), layer.resource + " must appear once using its imported shared sprite.");
                if (layout.boat.layers.Contains(layer.resource))
                    Assert.That(matches[0].transform.IsChildOf(_home.Boat), Is.True,
                        "Boat layers belong to the movable boat and must not remain duplicated at the home root.");
            }
            Assert.That(renderers.All(renderer => renderer.sprite != null), Is.True, "Authored layers, NPCs and boat parts must all resolve imported sprites.");
            var ownedSprites = renderers.Select(renderer => renderer.sprite)
                .Where(sprite=>(sprite.hideFlags&HideFlags.DontSave)!=0).Distinct().ToArray();
            Assert.That(ownedSprites, Is.Not.Empty);
            var sharedSprites = renderers.Select(renderer => renderer.sprite).Except(ownedSprites)
                .Concat(layout.layers.Select(layer=>Resources.Load<Sprite>(layer.resource))).Distinct().ToArray();
            var sharedTextures = sharedSprites.Select(sprite => sprite.texture).Distinct().ToArray();
            Object.Destroy(_home.gameObject);
            yield return null;
            yield return null;
            Assert.That(ownedSprites.All(sprite => sprite == null), Is.True, "Every runtime wall slice must be released with its home.");
            Assert.That(sharedSprites.All(sprite => sprite != null), Is.True, "Destroying one home must not destroy shared imported sprites.");
            Assert.That(sharedTextures.All(texture => texture != null), Is.True, "Shared imported textures must remain available for the next return home.");
        }

        private bool IsClear(Vector2 point)
        {
            Physics2D.OverlapCircle(point, Clearance, _solids, _overlaps);
            return _overlaps.All(collider => !collider.transform.IsChildOf(_home.transform));
        }

        private bool SegmentClear(Vector2 from, Vector2 to)
        {
            var delta = to - from;
            if (delta.sqrMagnitude < .000001f) return IsClear(from);
            Physics2D.CircleCast(from, Clearance, delta.normalized, _solids, _casts, delta.magnitude);
            return _casts.All(hit => !hit.collider.transform.IsChildOf(_home.transform));
        }

        private void AssertReachable(Vector2 point, string label, HashSet<Vector2Int> visited, Bounds bounds)
        {
            Assert.That(IsClear(point), Is.True, label + " must accommodate the actual player body.");
            var center = Cell(point, bounds, GridStep);
            var connected = false;
            for (var x = -2; x <= 2 && !connected; x++)
                for (var y = -2; y <= 2 && !connected; y++)
                {
                    var cell = center + new Vector2Int(x, y);
                    connected = visited.Contains(cell) && SegmentClear(World(cell, bounds), point);
                }
            Assert.That(connected, Is.True, label + " must have a connected collision-clear route from arrival.");
        }

        private static Vector2 World(Vector2Int cell, Bounds bounds) =>
            (Vector2)bounds.min + new Vector2(cell.x * GridStep, cell.y * GridStep);

        private static Vector2Int Cell(Vector3 world, Bounds bounds, float step) => new(
            Mathf.RoundToInt((world.x - bounds.min.x) / step),
            Mathf.RoundToInt((world.y - bounds.min.y) / step));
    }
}
