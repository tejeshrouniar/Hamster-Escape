using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

#pragma warning disable UAL0010, UAL0013

namespace HamsterEscape.Core
{
    /// <summary>
    /// Applies Android/iOS frame pacing, sleep prevention, WebGL/itch.io safety guards,
    /// safe tactile mobile haptics, and Input System multi-touch setup before the first scene loads.
    /// Leaves desktop/editor vSync and sleep timeout untouched.
    /// </summary>
    public static class MobilePerformanceBootstrap
    {
        private static float _lastHapticTime = -10f;
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject _vibrator;
        private static bool _vibratorResolved;
        private static bool _hasCreateOneShot;
        private static AndroidJavaClass _vibrationEffectClass;
#endif

        public static bool IsTouchCapablePlatform => Application.isMobilePlatform || Touchscreen.current != null;
        public static bool IsWebGL => Application.platform == RuntimePlatform.WebGLPlayer;
        public static bool HapticsEnabled { get; set; } = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            ApplyMobileSettings();
        }

        public static void ApplyMobileSettings()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            // Browser requestAnimationFrame drives pacing best on itch.io WebGL builds.
            Application.targetFrameRate = -1;
#else
            if (Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;

#if ENABLE_LEGACY_INPUT_MANAGER
                Input.multiTouchEnabled = true;
#endif
            }
#endif

            EnsureEnhancedTouchEnabled();
        }

        public static void EnsureEnhancedTouchEnabled()
        {
            if (IsTouchCapablePlatform)
            {
                if (!EnhancedTouchSupport.enabled)
                {
                    EnhancedTouchSupport.Enable();
                }
            }
        }

        /// <summary>
        /// Triggers a crisp, cooldown-gated tactile bump on mobile devices.
        /// Safe no-op on Desktop, Editor, and WebGL/itch.io.
        /// </summary>
        public static void TriggerHaptic(bool strong = false)
        {
            if (!HapticsEnabled)
            {
                return;
            }

            float now = Time.unscaledTime;
            if (now - _lastHapticTime < 0.06f)
            {
                return;
            }

            _lastHapticTime = now;

#if UNITY_ANDROID && !UNITY_EDITOR
            TriggerAndroidHaptic(strong ? 38L : 18L, strong ? 180 : 95, strong);
#elif UNITY_IOS && !UNITY_EDITOR
            if (strong)
            {
                Handheld.Vibrate();
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void TriggerAndroidHaptic(long milliseconds, int amplitude, bool fallbackLegacy)
        {
            try
            {
                if (!_vibratorResolved)
                {
                    _vibratorResolved = true;
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    {
                        if (activity != null)
                        {
                            _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                        }
                    }

                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        int sdkInt = version.GetStatic<int>("SDK_INT");
                        if (sdkInt >= 26)
                        {
                            _vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect");
                            _hasCreateOneShot = _vibrationEffectClass != null;
                        }
                    }
                }

                if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator"))
                {
                    return;
                }

                if (_hasCreateOneShot && _vibrationEffectClass != null)
                {
                    using (var effect = _vibrationEffectClass.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, amplitude))
                    {
                        _vibrator.Call("vibrate", effect);
                    }
                }
                else
                {
                    _vibrator.Call("vibrate", milliseconds);
                }
            }
            catch (System.Exception)
            {
                if (fallbackLegacy)
                {
                    Handheld.Vibrate();
                }
            }
        }
#endif
    }
}
