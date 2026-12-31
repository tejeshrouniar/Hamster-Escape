using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

namespace HamsterEscape.Core
{
    /// <summary>
    /// Applies Android/iOS frame pacing, sleep prevention, and Input System multi-touch setup
    /// before the first scene loads. Leaves desktop/editor vSync and sleep timeout untouched.
    /// </summary>
    public static class MobilePerformanceBootstrap
    {
        public static bool IsTouchCapablePlatform => Application.isMobilePlatform || Touchscreen.current != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            ApplyMobileSettings();
        }

        public static void ApplyMobileSettings()
        {
            if (Application.isMobilePlatform)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;

#if ENABLE_LEGACY_INPUT_MANAGER
                Input.multiTouchEnabled = true;
#endif
            }

            EnsureEnhancedTouchEnabled();
        }

        public static void EnsureEnhancedTouchEnabled()
        {
            if (Application.isMobilePlatform || Touchscreen.current != null)
            {
                if (!EnhancedTouchSupport.enabled)
                {
                    EnhancedTouchSupport.Enable();
                }
            }
        }
    }
}
