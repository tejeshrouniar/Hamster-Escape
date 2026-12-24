using HamsterEscape.Core;
using HamsterEscape.Data;
using HamsterEscape.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HamsterEscape.UI
{
    /// <summary>
    /// Lightweight vertical-slice HUD using built-in UGUI Text (no external font import required).
    /// Displays level title, seed counter, active contextual prompt, caption, chew bar, and controls strip.
    /// </summary>
    public sealed class MinimalHudView : MonoBehaviour
    {
        [SerializeField] private Text _titleText;
        [SerializeField] private Text _seedText;
        [SerializeField] private Text _promptText;
        [SerializeField] private Text _captionText;
        [SerializeField] private Image _chewBarFill;
        [SerializeField] private GameObject _chewBarRoot;
        [SerializeField] private GameObject _completeBanner;
        [SerializeField] private PlayerChewer _chewer;

        private float _captionTimer;

        public void Configure(
            Text titleText,
            Text seedText,
            Text promptText,
            Text captionText,
            Image chewBarFill,
            GameObject chewBarRoot,
            GameObject completeBanner,
            PlayerChewer chewer,
            string initialTitle)
        {
            _titleText = titleText;
            _seedText = seedText;
            _promptText = promptText;
            _captionText = captionText;
            _chewBarFill = chewBarFill;
            _chewBarRoot = chewBarRoot;
            _completeBanner = completeBanner;
            _chewer = chewer;

            if (_titleText != null)
            {
                _titleText.text = initialTitle;
            }
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SeedCollected += HandleSeedCollected;
                GameManager.Instance.CaptionRequested += HandleCaptionRequested;
                GameManager.Instance.StateChanged += HandleStateChanged;
                if (GameManager.Instance.Prompts != null)
                {
                    GameManager.Instance.Prompts.PromptChanged += HandlePromptChanged;
                    HandlePromptChanged(GameManager.Instance.Prompts.CurrentPrompt);
                }
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SeedCollected -= HandleSeedCollected;
                GameManager.Instance.CaptionRequested -= HandleCaptionRequested;
                GameManager.Instance.StateChanged -= HandleStateChanged;
                if (GameManager.Instance.Prompts != null)
                {
                    GameManager.Instance.Prompts.PromptChanged -= HandlePromptChanged;
                }
            }
        }

        private void Update()
        {
            if (_chewer != null && _chewBarFill != null && _chewBarRoot != null)
            {
                float progress = _chewer.Progress;
                bool show = progress > 0.01f;
                if (_chewBarRoot.activeSelf != show)
                {
                    _chewBarRoot.SetActive(show);
                }

                if (show)
                {
                    _chewBarFill.fillAmount = progress;
                }
            }

            if (_captionTimer > 0f)
            {
                _captionTimer -= Time.unscaledDeltaTime;
                if (_captionTimer <= 0f && _captionText != null)
                {
                    _captionText.text = string.Empty;
                }
            }
        }

        private void HandleSeedCollected(int collected, int total)
        {
            if (_seedText != null)
            {
                _seedText.text = $"Seeds: {collected} / {total}";
            }
        }

        private void HandlePromptChanged(string prompt)
        {
            if (_promptText != null)
            {
                _promptText.text = prompt;
            }
        }

        private void HandleCaptionRequested(string caption)
        {
            if (_captionText != null)
            {
                _captionText.text = caption;
                _captionTimer = 2.0f;
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (_completeBanner != null)
            {
                _completeBanner.SetActive(state == GameState.LevelComplete || state == GameState.Ending);
            }
        }
    }
}
