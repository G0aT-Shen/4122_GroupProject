using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Whisper.Editor;

namespace Whisper.Tests
{
    public sealed class Week1PrototypeBuilderTests
    {
        [Test]
        public void BuildCreatesFourWallsWithValidCollisionShapes()
        {
            Week1PrototypeBuilder.Build();

            var walls = Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None);

            Assert.That(walls, Has.Length.EqualTo(4));
            Assert.That(walls.All(wall => wall.size == Vector2.one), Is.True);
            Assert.That(walls.All(wall => wall.shapeCount == 1), Is.True);
        }
    }
}
