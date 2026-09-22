using NUnit.Framework;
using UnityEngine;
using Whisper.Player;

namespace Whisper.Tests.EditMode
{
    public sealed class MovementMathTests
    {
        [TestCase(1f, 0f, 1f)]
        [TestCase(1f, 1f, 1f)]
        [TestCase(0.25f, 0.25f, 0.3535534f)]
        public void NormalizeCapsOnlyInputsAboveUnitLength(
            float x,
            float y,
            float expectedMagnitude)
        {
            var result = MovementMath.Normalize(new Vector2(x, y));

            Assert.That(result.magnitude, Is.EqualTo(expectedMagnitude).Within(0.0001f));
        }
    }
}
