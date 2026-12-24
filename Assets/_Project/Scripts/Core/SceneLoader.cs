using System;
using System.Collections;
using HamsterEscape.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HamsterEscape.Core
{
    /// <summary>
    /// Single owner of SceneManager.LoadSceneAsync calls (Architecture 7.2).
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        private bool _isLoading;

        public bool IsLoading => _isLoading;

        public event Action<string, float> LoadProgress;
        public event Action<string> LoadCompleted;

        public void LoadScene(string sceneName, GameConfig config, Action onLoaded = null)
        {
            if (_isLoading)
            {
                Debug.LogWarning($"[SceneLoader] Ignoring load of '{sceneName}' because another load is active.", this);
                return;
            }

            if (config != null && !config.IsKnownScene(sceneName))
            {
                Debug.LogError($"[SceneLoader] Unknown scene '{sceneName}' not registered in GameConfig.", this);
                return;
            }

            StartCoroutine(LoadRoutine(sceneName, onLoaded));
        }

        public IEnumerator LoadRoutine(string sceneName, Action onLoaded = null)
        {
            if (_isLoading)
            {
                Debug.LogWarning($"[SceneLoader] Ignoring LoadRoutine for '{sceneName}' because another load is active.", this);
                yield break;
            }

            _isLoading = true;
            LoadProgress?.Invoke(sceneName, 0f);

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            if (op == null)
            {
                _isLoading = false;
                Debug.LogError($"[SceneLoader] SceneManager.LoadSceneAsync returned null for '{sceneName}'.", this);
                yield break;
            }

            op.allowSceneActivation = true;
            while (!op.isDone)
            {
                float progress = Mathf.Clamp01(op.progress / 0.9f);
                LoadProgress?.Invoke(sceneName, progress);
                yield return null;
            }

            _isLoading = false;
            LoadProgress?.Invoke(sceneName, 1f);
            LoadCompleted?.Invoke(sceneName);
            onLoaded?.Invoke();
        }
    }
}
