using System;
using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;

namespace FindCucumber.UI
{
    public class UnlockLevelPopup : MonoBehaviour
    {
        public GameObject root;
        public Text titleText;
        public Text descText;
        public Button buyButton;
        public Text buyButtonText;
        public Button cancelButton;
        public Text cancelButtonText;

        private Action _onBuy;

        public bool IsVisible => root != null && root.activeSelf;

        private void Awake()
        {
            if (buyButton != null) buyButton.onClick.AddListener(() => _onBuy?.Invoke());
            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(() =>
                {
                    AudioService.Instance?.PlayUiClick();
                    HideImmediate();
                });
            }
        }

        public void HideImmediate()
        {
            if (root != null) root.SetActive(false);
        }

        public void Show(string levelTitle, int costCoins, Action onBuy)
        {
            _onBuy = onBuy;
            if (root != null) root.SetActive(true);

            if (titleText != null) titleText.text = $"{LocalizationService.Get("unlock_popup_title")}\n{levelTitle}";
            if (descText != null) descText.text = LocalizationService.GetFormatted("unlock_popup_desc", costCoins);
            if (buyButtonText != null) buyButtonText.text = LocalizationService.GetFormatted("unlock_buy_btn", costCoins);
            if (cancelButtonText != null) cancelButtonText.text = LocalizationService.Get("cancel");
        }
    }
}
