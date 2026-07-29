using System;
using System.Collections;
using Bastion.Runtime.Battle;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bastion.Runtime.Bootstrap
{
    [DefaultExecutionOrder(-10000)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        private static GameBootstrap _instance;

        [SerializeField] private BattleRunner battleRunner;
        [SerializeField] private string startupSceneName;

        [System.NonSerialized] private bool _startupSceneRequested;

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

            string activeSceneName = SceneManager.GetActiveScene().name;
            if (!_startupSceneRequested && ShouldLoadStartupScene(startupSceneName, activeSceneName))
            {
                _startupSceneRequested = true;
                StartCoroutine(LoadStartupSceneAfterInitialization());
            }
        }

        private IEnumerator LoadStartupSceneAfterInitialization()
        {
            yield return null;

            string activeSceneName = SceneManager.GetActiveScene().name;
            if (!ShouldLoadStartupScene(startupSceneName, activeSceneName))
            {
                _startupSceneRequested = false;
                yield break;
            }

            LoadStartupScene(sceneName => SceneManager.LoadScene(sceneName, LoadSceneMode.Single));
        }

        private void LoadStartupScene(Action<string> loadScene)
        {
            try
            {
                loadScene(startupSceneName);
            }
            catch
            {
                _startupSceneRequested = false;
                throw;
            }
        }

        private static bool ShouldLoadStartupScene(string targetSceneName, string activeSceneName)
        {
            return !string.IsNullOrWhiteSpace(targetSceneName)
                && activeSceneName == "Bootstrap"
                && targetSceneName != activeSceneName;
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }
    }
}
