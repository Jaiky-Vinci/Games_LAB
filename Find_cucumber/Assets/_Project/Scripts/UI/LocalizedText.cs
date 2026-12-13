using UnityEngine;
using UnityEngine.UI;
using FindCucumber.Core;

namespace FindCucumber.UI
{
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        public string localizationKey;
        private Text _text;

        private void Awake()
        {
            _text = GetComponent<Text>();
        }

        private void OnEnable()
        {
            LocalizationService.OnLanguageChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            LocalizationService.OnLanguageChanged -= Refresh;
        }

        public void SetKey(string key)
        {
            localizationKey = key;
            Refresh();
        }

        public void Refresh()
        {
            if (_text == null) _text = GetComponent<Text>();
            if (_text != null && !string.IsNullOrEmpty(localizationKey))
            {
                _text.text = LocalizationService.Get(localizationKey);
            }
        }
    }
}
