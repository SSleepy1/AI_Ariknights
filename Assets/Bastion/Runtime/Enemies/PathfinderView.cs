using System;
using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class PathfinderView : MonoBehaviour
    {
        private PathfinderRuntimeState _state;
        private float _worldY;

        public void Bind(PathfinderRuntimeState state, float worldY)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            if (float.IsNaN(worldY) || float.IsInfinity(worldY))
                throw new ArgumentOutOfRangeException(nameof(worldY));
            _worldY = worldY;
            Refresh();
        }

        public void Refresh()
        {
            if (_state == null || !_state.IsDeployed)
                return;

            var center = BattleGrid.GetWorldCenter(_state.Cell);
            transform.position = new Vector3(center.X, _worldY, center.Y);
            transform.rotation = Quaternion.Euler(0f, (int)_state.Facing * 90f, 0f);
        }

        public void PlayAttack()
        {
            // ponytail: visual attack swing deferred until presentation polish is needed.
        }

        private void LateUpdate() => Refresh();
    }
}
