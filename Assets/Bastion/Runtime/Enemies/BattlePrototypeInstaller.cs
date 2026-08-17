using System;
using System.Collections.Generic;
using System.Linq;
using Bastion.Core.Grid;
using Bastion.Gameplay.Battle;
using Bastion.Gameplay.Enemies;
using Bastion.Gameplay.Levels;
using Bastion.Runtime.Battle;
using Bastion.Runtime.Levels;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bastion.Runtime.Enemies
{
    [DefaultExecutionOrder(-9000)]
    public sealed class BattlePrototypeInstaller : MonoBehaviour
    {
        private static BattlePrototypeInstaller _instance;

        [SerializeField] private GameObject drifterPrefab;
        [SerializeField] private GameObject rusherPrefab;
        [SerializeField] private Material rusherTrailMaterial;
        [SerializeField] private Material rusherImpactMaterial;
        [SerializeField] private GameObject pathfinderPrefab;
        [SerializeField] private Transform enemyRoot;
        [SerializeField] private Transform agentRoot;
        [SerializeField] private BattleHudPresenter hud;
        [SerializeField] private DeploymentInputController deploymentInput;
        [SerializeField] private BattleControlPresenter controls;
        [SerializeField] private Camera battleCamera;
        [SerializeField] private RouteTelegraphView routeTelegraph;
        [SerializeField] private LevelDefinitionAsset levelDefinition;
        [SerializeField] private float worldY = 0.2f;

        private readonly Dictionary<int, EnemyView> _enemyViews = new Dictionary<int, EnemyView>();
        private readonly List<PathfinderView> _retiringPathfinderViews = new List<PathfinderView>();
        private BattleSession _session;
        private BattleRunner _runner;
        private PathfinderView _pathfinderView;
        private bool _observedBlockedEnemy;
        private bool _restartRequested;

        internal BattleOutcome Outcome => _session?.State.Outcome ?? BattleOutcome.Running;
        internal int Life => _session?.State.Life ?? 0;
        internal bool ObservedBlockedEnemy => _observedBlockedEnemy;
        internal bool TryDeployForTests(GridCoord cell, GridDirection direction) =>
            _session != null && _session.TryQueueDeploy(cell, direction);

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
            if (enemyRoot == null || agentRoot == null || drifterPrefab == null ||
                pathfinderPrefab == null ||
                hud == null || deploymentInput == null || battleCamera == null ||
                routeTelegraph == null || !routeTelegraph.IsConfigured)
            {
                Debug.LogError("BattlePrototypeInstaller requires combat prefabs, roots, HUD, deployment input, camera, and route telegraph.", this);
                enabled = false;
                return;
            }
            if (float.IsNaN(worldY) || float.IsInfinity(worldY))
            {
                Debug.LogError("BattlePrototypeInstaller requires a finite world Y.", this);
                enabled = false;
                return;
            }
            if (!deploymentInput.IsConfigured || !hud.IsConfigured ||
                controls == null || !controls.IsConfigured)
            {
                Debug.LogError("BattlePrototypeInstaller requires configured deployment input and HUD references.", this);
                enabled = false;
                return;
            }
            if (levelDefinition == null)
            {
                Debug.LogError("BattlePrototypeInstaller requires a serialized LevelDefinitionAsset to configure the battle map.", this);
                enabled = false;
                return;
            }

            LevelDefinitionData levelData = levelDefinition.ToData();
            LevelValidationResult validation = LevelDefinitionValidator.Validate(
                levelData, Array.Empty<string>());
            if (validation.HasErrors)
            {
                Debug.LogError("BattlePrototypeInstaller level '" + levelDefinition.LevelId + "' is invalid: " +
                    string.Join("; ", validation.Errors.Select(error => error.Code + ": " + error.Message)), this);
                enabled = false;
                return;
            }

            bool requiresRusher = levelData.Waves.Any(wave => wave.SpawnGroups.Any(
                group => group.EnemyKind == EnemyKind.Rusher));
            if (requiresRusher && !HasValidRusherPrefabContract())
            {
                Debug.LogError(
                    "BattlePrototypeInstaller requires a complete serialized Rusher prefab contract for this level.",
                    this);
                enabled = false;
                return;
            }

            BattleRules rules = LevelDefinitionCompiler.CompileRules(levelData, validation);

            BattleRunner[] runners = FindObjectsOfType<BattleRunner>();
            if (runners.Length == 0)
            {
                _runner = gameObject.AddComponent<BattleRunner>();
                _runner.Initialize(30);
            }
            else if (runners.Length == 1 && runners[0].isActiveAndEnabled &&
                     runners[0].IsInitialized && !runners[0].IsFaulted)
            {
                _runner = runners[0];
            }
            else
            {
                Debug.LogError("BattlePrototypeInstaller requires one active initialized non-faulted BattleRunner.", this);
                enabled = false;
                return;
            }

            _runner.ResetForNewBattle();

            try
            {
                _session = new BattleSession(rules);
                deploymentInput.Bind(_session, battleCamera);
                routeTelegraph.Bind(_session, _runner);
                hud.Bind(_session, deploymentInput);
                controls.Bind(_runner, _session, SetBattleInteraction, RequestRestart);
                _runner.Tick += OnBattleTick;
                _restartRequested = false;
            }
            catch
            {
                enabled = false;
                CleanupRuntime();
                throw;
            }
        }

        private bool HasValidRusherPrefabContract()
        {
            return HasValidRusherPrefabContract(rusherPrefab);
        }

        internal static bool HasValidRusherPrefabContract(GameObject prefab)
        {
            if (prefab == null)
                return false;

            EnemyView view = prefab.GetComponent<EnemyView>();
            RusherEffectView effect = prefab.GetComponent<RusherEffectView>();
            Transform visual = prefab.transform.Find("VisualRoot");
            Transform effectRoot = visual != null ? visual.Find("RushEffectRoot") : null;
            return view != null &&
                effect != null &&
                visual != null &&
                effectRoot != null &&
                effect.TrailRenderer != null &&
                effect.FlashRenderer != null &&
                effect.TrailMaterial != null &&
                effect.ImpactMaterial != null;
        }

        private void OnBattleTick(long _, double __)
        {
            if (this == null || !isActiveAndEnabled || _session == null)
                return;
            IReadOnlyList<BattlePresentationResult> results = _session.Tick();
            for (int index = 0; index < _session.State.Enemies.Count; index++)
                _observedBlockedEnemy |= _session.State.Enemies[index].IsBlocked;
            SyncEnemyViews();
            if (_session.State.Pathfinder.IsDeployed)
                SyncPathfinderView();
            PresentResults(results);
            if (!_session.State.Pathfinder.IsDeployed && _pathfinderView != null)
                SyncPathfinderView();
        }

        private void SetBattleInteraction(bool enabled)
        {
            hud.SetInteractionEnabled(enabled);
            deploymentInput.SetInteractionEnabled(enabled);
        }

        private bool RequestRestart()
        {
            if (_restartRequested || _runner == null || !_runner.IsInitialized || _runner.IsFaulted)
                return false;

            Scene scene = gameObject.scene;
            if (!scene.IsValid() || string.IsNullOrWhiteSpace(scene.name) ||
                !Application.CanStreamedLevelBeLoaded(scene.name))
            {
                Debug.LogError("BattlePrototype retry requires a loadable active battle scene.", this);
                return false;
            }

            _restartRequested = true;
            SceneManager.LoadScene(scene.name, LoadSceneMode.Single);
            return true;
        }

        private void PresentResults(IReadOnlyList<BattlePresentationResult> results)
        {
            for (int index = 0; index < results.Count; index++)
            {
                BattlePresentationResult result = results[index];
                if (result.Kind == BattlePresentationResultKind.PathfinderSkillActivated)
                {
                    _pathfinderView?.PresentRepair();
                }
                else if (result.Kind == BattlePresentationResultKind.RusherImpactResolved)
                {
                    EnemyView view;
                    if (_enemyViews.TryGetValue(result.EnemySequence, out view))
                        view.PresentRusherImpact(result.Damage);
                }
                else if (result.Kind == BattlePresentationResultKind.DamageResolved)
                {
                    if (_pathfinderView != null)
                        _pathfinderView.PlayAttack();

                    EnemyView view;
                    BattleEnemy enemy = FindEnemy(result.EnemySequence);
                    if (enemy == null || !enemy.IsAlive ||
                        !_enemyViews.TryGetValue(result.EnemySequence, out view))
                        continue;

                    var pathfinderCenter = _session.Rules.Map.Grid.GetWorldCenter(_session.State.Pathfinder.Cell);
                    Vector3 recoilDirection = new Vector3(
                        enemy.Position.X - pathfinderCenter.X,
                        0f,
                        enemy.Position.Y - pathfinderCenter.Y);
                    if (recoilDirection.sqrMagnitude < 0.0001f)
                    {
                        recoilDirection = Quaternion.Euler(
                            0f, (int)_session.State.Pathfinder.Facing * 90f, 0f) * Vector3.forward;
                    }
                    else
                    {
                        recoilDirection.Normalize();
                    }

                    view.PresentDamage(recoilDirection);
                    view.RefreshHealth();
                }
                else if (result.Kind == BattlePresentationResultKind.EnemyDamageResolved)
                {
                    EnemyView attackerView;
                    BattleEnemy attacker = FindEnemy(result.EnemySequence);
                    if (attacker == null || !attacker.IsAlive ||
                        !_enemyViews.TryGetValue(result.EnemySequence, out attackerView))
                        continue;

                    var pathfinderCenter = _session.Rules.Map.Grid.GetWorldCenter(_session.State.Pathfinder.Cell);
                    Vector3 attackDirection = new Vector3(
                        pathfinderCenter.X - attacker.Position.X,
                        0f,
                        pathfinderCenter.Y - attacker.Position.Y);
                    if (attackDirection.sqrMagnitude > 0.0001f)
                    {
                        attackDirection.Normalize();
                    }
                    else
                    {
                        attackDirection = -(
                            Quaternion.Euler(
                                0f, (int)_session.State.Pathfinder.Facing * 90f, 0f) *
                            Vector3.forward);
                    }

                    attackerView.PresentAttack(attackDirection);
                    if (_pathfinderView != null)
                        _pathfinderView.PresentDamage(attackDirection);
                }
                else if (result.Kind == BattlePresentationResultKind.PathfinderDefeated)
                {
                    PresentPathfinderDefeat();
                }
                else if (result.Kind == BattlePresentationResultKind.EnemyDied ||
                         result.Kind == BattlePresentationResultKind.EnemyLeaked)
                {
                    EnemyView view;
                    if (!_enemyViews.TryGetValue(result.EnemySequence, out view))
                        continue;
                    Destroy(view.gameObject);
                    _enemyViews.Remove(result.EnemySequence);
                }
            }
        }

        private void PresentPathfinderDefeat()
        {
            PathfinderView retiringView = _pathfinderView;
            _pathfinderView = null;
            if (retiringView == null)
                return;

            _retiringPathfinderViews.Add(retiringView);
            retiringView.PlayDefeat(() =>
            {
                _retiringPathfinderViews.Remove(retiringView);
                if (retiringView != null)
                    Destroy(retiringView.gameObject);
            });
        }

        private BattleEnemy FindEnemy(int sequence)
        {
            for (int index = 0; index < _session.State.Enemies.Count; index++)
            {
                BattleEnemy enemy = _session.State.Enemies[index];
                if (enemy.Sequence == sequence)
                    return enemy;
            }
            return null;
        }

        private void SyncEnemyViews()
        {
            for (int index = 0; index < _session.State.Enemies.Count; index++)
            {
                BattleEnemy enemy = _session.State.Enemies[index];
                if (!enemy.IsAlive)
                    continue;
                if (_enemyViews.ContainsKey(enemy.Sequence))
                    continue;
                GameObject prefab = enemy.EnemyKind == EnemyKind.Drifter
                    ? drifterPrefab
                    : enemy.EnemyKind == EnemyKind.Rusher ? rusherPrefab : null;
                if (prefab == null)
                {
                    Debug.LogError(
                        "BattlePrototypeInstaller cannot select an enemy prefab for kind " +
                        enemy.EnemyKind + ".", this);
                    continue;
                }

                GameObject instance = Instantiate(prefab, enemyRoot);
                instance.name = (enemy.EnemyKind == EnemyKind.Rusher ? "Rusher-" : "Drifter-") +
                    enemy.Sequence;
                EnemyView view = instance.GetComponent<EnemyView>();
                if (view == null)
                {
                    if (enemy.EnemyKind == EnemyKind.Rusher)
                    {
                        Debug.LogError(
                            "BattlePrototypeInstaller cannot find EnemyView on Rusher prefab.",
                            this);
                        continue;
                    }

                    view = instance.AddComponent<EnemyView>();
                }

                view.Bind(enemy, worldY, _runner, rusherTrailMaterial, rusherImpactMaterial);
                _enemyViews.Add(enemy.Sequence, view);
            }
        }

        private void SyncPathfinderView()
        {
            if (!_session.State.Pathfinder.IsDeployed)
            {
                if (_pathfinderView != null) Destroy(_pathfinderView.gameObject);
                _pathfinderView = null;
                return;
            }

            if (_pathfinderView == null)
            {
                GameObject pathfinder = Instantiate(pathfinderPrefab, agentRoot);
                _pathfinderView = pathfinder.GetComponent<PathfinderView>() ?? pathfinder.AddComponent<PathfinderView>();
                _pathfinderView.Bind(
                    _session.State.Pathfinder, worldY, _session.Rules.Map.Grid, _runner, hud.ToggleOperatorDetail);
            }
            else
            {
                _pathfinderView.Refresh();
            }
        }

        private void OnDisable()
        {
            if (!Application.isPlaying)
                return;
            CleanupRuntime();
        }

        private void CleanupRuntime()
        {
            if (controls != null && controls.IsConfigured) controls.Unbind();
            if (hud != null) hud.Unbind();
            if (deploymentInput != null) deploymentInput.Unbind();
            if (routeTelegraph != null) routeTelegraph.Unbind();
            if (_runner != null)
                _runner.Tick -= OnBattleTick;
            foreach (EnemyView view in _enemyViews.Values)
                if (view != null) Destroy(view.gameObject);
            _enemyViews.Clear();
            for (int index = 0; index < _retiringPathfinderViews.Count; index++)
            {
                PathfinderView view = _retiringPathfinderViews[index];
                if (view != null) Destroy(view.gameObject);
            }
            _retiringPathfinderViews.Clear();
            if (_pathfinderView != null) Destroy(_pathfinderView.gameObject);
            _pathfinderView = null;
            _session = null;
            _observedBlockedEnemy = false;
            _restartRequested = false;
            _runner = null;
            if (_instance == this)
                _instance = null;
        }

    }
}
