using System;
using System.Collections.Generic;
using Bastion.Core.Grid;

namespace Bastion.Gameplay.Grid
{
    public sealed class AttackRange
    {
        private readonly GridCoord[] _northOffsets;

        public AttackRange(IReadOnlyList<GridCoord> northOffsets)
        {
            if (northOffsets == null)
            {
                throw new ArgumentNullException(nameof(northOffsets));
            }

            if (northOffsets.Count == 0)
            {
                throw new ArgumentException("Attack range must contain at least one offset.", nameof(northOffsets));
            }

            _northOffsets = new GridCoord[northOffsets.Count];
            var uniqueOffsets = new HashSet<GridCoord>();

            for (int i = 0; i < northOffsets.Count; i++)
            {
                GridCoord offset = northOffsets[i];
                if (!uniqueOffsets.Add(offset))
                {
                    throw new ArgumentException("Attack range offsets must be unique.", nameof(northOffsets));
                }

                _northOffsets[i] = offset;
            }
        }

        public GridCoord[] GetCells(GridCoord origin, GridDirection direction)
        {
            var cells = new GridCoord[_northOffsets.Length];

            for (int i = 0; i < _northOffsets.Length; i++)
            {
                cells[i] = origin + _northOffsets[i].Rotate(direction);
            }

            return cells;
        }
    }
}
