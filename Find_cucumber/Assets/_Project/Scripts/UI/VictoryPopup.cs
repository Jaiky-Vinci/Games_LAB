using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;

namespace FindCucumber.UI
{
    public class VictoryPopup : MonoBehaviour
    {
        public GameObject root;
        public Text titleText;
        public Text coinsRewardText;
        public Button continueButton;
        public Text continueButtonText;

        public bool IsVisible => root != null && root.activeSelf;

        private void Awake()
        {
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(() =>
                {
                    AudioService.Instance?.PlayUiClick();
                    GameManager.Instance?.LoadMainMenu();
                });
            }
        }

        public void HideImmediate()
        {
            if (root != null) root.SetActive(false);
        }

        public void Show(int coinsEarned)
        {
            if (root != null) root.SetActive(true);

            if (titleText != null) titleText.text = LocalizationService.Get("victory_title");
            if (coinsRewardText != null) coinsRewardText.text = $"+{coinsEarned}";
            if (continueButtonText != null) continueButtonText.text = LocalizationService.Get("continue");
        }
    }
}
