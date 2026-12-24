using System.Collections;
using UnityEngine;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Minimal UI root skeleton coordinating fade overlays and view visibility (T-105 / Architecture 7.5).
    /// Full views are wired in T-501.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        [SerializeField] private ScreenFader _fader;
        [SerializeField] private GameObject _mainMenuRoot;
        [SerializeField] private GameObject _hudRoot;
        [SerializeField] private GameObject _pauseRoot;
        [SerializeField] private GameObject _levelCompleteRoot;
        [SerializeField] private GameObject _endingRoot;

        public ScreenFader Fader => _fader;

        public IEnumerator FadeTo(float targetAlpha, float seconds)
        {
            if (_fader == null)
            {
                yield break;
            }

            yield return _fader.FadeTo(targetAlpha, seconds);
        }

        public void SetAlphaImmediate(float alpha)
        {
            if (_fader != null)
            {
                _fader.SetAlphaImmediate(alpha);
            }
        }

        public void ShowMainMenu()
        {
            SetViewStates(mainMenu: true, hud: false, pause: false, levelComplete: false, ending: false);
        }

        public void ShowHud()
        {
            SetViewStates(mainMenu: false, hud: true, pause: false, levelComplete: false, ending: false);
        }

        public void ShowPause()
        {
            SetViewStates(mainMenu: false, hud: true, pause: true, levelComplete: false, ending: false);
        }

        public void ShowLevelComplete()
        {
            SetViewStates(mainMenu: false, hud: false, pause: false, levelComplete: true, ending: false);
        }

        public void ShowEnding()
        {
            SetViewStates(mainMenu: false, hud: false, pause: false, levelComplete: false, ending: true);
        }

        public void HideAll()
        {
            SetViewStates(mainMenu: false, hud: false, pause: false, levelComplete: false, ending: false);
        }

        private void SetViewStates(bool mainMenu, bool hud, bool pause, bool levelComplete, bool ending)
        {
            SetActiveSafe(_mainMenuRoot, mainMenu);
            SetActiveSafe(_hudRoot, hud);
            SetActiveSafe(_pauseRoot, pause);
            SetActiveSafe(_levelCompleteRoot, levelComplete);
            SetActiveSafe(_endingRoot, ending);
        }

        private static void SetActiveSafe(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }
    }
}
