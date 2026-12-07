using TMPro;
using UnityEngine;

namespace AstralGuardians.Localization
{
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class LocalizedTMPText : MonoBehaviour
    {
        [SerializeField] private string localizationKey;
        private TextMeshProUGUI _label;
        private object[] _args;

        private void Awake() => _label = GetComponent<TextMeshProUGUI>();
        private void OnEnable() { LocalizationManager.OnLanguageChanged += Refresh; Refresh(); }
        private void OnDisable() => LocalizationManager.OnLanguageChanged -= Refresh;

        public void SetKey(string key, params object[] args)
        {
            localizationKey = key;
            _args = args;
            Refresh();
        }

        public void Refresh()
        {
            if (_label == null || LocalizationManager.Instance == null || string.IsNullOrEmpty(localizationKey)) return;
            _label.text = LocalizationManager.Instance.GetText(localizationKey, _args);
        }
    }
}
