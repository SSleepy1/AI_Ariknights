using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Grid;
using NUnit.Framework;

namespace Bastion.Tests.EditMode.Gameplay
{
    public sealed class AttackRangeTests
    {
        [Test]
        public void GetCells_RotatesNorthOffsetsAndAddsOrigin()
        {
            var range = new AttackRange(new[]
            {
                new GridCoord(0, 0),
                new GridCoord(0, 1),
                new GridCoord(1, 1)
            });

            GridCoord[] cells = range.GetCells(new GridCoord(5, 5), GridDirection.East);

            Assert.That(cells, Is.EqualTo(new[]
            {
                new GridCoord(5, 5),
                new GridCoord(6, 5),
                new GridCoord(6, 4)
            }));
        }

        [Test]
        public void Constructor_RejectsEmptyOffsets()
        {
            Assert.Throws<ArgumentException>(() => new AttackRange(Array.Empty<GridCoord>()));
        }

        [Test]
        public void Constructor_RejectsDuplicateOffsets()
        {
            Assert.Throws<ArgumentException>(() => new AttackRange(new[]
            {
                new GridCoord(0, 0),
                new GridCoord(0, 0)
            }));
        }
    }
}
