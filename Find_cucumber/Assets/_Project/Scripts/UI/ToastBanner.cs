using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FindCucumber.UI
{
    public class ToastBanner : MonoBehaviour
    {
        public CanvasGroup canvasGroup;
        public Image backgroundImage;
        public Text messageText;

        private Coroutine _routine;

        private static readonly Color NormalBg = new Color(0.22f, 0.17f, 0.14f, 0.92f);
        private static readonly Color GoldBg = new Color(0.24f, 0.56f, 0.28f, 0.96f);

        private void Awake()
        {
            HideImmediate();
        }

        public void HideImmediate()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.blocksRaycasts = false;
            }
            gameObject.SetActive(false);
        }

        public void Show(string message, float duration = 2.4f, bool isGold = false)
        {
            gameObject.SetActive(true);
            if (_routine != null) StopCoroutine(_routine);

            if (messageText != null) messageText.text = message;
            if (backgroundImage != null) backgroundImage.color = isGold ? GoldBg : NormalBg;

            _routine = StartCoroutine(ShowRoutine(duration));
        }

        private IEnumerator ShowRoutine(float duration)
        {
            float t = 0f;
            while (t < 0.2f)
            {
                t += Time.unscaledDeltaTime;
                if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(t / 0.2f);
                yield return null;
            }
            if (canvasGroup != null) canvasGroup.alpha = 1f;

            yield return new WaitForSecondsRealtime(duration);

            t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                if (canvasGroup != null) canvasGroup.alpha = 1f - Mathf.Clamp01(t / 0.3f);
                yield return null;
            }
            HideImmediate();
        }
    }
}
