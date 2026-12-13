using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FindCucumber.Core
{
    [Serializable]
    public class LevelProgressData
    {
        public string levelId;
        public bool cucumberFound;
        public bool levelCompleted;
        public int hintsUsedOnLevel;
        public float levelElapsedSeconds;
        public List<string> foundInstanceIds = new List<string>();
        public List<string> activeSlotItemIds = new List<string>();
        public List<string> completedItemIds = new List<string>();
    }

    [Serializable]
    public class GameSaveData
    {
        public int schemaVersion = 2;
        public string language = "ru";
        public bool musicEnabled = true;
        public bool sfxEnabled = true;
        public bool tutorialCompleted = false;
        public int coins = 0;
        public List<string> unlockedLevelIds = new List<string> { "level_01" };
        public List<LevelProgressData> levelProgress = new List<LevelProgressData>();
    }

    public static class SaveService
    {
        private static GameSaveData _data;
        private static string SavePath => Path.Combine(Application.persistentDataPath, "find_cucumber_save.json");

        public static GameSaveData Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    _data = JsonUtility.FromJson<GameSaveData>(json);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Failed to load save: {ex.Message}");
            }

            if (_data == null || _data.schemaVersion < 2)
            {
                _data = new GameSaveData();
            }

            if (_data.unlockedLevelIds == null || _data.unlockedLevelIds.Count == 0)
            {
                _data.unlockedLevelIds = new List<string> { "level_01" };
            }

            if (!_data.unlockedLevelIds.Contains("level_01"))
            {
                _data.unlockedLevelIds.Add("level_01");
            }

            if (_data.levelProgress == null)
            {
                _data.levelProgress = new List<LevelProgressData>();
            }
        }

        public static void Save()
        {
            if (_data == null) return;
            try
            {
                string json = JsonUtility.ToJson(_data, true);
                File.WriteAllText(SavePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveService] Failed to save: {ex.Message}");
            }
        }

        public static void SetLanguage(string code)
        {
            Data.language = code;
            Save();
        }

        public static void SetMusicEnabled(bool enabled)
        {
            Data.musicEnabled = enabled;
            Save();
        }

        public static void SetSfxEnabled(bool enabled)
        {
            Data.sfxEnabled = enabled;
            Save();
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            Data.coins += amount;
            Save();
        }

        public static bool TrySpendCoins(int amount)
        {
            if (amount <= 0) return true;
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Save();
            return true;
        }

        public static bool IsLevelUnlocked(string levelId)
        {
            return Data.unlockedLevelIds.Contains(levelId);
        }

        public static bool UnlockLevel(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return false;
            if (!Data.unlockedLevelIds.Contains(levelId))
            {
                Data.unlockedLevelIds.Add(levelId);
                Save();
                return true;
            }
            return false;
        }

        public static LevelProgressData GetOrCreateLevelProgress(string levelId)
        {
            var found = Data.levelProgress.Find(p => p.levelId == levelId);
            if (found == null)
            {
                found = new LevelProgressData { levelId = levelId };
                Data.levelProgress.Add(found);
            }
            if (found.foundInstanceIds == null) found.foundInstanceIds = new List<string>();
            if (found.activeSlotItemIds == null) found.activeSlotItemIds = new List<string>();
            if (found.completedItemIds == null) found.completedItemIds = new List<string>();
            return found;
        }

        public static void ResetLevelProgress(string levelId, bool preserveCucumberUnlock = true)
        {
            var progress = GetOrCreateLevelProgress(levelId);
            bool hadCucumber = progress.cucumberFound;
            progress.foundInstanceIds.Clear();
            progress.activeSlotItemIds.Clear();
            progress.completedItemIds.Clear();
            progress.hintsUsedOnLevel = 0;
            progress.levelElapsedSeconds = 0f;
            progress.levelCompleted = false;
            progress.cucumberFound = preserveCucumberUnlock && hadCucumber;
            Save();
        }
    }
}
