using UnityEngine;

namespace FindCucumber.Data
{
    [CreateAssetMenu(fileName = "ItemDef", menuName = "Find Cucumber/Item Definition")]
    public class ItemDefinition : ScriptableObject
    {
        public string id;
        public string nameRu;
        public string nameEn;
        public Sprite sprite;
        public bool isCucumberKey;

        public string GetLocalizedName()
        {
            return Core.LocalizationService.CurrentLanguage == Core.GameLanguage.Ru
                ? (string.IsNullOrEmpty(nameRu) ? id : nameRu)
                : (string.IsNullOrEmpty(nameEn) ? id : nameEn);
        }
    }
}
