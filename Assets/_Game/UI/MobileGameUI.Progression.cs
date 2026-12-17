using System;
using System.Collections.Generic;
using Game.Presentation.Audio;
using Game.Presentation.Commands;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UnityRuntime;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Simulation.Progression;
using Game.Simulation.World;
using Game.UI.Cards;
using Game.UI.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Guided Chronicle UI extension for MobileGameUI:
    /// - Start Gate Play Mode (Guided Chronicle vs Sandbox) & Difficulty (Relaxed / Standard / Challenging)
    /// - Collapsible Active Task & Economic Health HUD Widget
    /// - Non-blocking Task / Chapter / Unlock Celebration Banner
    /// - Progressive Feature Discovery gating across Bottom Nav & Map Overlays
    /// - Chronicle Path of Civilization cards & Royal Relief dispatch
    /// </summary>
    public sealed partial class MobileGameUI
    {
        private GamePlayMode _pendingPlayMode = GamePlayMode.GuidedChronicle;
        private GameDifficultyMode _pendingDifficulty = GameDifficultyMode.Standard;
        private bool _worldStartedFromGate;

        // Start Gate Mode & Difficulty controls
        private Button _langModeGuidedBtn;
        private Button _langModeSandboxBtn;
        private Button _langDiffRelaxedBtn;
        private Button _langDiffStandardBtn;
        private Button _langDiffChallengingBtn;
        private Text _langModeHintText;

        // Persistent Collapsible Active Task HUD Widget
        private GameObject _taskWidgetRoot;
        private RectTransform _taskWidgetRect;
        private GameObject _taskWidgetBody;
        private bool _taskWidgetCollapsed;
        private RectTransform _taskWidgetHeaderRect;
        private Text _taskWidgetHeaderText;
        private Text _taskWidgetBodyText;
        private Text _taskWidgetProgressText;
        private RectTransform _taskWidgetToggleRect;
        private Button _taskWidgetToggleBtn;
        private RectTransform _taskWidgetFocusRect;
        private Button _taskWidgetFocusBtn;
        private RectTransform _taskWidgetReliefRect;
        private Button _taskWidgetReliefBtn;

        // Non-blocking Celebration Banner
        private GameObject _celBannerRoot;
        private RectTransform _celBannerRect;
        private RectTransform _celBannerTitleRect;
        private Text _celBannerTitle;
        private RectTransform _celBannerBodyRect;
        private Text _celBannerBody;
        private RectTransform _celBannerDismissRect;
        private Button _celBannerDismissBtn;
        private float _celBannerTimer;

        private bool IsFeatureOpen(FeatureUnlockId feature)
        {
            var prog = _presentation?.AuthoritativeWorld?.Progression;
            return prog == null || prog.IsFeatureUnlocked(feature);
        }

        private void BuildStartGateModeAndDifficulty(Transform cardGo)
        {
            var cardRt = cardGo.GetComponent<RectTransform>();
            if (cardRt != null) cardRt.sizeDelta = new Vector2(920f, 680f);

            // Reposition Title, Subtitle & Language Buttons cleanly to fit Mode & Difficulty rows
            if (_langTitleText != null)
            {
                var rt = _langTitleText.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, -44f);
            }
            if (_langSubtitleText != null)
            {
                var rt = _langSubtitleText.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, -100f);
                rt.sizeDelta = new Vector2(820f, 52f);
            }
            if (_langEnBtn != null)
            {
                var rt = _langEnBtn.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(-188f, 126f);
                rt.sizeDelta = new Vector2(340f, 76f);
            }
            if (_langArBtn != null)
            {
                var rt = _langArBtn.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(188f, 126f);
                rt.sizeDelta = new Vector2(340f, 76f);
            }

            _langModeGuidedBtn = CreateStyledButton(cardGo, "BtnModeGuided", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-190f, 22f), new Vector2(360f, 64f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 20,
                () => { _pendingPlayMode = GamePlayMode.GuidedChronicle; RefreshLanguageOverlayTexts(); });

            _langModeSandboxBtn = CreateStyledButton(cardGo, "BtnModeSandbox", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(190f, 22f), new Vector2(360f, 64f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 20,
                () => { _pendingPlayMode = GamePlayMode.Sandbox; RefreshLanguageOverlayTexts(); });

            _langDiffRelaxedBtn = CreateStyledButton(cardGo, "BtnDiffRelaxed", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-248f, -66f), new Vector2(228f, 56f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18,
                () => { _pendingDifficulty = GameDifficultyMode.Relaxed; RefreshLanguageOverlayTexts(); });

            _langDiffStandardBtn = CreateStyledButton(cardGo, "BtnDiffStandard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -66f), new Vector2(228f, 56f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18,
                () => { _pendingDifficulty = GameDifficultyMode.Standard; RefreshLanguageOverlayTexts(); });

            _langDiffChallengingBtn = CreateStyledButton(cardGo, "BtnDiffChallenging", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(248f, -66f), new Vector2(228f, 56f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18,
                () => { _pendingDifficulty = GameDifficultyMode.Challenging; RefreshLanguageOverlayTexts(); });

            _langModeHintText = CreateText(cardGo, "ModeHint", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -138f), new Vector2(820f, 56f), 17, FontStyle.Normal, new Color(0.28f, 0.19f, 0.11f, 1f), TextAnchor.MiddleCenter);

            if (_langConfirmBtn != null)
            {
                var rt = _langConfirmBtn.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 58f);
                rt.sizeDelta = new Vector2(480f, 76f);
            }
        }

        private void RefreshStartGateModeTexts()
        {
            SetLabel(_langModeGuidedBtn, L("prog.mode.guided_rec", "Guided Chronicle (Recommended)", 34), TextAnchor.MiddleCenter);
            SetLabel(_langModeSandboxBtn, L("prog.mode.sandbox", "Sandbox Mode", 26), TextAnchor.MiddleCenter);
            SetLabel(_langDiffRelaxedBtn, L("prog.diff.relaxed", "Relaxed", 18), TextAnchor.MiddleCenter);
            SetLabel(_langDiffStandardBtn, L("prog.diff.standard", "Standard", 18), TextAnchor.MiddleCenter);
            SetLabel(_langDiffChallengingBtn, L("prog.diff.challenging", "Challenging", 18), TextAnchor.MiddleCenter);

            HighlightStartGatePill(_langModeGuidedBtn, _pendingPlayMode == GamePlayMode.GuidedChronicle);
            HighlightStartGatePill(_langModeSandboxBtn, _pendingPlayMode == GamePlayMode.Sandbox);
            HighlightStartGatePill(_langDiffRelaxedBtn, _pendingDifficulty == GameDifficultyMode.Relaxed);
            HighlightStartGatePill(_langDiffStandardBtn, _pendingDifficulty == GameDifficultyMode.Standard);
            HighlightStartGatePill(_langDiffChallengingBtn, _pendingDifficulty == GameDifficultyMode.Challenging);

            string hint = _pendingPlayMode == GamePlayMode.GuidedChronicle
                ? L("prog.mode.guided_hint", "Begin as a modest Nile village and gradually unlock farming, crafts, trade, and diplomacy across 12 chapters.", 96)
                : L("prog.mode.sandbox_hint", "Open bronze kingdom with all civic, trade, diplomatic, and military systems unlocked immediately.", 96);
            SetLabel(_langModeHintText, hint, TextAnchor.MiddleCenter);
        }

        private void HighlightStartGatePill(Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            var txt = btn.GetComponentInChildren<Text>();
            if (img != null) img.color = active ? GoldAccent : ParchmentFill;
            if (txt != null) txt.color = InkDark;
        }

        private void ApplySelectedStartModeOnEnterKingdom()
        {
            var world = _presentation?.AuthoritativeWorld;
            bool freshSession = world == null || (world.Clock.TotalDaysElapsed == 0 && !_worldStartedFromGate);
            if (!freshSession) return;

            _worldStartedFromGate = true;
            // Avoid redundant full world teardown/rebuild when Sandbox is chosen on an already-booted fresh Default world
            if (_pendingPlayMode == GamePlayMode.Sandbox && world != null && world.Progression != null && !world.Progression.IsGuidedChronicle)
            {
                world.Progression.Configure(GamePlayMode.Sandbox, _pendingDifficulty, _presentation.PlayerKingdomId);
                ApplyProgressiveVisibility();
                RefreshProgressionHudWidget();
                return;
            }

            var rt = _legacy?.GetComponent<CivilizationRuntimeRoot>();
            if (rt != null)
            {
                rt.StartCampaignMode(_pendingPlayMode, _pendingDifficulty);
            }
            else if (_presentation != null && _pendingPlayMode == GamePlayMode.GuidedChronicle)
            {
                var guidedWorld = BronzeAgeNileScenario.CreateGuidedChronicle(BronzeAgeNileScenario.DefaultSeed, _pendingDifficulty);
                Game.Content.BronzeAgeNileContent.LoadIntoWorld(guidedWorld);
                _presentation.RestoreLoadedWorld(guidedWorld);
                HandleWorldRestored();
            }

            ApplyProgressiveVisibility();
            RefreshProgressionHudWidget();
        }

        private void BuildGuidedTaskWidget(Transform parent)
        {
            _taskWidgetRoot = CreatePanel(parent, "GuidedTaskWidget", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(236f, -264f), new Vector2(438f, 178f),
                _catalog != null ? _catalog.uiPanelBeige : null, ParchmentFill);
            _taskWidgetRect = _taskWidgetRoot.GetComponent<RectTransform>();

            _taskWidgetHeaderText = CreateText(_taskWidgetRoot.transform, "TaskWidgetHeader", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-24f, -24f), new Vector2(362f, 32f), 17, FontStyle.Bold, BronzeAgeTheme.GoldInk, TextAnchor.MiddleLeft);
            _taskWidgetHeaderText.resizeTextForBestFit = true;
            _taskWidgetHeaderText.resizeTextMinSize = 12;
            _taskWidgetHeaderText.resizeTextMaxSize = 17;
            _taskWidgetHeaderRect = _taskWidgetHeaderText.GetComponent<RectTransform>();

            _taskWidgetToggleBtn = CreateStyledButton(_taskWidgetRoot.transform, "BtnToggleTaskWidget", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-26f, -24f), new Vector2(42f, 34f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 16, ToggleTaskWidgetCollapsed);
            _taskWidgetToggleRect = _taskWidgetToggleBtn.GetComponent<RectTransform>();

            _taskWidgetBody = CreateContainer(_taskWidgetRoot.transform, "TaskWidgetBody", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _taskWidgetBodyText = CreateText(_taskWidgetBody.transform, "TaskWidgetBodyText", new Vector2(0.5f, 0.56f), new Vector2(0.5f, 0.56f),
                new Vector2(0f, 4f), new Vector2(406f, 58f), 16, FontStyle.Bold, InkDark, TextAnchor.MiddleLeft);
            _taskWidgetBodyText.resizeTextForBestFit = true;
            _taskWidgetBodyText.resizeTextMinSize = 13;
            _taskWidgetBodyText.resizeTextMaxSize = 16;

            _taskWidgetProgressText = CreateText(_taskWidgetBody.transform, "TaskWidgetProgText", new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f),
                new Vector2(0f, 0f), new Vector2(406f, 26f), 14, FontStyle.Normal, new Color(0.32f, 0.22f, 0.12f, 1f), TextAnchor.MiddleLeft);

            _taskWidgetFocusBtn = CreateStyledButton(_taskWidgetBody.transform, "BtnTaskFocus", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(114f, 26f), new Vector2(204f, 40f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 16, ExecuteActiveTaskAction);
            _taskWidgetFocusRect = _taskWidgetFocusBtn.GetComponent<RectTransform>();

            _taskWidgetReliefBtn = CreateStyledButton(_taskWidgetBody.transform, "BtnTaskRelief", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-108f, 26f), new Vector2(188f, 40f),
                _catalog != null ? _catalog.uiButtonBlue : null, BronzeFill, InkLight, 15, ExecuteRequestRoyalRelief);
            _taskWidgetReliefRect = _taskWidgetReliefBtn.GetComponent<RectTransform>();

            _taskWidgetRoot.SetActive(false);
        }

        private void BuildCelebrationBanner(Transform parent)
        {
            // Positioned strictly below ToastBox (-162..-224) so simultaneous toasts never cover the banner
            _celBannerRoot = CreatePanel(parent, "ProgressionCelebrationBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -296f), new Vector2(720f, 112f),
                _catalog != null ? _catalog.uiPanelBeige : null, ParchmentFill);
            _celBannerRect = _celBannerRoot.GetComponent<RectTransform>();

            _celBannerTitle = CreateText(_celBannerRoot.transform, "CelTitle", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-28f, -26f), new Vector2(616f, 36f), 20, FontStyle.Bold, BronzeAgeTheme.SuccessInk, TextAnchor.MiddleCenter);
            _celBannerTitleRect = _celBannerTitle.GetComponent<RectTransform>();

            _celBannerBody = CreateText(_celBannerRoot.transform, "CelBody", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-28f, 34f), new Vector2(616f, 52f), 16, FontStyle.Normal, InkDark, TextAnchor.MiddleCenter);
            _celBannerBodyRect = _celBannerBody.GetComponent<RectTransform>();

            _celBannerDismissBtn = CreateStyledButton(_celBannerRoot.transform, "CelDismiss", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-34f, 0f), new Vector2(52f, 52f),
                _catalog != null ? _catalog.uiButtonSquareBrown : null, BronzeFill, InkLight, 18, DismissCelebrationBanner);
            _celBannerDismissRect = _celBannerDismissBtn.GetComponent<RectTransform>();
            var xTxt = _celBannerDismissBtn.GetComponentInChildren<Text>();
            if (xTxt != null) xTxt.text = "X";

            _celBannerRoot.SetActive(false);
        }

        private void DismissCelebrationBanner()
        {
            _celBannerTimer = 0f;
            if (_celBannerRoot != null) _celBannerRoot.SetActive(false);
            TryShowNextQueuedCelebration();
        }

        private void TryShowNextQueuedCelebration()
        {
            if (_celBannerTimer > 0f || (_celBannerRoot != null && _celBannerRoot.activeSelf)) return;
            var prog = _presentation?.AuthoritativeWorld?.Progression;
            if (prog != null && prog.TryDequeueNotification(out var note))
            {
                ShowProgressionCelebration(note);
                ApplyProgressiveVisibility();
                _drawerDirty = true;
            }
        }

        private void ToggleTaskWidgetCollapsed()
        {
            _taskWidgetCollapsed = !_taskWidgetCollapsed;
            ApplyTaskWidgetLayout();
            RefreshProgressionHudWidget();
        }

        private void ApplyTaskWidgetLayout()
        {
            bool rtl = LocalizationManager.Instance.IsRTL;
            GetSafeAreaCanvasInsets(out float safeL, out float safeR, out float safeT, out _, out _, out _);
            float sideInset = rtl ? safeR : safeL;
            if (_taskWidgetRect != null)
            {
                _taskWidgetRect.anchorMin = rtl ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                _taskWidgetRect.anchorMax = rtl ? new Vector2(1f, 1f) : new Vector2(0f, 1f);
                _taskWidgetRect.sizeDelta = _taskWidgetCollapsed ? new Vector2(260f, 52f) : new Vector2(438f, 178f);
                float xOff = _taskWidgetCollapsed ? (148f + sideInset) : (236f + sideInset);
                float yOff = (_taskWidgetCollapsed ? -200f : -264f) - safeT;
                _taskWidgetRect.anchoredPosition = new Vector2(rtl ? -xOff : xOff, yOff);
            }
            if (_taskWidgetHeaderRect != null)
            {
                float headerW = _taskWidgetCollapsed ? 186f : 362f;
                float headerX = rtl ? 24f : -24f;
                _taskWidgetHeaderRect.sizeDelta = new Vector2(headerW, 32f);
                _taskWidgetHeaderRect.anchoredPosition = new Vector2(headerX, -24f);
            }
            if (_taskWidgetToggleRect != null)
            {
                _taskWidgetToggleRect.anchorMin = rtl ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
                _taskWidgetToggleRect.anchorMax = rtl ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
                _taskWidgetToggleRect.anchoredPosition = new Vector2(rtl ? 26f : -26f, -24f);
            }
            if (_taskWidgetFocusRect != null)
            {
                _taskWidgetFocusRect.anchorMin = rtl ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                _taskWidgetFocusRect.anchorMax = rtl ? new Vector2(1f, 0f) : new Vector2(0f, 0f);
                _taskWidgetFocusRect.anchoredPosition = new Vector2(rtl ? -114f : 114f, 26f);
            }
            if (_taskWidgetReliefRect != null)
            {
                _taskWidgetReliefRect.anchorMin = rtl ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
                _taskWidgetReliefRect.anchorMax = rtl ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
                _taskWidgetReliefRect.anchoredPosition = new Vector2(rtl ? 108f : -108f, 26f);
            }
            if (_taskWidgetBody != null) _taskWidgetBody.SetActive(!_taskWidgetCollapsed);
            SetLabel(_taskWidgetToggleBtn, _taskWidgetCollapsed ? "+" : "-", TextAnchor.MiddleCenter);
        }

        private void ApplyCelebrationBannerLayout()
        {
            bool rtl = LocalizationManager.Instance.IsRTL;
            GetSafeAreaCanvasInsets(out _, out _, out float safeT, out _, out _, out _);
            if (_celBannerRect != null)
            {
                _celBannerRect.anchoredPosition = new Vector2(0f, -296f - safeT);
            }
            if (_celBannerDismissRect != null)
            {
                _celBannerDismissRect.anchorMin = rtl ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                _celBannerDismissRect.anchorMax = rtl ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
                _celBannerDismissRect.anchoredPosition = new Vector2(rtl ? 34f : -34f, 0f);
            }
            if (_celBannerTitleRect != null)
            {
                _celBannerTitleRect.anchoredPosition = new Vector2(rtl ? 28f : -28f, -26f);
            }
            if (_celBannerBodyRect != null)
            {
                _celBannerBodyRect.anchoredPosition = new Vector2(rtl ? 28f : -28f, 34f);
            }
        }

        private void ApplyProgressiveVisibility()
        {
            var world = _presentation?.AuthoritativeWorld;
            var prog = world?.Progression;
            bool rtl = LocalizationManager.Instance.IsRTL;

            // 1. Dynamically filter & evenly center unlocked BottomNavBar tabs
            int visibleCount = 0;
            for (int i = 0; i < _navItems.Count; i++)
            {
                bool unlocked = IsDrawerUnlocked(_navItems[i].tab, prog);
                if (_navItems[i].btn != null) _navItems[i].btn.gameObject.SetActive(unlocked);
                if (unlocked) visibleCount++;
            }

            if (visibleCount > 0)
            {
                float step = Mathf.Min(254f, 1480f / visibleCount);
                float startX = -((visibleCount - 1) * step) * 0.5f;
                int slot = 0;
                for (int i = 0; i < _navItems.Count; i++)
                {
                    if (_navItems[i].btn == null || !_navItems[i].btn.gameObject.activeSelf) continue;
                    int orderedSlot = rtl ? (visibleCount - 1 - slot) : slot;
                    var rt = _navItems[i].btn.GetComponent<RectTransform>();
                    if (rt != null) rt.anchoredPosition = new Vector2(startX + orderedSlot * step, 0f);
                    slot++;
                }
            }

            // 2. Map Overlays visibility (Clear & Farmland open with Ch1 Task 1; lenses open as domains unlock)
            bool anyLensOpen = prog == null || !prog.IsGuidedChronicle || prog.IsFeatureUnlocked(FeatureUnlockId.FarmlandPanel);
            if (_overlayToggleBtn != null) _overlayToggleBtn.gameObject.SetActive(anyLensOpen);
            if (!anyLensOpen && _overlayPanel != null) _overlayPanel.SetActive(false);

            for (int i = 0; i < _overlayButtons.Count; i++)
            {
                var item = _overlayButtons[i];
                bool lensOk = prog == null || !prog.IsGuidedChronicle || IsOverlayLensUnlocked(item.lens, prog);
                if (item.btn != null) item.btn.gameObject.SetActive(lensOk);
            }

            if (_activeDrawer != DrawerTab.None && _activeDrawer != DrawerTab.Settings && _activeDrawer != DrawerTab.EntityInspector)
            {
                if (!IsDrawerUnlocked(_activeDrawer, prog))
                    CloseDrawer();
            }
        }

        private static bool IsDrawerUnlocked(DrawerTab tab, GuidedProgressionState prog)
        {
            if (prog == null || !prog.IsGuidedChronicle) return true;
            return tab switch
            {
                DrawerTab.Chronicle => true,
                DrawerTab.Settings => true,
                DrawerTab.Farmland => prog.IsFeatureUnlocked(FeatureUnlockId.FarmlandPanel),
                DrawerTab.Construction => prog.IsFeatureUnlocked(FeatureUnlockId.ConstructionPanel),
                DrawerTab.Realm => prog.IsFeatureUnlocked(FeatureUnlockId.WorkforceAndHousing)
                                   || prog.IsFeatureUnlocked(FeatureUnlockId.GovernanceAndTaxation)
                                   || prog.IsFeatureUnlocked(FeatureUnlockId.EducationAndResearch),
                DrawerTab.Commerce => prog.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets)
                                      || prog.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys),
                DrawerTab.Military => prog.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense),
                _ => true
            };
        }

        private static bool IsOverlayLensUnlocked(MapLayerType lens, GuidedProgressionState prog)
        {
            if (prog == null || !prog.IsGuidedChronicle) return true;
            return lens switch
            {
                MapLayerType.None => true,
                MapLayerType.Agriculture => prog.IsFeatureUnlocked(FeatureUnlockId.FarmlandPanel),
                MapLayerType.Infrastructure => prog.IsFeatureUnlocked(FeatureUnlockId.IrrigationControls),
                MapLayerType.Population => prog.IsFeatureUnlocked(FeatureUnlockId.WorkforceAndHousing),
                MapLayerType.Projects => prog.IsFeatureUnlocked(FeatureUnlockId.ConstructionPanel),
                MapLayerType.Economy => prog.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets),
                MapLayerType.Trade => prog.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets),
                MapLayerType.Culture => prog.IsFeatureUnlocked(FeatureUnlockId.CultureAndTemples),
                MapLayerType.Diplomacy => prog.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys),
                MapLayerType.Military => prog.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense),
                _ => prog.IsFeatureUnlocked(FeatureUnlockId.StrategicOverlays)
            };
        }

        private void RefreshProgressionHudWidget()
        {
            var world = _presentation?.AuthoritativeWorld;
            var prog = world?.Progression;

            // Only dequeue next celebration when current banner has finished or been dismissed (prevents 0.45s clobber)
            TryShowNextQueuedCelebration();

            if (_taskWidgetRoot == null) return;
            if (_overlayMenuOpen || prog == null || (!prog.IsGuidedChronicle && prog.HealthSnapshot.HealthLevel < EconomicHealthLevel.Level2_GuidedRecovery))
            {
                _taskWidgetRoot.SetActive(false);
                return;
            }

            _taskWidgetRoot.SetActive(true);
            ApplyTaskWidgetLayout();

            bool rtl = LocalizationManager.Instance.IsRTL;
            TextAnchor align = rtl ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            string dayUnit = T("prog.unit.day_short", "d");

            if (prog.IsGuidedChronicle)
            {
                var ch = prog.CurrentChapterIndex >= 1 && prog.CurrentChapterIndex <= ProgressionCatalog.Chapters.Count
                    ? ProgressionCatalog.Chapters[prog.CurrentChapterIndex - 1]
                    : null;
                string chLabel = ch != null ? T(ch.TitleKey, ch.TitleFallback) : $"{T("prog.chapter", "Chapter")} {prog.CurrentChapterIndex}/12";
                SetLabel(_taskWidgetHeaderText, FormatDynamic(chLabel, _taskWidgetCollapsed ? 22 : 34), align);

                var active = prog.GetPrimaryActiveTask();
                var def = active != null ? ProgressionCatalog.FindTask(active.TaskId) : null;
                if (active != null && def != null)
                {
                    SetLabel(_taskWidgetBodyText, FormatDynamic(T(def.TitleKey, def.TitleFallback), 44), align);
                    string progLine = active.Category == ProgressionTaskCategory.Recovery
                        ? $"{T("prog.relief.urgent", "Recovery")}: {active.CurrentValue:F0}/{active.TargetValue:F0}"
                        : $"{T("prog.how_prefix", "Next")}: {T(def.HowKey, def.HowFallback)} ({active.Progress01 * 100f:F0}%)";
                    SetLabel(_taskWidgetProgressText, FormatDynamic(progLine, 54), align);

                    string btnKey = active.Status == ProgressionTaskStatus.Completed ? "prog.btn.claim" : "prog.btn.focus";
                    string btnFb = active.Status == ProgressionTaskStatus.Completed ? "Claim Reward" : "Go & Focus";
                    SetLabel(_taskWidgetFocusBtn, L(btnKey, btnFb, 18), TextAnchor.MiddleCenter);
                    if (_taskWidgetFocusBtn != null) _taskWidgetFocusBtn.gameObject.SetActive(true);
                }
                else
                {
                    SetLabel(_taskWidgetBodyText, L("prog.chronicle_done", "All 12 Chapters Crowned!", 36), align);
                    SetLabel(_taskWidgetProgressText, L("prog.chronicle_done_sub", "Enjoy free Bronze Age civilization rule.", 48), align);
                    SetLabel(_taskWidgetFocusBtn, L("ui.nav.chronicle", "Chronicle", 18), TextAnchor.MiddleCenter);
                }
            }
            else
            {
                // Sandbox with active distress banner
                SetLabel(_taskWidgetHeaderText, L("prog.health.alert_hdr", "Royal Economic Warning", 32), align);
                SetLabel(_taskWidgetBodyText, L("prog.health.alert_body", "Settlement reserves fell into acute distress.", 46), align);
                SetLabel(_taskWidgetProgressText, FormatDynamic($"{Tons(prog.HealthSnapshot.GranaryTons)} · {D(prog.HealthSnapshot.TreasuryDeben)}", 36), align);
                SetLabel(_taskWidgetFocusBtn, L("ui.nav.chronicle", "Chronicle", 18), TextAnchor.MiddleCenter);
            }

            if (_taskWidgetReliefBtn != null)
            {
                bool showRelief = prog.HealthSnapshot.HealthLevel >= EconomicHealthLevel.Level1_Warning;
                _taskWidgetReliefBtn.gameObject.SetActive(showRelief);
                if (showRelief)
                {
                    bool canClaimRelief = prog.HealthSnapshot.AssistanceAvailableNow;
                    _taskWidgetReliefBtn.interactable = canClaimRelief;
                    string rLbl = canClaimRelief
                        ? $"{T("prog.btn.relief", "Royal Relief")} ({prog.MaxReliefGrants - prog.TotalReliefGrantsUsed})"
                        : (prog.HealthSnapshot.AssistanceCooldownRemainingDays > 0
                            ? $"{T("prog.relief.cd", "Relief")}: {prog.HealthSnapshot.AssistanceCooldownRemainingDays}{dayUnit}"
                            : T("prog.relief.used", "Relief Low"));
                    SetLabel(_taskWidgetReliefBtn, FormatDynamic(rLbl, 20), TextAnchor.MiddleCenter);
                }
            }
        }

        private string LocalizedDifficultyName(GameDifficultyMode diff) => diff switch
        {
            GameDifficultyMode.Relaxed => T("prog.diff.relaxed", "Relaxed"),
            GameDifficultyMode.Challenging => T("prog.diff.challenging", "Challenging"),
            _ => T("prog.diff.standard", "Standard")
        };

        private string FormatLocalizedRewardSummary(ProgressionRewardSpec reward)
        {
            if (reward == null) return string.Empty;
            if (!LocalizationManager.Instance.IsRTL && !string.IsNullOrEmpty(reward.SummaryFallback))
                return reward.SummaryFallback;

            var parts = new List<string>(5);
            if (reward.SilverDeben > 0f) parts.Add($"+{DebenFull(reward.SilverDeben)}");
            if (reward.GrainTons > 0f) parts.Add($"+{Tons(reward.GrainTons)} {T("card.ag.wheat", "Grain")}");
            if (reward.SecondaryCommodityTons > 0f)
                parts.Add($"+{Tons(reward.SecondaryCommodityTons)} {LocalizedCommodityName(reward.SecondaryCommodity)}");
            if (reward.AddCitizens > 0)
            {
                string profLbl = reward.CitizenProfession == Game.International.Labor.ProfessionCategory.SpecialistScribeAdministrator
                    ? T("prog.reward.scribes", "Scribes")
                    : (reward.CitizenProfession == Game.International.Labor.ProfessionCategory.CraftMetallurgist
                        ? T("prog.reward.artisans", "Artisans")
                        : T("prog.reward.citizens", "Citizens"));
                parts.Add($"+{reward.AddCitizens} {profLbl}");
            }
            if (reward.ResearchProgressBoost > 0f)
                parts.Add($"+{reward.ResearchProgressBoost * 100f:F0}% {T("prog.reward.research", "Research")}");
            if (reward.LegitimacyDelta > 0f)
                parts.Add($"+{reward.LegitimacyDelta * 100f:F0}% {T("prog.reward.legitimacy", "Legitimacy")}");
            if (reward.StabilityDelta > 0f)
                parts.Add($"+{reward.StabilityDelta * 100f:F0}% {T("prog.reward.stability", "Stability")}");
            if (reward.DiscontentReduction > 0f)
                parts.Add($"-{reward.DiscontentReduction * 100f:F0}% {T("prog.reward.unrest", "Unrest")}");
            if (reward.LiteracyBoost > 0f)
                parts.Add($"+{reward.LiteracyBoost * 100f:F0}% {T("prog.reward.literacy", "Literacy")}");
            if (reward.UnlockFeature != FeatureUnlockId.None)
                parts.Add($"{T("prog.reward.unlocks", "Unlocks")}: {LocalizedFeatureName(reward.UnlockFeature)}");
            if (reward.MilestoneKey == "prog.ms.sovereign")
                parts.Add(T("prog.reward.crowned", "Sovereign Kingdom Crowned!"));

            return parts.Count > 0 ? string.Join(" · ", parts) : LocalizeSimText(reward.SummaryFallback);
        }

        private string ResolveLocalizedCelebrationBody(ProgressionNotificationRecord note)
        {
            if (note == null) return string.Empty;
            if (note.IsChapterTransition && note.ChapterIndex >= 1 && note.ChapterIndex <= ProgressionCatalog.Chapters.Count)
            {
                var ch = ProgressionCatalog.Chapters[note.ChapterIndex - 1];
                return T(ch.SubtitleKey, ch.SubtitleFallback);
            }
            if (note.IsRecoveryNotice)
            {
                return LocalizationManager.Instance.IsRTL
                    ? LocalizeSimText(string.IsNullOrEmpty(note.BodyFallback) ? T("prog.relief.banner_body", "Emergency supplies delivered.") : note.BodyFallback)
                    : (string.IsNullOrEmpty(note.BodyFallback) ? T("prog.relief.banner_body", "Emergency supplies delivered.") : note.BodyFallback);
            }
            // Match task by TitleKey to build fully localized reward summary
            if (!string.IsNullOrEmpty(note.TitleKey))
            {
                for (int i = 0; i < ProgressionCatalog.Tasks.Count; i++)
                {
                    if (ProgressionCatalog.Tasks[i].TitleKey == note.TitleKey)
                        return FormatLocalizedRewardSummary(ProgressionCatalog.Tasks[i].Reward);
                }
                for (int i = 0; i < ProgressionCatalog.RecoveryTasks.Count; i++)
                {
                    if (ProgressionCatalog.RecoveryTasks[i].TitleKey == note.TitleKey)
                        return FormatLocalizedRewardSummary(ProgressionCatalog.RecoveryTasks[i].Reward);
                }
            }
            return LocalizeSimText(note.BodyFallback ?? string.Empty);
        }

        private void ShowProgressionCelebration(ProgressionNotificationRecord note)
        {
            if (_celBannerRoot == null || note == null) return;
            ApplyCelebrationBannerLayout();
            string hdr = note.IsChapterTransition
                ? T("prog.banner.new_chapter", "New Chronicle Chapter")
                : (note.IsRecoveryNotice ? T("prog.banner.relief", "Royal Relief Delivered") : T("prog.banner.task_done", "Task Completed!"));
            string titleStr = $"{hdr}: {T(note.TitleKey, note.TitleFallback)}";
            string resolvedBody = ResolveLocalizedCelebrationBody(note);
            string unlockText = note.UnlockedFeature != FeatureUnlockId.None &&
                                (string.IsNullOrEmpty(resolvedBody) || !resolvedBody.Contains(LocalizedFeatureName(note.UnlockedFeature)))
                ? $" · {T("prog.banner.unlocked", "Unlocked")}: {LocalizedFeatureName(note.UnlockedFeature)}"
                : string.Empty;
            string bodyStr = resolvedBody + unlockText;

            SetLabel(_celBannerTitle, FormatDynamic(titleStr, 54), TextAnchor.MiddleCenter);
            SetLabel(_celBannerBody, FormatDynamic(bodyStr, 86), TextAnchor.MiddleCenter);
            _celBannerRoot.SetActive(true);
            _celBannerTimer = 5.5f;
            _legacy?.PlayUiCue(UiAudioCue.Confirm);
            BronzeAgeTheme.TriggerHaptic(true);
        }

        private void ExecuteActiveTaskAction()
        {
            var world = _presentation?.AuthoritativeWorld;
            var prog = world?.Progression;
            if (prog == null) { _chronShowGoals = true; OpenDrawer(DrawerTab.Chronicle); return; }

            var active = prog.GetPrimaryActiveTask();
            if (active == null) { _chronShowGoals = true; OpenDrawer(DrawerTab.Chronicle); return; }

            if (active.Status == ProgressionTaskStatus.Completed)
            {
                var claimCmd = new ClaimProgressionTaskRewardCommand(++_cmdSeq, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, active.TaskId);
                TryExecuteCommand(claimCmd, Vector3.zero, "prog.toast.claimed", "Task reward claimed!");
                ApplyProgressiveVisibility();
                RefreshProgressionHudWidget();
                return;
            }

            var def = ProgressionCatalog.FindTask(active.TaskId);
            if (def != null) FocusProgressionTask(def);
        }

        private void ExecuteRequestRoyalRelief()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null) return;
            uint kid = _presentation.PlayerKingdomId;
            var cmd = new RequestEmergencyAssistanceCommand(++_cmdSeq, kid, kid, world.Clock.CurrentDate, "UI_RoyalRelief");
            Vector2 sp = NileGeography.GetSettlementWorldPosition(1);
            if (TryExecuteCommand(cmd, new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y), "prog.relief.toast_ok", "Royal emergency convoy arrived!"))
            {
                ApplyProgressiveVisibility();
                RefreshProgressionHudWidget();
            }
        }

        private void FocusProgressionTask(ProgressionTaskDefinition def)
        {
            if (def == null) return;

            // Focus 3D camera + visual world pulse on exact relevant entity
            Vector3 targetPos = Vector3.zero;
            switch (def.FocusTarget)
            {
                case ProgressionFocusTarget.FirstFarmParcel:
                case ProgressionFocusTarget.IrrigableParcel:
                {
                    int idx = def.FocusTarget == ProgressionFocusTarget.IrrigableParcel ? 1 : 0;
                    _inspectedParcelId = (uint)(idx + 1);
                    Vector2 fp = NileGeography.GetFarmPlotPosition(idx);
                    targetPos = new Vector3(fp.x, NileGeography.SampleGroundHeight(fp.x, fp.y), fp.y);
                    _presentation?.Camera?.Teleport(new MapPoint2D(fp.x, fp.y), 74f);
                    break;
                }
                case ProgressionFocusTarget.ByblosPartner:
                {
                    _inspectedForeignKingdomId = 3;
                    Vector2 bp = NileGeography.GetSettlementWorldPosition(3);
                    targetPos = new Vector3(bp.x, NileGeography.SampleGroundHeight(bp.x, bp.y), bp.y);
                    _presentation?.Camera?.Teleport(new MapPoint2D(bp.x, bp.y), 88f);
                    break;
                }
                case ProgressionFocusTarget.GarrisonCamp:
                {
                    Vector3 fp = _legacy != null ? _legacy.GetSelectionWorldPosition(SelectionEntityType.MilitaryFormation, 1) : new Vector3(28f, 0f, 38f);
                    targetPos = fp;
                    _presentation?.Camera?.Teleport(new MapPoint2D(fp.x, fp.z), 74f);
                    break;
                }
                default:
                {
                    Vector2 sp = NileGeography.GetSettlementWorldPosition(1);
                    targetPos = new Vector3(sp.x, NileGeography.SampleGroundHeight(sp.x, sp.y), sp.y);
                    _presentation?.Camera?.Teleport(new MapPoint2D(sp.x, sp.y), 86f);
                    break;
                }
            }
            _legacy?.PlayActionPulseAt(targetPos, 11f);

            // Ensure target domain drawer opens (fallback to Chronicle if user hasn't unlocked domain yet)
            var prog = _presentation?.AuthoritativeWorld?.Progression;
            switch (def.TargetDomain)
            {
                case ProgressionUiDomain.Farmland when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.FarmlandPanel):
                    OpenDrawer(DrawerTab.Farmland);
                    break;
                case ProgressionUiDomain.Construction when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.ConstructionPanel):
                    OpenDrawer(DrawerTab.Construction);
                    break;
                case ProgressionUiDomain.RealmGov when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.GovernanceAndTaxation):
                    _realmCardMode = 0; OpenDrawer(DrawerTab.Realm);
                    break;
                case ProgressionUiDomain.RealmPeople when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.WorkforceAndHousing):
                    _realmCardMode = 1; OpenDrawer(DrawerTab.Realm);
                    break;
                case ProgressionUiDomain.RealmScribes when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.EducationAndResearch):
                    _realmCardMode = 2; OpenDrawer(DrawerTab.Realm);
                    break;
                case ProgressionUiDomain.CommerceTrade when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.TradeAndMarkets):
                    _commShowDiplo = false; OpenDrawer(DrawerTab.Commerce);
                    break;
                case ProgressionUiDomain.CommerceDiplo when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.DiplomacyAndEnvoys):
                    _commShowDiplo = true; OpenDrawer(DrawerTab.Commerce);
                    break;
                case ProgressionUiDomain.Military when prog == null || prog.IsFeatureUnlocked(FeatureUnlockId.MilitaryDefense):
                    OpenDrawer(DrawerTab.Military);
                    break;
                default:
                    _chronShowGoals = true;
                    OpenDrawer(DrawerTab.Chronicle);
                    break;
            }
        }

        private string LocalizedFeatureName(FeatureUnlockId f) => f switch
        {
            FeatureUnlockId.FarmlandPanel => T("ui.nav.farmland", "Farmland"),
            FeatureUnlockId.ConstructionPanel => T("ui.nav.construction", "Construction"),
            FeatureUnlockId.IrrigationControls => T("prog.feat.irrig", "Irrigation & Barley"),
            FeatureUnlockId.WorkforceAndHousing => T("ui.nav.realm", "Realm & People"),
            FeatureUnlockId.GovernanceAndTaxation => T("prog.feat.gov", "Royal Court & Taxes"),
            FeatureUnlockId.TradeAndMarkets => T("ui.nav.commerce", "Commerce & Markets"),
            FeatureUnlockId.EducationAndResearch => T("prog.feat.res", "Scribes & Research"),
            FeatureUnlockId.CultureAndTemples => T("prog.feat.cul", "Temples & Festivals"),
            FeatureUnlockId.DiplomacyAndEnvoys => T("prog.feat.diplo", "Diplomacy & Envoys"),
            FeatureUnlockId.MilitaryDefense => T("ui.nav.military", "Military Defense"),
            FeatureUnlockId.MonumentsAndWonders => T("prog.feat.mon", "Royal Monuments"),
            _ => T("ui.overlay.btn", "Strategic Map")
        };

        private void AppendChronicleProgressionCards(SimulationWorld world)
        {
            var prog = world?.Progression;
            if (prog == null) return;

            var snap = prog.HealthSnapshot;
            // 1. Path of Civilization Chapter & Mode Summary Card
            if (prog.IsGuidedChronicle)
            {
                var ch = prog.CurrentChapterIndex >= 1 && prog.CurrentChapterIndex <= ProgressionCatalog.Chapters.Count
                    ? ProgressionCatalog.Chapters[prog.CurrentChapterIndex - 1]
                    : null;
                int donePrimary = 0, totPrimary = 0;
                for (int i = 0; i < prog.TaskStates.Count; i++)
                {
                    if (prog.TaskStates[i].Category == ProgressionTaskCategory.Primary)
                    {
                        totPrimary++;
                        if (prog.TaskStates[i].Status == ProgressionTaskStatus.Claimed ||
                            prog.TaskStates[i].Status == ProgressionTaskStatus.Completed) donePrimary++;
                    }
                }
                float pathPct = totPrimary > 0 ? (float)donePrimary / totPrimary : 1f;
                var activeTaskRt = prog.GetPrimaryActiveTask();
                var activeDef = activeTaskRt != null ? ProgressionCatalog.FindTask(activeTaskRt.TaskId) : null;

                var chCard = new GameplayCardItem
                {
                    Id = "chr_path_chapter",
                    PortraitKey = CardPortraitCatalog.ChrChronicle,
                    Title = ch != null ? T(ch.TitleKey, ch.TitleFallback) : T("prog.path_title", "The Path of Civilization"),
                    StatusText = $"{T("prog.chapter", "Chapter")} {prog.CurrentChapterIndex}/12",
                    StatusColor = BronzeAgeTheme.GoldInk,
                    CostOrTag = $"{donePrimary}/{totPrimary} {T("prog.tasks", "Tasks")} · {LocalizedDifficultyName(prog.Difficulty)}",
                    Description = ch != null ? T(ch.SubtitleKey, ch.SubtitleFallback) : T("prog.chronicle_done_sub", "From village hearth to great Bronze Age kingdom."),
                    ShowProgress = true,
                    Progress01 = pathPct,
                    ProgressTone = CardBarTone.Yellow,
                    PrimaryAction = activeDef != null ? new GameplayCardAction
                    {
                        ButtonLabel = activeTaskRt.Status == ProgressionTaskStatus.Completed ? T("prog.btn.claim", "Claim Reward") : T("prog.btn.focus", "Focus Active Task"),
                        Interactable = true,
                        Execute = ExecuteActiveTaskAction
                    } : null
                };
                chCard.SetMetrics(
                    new CardMetricItem { Label = T("prog.unlocked_lbl", "Systems"), ValueText = $"{prog.UnlockedFeatureIds.Count}/13", Progress01 = Mathf.Clamp01(prog.UnlockedFeatureIds.Count / 13f), Tone = CardBarTone.Blue },
                    new CardMetricItem { Label = T("prog.tasks", "Tasks"), ValueText = $"{donePrimary}/{totPrimary}", Progress01 = pathPct, Tone = CardBarTone.Green });
                _cardScratch.Add(chCard);
            }

            // 2. Economic Health & Royal Relief Card
            string hLvlStr = snap.HealthLevel switch
            {
                EconomicHealthLevel.Level0_Normal => T("prog.health.l0", "Stable (Level 0)"),
                EconomicHealthLevel.Level1_Warning => T("prog.health.l1", "Watch Needed (Level 1)"),
                EconomicHealthLevel.Level2_GuidedRecovery => T("prog.health.l2", "Guided Recovery (Level 2)"),
                _ => T("prog.health.l3", "Emergency Relief (Level 3)")
            };
            Color hColor = snap.HealthLevel >= EconomicHealthLevel.Level2_GuidedRecovery
                ? BronzeAgeTheme.DangerInk
                : (snap.HealthLevel == EconomicHealthLevel.Level1_Warning ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk);
            string dayUnit = T("prog.unit.day_short", "d");

            var reliefCard = new GameplayCardItem
            {
                Id = "chr_econ_relief",
                PortraitKey = snap.HealthLevel >= EconomicHealthLevel.Level2_GuidedRecovery ? CardPortraitCatalog.ChrCrisis : CardPortraitCatalog.AgGranary,
                Title = T("prog.relief.card_title", "Economic Health & Royal Relief"),
                StatusText = hLvlStr,
                StatusColor = hColor,
                CostOrTag = $"{T("prog.relief.left", "Relief Grants")}: {prog.MaxReliefGrants - prog.TotalReliefGrantsUsed}/{prog.MaxReliefGrants}",
                Description = snap.HealthLevel == EconomicHealthLevel.Level0_Normal
                    ? T("prog.relief.ok_desc", "Food reserves, treasury, and local workshops are functioning steadily without emergency intervention.")
                    : T("prog.relief.warn_desc", "Real shortages detected in grain, silver, or workshop supplies. Summon bounded Royal Relief or follow recovery steps."),
                ShowProgress = true,
                Progress01 = Mathf.Clamp01(snap.FoodRunwayDays / 90f),
                ProgressTone = snap.HealthLevel >= EconomicHealthLevel.Level2_GuidedRecovery ? CardBarTone.Red : CardBarTone.Green,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = snap.AssistanceAvailableNow
                        ? T("prog.btn.relief", "Request Royal Relief")
                        : (snap.AssistanceCooldownRemainingDays > 0
                            ? $"{T("prog.relief.cd", "Cooldown")}: {snap.AssistanceCooldownRemainingDays}{dayUnit}"
                            : T("prog.relief.reserved", "Emergency Reserved")),
                    Interactable = snap.AssistanceAvailableNow,
                    Execute = ExecuteRequestRoyalRelief
                }
            };
            reliefCard.SetMetrics(
                new CardMetricItem { Label = T("prog.runway", "Food Runway"), ValueText = $"{snap.FoodRunwayDays:F0}{dayUnit}", Progress01 = Mathf.Clamp01(snap.FoodRunwayDays / 90f), Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("ui.hud.treasury", "Treasury"), ValueText = D(snap.TreasuryDeben), Progress01 = Mathf.Clamp01(snap.TreasuryDeben / 300f), Tone = CardBarTone.Yellow });
            _cardScratch.Add(reliefCard);

            // 3. Active & Optional Progression Task Cards (visible tasks only)
            if (prog.IsGuidedChronicle)
            {
                int shownTasks = 0;
                for (int i = 0; i < prog.TaskStates.Count && shownTasks < 5; i++)
                {
                    var rt = prog.TaskStates[i];
                    if (rt.Status != ProgressionTaskStatus.Active && rt.Status != ProgressionTaskStatus.Completed) continue;
                    var def = ProgressionCatalog.FindTask(rt.TaskId);
                    if (def == null) continue;
                    shownTasks++;

                    var tCard = new GameplayCardItem
                    {
                        Id = $"chr_task_{def.TaskId}",
                        PortraitKey = rt.Category == ProgressionTaskCategory.Recovery ? CardPortraitCatalog.ChrCrisis : CardPortraitCatalog.ChrDecree,
                        Title = T(def.TitleKey, def.TitleFallback),
                        StatusText = rt.Status == ProgressionTaskStatus.Completed
                            ? T("prog.btn.claim", "Ready to Claim")
                            : (rt.Category == ProgressionTaskCategory.Optional ? T("prog.optional", "Optional") : $"{rt.Progress01 * 100f:F0}%"),
                        StatusColor = rt.Status == ProgressionTaskStatus.Completed ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.GoldInk,
                        CostOrTag = FormatLocalizedRewardSummary(def.Reward),
                        Description = $"{T(def.WhyKey, def.WhyFallback)} {T(def.HowKey, def.HowFallback)}",
                        ShowProgress = true,
                        Progress01 = rt.Progress01,
                        ProgressTone = rt.Category == ProgressionTaskCategory.Recovery ? CardBarTone.Red : CardBarTone.Green,
                        PrimaryAction = new GameplayCardAction
                        {
                            ButtonLabel = rt.Status == ProgressionTaskStatus.Completed ? T("prog.btn.claim", "Claim Reward") : T("prog.btn.focus", "Focus & Act"),
                            Interactable = true,
                            Execute = () =>
                            {
                                if (rt.Status == ProgressionTaskStatus.Completed)
                                {
                                    var cCmd = new ClaimProgressionTaskRewardCommand(++_cmdSeq, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, def.TaskId);
                                    TryExecuteCommand(cCmd, Vector3.zero, "prog.toast.claimed", "Task reward claimed!");
                                    ApplyProgressiveVisibility();
                                }
                                else
                                {
                                    FocusProgressionTask(def);
                                }
                            }
                        }
                    };
                    _cardScratch.Add(tCard);
                }
            }
        }

        private void AppendSettingsProgressionCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            var prog = world?.Progression;
            string modeLabel = prog != null && prog.IsGuidedChronicle
                ? T("prog.mode.guided", "Guided Chronicle")
                : T("prog.mode.sandbox", "Sandbox Mode");

            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_campaign_mode",
                PortraitKey = CardPortraitCatalog.ChrChronicle,
                Title = T("prog.set.mode_title", "Campaign Mode & New Start"),
                StatusText = modeLabel,
                StatusColor = BronzeAgeTheme.GoldInk,
                CostOrTag = prog != null ? LocalizedDifficultyName(prog.Difficulty) : LocalizedDifficultyName(_pendingDifficulty),
                Description = T("prog.set.mode_desc", "Start a fresh 12-chapter Guided Chronicle village or an open Sandbox kingdom."),
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("prog.set.start_guided", "New Guided"),
                    Execute = () => SwitchCampaignModeFromSettings(GamePlayMode.GuidedChronicle)
                },
                SecondaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("prog.set.start_sandbox", "New Sandbox"),
                    IsPrimary = false,
                    Execute = () => SwitchCampaignModeFromSettings(GamePlayMode.Sandbox)
                }
            });

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            bool devAll = prog != null && prog.DeveloperRevealAll;
            if (prog != null && prog.IsGuidedChronicle)
            {
                _cardScratch.Add(new GameplayCardItem
                {
                    Id = "set_dev_reveal",
                    PortraitKey = CardPortraitCatalog.PopCourt,
                    Title = T("prog.set.qa_title", "QA: Reveal All Systems"),
                    StatusText = devAll ? T("ui.settings.on", "On") : T("ui.settings.off", "Off"),
                    StatusColor = devAll ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.InfoInk,
                    CostOrTag = T("prog.set.qa_tag", "Diagnostics"),
                    Description = T("prog.set.qa_desc", "Temporarily reveals locked tabs and map lenses for inspection without faking task completion."),
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = devAll ? T("prog.set.qa_hide", "Restore Guided Lock") : T("prog.set.qa_show", "Reveal All Tabs"),
                        Execute = ToggleDeveloperRevealAll
                    }
                });
            }
#endif
        }

        private void SwitchCampaignModeFromSettings(GamePlayMode mode)
        {
            _worldStartedFromGate = true;
            _pendingPlayMode = mode;
            var rt = _legacy?.GetComponent<CivilizationRuntimeRoot>();
            if (rt != null)
            {
                rt.StartCampaignMode(mode, _pendingDifficulty);
            }
            else if (_presentation != null)
            {
                var w = mode == GamePlayMode.GuidedChronicle
                    ? BronzeAgeNileScenario.CreateGuidedChronicle(BronzeAgeNileScenario.DefaultSeed, _pendingDifficulty)
                    : BronzeAgeNileScenario.CreateDefault();
                Game.Content.BronzeAgeNileContent.LoadIntoWorld(w);
                if (mode == GamePlayMode.Sandbox && w.Progression != null)
                {
                    w.Progression.Configure(GamePlayMode.Sandbox, _pendingDifficulty, _presentation.PlayerKingdomId);
                }
                _presentation.RestoreLoadedWorld(w);
                HandleWorldRestored();
            }
            CloseDrawer();
            ApplyProgressiveVisibility();
            RefreshProgressionHudWidget();
            ShowToast(L(mode == GamePlayMode.GuidedChronicle ? "prog.toast.guided_started" : "prog.toast.sandbox_started",
                mode == GamePlayMode.GuidedChronicle ? "Started Guided Chronicle." : "Started Sandbox Kingdom.", 42));
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void ToggleDeveloperRevealAll()
        {
            var world = _presentation?.AuthoritativeWorld;
            var prog = world?.Progression;
            if (world == null || prog == null) return;
            var cmd = new SetProgressionDeveloperRevealCommand(++_cmdSeq, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, !prog.DeveloperRevealAll);
            if (TryExecuteCommand(cmd, Vector3.zero, "prog.toast.qa_toggled", "Feature visibility toggled."))
            {
                ApplyProgressiveVisibility();
                RefreshActiveDrawer();
            }
        }
#endif
    }
}
