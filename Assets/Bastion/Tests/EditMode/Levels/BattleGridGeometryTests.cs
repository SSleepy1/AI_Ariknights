using System;
using Bastion.Core.Grid;
using Bastion.Core.Math;
using Bastion.Gameplay.Levels;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Levels
{
    public sealed class BattleGridGeometryTests
    {
        [TestCase(4, 4, -3f, -3f, 3f, 3f)]
        [TestCase(8, 6, -6f, -4.5f, 6f, 4.5f)]
        [TestCase(16, 12, -12f, -9f, 12f, 9f)]
        public void Constructor_CentersSupportedSizesAroundWorldOrigin(
            int width, int height, float minimumX, float minimumZ, float maximumX, float maximumZ)
        {
            var geometry = new BattleGridGeometry(width, height);

            Assert.That(geometry.Width, Is.EqualTo(width));
            Assert.That(geometry.Height, Is.EqualTo(height));
            Assert.That(geometry.CellCount, Is.EqualTo(width * height));
            Assert.That(geometry.Minimum.X, Is.EqualTo(minimumX));
            Assert.That(geometry.Minimum.Y, Is.EqualTo(minimumZ));
            Assert.That(geometry.Maximum.X, Is.EqualTo(maximumX));
            Assert.That(geometry.Maximum.Y, Is.EqualTo(maximumZ));
        }

        [TestCase(4, 4)]
        [TestCase(8, 6)]
        [TestCase(16, 12)]
        public void CornerCenters_SitOneHalfCellInsideTheBounds(int width, int height)
        {
            var geometry = new BattleGridGeometry(width, height);
            const float halfCell = BattleGridGeometry.CellSize / 2f;

            Float2 first = geometry.GetWorldCenter(new GridCoord(0, 0));
            Float2 last = geometry.GetWorldCenter(new GridCoord(width - 1, height - 1));

            Assert.That(first.X, Is.EqualTo(geometry.Minimum.X + halfCell));
            Assert.That(first.Y, Is.EqualTo(geometry.Minimum.Y + halfCell));
            Assert.That(last.X, Is.EqualTo(geometry.Maximum.X - halfCell));
            Assert.That(last.Y, Is.EqualTo(geometry.Maximum.Y - halfCell));
        }

        [Test]
        public void DefaultPrototypeCenters_ReproduceLegacyWorldValues()
        {
            var geometry = new BattleGridGeometry(8, 6);

            Assert.That(geometry.GetWorldCenter(new GridCoord(1, 2)), Is.EqualTo(new Float2(-3.75f, -0.75f)));
            Assert.That(geometry.GetWorldCenter(new GridCoord(7, 3)), Is.EqualTo(new Float2(5.25f, 0.75f)));
        }

        [TestCase(4, 4)]
        [TestCase(8, 6)]
        [TestCase(16, 12)]
        public void IsValidCell_AcceptsEveryCellAndRejectsOutside(int width, int height)
        {
            var geometry = new BattleGridGeometry(width, height);

            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    Assert.That(geometry.IsValidCell(new GridCoord(x, z)), Is.True);
                }
            }

            Assert.That(geometry.IsValidCell(new GridCoord(-1, 0)), Is.False);
            Assert.That(geometry.IsValidCell(new GridCoord(0, -1)), Is.False);
            Assert.That(geometry.IsValidCell(new GridCoord(width, 0)), Is.False);
            Assert.That(geometry.IsValidCell(new GridCoord(0, height)), Is.False);
        }

        [Test]
        public void TryGetCell_RejectsOutsideWithoutClamping()
        {
            var geometry = new BattleGridGeometry(8, 6);

            Assert.That(geometry.TryGetCell(new Float2(-6f, -4.5f), out GridCoord origin), Is.True);
            Assert.That(origin, Is.EqualTo(new GridCoord(0, 0)));
            Assert.That(geometry.TryGetCell(new Float2(5.999f, 4.499f), out GridCoord last), Is.True);
            Assert.That(last, Is.EqualTo(new GridCoord(7, 5)));

            Assert.That(geometry.TryGetCell(new Float2(6f, -4.5f), out _), Is.False);
            Assert.That(geometry.TryGetCell(new Float2(-6f, 4.5f), out _), Is.False);
            Assert.That(geometry.TryGetCell(new Float2(-6.01f, 0f), out _), Is.False);
            Assert.That(geometry.TryGetCell(new Float2(0f, -4.51f), out _), Is.False);
        }

        [Test]
        public void GetCell_DoesNotClampPositionsOutsideTheMap()
        {
            var geometry = new BattleGridGeometry(8, 6);

            Assert.That(geometry.GetCell(new Float2(-7f, -5f)), Is.EqualTo(new GridCoord(-1, -1)));
            Assert.That(geometry.GetCell(new Float2(12f, 9f)), Is.EqualTo(new GridCoord(12, 9)));
        }

        [TestCase(3, 4)]
        [TestCase(17, 4)]
        [TestCase(8, 3)]
        [TestCase(8, 13)]
        [TestCase(0, 6)]
        [TestCase(-1, 6)]
        public void Constructor_RejectsOutOfRangeSizes(int width, int height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BattleGridGeometry(width, height));
        }

        [Test]
        public void GetWorldCenter_RejectsInvalidCell()
        {
            var geometry = new BattleGridGeometry(8, 6);

            Assert.Throws<ArgumentOutOfRangeException>(() => geometry.GetWorldCenter(new GridCoord(8, 0)));
            Assert.Throws<ArgumentOutOfRangeException>(() => geometry.GetWorldCenter(new GridCoord(-1, 3)));
        }

        [Test]
        public void CellIndexAndCoord_RoundTripForAllSupportedSizes()
        {
            foreach (var size in new[] { (4, 4), (8, 6), (16, 12) })
            {
                var geometry = new BattleGridGeometry(size.Item1, size.Item2);
                for (int z = 0; z < size.Item2; z++)
                {
                    for (int x = 0; x < size.Item1; x++)
                    {
                        var cell = new GridCoord(x, z);
                        int index = geometry.GetCellIndex(cell);
                        Assert.That(geometry.GetCellCoord(index), Is.EqualTo(cell));
                    }
                }
            }
        }
    }
}
