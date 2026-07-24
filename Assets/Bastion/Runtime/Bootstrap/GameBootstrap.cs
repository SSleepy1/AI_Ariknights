using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Bootstrap
{
    [DefaultExecutionOrder(-10000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private BattleRunner battleRunner;

        private void Awake()
        {
            if (battleRunner == null)
            {
                Debug.LogError("GameBootstrap requires a BattleRunner reference.", this);
                enabled = false;
                return;
            }

            DontDestroyOnLoad(gameObject);
            battleRunner.Initialize(30);
        }
    }
}
