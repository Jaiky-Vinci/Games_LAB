using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;
using FindCucumber.Data;
using FindCucumber.Gameplay;

namespace FindCucumber.UI
{
    [Serializable]
    public class CardSlotUI
    {
        public GameObject cardRoot;
        public Button button;
        public Image itemIcon;
        public Text itemNameText;
        public Text countBadgeText;
    }

    public class CardSelectionPopup : MonoBehaviour
    {
        public GameObject root;
        public Text titleText;
        public Text subtitleText;
        public List<CardSlotUI> cards = new List<CardSlotUI>();

        private Action<ItemDefinition> _onChosen;
        private List<ItemDefinition> _currentChoices = new List<ItemDefinition>();

        public bool IsVisible => root != null && root.activeSelf;

        public void HideImmediate()
        {
            if (root != null) root.SetActive(false);
        }

        public void Show(List<ItemDefinition> choices, Action<ItemDefinition> onChosen)
        {
            _onChosen = onChosen;
            _currentChoices = choices ?? new List<ItemDefinition>();

            if (root != null) root.SetActive(true);

            if (titleText != null) titleText.text = LocalizationService.Get("choose_next_title");
            if (subtitleText != null) subtitleText.text = LocalizationService.Get("choose_next_sub");

            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (i < _currentChoices.Count && _currentChoices[i] != null)
                {
                    var def = _currentChoices[i];
                    card.cardRoot.SetActive(true);
                    if (card.itemIcon != null) card.itemIcon.sprite = def.sprite;
                    if (card.itemNameText != null) card.itemNameText.text = def.GetLocalizedName();

                    int remaining = LevelController.Instance != null
                        ? LevelController.Instance.GetRemainingCountForType(def.id)
                        : 1;
                    if (card.countBadgeText != null) card.countBadgeText.text = $"×{remaining}";

                    card.button.onClick.RemoveAllListeners();
                    ItemDefinition captured = def;
                    card.button.onClick.AddListener(() => Select(captured));
                }
                else
                {
                    card.cardRoot.SetActive(false);
                }
            }
        }

        private void Select(ItemDefinition chosen)
        {
            var cb = _onChosen;
            _onChosen = null;
            HideImmediate();
            cb?.Invoke(chosen);
        }
    }
}
