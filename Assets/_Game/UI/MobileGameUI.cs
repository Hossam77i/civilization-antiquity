using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Gameplay.Saves;
using Game.International.Chronicle;
using Game.Presentation.Audio;
using Game.Presentation.Commands;
using Game.Presentation.Governance;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UI;
using Game.Presentation.UnityRuntime;
using Game.Presentation.UnityRuntime.Physics;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Crafts;
using Game.Simulation.Diplomacy;
using Game.Simulation.Industry;
using Game.Simulation.Monuments;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;
using Game.UI.Localization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Unified Bronze Age Nile UGUI with pre-game Language Gate (Confirm flow),
    /// Kenney Adventure 9-sliced parchment/bronze styling, Arabic contextual shaping + BiDi RTL,
    /// full RTL layout mirroring, advisor guidance, 6 regional camera jumps,
    /// and complete realm management drawers (Realm, Farmland, Build, Military, Commerce, Chronicle, Settings).
    /// </summary>
    public sealed partial class MobileGameUI : MonoBehaviour
    {
        private const string LanguagePrefKey = "civ.language";

        private enum DrawerTab : byte
        {
            None = 0,
            Farmland = 1,
            Construction = 2,
            Realm = 3,
            Military = 4,
            Commerce = 5,
            Chronicle = 6,
            Settings = 7,
            EntityInspector = 8
        }

        // Theme palette matched to Bronze Age Nile & Kenney Adventure Sprites
        private static readonly Color InkDark = new(0.18f, 0.11f, 0.06f, 1f);
        private static readonly Color InkLight = new(0.98f, 0.94f, 0.82f, 1f);
        private static readonly Color GoldAccent = new(0.92f, 0.76f, 0.34f, 1f);
        private static readonly Color ParchmentFill = new(0.92f, 0.85f, 0.71f, 0.98f);
        private static readonly Color InsetFill = new(0.95f, 0.89f, 0.76f, 1f);
        private static readonly Color BronzeFill = new(0.28f, 0.20f, 0.13f, 0.96f);
        private static readonly Color ScrimColor = new(0.05f, 0.04f, 0.03f, 0.50f);

        private CivilizationPresentationRoot _presentation;
        private CivilizationUIManager _legacy;
        private RuntimeTimeController _time;
        private VisualAssetCatalog _catalog;

        private Font _latinFont;
        private Font _arabicFont;
        private Font _arabicRegularFont;

        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private GameObject _languageOverlay;
        private GameObject _hudRoot;
        private GameObject _toastBox;
        private RectTransform _toastRect;
        private Text _toastText;
        private float _toastTimer;

        // Language overlay controls
        private Language _pendingLanguage = Language.English;
        private Text _langTitleText;
        private Text _langSubtitleText;
        private Button _langEnBtn;
        private Button _langArBtn;
        private Button _langConfirmBtn;
        private Text _langConfirmText;

        // Top HUD & Sub-bars
        private RectTransform _topBarRect;
        private RectTransform _topTitleBlock;
        private RectTransform _topMetricsBlock;
        private RectTransform _topSpeedBlock;
        private Text _kingdomTitleText;
        private Text _dateSeasonText;
        private Text _popStatText;
        private Text _treasuryStatText;
        private Text _foodStatText;
        private Text _stabilityStatText;
        private Text _troopsStatText;

        private Button _pauseBtn;
        private Button _speed1Btn;
        private Button _speed2Btn;
        private Button _speed5Btn;
        private Button _stepDayBtn;
        private Button _topSettingsBtn;

        // Cities & Map Overlays
        private readonly List<(Button btn, string key, string fallback, Action onClick)> _subBarItems = new();
        private RectTransform _subBarRect;

        // Advisor Card
        private RectTransform _advisorRect;
        private GameObject _advisorCard;
        private Text _advisorTitleText;
        private Text _advisorBodyText;
        private RectTransform _advisorActionRect;
        private Button _advisorActionBtn;
        private Text _advisorActionText;
        private RectTransform _advisorDismissRect;
        private Button _advisorDismissBtn;
        private Text _advisorDismissText;
        private int _advisorStage;
        private bool _advisorDismissed;

        // Bottom Navigation
        private RectTransform _navBarRect;
        private readonly List<(Button btn, DrawerTab tab, string key, string fallback)> _navItems = new();

        // Unified Inspector Drawer
        private DrawerTab _activeDrawer = DrawerTab.None;
        private GameObject _drawerRoot;
        private RectTransform _drawerRect;
        private RectTransform _drawerTitleRect;
        private Text _drawerTitleText;
        private RectTransform _drawerCloseRect;
        private Button _drawerCloseBtn;

        // 1. Farmland
        private GameObject _farmlandBody;
        private Text _farmHeader;
        private Text _farmMetrics;
        private Text _farmConsequence;
        private Button _farmWheatBtn;
        private Button _farmBarleyBtn;
        private Button _farmIrrigBtn;
        private uint _inspectedParcelId = 1;

        // 2. Construction & Monuments
        private GameObject _constructionBody;
        private Text _constrInfo;
        private Button _constrGranaryBtn;
        private Button _constrFoundryBtn;
        private Button _constrMonumentBtn;

        // 3. Realm & Research (2 sub-tabs: Governance/Tax vs Citizens/Research)
        private GameObject _realmBody;
        private Button _realmSubGovBtn;
        private Button _realmSubResBtn;
        private bool _realmShowResearch;
        private GameObject _realmGovGroup;
        private Text _realmGovInfo;
        private Button _realmReformBtn;
        private Button _realmTaxLowBtn;
        private Button _realmTaxHighBtn;
        private Button _realmReliefBtn;
        private GameObject _realmResGroup;
        private Text _realmCityHeader;
        private Text _realmResInfo;
        private Button _realmSchoolBtn;
        private Button _realmFundResBtn;
        private Button _realmAdoptTechBtn;
        private uint _inspectedSettlementId = 1;
        private bool _schoolChartered;

        // 4. Military
        private GameObject _militaryBody;
        private Text _milHeader;
        private Text _milInfo;
        private Button _milRecruitBtn;
        private Button _milDrillBtn;
        private Button _milFortifyBtn;
        private Button _milFocusBtn;
        private uint _inspectedFormationId = 1;

        // 5. Commerce & Diplomacy (2 sub-tabs: Caravans/Markets vs Diplomacy/Treaties)
        private GameObject _commerceBody;
        private Button _commSubTradeBtn;
        private Button _commSubDiploBtn;
        private bool _commShowDiplo;
        private GameObject _commTradeGroup;
        private Text _tradeInfo;
        private Button _tradeByblosBtn;
        private Button _tradeSinaiBtn;
        private Button _tradeMarketBtn;
        private GameObject _commDiploGroup;
        private Text _diploHeader;
        private Text _diploInfo;
        private Button _diploTradePactBtn;
        private Button _diploAllianceBtn;
        private Button _diploGiftBtn;
        private uint _inspectedForeignKingdomId = 3; // Default Byblos

        // 6. Chronicle & Causal Why?
        private GameObject _chronicleBody;
        private Button _chronWhyGrainBtn;
        private Button _chronWhyLegitBtn;
        private bool _chronWhyLegitimacy;
        private Text _chronEventsText;
        private Text _chronCausalText;

        // 7. Settings
        private GameObject _settingsBody;
        private Text _settingsInfo;
        private Button _settingsLangBtn;
        private Button _settingsQualBtn;
        private Button _settingsShadowsBtn;
        private Button _settingsAutoPauseBtn;
        private Button _settingsAudioBtn;
        private Button _settingsSaveBtn;
        private Button _settingsLoadBtn;
        private bool _shadowsEnabled = true;
        private bool _audioEnabled = true;
        private bool _hapticsEnabled = true;

        // 8. Universal Contextual Entity Inspector + Overlays + Live Advisor + Performance Dirtiness
        private GameObject _entityBody;
        private SelectionEntityType _entityType = SelectionEntityType.None;
        private uint _entityId;
        private uint _entitySecondaryId;
        private string _entityCategoryTag = string.Empty;

        private Button _overlayToggleBtn;
        private RectTransform _overlayToggleRect;
        private GameObject _overlayPanel;
        private RectTransform _overlayPanelRect;
        private Text _overlayLegendText;
        private bool _overlayMenuOpen;
        private readonly List<(Button btn, MapLayerType lens, string key, string fallback)> _overlayButtons = new();
        private GameObject _cameraBar;
        private RectTransform _cameraBarRect;
        private Button _camRotateBtn;
        private Button _camResetBtn;
        private float _cameraSensitivity = 1.0f;

        private GameObject _placementBar;
        private RectTransform _placementBarRect;
        private Text _placementStatusText;
        private Button _placementConfirmBtn;
        private Button _placementRotateBtn;
        private Button _placementGridBtn;
        private Button _placementCancelBtn;
        private string _placementCardId = string.Empty;
        private string _placementTitle = string.Empty;
        private float _placementCost;
        private Action _placementOnConfirm;

        private readonly List<AdvisorBriefing> _advisorBriefings = new(12);
        private readonly HashSet<string> _dismissedAdvisorKeys = new();
        private AdvisorBriefing _activeBriefing;
        private readonly DecisionPreviewService _previewService = new();

        private bool _hudDirty = true;
        private bool _drawerDirty = true;
        private bool _advisorDirty = true;
        private float _idleRefreshAccum;
        private float _drawerOpenScale = 1f;

        private float _snapDay = -1f;
        private float _snapTreasury;
        private float _snapGranary;
        private float _deltaTreasury;
        private float _deltaGranary;
        private uint _routeOrigId = 1;
        private uint _routeDestId = 3;
        private bool _routeSmallCargo;
        private int _routeCargoIndex;
        private int _routeModeIndex;
        private readonly List<ProductionBottleneckSnapshot> _uiBottlenecks = new(16);

        // 9. Zoom-Tiered Map Labels + Smart Advisor Inbox + UI Scale + SafeArea / Cache
        private struct MapLabelTextCache
        {
            public bool Valid;
            public bool IsRtl;
            public bool Warning;
            public string ShapedText;
        }
        private GameObject _mapLabelsRoot;
        private readonly List<(GameObject pill, RectTransform rect, Image bg, Text label, Vector3 worldPos, byte tierMask, string key, string fallback, uint cityId)> _mapLabels = new(8);
        private MapLabelTextCache[] _mapLabelCache = Array.Empty<MapLabelTextCache>();
        private UnityEngine.Camera _cachedMainCam;
        private float _uiScale = 1.0f;
        private float _drawerFitScale = 1.0f;
        private int _lastScreenW;
        private int _lastScreenH;
        private Rect _lastSafeArea;
        private bool _advisorCritOnly;
        private int _glossaryIndex;

        private bool _initialized;
        private bool _lastBuiltRtl;
        private uint _cmdSeq = 910000;
        private int _uiConsumeUntilFrame = -1;

        public bool HudActive => _hudRoot != null && _hudRoot.activeSelf;
        public bool IsLanguageSelectionVisible => _languageOverlay != null && _languageOverlay.activeSelf;

        private void GetSafeAreaCanvasInsets(
            out float left, out float right, out float top, out float bottom,
            out float logicalW, out float logicalH)
        {
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            float scale = GetCanvasScaleFactor(sw, sh);
            logicalW = sw / scale;
            logicalH = sh / scale;
            Rect sa = Screen.safeArea;
            left = Mathf.Max(0f, sa.xMin / scale);
            right = Mathf.Max(0f, (sw - sa.xMax) / scale);
            bottom = Mathf.Max(0f, sa.yMin / scale);
            top = Mathf.Max(0f, (sh - sa.yMax) / scale);
        }

        private float GetCanvasScaleFactor(float screenW, float screenH)
        {
            Vector2 refRes = _canvasScaler != null
                ? _canvasScaler.referenceResolution
                : new Vector2(1920f / Mathf.Max(0.5f, _uiScale), 1080f / Mathf.Max(0.5f, _uiScale));
            float match = _canvasScaler != null ? _canvasScaler.matchWidthOrHeight : 0.5f;
            double logW = Math.Log(Math.Max(1.0, screenW) / Math.Max(1.0, refRes.x), 2.0);
            double logH = Math.Log(Math.Max(1.0, screenH) / Math.Max(1.0, refRes.y), 2.0);
            double blended = logW * (1.0 - match) + logH * match;
            return Math.Max(0.01f, (float)Math.Pow(2.0, blended));
        }

        private static bool IsPointInsideRect(RectTransform rt, Vector2 screenPos)
        {
            if (rt == null || !rt.gameObject.activeInHierarchy) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(rt, screenPos, null);
        }

        public bool IsScreenPointOverUI(Vector2 screenPos)
        {
            if (UnityEngine.Time.frameCount <= _uiConsumeUntilFrame) return true;
            if (IsLanguageSelectionVisible) return true;
            if (!HudActive) return false;

            if (IsPointInsideRect(_topBarRect, screenPos)) return true;
            if (IsPointInsideRect(_subBarRect, screenPos)) return true;
            if (IsPointInsideRect(_navBarRect, screenPos)) return true;
            if (IsPointInsideRect(_overlayToggleRect, screenPos)) return true;
            if (IsPointInsideRect(_cameraBarRect, screenPos)) return true;
            if (IsPointInsideRect(_placementBarRect, screenPos)) return true;
            if (IsPointInsideRect(_overlayPanelRect, screenPos)) return true;
            if (IsPointInsideRect(_advisorRect, screenPos)) return true;
            if (IsPointInsideRect(_drawerRect, screenPos)) return true;
            if (IsPointInsideRect(_taskWidgetRect, screenPos)) return true;
            if (IsPointInsideRect(_celBannerRect, screenPos)) return true;
            if (IsPointInsideRect(_toastRect, screenPos)) return true;
            return false;
        }

        public void Initialize(CivilizationPresentationRoot presentation, CivilizationUIManager legacy, RuntimeTimeController time)
        {
            _presentation = presentation;
            _legacy = legacy;
            _time = time;
            _catalog = VisualAssetCatalog.Instance;

            if (_initialized) return;
            _initialized = true;

            LocalizationManager.EnsureInitialized();
            _pendingLanguage = PlayerPrefs.HasKey(LanguagePrefKey)
                ? (Language)PlayerPrefs.GetInt(LanguagePrefKey, (int)Language.English)
                : LocalizationManager.Instance.CurrentLanguage;
            LocalizationManager.Instance.SetLanguage(_pendingLanguage);

            if (PlayerPrefs.HasKey("civ.quality"))
            {
                QualitySettings.SetQualityLevel(PlayerPrefs.GetInt("civ.quality", 1), true);
            }
            if (PlayerPrefs.HasKey("civ.shadows"))
            {
                _shadowsEnabled = PlayerPrefs.GetInt("civ.shadows", 1) != 0;
                var sunGo = GameObject.Find("DirectionalSun");
                var sunLight = sunGo != null ? sunGo.GetComponent<Light>() : null;
                if (sunLight != null) sunLight.shadows = _shadowsEnabled ? LightShadows.Soft : LightShadows.None;
            }
            if (_legacy?.Settings != null && PlayerPrefs.HasKey("civ.autopause"))
            {
                _legacy.Settings.AutoPauseOnCrisis = PlayerPrefs.GetInt("civ.autopause", 1) != 0;
            }
            if (PlayerPrefs.HasKey("civ.audio_on"))
            {
                _audioEnabled = PlayerPrefs.GetInt("civ.audio_on", 1) != 0;
                AudioListener.volume = _audioEnabled ? 1f : 0f;
            }
            if (PlayerPrefs.HasKey("civ.haptics"))
            {
                _hapticsEnabled = PlayerPrefs.GetInt("civ.haptics", 1) != 0;
                BronzeAgeTheme.HapticsEnabled = _hapticsEnabled;
            }
            _cameraSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("civ.cam_sens", 1.0f), 0.5f, 2.0f);
            _uiScale = Mathf.Clamp(PlayerPrefs.GetFloat("civ.ui_scale", 1.0f), 0.88f, 1.12f);
            _advisorCritOnly = PlayerPrefs.GetInt("civ.adv_crit_only", 0) != 0;
            _advisorStage = PlayerPrefs.GetInt("civ.onboard_step", 0);

            LoadFonts();
            EnsureEventSystem();
            BuildCanvas();

            LocalizationManager.Instance.OnLanguageChanged += OnLanguageChanged;
            if (_presentation?.Time != null)
                _presentation.Time.OnDayStepped += HandleSimDayStepped;
            if (_presentation?.MapLayers != null)
                _presentation.MapLayers.OnOverlayLensChanged += HandleOverlayLensChanged;
        }

        private void OnDestroy()
        {
            if (LocalizationManager.Instance != null)
                LocalizationManager.Instance.OnLanguageChanged -= OnLanguageChanged;
            if (_presentation?.Time != null)
                _presentation.Time.OnDayStepped -= HandleSimDayStepped;
            if (_presentation?.MapLayers != null)
                _presentation.MapLayers.OnOverlayLensChanged -= HandleOverlayLensChanged;
            if (_canvas != null)
            {
                Destroy(_canvas.gameObject);
                _canvas = null;
            }
            _canvasScaler = null;
            _initialized = false;
        }

        private void HandleSimDayStepped(HistoricalDate _)
        {
            _hudDirty = true;
            _drawerDirty = true;
            _advisorDirty = true;
        }

        private void HandleOverlayLensChanged(MapLayerType _)
        {
            RefreshOverlayLabels();
            _legacy?.LivingWorldBridge?.MapOverlays?.MarkDirty();
            _legacy?.LivingWorldBridge?.MapOverlays?.Synchronize(_presentation?.AuthoritativeWorld, _presentation?.MapLayers);
        }

        private void Update()
        {
            if (!_initialized) return;

            Rect curSafe = Screen.safeArea;
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH ||
                Mathf.Abs(curSafe.x - _lastSafeArea.x) > 0.5f || Mathf.Abs(curSafe.y - _lastSafeArea.y) > 0.5f ||
                Mathf.Abs(curSafe.width - _lastSafeArea.width) > 0.5f || Mathf.Abs(curSafe.height - _lastSafeArea.height) > 0.5f)
            {
                ApplyLayoutDirection();
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= UnityEngine.Time.unscaledDeltaTime;
                if (_toastTimer <= 0f && _toastBox != null) _toastBox.SetActive(false);
            }
            if (_celBannerTimer > 0f)
            {
                _celBannerTimer -= UnityEngine.Time.unscaledDeltaTime;
                if (_celBannerTimer <= 0f && _celBannerRoot != null)
                {
                    _celBannerRoot.SetActive(false);
                    TryShowNextQueuedCelebration();
                }
            }

            if (_drawerRoot != null && _drawerRoot.activeSelf && _drawerOpenScale < 0.999f)
            {
                _drawerOpenScale = Mathf.MoveTowards(_drawerOpenScale, 1f, UnityEngine.Time.unscaledDeltaTime * 6f);
                float sc = _drawerOpenScale * _drawerFitScale;
                _drawerRoot.transform.localScale = new Vector3(sc, sc, 1f);
            }

            if (_hudRoot != null && HudActive) UpdateMapLabels();
            if (!HudActive) return;

            bool simPaused = _time != null && _time.IsPaused;
            _idleRefreshAccum += UnityEngine.Time.unscaledDeltaTime;
            bool periodicTick = _idleRefreshAccum >= (simPaused ? 1.0f : 0.45f);
            if (periodicTick) _idleRefreshAccum = 0f;

            if (_hudDirty || (!simPaused && periodicTick))
            {
                _hudDirty = false;
                RefreshHudValues();
            }
            else if (simPaused && periodicTick)
            {
                TryShowNextQueuedCelebration();
            }

            if (_advisorDirty)
            {
                _advisorDirty = false;
                RefreshAdvisorCard();
            }

            if (_activeDrawer != DrawerTab.None && (_drawerDirty || (!simPaused && periodicTick)) && !IsActiveDeckPreviewOpen())
            {
                _drawerDirty = false;
                RefreshActiveDrawer();
            }
        }

        public void ShowEntityInspector(SelectionEntityType type, uint id, uint secondaryId = 0, string categoryTag = "")
        {
            if (type == SelectionEntityType.None || id == 0)
            {
                if (_activeDrawer == DrawerTab.EntityInspector) CloseDrawer();
                return;
            }
            _entityType = type;
            _entityId = id;
            _entitySecondaryId = secondaryId;
            _entityCategoryTag = categoryTag ?? string.Empty;

            if (type == SelectionEntityType.AgriculturalRegion) _inspectedParcelId = id;
            else if (type == SelectionEntityType.Settlement && id <= 4) _inspectedSettlementId = id;
            else if (type == SelectionEntityType.MilitaryFormation) _inspectedFormationId = id;
            else if (secondaryId > 0 && secondaryId <= 4) _inspectedSettlementId = secondaryId;

            OpenDrawer(DrawerTab.EntityInspector);
        }

        public void ShowFarmland(uint parcelId)
        {
            _inspectedParcelId = parcelId > 0 ? parcelId : 1;
            OpenDrawer(DrawerTab.Farmland);
        }

        public void HideFarmland()
        {
            if (_activeDrawer == DrawerTab.Farmland) CloseDrawer();
        }

        public void ShowSettlement(uint settlementId)
        {
            _inspectedSettlementId = settlementId > 0 ? settlementId : 1;
            _realmShowResearch = true;
            OpenDrawer(DrawerTab.Realm);
        }

        public void ShowConstruction(uint projectId)
        {
            OpenDrawer(DrawerTab.Construction);
        }

        public void ShowMilitary(uint formationId)
        {
            _inspectedFormationId = formationId > 0 ? formationId : 1;
            OpenDrawer(DrawerTab.Military);
        }

        public void ShowCommerce()
        {
            _commShowDiplo = false;
            OpenDrawer(DrawerTab.Commerce);
        }

        public void ShowCrisisAutoPauseToast(string alertTitle)
        {
            string prefix = LocalizationManager.Instance.T("ui.toast.autopause_crisis", "Paused on Critical Alert: ");
            ShowToast(FormatDynamic(prefix + LocalizeSimText(alertTitle), 44), 4.5f);
        }

        public void ShowToast(string message, float duration = 3.5f)
        {
            if (_toastBox == null || _toastText == null) return;
            ApplyFont(_toastText);
            _toastText.alignment = TextAnchor.MiddleCenter;
            _toastText.text = FormatDynamic(message, 46);
            _toastBox.SetActive(true);
            _toastTimer = duration;
        }

        private void LoadFonts()
        {
            _latinFont = Resources.Load<Font>("Localization/NotoSans-Bold")
                         ?? Resources.Load<Font>("Localization/NotoSans-Regular")
                         ?? Font.CreateDynamicFontFromOSFont("Arial", 22);

            _arabicFont = Resources.Load<Font>("Localization/NotoNaskhArabic-Bold")
                          ?? Resources.Load<Font>("Localization/NotoNaskhArabic-Regular");
            _arabicRegularFont = Resources.Load<Font>("Localization/NotoNaskhArabic-Regular") ?? _arabicFont;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (Application.isPlaying) DontDestroyOnLoad(es);
        }

        private void BuildCanvas()
        {
            var root = new GameObject("MobileGameUI_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (Application.isPlaying) DontDestroyOnLoad(root);

            _canvas = root.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;

            var scaler = root.GetComponent<CanvasScaler>();
            _canvasScaler = scaler;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f / _uiScale, 1080f / _uiScale);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            _hudRoot = CreateContainer(root.transform, "HudRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            BuildMapLabelsLayer(_hudRoot.transform);
            BuildTopBar(_hudRoot.transform);
            BuildSubBar(_hudRoot.transform);
            BuildOverlayControls(_hudRoot.transform);
            BuildGuidedTaskWidget(_hudRoot.transform);
            BuildCameraControls(_hudRoot.transform);
            BuildPlacementControls(_hudRoot.transform);
            BuildAdvisorBanner(_hudRoot.transform);
            BuildBottomNavBar(_hudRoot.transform);
            BuildInspectorDrawer(_hudRoot.transform);
            BuildCelebrationBanner(root.transform);
            BuildToast(root.transform);

            BuildLanguageOverlay(root.transform);

            _hudRoot.SetActive(false);
            _languageOverlay.SetActive(true);
            RefreshLanguageOverlayTexts();
            ApplyLayoutDirection();
        }

        private void BuildLanguageOverlay(Transform parent)
        {
            _languageOverlay = CreateContainer(parent, "LanguageGateOverlay", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var scrim = _languageOverlay.AddComponent<Image>();
            scrim.color = ScrimColor;

            var cardGo = CreatePanel(_languageOverlay.transform, "LanguageCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 500f),
                _catalog != null ? _catalog.uiPanelBeige : null, ParchmentFill);

            _langTitleText = CreateText(cardGo.transform, "LangTitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(800f, 64f),
                38, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);

            _langSubtitleText = CreateText(cardGo.transform, "LangSubtitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -126f), new Vector2(780f, 70f),
                24, FontStyle.Normal, new Color(0.28f, 0.19f, 0.11f, 1f), TextAnchor.MiddleCenter);

            _langEnBtn = CreateStyledButton(cardGo.transform, "BtnEnglish", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-188f, -12f), new Vector2(340f, 96f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 30, () => SelectPendingLanguage(Language.English));

            _langArBtn = CreateStyledButton(cardGo.transform, "BtnArabic", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(188f, -12f), new Vector2(340f, 96f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 30, () => SelectPendingLanguage(Language.Arabic));

            _langConfirmBtn = CreateStyledButton(cardGo.transform, "BtnConfirmLanguage", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 68f), new Vector2(480f, 84f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 27, ConfirmLanguageSelection);
            _langConfirmText = _langConfirmBtn.GetComponentInChildren<Text>();

            BuildStartGateModeAndDifficulty(cardGo.transform);
        }

        private void SelectPendingLanguage(Language lang)
        {
            _pendingLanguage = lang;
            LocalizationManager.Instance.SetLanguage(lang);
            RefreshLanguageOverlayTexts();
        }

        private void ConfirmLanguageSelection()
        {
            _uiConsumeUntilFrame = UnityEngine.Time.frameCount + 3;
            LocalizationManager.Instance.SetLanguage(_pendingLanguage);
            PlayerPrefs.SetInt(LanguagePrefKey, (int)_pendingLanguage);
            PlayerPrefs.Save();

            if (_languageOverlay != null) _languageOverlay.SetActive(false);
            if (_hudRoot != null) _hudRoot.SetActive(true);

            ApplySelectedStartModeOnEnterKingdom();
            ApplyLayoutDirection();
            RefreshAllLocalizedLabels();
            ShowToast(L("ui.toast.language_set", "Language set.", 42), 2.5f);
        }

        private void BuildTopBar(Transform parent)
        {
            var bar = CreatePanel(parent, "TopBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -52f), new Vector2(0f, 104f),
                _catalog != null ? _catalog.uiPanelBrown : null, BronzeFill);
            _topBarRect = bar.GetComponent<RectTransform>();

            var titleGo = CreateContainer(bar.transform, "TitleBlock", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(268f, 0f), new Vector2(512f, 0f));
            _topTitleBlock = titleGo.GetComponent<RectTransform>();
            _kingdomTitleText = CreateText(titleGo.transform, "KingdomTitle", new Vector2(0.5f, 0.70f), new Vector2(0.5f, 0.70f), Vector2.zero, new Vector2(492f, 38f),
                25, FontStyle.Bold, GoldAccent, TextAnchor.MiddleLeft);
            _dateSeasonText = CreateText(titleGo.transform, "DateSeason", new Vector2(0.5f, 0.28f), new Vector2(0.5f, 0.28f), Vector2.zero, new Vector2(496f, 34f),
                18, FontStyle.Normal, InkLight, TextAnchor.MiddleLeft);
            _dateSeasonText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _dateSeasonText.resizeTextForBestFit = true;
            _dateSeasonText.resizeTextMinSize = 13;
            _dateSeasonText.resizeTextMaxSize = 18;

            var statsGo = CreateContainer(bar.transform, "MetricsBlock", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(18f, 0f), new Vector2(830f, 0f));
            _topMetricsBlock = statsGo.GetComponent<RectTransform>();
            _popStatText = CreateMetricBadge(statsGo.transform, "MetricPop", -328f);
            _treasuryStatText = CreateMetricBadge(statsGo.transform, "MetricTreasury", -164f);
            _foodStatText = CreateMetricBadge(statsGo.transform, "MetricFood", 0f);
            _stabilityStatText = CreateMetricBadge(statsGo.transform, "MetricStability", 164f);
            _troopsStatText = CreateMetricBadge(statsGo.transform, "MetricTroops", 328f);

            var spdGo = CreateContainer(bar.transform, "SpeedBlock", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-260f, 0f), new Vector2(500f, 0f));
            _topSpeedBlock = spdGo.GetComponent<RectTransform>();

            _pauseBtn = CreateStyledButton(spdGo.transform, "BtnPause", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-204f, 0f), new Vector2(78f, 60f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 19, () => _time?.TogglePause());
            _speed1Btn = CreateStyledButton(spdGo.transform, "Btn1x", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-128f, 0f), new Vector2(62f, 60f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 19, () => _time?.SetSpeed1X());
            _speed2Btn = CreateStyledButton(spdGo.transform, "Btn2x", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62f, 0f), new Vector2(62f, 60f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 19, () => _time?.SetSpeed2X());
            _speed5Btn = CreateStyledButton(spdGo.transform, "Btn5x", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(4f, 0f), new Vector2(62f, 60f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 19, () => _time?.SetSpeed5X());
            _stepDayBtn = CreateStyledButton(spdGo.transform, "BtnDay", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(84f, 0f), new Vector2(88f, 60f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18, () => _time?.StepSingleDay());
            _topSettingsBtn = CreateStyledButton(spdGo.transform, "BtnTopSettings", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(188f, 0f), new Vector2(108f, 60f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 18, () => ToggleDrawer(DrawerTab.Settings));
        }

        private Text CreateMetricBadge(Transform parent, string name, float offsetX)
        {
            var box = CreatePanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(offsetX, 0f), new Vector2(156f, 78f),
                _catalog != null ? _catalog.uiPanelInsetBrown : null, new Color(0.16f, 0.11f, 0.07f, 0.92f));
            var txt = CreateText(box.transform, name + "_Label", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-10f, -6f),
                18, FontStyle.Bold, InkLight, TextAnchor.MiddleCenter);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 15;
            txt.resizeTextMaxSize = 19;
            return txt;
        }

        private void BuildSubBar(Transform parent)
        {
            var sub = CreateContainer(parent, "SubQuickBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(1240f, 52f));
            _subBarRect = sub.GetComponent<RectTransform>();

            _subBarItems.Clear();
            AddSubItem(sub.transform, "CityThebes", "ui.city.thebes", "Thebes", () => FocusCity(1));
            AddSubItem(sub.transform, "CityMemphis", "ui.city.memphis", "Memphis", FocusMemphis);
            AddSubItem(sub.transform, "CityFayum", "ui.city.fayum", "Fayum", FocusFayum);
            AddSubItem(sub.transform, "CityRamses", "ui.city.ramses", "Per-Ramses", () => FocusCity(2));
            AddSubItem(sub.transform, "CityByblos", "ui.city.byblos", "Byblos", () => FocusCity(3));
            AddSubItem(sub.transform, "CityTimna", "ui.city.timna", "Timna", () => FocusCity(4));
        }

        private void AddSubItem(Transform parent, string name, string key, string fallback, Action onClick)
        {
            var btn = CreateStyledButton(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(192f, 50f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 19, onClick);
            _subBarItems.Add((btn, key, fallback, onClick));
        }

        private void BuildAdvisorBanner(Transform parent)
        {
            _advisorCard = CreatePanel(parent, "AdvisorCard", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(304f, 198f), new Vector2(580f, 194f),
                _catalog != null ? _catalog.uiPanelBeige : null, ParchmentFill);
            _advisorRect = _advisorCard.GetComponent<RectTransform>();

            _advisorTitleText = CreateText(_advisorCard.transform, "AdvisorTitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(536f, 42f),
                20, FontStyle.Bold, InkDark, TextAnchor.MiddleLeft);
            _advisorTitleText.resizeTextForBestFit = true;
            _advisorTitleText.resizeTextMinSize = 16;
            _advisorTitleText.resizeTextMaxSize = 20;

            _advisorBodyText = CreateText(_advisorCard.transform, "AdvisorBody", new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), new Vector2(0f, 2f), new Vector2(536f, 68f),
                17, FontStyle.Normal, new Color(0.24f, 0.16f, 0.09f, 1f), TextAnchor.MiddleLeft);
            _advisorBodyText.resizeTextForBestFit = true;
            _advisorBodyText.resizeTextMinSize = 14;
            _advisorBodyText.resizeTextMaxSize = 17;

            _advisorActionBtn = CreateStyledButton(_advisorCard.transform, "AdvisorAction", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(146f, 34f), new Vector2(248f, 46f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 18, ExecuteAdvisorStepAction);
            _advisorActionRect = _advisorActionBtn.GetComponent<RectTransform>();
            _advisorActionText = _advisorActionBtn.GetComponentInChildren<Text>();

            _advisorDismissBtn = CreateStyledButton(_advisorCard.transform, "AdvisorDismiss", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-104f, 34f), new Vector2(166f, 46f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, DismissOrNextAdvisor);
            _advisorDismissRect = _advisorDismissBtn.GetComponent<RectTransform>();
            _advisorDismissText = _advisorDismissBtn.GetComponentInChildren<Text>();
        }

        private void BuildOverlayControls(Transform parent)
        {
            _overlayToggleBtn = CreateStyledButton(parent, "BtnMapOverlays", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(146f, -136f), new Vector2(240f, 50f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 18, ToggleOverlayMenu);
            _overlayToggleRect = _overlayToggleBtn.GetComponent<RectTransform>();

            _overlayPanel = CreatePanel(parent, "MapOverlayPanel", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(292f, -306f), new Vector2(540f, 276f),
                _catalog != null ? _catalog.uiPanelBrown : null, BronzeFill);
            _overlayPanelRect = _overlayPanel.GetComponent<RectTransform>();

            _overlayButtons.Clear();
            var defs = new (MapLayerType lens, string key, string fallback)[]
            {
                (MapLayerType.None, "ui.overlay.clear", "Clear"),
                (MapLayerType.Agriculture, "ui.overlay.crops", "Crops"),
                (MapLayerType.Infrastructure, "ui.overlay.water", "Irrigation"),
                (MapLayerType.Population, "ui.overlay.pop", "People"),
                (MapLayerType.Economy, "ui.overlay.econ", "Economy"),
                (MapLayerType.Trade, "ui.overlay.trade", "Trade"),
                (MapLayerType.Military, "ui.overlay.mil", "Military"),
                (MapLayerType.Projects, "ui.overlay.build", "Projects"),
                (MapLayerType.Culture, "ui.overlay.culture", "Culture"),
                (MapLayerType.Diplomacy, "ui.overlay.diplo", "Diplomacy")
            };

            for (int i = 0; i < defs.Length; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x = -195f + col * 130f;
                float y = 88f - row * 54f;
                var d = defs[i];
                var btn = CreateStyledButton(_overlayPanel.transform, $"Ov_{d.lens}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, y), new Vector2(122f, 46f),
                    _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16,
                    () => SelectOverlayLens(d.lens));
                _overlayButtons.Add((btn, d.lens, d.key, d.fallback));
            }

            _overlayLegendText = CreateText(_overlayPanel.transform, "OverlayLegend", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 30f), new Vector2(506f, 48f), 15, FontStyle.Normal, InkLight, TextAnchor.MiddleCenter);
            _overlayLegendText.raycastTarget = false;
            _overlayPanel.SetActive(false);
        }

        private void BuildCameraControls(Transform parent)
        {
            _cameraBar = CreatePanel(parent, "CameraControlsBar", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-134f, -136f), new Vector2(246f, 50f),
                _catalog != null ? _catalog.uiPanelBrown : null, BronzeFill);
            _cameraBarRect = _cameraBar.GetComponent<RectTransform>();

            CreateStyledButton(_cameraBar.transform, "CamZoomIn", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-87f, 0f), new Vector2(54f, 44f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 22, () => AdjustCameraZoom(-34f)).GetComponentInChildren<Text>().text = "+";

            CreateStyledButton(_cameraBar.transform, "CamZoomOut", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-29f, 0f), new Vector2(54f, 44f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 22, () => AdjustCameraZoom(+42f)).GetComponentInChildren<Text>().text = "-";

            _camRotateBtn = CreateStyledButton(_cameraBar.transform, "CamRotate", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(29f, 0f), new Vector2(54f, 44f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 20, RotateCameraStep);
            _camRotateBtn.GetComponentInChildren<Text>().text = "R";

            _camResetBtn = CreateStyledButton(_cameraBar.transform, "CamReset", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(87f, 0f), new Vector2(54f, 44f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 18, ResetCameraHome);
            _camResetBtn.GetComponentInChildren<Text>().text = "H";
        }

        private void BuildPlacementControls(Transform parent)
        {
            _placementBar = CreatePanel(parent, "WorldPlacementBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 168f), new Vector2(920f, 128f),
                _catalog != null ? _catalog.uiPanelBeige : null, ParchmentFill);
            _placementBarRect = _placementBar.GetComponent<RectTransform>();

            _placementStatusText = CreateText(_placementBar.transform, "PlacementStatus", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -26f), new Vector2(876f, 40f), 20, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
            _placementStatusText.raycastTarget = false;

            _placementRotateBtn = CreateStyledButton(_placementBar.transform, "PlaceRotate", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-325f, 36f), new Vector2(180f, 50f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18, () =>
                {
                    var pp = _legacy?.LivingWorldBridge?.PlacementPreview;
                    if (pp != null) { pp.RotateStep(45f); UpdatePlacementValidationUI(); }
                });
            _placementGridBtn = CreateStyledButton(_placementBar.transform, "PlaceGrid", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-132f, 36f), new Vector2(170f, 50f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18, () =>
                {
                    var pp = _legacy?.LivingWorldBridge?.PlacementPreview;
                    if (pp != null)
                    {
                        pp.SnapToGrid = !pp.SnapToGrid;
                        pp.ShowPlacement(_placementCardId, pp.CurrentWorldPos, pp.CurrentYaw, pp.CurrentRadius);
                        UpdatePlacementValidationUI();
                    }
                });
            _placementConfirmBtn = CreateStyledButton(_placementBar.transform, "PlaceConfirm", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(118f, 36f), new Vector2(280f, 50f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 19, ConfirmWorldPlacement);
            _placementCancelBtn = CreateStyledButton(_placementBar.transform, "PlaceCancel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(342f, 36f), new Vector2(146f, 50f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 18, ExitPlacementMode);

            _placementBar.SetActive(false);
        }

        private void EnterPlacementMode(string cardId, string title, float cost, Action onConfirmBuild)
        {
            _placementCardId = cardId ?? string.Empty;
            _placementTitle = title ?? "Building";
            _placementCost = cost;
            _placementOnConfirm = onConfirmBuild;

            CloseDrawer();
            if (_advisorCard != null) _advisorCard.SetActive(false);

            float radius = _placementCardId == "con_temple" ? 9.5f : 7f;
            Vector2 cityPos = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            Vector3 initialSpot = FindNearestValidPlacementSpot(cityPos, radius);

            _presentation?.Camera?.FocusOn(new MapPoint2D(initialSpot.x, initialSpot.z), 74f);

            var pp = _legacy?.LivingWorldBridge?.PlacementPreview;
            pp?.ShowPlacement(_placementCardId, initialSpot, 0f, radius);

            var wic = _legacy?.GetComponent<WorldInteractionController>();
            if (wic != null)
            {
                wic.IsPlacementModeActive = true;
                wic.IgnorePlacementInputUntil = UnityEngine.Time.unscaledTime + 0.35f;
                wic.OnPlacementWorldSample = wp =>
                {
                    pp?.ShowPlacement(_placementCardId, wp, pp.CurrentYaw, pp.CurrentRadius);
                    UpdatePlacementValidationUI();
                };
                wic.OnPlacementWorldTap = wp =>
                {
                    pp?.ShowPlacement(_placementCardId, wp, pp.CurrentYaw, pp.CurrentRadius);
                    UpdatePlacementValidationUI();
                };
            }

            if (_placementBar != null) _placementBar.SetActive(true);
            UpdatePlacementValidationUI();
            _legacy?.PlayUiCue(UiAudioCue.Select);
        }

        private static Vector3 FindNearestValidPlacementSpot(Vector2 cityPos, float radius)
        {
            float[,] offsets =
            {
                { 56f, -48f }, { 68f, -42f }, { 72f, 18f }, { 58f, 42f },
                { 84f, -18f }, { 48f, -62f }, { 96f, -32f }, { 104f, 14f },
                { 44f, 56f }, { -64f, 18f }, { -68f, -28f }
            };
            for (int i = 0; i < offsets.GetLength(0); i++)
            {
                float cx = cityPos.x + offsets[i, 0];
                float cz = cityPos.y + offsets[i, 1];
                if (WorldSpatialPhysics.ValidatePlacement(cx, cz, radius) == WorldSpatialPhysics.PlacementValidationResult.Valid)
                    return new Vector3(cx, NileGeography.SampleGroundHeight(cx, cz), cz);
            }

            for (float r = 45f; r <= 125f; r += 20f)
            {
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * Mathf.PI * 0.25f;
                    float cx = cityPos.x + Mathf.Cos(ang) * r;
                    float cz = cityPos.y + Mathf.Sin(ang) * r;
                    if (WorldSpatialPhysics.ValidatePlacement(cx, cz, radius) == WorldSpatialPhysics.PlacementValidationResult.Valid)
                        return new Vector3(cx, NileGeography.SampleGroundHeight(cx, cz), cz);
                }
            }

            float fx = cityPos.x + 28f;
            float fz = cityPos.y - 14f;
            float rEdge = NileGeography.GetRiverCenterX(fz) + NileGeography.GetRiverHalfWidth(fz) + 14f;
            if (fx < rEdge) fx = rEdge;
            return new Vector3(fx, NileGeography.SampleGroundHeight(fx, fz), fz);
        }

        private void UpdatePlacementValidationUI()
        {
            if (_placementBar == null || !_placementBar.activeSelf) return;
            var pp = _legacy?.LivingWorldBridge?.PlacementPreview;
            var world = _presentation?.AuthoritativeWorld;
            float treasury = world?.GetPolity(_presentation.PlayerKingdomId)?.TreasurySilverDeben ?? 0f;
            var res = pp != null ? pp.LastValidation : WorldSpatialPhysics.PlacementValidationResult.OutOfBounds;
            bool affordable = treasury >= _placementCost;
            bool valid = res == WorldSpatialPhysics.PlacementValidationResult.Valid && affordable;

            string msg = !affordable
                ? LocalizationManager.Instance.T("ui.place.err_funds", "Blocked: Insufficient Silver Deben")
                : res switch
                {
                    WorldSpatialPhysics.PlacementValidationResult.BlockedByWater => LocalizationManager.Instance.T("ui.place.err_water", "Blocked: Too close to Nile / Sea water"),
                    WorldSpatialPhysics.PlacementValidationResult.BlockedByStructure => LocalizationManager.Instance.T("ui.place.err_struct", "Blocked: Overlaps existing building or wall"),
                    WorldSpatialPhysics.PlacementValidationResult.OutOfBounds => LocalizationManager.Instance.T("ui.place.err_bounds", "Blocked: Outside surveyed terrain bounds"),
                    _ => LocalizationManager.Instance.T("ui.place.valid", "Valid Site · Drag or tap soil to position")
                };

            SetLabel(_placementStatusText, FormatDynamic($"{_placementTitle} — {msg}", 68), TextAnchor.MiddleCenter);
            if (_placementStatusText != null)
                _placementStatusText.color = valid ? BronzeAgeTheme.StatusPositive : BronzeAgeTheme.StatusCritical;

            SetLabel(_placementRotateBtn, L("ui.place.rotate", "Rotate 45°", 18), TextAnchor.MiddleCenter);
            string gridLbl = pp != null && pp.SnapToGrid ? LocalizationManager.Instance.T("ui.place.grid_on", "Grid: On") : LocalizationManager.Instance.T("ui.place.grid_off", "Grid: Off");
            SetLabel(_placementGridBtn, FormatDynamic(gridLbl, 16), TextAnchor.MiddleCenter);
            SetLabel(_placementConfirmBtn, FormatDynamic($"{LocalizationManager.Instance.T("ui.place.confirm", "Build Here")} ({D(_placementCost)})", 28), TextAnchor.MiddleCenter);
            SetLabel(_placementCancelBtn, L("ui.preview.cancel_btn", "Cancel", 14), TextAnchor.MiddleCenter);

            if (_placementConfirmBtn != null) _placementConfirmBtn.interactable = valid;
        }

        private void ConfirmWorldPlacement()
        {
            var pp = _legacy?.LivingWorldBridge?.PlacementPreview;
            if (pp == null || pp.LastValidation != WorldSpatialPhysics.PlacementValidationResult.Valid) return;

            Vector3 pos = pp.CurrentWorldPos;
            float yaw = pp.CurrentYaw;
            _legacy?.LivingWorldBridge?.Buildings?.EnqueuePlacementAnchor(_inspectedSettlementId, pos.x, pos.z, yaw);

            _placementOnConfirm?.Invoke();
            _legacy?.PlayActionPulseAt(pos, pp.CurrentRadius);
            _legacy?.PlayUiCue(UiAudioCue.Confirm);
            BronzeAgeTheme.TriggerHaptic(true);
            ExitPlacementMode();
        }

        private void ExitPlacementMode()
        {
            var pp = _legacy?.LivingWorldBridge?.PlacementPreview;
            pp?.HidePreview();
            var wic = _legacy?.GetComponent<WorldInteractionController>();
            if (wic != null)
            {
                wic.IsPlacementModeActive = false;
                wic.OnPlacementWorldSample = null;
                wic.OnPlacementWorldTap = null;
            }
            if (_placementBar != null) _placementBar.SetActive(false);
            RefreshAdvisorCard();
        }

        private void ToggleOverlayMenu()
        {
            _overlayMenuOpen = !_overlayMenuOpen;
            if (_overlayPanel != null)
            {
                _overlayPanel.SetActive(_overlayMenuOpen);
                if (_overlayMenuOpen) _overlayPanel.transform.SetAsLastSibling();
            }
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshOverlayLabels();
            RefreshProgressionHudWidget();
        }

        private void SelectOverlayLens(MapLayerType lens)
        {
            var prog = _presentation?.AuthoritativeWorld?.Progression;
            if (lens != MapLayerType.None && !IsOverlayLensUnlocked(lens, prog))
            {
                _legacy?.PlayUiCue(UiAudioCue.Error);
                ShowToast(L("ui.toast.feature_locked", "System locked — advance the Guided Chronicle to unlock.", 46));
                return;
            }
            if (lens == MapLayerType.None) _presentation?.MapLayers?.SetAnalyticalOverlay(MapLayerType.None);
            else _presentation?.MapLayers?.ToggleAnalyticalOverlay(lens);
            _legacy?.PlayUiCue(UiAudioCue.Select);
            BronzeAgeTheme.TriggerHaptic(false);
            RefreshOverlayLabels();
        }

        private void RefreshOverlayLabels()
        {
            if (_overlayToggleBtn == null) return;
            MapLayerType cur = _presentation?.MapLayers?.ActiveAnalyticalOverlay ?? MapLayerType.None;
            string curLabel = cur switch
            {
                MapLayerType.Agriculture => LocalizationManager.Instance.T("ui.overlay.crops", "Crops"),
                MapLayerType.Infrastructure => LocalizationManager.Instance.T("ui.overlay.water", "Irrigation"),
                MapLayerType.Population => LocalizationManager.Instance.T("ui.overlay.pop", "People"),
                MapLayerType.Economy => LocalizationManager.Instance.T("ui.overlay.econ", "Economy"),
                MapLayerType.Trade => LocalizationManager.Instance.T("ui.overlay.trade", "Trade"),
                MapLayerType.Military => LocalizationManager.Instance.T("ui.overlay.mil", "Military"),
                MapLayerType.Projects => LocalizationManager.Instance.T("ui.overlay.build", "Projects"),
                MapLayerType.Culture => LocalizationManager.Instance.T("ui.overlay.culture", "Culture"),
                MapLayerType.Diplomacy => LocalizationManager.Instance.T("ui.overlay.diplo", "Diplomacy"),
                _ => LocalizationManager.Instance.T("ui.overlay.off", "None")
            };
            string btnStr = $"{LocalizationManager.Instance.T("ui.overlay.btn", "Layers")}: {curLabel}";
            SetLabel(_overlayToggleBtn, FormatDynamic(btnStr, 26), TextAnchor.MiddleCenter);

            for (int i = 0; i < _overlayButtons.Count; i++)
            {
                var item = _overlayButtons[i];
                SetLabel(item.btn, L(item.key, item.fallback, 16), TextAnchor.MiddleCenter);
                bool active = cur == item.lens;
                var img = item.btn.GetComponent<Image>();
                var txt = item.btn.GetComponentInChildren<Text>();
                if (img != null) img.color = active ? GoldAccent : ParchmentFill;
                if (txt != null) txt.color = InkDark;
            }

            string legendKey = cur switch
            {
                MapLayerType.Agriculture => "ui.overlay.legend_crops",
                MapLayerType.Infrastructure => "ui.overlay.legend_water",
                MapLayerType.Population => "ui.overlay.legend_pop",
                MapLayerType.Economy => "ui.overlay.legend_econ",
                MapLayerType.Trade => "ui.overlay.legend_trade",
                MapLayerType.Military => "ui.overlay.legend_mil",
                MapLayerType.Projects => "ui.overlay.legend_build",
                MapLayerType.Culture => "ui.overlay.legend_culture",
                MapLayerType.Diplomacy => "ui.overlay.legend_diplo",
                _ => "ui.overlay.legend_none"
            };
            string legendFallback = cur switch
            {
                MapLayerType.Agriculture => "Green: Fertile Crops · Gold: Growing · Amber: Fallow",
                MapLayerType.Infrastructure => "Cyan: Irrigated Basin · Red: Dry · Blue: City Depot",
                MapLayerType.Population => "Ring Size: City Population · Green: Calm · Amber: Unrest",
                MapLayerType.Economy => "Gold: Strong Grain Market · Amber: Low Market Reserve",
                MapLayerType.Trade => "Gold: Nile Barge Lane · Cyan: Byblos · Amber: Sinai Caravan",
                MapLayerType.Military => "Crimson Ring: Army Power & Fortified Readiness Perimeter",
                MapLayerType.Projects => "Turquoise Halo: Active Royal Monument Construction Sites",
                MapLayerType.Culture => "Gold Halo: Consecrated Temples & Regional Cultural Prestige",
                MapLayerType.Diplomacy => "Green Pact Ribbon: Trade Accord · Cyan: Warm · Amber: Neutral",
                _ => "Select a strategic lens to inspect live Nile telemetry."
            };
            SetLabel(_overlayLegendText, L(legendKey, legendFallback, 72), TextAnchor.MiddleCenter);
        }

        private void BuildBottomNavBar(Transform parent)
        {
            var nav = CreatePanel(parent, "BottomNavBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(1560f, 92f),
                _catalog != null ? _catalog.uiPanelBrown : null, BronzeFill);
            _navBarRect = nav.GetComponent<RectTransform>();

            _navItems.Clear();
            AddNavDomain(nav.transform, "Nav_Realm", DrawerTab.Realm, "ui.nav.realm", "Realm");
            AddNavDomain(nav.transform, "Nav_Farmland", DrawerTab.Farmland, "ui.nav.farmland", "Farmland");
            AddNavDomain(nav.transform, "Nav_Construction", DrawerTab.Construction, "ui.nav.construction", "Build");
            AddNavDomain(nav.transform, "Nav_Military", DrawerTab.Military, "ui.nav.military", "Military");
            AddNavDomain(nav.transform, "Nav_Commerce", DrawerTab.Commerce, "ui.nav.commerce", "Commerce");
            AddNavDomain(nav.transform, "Nav_Chronicle", DrawerTab.Chronicle, "ui.nav.chronicle", "Chronicle");
        }

        private void AddNavDomain(Transform parent, string name, DrawerTab tab, string key, string fallback)
        {
            var btn = CreateStyledButton(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(242f, 68f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 21, () => ToggleDrawer(tab));
            _navItems.Add((btn, tab, key, fallback));
        }

        private void BuildInspectorDrawer(Transform parent)
        {
            _drawerRoot = CreatePanel(parent, "InspectorDrawer", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-392f, -18f), new Vector2(760f, 772f),
                _catalog != null ? _catalog.uiPanelBeige : null, ParchmentFill);
            _drawerRect = _drawerRoot.GetComponent<RectTransform>();

            var hdr = CreatePanel(_drawerRoot.transform, "DrawerHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(736f, 76f),
                _catalog != null ? _catalog.uiPanelBrown : null, BronzeFill);

            _drawerTitleText = CreateText(hdr.transform, "DrawerTitle", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-32f, 0f), new Vector2(580f, 52f),
                25, FontStyle.Bold, GoldAccent, TextAnchor.MiddleLeft);
            _drawerTitleRect = _drawerTitleText.GetComponent<RectTransform>();

            _drawerCloseBtn = CreateStyledButton(hdr.transform, "BtnCloseDrawer", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-38f, 0f), new Vector2(56f, 56f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 24, CloseDrawer);
            _drawerCloseRect = _drawerCloseBtn.GetComponent<RectTransform>();
            var xText = _drawerCloseBtn.GetComponentInChildren<Text>();
            if (xText != null) xText.text = "X";

            _farmlandBody = CreateContainer(_drawerRoot.transform, "FarmlandBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _constructionBody = CreateContainer(_drawerRoot.transform, "ConstructionBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _realmBody = CreateContainer(_drawerRoot.transform, "RealmBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _militaryBody = CreateContainer(_drawerRoot.transform, "MilitaryBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _commerceBody = CreateContainer(_drawerRoot.transform, "CommerceBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _chronicleBody = CreateContainer(_drawerRoot.transform, "ChronicleBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _settingsBody = CreateContainer(_drawerRoot.transform, "SettingsBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _entityBody = CreateContainer(_drawerRoot.transform, "EntityInspectorBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            BuildAllCardDecks();

            _drawerRoot.SetActive(false);
        }

        private void BuildFarmlandTab(Transform body)
        {
            CreateStyledButton(body, "BtnPrevParcel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-226f, -104f), new Vector2(56f, 44f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 20, () => StepParcel(-1)).GetComponentInChildren<Text>().text = "<";
            _farmHeader = CreateText(body, "FarmParcelHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(360f, 44f),
                20, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
            CreateStyledButton(body, "BtnNextParcel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(226f, -104f), new Vector2(56f, 44f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 20, () => StepParcel(1)).GetComponentInChildren<Text>().text = ">";

            var inset = CreatePanel(body, "FarmMetricsInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -220f), new Vector2(550f, 174f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _farmMetrics = CreateText(inset.transform, "FarmMetricsText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -16f),
                17, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _farmWheatBtn = CreateStyledButton(body, "BtnPlantWheat", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-138f, -346f), new Vector2(266f, 58f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, () => ExecutePlantCrop(1));
            _farmBarleyBtn = CreateStyledButton(body, "BtnPlantBarley", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(138f, -346f), new Vector2(266f, 58f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, () => ExecutePlantCrop(2));
            _farmIrrigBtn = CreateStyledButton(body, "BtnDigSluice", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -418f), new Vector2(542f, 58f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ExecuteIrrigation);

            var cons = CreatePanel(body, "FarmConsequenceInset", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 96f), new Vector2(550f, 142f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _farmConsequence = CreateText(cons.transform, "FarmConsequenceText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f),
                15, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);
        }

        private void BuildConstructionTab(Transform body)
        {
            var inset = CreatePanel(body, "ConstrInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -214f), new Vector2(550f, 252f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _constrInfo = CreateText(inset.transform, "ConstrInfoText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -16f),
                16, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _constrGranaryBtn = CreateStyledButton(body, "BtnBuildGranary", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -386f), new Vector2(542f, 62f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, () => ExecuteCivicBuild("Royal Granary Expansion", 150f, true, "granary"));
            _constrFoundryBtn = CreateStyledButton(body, "BtnBuildFoundry", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -458f), new Vector2(542f, 62f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, () => ExecuteCivicBuild("Bronze Foundry", 180f, false, "foundry"));
            _constrMonumentBtn = CreateStyledButton(body, "BtnBuildMonument", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -530f), new Vector2(542f, 62f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ExecuteGrandMonument);
        }

        private void BuildRealmTab(Transform body)
        {
            _realmSubGovBtn = CreateStyledButton(body, "BtnRealmSubGov", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-138f, -104f), new Vector2(266f, 44f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 16, () => { _realmShowResearch = false; RefreshActiveDrawer(); });
            _realmSubResBtn = CreateStyledButton(body, "BtnRealmSubRes", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(138f, -104f), new Vector2(266f, 44f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, () => { _realmShowResearch = true; RefreshActiveDrawer(); });

            // Group A: Governance & Taxation
            _realmGovGroup = CreateContainer(body, "RealmGovGroup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var govInset = CreatePanel(_realmGovGroup.transform, "GovInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -242f), new Vector2(550f, 206f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _realmGovInfo = CreateText(govInset.transform, "GovInfoText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f),
                16, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _realmReformBtn = CreateStyledButton(_realmGovGroup.transform, "BtnEnactReform", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -388f), new Vector2(542f, 58f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, ExecutePoliticalReform);
            _realmTaxLowBtn = CreateStyledButton(_realmGovGroup.transform, "BtnTaxLow", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-138f, -458f), new Vector2(266f, 58f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, () => ExecuteTaxRate(0.06f));
            _realmTaxHighBtn = CreateStyledButton(_realmGovGroup.transform, "BtnTaxHigh", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(138f, -458f), new Vector2(266f, 58f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, () => ExecuteTaxRate(0.15f));
            _realmReliefBtn = CreateStyledButton(_realmGovGroup.transform, "BtnGrainRelief", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -528f), new Vector2(542f, 58f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ExecuteGrainRelief);

            // Group B: Citizens & Research
            _realmResGroup = CreateContainer(body, "RealmResGroup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateStyledButton(_realmResGroup.transform, "BtnPrevSettlement", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-226f, -158f), new Vector2(54f, 42f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 19, () => StepSettlement(-1)).GetComponentInChildren<Text>().text = "<";
            _realmCityHeader = CreateText(_realmResGroup.transform, "RealmCityHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(360f, 42f),
                18, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
            CreateStyledButton(_realmResGroup.transform, "BtnNextSettlement", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(226f, -158f), new Vector2(54f, 42f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 19, () => StepSettlement(1)).GetComponentInChildren<Text>().text = ">";

            var resInset = CreatePanel(_realmResGroup.transform, "ResInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(550f, 180f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _realmResInfo = CreateText(resInset.transform, "ResInfoText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f),
                16, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _realmSchoolBtn = CreateStyledButton(_realmResGroup.transform, "BtnScribalSchool", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -408f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, ExecuteCharterSchool);
            _realmFundResBtn = CreateStyledButton(_realmResGroup.transform, "BtnFundResearch", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -474f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, ExecuteFundResearch);
            _realmAdoptTechBtn = CreateStyledButton(_realmResGroup.transform, "BtnAdoptTech", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -540f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ExecuteAdoptTech);
        }

        private void BuildMilitaryTab(Transform body)
        {
            CreateStyledButton(body, "BtnPrevForm", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-226f, -104f), new Vector2(54f, 42f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 19, () => StepFormation(-1)).GetComponentInChildren<Text>().text = "<";
            _milHeader = CreateText(body, "MilHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(360f, 42f),
                18, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
            CreateStyledButton(body, "BtnNextForm", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(226f, -104f), new Vector2(54f, 42f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 19, () => StepFormation(1)).GetComponentInChildren<Text>().text = ">";

            var inset = CreatePanel(body, "MilInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -228f), new Vector2(550f, 186f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _milInfo = CreateText(inset.transform, "MilInfoText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f),
                16, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _milRecruitBtn = CreateStyledButton(body, "BtnMilRecruit", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -360f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, ExecuteRecruitSoldiers);
            _milDrillBtn = CreateStyledButton(body, "BtnMilDrill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -426f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, ExecuteTrainRegiment);
            _milFortifyBtn = CreateStyledButton(body, "BtnMilFortify", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -492f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ExecuteFortifyCamp);
            _milFocusBtn = CreateStyledButton(body, "BtnMilFocus", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -558f), new Vector2(542f, 52f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, FocusSelectedFormation);
        }

        private void BuildCommerceTab(Transform body)
        {
            _commSubTradeBtn = CreateStyledButton(body, "BtnCommTradeSub", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-138f, -104f), new Vector2(266f, 44f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 16, () => { _commShowDiplo = false; RefreshActiveDrawer(); });
            _commSubDiploBtn = CreateStyledButton(body, "BtnCommDiploSub", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(138f, -104f), new Vector2(266f, 44f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, () => { _commShowDiplo = true; RefreshActiveDrawer(); });

            // Group A: Nile Trade & Markets
            _commTradeGroup = CreateContainer(body, "CommTradeGroup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tradeInset = CreatePanel(_commTradeGroup.transform, "TradeInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -242f), new Vector2(550f, 206f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _tradeInfo = CreateText(tradeInset.transform, "TradeInfoText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f),
                16, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _tradeByblosBtn = CreateStyledButton(_commTradeGroup.transform, "BtnSailByblos", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -388f), new Vector2(542f, 58f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, () => ExecuteTradeCaravan(3, 100f, 350f));
            _tradeSinaiBtn = CreateStyledButton(_commTradeGroup.transform, "BtnSinaiCaravan", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -458f), new Vector2(542f, 58f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, () => ExecuteTradeCaravan(4, 80f, 280f));
            _tradeMarketBtn = CreateStyledButton(_commTradeGroup.transform, "BtnBuildMarket", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -528f), new Vector2(542f, 58f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ExecuteEstablishMarket);

            // Group B: Foreign Courts & Treaties
            _commDiploGroup = CreateContainer(body, "CommDiploGroup", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            CreateStyledButton(_commDiploGroup.transform, "BtnPrevForeign", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-226f, -158f), new Vector2(54f, 42f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 19, () => StepForeignKingdom(-1)).GetComponentInChildren<Text>().text = "<";
            _diploHeader = CreateText(_commDiploGroup.transform, "DiploHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(360f, 42f),
                18, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
            CreateStyledButton(_commDiploGroup.transform, "BtnNextForeign", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(226f, -158f), new Vector2(54f, 42f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 19, () => StepForeignKingdom(1)).GetComponentInChildren<Text>().text = ">";

            var diploInset = CreatePanel(_commDiploGroup.transform, "DiploInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(550f, 180f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _diploInfo = CreateText(diploInset.transform, "DiploInfoText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f),
                16, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _diploTradePactBtn = CreateStyledButton(_commDiploGroup.transform, "BtnProposeTradePact", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -408f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, () => ExecuteProposeTreaty(TreatyType.BilateralTradeAgreement, 180, 0.15f));
            _diploAllianceBtn = CreateStyledButton(_commDiploGroup.transform, "BtnProposeAlliance", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -474f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, () => ExecuteProposeTreaty(TreatyType.DefensiveAlliance, 360, 0.20f));
            _diploGiftBtn = CreateStyledButton(_commDiploGroup.transform, "BtnSendGift", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -540f), new Vector2(542f, 56f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ExecuteSendGift);
        }

        private void BuildChronicleTab(Transform body)
        {
            _chronWhyGrainBtn = CreateStyledButton(body, "BtnWhyGrain", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-138f, -104f), new Vector2(266f, 44f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 16, () => { _chronWhyLegitimacy = false; RefreshActiveDrawer(); });
            _chronWhyLegitBtn = CreateStyledButton(body, "BtnWhyLegit", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(138f, -104f), new Vector2(266f, 44f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, () => { _chronWhyLegitimacy = true; RefreshActiveDrawer(); });

            var eventsInset = CreatePanel(body, "ChronEventsInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -252f), new Vector2(550f, 234f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _chronEventsText = CreateText(eventsInset.transform, "ChronEventsText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22f, -14f),
                15, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            var causalInset = CreatePanel(body, "ChronCausalInset", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(550f, 232f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _chronCausalText = CreateText(causalInset.transform, "ChronCausalText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-22f, -12f),
                14, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);
        }

        private void BuildSettingsTab(Transform body)
        {
            var inset = CreatePanel(body, "SettingsInset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(550f, 148f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);
            _settingsInfo = CreateText(inset.transform, "SettingsInfoText", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -14f),
                16, FontStyle.Normal, InkDark, TextAnchor.UpperLeft);

            _settingsLangBtn = CreateStyledButton(body, "BtnToggleLanguage", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -268f), new Vector2(542f, 54f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 17, ToggleLiveLanguage);
            _settingsQualBtn = CreateStyledButton(body, "BtnQualityPreset", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -330f), new Vector2(542f, 52f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, CycleQualityLevel);
            _settingsShadowsBtn = CreateStyledButton(body, "BtnToggleShadows", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -390f), new Vector2(542f, 52f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, ToggleDynamicShadows);
            _settingsAutoPauseBtn = CreateStyledButton(body, "BtnToggleAutoPause", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -450f), new Vector2(542f, 52f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, ToggleCrisisAutoPause);
            _settingsAudioBtn = CreateStyledButton(body, "BtnToggleAudio", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -510f), new Vector2(542f, 52f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 16, ToggleAudioMaster);
            _settingsSaveBtn = CreateStyledButton(body, "BtnSettingsSave", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-138f, -574f), new Vector2(266f, 54f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 17, ExecuteSaveSlot1);
            _settingsLoadBtn = CreateStyledButton(body, "BtnSettingsLoad", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(138f, -574f), new Vector2(266f, 54f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 17, ExecuteLoadSlot1);
        }

        private void BuildToast(Transform parent)
        {
            _toastBox = CreatePanel(parent, "ToastBox", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -192f), new Vector2(840f, 62f),
                _catalog != null ? _catalog.uiPanelBrown : null, BronzeFill);
            _toastRect = _toastBox.GetComponent<RectTransform>();
            _toastText = CreateText(_toastBox.transform, "ToastLabel", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-24f, -8f),
                22, FontStyle.Bold, InkLight, TextAnchor.MiddleCenter);
            _toastBox.SetActive(false);
        }

        private void OnLanguageChanged(Language _)
        {
            if (IsLanguageSelectionVisible) RefreshLanguageOverlayTexts();
            ApplyLayoutDirection();
        }

        private void RefreshLanguageOverlayTexts()
        {
            SetLabel(_langTitleText, L("ui.lang.title", "Civilization: Antiquity — Bronze Age Nile", 44), TextAnchor.MiddleCenter);
            SetLabel(_langSubtitleText, L("ui.lang.subtitle", "Choose Your Language · اختر لغتك المفضلة", 52), TextAnchor.MiddleCenter);

            if (_langEnBtn != null)
            {
                string enMark = _pendingLanguage == Language.English ? "● English" : "English";
                var t = _langEnBtn.GetComponentInChildren<Text>();
                if (t != null)
                {
                    t.font = _latinFont ?? _arabicFont;
                    t.alignment = TextAnchor.MiddleCenter;
                    t.text = enMark;
                }
            }
            if (_langArBtn != null)
            {
                string arRaw = _pendingLanguage == Language.Arabic ? "● العربية" : "العربية";
                var t = _langArBtn.GetComponentInChildren<Text>();
                if (t != null)
                {
                    t.font = _arabicFont ?? _latinFont;
                    t.alignment = TextAnchor.MiddleCenter;
                    t.text = LocalizationManager.Instance.FormatForDisplay(arRaw, 20);
                }
            }

            SetLabel(_langConfirmText, L("ui.lang.confirm", "Enter the Kingdom", 36), TextAnchor.MiddleCenter);
            RefreshStartGateModeTexts();
        }

        private void ApplyLayoutDirection()
        {
            bool rtl = LocalizationManager.Instance.IsRTL;
            _lastBuiltRtl = rtl;
            _lastScreenW = Screen.width;
            _lastScreenH = Screen.height;
            _lastSafeArea = Screen.safeArea;

            GetSafeAreaCanvasInsets(out float safeL, out float safeR, out float safeT, out float safeB, out float logicalW, out float logicalH);
            float usableW = Mathf.Max(900f, logicalW - safeL - safeR);
            // Scale TopBar internal blocks smoothly if UI scale (1.10x/1.12x) or narrow aspect squeezes < 1880px
            float topBarFit = Mathf.Clamp(usableW / 1880f, 0.78f, 1.0f);

            if (_topBarRect != null)
            {
                _topBarRect.anchoredPosition = new Vector2(0f, -52f - safeT);
            }
            if (_topTitleBlock != null)
            {
                _topTitleBlock.localScale = new Vector3(topBarFit, topBarFit, 1f);
                _topTitleBlock.anchorMin = rtl ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                _topTitleBlock.anchorMax = rtl ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                float titleOff = 268f * topBarFit + (rtl ? safeR : safeL);
                _topTitleBlock.anchoredPosition = new Vector2(rtl ? -titleOff : titleOff, 0f);
            }
            if (_topMetricsBlock != null)
            {
                _topMetricsBlock.localScale = new Vector3(topBarFit, topBarFit, 1f);
                float bias = (safeL - safeR) * 0.5f;
                _topMetricsBlock.anchoredPosition = new Vector2((rtl ? -18f : 18f) * topBarFit + bias, 0f);
            }
            if (_topSpeedBlock != null)
            {
                _topSpeedBlock.localScale = new Vector3(topBarFit, topBarFit, 1f);
                _topSpeedBlock.anchorMin = rtl ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
                _topSpeedBlock.anchorMax = rtl ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
                float speedOff = 260f * topBarFit + (rtl ? safeL : safeR);
                _topSpeedBlock.anchoredPosition = new Vector2(rtl ? speedOff : -speedOff, 0f);
            }
            if (_subBarRect != null)
            {
                float subFit = Mathf.Clamp((usableW - 520f) / 1240f, 0.72f, 1.0f);
                _subBarRect.localScale = new Vector3(subFit, subFit, 1f);
                _subBarRect.anchoredPosition = new Vector2((safeL - safeR) * 0.5f, -136f - safeT);
            }
            if (_navBarRect != null)
            {
                float navFit = Mathf.Clamp(usableW / 1580f, 0.80f, 1.0f);
                _navBarRect.localScale = new Vector3(navFit, navFit, 1f);
                _navBarRect.anchoredPosition = new Vector2((safeL - safeR) * 0.5f, 48f + safeB);
            }
            if (_placementBarRect != null)
            {
                _placementBarRect.anchoredPosition = new Vector2(0f, 168f + safeB);
            }
            if (_toastRect != null)
            {
                _toastRect.anchoredPosition = new Vector2(0f, -192f - safeT);
            }
            if (_advisorDismissBtn != null)
            {
                _advisorDismissBtn.onClick.RemoveAllListeners();
                _advisorDismissBtn.onClick.AddListener(DismissOrNextAdvisor);
            }
            if (_advisorRect != null)
            {
                _advisorRect.anchorMin = rtl ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                _advisorRect.anchorMax = rtl ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                float advX = 304f + (rtl ? safeR : safeL);
                _advisorRect.anchoredPosition = new Vector2(rtl ? -advX : advX, 198f + safeB);
            }
            if (_advisorActionRect != null)
            {
                _advisorActionRect.anchorMin = rtl ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                _advisorActionRect.anchorMax = rtl ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                _advisorActionRect.anchoredPosition = new Vector2(rtl ? -146f : 146f, 34f);
            }
            if (_advisorDismissRect != null)
            {
                _advisorDismissRect.anchorMin = rtl ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
                _advisorDismissRect.anchorMax = rtl ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
                _advisorDismissRect.anchoredPosition = new Vector2(rtl ? 104f : -104f, 34f);
            }
            if (_overlayToggleRect != null)
            {
                _overlayToggleRect.anchorMin = rtl ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                _overlayToggleRect.anchorMax = rtl ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                float ovX = 146f + (rtl ? safeR : safeL);
                _overlayToggleRect.anchoredPosition = new Vector2(rtl ? -ovX : ovX, -136f - safeT);
            }
            if (_cameraBarRect != null)
            {
                _cameraBarRect.anchorMin = rtl ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
                _cameraBarRect.anchorMax = rtl ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
                float camX = 134f + (rtl ? safeL : safeR);
                _cameraBarRect.anchoredPosition = new Vector2(rtl ? camX : -camX, -136f - safeT);
            }
            if (_overlayPanelRect != null)
            {
                _overlayPanelRect.anchorMin = rtl ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                _overlayPanelRect.anchorMax = rtl ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                float ovPanelX = 292f + (rtl ? safeR : safeL);
                _overlayPanelRect.anchoredPosition = new Vector2(rtl ? -ovPanelX : ovPanelX, -304f - safeT);
            }
            if (_drawerRect != null)
            {
                // Fit InspectorDrawer cleanly inside vertical safe band between BottomNavBar and SubBar/CameraBar (fixes 2736x1264 overlap)
                float topClearance = 166f + safeT;
                float bottomClearance = 100f + safeB;
                float availH = Mathf.Max(460f, logicalH - topClearance - bottomClearance);
                _drawerFitScale = Mathf.Clamp(availH / 772f, 0.72f, 1.0f);
                float scaledDrawerW = 760f * _drawerFitScale;
                float centerYFromBottom = bottomClearance + availH * 0.5f;
                float centerOffsetY = centerYFromBottom - logicalH * 0.5f;
                float sideX = scaledDrawerW * 0.5f + 12f + (rtl ? safeL : safeR);

                _drawerRect.anchorMin = rtl ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                _drawerRect.anchorMax = rtl ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                _drawerRect.anchoredPosition = new Vector2(rtl ? sideX : -sideX, centerOffsetY);
                float curScale = _drawerOpenScale * _drawerFitScale;
                _drawerRect.localScale = new Vector3(curScale, curScale, 1f);
            }
            if (_drawerCloseRect != null)
            {
                _drawerCloseRect.anchorMin = rtl ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                _drawerCloseRect.anchorMax = rtl ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                _drawerCloseRect.anchoredPosition = rtl ? new Vector2(38f, 0f) : new Vector2(-38f, 0f);
            }
            if (_drawerTitleRect != null)
            {
                _drawerTitleRect.anchoredPosition = rtl ? new Vector2(32f, 0f) : new Vector2(-32f, 0f);
            }

            // SubQuickBar (6 Bronze Age Regions)
            int subCount = _subBarItems.Count;
            float subStep = 204f;
            float subStart = -((subCount - 1) * subStep) * 0.5f;
            for (int i = 0; i < subCount; i++)
            {
                int slot = rtl ? (subCount - 1 - i) : i;
                var rt = _subBarItems[i].btn.GetComponent<RectTransform>();
                if (rt != null) rt.anchoredPosition = new Vector2(subStart + slot * subStep, 0f);
            }

            ApplyProgressiveVisibility();
            ApplyTaskWidgetLayout();
            ApplyCelebrationBannerLayout();
            RefreshAllLocalizedLabels();
        }

        private void RefreshAllLocalizedLabels()
        {
            bool rtl = LocalizationManager.Instance.IsRTL;
            ApplyCardFonts();
            InvalidateMapLabelCache();

            var prog = _presentation?.AuthoritativeWorld?.Progression;
            bool isEarlyVillage = prog != null && prog.IsGuidedChronicle && prog.CurrentChapterIndex <= 2;
            string titleStr = isEarlyVillage
                ? L("prog.ch1.village_title", "Waset Village — Nile Banks", 36)
                : L("ui.hud.kingdom_title", "Kingdom of Kemet — Thebes", 36);
            SetLabel(_kingdomTitleText, titleStr, rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
            SetLabel(_pauseBtn, L("ui.speed.pause", "Pause", 12), TextAnchor.MiddleCenter);
            SetLabel(_speed1Btn, L("ui.speed.1x", "1x", 10), TextAnchor.MiddleCenter);
            SetLabel(_speed2Btn, L("ui.speed.2x", "2x", 10), TextAnchor.MiddleCenter);
            SetLabel(_speed5Btn, L("ui.speed.5x", "5x", 10), TextAnchor.MiddleCenter);
            SetLabel(_stepDayBtn, L("ui.speed.day", "+1 Day", 14), TextAnchor.MiddleCenter);
            SetLabel(_topSettingsBtn, L("ui.common.settings", "Settings", 14), TextAnchor.MiddleCenter);
            SetLabel(_camRotateBtn, L("ui.cam.rotate", "R", 8), TextAnchor.MiddleCenter);
            SetLabel(_camResetBtn, L("ui.cam.home", "H", 8), TextAnchor.MiddleCenter);

            for (int i = 0; i < _subBarItems.Count; i++)
            {
                var item = _subBarItems[i];
                SetLabel(item.btn, L(item.key, item.fallback, 18), TextAnchor.MiddleCenter);
            }

            for (int i = 0; i < _navItems.Count; i++)
            {
                var item = _navItems[i];
                SetLabel(item.btn, L(item.key, item.fallback, 20), TextAnchor.MiddleCenter);
            }

            RefreshOverlayLabels();
            _advisorDirty = true;
            _hudDirty = true;
            _drawerDirty = true;
            RefreshAdvisorCard();
            RefreshHudValues();
            if (_activeDrawer != DrawerTab.None) RefreshActiveDrawer();
        }

        private void RefreshHudValues()
        {
            if (_presentation == null || _presentation.AuthoritativeWorld == null) return;
            var world = _presentation.AuthoritativeWorld;
            _presentation.Dashboard?.Refresh(world);
            var polity = _presentation.Dashboard?.CurrentPolity;
            var d = world.Clock.CurrentDate;
            bool rtl = LocalizationManager.Instance.IsRTL;

            string seasonKey = d.CurrentNileSeason switch
            {
                Game.Time.NileSeason.Akhet => "ui.season.akhet",
                Game.Time.NileSeason.Peret => "ui.season.peret",
                _ => "ui.season.shemu"
            };
            string seasonStr = LocalizationManager.Instance.T(seasonKey, d.CurrentNileSeason.ToString());
            string dateRaw = string.Format(LocalizationManager.Instance.T("ui.hud.date_fmt", "{0} BCE · M{1} D{2}"), d.BceYear, d.Month, d.Day);
            string pausedStr = (_time == null || _time.IsPaused) ? LocalizationManager.Instance.T("ui.status.paused", "Paused") : LocalizationManager.Instance.T("ui.status.running", "Running");

            SetLabel(_dateSeasonText, FormatDynamic($"{dateRaw} · {seasonStr} ({pausedStr})", 60), rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);

            uint pop = polity?.TotalPopulation ?? 0;
            float treasury = polity?.RoyalTreasurySilverDeben ?? 0f;
            float food = polity?.GranaryGrainTons ?? 0f;
            float stab = (polity?.PoliticalStability ?? 1f) * 100f;
            uint troops = polity?.TotalArmedPersonnel ?? 0;

            float curDays = (float)(world.Clock?.TotalDaysElapsed ?? 0);
            if (_snapDay < 0f)
            {
                _snapDay = curDays;
                _snapTreasury = treasury;
                _snapGranary = food;
            }
            else if (curDays > _snapDay)
            {
                _deltaTreasury = treasury - _snapTreasury;
                _deltaGranary = food - _snapGranary;
                _snapDay = curDays;
                _snapTreasury = treasury;
                _snapGranary = food;
            }

            SetLabel(_popStatText, FormatDynamic($"{LocalizationManager.Instance.T("ui.hud.pop", "Pop")}\n{pop:N0}", 18), TextAnchor.MiddleCenter);
            SetLabel(_treasuryStatText, FormatDynamic($"{LocalizationManager.Instance.T("ui.hud.treasury", "Treasury")}\n{treasury:F0} {LocalizationManager.Instance.T("ui.hud.deben", "Deben")}", 18), TextAnchor.MiddleCenter);
            SetLabel(_foodStatText, FormatDynamic($"{LocalizationManager.Instance.T("ui.hud.food", "Granary")}\n{food:F0}{LocalizationManager.Instance.T("ui.hud.tons", "t")}", 18), TextAnchor.MiddleCenter);
            SetLabel(_stabilityStatText, FormatDynamic($"{LocalizationManager.Instance.T("ui.hud.stability", "Stability")}\n{stab:F0}%", 18), TextAnchor.MiddleCenter);
            SetLabel(_troopsStatText, FormatDynamic($"{LocalizationManager.Instance.T("ui.hud.troops", "Troops")}\n{troops:N0}", 18), TextAnchor.MiddleCenter);
            ApplyProgressiveVisibility();
            RefreshProgressionHudWidget();
        }

        private void RefreshAdvisorCard()
        {
            if (_advisorCard == null) return;
            if (_placementBar != null && _placementBar.activeSelf)
            {
                _advisorCard.SetActive(false);
                return;
            }
            var world = _presentation?.AuthoritativeWorld;
            bool rtl = LocalizationManager.Instance.IsRTL;

            RoyalAdvisorEvaluator.CollectBriefings(world, _presentation, _advisorBriefings, rtl);
            _activeBriefing = null;
            int visibleCount = 0;
            int activePos = 0;
            for (int i = 0; i < _advisorBriefings.Count; i++)
            {
                var b = _advisorBriefings[i];
                if (_advisorCritOnly && b.SeverityLevel < 2) continue;
                if (_dismissedAdvisorKeys.Contains(b.DedupKey)) continue;
                visibleCount++;
                if (_activeBriefing == null)
                {
                    _activeBriefing = b;
                    activePos = visibleCount;
                }
            }

            if (_advisorDismissed || _activeBriefing == null)
            {
                _advisorCard.SetActive(false);
                return;
            }

            _advisorCard.SetActive(true);
            TextAnchor align = rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            string sevTag = _activeBriefing.SeverityLevel >= 2
                ? LocalizationManager.Instance.T("ui.adv.urgent_badge", "URGENT")
                : (_activeBriefing.SeverityLevel == 1
                    ? LocalizationManager.Instance.T("ui.adv.watch_badge", "ADVISORY")
                    : LocalizationManager.Instance.T("ui.adv.opp_badge", "OPPORTUNITY"));

            string title = LocalizationManager.Instance.T(_activeBriefing.TitleKey, _activeBriefing.TitleFallback);
            string what = LocalizeSimText(_activeBriefing.WhatHappened ?? string.Empty);
            string why = LocalizeSimText(_activeBriefing.WhyItMatters ?? string.Empty);
            string sep = what.Length > 0 && (what[what.Length - 1] == '.' || what[what.Length - 1] == '!' || what[what.Length - 1] == '?' || what[what.Length - 1] == '؟') ? " " : " — ";
            string body = $"{what}{sep}{why} [{_activeBriefing.WhereLocated}]";
            string countPrefix = visibleCount > 1 ? $"({activePos}/{visibleCount}) " : string.Empty;

            SetLabel(_advisorTitleText, FormatDynamic($"{countPrefix}{sevTag}: {title}", 54), align);
            if (_advisorTitleText != null)
            {
                _advisorTitleText.color = _activeBriefing.SeverityLevel >= 2
                    ? BronzeAgeTheme.StatusCritical
                    : (_activeBriefing.SeverityLevel == 1 ? BronzeAgeTheme.StatusWarning : BronzeAgeTheme.InkDark);
            }
            SetLabel(_advisorBodyText, FormatDynamic(body, 66), align);
            SetLabel(_advisorActionText, L("ui.adv.inspect_btn", "Inspect & Act", 22), TextAnchor.MiddleCenter);
            SetLabel(_advisorDismissText, L("ui.adv.next_btn", "Next / Skip", 18), TextAnchor.MiddleCenter);
        }

        private void DismissOrNextAdvisor()
        {
            if (_activeBriefing != null)
            {
                _dismissedAdvisorKeys.Add(_activeBriefing.DedupKey);
            }
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshAdvisorCard();
            if (_activeBriefing == null)
            {
                _advisorDismissed = true;
                if (_advisorCard != null) _advisorCard.SetActive(false);
            }
        }

        private void RestoreAdvisorAlerts()
        {
            _dismissedAdvisorKeys.Clear();
            _advisorDismissed = false;
            RefreshAdvisorCard();
            ShowToast(L("ui.toast.alerts_restored", "Advisor alerts restored.", 36));
        }

        private void BuildMapLabelsLayer(Transform parent)
        {
            _mapLabelsRoot = CreateContainer(parent, "WorldMapLabelsLayer", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _mapLabelsRoot.transform.SetAsFirstSibling();
            _mapLabels.Clear();

            var entries = new (string key, string fallback, Vector2 xz, byte tierMask, uint cityId)[]
            {
                ("ui.city.thebes", "Thebes (Waset)", NileGeography.GetSettlementWorldPosition(1), 3, 1),
                ("ui.city.ramses", "Per-Ramses", NileGeography.GetSettlementWorldPosition(2), 3, 2),
                ("ui.city.byblos", "Byblos", NileGeography.GetSettlementWorldPosition(3), 3, 3),
                ("ui.city.timna", "Timna", NileGeography.GetSettlementWorldPosition(4), 3, 4),
                ("ui.city.fayum", "Fayum Oasis", NileGeography.FayumCenter, 2, 0),
                ("ui.city.memphis", "Memphis", NileGeography.MemphisCenter, 2, 0),
            };

            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                var pill = CreatePanel(_mapLabelsRoot.transform, $"WorldLabel_{i}", Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(180f, 34f),
                    _catalog != null ? _catalog.uiPanelBeige : null, BronzeAgeTheme.PapyrusLight);
                var img = pill.GetComponent<Image>();
                if (img != null) img.raycastTarget = false;
                var txt = CreateText(pill.transform, "Lbl", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-10f, -4f),
                    15, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
                txt.raycastTarget = false;
                float y = NileGeography.SampleGroundHeight(e.xz.x, e.xz.y) + 9.5f;
                pill.SetActive(false);
                _mapLabels.Add((pill, pill.GetComponent<RectTransform>(), img, txt, new Vector3(e.xz.x, y, e.xz.y), e.tierMask, e.key, e.fallback, e.cityId));
            }
            _mapLabelCache = new MapLabelTextCache[_mapLabels.Count];
        }

        private void InvalidateMapLabelCache()
        {
            for (int i = 0; i < _mapLabelCache.Length; i++)
                _mapLabelCache[i].Valid = false;
        }

        private void UpdateMapLabels()
        {
            if (_mapLabelsRoot == null || _presentation?.Camera == null) return;
            if (_cachedMainCam == null) _cachedMainCam = UnityEngine.Camera.main;
            var cam = _cachedMainCam;
            if (cam == null) return;

            float zoom = _presentation.Camera.ZoomDistance;
            // Hide macro region labels when zoomed tightly (< 75m) so 3D street details stay clutter-free
            bool showAny = zoom >= 75f;
            bool showMediumOnly = zoom >= 75f && zoom < 185f;
            bool isRtl = LocalizationManager.Instance.IsRTL;
            float sw = Mathf.Max(1f, Screen.width);
            float sh = Mathf.Max(1f, Screen.height);
            var polity = _presentation.AuthoritativeWorld?.GetPolity(_presentation.PlayerKingdomId);
            bool grainWarning = polity != null && polity.GranaryGrainTons < 80f;

            for (int i = 0; i < _mapLabels.Count; i++)
            {
                var m = _mapLabels[i];
                if (!showAny || (showMediumOnly && (m.tierMask & 2) == 0))
                {
                    if (m.pill.activeSelf) m.pill.SetActive(false);
                    continue;
                }

                Vector3 sp = cam.WorldToScreenPoint(m.worldPos);
                bool onScreen = sp.z > 0.5f && sp.x > 60f && sp.x < sw - 60f && sp.y > 110f && sp.y < sh - 160f;
                if (onScreen && _drawerRoot != null && _drawerRoot.activeSelf)
                {
                    float nx = sp.x / sw;
                    if ((!isRtl && nx > 0.56f) || (isRtl && nx < 0.44f)) onScreen = false;
                }

                if (!onScreen)
                {
                    if (m.pill.activeSelf) m.pill.SetActive(false);
                    continue;
                }

                if (!m.pill.activeSelf) m.pill.SetActive(true);
                m.rect.position = new Vector3(sp.x, sp.y, 0f);

                bool warnThis = m.cityId == 1 && grainWarning;
                // Cache shaped text per language & warning state to achieve 0 B steady-state per-frame allocations
                if (i < _mapLabelCache.Length &&
                    (!_mapLabelCache[i].Valid || _mapLabelCache[i].IsRtl != isRtl || _mapLabelCache[i].Warning != warnThis))
                {
                    string textStr = LocalizationManager.Instance.T(m.key, m.fallback);
                    if (warnThis) textStr = isRtl ? $"⚠ {textStr}" : $"! {textStr}";
                    string shaped = FormatDynamic(textStr, 22);
                    _mapLabelCache[i] = new MapLabelTextCache
                    {
                        Valid = true,
                        IsRtl = isRtl,
                        Warning = warnThis,
                        ShapedText = shaped
                    };
                    if (m.bg != null)
                        m.bg.color = warnThis ? BronzeAgeTheme.BrightWarning : BronzeAgeTheme.PapyrusLight;
                    SetLabel(m.label, shaped, TextAnchor.MiddleCenter);
                }
            }
        }

        private void ExecuteAdvisorStepAction()
        {
            if (_activeBriefing == null)
            {
                OpenDrawer(DrawerTab.Chronicle);
                return;
            }

            var b = _activeBriefing;
            if (b.TargetSettlementId > 0) _inspectedSettlementId = b.TargetSettlementId;
            if (b.EntityType == SelectionEntityType.AgriculturalRegion && b.TargetEntityId > 0)
            {
                _inspectedParcelId = b.TargetEntityId;
                Vector2 fp = NileGeography.GetFarmPlotPosition(Mathf.Clamp((int)b.TargetEntityId - 1, 0, 11));
                _presentation?.Camera?.Teleport(new MapPoint2D(fp.x, fp.y), 74f);
                _legacy?.PlayActionPulseAt(new Vector3(fp.x, NileGeography.SampleGroundHeight(fp.x, fp.y), fp.y), 10f);
            }
            else if (b.TargetSettlementId > 0)
            {
                Vector2 sp = NileGeography.GetSettlementWorldPosition(b.TargetSettlementId);
                _presentation?.Camera?.Teleport(new MapPoint2D(sp.x, sp.y), 86f);
                _legacy?.PlayActionPulseAt(new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), 11f);
            }

            switch (b.Domain)
            {
                case AdvisorDomainTarget.Farmland: OpenDrawer(DrawerTab.Farmland); break;
                case AdvisorDomainTarget.Construction: OpenDrawer(DrawerTab.Construction); break;
                case AdvisorDomainTarget.RealmCourt: _realmCardMode = 0; OpenDrawer(DrawerTab.Realm); break;
                case AdvisorDomainTarget.RealmPeople: _realmCardMode = 1; OpenDrawer(DrawerTab.Realm); break;
                case AdvisorDomainTarget.RealmScribes: _realmCardMode = 2; OpenDrawer(DrawerTab.Realm); break;
                case AdvisorDomainTarget.Military: OpenDrawer(DrawerTab.Military); break;
                case AdvisorDomainTarget.CommerceTrade: _commShowDiplo = false; OpenDrawer(DrawerTab.Commerce); break;
                case AdvisorDomainTarget.CommerceDiplo: _commShowDiplo = true; OpenDrawer(DrawerTab.Commerce); break;
                default: OpenDrawer(DrawerTab.Chronicle); break;
            }
        }

        private void ToggleDrawer(DrawerTab tab)
        {
            if (_activeDrawer == tab) CloseDrawer();
            else OpenDrawer(tab);
        }

        private void OpenDrawer(DrawerTab tab)
        {
            var prog = _presentation?.AuthoritativeWorld?.Progression;
            if (tab != DrawerTab.None && tab != DrawerTab.Settings && tab != DrawerTab.EntityInspector && tab != DrawerTab.Chronicle)
            {
                if (!IsDrawerUnlocked(tab, prog))
                {
                    _legacy?.PlayUiCue(UiAudioCue.Error);
                    ShowToast(L("ui.toast.feature_locked", "System locked — advance the Guided Chronicle to unlock.", 46));
                    return;
                }
            }

            if (_activeDrawer != tab)
            {
                _drawerOpenScale = 0.94f;
                float sc = _drawerOpenScale * _drawerFitScale;
                if (_drawerRoot != null) _drawerRoot.transform.localScale = new Vector3(sc, sc, 1f);
            }
            _activeDrawer = tab;
            if (_drawerRoot != null) _drawerRoot.SetActive(tab != DrawerTab.None);
            if (_farmlandBody != null) _farmlandBody.SetActive(tab == DrawerTab.Farmland);
            if (_constructionBody != null) _constructionBody.SetActive(tab == DrawerTab.Construction);
            if (_realmBody != null) _realmBody.SetActive(tab == DrawerTab.Realm);
            if (_militaryBody != null) _militaryBody.SetActive(tab == DrawerTab.Military);
            if (_commerceBody != null) _commerceBody.SetActive(tab == DrawerTab.Commerce);
            if (_chronicleBody != null) _chronicleBody.SetActive(tab == DrawerTab.Chronicle);
            if (_settingsBody != null) _settingsBody.SetActive(tab == DrawerTab.Settings);
            if (_entityBody != null) _entityBody.SetActive(tab == DrawerTab.EntityInspector);

            if (_legacy != null)
            {
                _legacy.ShowAgriculturalInspector = (tab == DrawerTab.Farmland);
                _legacy.ShowConstructionInspector = (tab == DrawerTab.Construction);
                _legacy.ShowTradeModal = (tab == DrawerTab.Commerce);
                if (tab == DrawerTab.Farmland)
                {
                    _legacy.ShowDomainPlacementPreview(SelectionEntityType.AgriculturalRegion, _inspectedParcelId, true);
                }
                else if (tab == DrawerTab.Construction)
                {
                    _legacy.ShowDomainPlacementPreview(SelectionEntityType.MonumentProject, _inspectedSettlementId, true);
                }
                else
                {
                    _legacy.ShowDomainPlacementPreview(SelectionEntityType.None, 0, false);
                }
            }

            _drawerDirty = false;
            RefreshActiveDrawer();
        }

        private void CloseDrawer()
        {
            _activeDrawer = DrawerTab.None;
            if (_drawerRoot != null) _drawerRoot.SetActive(false);
            if (_legacy != null)
            {
                _legacy.ShowAgriculturalInspector = false;
                _legacy.ShowConstructionInspector = false;
                _legacy.ShowTradeModal = false;
                _legacy.ShowDomainPlacementPreview(Game.Presentation.Selection.SelectionEntityType.None, 0, false);
            }
        }

        private void RefreshActiveDrawer()
        {
            bool rtl = LocalizationManager.Instance.IsRTL;
            TextAnchor titleAlign = rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            TextAnchor bodyAlign = rtl ? TextAnchor.UpperRight : TextAnchor.UpperLeft;

            switch (_activeDrawer)
            {
                case DrawerTab.Farmland:
                    SetLabel(_drawerTitleText, L("ui.farmland.title", "Nile Basin Parcel", 36), titleAlign);
                    RefreshFarmlandCards();
                    break;
                case DrawerTab.Construction:
                    SetLabel(_drawerTitleText, L("ui.construction.title", "Civic & Monument Projects", 36), titleAlign);
                    RefreshConstructionCards();
                    break;
                case DrawerTab.Realm:
                    SetLabel(_drawerTitleText, L("ui.realm.title", "Royal Court, Citizens & Scholars", 36), titleAlign);
                    RefreshRealmCards();
                    break;
                case DrawerTab.Military:
                    SetLabel(_drawerTitleText, L("ui.military.title", "Medjay & Royal Armies", 36), titleAlign);
                    RefreshMilitaryCards();
                    break;
                case DrawerTab.Commerce:
                    SetLabel(_drawerTitleText, L("ui.commerce.title", "Nile Commerce & Foreign Courts", 36), titleAlign);
                    RefreshCommerceCards();
                    break;
                case DrawerTab.Chronicle:
                    SetLabel(_drawerTitleText, L("ui.chronicle.title", "Royal Chronicle & Causal Inquiry", 36), titleAlign);
                    RefreshChronicleCards();
                    break;
                case DrawerTab.Settings:
                    SetLabel(_drawerTitleText, L("ui.settings.title", "Kingdom Settings", 36), titleAlign);
                    RefreshSettingsCards();
                    break;
                case DrawerTab.EntityInspector:
                    SetLabel(_drawerTitleText, L("ui.inspector.title", "World Entity Inspector", 36), titleAlign);
                    RefreshEntityInspectorCards();
                    break;
            }
        }

        private void RefreshFarmlandTab(TextAnchor bodyAlign)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || world.Parcels.Count == 0) return;

            int idx = 0;
            for (int i = 0; i < world.Parcels.Count; i++)
            {
                if (world.Parcels[i].ParcelId == _inspectedParcelId) { idx = i; break; }
            }
            var parcel = world.Parcels[idx];
            _inspectedParcelId = parcel.ParcelId;

            SetLabel(_farmHeader, FormatDynamic($"{LocalizationManager.Instance.T("ui.farmland.title", "Parcel")} #{parcel.ParcelId}", 30), TextAnchor.MiddleCenter);

            string cropName = parcel.CurrentCropId switch
            {
                1 => LocalizationManager.Instance.T("ui.farmland.wheat", "Emmer Wheat"),
                2 => LocalizationManager.Instance.T("ui.farmland.barley", "Six-Row Barley"),
                _ => LocalizationManager.Instance.T("ui.farmland.fallow", "Fallow")
            };

            string stageStr = LocalizationManager.Instance.T("ui.stage." + parcel.GrowthStage.ToString().ToLowerInvariant(), parcel.GrowthStage.ToString());
            string soilKey = parcel.SoilType switch
            {
                SoilType.AlluvialSilt => "ui.soil.alluvialsilt",
                SoilType.HeavyClay => "ui.soil.clayloam",
                SoilType.SandyLoam => "ui.soil.sandyloam",
                _ => "ui.soil.desertsand"
            };
            string soilStr = LocalizationManager.Instance.T(soilKey, parcel.SoilType.ToString());
            string irrigStr = LocalizationManager.Instance.T("ui.irrig." + parcel.IrrigationAccess.ToString().ToLowerInvariant(), parcel.IrrigationAccess.ToString());

            string metrics =
                $"{LocalizationManager.Instance.T("ui.farmland.crop", "Crop")}: {cropName}\n" +
                $"{LocalizationManager.Instance.T("ui.farmland.stage", "Stage")}: {stageStr}\n" +
                $"{LocalizationManager.Instance.T("ui.farmland.fertility", "Fertility")}: {(parcel.NormalizedFertility * 100f):F0}% · {soilStr}\n" +
                $"{LocalizationManager.Instance.T("ui.farmland.moisture", "Moisture")}: {(parcel.NormalizedMoisture * 100f):F0}% · {LocalizationManager.Instance.T("ui.farmland.irrigation_short", "Irrigation")}: {irrigStr}\n" +
                $"{LocalizationManager.Instance.T("ui.farmland.salinity", "Salinity")}: {(parcel.NormalizedSalinity * 100f):F0}%";

            SetLabel(_farmMetrics, FormatDynamic(metrics, 45), bodyAlign);
            SetLabel(_farmWheatBtn, L(parcel.CurrentCropId == 1 ? "ui.farmland.plant_wheat_done" : "ui.farmland.plant_wheat", "Plant Emmer Wheat", 26), TextAnchor.MiddleCenter);
            SetLabel(_farmBarleyBtn, L(parcel.CurrentCropId == 2 ? "ui.farmland.plant_barley_done" : "ui.farmland.plant_barley", "Plant Six-Row Barley", 26), TextAnchor.MiddleCenter);
            SetLabel(_farmIrrigBtn, L("ui.farmland.irrigation", "Dig Basin Irrigation Sluice (120 Deben)", 46), TextAnchor.MiddleCenter);
            SetLabel(_farmConsequence, L("ui.farmland.consequence_body", "Mobilizes peasant laborers and moves basin from Fallow to Seed Sown.", 46), bodyAlign);
        }

        private void RefreshConstructionTab(TextAnchor bodyAlign)
        {
            var world = _presentation?.AuthoritativeWorld;
            int publicCount = world?.PublicProjects?.Count ?? 0;
            float treasury = world?.GetPolity(_presentation.PlayerKingdomId)?.TreasurySilverDeben ?? 0f;

            string desc = $"{LocalizationManager.Instance.T("ui.construction.desc", "Assigns masons and timber to raise monumental stone and brick works.")}\n" +
                          $"{LocalizationManager.Instance.T("ui.hud.treasury", "Treasury")}: {treasury:F0} {LocalizationManager.Instance.T("ui.hud.deben", "Deben")} · " +
                          $"{LocalizationManager.Instance.T("ui.common.active", "Active")}: {publicCount}\n\n" +
                          $"{LocalizationManager.Instance.T("ui.construction.monuments_hdr", "Great Works")}:";

            if (world?.Monuments?.Projects != null)
            {
                int shown = 0;
                for (int i = 0; i < world.Monuments.Projects.Count && shown < 3; i++)
                {
                    var m = world.Monuments.Projects[i];
                    string mName = LocalizeSimText(m.Name);
                    string mPhase = m.CurrentPhase == MonumentProjectPhase.CompletedActive
                        ? LocalizationManager.Instance.T("ui.common.done", "Done")
                        : $"{(m.TotalProgress * 100f):F0}%";
                    desc += $"\n• {mName} ({mPhase})";
                    shown++;
                }
            }

            SetLabel(_constrInfo, FormatDynamic(desc, 45), bodyAlign);
            SetLabel(_constrGranaryBtn, L("ui.construction.granary_btn", "Commission Royal Granary Expansion (150 Deben)", 46), TextAnchor.MiddleCenter);
            SetLabel(_constrFoundryBtn, L("ui.construction.foundry_btn", "Commission Bronze Foundry (180 Deben)", 46), TextAnchor.MiddleCenter);
            SetLabel(_constrMonumentBtn, L("ui.construction.grand_monument_btn", "Commission Royal Sanctuary Monument (250 Deben)", 46), TextAnchor.MiddleCenter);
        }

        private void RefreshRealmTab(TextAnchor bodyAlign)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;

            if (_realmGovGroup != null) _realmGovGroup.SetActive(!_realmShowResearch);
            if (_realmResGroup != null) _realmResGroup.SetActive(_realmShowResearch);

            SetLabel(_realmSubGovBtn, L("ui.realm.sub_gov", "Court & Tax", 22), TextAnchor.MiddleCenter);
            SetLabel(_realmSubResBtn, L("ui.realm.sub_res", "Citizens & Research", 22), TextAnchor.MiddleCenter);

            if (!_realmShowResearch)
            {
                _presentation.Governance?.Refresh(world);
                var ruler = _presentation.Governance?.Ruler;
                var mkt = world.GetMarket(_inspectedSettlementId);
                string cityName = LocalizeSettlementName(_inspectedSettlementId);
                float taxPct = (mkt?.TransactionTaxRate ?? 0.08f) * 100f;
                int officials = _presentation.Governance?.Officials?.Count ?? 0;
                int edicts = _presentation.Governance?.ActiveEdicts?.Count ?? 0;

                string govText =
                    $"{LocalizationManager.Instance.T("ui.realm.sovereign", "Sovereign")}: {LocalizeSimText(ruler != null ? ruler.RulerName : "Ramesses")}\n" +
                    $"{LocalizationManager.Instance.T("ui.realm.authority", "Decree Authority")}: {((ruler?.RoyalDecreeAuthority ?? 0.8f) * 100f):F0}% · " +
                    $"{LocalizationManager.Instance.T("ui.realm.reach", "Admin Reach")}: {((ruler?.AdministrativeReach ?? 0.7f) * 100f):F0}%\n" +
                    $"{LocalizationManager.Instance.T("ui.realm.legitimacy", "Legitimacy")}: {((ruler?.DynasticLegitimacy ?? 0.85f) * 100f):F0}%\n" +
                    $"{LocalizationManager.Instance.T("ui.realm.officials", "Officials")}: {officials} · {LocalizationManager.Instance.T("ui.common.active", "Active")}: {edicts}\n" +
                    $"{LocalizationManager.Instance.T("ui.realm.tax_rate", "Market Tax")} ({cityName}): {taxPct:F0}%";

                SetLabel(_realmGovInfo, FormatDynamic(govText, 45), bodyAlign);
                SetLabel(_realmReformBtn, L("ui.realm.reform_btn", "Royal Nomarch Census (+8% Authority)", 44), TextAnchor.MiddleCenter);
                SetLabel(_realmTaxLowBtn, L("ui.realm.tax_low_btn", "Relief Levy (6%)", 24), TextAnchor.MiddleCenter);
                SetLabel(_realmTaxHighBtn, L("ui.realm.tax_high_btn", "Royal Levy (15%)", 24), TextAnchor.MiddleCenter);
                SetLabel(_realmReliefBtn, L("ui.settlement.relief_btn", "Grain Relief (50t)", 42), TextAnchor.MiddleCenter);
            }
            else
            {
                var si = _presentation.SettlementInspector;
                si?.Inspect(world, _inspectedSettlementId);
                uint pop = si?.Population ?? 0;
                float tons = si?.GranaryTons ?? 0f;
                int workshops = si?.ActiveWorkshopsCount ?? 0;
                int runwayDays = pop > 0 ? Mathf.RoundToInt((tons * 1000f) / (pop * 0.8f)) : 180;
                var muni = world.Municipalities?.GetMunicipality(_inspectedSettlementId);
                uint housing = muni?.TotalHousingCapacity ?? pop;
                float order = (muni?.PublicOrderIndex ?? 0.85f) * 100f;

                float researchPct = 0f;
                if (world.ResearchProjects != null && world.ResearchProjects.Count > 0)
                {
                    var rp = world.ResearchProjects[0];
                    float req = Mathf.Max(1f, rp.RequiredTheoreticalProgress + rp.RequiredExperimentalProgress);
                    researchPct = Mathf.Clamp01((rp.AccumulatedTheoreticalProgress + rp.AccumulatedExperimentalProgress) / req) * 100f;
                }

                SetLabel(_realmCityHeader, FormatDynamic(LocalizeSettlementName(_inspectedSettlementId), 30), TextAnchor.MiddleCenter);
                string resBody =
                    $"{LocalizationManager.Instance.T("ui.hud.pop", "Pop")}: {pop:N0} · {LocalizationManager.Instance.T("ui.settlement.housing", "Housing")}: {housing:N0}\n" +
                    $"{LocalizationManager.Instance.T("ui.settlement.workshops", "Workshops")}: {workshops} · {LocalizationManager.Instance.T("ui.settlement.satisfaction", "Satisfaction")}: {order:F0}%\n" +
                    $"{LocalizationManager.Instance.T("ui.settlement.runway", "Food Runway")}: {runwayDays} {LocalizationManager.Instance.T("ui.settlement.days", "days")}\n" +
                    $"{LocalizationManager.Instance.T("ui.realm.research_bronze", "Bronze Metallurgy")}: {researchPct:F0}%";

                SetLabel(_realmResInfo, FormatDynamic(resBody, 45), bodyAlign);
                SetLabel(_realmSchoolBtn, L(_schoolChartered ? "ui.settlement.school_done" : "ui.settlement.school_btn", "Charter House of Life Scribal School (120 Deben)", 44), TextAnchor.MiddleCenter);
                SetLabel(_realmFundResBtn, L("ui.realm.fund_research_btn", "Fund Metallurgy Study (90 Deben)", 44), TextAnchor.MiddleCenter);
                SetLabel(_realmAdoptTechBtn, L("ui.realm.adopt_tech_btn", "Mandate Bronze Casting Standard", 44), TextAnchor.MiddleCenter);
            }
        }

        private void RefreshMilitaryTab(TextAnchor bodyAlign)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || world.Formations == null || world.Formations.Count == 0) return;

            int idx = 0;
            for (int i = 0; i < world.Formations.Count; i++)
            {
                if (world.Formations[i].FormationId == _inspectedFormationId) { idx = i; break; }
            }
            var f = world.Formations[idx];
            _inspectedFormationId = f.FormationId;

            SetLabel(_milHeader, FormatDynamic(LocalizeSimText(f.Name), 30), TextAnchor.MiddleCenter);

            bool fortified = _presentation?.LivingWorld?.Military?.Formations != null
                && _presentation.LivingWorld.Military.Formations.TryGetValue(f.FormationId, out var milDesc)
                && milDesc.IsFortifiedCamp;
            string campType = fortified
                ? LocalizationManager.Instance.T("ui.military.fortified", "Fortified Camp")
                : LocalizationManager.Instance.T("ui.military.open_field", "Field Camp");

            string body =
                $"{LocalizationManager.Instance.T("ui.military.headcount", "Strength")}: {f.TotalHeadcount:N0} ({f.RecruitsCount}/{f.TrainedSoldiersCount}/{f.VeteransCount})\n" +
                $"{LocalizationManager.Instance.T("ui.military.readiness", "Readiness")}: {(f.TrainingReadiness * 100f):F0}% · " +
                $"{LocalizationManager.Instance.T("ui.military.morale", "Morale")}: {(f.Morale * 100f):F0}%\n" +
                $"{campType} · {LocalizeSettlementName(f.SettlementId)}";

            SetLabel(_milInfo, FormatDynamic(body, 45), bodyAlign);
            SetLabel(_milRecruitBtn, L("ui.military.recruit_btn", "Enlist +25 Spearmen (100 Deben)", 44), TextAnchor.MiddleCenter);
            SetLabel(_milDrillBtn, L("ui.military.drill_btn", "14-Day Shield & Spear Drill (+15%)", 44), TextAnchor.MiddleCenter);
            SetLabel(_milFortifyBtn, L("ui.military.fortify_btn", "Fortify Camp & Issue Orders (140 Deben)", 44), TextAnchor.MiddleCenter);
            SetLabel(_milFocusBtn, L("ui.military.focus_btn", "Focus Camera on Regiment", 42), TextAnchor.MiddleCenter);
        }

        private void RefreshCommerceTab(TextAnchor bodyAlign)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;

            if (_commTradeGroup != null) _commTradeGroup.SetActive(!_commShowDiplo);
            if (_commDiploGroup != null) _commDiploGroup.SetActive(_commShowDiplo);

            SetLabel(_commSubTradeBtn, L("ui.commerce.sub_trade", "Caravans & Markets", 22), TextAnchor.MiddleCenter);
            SetLabel(_commSubDiploBtn, L("ui.commerce.sub_diplo", "Diplomacy & Treaties", 22), TextAnchor.MiddleCenter);

            if (!_commShowDiplo)
            {
                var polity = world.GetPolity(_presentation.PlayerKingdomId);
                float treasury = polity?.TreasurySilverDeben ?? 0f;
                float granary = polity?.GranaryGrainTons ?? 0f;
                _presentation.EconomyDashboard?.Refresh(world);
                float grainPrice = 1.0f;
                var prices = _presentation.EconomyDashboard?.SettlementPrices;
                if (prices != null)
                {
                    for (int i = 0; i < prices.Count; i++)
                    {
                        if (prices[i].SettlementId == 1 && prices[i].CommodityName.Contains("Grain"))
                        {
                            grainPrice = prices[i].SpotPriceDeben;
                            break;
                        }
                    }
                }

                string body =
                    $"{LocalizationManager.Instance.T("ui.trade.desc", "Loads river barges at the royal quay.")}\n\n" +
                    $"{LocalizationManager.Instance.T("ui.hud.treasury", "Treasury")}: {treasury:F0} {LocalizationManager.Instance.T("ui.hud.deben", "Deben")} · " +
                    $"{LocalizationManager.Instance.T("ui.hud.food", "Granary")}: {granary:F0}{LocalizationManager.Instance.T("ui.hud.tons", "t")}\n" +
                    $"{LocalizationManager.Instance.T("ui.commerce.grain_price", "Grain Spot Price")}: {grainPrice:F2} {LocalizationManager.Instance.T("ui.hud.deben", "Deben")}";

                SetLabel(_tradeInfo, FormatDynamic(body, 45), bodyAlign);
                SetLabel(_tradeByblosBtn, L("ui.trade.byblos_btn", "Sail to Byblos: Export 100t Grain (+350 Deben)", 45), TextAnchor.MiddleCenter);
                SetLabel(_tradeSinaiBtn, L("ui.trade.sinai_btn", "Dispatch Sinai Copper Caravan: 80t Grain (+280 Deben)", 45), TextAnchor.MiddleCenter);
                SetLabel(_tradeMarketBtn, L("ui.commerce.market_btn", "Charter District Marketplace (100 Deben)", 45), TextAnchor.MiddleCenter);
            }
            else
            {
                string foreignName = LocalizeKingdomName(_inspectedForeignKingdomId);
                SetLabel(_diploHeader, FormatDynamic(foreignName, 30), TextAnchor.MiddleCenter);

                var rel = world.Diplomacy?.FindRelationship(_presentation.PlayerKingdomId, _inspectedForeignKingdomId);
                float trust = (rel?.Trust ?? 0.5f) * 100f;
                float respect = (rel?.Respect ?? 0.5f) * 100f;
                float hostil = (rel?.Hostility ?? 0.1f) * 100f;

                int treatyCount = 0;
                if (world.Diplomacy?.Treaties != null)
                {
                    for (int i = 0; i < world.Diplomacy.Treaties.Count; i++)
                    {
                        var tr = world.Diplomacy.Treaties[i];
                        if (tr.IsActive && !tr.IsBroken &&
                            ((tr.SignatoryA == _presentation.PlayerKingdomId && tr.SignatoryB == _inspectedForeignKingdomId) ||
                             (tr.SignatoryB == _presentation.PlayerKingdomId && tr.SignatoryA == _inspectedForeignKingdomId)))
                            treatyCount++;
                    }
                }

                string diploText =
                    $"{LocalizationManager.Instance.T("ui.diplo.standing", "Trust / Respect / Hostility")}:\n" +
                    $"{trust:F0}% / {respect:F0}% / {hostil:F0}%\n" +
                    $"{LocalizationManager.Instance.T("ui.diplo.treaties", "Active Treaties")}: {treatyCount}";

                SetLabel(_diploInfo, FormatDynamic(diploText, 45), bodyAlign);
                SetLabel(_diploTradePactBtn, L("ui.diplo.trade_pact_btn", "Propose Trade Tariff Pact (180d)", 45), TextAnchor.MiddleCenter);
                SetLabel(_diploAllianceBtn, L("ui.diplo.alliance_btn", "Propose Defensive Alliance (360d)", 45), TextAnchor.MiddleCenter);
                SetLabel(_diploGiftBtn, L("ui.diplo.gift_btn", "Send Royal Gold Gift (120 Deben)", 45), TextAnchor.MiddleCenter);
            }
        }

        private void RefreshChronicleTab(TextAnchor bodyAlign)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;

            bool rtl = LocalizationManager.Instance.IsRTL;

            SetLabel(_chronWhyGrainBtn, L("ui.chronicle.why_grain_btn", "Why? Grain Price", 24), TextAnchor.MiddleCenter);
            SetLabel(_chronWhyLegitBtn, L("ui.chronicle.why_legit_btn", "Why? Legitimacy", 24), TextAnchor.MiddleCenter);

            _presentation.ChronicleBrowser?.Refresh(world);
            var events = _presentation.ChronicleBrowser?.FilteredEvents;
            string ann = LocalizationManager.Instance.T("ui.chronicle.recent_hdr", "Recent Annals") + ":";
            if (events == null || events.Count == 0)
            {
                ann += "\n" + LocalizationManager.Instance.T("ui.chronicle.empty", "Royal annals await decrees.");
            }
            else
            {
                int lim = Math.Min(3, events.Count);
                for (int i = 0; i < lim; i++)
                {
                    var ev = events[i];
                    string line = rtl ? FormatArabicChronicleLine(ev.EventType, ev.NarrativeSummary) : (ev.NarrativeSummary ?? "");
                    if (!rtl && line.Length > 84) line = line.Substring(0, 81) + "...";
                    string yrLabel = rtl ? $"{ev.OccurrenceDate.BceYear} ق.م." : $"{ev.OccurrenceDate.BceYear}";
                    ann += $"\n• [{yrLabel}] {line}";
                }
            }
            SetLabel(_chronEventsText, FormatDynamic(ann, rtl ? 42 : 46), bodyAlign);

            if (!_chronWhyLegitimacy)
                _presentation.CausalExplainer?.ExplainCommodityPriceChange(world, _inspectedSettlementId, CommodityType.GrainEmmerWheat);
            else
                _presentation.CausalExplainer?.ExplainRulerLegitimacy(world, _presentation.PlayerKingdomId);

            string metricHeader = !_chronWhyLegitimacy
                ? (rtl ? "مؤشرات سعر قمح الإيمر — طيبة" : "Grain Price Drivers")
                : (rtl ? "ركائز الشرعية الملكية" : "Ruler Legitimacy Pillars");
            string causal = $"{LocalizationManager.Instance.T("ui.chronicle.why_hdr", "Causal Why?")}: {metricHeader}\n";
            var factors = _presentation.CausalExplainer?.Factors;
            if (factors != null)
            {
                int lim = Math.Min(3, factors.Count);
                for (int i = 0; i < lim; i++)
                {
                    var f = factors[i];
                    string sign = f.ImpactPercentage >= 0f ? "+" : "";
                    string desc = rtl ? LocalizeCausalFactor(f.Description) : f.Description;
                    causal += $"\n\u2022 {desc} ({sign}{f.ImpactPercentage:F0}%)";
                }
            }
            if (!_chronWhyLegitimacy)
            {
                var mkt = world.GetMarket(_inspectedSettlementId);
                float spot = (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec)) ? grainRec.LastSpotPrice : 1f;
                float dev = _presentation.CausalExplainer?.TotalDeltaPercentage ?? 0f;
                string devSign = dev >= 0f ? "+" : "";
                causal += rtl
                    ? $"\nالسعر الفوري: {spot:F2} دبن ({devSign}{dev:F0}٪)"
                    : $"\nSpot Price: {spot:F2} Deben ({devSign}{dev:F0}%)";
            }
            else
            {
                var pol = world.Politics?.GetPolityPolitics(_presentation.PlayerKingdomId);
                float leg = (pol?.Ruler?.CalculateCompositeLegitimacy() ?? 0.8f) * 100f;
                causal += rtl
                    ? $"\nمستوى الشرعية الكلي: {leg:F0}٪"
                    : $"\nComposite Legitimacy: {leg:F0}%";
            }
            SetLabel(_chronCausalText, FormatDynamic(causal, rtl ? 42 : 46), bodyAlign);
        }

        private static string FormatArabicChronicleLine(InternationalEventType eventType, string narrative)
        {
            string raw = narrative ?? "";
            if (raw.IndexOf("recruitment", StringComparison.OrdinalIgnoreCase) >= 0)
                return "مرسوم تجنيد: انضمام مجندين جدد للحرس الملكي بطيبة.";
            if (raw.IndexOf("Nilometer", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("inundation", StringComparison.OrdinalIgnoreCase) >= 0)
                return "انخفاض منسوب فيضان النيل؛ تدقيق طارئ للصوامع.";
            if (raw.IndexOf("fortified", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("watchtower", StringComparison.OrdinalIgnoreCase) >= 0)
                return "تحصين الثغور الحدودية وبناء أبراج المراقبة.";
            if (raw.IndexOf("caravan", StringComparison.OrdinalIgnoreCase) >= 0)
                return "انطلاق قافلة تجارية ملكية محمّلة بالحبوب.";
            if (raw.IndexOf("treaty", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("pact", StringComparison.OrdinalIgnoreCase) >= 0)
                return "توقيع معاهدة دبلوماسية وتجارية بين الممالك.";
            if (raw.IndexOf("experiment", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("endowment", StringComparison.OrdinalIgnoreCase) >= 0)
                return "منحة ملكية لأبحاث التعدين في بيت الحياة.";
            if (raw.IndexOf("Scribal", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Academy", StringComparison.OrdinalIgnoreCase) >= 0)
                return "تأسيس مدرسة الكتبة والأرشيف في بيت الحياة.";
            if (raw.IndexOf("marketplace", StringComparison.OrdinalIgnoreCase) >= 0)
                return "افتتاح سوق محلي جديد لتنشيط التجارة.";
            if (raw.IndexOf("reform", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("edict", StringComparison.OrdinalIgnoreCase) >= 0)
                return "إصدار مرسوم إداري لتعزيز سلطة الأقاليم.";

            return eventType switch
            {
                InternationalEventType.TradeCaravanDelivered or InternationalEventType.TradeCaravanDispatched => "قافلة تجارية نيلية وصلت إلى الميناء.",
                InternationalEventType.AidReliefDelivered or InternationalEventType.AidMissionDispatched => "توزيع حصص إغاثة ملكية من مخزون الصومعة.",
                InternationalEventType.TechnologyAdopted or InternationalEventType.ResearchBreakthroughAchieved => "اعتماد تقنية حرفية متقدمة في الورش الملكية.",
                InternationalEventType.SeasonalHydrologyTransition => "رصد تغيّر موسمي في منسوب مياه النيل.",
                _ => "صدور قرار ملكي جديد في أرشيف المملكة."
            };
        }

        private static string LocalizeCausalFactor(string desc)
        {
            if (string.IsNullOrEmpty(desc)) return string.Empty;
            if (desc.Contains("Stockpile Reserves")) return "وفرة المخزون في الصوامع تخفّض السعر";
            if (desc.Contains("Exceeds Inflow")) return "ارتفاع الاستهلاك اليومي عن الإمداد";
            if (desc.Contains("Covers Consumption")) return "تغطية الإمداد اليومي لاحتياجات السكان";
            if (desc.Contains("Insecurity")) return "مخاطر طرق القوافل التجارية";
            if (desc.Contains("Secure Trade Corridors")) return "تأمين الممرات النيلية يقلل كلفة المخاطر";
            if (desc.Contains("Tariff Burden")) return "عبء الضرائب الجمركية على السوق";
            if (desc.Contains("Emergency Grain")) return "إفراج طارئ للحبوب من الصومعة الملكية";
            if (desc.Contains("Dynastic Pedigree")) return "النسب الملكي وشرعية السلالة";
            if (desc.Contains("Religious Piety")) return "رعاية المعابد والكهنة";
            if (desc.Contains("Military Victories")) return "ولاء الجيش والانتصارات العسكرية";
            if (desc.Contains("Economic Prosperity")) return "الازدهار الاقتصادي ووفرة الغلال";
            if (desc.Contains("Civil War")) return "نزاعات داخلية على العرش";
            return "عوامل العرض والطلب المحلي";
        }

        private void RefreshSettingsTab(TextAnchor bodyAlign)
        {
            string curLang = LocalizationManager.Instance.IsRTL ? "العربية" : "English";
            int qLevel = QualitySettings.GetQualityLevel();
            string qLabel = qLevel == 0
                ? LocalizationManager.Instance.T("ui.settings.low", "Low")
                : (qLevel == 1 ? LocalizationManager.Instance.T("ui.settings.balanced", "Balanced") : LocalizationManager.Instance.T("ui.settings.high", "High"));
            string onStr = LocalizationManager.Instance.T("ui.settings.on", "On");
            string offStr = LocalizationManager.Instance.T("ui.settings.off", "Off");
            string shadowStr = _shadowsEnabled ? onStr : offStr;
            bool autoPause = _legacy?.Settings != null ? _legacy.Settings.AutoPauseOnCrisis : true;
            string autoPauseStr = autoPause ? onStr : offStr;
            string audioStr = _audioEnabled ? onStr : offStr;

            string info =
                $"{LocalizationManager.Instance.T("ui.lang.current", "Language")}: {curLang}\n" +
                $"{LocalizationManager.Instance.T("ui.settings.quality", "Graphics Quality")}: {qLabel}\n" +
                $"{LocalizationManager.Instance.T("ui.settings.shadows", "Dynamic Sun Shadows")}: {shadowStr}\n" +
                $"{LocalizationManager.Instance.T("ui.settings.autopause", "Crisis Auto-Pause")}: {autoPauseStr}";

            SetLabel(_settingsInfo, FormatDynamic(info, 44), bodyAlign);
            SetLabel(_settingsLangBtn, FormatDynamic($"{LocalizationManager.Instance.T("ui.lang.current", "Language")}: {curLang}", 38), TextAnchor.MiddleCenter);
            SetLabel(_settingsQualBtn, FormatDynamic($"{LocalizationManager.Instance.T("ui.settings.quality", "Graphics Quality")}: {qLabel}", 38), TextAnchor.MiddleCenter);
            SetLabel(_settingsShadowsBtn, FormatDynamic($"{LocalizationManager.Instance.T("ui.settings.shadows", "Dynamic Sun Shadows")}: {shadowStr}", 38), TextAnchor.MiddleCenter);
            SetLabel(_settingsAutoPauseBtn, FormatDynamic($"{LocalizationManager.Instance.T("ui.settings.autopause", "Crisis Auto-Pause")}: {autoPauseStr}", 38), TextAnchor.MiddleCenter);
            SetLabel(_settingsAudioBtn, FormatDynamic($"{LocalizationManager.Instance.T("ui.settings.audio", "Royal Soundscape")}: {audioStr}", 38), TextAnchor.MiddleCenter);
            SetLabel(_settingsSaveBtn, L("ui.common.save", "Save", 20), TextAnchor.MiddleCenter);
            SetLabel(_settingsLoadBtn, L("ui.common.load", "Load", 20), TextAnchor.MiddleCenter);
        }

        // Unified Command Dispatch with Real CommandResult Validation + Audio + VFX Pulse
        private bool TryExecuteCommand(ISimulationCommand cmd, Vector3 pulsePos, string successKey, string successFallback)
        {
            if (_presentation == null || cmd == null) return false;
            CommandResult res = _presentation.IssuePlayerCommand(cmd);
            if (res.IsSuccess)
            {
                _legacy?.PlayUiCue(UiAudioCue.Confirm);
                _legacy?.PlayActionPulseAt(pulsePos, 10f);
                ShowToast(L(successKey, successFallback, 44));
                _hudDirty = true;
                _drawerDirty = true;
                _advisorDirty = true;
                _legacy?.LivingWorldBridge?.MapOverlays?.MarkDirty();
                RefreshHudValues();
                RefreshAdvisorCard();
                RefreshActiveDrawer();
                return true;
            }

            _legacy?.PlayUiCue(UiAudioCue.Error);
            string reason = res.Status switch
            {
                CommandStatus.InsufficientResources => LocalizationManager.Instance.T("ui.toast.insufficient_res", "Insufficient Treasury or Granary"),
                CommandStatus.InsufficientAuthority => LocalizationManager.Instance.T("ui.toast.insufficient_auth", "Insufficient Royal Authority"),
                CommandStatus.InvalidTarget => LocalizationManager.Instance.T("ui.toast.invalid_target", "Target Unavailable"),
                _ => res.Message ?? "Rejected"
            };
            string prefix = LocalizationManager.Instance.T("ui.toast.rejected", "Order Rejected: ");
            ShowToast(FormatDynamic(prefix + LocalizeSimText(reason), 46));
            return false;
        }

        // Simulation Actions
        private void StepParcel(int delta)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || world.Parcels.Count == 0) return;
            int idx = 0;
            for (int i = 0; i < world.Parcels.Count; i++)
            {
                if (world.Parcels[i].ParcelId == _inspectedParcelId) { idx = i; break; }
            }
            idx = (idx + delta + world.Parcels.Count) % world.Parcels.Count;
            _inspectedParcelId = world.Parcels[idx].ParcelId;
            Vector2 p = NileGeography.GetFarmPlotPosition(idx);
            _legacy?.PlayActionPulseAt(new Vector3(p.x, NileGeography.SampleGroundHeight(p.x, p.y), p.y), 9f);
            RefreshActiveDrawer();
        }

        private void StepSettlement(int delta)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || world.Settlements.Count == 0) return;
            int idx = 0;
            for (int i = 0; i < world.Settlements.Count; i++)
            {
                if (world.Settlements[i].SettlementId == _inspectedSettlementId) { idx = i; break; }
            }
            idx = (idx + delta + world.Settlements.Count) % world.Settlements.Count;
            _inspectedSettlementId = world.Settlements[idx].SettlementId;
            RefreshActiveDrawer();
        }

        private void StepFormation(int delta)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || world.Formations.Count == 0) return;
            int idx = 0;
            for (int i = 0; i < world.Formations.Count; i++)
            {
                if (world.Formations[i].FormationId == _inspectedFormationId) { idx = i; break; }
            }
            idx = (idx + delta + world.Formations.Count) % world.Formations.Count;
            _inspectedFormationId = world.Formations[idx].FormationId;
            RefreshActiveDrawer();
        }

        private void StepForeignKingdom(int delta)
        {
            uint[] partners = { 2, 3, 4 };
            int idx = Array.IndexOf(partners, _inspectedForeignKingdomId);
            if (idx < 0) idx = 0;
            idx = (idx + delta + partners.Length) % partners.Length;
            _inspectedForeignKingdomId = partners[idx];
            RefreshActiveDrawer();
        }

        private void AdvanceAdvisorStage(int nextStage)
        {
            if (_advisorStage >= nextStage) return;
            _advisorStage = nextStage;
            PlayerPrefs.SetInt("civ.onboard_step", _advisorStage);
            PlayerPrefs.Save();
            RefreshAdvisorCard();
        }

        private void ExecutePlantCrop(ushort cropId)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new PrioritizeCropCultivationCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, cropId);
            int slot = Mathf.Clamp((int)_inspectedParcelId - 1, 0, 11);
            Vector2 fp = NileGeography.GetFarmPlotPosition(slot);
            Vector3 wp = new(fp.x, NileGeography.SampleGroundHeight(fp.x, fp.y), fp.y);
            if (TryExecuteCommand(cmd, wp, cropId == 1 ? "ui.farmland.plant_wheat_done" : "ui.farmland.plant_barley_done", "Crop sown."))
                AdvanceAdvisorStage(1);
        }

        private void ExecuteIrrigation()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new AuthorizeIrrigationCanalCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, 120f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.farmland.irrigation_short", "Irrigation authorized.");
        }

        private void ExecuteCivicBuild(string buildingName, float budget, bool advancesAdvisor, string semanticBuildingKey = "")
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new ConstructCivicBuildingCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, buildingName, budget)
            {
                SemanticBuildingKey = semanticBuildingKey ?? string.Empty
            };
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            if (TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.granary_built", "Project commissioned."))
            {
                if (advancesAdvisor) AdvanceAdvisorStage(2);
            }
        }

        private void ExecuteGrandMonument()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new CommissionGrandMonumentCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, "Royal Sanctuary Pavilion", 250f);
            MapPoint2D basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(_inspectedSettlementId);
            Vector2 mp = NileGeography.GetMonumentWorldPosition(basePos, 1);
            if (TryExecuteCommand(cmd, new Vector3(mp.x, NileGeography.SampleGroundHeight(mp.x, mp.y), mp.y), "ui.toast.monument_started", "Grand monument commissioned."))
                AdvanceAdvisorStage(2);
        }

        private void ExecutePoliticalReform()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new EnactPoliticalReformCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, "Royal Nomarch Survey", 0.08f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.reform_enacted", "Reform enacted.");
        }

        private void ExecuteTaxRate(float rate)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new SetTaxPolicyCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, rate);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.tax_set", "Tax policy updated.");
        }

        private void ExecuteCharterSchool()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new EstablishScribalAcademyCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, 120f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            if (TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.school_chartered", "Scribal School chartered."))
            {
                _schoolChartered = true;
                AdvanceAdvisorStage(3);
            }
        }

        private void ExecuteFundResearch()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new FundResearchProblemCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, 1, 90f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.research_funded", "Research funded.");
        }

        private void ExecuteAdoptTech()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new AdoptTechnologyCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, 1, 1);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.tech_adopted", "Standard adopted.");
        }

        private void ExecuteGrainRelief()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new EmergencyGrainReleaseCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, 50f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.settlement.relief_btn", "Grain relief issued.");
        }

        private void ExecuteRecruitSoldiers()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new RecruitSoldiersCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedFormationId, 25);
            Vector3 fp = _legacy != null ? _legacy.GetSelectionWorldPosition(Presentation.Selection.SelectionEntityType.MilitaryFormation, _inspectedFormationId) : Vector3.zero;
            TryExecuteCommand(cmd, fp, "ui.toast.recruited", "Spearmen enlisted.");
        }

        private void ExecuteTrainRegiment()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new TrainRegimentCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedFormationId, 14);
            Vector3 fp = _legacy != null ? _legacy.GetSelectionWorldPosition(Presentation.Selection.SelectionEntityType.MilitaryFormation, _inspectedFormationId) : Vector3.zero;
            TryExecuteCommand(cmd, fp, "ui.toast.drilled", "Regiment drilled.");
        }

        private void ExecuteFortifyCamp()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var fortCmd = new EstablishFortificationCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, 140f);
            Vector3 fp = _legacy != null ? _legacy.GetSelectionWorldPosition(Presentation.Selection.SelectionEntityType.MilitaryFormation, _inspectedFormationId) : Vector3.zero;
            if (TryExecuteCommand(fortCmd, fp, "ui.toast.fortified", "Camp fortified."))
            {
                var orderCmd = new IssueBattleOrderCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedFormationId, true);
                _presentation.IssuePlayerCommand(orderCmd);
                RefreshActiveDrawer();
            }
        }

        private void FocusSelectedFormation()
        {
            Vector3 fp = _legacy != null ? _legacy.GetSelectionWorldPosition(Presentation.Selection.SelectionEntityType.MilitaryFormation, _inspectedFormationId) : new Vector3(28f, 0f, 38f);
            _presentation?.Camera?.Teleport(new MapPoint2D(fp.x, fp.z), 74f);
            _presentation?.Selection?.SelectFormation(_inspectedFormationId);
        }

        private void ExecuteTradeCaravan(uint targetKingdomId, float grainTons, float debenGain)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new DispatchTradeCaravanCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, grainTons, debenGain);
            Vector3 qp = _legacy != null ? _legacy.GetSelectionWorldPosition(Presentation.Selection.SelectionEntityType.TradeRoute, 1) : new Vector3(-22f, 0f, 0f);
            if (TryExecuteCommand(cmd, qp, "ui.toast.trade_dispatched", "Trade caravan dispatched."))
                AdvanceAdvisorStage(4);
        }

        private void ExecuteEstablishMarket()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new EstablishMarketplaceCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedSettlementId, 100f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.market_built", "Marketplace chartered.");
        }

        private void ExecuteProposeTreaty(TreatyType treatyType, int durationDays, float tariffDiscount)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new ProposeBilateralTreatyCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, treatyType, _inspectedForeignKingdomId, durationDays, tariffDiscount);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedForeignKingdomId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.treaty_proposed", "Treaty proposed.");
        }

        private void ExecuteSendGift()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new SendDiplomaticGiftCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, _inspectedForeignKingdomId, 120f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedForeignKingdomId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.gift_sent", "Gift delivered.");
        }

        private void ExecuteSendEnvoy(uint targetKingdomId)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new DispatchDiplomaticEnvoyCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, targetKingdomId, "Trade & Friendship Accord");
            Vector2 sp = NileGeography.GetSettlementWorldPosition(targetKingdomId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.envoy_sent", "Royal envoy dispatched.");
        }

        private void ExecuteMobilizeGarrison(uint settlementId)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new MobilizeGarrisonCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, settlementId, true);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(settlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "ui.toast.garrison_mobilized", "Garrison mobilized to high alert.");
        }

        private void ExecuteSetWorkforceFocus(uint settlementId, byte nextFocus)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new SetWorkforceFocusCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, settlementId, nextFocus);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(settlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y),
                "ui.toast.workforce_shifted", "Royal labor charter updated.");
        }

        private void ExecuteFoundTemple(uint settlementId, string templeName)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new FoundCulturalTempleCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, settlementId, templeName, 160f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(settlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y),
                "ui.toast.temple_founded", "Sacred temple complex consecrated.");
        }

        private void ExecuteHostFestival(uint settlementId)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new SponsorReligiousFestivalCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, settlementId, 110f);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(settlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y),
                "ui.toast.festival_held", "Seasonal Nile festival celebrated.");
        }

        private void ExecuteCommissionTech(ushort techId, float fundingDeben)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new CommissionTechResearchCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, techId, fundingDeben);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(_inspectedSettlementId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y),
                "ui.toast.tech_commissioned", "House of Life scholars commissioned for technology research.");
        }

        private void ExecuteNegotiateTradePact(uint targetKingdomId, float discountPct)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new NegotiateTradeAgreementCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, targetKingdomId, discountPct);
            Vector2 sp = NileGeography.GetSettlementWorldPosition(targetKingdomId);
            TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y),
                "ui.toast.trade_pact_signed", "Bilateral commerce tariff accord ratified.");
        }

        private void ExecuteGuidedCargoShipment(
            uint origId, uint destId, CommodityType commodity, float qtyTons,
            Game.Economy.Logistics.TransportMode mode, float costDeben, float expectedSilverDeben, float risk01)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new DispatchGuidedCargoCommand(
                ++_cmdSeq, kid, kid, world.Clock.CurrentDate,
                origId, destId, commodity, qtyTons, mode, costDeben, expectedSilverDeben, risk01);
            Vector3 qp = _legacy != null ? _legacy.GetSelectionWorldPosition(SelectionEntityType.TradeRoute, 1) : new Vector3(-22f, 0f, 0f);
            if (TryExecuteCommand(cmd, qp, "ui.toast.cargo_in_transit", "Cargo dispatched onto logistics corridor."))
                AdvanceAdvisorStage(4);
        }

        private void CycleTradeRouteConfig()
        {
            if (_routeDestId == 3 && !_routeSmallCargo)
            {
                _routeSmallCargo = true;
            }
            else if (_routeDestId == 3 && _routeSmallCargo)
            {
                _routeDestId = 4;
                _routeSmallCargo = false;
            }
            else if (_routeDestId == 4 && _routeOrigId == 1)
            {
                _routeOrigId = 2;
            }
            else
            {
                _routeOrigId = 1;
                _routeDestId = 3;
                _routeSmallCargo = false;
                _routeCargoIndex = (_routeCargoIndex + 1) % 6;
            }
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshActiveDrawer();
        }

        private void CycleGuidedCommodityAndMode()
        {
            _routeCargoIndex = (_routeCargoIndex + 1) % 6;
            _routeModeIndex = (_routeModeIndex + 1) % 4;
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshActiveDrawer();
        }

        private void ToggleLiveLanguage()
        {
            LocalizationManager.Instance.ToggleLanguage();
            PlayerPrefs.SetInt(LanguagePrefKey, (int)LocalizationManager.Instance.CurrentLanguage);
            PlayerPrefs.Save();
            _legacy?.PlayUiCue(UiAudioCue.Confirm);
            ShowToast(L("ui.toast.language_set", "Language switched.", 40), 2.5f);
        }

        private void CycleQualityLevel()
        {
            int next = (QualitySettings.GetQualityLevel() + 1) % 2;
            QualitySettings.SetQualityLevel(next, true);
            PlayerPrefs.SetInt("civ.quality", next);
            PlayerPrefs.Save();
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshActiveDrawer();
        }

        private void ToggleDynamicShadows()
        {
            _shadowsEnabled = !_shadowsEnabled;
            PlayerPrefs.SetInt("civ.shadows", _shadowsEnabled ? 1 : 0);
            PlayerPrefs.Save();
            var sunGo = GameObject.Find("DirectionalSun");
            var light = sunGo != null ? sunGo.GetComponent<Light>() : null;
            if (light != null) light.shadows = _shadowsEnabled ? LightShadows.Soft : LightShadows.None;
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshActiveDrawer();
        }

        private void ToggleCrisisAutoPause()
        {
            if (_legacy?.Settings != null)
            {
                _legacy.Settings.AutoPauseOnCrisis = !_legacy.Settings.AutoPauseOnCrisis;
                PlayerPrefs.SetInt("civ.autopause", _legacy.Settings.AutoPauseOnCrisis ? 1 : 0);
                PlayerPrefs.Save();
            }
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshActiveDrawer();
        }

        private void ToggleAudioMaster()
        {
            _audioEnabled = !_audioEnabled;
            PlayerPrefs.SetInt("civ.audio_on", _audioEnabled ? 1 : 0);
            PlayerPrefs.Save();
            AudioListener.volume = _audioEnabled ? 1f : 0f;
            RefreshActiveDrawer();
        }

        private void ToggleHaptics()
        {
            _hapticsEnabled = !_hapticsEnabled;
            BronzeAgeTheme.HapticsEnabled = _hapticsEnabled;
            PlayerPrefs.SetInt("civ.haptics", _hapticsEnabled ? 1 : 0);
            PlayerPrefs.Save();
            BronzeAgeTheme.TriggerHaptic(true);
            RefreshActiveDrawer();
        }

        private void CycleCameraSensitivity()
        {
            _cameraSensitivity = _cameraSensitivity < 0.85f ? 1.0f : (_cameraSensitivity < 1.30f ? 1.5f : 0.7f);
            PlayerPrefs.SetFloat("civ.cam_sens", _cameraSensitivity);
            PlayerPrefs.Save();
            var wic = _legacy?.GetComponent<WorldInteractionController>();
            if (wic != null) wic.CameraSensitivityMultiplier = _cameraSensitivity;
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshActiveDrawer();
        }

        private void CycleUiScale()
        {
            _uiScale = _uiScale < 0.94f ? 1.0f : (_uiScale < 1.05f ? 1.10f : 0.90f);
            PlayerPrefs.SetFloat("civ.ui_scale", _uiScale);
            PlayerPrefs.Save();
            var scaler = _canvas != null ? _canvas.GetComponent<CanvasScaler>() : null;
            if (scaler != null) scaler.referenceResolution = new Vector2(1920f / _uiScale, 1080f / _uiScale);
            _legacy?.PlayUiCue(UiAudioCue.Confirm);
            ApplyLayoutDirection();
        }

        private void ToggleAdvisorCritOnly()
        {
            _advisorCritOnly = !_advisorCritOnly;
            PlayerPrefs.SetInt("civ.adv_crit_only", _advisorCritOnly ? 1 : 0);
            PlayerPrefs.Save();
            _legacy?.PlayUiCue(UiAudioCue.Select);
            RefreshAdvisorCard();
            RefreshActiveDrawer();
        }

        private void RestartOnboardingGuide()
        {
            _advisorStage = 0;
            PlayerPrefs.SetInt("civ.onboard_step", 0);
            PlayerPrefs.Save();
            _presentation?.Campaign?.Tutorial?.Reset();
            RestoreAdvisorAlerts();
            RefreshActiveDrawer();
        }

        private void AdjustCameraZoom(float delta)
        {
            _presentation?.Camera?.Zoom(delta);
            _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
            _legacy?.PlayUiCue(UiAudioCue.Select);
        }

        private void RotateCameraStep()
        {
            _presentation?.Camera?.Rotate(45f);
            _presentation?.Campaign?.Tutorial?.NotifyCameraMoved();
            _legacy?.PlayUiCue(UiAudioCue.Select);
        }

        private void ResetCameraHome()
        {
            _presentation?.Camera?.Teleport(new MapPoint2D(-12f, 2f), 96f);
            _presentation?.Camera?.ResetToGameplayMode();
            _legacy?.PlayUiCue(UiAudioCue.Select);
            ShowToast(L("ui.toast.cam_reset", "Centered on Thebes.", 32));
        }

        private void StepInspectedEntity(int dir)
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            _legacy?.PlayUiCue(UiAudioCue.Select);

            switch (_entityType)
            {
                case SelectionEntityType.AgriculturalRegion when world.Parcels != null && world.Parcels.Count > 0:
                {
                    int idx = 0;
                    for (int i = 0; i < world.Parcels.Count; i++)
                        if (world.Parcels[i].ParcelId == _entityId) { idx = i; break; }
                    int next = ((idx + dir) % world.Parcels.Count + world.Parcels.Count) % world.Parcels.Count;
                    uint nid = world.Parcels[next].ParcelId;
                    _presentation?.Selection?.SelectAgriculturalRegion(nid);
                    Vector2 fp = NileGeography.GetFarmPlotPosition(next);
                    _presentation?.Camera?.FocusOn(new MapPoint2D(fp.x, fp.y), 52f);
                    break;
                }
                case SelectionEntityType.MilitaryFormation when world.Formations != null && world.Formations.Count > 0:
                {
                    int idx = 0;
                    for (int i = 0; i < world.Formations.Count; i++)
                        if (world.Formations[i].FormationId == _entityId) { idx = i; break; }
                    int next = ((idx + dir) % world.Formations.Count + world.Formations.Count) % world.Formations.Count;
                    var f = world.Formations[next];
                    _presentation?.Selection?.SelectFormation(f.FormationId);
                    _presentation?.Camera?.FocusOnFormation(world, f.FormationId, 58f);
                    break;
                }
                case SelectionEntityType.MonumentProject when world.Monuments?.Projects != null && world.Monuments.Projects.Count > 0:
                {
                    int idx = 0;
                    for (int i = 0; i < world.Monuments.Projects.Count; i++)
                        if (world.Monuments.Projects[i].ProjectId == _entityId) { idx = i; break; }
                    int next = ((idx + dir) % world.Monuments.Projects.Count + world.Monuments.Projects.Count) % world.Monuments.Projects.Count;
                    var m = world.Monuments.Projects[next];
                    _presentation?.Selection?.SelectMonument(m.ProjectId);
                    MapPoint2D sp = MapCoordinateConverter.GetHistoricalSettlementPosition(m.SettlementId > 0 ? m.SettlementId : 1);
                    Vector2 mp = NileGeography.GetMonumentWorldPosition(sp, m.ProjectId);
                    _presentation?.Camera?.FocusOn(new MapPoint2D(mp.x, mp.y), 56f);
                    break;
                }
                case SelectionEntityType.ResourceSite:
                {
                    uint nextId = _entityId == 9001 ? 9002u : 9001u;
                    string tag = nextId == 9001 ? "FayumOasis" : "MemphisSaqqara";
                    _presentation?.Selection?.Select(SelectionEntityType.ResourceSite, nextId, 1, tag);
                    Vector2 pos = nextId == 9001 ? NileGeography.FayumCenter : NileGeography.MemphisCenter;
                    _presentation?.Camera?.FocusOn(new MapPoint2D(pos.x, pos.y), 82f);
                    break;
                }
                case SelectionEntityType.Building:
                {
                    string[] tags = { "SacredTemple", "GranarySilo", "GovernorPalace", "BronzeFoundry", "MedjayBarracks", "HarborQuay" };
                    string[] cats = { "MonumentalPylonTemple", "CylindricalGranarySilo", "AdministrativeArchivePalace", "CrucibleSmeltingWorkshop", "MilitaryBarracks", "HarborWaterfrontQuay" };
                    int cur = 0;
                    for (int i = 0; i < cats.Length; i++)
                        if (cats[i] == _entityCategoryTag) { cur = i; break; }
                    int next = ((cur + dir) % cats.Length + cats.Length) % cats.Length;
                    uint sid = _entitySecondaryId > 0 && _entitySecondaryId <= 4 ? _entitySecondaryId : 1;
                    _presentation?.Selection?.Select(SelectionEntityType.Building, (uint)(sid * 100 + next + 1), sid, cats[next]);
                    Vector2 sp = NileGeography.GetSettlementWorldPosition(sid);
                    _presentation?.Camera?.FocusOn(new MapPoint2D(sp.x, sp.y), 58f);
                    break;
                }
                default:
                {
                    uint curCity = (_entityType == SelectionEntityType.Settlement && _entityId >= 1 && _entityId <= 4) ? _entityId : _inspectedSettlementId;
                    uint nextCity = (uint)(((curCity - 1 + dir + 4) % 4) + 1);
                    FocusCity(nextCity);
                    break;
                }
            }
        }

        private void ExecuteSaveSlot1()
        {
            bool ok = _legacy?.SaveLoad != null && _legacy.SaveLoad.SaveToSlot(SaveSlotType.Slot1);
            _legacy?.PlayUiCue(ok ? UiAudioCue.SaveGame : UiAudioCue.Error);
            ShowToast(L(ok ? "ui.toast.saved" : "ui.toast.save_failed", ok ? "Saved." : "Save failed.", 40));
        }

        private void ExecuteLoadSlot1()
        {
            bool ok = _legacy?.SaveLoad != null && _legacy.SaveLoad.LoadFromSlot(SaveSlotType.Slot1);
            _legacy?.PlayUiCue(ok ? UiAudioCue.LoadGame : UiAudioCue.Error);
            if (ok) HandleWorldRestored();
            ShowToast(L(ok ? "ui.toast.loaded" : "ui.toast.load_failed", ok ? "Loaded." : "Load failed.", 40));
        }

        public void HandleWorldRestored()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world != null)
            {
                if (world.Parcels != null && world.Parcels.Count > 0) _inspectedParcelId = world.Parcels[0].ParcelId;
                if (world.Settlements != null && world.Settlements.Count > 0) _inspectedSettlementId = world.Settlements[0].SettlementId;
                if (world.Formations != null && world.Formations.Count > 0) _inspectedFormationId = world.Formations[0].FormationId;

                _schoolChartered = false;
                if (world.Institutions != null)
                {
                    for (int i = 0; i < world.Institutions.Count; i++)
                    {
                        var inst = world.Institutions[i];
                        if (inst != null && inst.KingdomId == _presentation.PlayerKingdomId &&
                            inst.Category == Game.Simulation.Government.InstitutionCategory.ScribalChanceryAndArchives)
                        {
                            _schoolChartered = true;
                            break;
                        }
                    }
                }
            }
            _worldStartedFromGate = true;
            _hudDirty = true;
            _drawerDirty = true;
            _advisorDirty = true;
            _dismissedAdvisorKeys.Clear();
            _legacy?.LivingWorldBridge?.MapOverlays?.MarkDirty();
            ApplyProgressiveVisibility();
            RefreshHudValues();
            RefreshAdvisorCard();
            RefreshActiveDrawer();
        }

        private void FocusCity(uint settlementId)
        {
            _inspectedSettlementId = settlementId;
            Vector2 sp = NileGeography.GetSettlementWorldPosition(settlementId);
            _presentation?.Camera?.Teleport(new MapPoint2D(sp.x, sp.y), 86f);
            _presentation?.Selection?.SelectSettlement(settlementId);
            string fullKey = settlementId switch
            {
                2 => "ui.city.ramses_full",
                3 => "ui.city.byblos_full",
                4 => "ui.city.timna_full",
                _ => "ui.city.thebes"
            };
            ShowToast(FormatDynamic(LocalizationManager.Instance.T("ui.toast.region_focus", "Surveyed: ") + LocalizationManager.Instance.T(fullKey, LocalizeSettlementName(settlementId)), 42), 2.5f);
        }

        private void FocusMemphis()
        {
            CloseDrawer();
            _presentation?.Selection?.ClearSelection();
            _presentation?.Camera?.Teleport(new MapPoint2D(-26f, 485f), 108f);
            _legacy?.PlayUiCue(UiAudioCue.Select);
            ShowToast(FormatDynamic(LocalizationManager.Instance.T("ui.toast.region_focus", "Surveyed: ") + LocalizationManager.Instance.T("ui.city.memphis_full", "Memphis & Saqqara"), 42), 2.5f);
        }

        private void FocusFayum()
        {
            CloseDrawer();
            _presentation?.Selection?.ClearSelection();
            _presentation?.Camera?.Teleport(new MapPoint2D(NileGeography.FayumCenter.x, NileGeography.FayumCenter.y), 92f);
            _legacy?.PlayUiCue(UiAudioCue.Select);
            ShowToast(FormatDynamic(LocalizationManager.Instance.T("ui.toast.region_focus", "Surveyed: ") + LocalizationManager.Instance.T("ui.city.fayum_full", "Fayum (Lake Moeris)"), 42), 2.5f);
        }

        // Simulation String Localization Helpers (eliminates English leakage in Arabic mode)
        private string LocalizeSettlementName(uint id) => id switch
        {
            1 => LocalizationManager.Instance.T("ui.city.thebes", "Thebes"),
            2 => LocalizationManager.Instance.T("ui.city.ramses", "Per-Ramses"),
            3 => LocalizationManager.Instance.T("ui.city.byblos", "Byblos"),
            4 => LocalizationManager.Instance.T("ui.city.timna", "Timna"),
            _ => "#" + id
        };

        private string LocalizeKingdomName(uint id) => id switch
        {
            2 => LocalizationManager.Instance.T("ui.city.ramses_full", "Per-Ramses (Delta)"),
            3 => LocalizationManager.Instance.T("ui.city.byblos_full", "Byblos (Cedar Port)"),
            4 => LocalizationManager.Instance.T("ui.city.timna_full", "Timna (Sinai Mines)"),
            _ => LocalizationManager.Instance.T("ui.city.thebes", "Thebes")
        };

        private static string LocalizeSimText(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            if (!LocalizationManager.Instance.IsRTL) return raw;

            string s = raw;
            s = s.Replace("Theban Royal Guard of Amun", "الحرس الملكي الآموني بطيبة");
            s = s.Replace("Great Temple of Amun-Ra at Karnak", "معبد آمون رع الأعظم بالكرنك");
            s = s.Replace("Buhen Frontier Fortress", "حصن بوهين الحدودي");
            s = s.Replace("Valley of the Kings Royal Tomb", "مقبرة وادي الملوك الملكية");
            s = s.Replace("Transport & Eastern Delta Flood Control Canal", "ترعة شرق الدلتا وفيضان النيل");
            s = s.Replace("Karnak Temple Precinct", "مجمع معابد الكرنك");
            s = s.Replace("Buhen Southern Fortress", "حصن بوهين الجنوبي");
            s = s.Replace("Royal Valley Hypogeum Tomb", "مقبرة وادي الملوك");
            s = s.Replace("Delta Basin Irrigation Canal", "ترعة ري حوض الدلتا");
            s = s.Replace("Royal Sanctuary Pavilion", "الصرح والمعبد الملكي");
            s = s.Replace("GrainEmmerWheat", "قمح الإيمر");
            s = s.Replace("Emmer Wheat", "قمح الإيمر");
            s = s.Replace("Grain Price", "سعر القمح");
            s = s.Replace("Ruler Legitimacy", "الشرعية الملكية");
            s = s.Replace("Ramesses", "رمسيس");
            s = s.Replace("Supply & Harvest Surplus", "الإمداد وفائض الحصاد");
            s = s.Replace("Market Demand & Storage", "طلب السوق والتخزين");
            s = s.Replace("Trade Caravan Tariff", "تعريفة القوافل التجارية");
            s = s.Replace("Royal trade caravan dispatched:", "أُرسلت قافلة ملكية:");
            s = s.Replace("grain exported,", "طن حبوب مصدّرة،");
            s = s.Replace("debens silver imported.", "دبن فضة واردة.");
            s = s.Replace("Royal treasury", "الخزانة الملكية");
            s = s.Replace("Insufficient granary grain for trade caravan.", "مخزون الصومعة لا يكفي للقافلة.");
            s = s.Replace("Insufficient royal treasury reserves.", "رصيد الخزانة الملكية غير كافٍ.");
            s = s.Replace("Pharaonic endowment", "منحة ملكية");
            s = s.Replace("Harness the Silt of Hapi", "تسخير طمي حابي (الأمن الغذائي)");
            s = s.Replace("Accumulate and maintain at least 1,500 tons of emmer wheat and barley in royal granaries for 3 consecutive months.", "جمع وصيانة 1,500 طن على الأقل من القمح والشعير في الصوامع الملكية لمدة 3 أشهر متتالية.");
            s = s.Replace("The Wealth of the White Walls", "ثروة الجدران البيضاء (الاستقرار المالي)");
            s = s.Replace("Maintain royal palace treasury reserves above 1,000 silver deben through sound harvest tithes and trade tariffs.", "الحفاظ على احتياطي الخزانة فوق 1,000 دبن فضة عبر عشور الحصاد والجمارك.");
            s = s.Replace("Prosperity of the Two Lands", "رخاء الأرضين (نمو السكان)");
            s = s.Replace("Sustain a thriving urban and agrarian population of at least 10,000 citizens across Upper Egypt settlements.", "رعاية نمو حضري وريفي لا يقل عن 10,000 نسمة في مدن صعيد مصر.");
            s = s.Replace("Shield of the Two Lands", "درع الأرضين (الجاهزية العسكرية)");
            s = s.Replace("Drill and equip at least 500 trained infantry and archers to secure the realm.", "تدريب وتجهيز ما لا يقل عن 500 جندي مشاة ورماة لتأمين حدود المملكة.");
            s = s.Replace("Eternity in Stone", "الخلود في الحجر (إتمام الصرح)");
            s = s.Replace("Complete the sacred temple monument complex in Thebes to immortalize the divine dynasty.", "إتمام مجمع المعبد الملكي المقدس في طيبة لتخليد الأسرة المالكة.");
            s = s.Replace("Logistics Depot", "مستودع الإمداد النيلي");
            s = s.Replace("Grain Exchange", "بورصة الغلال الملكية");
            s = s.Replace("Waterfront Quay", "رصيف الميناء النهري");
            s = s.Replace("Royal Petition", "عريضة ملكية");
            s = s.Replace("Geography & State", "الجغرافيا والدولة");
            s = s.Replace("Calendar & Agriculture", "التقويم والزراعة");
            s = s.Replace("Economy & Weights", "الاقتصاد والمكاييل");
            s = s.Replace("Governance & Labor", "الحكم والسخرة");
            s = s.Replace("Technology & Irrigation", "التقنية والري");
            s = s.Replace("Domestic Architecture", "العمارة المنزلية");
            s = s.Replace("Climatic Architecture", "التهوية المناخية");
            s = s.Replace("Religion & Ethics", "الدين والأخلاق");
            s = s.Replace("Social Castes", "فئات المجتمع");
            s = s.Replace("Kemet", "كيميت (الأرض السوداء)");
            s = s.Replace("Akhet", "موسم أخت (الفيضان)");
            s = s.Replace("Peret", "موسم برت (الزراعة)");
            s = s.Replace("Shemu", "موسم شمو (الحصاد)");
            s = s.Replace("Deben", "دبن");
            s = s.Replace("Corvée", "السخرة الموسمية");
            s = s.Replace("Shaduf", "الشادوف");
            s = s.Replace("Tabun", "الطابون");
            s = s.Replace("Malqaf", "الملقف");
            s = s.Replace("Ma'at", "الماعت (العدل الكوني)");
            s = s.Replace("Fellah", "الفلاح المصري");
            s = s.Replace("Thebes", "طيبة");
            s = s.Replace("Per-Ramses", "بر رمسيس");
            s = s.Replace("Byblos", "جبيل");
            s = s.Replace("Timna", "تمنع");
            s = s.Replace("MissingWorkers", "نقص العمال");
            s = s.Replace("MissingRawMaterials", "نقص المواد الخام");
            s = s.Replace("MissingInput:", "مادة مفقودة: ");
            s = s.Replace("StorageFull", "امتلاء المخازن");
            s = s.Replace("InsufficientFunds", "نقص التمويل");
            s = s.Replace("TemporarilyInactive", "متوقف مؤقتاً");
            s = s.Replace("UnderConstruction", "تحت الإنشاء");
            s = s.Replace("LowDrought", "فيضان ضعيف");
            s = s.Replace("OptimalInundation", "فيضان مثالي");
            s = s.Replace("HighFloodSurge", "فيضان عارم");
            s = s.Replace("AgriculturalHamlet", "قرية زراعية");
            s = s.Replace("GrowingVillage", "قرية نامية");
            s = s.Replace("EstablishedTown", "بلدة راسخة");
            s = s.Replace("UrbanCenter", "مركز حضري");
            s = s.Replace("AdministrativeCity", "مدينة إدارية");
            s = s.Replace("CeremonialCapital", "عاصمة مقدسة");
            s = s.Replace("FoodSecurity", "الأمن الغذائي");
            s = s.Replace("WaterAccess", "المياه والنظافة");
            s = s.Replace("HousingCapacity", "السعة السكنية");
            s = s.Replace("TradeOutput", "الإنتاج والتجارة");
            s = s.Replace("Infrastructure", "البنية التحتية");
            s = s.Replace("CulturalPrestige", "الهيبة الثقافية");
            s = s.Replace("ReadyToEvolve", "جاهزة للارتقاء");
            s = s.Replace("MaxTierReached", "أعلى مرتبة");
            s = s.Replace("HouseholdGoods", "الأواني والفخار");
            s = s.Replace("BronzeTools", "الأدوات البرونزية");
            s = s.Replace("Housing", "المسكن");
            s = s.Replace("Clothing", "الكتان والكساء");
            s = s.Replace("Culture", "الطقوس والمعابد");
            s = s.Replace("tech.bronze_lost_wax_casting", "سبك البرونز بالقوالب");
            s = s.Replace("tech.basin_inundation_control", "أحواض فيضان النيل");
            s = s.Replace("tech.hieroglyphic_administration", "الإدارة الهيروغليفية");
            s = s.Replace("tech.mudbrick_vaulting_granaries", "أقبية الصوامع الطوبية");
            s = s.Replace("tech.wheel_thrown_pottery_kilns", "أفران الفخار بالعجلة");
            s = s.Replace("tech.shaduf_water_lifting", "الشادوف لرفع المياه");
            s = s.Replace("tech.ashlar_stone_masonry", "نحت الحجر الجيري");
            s = s.Replace("tech.cedar_seagoing_galleys", "سفن الأرز البحرية");
            s = s.Replace("tech.copper_malachite_smelting", "صهر خام النحاس");
            s = s.Replace("tech.sothic_calendar_nilometer", "التقويم ومقياس النيل");
            s = s.Replace("tech.flax_royal_linen_weaving", "نسيج الكتان الملكي");
            s = s.Replace("tech.composite_bow_war_chariot", "العربات والقوس المركب");
            s = s.Replace("tech.scribal_granary_accounting", "سجلات الكتبة للصوامع");
            s = s.Replace("tech.faience_gold_granulation", "القيشاني وصياغة الذهب");
            s = s.Replace("tech.bronze_scale_armor_khopesh", "دروع البرونز والخوبش");
            // Guided Chronicle / Workshop / Commodity / Command rejection Arabic translations
            s = s.Replace("Waset Copper & Tool Kiln", "مسبك النحاس والأدوات بواسط");
            s = s.Replace("Theban Royal Bronze Foundry", "المسبك الملكي للبرونز بطيبة");
            s = s.Replace("Nile Grain Mill", "مطحنة الغلال النيلية");
            s = s.Replace("Royal Bakery", "المخبز الملكي");
            s = s.Replace("Royal Linen Loom", "منسج الكتان الملكي");
            s = s.Replace("Delta Pottery Kiln", "فرن الفخار بالدلتا");
            s = s.Replace("CopperOre", "خام النحاس");
            s = s.Replace("CopperIngot", "سبائك النحاس");
            s = s.Replace("TinOre", "خام القصدير");
            s = s.Replace("BronzeIngot", "سبائك البرونز");
            s = s.Replace("BronzeTools", "الأدوات البرونزية");
            s = s.Replace("BronzeWeapons", "أسلحة البرونز");
            s = s.Replace("CedarTimber", "خشب الأرز");
            s = s.Replace("LimestoneFlux", "الحجر الجيري");
            s = s.Replace("FlaxFiber", "ألياف الكتان");
            s = s.Replace("LinenTextiles", "أقمشة الكتان");
            s = s.Replace("ClayRaw", "الطين الخام");
            s = s.Replace("Pottery", "الفخار");
            s = s.Replace("WheatFlour", "دقيق القمح");
            s = s.Replace("BreadLoaves", "أرغفة الخبز");
            s = s.Replace("Royal Relief Dispatch", "قافلة الإغاثة الملكية");
            s = s.Replace("Emergency Nomarch Caravan Arrived", "وصلت قافلة إغاثة النومارخ العاجلة");
            s = s.Replace("Ore/Timber", "خام وأخشاب");
            s = s.Replace("t Grain", " طن قمح");
            s = s.Replace("delivered to prevent collapse.", "تم تسليمها لمنع الانهيار.");
            s = s.Replace("Kingdom economy is stable; Royal Emergency Relief is reserved for acute shortages or insolvency.", "اقتصاد المملكة مستقر؛ الإغاثة الملكية محجوزة لحالات العجز الحاد.");
            s = s.Replace("Royal Relief Emergency Treasury Fund has been exhausted for this dynasty.", "استُنفد صندوق الإغاثة الملكية الطارئة لهذه السلالة.");
            s = s.Replace("Royal Relief convoy is regrouping", "قافلة الإغاثة الملكية قيد إعادة التجهيز");
            s = s.Replace("days cooldown remaining", "أيام متبقية للانتظار");
            s = s.Replace("Prerequisites for", "متطلبات تقنية");
            s = s.Replace("are not yet unlocked.", "لم تُفتح بعد.");
            s = s.Replace("is already unlocked.", "مفتوحة بالفعل.");
            s = s.Replace("is already underway.", "قيد البحث حالياً.");
            s = s.Replace("requirements are not yet complete.", "لم تكتمل شروطها بعد.");
            s = s.Replace("was already claimed.", "تم استلام مكافأتها مسبقاً.");
            s = s.Replace("Feature locked", "هذا النظام مقفل حالياً");
            s = s.Replace("not yet unlocked", "لم يُفتح بعد");
            s = s.Replace("Rejected", "مرفوض");
            if (s == "None") s = "لا يوجد";
            return s;
        }

        // UI Builders & Labels
        private string L(string key, string fallback, int maxChars)
        {
            return LocalizationManager.Instance.TS(key, fallback, maxChars);
        }

        private string FormatDynamic(string raw, int maxChars)
        {
            return LocalizationManager.Instance.FormatForDisplay(raw, maxChars);
        }

        private void ApplyFont(Text t)
        {
            if (t == null) return;
            Font target = LocalizationManager.Instance.IsRTL ? (_arabicFont ?? _latinFont) : (_latinFont ?? _arabicFont);
            if (t.font != target) t.font = target;
        }

        private void SetLabel(Button b, string formattedText, TextAnchor anchor)
        {
            if (b == null) return;
            SetLabel(b.GetComponentInChildren<Text>(), formattedText, anchor);
        }

        private void SetLabel(Text t, string formattedText, TextAnchor anchor)
        {
            if (t == null) return;
            ApplyFont(t);
            if (t.alignment != anchor) t.alignment = anchor;
            string safe = formattedText ?? string.Empty;
            if (!string.Equals(t.text, safe, StringComparison.Ordinal))
                t.text = safe;
        }

        private static GameObject CreateContainer(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return go;
        }

        private static GameObject CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Sprite sprite, Color tint)
        {
            var go = CreateContainer(parent, name, anchorMin, anchorMax, anchoredPos, sizeDelta);
            var img = go.AddComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = tint;
            }
            return go;
        }

        private Text CreateText(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta,
            int fontSize, FontStyle style, Color color, TextAnchor alignment)
        {
            var go = CreateContainer(parent, name, anchorMin, anchorMax, anchoredPos, sizeDelta);
            var t = go.AddComponent<Text>();
            t.font = _latinFont ?? _arabicFont;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = alignment;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private Button CreateStyledButton(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta,
            Sprite sprite, Color fallbackTint, Color textColor, int fontSize, Action onClick)
        {
            var go = CreatePanel(parent, name, anchorMin, anchorMax, anchoredPos, sizeDelta, sprite, fallbackTint);
            var img = go.GetComponent<Image>();
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateText(go.transform, "Label", Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14f, -8f),
                fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = Mathf.Max(12, fontSize - 4);
            txt.resizeTextMaxSize = fontSize;
            txt.raycastTarget = false;

            if (onClick != null) btn.onClick.AddListener(() => onClick());
            return btn;
        }
    }
}
