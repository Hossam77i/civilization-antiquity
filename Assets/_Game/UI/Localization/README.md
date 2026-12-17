# Localization (EN / AR RTL)

Minimal runtime localization foundation for Civilization: Antiquity.

## Files
- `LocalizationManager.cs` – runtime language state, key lookup, RTL helpers, `OnLanguageChanged`.
- `LocalizationBootstrap.cs` – ensures manager exists.
- `Resources/Localization/strings_en.json`, `strings_ar.json` – string tables loaded via `Resources.Load<TextAsset>`.

## Usage
```csharp
using Game.UI.Localization;
var loc = LocalizationManager.Instance;
loc.SetLanguage(Language.Arabic);
string title = loc.T("ui.farmland.title");
bool rtl = loc.IsRTL;
```

## Arabic / RTL
- Arabic is Modern Standard Arabic for the current benchmark keys.
- RTL layout must be applied by UI code (anchor mirroring, text alignment, direction). `ResolveAnchor` and `IsRTL` provide the baseline.
- For production, use a licensed Arabic-capable font (recommended: **Noto Naskh Arabic** or **Noto Sans Arabic**, SIL Open Font License). Verify font asset license before bundling. Do not ship unlicensed fonts.

## Extending
Add keys to both JSON files. Keep keys stable and namespaced (`ui.*`, `toast.*`, `status.*`).
