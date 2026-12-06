using System;
using PrismBlocks.SaveSystem;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PrismBlocks.UI
{
    /// <summary>
    /// One panel for both Pause (in game: Resume / Restart / Home + settings) and Settings (from the menu:
    /// settings + Close). Keeps the design language identical in both places.
    /// </summary>
    public sealed class PauseMenuView : UIScreen
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private TMP_Text resumeLabel;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button homeButton;
        [SerializeField] private Button soundButton;
        [SerializeField] private TMP_Text soundLabel;
        [SerializeField] private Button hapticsButton;
        [SerializeField] private TMP_Text hapticsLabel;

        private SettingsStore _settings;

        public event Action ResumeRequested;
        public event Action RestartRequested;
        public event Action HomeRequested;
        /// <summary>Raised on any button press (click sound hook).</summary>
        public event Action ButtonPressed;

        private void Awake()
        {
            resumeButton.onClick.AddListener(() => { ButtonPressed?.Invoke(); ResumeRequested?.Invoke(); });
            restartButton.onClick.AddListener(() => { ButtonPressed?.Invoke(); RestartRequested?.Invoke(); });
            homeButton.onClick.AddListener(() => { ButtonPressed?.Invoke(); HomeRequested?.Invoke(); });
            soundButton.onClick.AddListener(() => { _settings?.SetSound(!_settings.SoundOn); ButtonPressed?.Invoke(); RefreshLabels(); });
            hapticsButton.onClick.AddListener(() => { _settings?.SetHaptics(!_settings.HapticsOn); ButtonPressed?.Invoke(); RefreshLabels(); });
        }

        private void OnDestroy()
        {
            resumeButton.onClick.RemoveAllListeners();
            restartButton.onClick.RemoveAllListeners();
            homeButton.onClick.RemoveAllListeners();
            soundButton.onClick.RemoveAllListeners();
            hapticsButton.onClick.RemoveAllListeners();
        }

        public void Bind(SettingsStore settings)
        {
            _settings = settings;
            RefreshLabels();
        }

        public void ShowAsPause()
        {
            titleText.text = "PAUSED";
            resumeLabel.text = "RESUME";
            restartButton.gameObject.SetActive(true);
            homeButton.gameObject.SetActive(true);
            RefreshLabels();
            Show();
        }

        public void ShowAsSettings()
        {
            titleText.text = "SETTINGS";
            resumeLabel.text = "CLOSE";
            restartButton.gameObject.SetActive(false);
            homeButton.gameObject.SetActive(false);
            RefreshLabels();
            Show();
        }

        private void RefreshLabels()
        {
            if (_settings == null) return;
            soundLabel.text = _settings.SoundOn ? "SOUND: ON" : "SOUND: OFF";
            hapticsLabel.text = _settings.HapticsOn ? "VIBRATION: ON" : "VIBRATION: OFF";
        }
    }
}
