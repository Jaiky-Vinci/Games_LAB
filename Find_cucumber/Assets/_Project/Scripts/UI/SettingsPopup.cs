using System;
using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;
using FindCucumber.Gameplay;

namespace FindCucumber.UI
{
    public class SettingsPopup : MonoBehaviour
    {
        public GameObject root;
        public Text titleText;
        public Text musicLabel;
        public Button musicToggleBtn;
        public Text musicToggleText;
        public Image musicToggleBg;

        public Text sfxLabel;
        public Button sfxToggleBtn;
        public Text sfxToggleText;
        public Image sfxToggleBg;

        public Text languageLabel;
        public Button languageToggleBtn;
        public Text languageToggleText;

        public Button resumeOrCloseBtn;
        public Text resumeOrCloseText;

        public Button restartLevelBtn;
        public Text restartLevelText;

        public Button mainMenuBtn;
        public Text mainMenuText;

        private Action _onClosed;
        private bool _inGameplay;

        private static readonly Color OnColor = new Color(0.36f, 0.74f, 0.40f, 1f);
        private static readonly Color OffColor = new Color(0.68f, 0.64f, 0.60f, 1f);

        public bool IsVisible => root != null && root.activeSelf;

        private void Awake()
        {
            if (musicToggleBtn != null) musicToggleBtn.onClick.AddListener(OnToggleMusic);
            if (sfxToggleBtn != null) sfxToggleBtn.onClick.AddListener(OnToggleSfx);
            if (languageToggleBtn != null) languageToggleBtn.onClick.AddListener(OnToggleLanguage);
            if (resumeOrCloseBtn != null) resumeOrCloseBtn.onClick.AddListener(Close);
            if (restartLevelBtn != null) restartLevelBtn.onClick.AddListener(OnRestartLevel);
            if (mainMenuBtn != null) mainMenuBtn.onClick.AddListener(OnBackToMenu);
        }

        private void OnEnable()
        {
            LocalizationService.OnLanguageChanged += RefreshTexts;
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= RefreshTexts;
        }

        public void HideImmediate()
        {
            if (root != null) root.SetActive(false);
        }

        public void Show(bool inGameplay, Action onClosed = null)
        {
            _inGameplay = inGameplay;
            _onClosed = onClosed;

            if (root != null) root.SetActive(true);
            if (restartLevelBtn != null) restartLevelBtn.gameObject.SetActive(inGameplay);
            if (mainMenuBtn != null) mainMenuBtn.gameObject.SetActive(inGameplay);

            RefreshTexts();
        }

        public void RefreshTexts()
        {
            if (titleText != null) titleText.text = LocalizationService.Get("settings");
            if (musicLabel != null) musicLabel.text = LocalizationService.Get("music");
            if (sfxLabel != null) sfxLabel.text = LocalizationService.Get("sounds");
            if (languageLabel != null) languageLabel.text = LocalizationService.Get("language");

            bool musicOn = SaveService.Data.musicEnabled;
            if (musicToggleText != null) musicToggleText.text = LocalizationService.Get(musicOn ? "on" : "off");
            if (musicToggleBg != null) musicToggleBg.color = musicOn ? OnColor : OffColor;

            bool sfxOn = SaveService.Data.sfxEnabled;
            if (sfxToggleText != null) sfxToggleText.text = LocalizationService.Get(sfxOn ? "on" : "off");
            if (sfxToggleBg != null) sfxToggleBg.color = sfxOn ? OnColor : OffColor;

            if (languageToggleText != null)
            {
                languageToggleText.text = LocalizationService.CurrentLanguage == GameLanguage.Ru ? "Русский (RU)" : "English (EN)";
            }

            if (resumeOrCloseText != null)
            {
                resumeOrCloseText.text = LocalizationService.Get(_inGameplay ? "resume" : "close");
            }
            if (restartLevelText != null)
            {
                restartLevelText.text = LocalizationService.Get("restart_level");
            }
            if (mainMenuText != null)
            {
                mainMenuText.text = LocalizationService.Get("back_to_menu");
            }
        }

        private void OnToggleMusic()
        {
            AudioService.Instance?.PlayUiClick();
            AudioService.Instance?.SetMusicEnabled(!SaveService.Data.musicEnabled);
            RefreshTexts();
        }

        private void OnToggleSfx()
        {
            bool next = !SaveService.Data.sfxEnabled;
            AudioService.Instance?.SetSfxEnabled(next);
            if (next) AudioService.Instance?.PlayUiClick();
            RefreshTexts();
        }

        private void OnToggleLanguage()
        {
            AudioService.Instance?.PlayUiClick();
            LocalizationService.ToggleLanguage();
            RefreshTexts();
        }

        private void OnRestartLevel()
        {
            HideImmediate();
            if (LevelController.Instance != null)
            {
                LevelController.Instance.RestartCurrentLevel();
            }
        }

        private void OnBackToMenu()
        {
            AudioService.Instance?.PlayUiClick();
            HideImmediate();
            GameManager.Instance?.LoadMainMenu();
        }

        public void Close()
        {
            AudioService.Instance?.PlayUiClick();
            HideImmediate();
            var cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }
    }
}
