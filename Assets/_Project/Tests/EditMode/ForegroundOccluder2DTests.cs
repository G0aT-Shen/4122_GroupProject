using NUnit.Framework;
using UnityEngine;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class ForegroundOccluder2DTests
    {
        private GameObject _owner;

        [TearDown]
        public void TearDown()
        {
            if (_owner != null)
            {
                Object.DestroyImmediate(_owner);
            }
        }

        [Test]
        public void LegacyFadeConfigurationCannotMakeCoveredArtworkTransparent()
        {
            var (renderer, occluder) = CreateOccluder();

            occluder.SetOccluded(true);

            Assert.That(occluder.IsOccluded, Is.True);
            Assert.That(renderer.color.a, Is.EqualTo(1f));
        }

        [Test]
        public void LeavingOcclusionKeepsArtworkOpaque()
        {
            var (renderer, occluder) = CreateOccluder();
            occluder.SetOccluded(true, true);

            occluder.SetOccluded(false, true);

            Assert.That(occluder.IsOccluded, Is.False);
            Assert.That(renderer.color.a, Is.EqualTo(1f));
        }

        [Test]
        public void ReconfiguringPreservesTintAndOpaqueAlpha()
        {
            var (renderer, occluder) = CreateOccluder();
            renderer.color = new Color(.3f, .5f, .7f, .42f);
            occluder.SetOccluded(true);
            occluder.Configure(0, 0, 100);
            Assert.That(occluder.IsOccluded, Is.True);
            Assert.That(renderer.color, Is.EqualTo(new Color(.3f, .5f, .7f, 1)));
        }

        private (SpriteRenderer renderer, ForegroundOccluder2D occluder) CreateOccluder()
        {
            _owner = new GameObject("ForegroundOccluderTestOwner");
            var renderer = _owner.AddComponent<SpriteRenderer>();
            var occluder = _owner.AddComponent<ForegroundOccluder2D>();
            occluder.Configure(0.90f, 0.25f, 7f);
            return (renderer, occluder);
        }
    }
}
