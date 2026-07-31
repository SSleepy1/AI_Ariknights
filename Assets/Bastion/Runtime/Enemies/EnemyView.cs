using System;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    public sealed class EnemyView : MonoBehaviour
    {
        private EnemyRuntimeState _state;
        private float _worldY;
        private BattleEnemy _enemy;

        public void Bind(EnemyRuntimeState state, float worldY)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (float.IsNaN(worldY) || float.IsInfinity(worldY))
                throw new ArgumentOutOfRangeException(nameof(worldY));

            _state = state;
            _enemy = null;
            _worldY = worldY;
            Refresh();
        }

        public void Bind(BattleEnemy enemy, float worldY)
        {
            if (enemy == null)
                throw new ArgumentNullException(nameof(enemy));
            _enemy = enemy;
            Bind(enemy.RuntimeState, worldY);
            _enemy = enemy;
        }

        public void Bind(BattleEnemy enemy)
        {
            if (enemy == null)
                throw new ArgumentNullException(nameof(enemy));
            Bind(enemy, _worldY);
        }

        public void Refresh()
        {
            if (_state == null)
                return;

            transform.position = new Vector3(_state.Position.X, _worldY, _state.Position.Y);
        }

        public void RefreshHealth() { }

        public void PresentDamage(int damage)
        {
            if (_state != null)
                Refresh();
        }

        private void LateUpdate()
        {
            Refresh();
        }
    }
}
