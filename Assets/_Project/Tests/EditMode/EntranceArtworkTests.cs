using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class EntranceArtworkTests
    {
        private GameObject _owner;
        private Texture2D _texture;
        private Sprite _sprite;

        [TearDown]
        public void Cleanup()
        {
            if (_owner != null) Object.DestroyImmediate(_owner);
            if (_sprite != null) Object.DestroyImmediate(_sprite);
            if (_texture != null) Object.DestroyImmediate(_texture);
        }

        [Test]
        public void TransparentPixelsInsideRectangleDoNotOccludePlayer()
        {
            var occluder = CreateCutout();
            Assert.That(occluder.Covers(new Vector3(-.5f, -.5f)), Is.True);
            Assert.That(occluder.Covers(new Vector3(.5f, -.5f)), Is.False);
            Assert.That(occluder.Covers(new Vector3(2, 0)), Is.False);
        }

        [Test]
        public void PixelOcclusionFollowsParentTransformAndSpriteFlip()
        {
            var occluder = CreateCutout();
            _owner.transform.position = new Vector3(3, 4, 0);
            _owner.transform.localScale = new Vector3(2, 2, 1);
            _owner.GetComponent<SpriteRenderer>().flipX = true;
            Assert.That(occluder.Covers(new Vector3(4, 3)), Is.True);
            Assert.That(occluder.Covers(new Vector3(2, 3)), Is.False);
        }

        [Test]
        public void CameraArtworkBoundsExcludeTransparentAtlasPadding()
        {
            _owner = new GameObject("Entrance bounds test");
            _owner.transform.position = new Vector3(3, 4, 0);
            var artwork = _owner.AddComponent<EntranceRoomArtwork>();
            Assert.That(artwork.ArtworkBounds.center, Is.EqualTo(_owner.transform.position));
            Assert.That(artwork.ArtworkBounds.size.x, Is.EqualTo(1648f / 48).Within(.0001f));
            Assert.That(artwork.ArtworkBounds.size.y, Is.EqualTo(22));
            Assert.That(artwork.ArtworkBounds.size.x, Is.LessThan(35));
        }

        private EntranceLayerOccluder CreateCutout()
        {
            _texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            _texture.SetPixels(new[] { Color.white, Color.clear, Color.clear, Color.clear });
            _texture.Apply();
            _sprite = Sprite.Create(_texture, new Rect(0, 0, 2, 2), new Vector2(.5f, .5f), 1);
            _owner = new GameObject("Entrance alpha test");
            _owner.AddComponent<SpriteRenderer>().sprite = _sprite;
            return _owner.AddComponent<EntranceLayerOccluder>();
        }
    }
}
