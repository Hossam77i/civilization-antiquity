using UnityEngine;

namespace Game.UI.Localization
{
    /// <summary>
    /// Optional bootstrap. LocalizationManager is lazy; this ensures early init and optional language persistence.
    /// </summary>
    public sealed class LocalizationBootstrap : MonoBehaviour
    {
        private const string PrefKey = "civ.language";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void EnsureManager()
        {
            _ = LocalizationManager.Instance;
        }

        private void Awake()
        {
            var mgr = LocalizationManager.Instance;
            if (PlayerPrefs.HasKey(PrefKey))
            {
                var lang = (Language)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 1);
                mgr.SetLanguage(lang);
            }
            mgr.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            LocalizationManager.Instance.OnLanguageChanged -= HandleLanguageChanged;
        }

        private static void HandleLanguageChanged(Language lang)
        {
            PlayerPrefs.SetInt(PrefKey, (int)lang);
            PlayerPrefs.Save();
        }
    }
}
