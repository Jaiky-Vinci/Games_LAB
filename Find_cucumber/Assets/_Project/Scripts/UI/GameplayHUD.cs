using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;
using FindCucumber.Gameplay;

namespace FindCucumber.UI
{
    [Serializable]
    public class BottomItemSlotUI
    {
        public Button button;
        public Image background;
        public Image itemIcon;
        public Image checkIcon;
        public Text countText;
        public Text nameText;
    }

    public class GameplayHUD : MonoBehaviour
    {
        [Header("Top Bar (Left: Level + Progress + Cucumber | Right: Coins + Settings)")]
        public Text levelTitleText;
        public Text overallProgressText;
        public Image cucumberBadgeBg;
        public Image cucumberBadgeIcon;
        public Image cucumberBadgeCheck;
        public Text coinsCountText;
        public Button settingsButton;

        [Header("Bottom Bar (3 Active Items + Hint Button on Right)")]
        public List<BottomItemSlotUI> itemSlots = new List<BottomItemSlotUI>();
        public Button hintButton;
        public Image hintButtonBg;
        public Image hintIcon;
        public Text hintCountText;
        public RectTransform hintButtonRect;

        private LevelController _controller;
        private bool _pulseHint;

        private static readonly Color SlotNormalBg = new Color(0.99f, 0.96f, 0.90f, 1f);
        private static readonly Color SlotSelectedBg = new Color(1.00f, 0.91f, 0.62f, 1f);
        private static readonly Color SlotDoneBg = new Color(0.84f, 0.95f, 0.84f, 1f);
        private static readonly Color HintReadyBg = new Color(1.00f, 0.94f, 0.72f, 1f);
        private static readonly Color HintCooldownBg = new Color(0.84f, 0.81f, 0.76f, 1f);

        public void Bind(LevelController controller)
        {
            _controller = controller;

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(() => _controller.OpenSettings());
            }

            if (hintButton != null)
            {
                hintButton.onClick.RemoveAllListeners();
                hintButton.onClick.AddListener(() => _controller.OnHintButtonPressed());
            }

            for (int i = 0; i < itemSlots.Count; i++)
            {
                int idx = i;
                if (itemSlots[i].button != null)
                {
                    itemSlots[i].button.onClick.RemoveAllListeners();
                    itemSlots[i].button.onClick.AddListener(() => _controller.SelectSlotForHint(idx));
                }
            }
        }

        public void SetHintButtonPulsing(bool pulsing)
        {
            _pulseHint = pulsing;
            if (!pulsing && hintButtonRect != null)
            {
                hintButtonRect.localScale = Vector3.one;
            }
        }

        private void Update()
        {
            if (_pulseHint && hintButtonRect != null)
            {
                float s = 1f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.08f;
                hintButtonRect.localScale = new Vector3(s, s, 1f);
            }
        }

        public void RefreshHintState()
        {
            if (_controller == null) return;

            bool ready = _controller.IsHintCooldownDone;
            int freeLeft = _controller.FreeHintsRemainingOnLevel;

            if (hintButtonBg != null)
            {
                hintButtonBg.color = ready ? HintReadyBg : HintCooldownBg;
            }
            if (hintIcon != null)
            {
                hintIcon.color = ready ? Color.white : new Color(0.6f, 0.6f, 0.6f, 0.75f);
            }

            if (hintCountText != null)
            {
                if (!ready)
                {
                    int sec = Mathf.CeilToInt(_controller.HintCooldownRemaining);
                    hintCountText.text = $"0:{sec:00}";
                }
                else if (freeLeft > 0)
                {
                    hintCountText.text = $"{freeLeft}/{GameManager.FreeHintsPerLevel}";
                }
                else
                {
                    hintCountText.text = "+";
                }
            }
        }

        public void Refresh()
        {
            if (_controller == null || _controller.CurrentLevel == null) return;

            if (levelTitleText != null)
            {
                levelTitleText.text = _controller.CurrentLevel.GetLocalizedTitle();
            }

            if (overallProgressText != null)
            {
                overallProgressText.text = LocalizationService.GetFormatted(
                    "found_counter",
                    _controller.GetFoundRegularItems(),
                    _controller.GetTotalRegularItems());
            }

            if (coinsCountText != null)
            {
                coinsCountText.text = SaveService.Data.coins.ToString();
            }

            // Key Cucumber badge status
            bool hasCucumber = _controller.IsCucumberFoundOnLevel();
            if (cucumberBadgeBg != null)
            {
                cucumberBadgeBg.color = hasCucumber
                    ? new Color(0.76f, 0.95f, 0.72f, 1f)
                    : new Color(0.92f, 0.89f, 0.84f, 0.9f);
            }
            if (cucumberBadgeIcon != null)
            {
                cucumberBadgeIcon.color = hasCucumber ? Color.white : new Color(0.45f, 0.45f, 0.45f, 0.68f);
            }
            if (cucumberBadgeCheck != null)
            {
                cucumberBadgeCheck.gameObject.SetActive(hasCucumber);
            }

            // 3 Active Item Slots
            for (int i = 0; i < itemSlots.Count; i++)
            {
                var slot = itemSlots[i];
                string itemId = i < _controller.ActiveSlotItemIds.Count ? _controller.ActiveSlotItemIds[i] : null;
                var def = _controller.GetItemDefinition(itemId);

                if (def != null)
                {
                    int remaining = _controller.GetRemainingCountForType(itemId);
                    int total = _controller.GetTotalCountForType(itemId);
                    int found = total - remaining;

                    if (slot.itemIcon != null)
                    {
                        slot.itemIcon.enabled = true;
                        slot.itemIcon.sprite = def.sprite;
                        slot.itemIcon.color = Color.white;
                    }
                    if (slot.checkIcon != null) slot.checkIcon.gameObject.SetActive(false);
                    if (slot.countText != null) slot.countText.text = $"{found}/{total}";
                    if (slot.nameText != null) slot.nameText.text = def.GetLocalizedName();
                    if (slot.background != null)
                    {
                        slot.background.color = (_controller.SelectedHintSlotIndex == i) ? SlotSelectedBg : SlotNormalBg;
                    }
                    if (slot.button != null) slot.button.interactable = true;
                }
                else
                {
                    if (slot.itemIcon != null) slot.itemIcon.enabled = false;
                    if (slot.checkIcon != null) slot.checkIcon.gameObject.SetActive(true);
                    if (slot.countText != null) slot.countText.text = LocalizationService.Get("slot_done");
                    if (slot.nameText != null) slot.nameText.text = "";
                    if (slot.background != null) slot.background.color = SlotDoneBg;
                    if (slot.button != null) slot.button.interactable = false;
                }
            }

            RefreshHintState();
        }
    }
}
