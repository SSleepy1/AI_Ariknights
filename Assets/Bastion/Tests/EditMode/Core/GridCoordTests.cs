using Bastion.Core.Grid;
using Bastion.Core.Math;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Core
{
    public sealed class GridCoordTests
    {
        [TestCase(GridDirection.North, 1, 2)]
        [TestCase(GridDirection.East, 2, -1)]
        [TestCase(GridDirection.South, -1, -2)]
        [TestCase(GridDirection.West, -2, 1)]
        public void Rotate_ReturnsExpectedCoordinate(GridDirection direction, int expectedX, int expectedZ)
        {
            var source = new GridCoord(1, 2);

            GridCoord result = source.Rotate(direction);

            Assert.That(result, Is.EqualTo(new GridCoord(expectedX, expectedZ)));
        }

        [Test]
        public void Add_CombinesCoordinates()
        {
            Assert.That(new GridCoord(2, 3) + new GridCoord(-1, 4), Is.EqualTo(new GridCoord(1, 7)));
        }

        [Test]
        public void Equality_UsesBothAxes()
        {
            Assert.That(new GridCoord(3, 5), Is.EqualTo(new GridCoord(3, 5)));
            Assert.That(new GridCoord(3, 5), Is.Not.EqualTo(new GridCoord(5, 3)));
        }

        [Test]
        public void Float2_DistanceUsesEuclideanLength()
        {
            Assert.That(Float2.Distance(new Float2(0f, 0f), new Float2(3f, 4f)), Is.EqualTo(5f).Within(0.0001f));
        }
    }
}
