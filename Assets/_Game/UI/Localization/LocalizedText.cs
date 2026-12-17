using UnityEngine;
using UnityEngine.UI;

namespace Game.UI.Localization
{
    /// <summary>
    /// Optional helper component for incremental adoption on legacy Text UI.
    /// Does not require external localization packages.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _key;
        [SerializeField] private bool _applyAlignment = true;
        [SerializeField] private bool _useFallbackFontForArabic = true;
        [SerializeField] private Font _arabicFallbackFont;
        [SerializeField] private Font _defaultFontOverride;

        private Text _text;
        private TextAnchor _baseAnchor;
        private Font _defaultFont;
        private bool _captured;

        public string Key
        {
            get => _key;
            set
            {
                _key = value;
                Refresh();
            }
        }

        private void Awake()
        {
            Cache();
            Refresh();
            LocalizationManager.EnsureInitialized().OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            Cache();
            if (_text == null) return;

            var mgr = LocalizationManager.EnsureInitialized();
            if (!string.IsNullOrEmpty(_key))
                _text.text = mgr.TS(_key);

            if (_applyAlignment)
                _text.alignment = LocalizationManager.ResolveAnchor(_baseAnchor, mgr.IsRTL);

            if (_useFallbackFontForArabic)
            {
                if (mgr.IsRTL && _arabicFallbackFont != null)
                    _text.font = _arabicFallbackFont;
                else if (_defaultFont != null)
                    _text.font = _defaultFont;
            }
        }

        private void HandleLanguageChanged(Language _)
        {
            Refresh();
        }

        private void Cache()
        {
            if (_text == null)
                _text = GetComponent<Text>();

            if (_text == null || _captured) return;

            _baseAnchor = _text.alignment;
            _defaultFont = _defaultFontOverride != null ? _defaultFontOverride : _text.font;
            _captured = true;
        }
    }
}
