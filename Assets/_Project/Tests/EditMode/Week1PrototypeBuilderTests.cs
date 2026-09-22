using NUnit.Framework;
using UnityEngine;
using Whisper.Editor;

namespace Whisper.Tests
{
    public sealed class Week1PrototypeBuilderTests
    {
        [Test]
        public void CreateWallBuildsAValidCollisionShape()
        {
            GameObject wall = null;

            try
            {
                wall = Week1PrototypeBuilder.CreateWall(
                    "Test Wall",
                    Vector2.zero,
                    new Vector2(2f, 3f));
                var collider = wall.GetComponent<BoxCollider2D>();

                Assert.That(collider, Is.Not.Null);
                Assert.That(collider.size, Is.EqualTo(Vector2.one));
                Assert.That(collider.shapeCount, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(wall);
            }
        }
    }
}
