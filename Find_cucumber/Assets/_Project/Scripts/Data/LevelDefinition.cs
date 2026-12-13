using System;
using System.Collections.Generic;
using UnityEngine;

namespace FindCucumber.Data
{
    [Serializable]
    public class ItemPlacement
    {
        public string instanceId;
        public ItemDefinition item;
        [Tooltip("Normalized position inside background sprite bounds (0..1, 0..1)")]
        public Vector2 normalizedPosition = new Vector2(0.5f, 0.5f);
        public float scale = 1f;
        public float rotationZ = 0f;
        public int sortingOrder = 5;
    }

    [CreateAssetMenu(fileName = "LevelDef", menuName = "Find Cucumber/Level Definition")]
    public class LevelDefinition : ScriptableObject
    {
        public string levelId;
        public int levelIndex;
        public string titleRu;
        public string titleEn;
        public string unlockTargetLevelId;
        public Sprite backgroundSprite;
        public AudioClip musicClip;
        [Range(1.5f, 5f)]
        public float maxZoom = 3.2f;
        public List<ItemPlacement> placements = new List<ItemPlacement>();

        public string GetLocalizedTitle()
        {
            return Core.LocalizationService.CurrentLanguage == Core.GameLanguage.Ru
                ? (string.IsNullOrEmpty(titleRu) ? levelId : titleRu)
                : (string.IsNullOrEmpty(titleEn) ? levelId : titleEn);
        }
    }
}
