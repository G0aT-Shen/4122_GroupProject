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
        public void ImmediateOcclusionAppliesConfiguredAlpha()
        {
            var (renderer, occluder) = CreateOccluder();

            occluder.SetOccluded(true, true);

            Assert.That(occluder.IsOccluded, Is.True);
            Assert.That(renderer.color.a, Is.EqualTo(0.25f).Within(0.001f));
        }

        [Test]
        public void LeavingOcclusionRestoresConfiguredAlpha()
        {
            var (renderer, occluder) = CreateOccluder();
            occluder.SetOccluded(true, true);

            occluder.SetOccluded(false, true);

            Assert.That(occluder.IsOccluded, Is.False);
            Assert.That(renderer.color.a, Is.EqualTo(0.90f).Within(0.001f));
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
