using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Bootstrap
{
    [DefaultExecutionOrder(-10000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap _instance;

        [SerializeField] private BattleRunner battleRunner;

        private void OnEnable()
        {
            TryClaimInstance();
        }

        private void TryClaimInstance()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (battleRunner == null)
            {
                Debug.LogError("GameBootstrap requires a BattleRunner reference.", this);
                enabled = false;
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            if (!battleRunner.IsInitialized)
                battleRunner.Initialize(30);
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }
    }
}
