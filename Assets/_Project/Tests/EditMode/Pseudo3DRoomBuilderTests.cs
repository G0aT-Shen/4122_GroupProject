using NUnit.Framework;
using UnityEngine;
using Whisper.Editor;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class Pseudo3DRoomBuilderTests
    {
        private GameObject _room;

        [TearDown]
        public void TearDown()
        {
            if (_room != null)
            {
                Object.DestroyImmediate(_room);
            }
        }

        [Test]
        public void BuildSeparatesCollisionBaseFromForegroundArt()
        {
            _room = Pseudo3DRoomBuilder.Build("Test Pseudo 3D Room");

            var collisionBase = _room.transform.Find("West Foreground Pillar Collision Base");
            var foreground = _room.transform.Find("West Foreground Pillar Foreground Art");

            Assert.That(collisionBase, Is.Not.Null);
            Assert.That(collisionBase.GetComponent<CircleCollider2D>(), Is.Not.Null);
            Assert.That(foreground, Is.Not.Null);
            Assert.That(foreground.GetComponent<ForegroundOccluder2D>(), Is.Not.Null);
            Assert.That(foreground.GetComponent<BoxCollider2D>().isTrigger, Is.True);
            Assert.That(foreground.GetComponent<YSortRenderer>(), Is.Not.Null);
        }
    }
}
