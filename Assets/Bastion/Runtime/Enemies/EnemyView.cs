using System;
using Bastion.Gameplay.Enemies;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class EnemyView : MonoBehaviour
    {
        private EnemyRuntimeState _state;
        private float _worldY;

        public void Bind(EnemyRuntimeState state, float worldY)
        {
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _worldY = worldY;
            Refresh();
        }

        public void Refresh()
        {
            if (_state == null)
                return;

            transform.position = new Vector3(_state.Position.X, _worldY, _state.Position.Y);
        }

        private void LateUpdate()
        {
            Refresh();
        }
    }
}
