using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Full-screen unscaled fade overlay used for scene transitions and respawns.
    /// </summary>
    public sealed class ScreenFader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private Image _fadeImage;

        private float _currentAlpha;

        public float Alpha => _currentAlpha;

        private void Awake()
        {
            if (_canvasGroup == null)
            {
                TryGetComponent(out _canvasGroup);
            }

            if (_fadeImage == null)
            {
                TryGetComponent(out _fadeImage);
            }

            ApplyAlpha(_currentAlpha);
        }

        public void SetAlphaImmediate(float alpha)
        {
            _currentAlpha = Mathf.Clamp01(alpha);
            ApplyAlpha(_currentAlpha);
        }

        public IEnumerator FadeTo(float targetAlpha, float durationSeconds)
        {
            targetAlpha = Mathf.Clamp01(targetAlpha);
            if (durationSeconds <= 0.001f)
            {
                SetAlphaImmediate(targetAlpha);
                yield break;
            }

            float startAlpha = _currentAlpha;
            float elapsed = 0f;

            while (elapsed < durationSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / durationSeconds);
                _currentAlpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                ApplyAlpha(_currentAlpha);
                yield return null;
            }

            _currentAlpha = targetAlpha;
            ApplyAlpha(_currentAlpha);
        }

        private void ApplyAlpha(float alpha)
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = alpha;
                _canvasGroup.blocksRaycasts = alpha > 0.01f;
                _canvasGroup.interactable = false;
            }
            else if (_fadeImage != null)
            {
                Color c = _fadeImage.color;
                c.a = alpha;
                _fadeImage.color = c;
                _fadeImage.raycastTarget = alpha > 0.01f;
            }
        }
    }
}
