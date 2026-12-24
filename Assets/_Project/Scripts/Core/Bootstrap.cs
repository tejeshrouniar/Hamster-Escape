using UnityEngine;

namespace HamsterEscape.Core
{
    /// <summary>
    /// Entry point component in the Bootstrap scene; hands control to GameManager.LoadMainMenu().
    /// </summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] private GameManager _appRootPrefab;
        [SerializeField] private bool _loadMainMenuOnStart = true;

        private void Start()
        {
            if (GameManager.Instance == null && _appRootPrefab != null)
            {
                Instantiate(_appRootPrefab);
            }

            if (_loadMainMenuOnStart && GameManager.Instance != null)
            {
                GameManager.Instance.LoadMainMenu();
            }
        }
    }
}
