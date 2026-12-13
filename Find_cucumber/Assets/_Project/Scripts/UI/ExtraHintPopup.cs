using System;
using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;

namespace FindCucumber.UI
{
    public class ExtraHintPopup : MonoBehaviour
    {
        public GameObject root;
        public Text titleText;
        public Text subtitleText;
        public Button buyCoinsButton;
        public Text buyCoinsText;
        public Button watchAdButton;
        public Text watchAdText;
        public Button cancelButton;
        public Text cancelText;

        private Action _onBuy;
        private Action _onAd;
        private Action _onCancel;

        public bool IsVisible => root != null && root.activeSelf;

        private void Awake()
        {
            if (buyCoinsButton != null) buyCoinsButton.onClick.AddListener(() => _onBuy?.Invoke());
            if (watchAdButton != null) watchAdButton.onClick.AddListener(() => _onAd?.Invoke());
            if (cancelButton != null)
            {
                cancelButton.onClick.AddListener(() =>
                {
                    AudioService.Instance?.PlayUiClick();
                    HideImmediate();
                    _onCancel?.Invoke();
                });
            }
        }

        public void HideImmediate()
        {
            if (root != null) root.SetActive(false);
        }

        public void Show(Action onBuyWithCoins, Action onWatchAdStub, Action onCancel)
        {
            _onBuy = onBuyWithCoins;
            _onAd = onWatchAdStub;
            _onCancel = onCancel;

            if (root != null) root.SetActive(true);
            if (titleText != null) titleText.text = LocalizationService.Get("extra_hint_title");
            if (subtitleText != null) subtitleText.text = LocalizationService.Get("extra_hint_sub");
            if (buyCoinsText != null) buyCoinsText.text = LocalizationService.GetFormatted("extra_hint_buy", GameManager.ExtraHintCostCoins);
            if (watchAdText != null) watchAdText.text = LocalizationService.Get("extra_hint_ad");
            if (cancelText != null) cancelText.text = LocalizationService.Get("cancel");
        }
    }
}
