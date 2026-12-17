using System;
using System.Text;
using Game.Economy.Agriculture;
using Game.Presentation.Audio;
using Game.Presentation.Commands;
using Game.Presentation.Map;
using Game.Presentation.Notifications;
using Game.Presentation.Selection;
using Game.Presentation.UI;
using Game.Presentation.UnityRuntime;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Presentation.Views;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Monuments;
using Game.Simulation.Society;
using Game.Simulation.World;
using UnityEngine;

namespace Game.UI
{
    public sealed class CivilizationUIManager : MonoBehaviour
    {
        public static CivilizationUIManager Instance { get; private set; }

        public bool IsInitialized { get; private set; }
        public bool IsVisible { get; private set; } = true;

        public MainHudViewController MainHud { get; private set; }
        public SettlementInspectorViewController SettlementInspector { get; private set; }
        public PolicyPanelViewController PolicyPanel { get; private set; }
        public CausalExplanationViewController CausalExplanation { get; private set; }
        public NotificationViewController Notifications { get; private set; }
        public ObjectiveTrackerViewController ObjectiveTracker { get; private set; }
        public DecisionQueueViewController DecisionQueue { get; private set; }
        public CampaignEndViewController CampaignEnd { get; private set; }
        public ScenarioSelectionViewController ScenarioSelection { get; private set; }
        public TutorialViewController Tutorial { get; private set; }
        public SaveLoadViewController SaveLoad { get; private set; }
        public MainMenuViewController MainMenu { get; private set; }
        public CampaignSetupViewController CampaignSetup { get; private set; }
        public CivilizationInspectorViewController CivilizationInspector { get; private set; }
        public SettingsViewController Settings { get; private set; }
        public object AudioBridge { get; set; } // accepts AudioRuntimeBridge; kept loose to avoid hard compile coupling.
        public MobileGameUI MobileUI { get; private set; }

        public bool ShowAgriculturalInspector;
        public bool ShowConstructionInspector;
        public bool ShowTradeModal;
        public bool ShowGlossaryModal;
        public bool ShowCivilizationInspector;
        public uint InspectedParcelId = 1;
        public uint InspectedProjectId = 1;

        private CivilizationPresentationRoot _presentation;
        private RuntimeTimeController _timeController;
        private string _statusToastMessage = "";
        private float _statusToastTimer;

        // Design tokens / helpers kept for compatibility with existing code/tests that may reference them.
        public static readonly Color ColorCardBg = new Color(0.07f, 0.09f, 0.12f, 0.94f);
        public static readonly Color ColorCardBgSoft = new Color(0.10f, 0.12f, 0.16f, 0.90f);
        public static readonly Color ColorCardBorder = new Color(0.78f, 0.64f, 0.28f, 0.70f);
        public static readonly Color ColorCardHeader = new Color(0.16f, 0.13f, 0.09f, 0.96f);
        public static readonly Color ColorTextPrimary = new Color(0.96f, 0.94f, 0.90f, 1f);
        public static readonly Color ColorTextGold = new Color(0.96f, 0.84f, 0.42f, 1f);
        public static readonly Color ColorTextMuted = new Color(0.72f, 0.76f, 0.80f, 1f);
        public static readonly Color ColorBtnPrimaryBg = new Color(0.62f, 0.46f, 0.16f, 0.96f);
        public static readonly Color ColorBtnPrimaryBorder = new Color(0.95f, 0.82f, 0.38f, 0.95f);
        public static readonly Color ColorBtnSecondaryBg = new Color(0.14f, 0.18f, 0.23f, 0.92f);
        public static readonly Color ColorBtnSecondaryBorder = new Color(0.40f, 0.47f, 0.55f, 0.85f);
        public static readonly Color ColorBtnActiveBg = new Color(0.12f, 0.31f, 0.20f, 0.95f);
        public static readonly Color ColorBtnActiveBorder = new Color(0.42f, 0.82f, 0.52f, 0.95f);
        public static readonly Color ColorBtnCloseBg = new Color(0.30f, 0.12f, 0.12f, 0.92f);
        public static readonly Color ColorBtnCloseBorder = new Color(0.78f, 0.30f, 0.30f, 0.90f);

        public void Initialize(CivilizationPresentationRoot presentation, RuntimeTimeController timeController)
        {
            Instance = this;
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _timeController = timeController ?? throw new ArgumentNullException(nameof(timeController));

            MainHud = GetOrAdd<MainHudViewController>(); MainHud.Initialize(_presentation, _timeController);
            SettlementInspector = GetOrAdd<SettlementInspectorViewController>(); SettlementInspector.Initialize(_presentation);
            PolicyPanel = GetOrAdd<PolicyPanelViewController>(); PolicyPanel.Initialize(_presentation);
            CausalExplanation = GetOrAdd<CausalExplanationViewController>(); CausalExplanation.Initialize(_presentation);
            Notifications = GetOrAdd<NotificationViewController>(); Notifications.Initialize(_presentation);
            ObjectiveTracker = GetOrAdd<ObjectiveTrackerViewController>(); ObjectiveTracker.Initialize(_presentation);
            DecisionQueue = GetOrAdd<DecisionQueueViewController>(); DecisionQueue.Initialize(_presentation);
            CampaignEnd = GetOrAdd<CampaignEndViewController>(); CampaignEnd.Initialize(_presentation);
            ScenarioSelection = GetOrAdd<ScenarioSelectionViewController>(); ScenarioSelection.Initialize(_presentation);
            Tutorial = GetOrAdd<TutorialViewController>(); Tutorial.Initialize(_presentation);
            SaveLoad = GetOrAdd<SaveLoadViewController>(); SaveLoad.Initialize(_presentation);
            MainMenu = GetOrAdd<MainMenuViewController>(); MainMenu.Initialize(_presentation);
            CampaignSetup = GetOrAdd<CampaignSetupViewController>(); CampaignSetup.Initialize(_presentation);
            CivilizationInspector = GetOrAdd<CivilizationInspectorViewController>(); CivilizationInspector.Initialize(_presentation);
            Settings = GetOrAdd<SettingsViewController>();

            _presentation.Selection.OnSelectionChanged += HandleSelectionChanged;
            _presentation.Notifications.OnNotificationPushed += HandleNotificationPushed;
            MobileUI = GetOrAdd<MobileGameUI>(); MobileUI.Initialize(_presentation, this, _timeController);
            IsInitialized = true;
        }

        private T GetOrAdd<T>() where T : Component => GetComponent<T>() ?? gameObject.AddComponent<T>();

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            IsInitialized = false;
            if (_presentation != null)
            {
                if (_presentation.Selection != null)
                    _presentation.Selection.OnSelectionChanged -= HandleSelectionChanged;
                if (_presentation.Notifications != null)
                    _presentation.Notifications.OnNotificationPushed -= HandleNotificationPushed;
            }
            _presentation = null;
            _timeController = null;
        }

        private void HandleNotificationPushed(GameNotification notification)
        {
            if (notification == null) return;
            if (notification.Severity == NotificationSeverity.Critical)
            {
                PlayUiCue(UiAudioCue.Warning);
                if (Settings != null && Settings.AutoPauseOnCrisis && _timeController != null && !_timeController.IsPaused)
                {
                    _timeController.Pause();
                    MobileUI?.ShowCrisisAutoPauseToast(notification.Title);
                }
            }
        }

        public void PlayUiCue(UiAudioCue cue)
        {
            if (AudioBridge is AudioRuntimeBridge audio)
                audio.PlayUiSound(cue);
        }

        public void TriggerDomainPhysicalFeedback(SelectionEntityType domain, uint entityId)
        {
            var rt = GetComponent<CivilizationRuntimeRoot>();
            var fb = rt?.LivingWorldBridge?.PhysicalFeedback;
            var vfx = rt?.LivingWorldBridge?.VFX;
            Vector3 worldPos = GetSelectionWorldPosition(domain, entityId > 0 ? entityId : 1);

            if (fb != null)
            {
                switch (domain)
                {
                    case SelectionEntityType.MonumentProject:
                        fb.PlayConstructionDebris(worldPos);
                        break;
                    case SelectionEntityType.AgriculturalRegion:
                        fb.PlayHarvestShower(worldPos);
                        break;
                    case SelectionEntityType.TradeRoute:
                        fb.PlayWaterSplash(worldPos);
                        break;
                    default:
                        fb.PlayDustBurst(worldPos, 5, 1.0f);
                        break;
                }
            }

            vfx?.ShowSelectionRing(worldPos, domain == SelectionEntityType.Settlement ? 18f : 13f);
        }

        public void ShowDomainPlacementPreview(SelectionEntityType domain, uint entityId, bool visible)
        {
            var preview = GetComponent<CivilizationRuntimeRoot>()?.LivingWorldBridge?.PlacementPreview;
            if (preview == null) return;
            if (!visible)
            {
                preview.HidePreview();
                return;
            }
            Vector3 worldPos = GetSelectionWorldPosition(domain, entityId > 0 ? entityId : 1);
            float radius = domain == SelectionEntityType.MonumentProject ? 10.5f : 7.5f;
            preview.ShowPreview(worldPos, radius);
        }

        public void PlayActionPulseAt(Vector3 worldPos, float baseRadius = 9f)
        {
            var rt = GetComponent<CivilizationRuntimeRoot>();
            rt?.LivingWorldBridge?.VFX?.PlayActionPulse(worldPos, baseRadius);
        }

        public Vector3 GetSelectionWorldPosition(SelectionEntityType type, uint id)
        {
            var world = _presentation?.AuthoritativeWorld;
            switch (type)
            {
                case SelectionEntityType.Settlement:
                {
                    Vector2 p = NileGeography.GetSettlementWorldPosition(id > 0 ? id : 1);
                    return new Vector3(p.x, NileGeography.SampleGroundHeight(p.x, p.y), p.y);
                }
                case SelectionEntityType.AgriculturalRegion:
                {
                    int slot = 0;
                    if (world != null)
                    {
                        for (int i = 0; i < world.Parcels.Count; i++)
                        {
                            if (world.Parcels[i].ParcelId == id) { slot = i; break; }
                        }
                    }
                    Vector2 p = NileGeography.GetFarmPlotPosition(slot);
                    return new Vector3(p.x, NileGeography.SampleGroundHeight(p.x, p.y), p.y);
                }
                case SelectionEntityType.MonumentProject:
                {
                    uint settlementId = 1;
                    if (world?.Monuments != null)
                    {
                        for (int i = 0; i < world.Monuments.Projects.Count; i++)
                        {
                            if (world.Monuments.Projects[i].ProjectId == id) { settlementId = world.Monuments.Projects[i].SettlementId; break; }
                        }
                    }
                    MapPoint2D basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(settlementId);
                    Vector2 p = NileGeography.GetMonumentWorldPosition(basePos, id > 0 ? id : 1);
                    return new Vector3(p.x, NileGeography.SampleGroundHeight(p.x, p.y), p.y);
                }
                case SelectionEntityType.MilitaryFormation:
                {
                    uint settlementId = 1;
                    if (world?.Formations != null)
                    {
                        for (int i = 0; i < world.Formations.Count; i++)
                        {
                            if (world.Formations[i].FormationId == id) { settlementId = world.Formations[i].SettlementId; break; }
                        }
                    }
                    MapPoint2D fBase = MapCoordinateConverter.GetHistoricalSettlementPosition(settlementId);
                    float fx = fBase.X + 28f;
                    float fz = fBase.Y + 38f;
                    if (NileGeography.IsInRiverChannel(fx, fz, 12f))
                        fx = NileGeography.GetRiverCenterX(fz) + NileGeography.GetRiverHalfWidth(fz) + 26f;
                    return new Vector3(fx, NileGeography.SampleGroundHeight(fx, fz), fz);
                }
                case SelectionEntityType.TradeRoute:
                {
                    float qx = NileGeography.GetRiverCenterX(0f) + NileGeography.GetRiverHalfWidth(0f) + 0.5f;
                    return new Vector3(qx, 0.2f, 0f);
                }
                case SelectionEntityType.ResourceSite:
                {
                    if (id == 9001) return new Vector3(NileGeography.FayumCenter.x, NileGeography.SampleGroundHeight(NileGeography.FayumCenter.x, NileGeography.FayumCenter.y), NileGeography.FayumCenter.y);
                    if (id == 9002) return new Vector3(NileGeography.MemphisCenter.x, NileGeography.SampleGroundHeight(NileGeography.MemphisCenter.x, NileGeography.MemphisCenter.y), NileGeography.MemphisCenter.y);
                    Vector2 rp = NileGeography.GetSettlementWorldPosition(_presentation?.Selection?.SelectedSecondaryId > 0 ? _presentation.Selection.SelectedSecondaryId : 4);
                    return new Vector3(rp.x, NileGeography.SampleGroundHeight(rp.x, rp.y), rp.y);
                }
                case SelectionEntityType.Building:
                case SelectionEntityType.Infrastructure:
                case SelectionEntityType.CitizenWorker:
                case SelectionEntityType.LivestockAnimal:
                {
                    if (_presentation?.Selection != null && _presentation.Selection.HasWorldPoint)
                    {
                        float wx = _presentation.Selection.SelectedWorldX;
                        float wz = _presentation.Selection.SelectedWorldZ;
                        return new Vector3(wx, NileGeography.SampleGroundHeight(wx, wz), wz);
                    }
                    uint sid = _presentation?.Selection?.SelectedSecondaryId ?? 1;
                    if (sid == 0 || sid > 4) sid = 1;
                    Vector2 bp = NileGeography.GetSettlementWorldPosition(sid);
                    return new Vector3(bp.x, NileGeography.SampleGroundHeight(bp.x, bp.y), bp.y);
                }
                default:
                    return Vector3.zero;
            }
        }

        public LivingWorldRuntimeBridge LivingWorldBridge => GetComponent<CivilizationRuntimeRoot>()?.LivingWorldBridge;

        private void HandleSelectionChanged(SelectionEntityType type, uint id)
        {
            if (_presentation == null) return;
            var rt = GetComponent<CivilizationRuntimeRoot>();
            var vfx = rt?.LivingWorldBridge?.VFX;

            if (type == SelectionEntityType.None || id == 0)
            {
                vfx?.HideSelectionRing();
                return;
            }

            uint secId = _presentation.Selection?.SelectedSecondaryId ?? 0;
            string catTag = _presentation.Selection?.SelectedCategoryTag ?? string.Empty;
            Vector3 worldPos = GetSelectionWorldPosition(type, id);
            float radius = type == SelectionEntityType.Settlement || type == SelectionEntityType.ResourceSite ? 18f
                : (type == SelectionEntityType.MonumentProject || type == SelectionEntityType.Building ? 11.5f
                : (type == SelectionEntityType.CitizenWorker || type == SelectionEntityType.LivestockAnimal ? 3.8f : 10f));
            Transform tracked = rt?.InteractionController?.LastSelectedTransform;
            vfx?.ShowSelectionRing(worldPos, radius, tracked);
            PlayUiCue(UiAudioCue.Select);

            switch (type)
            {
                case SelectionEntityType.Settlement:
                    CloseAllFloatingModals(SettlementInspector);
                    SettlementInspector?.Show(id);
                    break;
                case SelectionEntityType.AgriculturalRegion:
                    CloseAllFloatingModals("AgriculturalInspector");
                    ShowAgriculturalInspector = true; InspectedParcelId = id > 0 ? id : 1;
                    break;
                case SelectionEntityType.MonumentProject:
                    CloseAllFloatingModals("ConstructionInspector");
                    ShowConstructionInspector = true; InspectedProjectId = id > 0 ? id : 1;
                    break;
                case SelectionEntityType.TradeRoute:
                case SelectionEntityType.Fleet:
                    CloseAllFloatingModals("TradeModal");
                    ShowTradeModal = true;
                    break;
                default:
                    CloseAllFloatingModals();
                    break;
            }

            // Route every 3D entity selection cleanly to the Universal Contextual World Inspector
            MobileUI?.ShowEntityInspector(type, id, secId, catTag);
        }

        public void Update()
        {
            if (MobileUI != null && MobileUI.IsLanguageSelectionVisible) return;
            if (IsInitialized && _presentation != null) MainHud?.Refresh();
            if (_statusToastTimer > 0f)
            {
                _statusToastTimer -= UnityEngine.Time.deltaTime;
                if (_statusToastTimer <= 0f) _statusToastMessage = "";
            }
        }

        public bool IsAnyModalOpen =>
            (SettlementInspector != null && SettlementInspector.IsVisible) ||
            ShowAgriculturalInspector || ShowConstructionInspector || ShowTradeModal ||
            (PolicyPanel != null && PolicyPanel.IsVisible) ||
            (CausalExplanation != null && CausalExplanation.IsVisible) ||
            (CivilizationInspector != null && CivilizationInspector.IsVisible) ||
            (DecisionQueue != null && DecisionQueue.IsVisible) ||
            (MainMenu != null && MainMenu.IsVisible) ||
            (CampaignEnd != null && CampaignEnd.IsVisible) ||
            ShowGlossaryModal;

        public bool IsPointerOverUI(Vector2 screenPosition)
        {
            if (this == null || !IsInitialized || gameObject == null || !gameObject.activeInHierarchy || !enabled) return false;
            if (MobileUI != null && MobileUI.gameObject != null && MobileUI.gameObject.activeInHierarchy && MobileUI.enabled)
                return MobileUI.IsScreenPointOverUI(screenPosition);
            return IsAnyModalOpen;
        }

        public void CloseAllFloatingModals(object except = null)
        {
            if (except is not SettlementInspectorViewController) SettlementInspector?.Hide();
            if (except is not PolicyPanelViewController) PolicyPanel?.Hide();
            if (except is not CausalExplanationViewController) CausalExplanation?.Hide();
            if (except is not CivilizationInspectorViewController) CivilizationInspector?.Hide();
            if (except as object != (object)"AgriculturalInspector")
            {
                ShowAgriculturalInspector = false;
                if (except == null) MobileUI?.HideFarmland();
            }
            if (except as object != (object)"ConstructionInspector") ShowConstructionInspector = false;
            if (except as object != (object)"TradeModal") ShowTradeModal = false;
            if (except as object != (object)"Glossary") ShowGlossaryModal = false;
        }

        public void ShowStatusToast(string message, float duration = 3.5f)
        {
            _statusToastMessage = message ?? "";
            _statusToastTimer = duration;
            MobileUI?.ShowToast(_statusToastMessage, duration);
        }

        public void TogglePolicyPanel()
        {
            if (PolicyPanel == null) return;
            if (PolicyPanel.IsVisible) PolicyPanel.Hide();
            else { CloseAllFloatingModals(PolicyPanel); PolicyPanel.Show(); }
        }

        public void ToggleCivilizationInspector()
        {
            if (CivilizationInspector == null) return;
            if (CivilizationInspector.IsVisible) CivilizationInspector.Hide();
            else { CloseAllFloatingModals(CivilizationInspector); CivilizationInspector.Show(); }
            ShowCivilizationInspector = CivilizationInspector.IsVisible;
        }

        public void ToggleCausalExplanation(uint eventId = 0)
        {
            if (CausalExplanation == null) return;
            if (CausalExplanation.IsVisible) CausalExplanation.Hide();
            else { CloseAllFloatingModals(CausalExplanation); CausalExplanation.Show(eventId); }
        }

        public bool ShowRulerBriefingModal { get; private set; } = false;

        public void OpenRulerBriefingModal() { /* legacy compatibility; mobile flow handles onboarding */ }

        public void OnGUI()
        {
            if (!IsInitialized || MainHud == null) return;
            if (MobileUI != null && MobileUI.enabled && MobileUI.HudActive) return;
            if (DecisionQueue != null && DecisionQueue.IsVisible)
            {
                CloseAllFloatingModals(DecisionQueue);
            }
            if (!string.IsNullOrEmpty(_statusToastMessage) && _statusToastTimer > 0f)
            {
                var r = new Rect((Screen.width - 500) / 2f, 20, 500, 48);
                GUI.Box(r, _statusToastMessage);
            }
        }
    }
}
