using NUnit.Framework;
using Whisper.Presentation;

namespace Whisper.Tests.EditMode
{
    public sealed class YSortRendererTests
    {
        [Test]
        public void LowerFootRendersInFront()
        {
            var rearOrder = YSortRenderer.CalculateSortingOrder(2f, 1000, 100f);
            var frontOrder = YSortRenderer.CalculateSortingOrder(-2f, 1000, 100f);

            Assert.That(frontOrder, Is.GreaterThan(rearOrder));
        }

        [Test]
        public void EqualFootPositionIsStable()
        {
            var first = YSortRenderer.CalculateSortingOrder(1.375f, 1000, 100f);
            var second = YSortRenderer.CalculateSortingOrder(1.375f, 1000, 100f);

            Assert.That(second, Is.EqualTo(first));
        }

        [Test]
        public void BaseOrderOffsetsCalculatedDepth()
        {
            var original = YSortRenderer.CalculateSortingOrder(1f, 1000, 100f);
            var offset = YSortRenderer.CalculateSortingOrder(1f, 1250, 100f);

            Assert.That(offset - original, Is.EqualTo(250));
        }
    }
}
