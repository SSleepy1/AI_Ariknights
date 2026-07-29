using Bastion.Core.Math;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Pathing;
using Bastion.Runtime.Battle;
using UnityEngine;

namespace Bastion.Runtime.Enemies
{
    [DefaultExecutionOrder(-9000)]
    public sealed class BattlePrototypeInstaller : MonoBehaviour
    {
        private static BattlePrototypeInstaller _instance;

        [SerializeField] private GameObject drifterPrefab;
        [SerializeField] private Transform enemyRoot;
        [SerializeField, Min(0.01f)] private float moveSpeed = 1.5f;
        [SerializeField] private float worldY = 0.2f;

        private readonly EnemyMovementSystem _movementSystem = new EnemyMovementSystem();
        private BattleRunner _runner;
        private EnemyRuntimeState _enemy;
        private EnemyView _view;

        public bool HasActiveEnemy => _enemy != null && _enemy.State != EnemyMovementState.Reached;
        public EnemyMovementState? ActiveEnemyState => _enemy?.State;
        public Vector3? ActiveViewPosition => _view != null ? _view.transform.position : (Vector3?)null;

        private void OnEnable()
        {
            if (!Application.isPlaying)
                return;

            if (_instance != null && _instance != this)
            {
                Debug.LogError("BattlePrototype only supports one installer.", this);
                enabled = false;
                return;
            }

            _instance = this;
            if (enemyRoot == null || drifterPrefab == null)
            {
                Debug.LogError("BattlePrototypeInstaller requires an enemy root and Drifter prefab.", this);
                enabled = false;
                return;
            }

            if (moveSpeed <= 0f || float.IsNaN(moveSpeed) || float.IsInfinity(moveSpeed))
            {
                Debug.LogError("BattlePrototypeInstaller requires a finite positive move speed.", this);
                enabled = false;
                return;
            }

            BattleRunner[] runners = FindObjectsOfType<BattleRunner>();
            if (runners.Length != 1 || !runners[0].isActiveAndEnabled ||
                !runners[0].IsInitialized || runners[0].IsFaulted)
            {
                Debug.LogError(
                    "BattlePrototypeInstaller requires one active initialized non-faulted BattleRunner.",
                    this);
                enabled = false;
                return;
            }

            GameObject instance = null;
            try
            {
                _runner = runners[0];
                _enemy = new EnemyRuntimeState(CreateDemoPath(), moveSpeed);
                instance = Instantiate(drifterPrefab, enemyRoot);
                instance.name = "Drifter";
                _view = instance.GetComponent<EnemyView>() ?? instance.AddComponent<EnemyView>();
                _view.Bind(_enemy, worldY);
                _runner.Tick += OnBattleTick;
            }
            catch
            {
                enabled = false;
                CleanupRuntime(instance);
                throw;
            }
        }

        private void OnBattleTick(long _, double tickDuration)
        {
            if (this == null || !isActiveAndEnabled || _enemy == null)
                return;

            _movementSystem.Advance(_enemy, tickDuration);
            if (_enemy.State != EnemyMovementState.Reached)
                return;

            CleanupRuntime(clearEnemy: false, releaseInstance: false);
        }

        private void OnDisable()
        {
            if (!Application.isPlaying)
                return;

            CleanupRuntime();
        }

        private void CleanupRuntime(
            GameObject spawned = null,
            bool clearEnemy = true,
            bool releaseInstance = true)
        {
            if (_runner != null)
                _runner.Tick -= OnBattleTick;
            if (_view != null)
                Destroy(_view.gameObject);
            else if (spawned != null)
                Destroy(spawned);
            _view = null;
            if (clearEnemy)
                _enemy = null;
            _runner = null;
            if (releaseInstance && _instance == this)
                _instance = null;
        }

        private static BattlePath CreateDemoPath()
        {
            return new BattlePath("battle-prototype", new[]
            {
                PathNode.Move(new Float2(-6f, -0.75f)),
                PathNode.Move(new Float2(-1.5f, -0.75f)),
                PathNode.Stop(new Float2(-1.5f, -0.75f), 1f),
                PathNode.Move(new Float2(-1.5f, 0.75f)),
                PathNode.Move(new Float2(6f, 0.75f))
            });
        }
    }
}
