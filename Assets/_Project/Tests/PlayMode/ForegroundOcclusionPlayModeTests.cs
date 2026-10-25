#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Whisper.Presentation;
using Object = UnityEngine.Object;

namespace Whisper.Tests.PlayMode
{
    public sealed class ForegroundOcclusionPlayModeTests
    {
        private const string CharacterPrefab = "Assets/_Project/Art/Sprites/chr_hushed_ca01/ca01_character.prefab";
        private const string RoomPrefabs = "Assets/_Project/Art/Levels/DrownedPortL01_25D/Prefabs/";
        private GameObject _fixture, _player, _part;
        private SpriteRenderer _hero, _foreground;
        private SortingGroup _group;
        private YSortRenderer _rootSort;
        private EntranceLayerOccluder _occlusion;
        private ForegroundOccluder2D _fade;
        private Texture2D _testTexture;
        private Sprite _testSprite;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            _fixture = new GameObject("Isolated foreground occlusion fixture");
            _fixture.SetActive(false);
            _player = new GameObject("Player with outer sorting group");
            _player.transform.SetParent(_fixture.transform, false);
            _player.transform.position = new Vector3(100, 100, 0);
            _player.AddComponent<SpriteRenderer>().enabled = false;
            _group = _player.AddComponent<SortingGroup>();
            _rootSort = _player.AddComponent<YSortRenderer>();

            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefab);
            Assert.That(prefab, Is.Not.Null);
            var rig = Object.Instantiate(prefab, _player.transform, false);
            rig.GetComponent<Animator>().enabled = false;
            rig.GetComponent<CA01CharacterVisual>().enabled = false;
            // Install this before Awake so CA01CharacterVisual does not create an enabled animation driver.
            var video = rig.GetComponent<CA01VideoMotionTrial>();
            if (video == null) video = rig.AddComponent<CA01VideoMotionTrial>();
            video.enabled = false;
            _hero = rig.GetComponent<SpriteRenderer>();
            Assert.That(rig.GetComponent<YSortRenderer>().enabled, Is.True,
                "Keep child sorting active: it must not replace the outer group's world depth");
            _fixture.SetActive(true);
            SetSource("CA01VideoTrial", "idle_f", 0);
            UseRoomPart("combat", "pillar_south");
            yield return NextRenderedFrame();
        }

        [UnityTearDown]
        public IEnumerator Teardown()
        {
            if (_fixture != null) Object.Destroy(_fixture);
            if (_testSprite != null) Object.Destroy(_testSprite);
            if (_testTexture != null) Object.Destroy(_testTexture);
            yield return null;
        }

        private static IEnumerator NextRenderedFrame()
        {
            yield return null;
            yield return new WaitForEndOfFrame();
        }

        private void SetSource(string family, string clip, int frame)
        {
            var sprites = Resources.LoadAll<Sprite>(family + "/" + clip);
            Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
            Assert.That(sprites.Length, Is.GreaterThan(frame), family + "/" + clip);
            _hero.sprite = sprites[frame];
            _hero.flipX = false;
            _hero.transform.localPosition = Vector3.zero;
            Assert.That(_hero.sprite.texture.isReadable, Is.False,
                "The test must exercise shipping character sprites without enabling texture CPU reads");
            Assert.That(_hero.sprite.GetPhysicsShapeCount(), Is.GreaterThan(0),
                "The imported character silhouette must be available without reading its texture");
        }

        private void RemovePart()
        {
            if (_part == null) return;
            _part.SetActive(false);
            Object.Destroy(_part);
        }

        private void UseRoomPart(string room, string part)
        {
            RemovePart();
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(RoomPrefabs + room + ".prefab");
            Assert.That(prefab, Is.Not.Null);
            var authoredPart = prefab.transform.Find(part);
            Assert.That(authoredPart, Is.Not.Null, room + "/" + part);
            _part = Object.Instantiate(authoredPart.gameObject, _fixture.transform, false);
            BindPart();
        }

        private void UseSyntheticForeground(int pixels, Vector3 center, RectInt? transparentHole = null)
        {
            RemovePart();
            _testTexture = new Texture2D(pixels, pixels, TextureFormat.RGBA32, false);
            var colors = new Color[pixels * pixels];
            for (int y = 0; y < pixels; y++)
                for (int x = 0; x < pixels; x++)
                    colors[x + y * pixels] = transparentHole.HasValue && transparentHole.Value.Contains(new Vector2Int(x, y))
                        ? Color.clear : Color.white;
            _testTexture.SetPixels(colors);
            _testTexture.Apply();
            _testSprite = Sprite.Create(_testTexture, new Rect(0, 0, pixels, pixels), new Vector2(.5f, .5f), 48);
            _part = new GameObject("Controlled foreground alpha cutout");
            _part.transform.SetParent(_fixture.transform, false);
            _part.transform.position = center;
            var renderer = _part.AddComponent<SpriteRenderer>();
            renderer.sprite = _testSprite;
            renderer.sortingOrder = 3000;
            _part.AddComponent<ForegroundOccluder2D>();
            _part.AddComponent<EntranceLayerOccluder>().Configure(0, true);
            BindPart();
        }

        private void BindPart()
        {
            _foreground = _part.GetComponent<SpriteRenderer>();
            _occlusion = _part.GetComponent<EntranceLayerOccluder>();
            _fade = _part.GetComponent<ForegroundOccluder2D>();
            Assert.That(_occlusion, Is.Not.Null);
            _occlusion.BindPlayer(_player.transform);
        }

        private void AssertFadedThisFrame()
        {
            Assert.That(_occlusion.CoversPlayer(), Is.True);
            Assert.That(_fade.IsOccluded, Is.True);
            Assert.That(_foreground.color.a, Is.EqualTo(.42f).Within(.001f),
                "A newly covered player must be visible on this rendered frame, including during a fast dash");
        }

        [UnityTest]
        public IEnumerator SouthPillarUsesOuterGroupDepthForCurrentSprites()
        {
            Assert.That(_foreground.sortingOrder, Is.EqualTo(1451));
            SetSource("CA01VideoTrial", "idle_f", 0);
            _player.transform.position = new Vector3(-.8211109f, -5.05976248f, 0);
            yield return NextRenderedFrame();
            Assert.That(_group.sortingOrder, Is.EqualTo(1506));
            Assert.That(_group.sortingOrder, Is.GreaterThan(_foreground.sortingOrder));
            Assert.That(_player.GetComponent<SpriteRenderer>().enabled, Is.False);
            Assert.That(_fade.IsOccluded, Is.False,
                "The reported south-pillar position is in front of the pillar, even with the placeholder renderer disabled");
            yield return new WaitForSeconds(.15f);
            Assert.That(_foreground.color.a, Is.EqualTo(1).Within(.001f));

            _player.transform.position = new Vector3(0, -3.5f, 0);
            yield return NextRenderedFrame();
            Assert.That(_group.sortingOrder, Is.EqualTo(1350));
            Assert.That(_group.sortingOrder, Is.LessThan(_foreground.sortingOrder));
            AssertFadedThisFrame();
        }

        [UnityTest]
        public IEnumerator ActualDashBehindPierFadesWhenBothOldHeadAndTorsoPointsMiss()
        {
            UseRoomPart("entrance", "rear_gate_pier");
            SetSource("CA01VideoTrial", "dash_s", 6);
            // This reproduces a real opaque overlap at the edge of the authored pillar.
            _player.transform.position = new Vector3(373f / 48, 1.25f, 0);
            yield return NextRenderedFrame();
            Assert.That(_group.sortingOrder, Is.LessThan(_foreground.sortingOrder));
            Assert.That(_occlusion.Covers(_player.transform.position + Vector3.up * 1.4f), Is.False);
            Assert.That(_occlusion.Covers(_player.transform.position + Vector3.up * .8f), Is.False);
            AssertFadedThisFrame();
        }

        [UnityTest]
        public IEnumerator HomePierQuayFadesForTheRealScaledHeroSouthOfItsPivot()
        {
            RemovePart();
            SetSource("CA01VideoTrial", "idle_f", 0);
            _hero.transform.localScale = Vector3.one * .8f;
            var home = HomeWhitebox.Create(_fixture.transform, _player.transform);
            _part = home.transform.Find("quay_east").gameObject;
            BindPart();
            Assert.That(_foreground.sprite.texture.isReadable, Is.True,
                "The home cutout needs its own alpha silhouette, while hero textures stay non-readable.");
            _player.transform.position = home.ToWorld(new Vector2(1205, 640));
            yield return NextRenderedFrame();
            Assert.That(_player.transform.position.y, Is.LessThan(_part.transform.position.y),
                "This pier approach was missed by the old player.y > cutout pivot.y condition.");
            Assert.That(_foreground.sortingOrder, Is.GreaterThan(_group.sortingOrder));
            Assert.That(_occlusion.Covers(_player.transform.position + Vector3.up * 1.3f), Is.False,
                "A single head-height point also misses the actual shoulder and torso overlap.");
            AssertFadedThisFrame();

            _player.transform.position = home.ArrivalPoint;
            yield return NextRenderedFrame();
            Assert.That(_fade.IsOccluded, Is.False);
            yield return new WaitForSeconds(.15f);
            Assert.That(_foreground.color.a, Is.EqualTo(1).Within(.001f));
        }

        [UnityTest]
        public IEnumerator CoverageFollowsActualSpriteFlipAndVisualOffsetWithoutMovingThePlayer()
        {
            SetSource("CA01VideoTrial", "dash_s", 6);
            _player.transform.position = Vector3.zero;
            // This 16x16 source region is opaque on the forward shoulder and clear after mirroring.
            UseSyntheticForeground(16, new Vector3(1, 1.5f, 0));
            yield return NextRenderedFrame();
            AssertFadedThisFrame();

            _hero.flipX = true;
            yield return NextRenderedFrame();
            Assert.That(_occlusion.CoversPlayer(), Is.False);
            Assert.That(_fade.IsOccluded, Is.False);

            _hero.flipX = false;
            _hero.transform.localPosition = Vector3.left * 1.25f;
            yield return NextRenderedFrame();
            Assert.That(_occlusion.CoversPlayer(), Is.False,
                "Coverage must follow the rendered visual, not the unchanged player root");
            Assert.That(_fade.IsOccluded, Is.False);

            _part.transform.position += Vector3.left * 1.25f;
            yield return NextRenderedFrame();
            AssertFadedThisFrame();
            Assert.That(_player.transform.position, Is.EqualTo(Vector3.zero));
            Assert.That(_group.sortingOrder, Is.EqualTo(1000));
        }

        [UnityTest]
        public IEnumerator TransparentHoleDoesNotFadeAndLeavingOcclusionRestoresAlphaSmoothly()
        {
            SetSource("CA01VideoTrial", "idle_f", 0);
            _player.transform.position = Vector3.zero;
            UseSyntheticForeground(192, new Vector3(0, 1.25f, 0), new RectInt(40, 22, 112, 150));
            yield return NextRenderedFrame();
            Assert.That(_foreground.bounds.Intersects(_hero.bounds), Is.True,
                "The transparent opening remains inside overlapping artwork rectangles");
            Assert.That(_occlusion.CoversPlayer(), Is.False);
            Assert.That(_fade.IsOccluded, Is.False);
            Assert.That(_foreground.color.a, Is.EqualTo(1).Within(.001f));

            var colors = new Color[192 * 192];
            Array.Fill(colors, Color.white);
            _testTexture.SetPixels(colors);
            _testTexture.Apply();
            yield return NextRenderedFrame();
            AssertFadedThisFrame();

            _player.transform.position = Vector3.right * 8;
            yield return NextRenderedFrame();
            Assert.That(_occlusion.CoversPlayer(), Is.False);
            Assert.That(_fade.IsOccluded, Is.False);
            Assert.That(_foreground.color.a, Is.LessThan(1), "Leaving must preserve a smooth restoration instead of popping opaque");
            yield return new WaitForSeconds(.15f);
            Assert.That(_foreground.color.a, Is.EqualTo(1).Within(.001f));
        }
    }
}
#endif
