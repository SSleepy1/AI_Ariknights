using System;
using System.Collections.Generic;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Pathing
{
    public sealed class BattlePath
    {
        private readonly PathNode[] _nodes;

        public BattlePath(string id, IReadOnlyList<PathNode> nodes)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Path id must not be empty or whitespace.", nameof(id));
            }

            if (nodes == null)
            {
                throw new ArgumentNullException(nameof(nodes));
            }

            Id = id;
            _nodes = new PathNode[nodes.Count];

            int moveNodeCount = 0;
            for (int i = 0; i < nodes.Count; i++)
            {
                PathNode node = nodes[i];
                _nodes[i] = node;

                if (node.Kind == PathNodeKind.Move)
                {
                    moveNodeCount++;
                }
            }

            if (moveNodeCount < 2)
            {
                throw new ArgumentException("Path must contain at least two move nodes.", nameof(nodes));
            }

            float totalDistance = 0f;
            for (int i = 0; i < _nodes.Length - 1; i++)
            {
                totalDistance += Float2.Distance(_nodes[i].Position, _nodes[i + 1].Position);
            }

            TotalDistance = totalDistance;
        }

        public string Id { get; }
        public int NodeCount => _nodes.Length;
        public float TotalDistance { get; }
        public PathNode this[int index] => _nodes[index];

        public float GetRemainingDistance(int nextNodeIndex, Float2 currentPosition)
        {
            if (nextNodeIndex < 0 || nextNodeIndex >= _nodes.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(nextNodeIndex));
            }

            float remainingDistance = Float2.Distance(currentPosition, _nodes[nextNodeIndex].Position);
            for (int i = nextNodeIndex; i < _nodes.Length - 1; i++)
            {
                remainingDistance += Float2.Distance(_nodes[i].Position, _nodes[i + 1].Position);
            }

            return remainingDistance;
        }
    }
}
