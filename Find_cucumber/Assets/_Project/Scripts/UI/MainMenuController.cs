using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;

namespace FindCucumber.UI
{
    [Serializable]
    public class GalleryTileUI
    {
        public int levelIndex;
        public Button tileButton;
        public Image thumbnailImage;
        public Image playTriangleOverlay;
        public GameObject lockOverlay;
        public Text lockPriceText;
        public Text titleText;
        public Text progressBadgeText;
    }

    public class MainMenuController : MonoBehaviour
    {
        [Header("Header")]
        public Text gameTitleText;
        public Text coinsText;
        public Button settingsButton;
        public Button quickLangButton;
        public Text quickLangText;

        [Header("Gallery Tiles (3 Playable Levels + 1 In Development)")]
        public List<GalleryTileUI> levelTiles = new List<GalleryTileUI>();
        public Text inDevTitleText;
        public Text inDevSubText;

        [Header("Popups & Toast")]
        public SettingsPopup settingsPopup;
        public UnlockLevelPopup unlockLevelPopup;
        public ToastBanner toastBanner;

        private void Start()
        {
            settingsPopup?.HideImmediate();
            unlockLevelPopup?.HideImmediate();
            toastBanner?.HideImmediate();

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(() =>
                {
                    AudioService.Instance?.PlayUiClick();
                    settingsPopup?.Show(inGameplay: false);
                });
            }

            if (quickLangButton != null)
            {
                quickLangButton.onClick.RemoveAllListeners();
                quickLangButton.onClick.AddListener(() =>
                {
                    AudioService.Instance?.PlayUiClick();
                    LocalizationService.ToggleLanguage();
                });
            }

            if (AudioService.Instance != null && GameManager.Instance != null && GameManager.Instance.levels.Count > 0)
            {
                AudioService.Instance.PlayMusic(GameManager.Instance.levels[0].musicClip);
            }

            LocalizationService.OnLanguageChanged += RefreshUI;
            RefreshUI();
        }

        private void OnDestroy()
        {
            LocalizationService.OnLanguageChanged -= RefreshUI;
        }

        public void RefreshUI()
        {
            if (gameTitleText != null) gameTitleText.text = LocalizationService.Get("game_title");
            if (coinsText != null) coinsText.text = SaveService.Data.coins.ToString();
            if (quickLangText != null)
            {
                quickLangText.text = LocalizationService.CurrentLanguage == GameLanguage.Ru ? "RU" : "EN";
            }

            if (inDevTitleText != null) inDevTitleText.text = LocalizationService.Get("in_development");
            if (inDevSubText != null) inDevSubText.text = LocalizationService.Get("coming_soon_sub");

            if (GameManager.Instance == null) return;

            foreach (var tile in levelTiles)
            {
                if (tile.levelIndex < 0 || tile.levelIndex >= GameManager.Instance.levels.Count) continue;

                var level = GameManager.Instance.levels[tile.levelIndex];
                bool unlocked = SaveService.IsLevelUnlocked(level.levelId);
                var progress = SaveService.GetOrCreateLevelProgress(level.levelId);

                int totalRegular = level.placements.Count(p => p != null && p.item != null && !p.item.isCucumberKey);
                int foundRegular = level.placements.Count(p =>
                    p != null && p.item != null && !p.item.isCucumberKey &&
                    progress.foundInstanceIds.Contains(p.instanceId));

                if (tile.thumbnailImage != null && level.backgroundSprite != null)
                {
                    tile.thumbnailImage.sprite = level.backgroundSprite;
                    tile.thumbnailImage.color = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.55f, 1f);
                }

                if (tile.playTriangleOverlay != null) tile.playTriangleOverlay.gameObject.SetActive(unlocked);
                if (tile.lockOverlay != null) tile.lockOverlay.SetActive(!unlocked);
                if (tile.lockPriceText != null) tile.lockPriceText.text = $"{GameManager.LevelUnlockCostCoins}";

                if (tile.titleText != null) tile.titleText.text = level.GetLocalizedTitle();

                if (tile.progressBadgeText != null)
                {
                    tile.progressBadgeText.text = unlocked
                        ? $"{foundRegular}/{totalRegular}"
                        : LocalizationService.Get("locked_short");
                }

                if (tile.tileButton != null)
                {
                    tile.tileButton.onClick.RemoveAllListeners();
                    int capturedIdx = tile.levelIndex;
                    tile.tileButton.onClick.AddListener(() => OnTileClicked(capturedIdx));
                }
            }
        }

        private void OnTileClicked(int levelIndex)
        {
            if (GameManager.Instance == null || levelIndex < 0 || levelIndex >= GameManager.Instance.levels.Count) return;

            var level = GameManager.Instance.levels[levelIndex];
            bool unlocked = SaveService.IsLevelUnlocked(level.levelId);

            if (unlocked)
            {
                AudioService.Instance?.PlayUiClick();
                var progress = SaveService.GetOrCreateLevelProgress(level.levelId);
                // If player already finished all 50 items, start fresh for replay; otherwise continue!
                GameManager.Instance.LoadLevel(levelIndex, resetProgress: progress.levelCompleted);
            }
            else
            {
                AudioService.Instance?.PlayUiClick();
                unlockLevelPopup?.Show(level.GetLocalizedTitle(), GameManager.LevelUnlockCostCoins, () =>
                {
                    if (SaveService.TrySpendCoins(GameManager.LevelUnlockCostCoins))
                    {
                        SaveService.UnlockLevel(level.levelId);
                        AudioService.Instance?.PlayCoin();
                        unlockLevelPopup.HideImmediate();
                        toastBanner?.Show(LocalizationService.Get("level_unlocked_toast"), 2.4f, isGold: true);
                        RefreshUI();
                    }
                    else
                    {
                        AudioService.Instance?.PlayMiss();
                        toastBanner?.Show(LocalizationService.GetFormatted("not_enough_coins", GameManager.LevelUnlockCostCoins), 2.4f);
                    }
                });
            }
        }
    }
}
