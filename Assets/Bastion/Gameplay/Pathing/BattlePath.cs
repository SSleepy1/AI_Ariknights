using System;
using System.Collections.Generic;
using Bastion.Core.Math;

namespace Bastion.Gameplay.Pathing
{
    public sealed class BattlePath
    {
        private readonly PathNode[] _nodes;
        private readonly float[] _suffixDistances;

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
                else if (i == 0)
                {
                    throw new ArgumentException("Path must start with a move node.", nameof(nodes));
                }
                else if (!node.Position.Equals(_nodes[i - 1].Position))
                {
                    throw new ArgumentException("Stop nodes must use the preceding node position.", nameof(nodes));
                }
            }

            if (moveNodeCount < 2)
            {
                throw new ArgumentException("Path must contain at least two move nodes.", nameof(nodes));
            }

            _suffixDistances = new float[_nodes.Length];
            for (int i = _nodes.Length - 2; i >= 0; i--)
            {
                float segmentDistance = Float2.Distance(_nodes[i].Position, _nodes[i + 1].Position);
                if (!IsFinite(segmentDistance))
                {
                    throw new ArgumentException("Path segment distance must be finite.", nameof(nodes));
                }

                float suffixDistance = segmentDistance + _suffixDistances[i + 1];
                if (!IsFinite(suffixDistance))
                {
                    throw new ArgumentException("Path total distance must be finite.", nameof(nodes));
                }

                _suffixDistances[i] = suffixDistance;
            }

            TotalDistance = _suffixDistances[0];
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

            if (!IsFinite(currentPosition.X) || !IsFinite(currentPosition.Y))
            {
                throw new ArgumentOutOfRangeException(nameof(currentPosition));
            }

            float leadingDistance = Float2.Distance(currentPosition, _nodes[nextNodeIndex].Position);
            if (!IsFinite(leadingDistance))
            {
                throw new ArgumentException("Remaining path distance must be finite.", nameof(currentPosition));
            }

            float remainingDistance = leadingDistance + _suffixDistances[nextNodeIndex];
            if (!IsFinite(remainingDistance))
            {
                throw new InvalidOperationException("Remaining path distance must be finite.");
            }

            return remainingDistance;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
