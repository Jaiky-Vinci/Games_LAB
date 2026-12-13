using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;

namespace FindCucumber.Gameplay
{
    public class TutorialController : MonoBehaviour
    {
        public GameObject bannerRoot;
        public Text instructionText;
        public Button actionButton;
        public Text actionButtonText;
        public Button skipButton;
        public Text skipButtonText;
        public RectTransform handPointer;

        private LevelController _level;
        private HiddenItemView _targetItem;
        private int _step = -1;
        private bool _active;

        public bool IsOnHintStep => _active && _step == 2;

        public void StartTutorial(LevelController level)
        {
            _level = level;
            _active = true;
            _step = 0;

            if (bannerRoot != null) bannerRoot.SetActive(true);
            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(CompleteTutorial);
            }
            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(AdvanceStep);
            }

            LocalizationService.OnLanguageChanged += RefreshTexts;
            if (_level.cameraController != null)
            {
                _level.cameraController.OnUserZoomedOrPanned += HandleUserZoomedOrPanned;
            }

            EnterStep(0);
        }

        private void OnDestroy()
        {
            LocalizationService.OnLanguageChanged -= RefreshTexts;
            if (_level != null && _level.cameraController != null)
            {
                _level.cameraController.OnUserZoomedOrPanned -= HandleUserZoomedOrPanned;
            }
        }

        private void EnterStep(int step)
        {
            _step = step;
            RefreshTexts();

            if (step == 0)
            {
                // Point hand at first unfound active item & gently focus camera near it
                _targetItem = _level.GetFirstActiveUnfoundItem();
                if (_targetItem != null && _level.cameraController != null)
                {
                    _level.cameraController.FocusOnWorldPoint(_targetItem.transform.position, 1.45f, 0.5f);
                }
                if (actionButton != null) actionButton.gameObject.SetActive(false);
                if (handPointer != null) handPointer.gameObject.SetActive(_targetItem != null);
            }
            else if (step == 1)
            {
                _targetItem = null;
                if (handPointer != null) handPointer.gameObject.SetActive(false);
                if (actionButton != null) actionButton.gameObject.SetActive(true);
            }
            else if (step == 2)
            {
                if (handPointer != null) handPointer.gameObject.SetActive(false);
                if (actionButton != null) actionButton.gameObject.SetActive(true);
            }
            else if (step == 3)
            {
                if (handPointer != null) handPointer.gameObject.SetActive(false);
                if (actionButton != null) actionButton.gameObject.SetActive(true);
            }
            else
            {
                CompleteTutorial();
            }
        }

        private void RefreshTexts()
        {
            if (!_active) return;

            if (skipButtonText != null)
            {
                skipButtonText.text = LocalizationService.Get("tut_skip");
            }
            if (actionButtonText != null)
            {
                actionButtonText.text = LocalizationService.Get("tut_got_it");
            }

            if (instructionText == null) return;
            switch (_step)
            {
                case 0:
                    instructionText.text = LocalizationService.Get("tut_tap_item");
                    break;
                case 1:
                    instructionText.text = LocalizationService.Get("tut_zoom_pan");
                    break;
                case 2:
                    instructionText.text = LocalizationService.Get("tut_hint");
                    break;
                case 3:
                    instructionText.text = LocalizationService.Get("tut_cucumber");
                    break;
            }
        }

        public void NotifyItemFound()
        {
            if (_active && _step == 0)
            {
                EnterStep(1);
            }
        }

        private void HandleUserZoomedOrPanned()
        {
            if (_active && _step == 1)
            {
                EnterStep(2);
            }
        }

        public void NotifyHintUsed()
        {
            if (_active && _step == 2)
            {
                EnterStep(3);
            }
        }

        private void AdvanceStep()
        {
            AudioService.Instance?.PlayUiClick();
            EnterStep(_step + 1);
        }

        public void CompleteTutorial()
        {
            _active = false;
            SaveService.Data.tutorialCompleted = true;
            SaveService.Save();

            if (bannerRoot != null) bannerRoot.SetActive(false);
            if (handPointer != null) handPointer.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_active || _step != 0 || _targetItem == null || handPointer == null || _level == null) return;

            if (_targetItem.IsFound)
            {
                EnterStep(1);
                return;
            }

            Vector3 screenPos = _level.cameraController.Camera.WorldToScreenPoint(_targetItem.transform.position);
            float bob = Mathf.Sin(Time.unscaledTime * 5.5f) * 14f;
            handPointer.position = new Vector3(screenPos.x + 28f, screenPos.y - 44f + bob, 0f);
        }
    }
}
