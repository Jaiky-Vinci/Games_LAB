using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using FindCucumber.Data;

namespace FindCucumber.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public const int LevelUnlockCostCoins = 500;
        public const int LevelCompleteRewardCoins = 50;
        public const int ExtraHintCostCoins = 50;
        public const int FreeHintsPerLevel = 3;
        public const float HintCooldownSeconds = 60f;

        [Header("Levels")]
        public List<LevelDefinition> levels = new List<LevelDefinition>();

        [Header("Shared UI & Visual Assets")]
        public Font uiFontRegular;
        public Font uiFontBold;
        public Sprite uiRoundedRect;
        public Sprite uiCircle;
        public Sprite uiHintRing;
        public Sprite iconHint;
        public Sprite iconSettings;
        public Sprite iconLock;
        public Sprite iconStar;
        public Sprite iconHand;
        public Sprite iconCheck;
        public Sprite iconCucumber;
        public Sprite iconPlayTriangle;
        public Sprite iconCoin;
        public Sprite iconAd;

        [Header("Shared Materials")]
        public Material itemColorizeMaterial;
        public Material backgroundColorizeMaterial;

        [Header("Scenes")]
        public string mainMenuSceneName = "MainMenu";
        public string gameplaySceneName = "Gameplay";

        public LevelDefinition CurrentLevel { get; private set; }
        public int CurrentLevelIndex { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.Portrait;

            SaveService.Load();
            LocalizationService.Initialize(SaveService.Data.language);

            if (CurrentLevel == null && levels != null && levels.Count > 0)
            {
                CurrentLevel = levels[0];
                CurrentLevelIndex = 0;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveService.Save();
            }
        }

        private void OnApplicationQuit()
        {
            SaveService.Save();
        }

        public void LoadMainMenu()
        {
            SaveService.Save();
            SceneManager.LoadScene(mainMenuSceneName);
        }

        public void LoadLevel(int index, bool resetProgress = false)
        {
            if (levels == null || index < 0 || index >= levels.Count) return;

            CurrentLevelIndex = index;
            CurrentLevel = levels[index];

            if (resetProgress)
            {
                SaveService.ResetLevelProgress(CurrentLevel.levelId, preserveCucumberUnlock: true);
            }

            SceneManager.LoadScene(gameplaySceneName);
        }

        public LevelDefinition GetLevelById(string levelId)
        {
            if (levels == null) return null;
            return levels.Find(l => l.levelId == levelId);
        }
    }
}
