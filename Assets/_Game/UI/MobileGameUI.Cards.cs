using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Content;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.International.Research;
using Game.Presentation.Audio;
using Game.Presentation.Commands;
using Game.Presentation.Map;
using Game.Presentation.Selection;
using Game.Presentation.UI;
using Game.Presentation.UnityRuntime.Terrain;
using Game.Simulation.Crafts;
using Game.Simulation.Culture;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Industry;
using Game.Simulation.Military;
using Game.Simulation.Monuments;
using Game.Simulation.Population;
using Game.Simulation.Progression;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.UI.Cards;
using Game.UI.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed partial class MobileGameUI
    {
        private VisualCardDeckView _farmlandCards;
        private VisualCardDeckView _constructionCards;
        private VisualCardDeckView _realmCards;
        private VisualCardDeckView _militaryCards;
        private VisualCardDeckView _commerceCards;
        private VisualCardDeckView _chronicleCards;
        private VisualCardDeckView _settingsCards;
        private VisualCardDeckView _entityCards;

        private readonly List<GameplayCardItem> _cardScratch = new(16);

        private Text _cardFarmBanner;
        private Text _cardConstrBanner;
        private Text _cardMilBanner;
        private Text _cardEntityBanner;

        // Filter modes for Realm, Commerce & Chronicle visual card decks
        private int _realmCardMode; // 0 = Court & Events, 1 = Society & Citizens, 2 = Scribes & Research
        private Button _realmTabGovBtn;
        private Button _realmTabPopBtn;
        private Button _realmTabResBtn;

        private Button _commTabTradeBtn;
        private Button _commTabDiploBtn;

        private bool _chronShowGoals = true;
        private Button _chronTabHistoryBtn;
        private Button _chronTabGoalsBtn;

        private bool IsActiveDeckPreviewOpen() => _activeDrawer switch
        {
            DrawerTab.Farmland => _farmlandCards != null && _farmlandCards.IsPreviewOpen,
            DrawerTab.Construction => _constructionCards != null && _constructionCards.IsPreviewOpen,
            DrawerTab.Realm => _realmCards != null && _realmCards.IsPreviewOpen,
            DrawerTab.Military => _militaryCards != null && _militaryCards.IsPreviewOpen,
            DrawerTab.Commerce => _commerceCards != null && _commerceCards.IsPreviewOpen,
            DrawerTab.Chronicle => _chronicleCards != null && _chronicleCards.IsPreviewOpen,
            DrawerTab.Settings => _settingsCards != null && _settingsCards.IsPreviewOpen,
            DrawerTab.EntityInspector => _entityCards != null && _entityCards.IsPreviewOpen,
            _ => false
        };

        private void BuildAllCardDecks()
        {
            Font f = LocalizationManager.Instance.IsRTL && _arabicFont != null ? _arabicFont : _latinFont;

            // 1. Farmland: Stepper banner + visual agriculture & chain cards
            CreateStripBanner(_farmlandBody.transform, "FarmStepperStrip",
                () => StepParcel(-1), () => StepParcel(+1), out _cardFarmBanner);
            _farmlandCards = new VisualCardDeckView(_farmlandBody.transform, "FarmlandDeck", _catalog, f, 138f, 294f, 772f);

            // 2. Construction: City stepper + civic/monument visual cards
            CreateStripBanner(_constructionBody.transform, "ConstrStepperStrip",
                () => StepSettlement(-1), () => StepSettlement(+1), out _cardConstrBanner);
            _constructionCards = new VisualCardDeckView(_constructionBody.transform, "ConstructionDeck", _catalog, f, 138f, 294f, 772f);

            // 3. Realm, Population & Research: 3 filter pills + visual cards
            BuildRealmFilterPills(_realmBody.transform);
            _realmCards = new VisualCardDeckView(_realmBody.transform, "RealmDeck", _catalog, f, 142f, 294f, 772f);

            // 4. Military: Regiment stepper + military cards
            CreateStripBanner(_militaryBody.transform, "MilStepperStrip",
                () => StepFormation(-1), () => StepFormation(+1), out _cardMilBanner);
            _militaryCards = new VisualCardDeckView(_militaryBody.transform, "MilitaryDeck", _catalog, f, 138f, 294f, 772f);

            // 5. Commerce & Diplomacy: 2 filter pills + market/caravan/chain & foreign court cards
            BuildCommerceFilterPills(_commerceBody.transform);
            _commerceCards = new VisualCardDeckView(_commerceBody.transform, "CommerceDeck", _catalog, f, 142f, 294f, 772f);

            // 6. Chronicle, Goals & Regional Comparison: 2 filter pills + causal/events or goals/regions
            BuildChronicleFilterPills(_chronicleBody.transform);
            _chronicleCards = new VisualCardDeckView(_chronicleBody.transform, "ChronicleDeck", _catalog, f, 142f, 294f, 772f);

            // 7. Settings: Visual system/campaign cards
            _settingsCards = new VisualCardDeckView(_settingsBody.transform, "SettingsDeck", _catalog, f, 86f, 294f, 772f);

            // 8. Universal Contextual World Entity Inspector with Prev/Next Peer Stepper
            if (_entityBody != null)
            {
                CreateStripBanner(_entityBody.transform, "EntityInspectorBanner",
                    () => StepInspectedEntity(-1), () => StepInspectedEntity(+1), out _cardEntityBanner);
                _entityCards = new VisualCardDeckView(_entityBody.transform, "EntityInspectorDeck", _catalog, f, 138f, 294f, 772f);
            }
        }

        private GameObject CreateStripBanner(Transform parent, string name, Action onPrev, Action onNext, out Text label)
        {
            var bar = CreatePanel(parent, name, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -108f), new Vector2(736f, 48f),
                _catalog != null ? _catalog.uiPanelInsetBeige : null, InsetFill);

            CreateStyledButton(bar.transform, "BtnPrev", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(44f, 0f), new Vector2(72f, 40f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 21, onPrev).GetComponentInChildren<Text>().text = "<";

            label = CreateText(bar.transform, "BannerLabel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(540f, 40f), 19, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);

            CreateStyledButton(bar.transform, "BtnNext", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-44f, 0f), new Vector2(72f, 40f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 21, onNext).GetComponentInChildren<Text>().text = ">";

            return bar;
        }

        private void BuildRealmFilterPills(Transform parent)
        {
            _realmTabGovBtn = CreateStyledButton(parent, "BtnRealmGov", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-242f, -110f), new Vector2(232f, 48f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 18,
                () => { _realmCardMode = 0; RefreshRealmCards(); });

            _realmTabPopBtn = CreateStyledButton(parent, "BtnRealmPop", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -110f), new Vector2(232f, 48f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18,
                () => { _realmCardMode = 1; RefreshRealmCards(); });

            _realmTabResBtn = CreateStyledButton(parent, "BtnRealmRes", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(242f, -110f), new Vector2(232f, 48f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 18,
                () => { _realmCardMode = 2; RefreshRealmCards(); });
        }

        private void BuildCommerceFilterPills(Transform parent)
        {
            _commTabTradeBtn = CreateStyledButton(parent, "BtnCommTrade", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-182f, -110f), new Vector2(352f, 48f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 19,
                () => { _commShowDiplo = false; RefreshCommerceCards(); });

            _commTabDiploBtn = CreateStyledButton(parent, "BtnCommDiplo", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(182f, -110f), new Vector2(352f, 48f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 19,
                () => { _commShowDiplo = true; RefreshCommerceCards(); });
        }

        private static string T(string key, string fallback) => LocalizationManager.Instance.T(key, fallback);
        private static string D(float val) => $"{val:F0} {T("ui.hud.deben_short", "d")}";
        private static string DebenFull(float val) => $"{val:F0} {T("ui.hud.deben", "Deben")}";
        private static string Tons(float val) => $"{val:F0} {T("card.unit.ton", "t")}";

        private void BuildChronicleFilterPills(Transform parent)
        {
            _chronTabHistoryBtn = CreateStyledButton(parent, "BtnChronHistory", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-182f, -110f), new Vector2(352f, 48f),
                _catalog != null ? _catalog.uiButtonBrown : null, BronzeFill, InkLight, 19,
                () => { _chronShowGoals = false; RefreshChronicleCards(); });

            _chronTabGoalsBtn = CreateStyledButton(parent, "BtnChronGoals", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(182f, -110f), new Vector2(352f, 48f),
                _catalog != null ? _catalog.uiButtonBeige : null, ParchmentFill, InkDark, 19,
                () => { _chronShowGoals = true; RefreshChronicleCards(); });
        }

        private ActionPreviewData MakePreview(
            ISimulationCommand sampleCmd,
            string title,
            string guaranteedOutcome,
            string estimateOrRisk,
            string timeEstimate,
            float silverGain = 0f)
        {
            bool isRtl = LocalizationManager.Instance.IsRTL;
            return ActionPreviewBuilder.Build(
                _presentation?.AuthoritativeWorld,
                _presentation?.PlayerKingdomId ?? 1,
                sampleCmd,
                title,
                guaranteedOutcome,
                estimateOrRisk,
                timeEstimate,
                silverGain,
                isRtl,
                _previewService);
        }

        private void ApplyCardFonts()
        {
            Font f = LocalizationManager.Instance.IsRTL && _arabicFont != null ? _arabicFont : _latinFont;
            if (f == null) return;
            _farmlandCards?.SetFont(f);
            _constructionCards?.SetFont(f);
            _realmCards?.SetFont(f);
            _militaryCards?.SetFont(f);
            _commerceCards?.SetFont(f);
            _chronicleCards?.SetFont(f);
            _settingsCards?.SetFont(f);
            _entityCards?.SetFont(f);
        }

        private float GetPlayerTreasury()
        {
            var world = _presentation?.AuthoritativeWorld;
            return world?.GetPolity(_presentation.PlayerKingdomId)?.TreasurySilverDeben ?? 0f;
        }

        private static string CropNameLocalized(ushort cropId) => cropId switch
        {
            1 => T("ui.farmland.wheat", "Emmer Wheat"),
            2 => T("ui.farmland.barley", "Six-Row Barley"),
            _ => T("ui.farmland.fallow", "Fallow Silt")
        };

        private static string GrowthStageLocalized(CropGrowthStage stage) => stage switch
        {
            CropGrowthStage.Fallow => T("card.ag.stage.fallow", "Fallow"),
            CropGrowthStage.SeedSown => T("card.ag.stage.sown", "Seed Sown"),
            CropGrowthStage.Germination => T("card.ag.stage.germ", "Sprouting"),
            CropGrowthStage.Seedling => T("card.ag.stage.seedling", "Seedling"),
            CropGrowthStage.VegetativeGrowth => T("card.ag.stage.veg", "Growing"),
            CropGrowthStage.Flowering => T("card.ag.stage.flower", "Flowering"),
            CropGrowthStage.Ripening => T("card.ag.stage.ripe", "Ripening"),
            CropGrowthStage.HarvestReady => T("card.ag.stage.harvest", "Harvest Ready"),
            CropGrowthStage.Harvested => T("card.ag.stage.harvested", "Harvested"),
            _ => stage.ToString()
        };

        private static string LocalizedSettlementName(uint settlementId) => settlementId switch
        {
            1 => T("ui.region.thebes", "Thebes (Waset)"),
            2 => T("ui.region.per_ramses", "Per-Ramses"),
            3 => T("ui.region.byblos", "Byblos Coast"),
            4 => T("ui.region.timna", "Sinai Timna"),
            _ => $"{T("ui.settlement.city", "City")} #{settlementId}"
        };

        private static string LocalizedPhase(Game.Simulation.Monuments.MonumentProjectPhase phase)
        {
            if (!LocalizationManager.Instance.IsRTL) return phase.ToString();
            return (int)phase switch
            {
                0 or 1 or 2 => "تخطيط وتمويل",
                3 or 4 => "تأسيس",
                5 or 6 => "بناء الهياكل",
                7 or 8 => "تشطيب وزخرفة",
                _ => "مكتمل"
            };
        }

        private static string LocalizedMonumentName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return T("card.con.monument_default", "Royal Monument");
            if (!LocalizationManager.Instance.IsRTL) return raw;
            if (raw.Contains("Amun") || raw.Contains("Karnak")) return "معبد آمون-رع العظيم بالكرنك";
            if (raw.Contains("Buhen")) return "حصن بوهين الحدودي";
            if (raw.Contains("Sanctuary")) return "مقصورة المعبد الملكي";
            if (raw.Contains("Granary")) return "صومعة الحبوب الملكية";
            if (raw.Contains("Pyramid") || raw.Contains("Tomb") || raw.Contains("Valley")) return "الجبانة والهرم الملكي";
            if (raw.Contains("Palace")) return "القصر الملكي الكبير";
            return "صرح ومشروع ملكي";
        }

        private static string LocalizedFormationName(string raw, uint id)
        {
            if (string.IsNullOrEmpty(raw)) return $"#{id}";
            if (!LocalizationManager.Instance.IsRTL) return raw;
            if (raw.Contains("Amun") || raw.Contains("Theban") || raw.Contains("Guard")) return "حرس طيبة الملكي لآمون";
            if (raw.Contains("Delta") || raw.Contains("Ramses")) return "حامية الدلتا وبر-رمسيس";
            if (raw.Contains("Medjay")) return "دوريات الميدجاي الملكية";
            if (raw.Contains("Sinai") || raw.Contains("Border")) return "فيلق حدود سيناء";
            return $"الفيلق الملكي #{id}";
        }

        private static string LocalizedForeignKingdom(uint id, string raw)
        {
            if (!LocalizationManager.Instance.IsRTL) return string.IsNullOrEmpty(raw) ? LocalizedSettlementName(id) : raw;
            return id switch
            {
                2 => "إمارة بر-رمسيس (الدلتا)",
                3 => "إمارة جبيل التجارية (بيبلوس)",
                4 => "اتحاد الشاسو في سيناء",
                _ => LocalizedSettlementName(id)
            };
        }

        private static string LocalizedShortFactor(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            bool rtl = LocalizationManager.Instance.IsRTL;
            if (raw.IndexOf("Stockpile", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "المخزون" : "Stockpiles";
            if (raw.IndexOf("Inflow", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Consumption", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "الإمداد" : "Net Supply";
            if (raw.IndexOf("Trade", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Corridor", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "التجارة" : "Trade Flows";
            if (raw.IndexOf("Inundation", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Flood", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Moisture", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "الفيضان" : "Nile Flood";
            if (raw.IndexOf("Surcharge", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Risk", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "المخاطر" : "Risk Prem.";
            if (raw.IndexOf("Tax", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "الضرائب" : "Tax Burden";
            if (raw.IndexOf("Temple", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Piety", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "المعابد" : "Priesthood";
            if (raw.IndexOf("Order", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Stability", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "الاستقرار" : "Stability";
            if (raw.IndexOf("Food", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Grain", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "الغلال" : "Food Supply";
            if (raw.IndexOf("Dynast", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "السلالة" : "Dynasty";
            if (raw.IndexOf("Milit", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Army", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "الجيش" : "Military";
            if (raw.IndexOf("Reform", StringComparison.OrdinalIgnoreCase) >= 0 || raw.IndexOf("Admin", StringComparison.OrdinalIgnoreCase) >= 0) return rtl ? "الإدارة" : "Governance";
            if (rtl) return "عامل مؤثر";
            return raw.Length > 15 ? raw.Substring(0, 14) + "." : raw;
        }

        // -------------------------------------------------------------------------
        // 1. FARMLAND VISUAL CARDS
        // -------------------------------------------------------------------------
        private void RefreshFarmlandCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || world.Parcels == null || world.Parcels.Count == 0 || _farmlandCards == null) return;

            int idx = 0;
            for (int i = 0; i < world.Parcels.Count; i++)
            {
                if (world.Parcels[i].ParcelId == _inspectedParcelId) { idx = i; break; }
            }
            var parcel = world.Parcels[idx];
            _inspectedParcelId = parcel.ParcelId;

            SetLabel(_cardFarmBanner,
                FormatDynamic($"{T("ui.farmland.parcel", "Parcel")} #{parcel.ParcelId} ({idx + 1}/{world.Parcels.Count}) — {GrowthStageLocalized(parcel.GrowthStage)}", 48),
                TextAnchor.MiddleCenter);

            float treasury = GetPlayerTreasury();
            var mkt = world.GetMarket(_inspectedSettlementId);
            float wheatStock = 0f;
            if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wheatRec))
                wheatStock = wheatRec.CurrentStock;
            float polityGranary = world.GetPolity(_presentation.PlayerKingdomId)?.GranaryGrainTons ?? wheatStock;

            _cardScratch.Clear();

            // Card 1: Basin Parcel Status
            float irrig01 = Mathf.Clamp01((int)parcel.IrrigationAccess / 3f);
            bool hasCanal = parcel.IrrigationAccess >= IrrigationAccessLevel.Shadoof;
            bool irrigUnlocked = IsFeatureOpen(FeatureUnlockId.IrrigationControls);
            var cParcel = new GameplayCardItem
            {
                Id = "ag_parcel",
                PortraitKey = CardPortraitCatalog.AgParcel,
                Title = T("card.ag.basin_title", "Nile Basin Parcel"),
                StatusText = GrowthStageLocalized(parcel.GrowthStage),
                StatusColor = hasCanal ? new Color(0.16f, 0.48f, 0.20f, 1f) : new Color(0.68f, 0.36f, 0.14f, 1f),
                CostOrTag = $"{T("card.ag.crop", "Crop")}: {CropNameLocalized(parcel.CurrentCropId)}",
                Description = T("card.ag.basin_desc", "Alluvial Nile basin plot. Moisture and mineral fertility determine seasonal grain yield."),
                ShowProgress = true,
                Progress01 = parcel.NormalizedMoisture,
                ProgressTone = CardBarTone.Blue,
                CanAfford = !irrigUnlocked || treasury >= 120f,
                LockOrCostReason = (irrigUnlocked && treasury < 120f) ? T("card.need_120_deben", "Requires 120 Deben for sluice maintenance") : string.Empty,
                PrimaryAction = irrigUnlocked
                    ? new GameplayCardAction
                    {
                        ButtonLabel = $"{T("ui.farmland.irrigate", "Open Sluice")} ({D(120f)})",
                        Interactable = treasury >= 120f,
                        PreviewFactory = () => MakePreview(
                            new AuthorizeIrrigationCanalCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 120f),
                            T("ui.farmland.irrigate", "Open Basin Sluice"),
                            T("prev.ag.sluice_eff", "Raises basin water access & reduces salt."),
                            T("prev.ag.sluice_risk", "Harvest boost takes effect next season."),
                            T("prev.time.30d", "~30 days")),
                        Execute = () =>
                        {
                            ExecuteIrrigation();
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.AgriculturalRegion, parcel.ParcelId);
                        }
                    }
                    : new GameplayCardAction
                    {
                        ButtonLabel = T("ui.farmland.sow_wheat", "Sow Emmer Wheat"),
                        Interactable = true,
                        Execute = () =>
                        {
                            ExecutePlantCrop(1);
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.AgriculturalRegion, parcel.ParcelId);
                        }
                    },
                SecondaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("card.locate_map", "Focus Field"),
                    Interactable = true,
                    IsPrimary = false,
                    Execute = () => _presentation?.Selection?.SelectAgriculturalRegion(parcel.ParcelId)
                }
            };
            cParcel.SetMetrics(
                new CardMetricItem { Label = T("ui.farmland.moisture", "Moisture"), ValueText = $"{parcel.NormalizedMoisture * 100f:F0}%", Progress01 = parcel.NormalizedMoisture, Tone = CardBarTone.Blue },
                new CardMetricItem { Label = T("ui.farmland.fertility", "Fertility"), ValueText = $"{parcel.NormalizedFertility * 100f:F0}%", Progress01 = parcel.NormalizedFertility, Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("ui.farmland.salinity", "Salinity"), ValueText = $"{parcel.NormalizedSalinity * 100f:F0}%", Progress01 = 1f - parcel.NormalizedSalinity, Tone = CardBarTone.Yellow });
            _cardScratch.Add(cParcel);

            // Card 2: Emmer Wheat Cultivation
            bool wheatActive = parcel.CurrentCropId == 1;
            var cWheat = new GameplayCardItem
            {
                Id = "ag_wheat",
                PortraitKey = CardPortraitCatalog.AgWheat,
                Title = T("ui.farmland.wheat", "Emmer Wheat"),
                StatusText = wheatActive ? T("card.status.active", "Growing") : T("card.status.ready", "Available"),
                StatusColor = wheatActive ? new Color(0.16f, 0.48f, 0.20f, 1f) : new Color(0.55f, 0.38f, 0.10f, 1f),
                CostOrTag = T("card.cost.edict", "Royal Edict"),
                Description = T("card.ag.wheat_desc", "Primary Nile bread grain. Thrives in fertile flooded basins with steady irrigation."),
                ShowProgress = true,
                Progress01 = Mathf.Clamp01((int)parcel.GrowthStage / 7f),
                ProgressTone = CardBarTone.Yellow,
                CanAfford = true,
                LockOrCostReason = string.Empty,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.farmland.sow_wheat", "Sow Emmer Wheat"),
                    Interactable = true,
                    PreviewFactory = () => MakePreview(
                        new PrioritizeCropCultivationCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 1),
                        T("ui.farmland.sow_wheat", "Sow Emmer Wheat"),
                        T("prev.ag.wheat_eff", "Assigns farmhands & sows Emmer Wheat in fallow plots."),
                        T("prev.ag.wheat_risk", "High yield in wet basins; sensitive to drought."),
                        T("prev.time.90d", "~90 days to harvest")),
                    Execute = () =>
                    {
                        ExecutePlantCrop(1);
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.AgriculturalRegion, parcel.ParcelId);
                    }
                }
            };
            cWheat.SetMetrics(
                new CardMetricItem { Label = T("ui.farmland.moisture", "Moisture"), ValueText = $"{parcel.NormalizedMoisture * 100f:F0}%", Progress01 = parcel.NormalizedMoisture, Tone = CardBarTone.Blue },
                new CardMetricItem { Label = T("ui.farmland.fertility", "Fertility"), ValueText = $"{parcel.NormalizedFertility * 100f:F0}%", Progress01 = parcel.NormalizedFertility, Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("card.ag.stock", "Stock"), ValueText = Tons(wheatStock), Progress01 = Mathf.Clamp01(wheatStock / 900f), Tone = CardBarTone.Yellow });
            _cardScratch.Add(cWheat);

            // Card 3: Six-Row Barley
            bool barleyActive = parcel.CurrentCropId == 2;
            var cBarley = new GameplayCardItem
            {
                Id = "ag_barley",
                PortraitKey = CardPortraitCatalog.AgBarley,
                Title = T("ui.farmland.barley", "Six-Row Barley"),
                StatusText = barleyActive ? T("card.status.active", "Growing") : T("card.status.ready", "Drought Hardy"),
                StatusColor = barleyActive ? new Color(0.16f, 0.48f, 0.20f, 1f) : new Color(0.55f, 0.38f, 0.10f, 1f),
                CostOrTag = T("card.cost.edict", "Royal Edict"),
                Description = T("card.ag.barley_desc", "Hardy Bronze Age grain for brewing and rations; tolerates higher basin salinity."),
                ShowProgress = true,
                Progress01 = barleyActive ? Mathf.Clamp01((int)parcel.GrowthStage / 7f) : 0.65f,
                ProgressTone = CardBarTone.Green,
                CanAfford = true,
                LockOrCostReason = string.Empty,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.farmland.sow_barley", "Sow Barley"),
                    Interactable = true,
                    PreviewFactory = () => MakePreview(
                        new PrioritizeCropCultivationCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 2),
                        T("ui.farmland.sow_barley", "Sow Six-Row Barley"),
                        T("prev.ag.barley_eff", "Sows resilient Barley in basin parcels."),
                        T("prev.ag.barley_risk", "Better salt tolerance than wheat; steady rations."),
                        T("prev.time.85d", "~85 days to harvest")),
                    Execute = () =>
                    {
                        ExecutePlantCrop(2);
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.AgriculturalRegion, parcel.ParcelId);
                    }
                }
            };
            cBarley.SetMetrics(
                new CardMetricItem { Label = T("card.ag.hardiness", "Hardy"), ValueText = $"{(1f - parcel.NormalizedSalinity * 0.5f) * 100f:F0}%", Progress01 = 1f - parcel.NormalizedSalinity * 0.5f, Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("ui.farmland.salinity", "Salinity"), ValueText = $"{parcel.NormalizedSalinity * 100f:F0}%", Progress01 = 1f - parcel.NormalizedSalinity, Tone = CardBarTone.Yellow });
            if (IsFeatureOpen(FeatureUnlockId.IrrigationControls))
            {
                _cardScratch.Add(cBarley);
            }

            // Card 4: Shaduf & Canal Irrigation
            var cSluice = new GameplayCardItem
            {
                Id = "ag_sluice",
                PortraitKey = CardPortraitCatalog.AgSluice,
                Title = T("card.ag.sluice_title", "Shaduf & Feeder Canal"),
                StatusText = $"{irrig01 * 100f:F0}% {T("card.ag.access", "Reach")}",
                StatusColor = new Color(0.18f, 0.42f, 0.62f, 1f),
                CostOrTag = T("card.cost.120d", "120 Deben"),
                Description = T("card.ag.sluice_desc", "Authorize royal sluice gates and shaduf teams to raise valley moisture and wash salt."),
                ShowProgress = true,
                Progress01 = irrig01,
                ProgressTone = CardBarTone.Blue,
                CanAfford = treasury >= 120f,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = $"{T("ui.farmland.irrigate", "Open Sluice")} ({D(120f)})",
                    Interactable = treasury >= 120f,
                    PreviewFactory = () => MakePreview(
                        new AuthorizeIrrigationCanalCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 120f),
                        T("ui.farmland.irrigate", "Open Basin Sluice"),
                        T("prev.ag.sluice_eff", "Raises basin water access & reduces salt."),
                        T("prev.ag.sluice_risk", "Harvest boost takes effect next season."),
                        T("prev.time.30d", "~30 days")),
                    Execute = () =>
                    {
                        ExecuteIrrigation();
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.TradeRoute, parcel.ParcelId);
                    }
                }
            };
            cSluice.SetMetrics(
                new CardMetricItem { Label = T("ui.farmland.irrig_access", "Canal Reach"), ValueText = $"{irrig01 * 100f:F0}%", Progress01 = irrig01, Tone = CardBarTone.Blue },
                new CardMetricItem { Label = T("ui.farmland.moisture", "Moisture"), ValueText = $"{parcel.NormalizedMoisture * 100f:F0}%", Progress01 = parcel.NormalizedMoisture, Tone = CardBarTone.Green });
            if (IsFeatureOpen(FeatureUnlockId.IrrigationControls))
            {
                _cardScratch.Add(cSluice);
            }

            // Card 5: Draft Oxen & Plow Teams
            var cOxen = new GameplayCardItem
            {
                Id = "ag_oxen",
                PortraitKey = CardPortraitCatalog.AgOxen,
                Title = T("card.ag.oxen_title", "Draft Oxen & Plow Teams"),
                StatusText = T("card.status.active", "Yoked"),
                StatusColor = new Color(0.24f, 0.48f, 0.22f, 1f),
                CostOrTag = T("card.ag.soil", "Silt Loam"),
                Description = T("card.ag.oxen_desc", "Yoked field oxen deep-till moist river silt ahead of royal sowing cycles."),
                ShowProgress = true,
                Progress01 = parcel.NormalizedFertility,
                ProgressTone = CardBarTone.Green,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.farmland.sow_wheat", "Sow Emmer Wheat"),
                    Interactable = true,
                    Execute = () =>
                    {
                        ExecutePlantCrop(1);
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.AgriculturalRegion, parcel.ParcelId);
                    }
                },
                SecondaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("card.ag.next_parcel", "Next Parcel"),
                    Interactable = true,
                    IsPrimary = false,
                    Execute = () => StepParcel(+1)
                }
            };
            cOxen.SetMetrics(
                new CardMetricItem { Label = T("ui.farmland.fertility", "Soil Rich"), ValueText = $"{parcel.NormalizedFertility * 100f:F0}%", Progress01 = parcel.NormalizedFertility, Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("card.ag.stock", "Harvest Stock"), ValueText = Tons(wheatStock), Progress01 = Mathf.Clamp01(wheatStock / 900f), Tone = CardBarTone.Yellow });
            _cardScratch.Add(cOxen);

            // Card 6: State Granary Reserve
            var cGranary = new GameplayCardItem
            {
                Id = "ag_granary",
                PortraitKey = CardPortraitCatalog.AgGranary,
                Title = T("card.ag.granary_title", "Royal Grain Reserve"),
                StatusText = Tons(polityGranary),
                StatusColor = polityGranary > 180f ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.75f, 0.28f, 0.20f, 1f),
                CostOrTag = LocalizedSettlementName(_inspectedSettlementId),
                Description = T("card.ag.granary_desc", "Stores mudbrick silo grain reserves for lean seasons and emergency civic distribution."),
                ShowProgress = true,
                Progress01 = Mathf.Clamp01(polityGranary / 1000f),
                ProgressTone = CardBarTone.Yellow,
                CanAfford = polityGranary >= 50f,
                LockOrCostReason = polityGranary < 50f ? T("card.need_50t_grain", "Requires 50t Royal Granary Reserve") : string.Empty,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.settlement.relief_btn", "Emergency Grain Release (50t)"),
                    Interactable = polityGranary >= 50f,
                    PreviewFactory = () => MakePreview(
                        new EmergencyGrainReleaseCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 50f),
                        T("ui.settlement.relief_btn", "Emergency Grain Release (50t)"),
                        T("prev.ag.relief_eff", "Disburses 50t from royal granary to calm city hunger."),
                        T("prev.ag.relief_risk", "Reduces reserve grain available for caravan exports."),
                        T("prev.time.now", "Immediate")),
                    Execute = () =>
                    {
                        ExecuteGrainRelief();
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                    }
                }
            };
            cGranary.SetMetrics(
                new CardMetricItem { Label = T("card.ag.stock", "Silo Fill"), ValueText = Tons(polityGranary), Progress01 = Mathf.Clamp01(polityGranary / 1000f), Tone = CardBarTone.Yellow });
            _cardScratch.Add(cGranary);

            // Card 7: Harvest Supply Chain, Nilometer Flood Crest & Crop Comparison
            int growingCount = 0;
            for (int i = 0; i < world.Parcels.Count; i++)
                if (world.Parcels[i].GrowthStage != CropGrowthStage.Fallow && world.Parcels[i].GrowthStage != CropGrowthStage.Harvested)
                    growingCount++;
            float floodM = world.Hydrology != null ? world.Hydrology.CurrentFloodLevelMeters : 7.8f;
            var floodSev = world.Hydrology != null ? world.Hydrology.CurrentFloodSeverity : NileFloodSeverity.OptimalInundation;
            string floodLbl = floodSev switch
            {
                NileFloodSeverity.LowDrought => T("card.ag.flood_low", "Low Drought"),
                NileFloodSeverity.HighFloodSurge => T("card.ag.flood_high", "High Flood"),
                _ => T("card.ag.flood_ok", "Optimal")
            };
            var cFarmChain = new GameplayCardItem
            {
                Id = "ag_chain",
                PortraitKey = CardPortraitCatalog.TrdWheat,
                Title = T("card.ag.chain_title", "Field -> Silo -> Nile Cycle"),
                StatusText = $"{floodM:F1}{T("prog.unit.meter_short", "m")} · {floodLbl}",
                StatusColor = floodSev == NileFloodSeverity.LowDrought ? BronzeAgeTheme.WarningInk : new Color(0.18f, 0.46f, 0.64f, 1f),
                CostOrTag = T("card.chain.tag", "Supply Chain"),
                Description = T("card.ag.chain_desc", "Nile parcels feed municipal granaries & markets; Elephantine Nilometer levels regulate alluvial fertility, soil moisture, and harvest output."),
                ShowProgress = true,
                Progress01 = Mathf.Clamp01(growingCount / (float)Mathf.Max(1, world.Parcels.Count)),
                ProgressTone = CardBarTone.Green,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("card.ag.inspect_silo", "Inspect Grain Silo"),
                    Interactable = true,
                    Execute = () =>
                    {
                        _presentation?.Selection?.Select(SelectionEntityType.Building, 105, _inspectedSettlementId, "CylindricalGranarySilo");
                        FocusCity(_inspectedSettlementId);
                        ShowEntityInspector(SelectionEntityType.Building, 105, _inspectedSettlementId, "CylindricalGranarySilo");
                    }
                },
                SecondaryAction = IsFeatureOpen(FeatureUnlockId.TradeAndMarkets) ? new GameplayCardAction
                {
                    ButtonLabel = T("card.trd.open_commerce", "Market & Trade"),
                    Interactable = true,
                    IsPrimary = false,
                    Execute = () => OpenDrawer(DrawerTab.Commerce)
                } : null
            };
            cFarmChain.SetMetrics(
                new CardMetricItem { Label = T("card.ag.plots_sown", "Sown Plots"), ValueText = $"{growingCount}/{world.Parcels.Count}", Progress01 = Mathf.Clamp01(growingCount / (float)Mathf.Max(1, world.Parcels.Count)), Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("ui.settlement.granary", "Granary"), ValueText = Tons(polityGranary), Progress01 = Mathf.Clamp01(polityGranary / 1000f), Tone = CardBarTone.Yellow },
                new CardMetricItem { Label = T("card.ag.market_grain", "Market"), ValueText = Tons(wheatStock), Progress01 = Mathf.Clamp01(wheatStock / 900f), Tone = CardBarTone.Blue });
            _cardScratch.Add(cFarmChain);

            _farmlandCards.SetItems(_cardScratch, LocalizationManager.Instance.IsRTL, RefreshActiveDrawer);
        }

        // -------------------------------------------------------------------------
        // 2. CONSTRUCTION & MONUMENTS VISUAL CARDS
        // -------------------------------------------------------------------------
        private void RefreshConstructionCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || _constructionCards == null) return;

            float treasury = GetPlayerTreasury();
            string city = LocalizedSettlementName(_inspectedSettlementId);
            SetLabel(_cardConstrBanner, FormatDynamic($"{city} — {T("ui.settlement.treasury", "Treasury")}: {D(treasury)}", 48), TextAnchor.MiddleCenter);

            _cardScratch.Clear();

            // Card 0: Settlement Development Evolution & Organic Districts
            var conMuni = world.Municipalities?.GetMunicipality(_inspectedSettlementId);
            if (conMuni != null)
            {
                string tierText = LocalizeSimText(conMuni.DevelopmentTier.ToString());
                string blockerText = LocalizeSimText(conMuni.NextTierBlocker);
                bool maxTier = conMuni.DevelopmentTier >= SettlementDevelopmentTier.CeremonialCapital;
                var cEvol = new GameplayCardItem
                {
                    Id = "con_evolution",
                    PortraitKey = CardPortraitCatalog.ConPalace,
                    Title = T("card.con.evol_title", "Settlement Evolution & Districts"),
                    StatusText = tierText,
                    StatusColor = maxTier ? BronzeAgeTheme.GoldInk : BronzeAgeTheme.InfoInk,
                    CostOrTag = $"{conMuni.Districts.Count} {T("card.con.districts", "Districts")}",
                    Description = $"{T("card.con.evol_score", "Development")}: {conMuni.DevelopmentScore01 * 100f:F0}% · {T("card.con.evol_blocker", "Focus")}: {blockerText}",
                    ShowProgress = true,
                    Progress01 = conMuni.DevelopmentScore01,
                    ProgressTone = CardBarTone.Yellow,
                    PrimaryAction = IsDrawerUnlocked(DrawerTab.Realm, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = T("card.ent.open_realm", "View Needs & Culture"),
                        Interactable = true,
                        Execute = () => { _realmCardMode = 1; OpenDrawer(DrawerTab.Realm); }
                    } : null
                };
                cEvol.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.housing", "Housing"), ValueText = $"{conMuni.TotalHousingCapacity:N0}", Progress01 = Mathf.Clamp01(conMuni.TotalHousingCapacity / 4500f), Tone = CardBarTone.Green },
                    new CardMetricItem { Label = T("ui.settlement.order", "Order"), ValueText = $"{conMuni.PublicOrderIndex * 100f:F0}%", Progress01 = conMuni.PublicOrderIndex, Tone = CardBarTone.Blue },
                    new CardMetricItem { Label = T("ui.settlement.sanitation", "Sanitation"), ValueText = $"{conMuni.OverallSanitationIndex * 100f:F0}%", Progress01 = conMuni.OverallSanitationIndex, Tone = CardBarTone.Yellow });
                _cardScratch.Add(cEvol);
            }

            // Card 1: Municipal Granary
            _cardScratch.Add(CreateBuildCard(
                "con_granary", CardPortraitCatalog.ConGranary,
                T("ui.construction.granary", "Municipal Granary"),
                T("card.con.granary_desc", "Domed mudbrick silos expanding city grain storage and famine buffer."),
                120f, treasury,
                () => ExecuteCivicBuild("Municipal Granary", 120f, true, "granary"),
                SelectionEntityType.Settlement, _inspectedSettlementId, "granary"));

            // Card 1b: Mudbrick Housing Quarters (Unlocks in Ch 2/3 when WorkforceAndHousing unlocks)
            if (IsFeatureOpen(FeatureUnlockId.WorkforceAndHousing))
            {
                _cardScratch.Add(CreateBuildCard(
                    "con_housing", CardPortraitCatalog.ConHousing,
                    T("prog.con.housing", "Mudbrick Housing Quarters"),
                    T("prog.con.housing_desc", "Expands family housing capacity and prevents urban overcrowding."),
                    90f, treasury,
                    () => ExecuteCivicBuild("Mudbrick Housing Quarters", 90f, true, "housing"),
                    SelectionEntityType.Settlement, _inspectedSettlementId, "housing"));
            }

            // Card 2: Copper & Bronze Foundry
            if (IsFeatureOpen(FeatureUnlockId.WorkforceAndHousing))
            {
                _cardScratch.Add(CreateBuildCard(
                    "con_foundry", CardPortraitCatalog.ConFoundry,
                    T("ui.construction.foundry", "Bronze Foundry"),
                    T("card.con.foundry_desc", "Smelts Sinai copper and tin into bronze tools, weapons, and trade ingots."),
                    180f, treasury,
                    () => ExecuteCivicBuild("Bronze Foundry", 180f, false, "foundry"),
                    SelectionEntityType.Settlement, _inspectedSettlementId, "foundry"));
            }

            // Card 3: Market Bazaar
            if (IsFeatureOpen(FeatureUnlockId.TradeAndMarkets))
            {
                _cardScratch.Add(CreateBuildCard(
                    "con_market", CardPortraitCatalog.ConMarket,
                    T("ui.commerce.market_short", "City Marketplace"),
                    T("card.con.market_desc", "Chartered limestone bazaar stalls boosting merchant exchange and tariff revenue."),
                    100f, treasury,
                    () =>
                    {
                        ExecuteEstablishMarket();
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.MonumentProject, 1);
                    },
                    SelectionEntityType.Settlement, _inspectedSettlementId));
            }

            // Card 4: Royal Sanctuary Monument Commission
            if (IsFeatureOpen(FeatureUnlockId.CultureAndTemples) || IsFeatureOpen(FeatureUnlockId.MonumentsAndWonders))
            {
                _cardScratch.Add(CreateBuildCard(
                    "con_temple", CardPortraitCatalog.ConTemple,
                    T("ui.construction.sanctuary", "Royal Sanctuary Pavilion"),
                    T("card.con.temple_desc", "Limestone pylon temple strengthening crown legitimacy, priesthood harmony, and prestige."),
                    250f, treasury,
                    () =>
                    {
                        ExecuteGrandMonument();
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.MonumentProject, 1);
                    },
                    SelectionEntityType.MonumentProject, 1));
            }

            // Dynamic live Monument Projects from simulation
            if (world.Monuments?.Projects != null)
            {
                for (int i = 0; i < world.Monuments.Projects.Count && _cardScratch.Count < 8; i++)
                {
                    var m = world.Monuments.Projects[i];
                    float pct = Mathf.Clamp01(m.TotalProgress);
                    string pKey = m.Name.Contains("Palace") || m.Name.Contains("Court") ? CardPortraitCatalog.ConPalace
                        : (m.Name.Contains("Tomb") || m.Name.Contains("Mastaba") || m.Name.Contains("Pyramid") ? CardPortraitCatalog.ConTomb
                        : (pct < 0.35f ? CardPortraitCatalog.ConScaffold : CardPortraitCatalog.ConTemple));

                    string blocker = string.IsNullOrEmpty(m.BlockedDelayReason) ? string.Empty : $" · {LocalizeSimText(m.BlockedDelayReason)}";
                    float reqStone = m.RequiredMaterials.TryGetValue(CommodityType.LimestoneFlux, out float rs) ? rs : 0f;
                    float delStone = m.GetDeliveredMaterial(CommodityType.LimestoneFlux);
                    var projCard = new GameplayCardItem
                    {
                        Id = $"con_proj_{m.ProjectId}",
                        PortraitKey = pKey,
                        Title = LocalizedMonumentName(m.Name),
                        StatusText = $"{pct * 100f:F0}% ({LocalizedPhase(m.CurrentPhase)}){blocker}",
                        StatusColor = !string.IsNullOrEmpty(blocker) ? BronzeAgeTheme.WarningInk : (pct >= 0.99f ? new Color(0.18f, 0.52f, 0.22f, 1f) : new Color(0.64f, 0.44f, 0.12f, 1f)),
                        CostOrTag = $"{m.TotalAssignedWorkers} {T("ui.con.workers", "Masons")} · {m.SpentBudgetDeben:F0}/{D(m.AllocatedBudgetDeben)}",
                        Description = reqStone > 0f
                            ? $"{T("card.con.active_desc", "Active monumental stone engineering site.")} ({T("ui.con.stone_stock", "Stone")}: {delStone:F0}/{Tons(reqStone)})"
                            : T("card.con.active_desc", "Active monumental stone engineering site managed by royal master masons."),
                        ShowProgress = true,
                        Progress01 = pct,
                        ProgressTone = CardBarTone.Yellow,
                        PrimaryAction = new GameplayCardAction
                        {
                            ButtonLabel = T("card.locate_map", "Focus Site"),
                            Interactable = true,
                            Execute = () =>
                            {
                                _presentation?.Selection?.SelectMonument(m.ProjectId);
                                MapPoint2D sp = MapCoordinateConverter.GetHistoricalSettlementPosition(m.SettlementId > 0 ? m.SettlementId : 1);
                                Vector2 mp = NileGeography.GetMonumentWorldPosition(sp, m.ProjectId);
                                _presentation?.Camera?.FocusOn(new MapPoint2D(mp.x, mp.y), 58f);
                            }
                        },
                        SecondaryAction = new GameplayCardAction
                        {
                            ButtonLabel = T("card.con.add_masons", "+50 Masons"),
                            Interactable = m.TotalProgress < 0.99f,
                            IsPrimary = false,
                            PreviewFactory = () => MakePreview(
                                new AllocateProjectLaborCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, m.ProjectId, 50),
                                T("card.con.add_masons", "Allocate +50 Masons"),
                                T("prev.con.masons_eff", "Assigns +50 corvee stoneworkers to accelerate construction."),
                                T("prev.con.masons_risk", "Draws higher regional grain rations while active."),
                                T("prev.time.instant", "Immediate")),
                            Execute = () =>
                            {
                                TryExecuteCommand(
                                    new AllocateProjectLaborCommand(++_cmdSeq, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, m.ProjectId, 50),
                                    Vector3.zero, "ui.toast.masons_added", "Corvee masons assigned to monument.");
                            }
                        }
                    };
                    projCard.SetMetrics(
                        new CardMetricItem { Label = T("card.con.progress", "Progress"), ValueText = $"{pct * 100f:F0}%", Progress01 = pct, Tone = CardBarTone.Yellow },
                        new CardMetricItem { Label = T("card.con.budget", "Budget"), ValueText = D(m.AllocatedBudgetDeben), Progress01 = Mathf.Clamp01(m.SpentBudgetDeben / Mathf.Max(1f, m.AllocatedBudgetDeben)), Tone = CardBarTone.Blue },
                        new CardMetricItem { Label = T("card.con.integrity", "Stone"), ValueText = $"{m.StructuralCondition * 100f:F0}%", Progress01 = m.StructuralCondition, Tone = CardBarTone.Green });
                    _cardScratch.Add(projCard);
                }
            }

            // Card: Interactive Construction Supply Chain (Quarry/Ore -> Storage -> Labor -> Monument)
            var conMkt = world.GetMarket(_inspectedSettlementId);
            float copperCon = 0f, cedarCon = 0f;
            if (conMkt != null)
            {
                if (conMkt.TryGetRecord(CommodityType.CopperIngot, out var cRec)) copperCon = cRec.CurrentStock;
                if (conMkt.TryGetRecord(CommodityType.CedarTimber, out var lRec)) cedarCon = lRec.CurrentStock;
            }
            bool matBottleneck = copperCon < 30f || cedarCon < 20f;
            var cConChain = new GameplayCardItem
            {
                Id = "con_chain",
                PortraitKey = CardPortraitCatalog.ConScaffold,
                Title = T("card.con.chain_title", "Quarries -> Stock -> Masons -> Works"),
                StatusText = matBottleneck ? T("card.warn.bottleneck", "Material Bottleneck") : T("card.status.operational", "Supplied"),
                StatusColor = matBottleneck ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                CostOrTag = T("card.chain.tag", "Supply Chain"),
                Description = matBottleneck
                    ? T("card.con.chain_warn", "Copper or cedar timber stocks are running tight. Trade with Byblos or Timna to sustain foundries and scaffolding.")
                    : T("card.con.chain_desc", "Sinai copper chisels, Levantine cedar beams, and corvee farmers power temples and civic granaries."),
                ShowProgress = true,
                Progress01 = Mathf.Clamp01((copperCon + cedarCon) / 240f),
                ProgressTone = matBottleneck ? CardBarTone.Red : CardBarTone.Green,
                PrimaryAction = IsDrawerUnlocked(DrawerTab.Realm, world.Progression) ? new GameplayCardAction
                {
                    ButtonLabel = T("card.ent.open_realm", "Inspect Workforce"),
                    Interactable = true,
                    Execute = () => { _realmCardMode = 1; OpenDrawer(DrawerTab.Realm); }
                } : null,
                SecondaryAction = IsDrawerUnlocked(DrawerTab.Commerce, world.Progression) ? new GameplayCardAction
                {
                    ButtonLabel = T("card.trd.open_commerce", "Trade Materials"),
                    Interactable = true,
                    IsPrimary = false,
                    Execute = () => { _commShowDiplo = false; OpenDrawer(DrawerTab.Commerce); }
                } : null
            };
            cConChain.SetMetrics(
                new CardMetricItem { Label = T("card.trd.copper", "Copper"), ValueText = Tons(copperCon), Progress01 = Mathf.Clamp01(copperCon / 200f), Tone = CardBarTone.Yellow },
                new CardMetricItem { Label = T("card.trd.cedar", "Cedar"), ValueText = Tons(cedarCon), Progress01 = Mathf.Clamp01(cedarCon / 150f), Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("ui.settlement.treasury", "Treasury"), ValueText = D(treasury), Progress01 = Mathf.Clamp01(treasury / 600f), Tone = CardBarTone.Blue });
            _cardScratch.Add(cConChain);

            _constructionCards.SetItems(_cardScratch, LocalizationManager.Instance.IsRTL, RefreshActiveDrawer);
        }

        private GameplayCardItem CreateBuildCard(
            string id,
            string portraitKey,
            string title,
            string desc,
            float cost,
            float treasury,
            Action onBuild,
            SelectionEntityType fxDomain,
            uint fxId,
            string semanticKey = "")
        {
            bool affordable = treasury >= cost;
            var card = new GameplayCardItem
            {
                Id = id,
                PortraitKey = portraitKey,
                Title = title,
                StatusText = affordable ? T("card.status.ready", "Ready") : T("card.status.low_funds", "Low Silver"),
                StatusColor = affordable ? new Color(0.18f, 0.48f, 0.20f, 1f) : new Color(0.76f, 0.26f, 0.22f, 1f),
                CostOrTag = D(cost),
                Description = desc,
                ShowProgress = true,
                Progress01 = Mathf.Clamp01(treasury / cost),
                ProgressTone = affordable ? CardBarTone.Green : CardBarTone.Red,
                CanAfford = affordable,
                LockOrCostReason = affordable ? string.Empty : $"{T("card.need_treasury", "Needs")} {DebenFull(cost)}",
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = $"{T("card.con.commission", "Commission")} ({D(cost)})",
                    Interactable = affordable,
                    PreviewFactory = () =>
                    {
                        var w = _presentation?.AuthoritativeWorld;
                        uint kid = _presentation?.PlayerKingdomId ?? 1;
                        var date = w?.Clock?.CurrentDate ?? new Game.Time.HistoricalDate(-1250, 1, 1);
                        ISimulationCommand sampleCmd = id switch
                        {
                            "con_market" => new EstablishMarketplaceCommand(0, kid, kid, date, _inspectedSettlementId, cost),
                            "con_temple" => new CommissionGrandMonumentCommand(0, kid, kid, date, title, cost),
                            _ => new ConstructCivicBuildingCommand(0, kid, kid, date, _inspectedSettlementId, title, cost) { SemanticBuildingKey = semanticKey ?? string.Empty }
                        };
                        return MakePreview(
                            sampleCmd,
                            title,
                            T("prev.con.eff", "Adds active construction & increases local infrastructure capacity."),
                            T("prev.con.risk", "Consumes silver treasury; masons require grain supply."),
                            id == "con_temple" ? T("prev.time.90d", "~90+ days") : T("prev.time.30d", "~30 days"));
                    },
                    Execute = () =>
                    {
                        onBuild?.Invoke();
                        _legacy?.TriggerDomainPhysicalFeedback(fxDomain, fxId);
                    }
                },
                SecondaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("card.con.place_map", "Place on Map"),
                    Interactable = affordable,
                    IsPrimary = false,
                    Execute = () => EnterPlacementMode(id, title, cost, onBuild)
                }
            };
            card.SetMetrics(
                new CardMetricItem { Label = T("card.cost", "Cost"), ValueText = D(cost), Progress01 = 1f, Tone = CardBarTone.Yellow },
                new CardMetricItem { Label = T("ui.settlement.treasury", "Treasury"), ValueText = D(treasury), Progress01 = Mathf.Clamp01(treasury / 600f), Tone = affordable ? CardBarTone.Green : CardBarTone.Red });
            return card;
        }

        // -------------------------------------------------------------------------
        // 3. REALM, POPULATION & RESEARCH VISUAL CARDS
        // -------------------------------------------------------------------------
        private void RefreshRealmCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || _realmCards == null) return;

            bool isRtl = LocalizationManager.Instance.IsRTL;
            bool govOpen = IsFeatureOpen(FeatureUnlockId.GovernanceAndTaxation);
            bool popOpen = IsFeatureOpen(FeatureUnlockId.WorkforceAndHousing);
            bool resOpen = IsFeatureOpen(FeatureUnlockId.EducationAndResearch);
            if (!govOpen && !popOpen && !resOpen)
            {
                CloseDrawer();
                return;
            }
            if (_realmCardMode == 0 && !govOpen) _realmCardMode = popOpen ? 1 : 2;
            if (_realmCardMode == 1 && !popOpen) _realmCardMode = govOpen ? 0 : 2;
            if (_realmCardMode == 2 && !resOpen) _realmCardMode = govOpen ? 0 : 1;

            if (_realmTabGovBtn != null) _realmTabGovBtn.gameObject.SetActive(govOpen);
            if (_realmTabPopBtn != null) _realmTabPopBtn.gameObject.SetActive(popOpen);
            if (_realmTabResBtn != null) _realmTabResBtn.gameObject.SetActive(resOpen);

            SetLabel(_realmTabGovBtn, FormatDynamic(T("ui.realm.tab_gov", "Court"), 20), TextAnchor.MiddleCenter);
            SetLabel(_realmTabPopBtn, FormatDynamic(T("card.realm.tab_people", "People"), 20), TextAnchor.MiddleCenter);
            SetLabel(_realmTabResBtn, FormatDynamic(T("card.realm.tab_scribes", "Scribes"), 20), TextAnchor.MiddleCenter);
            if (_realmTabGovBtn != null) _realmTabGovBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(isRtl ? 242f : -242f, -110f);
            if (_realmTabResBtn != null) _realmTabResBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(isRtl ? -242f : 242f, -110f);

            HighlightFilterPill(_realmTabGovBtn, _realmCardMode == 0);
            HighlightFilterPill(_realmTabPopBtn, _realmCardMode == 1);
            HighlightFilterPill(_realmTabResBtn, _realmCardMode == 2);

            _presentation.Governance?.Refresh(world);
            _presentation.SettlementInspector?.Inspect(world, _inspectedSettlementId);
            _presentation.SocietyDashboard?.Refresh(world, _presentation.PlayerKingdomId);
            _presentation.InstitutionDashboard?.Refresh(world, _presentation.PlayerKingdomId);

            float treasury = GetPlayerTreasury();
            var dashPolity = _presentation.Dashboard?.CurrentPolity;
            var pol = world.Politics?.GetPolityPolitics(_presentation.PlayerKingdomId);
            float stab = dashPolity != null ? dashPolity.PoliticalStability : 0.70f;
            float leg = pol?.Ruler != null ? pol.Ruler.CalculateCompositeLegitimacy() : 0.60f;
            float unrest = 1f - stab;

            _cardScratch.Clear();

            if (_realmCardMode == 0) // Royal Court, Pending Petitions & Policies
            {
                // Live Pending Decision / Event Cards from PlayerDecisionQueue
                var pendingDecs = _presentation.Campaign?.Decisions?.PendingDecisions;
                if (pendingDecs != null)
                {
                    for (int i = 0; i < pendingDecs.Count; i++)
                    {
                        var dec = pendingDecs[i];
                        if (dec == null || dec.IsResolved) continue;
                        uint capturedDecId = dec.DecisionId;
                        var c0 = dec.Choices.Count > 0 ? dec.Choices[0] : null;
                        var c1 = dec.Choices.Count > 1 ? dec.Choices[1] : null;
                        var evCard = new GameplayCardItem
                        {
                            Id = $"dec_{dec.DecisionId}",
                            PortraitKey = CardPortraitCatalog.ChrCrisis,
                            Title = LocalizeSimText(string.IsNullOrEmpty(dec.Title) ? T("card.evt.royal_petition", "Royal Petition") : dec.Title),
                            StatusText = T("card.evt.urgent", "Awaiting Seal"),
                            StatusColor = BronzeAgeTheme.StatusCritical,
                            CostOrTag = T("card.evt.tag", "Royal Event"),
                            Description = LocalizeSimText(string.IsNullOrEmpty(dec.ContextNarrative) ? T("card.evt.desc", "Urgent dispatch requiring a sovereign decision.") : dec.ContextNarrative),
                            ShowProgress = false,
                            PrimaryAction = c0 != null ? new GameplayCardAction
                            {
                                ButtonLabel = LocalizeSimText(c0.Title),
                                Interactable = true,
                                Execute = () =>
                                {
                                    _presentation.Campaign.Decisions.ResolveDecision(capturedDecId, c0.ChoiceIndex, world, _presentation.Commands, out _);
                                    _legacy?.PlayUiCue(UiAudioCue.Confirm);
                                    _hudDirty = true; _drawerDirty = true; _advisorDirty = true;
                                    RefreshActiveDrawer();
                                }
                            } : null,
                            SecondaryAction = c1 != null ? new GameplayCardAction
                            {
                                ButtonLabel = LocalizeSimText(c1.Title),
                                Interactable = true,
                                IsPrimary = false,
                                Execute = () =>
                                {
                                    _presentation.Campaign.Decisions.ResolveDecision(capturedDecId, c1.ChoiceIndex, world, _presentation.Commands, out _);
                                    _legacy?.PlayUiCue(UiAudioCue.Confirm);
                                    _hudDirty = true; _drawerDirty = true; _advisorDirty = true;
                                    RefreshActiveDrawer();
                                }
                            } : null
                        };
                        _cardScratch.Add(evCard);
                    }
                }

                float authority = world.Governance?.Ruler?.RoyalDecreeAuthority ?? 0.80f;
                var cReform = new GameplayCardItem
                {
                    Id = "pop_court_reform",
                    PortraitKey = CardPortraitCatalog.PopCourt,
                    Title = T("ui.policy.reform", "Enact Royal Reform"),
                    StatusText = $"{leg * 100f:F0}% {T("ui.policy.legitimacy", "Legitimacy")}",
                    StatusColor = authority >= 0.70f ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.68f, 0.36f, 0.14f, 1f),
                    CostOrTag = T("card.cost.authority_70", "Auth >= 70%"),
                    Description = T("card.realm.reform_desc", "Dispatch royal nomarch surveyors to curb provincial graft and strengthen court stability."),
                    ShowProgress = true,
                    Progress01 = stab,
                    ProgressTone = CardBarTone.Green,
                    CanAfford = authority >= 0.70f,
                    LockOrCostReason = authority < 0.70f ? T("card.need_authority_70", "Requires 70% Royal Authority") : string.Empty,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("ui.policy.reform", "Enact Royal Reform"),
                        Interactable = authority >= 0.70f,
                        PreviewFactory = () => MakePreview(
                            new EnactPoliticalReformCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, "Royal Nomarch Survey", 0.08f),
                            T("ui.policy.reform", "Enact Royal Reform"),
                            T("prev.pol.reform_eff", "Strengthens bureaucratic stability and reduces provincial graft."),
                            T("prev.pol.reform_risk", "Requires 70%+ authority; may draw conservative nomarch resistance."),
                            T("prev.time.14d", "~14 days")),
                        Execute = () =>
                        {
                            ExecutePoliticalReform();
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                        }
                    }
                };
                cReform.SetMetrics(
                    new CardMetricItem { Label = T("ui.policy.stability", "Stability"), ValueText = $"{stab * 100f:F0}%", Progress01 = stab, Tone = CardBarTone.Green },
                    new CardMetricItem { Label = T("ui.policy.legitimacy", "Legitimacy"), ValueText = $"{leg * 100f:F0}%", Progress01 = leg, Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("ui.settlement.unrest", "Unrest"), ValueText = $"{unrest * 100f:F0}%", Progress01 = 1f - unrest, Tone = CardBarTone.Blue });
                _cardScratch.Add(cReform);

                var cTaxLow = new GameplayCardItem
                {
                    Id = "pop_tax_low",
                    PortraitKey = CardPortraitCatalog.PopTax,
                    Title = T("ui.policy.tax_low", "Light Grain Tax (6%)"),
                    StatusText = T("card.realm.tax_gentle", "Low Unrest"),
                    StatusColor = new Color(0.18f, 0.48f, 0.22f, 1f),
                    CostOrTag = "6%",
                    Description = T("card.realm.tax_low_desc", "Favors farmer prosperity and marketplace trade growth at modest treasury receipts."),
                    ShowProgress = true,
                    Progress01 = 0.06f / 0.25f,
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("ui.policy.tax_low", "Set 6% Tax"),
                        Interactable = true,
                        PreviewFactory = () => MakePreview(
                            new SetTaxPolicyCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 0.06f),
                            T("ui.policy.tax_low", "Light Grain Tax (6%)"),
                            T("prev.pol.tax6_eff", "Lowers local tax burden to 6%, boosting trade & merchant harmony."),
                            T("prev.pol.tax6_risk", "Reduces daily silver tax receipts vs 15% levy."),
                            T("prev.time.now", "Immediate")),
                        Execute = () => ExecuteTaxRate(0.06f)
                    }
                };
                cTaxLow.SetMetrics(
                    new CardMetricItem { Label = T("ui.policy.stability", "Harmony"), ValueText = $"{(1f - unrest) * 100f:F0}%", Progress01 = 1f - unrest, Tone = CardBarTone.Green },
                    new CardMetricItem { Label = T("card.cost", "Rate"), ValueText = "6%", Progress01 = 0.24f, Tone = CardBarTone.Blue });
                _cardScratch.Add(cTaxLow);

                var cTaxHigh = new GameplayCardItem
                {
                    Id = "pop_tax_high",
                    PortraitKey = CardPortraitCatalog.ConPalace,
                    Title = T("ui.policy.tax_high", "Royal Levy Tax (15%)"),
                    StatusText = T("card.realm.tax_royal", "High Revenue"),
                    StatusColor = new Color(0.70f, 0.44f, 0.14f, 1f),
                    CostOrTag = "15%",
                    Description = T("card.realm.tax_high_desc", "Maximizes royal silver levies for great monuments and armies while testing local order."),
                    ShowProgress = true,
                    Progress01 = 0.15f / 0.25f,
                    ProgressTone = CardBarTone.Yellow,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("ui.policy.tax_high", "Set 15% Tax"),
                        Interactable = true,
                        PreviewFactory = () => MakePreview(
                            new SetTaxPolicyCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 0.15f),
                            T("ui.policy.tax_high", "Royal Levy Tax (15%)"),
                            T("prev.pol.tax15_eff", "Raises market tax rate to 15% for monument & defense silver."),
                            T("prev.pol.tax15_risk", "Elevated taxes can increase unrest and slow trade."),
                            T("prev.time.now", "Immediate")),
                        Execute = () => ExecuteTaxRate(0.15f)
                    }
                };
                cTaxHigh.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.treasury", "Treasury"), ValueText = D(treasury), Progress01 = Mathf.Clamp01(treasury / 600f), Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.cost", "Rate"), ValueText = "15%", Progress01 = 0.60f, Tone = CardBarTone.Yellow });
                _cardScratch.Add(cTaxHigh);

                float adminCap = _presentation.InstitutionDashboard?.CurrentCapacityModel.CompositeCapacity ?? 0.5f;
                var cAdmin = new GameplayCardItem
                {
                    Id = "pop_admin",
                    PortraitKey = CardPortraitCatalog.PopScribe,
                    Title = T("card.realm.admin_title", "Nomarch Bureaucracy"),
                    StatusText = $"{adminCap * 100f:F0}%",
                    StatusColor = new Color(0.20f, 0.44f, 0.62f, 1f),
                    CostOrTag = LocalizedSettlementName(_inspectedSettlementId),
                    Description = T("card.realm.admin_desc", "Regional administrative reach, tax registry accuracy, and royal judicial predictability."),
                    ShowProgress = true,
                    Progress01 = adminCap,
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.locate_map", "Next City"),
                        Interactable = true,
                        Execute = () => StepSettlement(+1)
                    }
                };
                cAdmin.SetMetrics(
                    new CardMetricItem { Label = T("card.realm.capacity", "Capacity"), ValueText = $"{adminCap * 100f:F0}%", Progress01 = adminCap, Tone = CardBarTone.Blue },
                    new CardMetricItem { Label = T("ui.policy.edicts", "Edicts"), ValueText = $"{_presentation.Governance?.ActiveEdicts?.Count ?? 0}", Progress01 = 0.5f, Tone = CardBarTone.Green });
                _cardScratch.Add(cAdmin);

                // Sacred Temple Complex & Seasonal Ceremonies (Culture & Religion Integration — gated behind CultureAndTemples)
                if (IsFeatureOpen(FeatureUnlockId.CultureAndTemples))
                {
                    var cultState = world.Culture?.GetOrCreateSettlementCulture(_inspectedSettlementId);
                    float cultPrestige = cultState?.CulturalPrestige ?? 15f;
                    int templeCount = 0;
                    int activeFestCount = 0;
                    if (cultState != null)
                    {
                        for (int ci = 0; ci < cultState.Institutions.Count; ci++)
                            if (cultState.Institutions[ci].Type == CulturalInstitutionType.SacredTempleComplex) templeCount++;
                        for (int fi = 0; fi < cultState.Festivals.Count; fi++)
                            if (cultState.Festivals[fi].IsActive) activeFestCount++;
                    }

                    var cTemple = new GameplayCardItem
                    {
                        Id = "cul_temple",
                        PortraitKey = CardPortraitCatalog.ConTemple,
                        Title = T("card.cul.temple_title", "Consecrate Sacred Temple"),
                        StatusText = $"{templeCount} {T("card.cul.temples", "Temples")} · {cultPrestige:F0}",
                        StatusColor = templeCount > 0 ? BronzeAgeTheme.GoldInk : BronzeAgeTheme.InfoInk,
                        CostOrTag = D(160f),
                        Description = T("card.cul.temple_desc", "Builds a permanent priesthood sanctuary multiplying cultural diffusion, pilgrimage draw, and settlement evolution."),
                        ShowProgress = true,
                        Progress01 = Mathf.Clamp01(cultPrestige / 100f),
                        ProgressTone = CardBarTone.Yellow,
                        CanAfford = treasury >= 160f,
                        PrimaryAction = new GameplayCardAction
                        {
                            ButtonLabel = $"{T("card.cul.found_temple", "Consecrate Temple")} ({D(160f)})",
                            Interactable = treasury >= 160f,
                            PreviewFactory = () => MakePreview(
                                new FoundCulturalTempleCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, "Sanctuary of Amun", 160f),
                                T("card.cul.temple_title", "Consecrate Sacred Temple"),
                                T("prev.cul.temple_eff", "Raises cultural prestige, priests, and tourism silver."),
                                T("prev.cul.temple_risk", "Adds 8 Deben monthly temple upkeep."),
                                T("prev.time.now", "Immediate")),
                            Execute = () =>
                            {
                                ExecuteFoundTemple(_inspectedSettlementId, "Sanctuary of Amun");
                                _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                            }
                        },
                        SecondaryAction = new GameplayCardAction
                        {
                            ButtonLabel = activeFestCount > 0 ? T("card.cul.fest_running", "Festival Active") : $"{T("card.cul.host_fest", "Nile Festival")} ({D(110f)})",
                            Interactable = treasury >= 110f && activeFestCount == 0,
                            IsPrimary = false,
                            Execute = () => ExecuteHostFestival(_inspectedSettlementId)
                        }
                    };
                    cTemple.SetMetrics(
                        new CardMetricItem { Label = T("card.cul.prestige", "Prestige"), ValueText = $"{cultPrestige:F0}%", Progress01 = Mathf.Clamp01(cultPrestige / 100f), Tone = CardBarTone.Yellow },
                        new CardMetricItem { Label = T("card.cul.festivals", "Ceremony"), ValueText = activeFestCount > 0 ? T("card.status.active", "Active") : T("card.status.ready", "Ready"), Progress01 = activeFestCount > 0 ? 1f : 0.4f, Tone = CardBarTone.Green });
                    _cardScratch.Add(cTemple);
                }
            }
            else if (_realmCardMode == 1) // Population & Society
            {
                var si = _presentation.SettlementInspector;
                var soc = _presentation.SocietyDashboard?.CurrentProjection;
                int cityPop = si != null ? (int)si.Population : 1200;
                float polityGranary = world.GetPolity(_presentation.PlayerKingdomId)?.GranaryGrainTons ?? (si != null ? si.GranaryTons : 0f);
                float hc = soc != null ? soc.HumanCapitalRating : 0.45f;
                float trust = soc != null ? soc.GeneralizedSocialTrust : 0.60f;
                var muni = world.Municipalities?.GetMunicipality(_inspectedSettlementId);
                float order = muni != null ? muni.PublicOrderIndex : 0.72f;
                int housing = muni != null ? (int)muni.TotalHousingCapacity : 1500;

                var cPeasant = new GameplayCardItem
                {
                    Id = "pop_peasant",
                    PortraitKey = CardPortraitCatalog.PopPeasant,
                    Title = T("card.realm.peasant_title", "Fellahin & Farmhands"),
                    StatusText = $"{cityPop:N0} {T("ui.settlement.pop", "Pop")}",
                    StatusColor = polityGranary > 80f ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.78f, 0.28f, 0.20f, 1f),
                    CostOrTag = $"{Tons(polityGranary)} {T("card.ag.stock", "Grain")}",
                    Description = T("card.realm.peasant_desc", "Backbone of Nile basin irrigation and harvests. Emergency grain prevents hunger."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(polityGranary / 1000f),
                    ProgressTone = CardBarTone.Green,
                    CanAfford = polityGranary >= 50f,
                    LockOrCostReason = polityGranary < 50f ? T("card.need_50t_grain", "Requires 50t Royal Granary Reserve") : string.Empty,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("ui.settlement.relief_btn", "Emergency Grain Relief (50t)"),
                        Interactable = polityGranary >= 50f,
                        Execute = () =>
                        {
                            ExecuteGrainRelief();
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                        }
                    }
                };
                cPeasant.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.granary", "Granary"), ValueText = Tons(polityGranary), Progress01 = Mathf.Clamp01(polityGranary / 1000f), Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.realm.trust", "Trust"), ValueText = $"{trust * 100f:F0}%", Progress01 = trust, Tone = CardBarTone.Green });
                _cardScratch.Add(cPeasant);

                int workshops = si != null ? si.ActiveWorkshopsCount : 2;
                var cArtisan = new GameplayCardItem
                {
                    Id = "pop_artisan",
                    PortraitKey = CardPortraitCatalog.PopArtisan,
                    Title = T("card.realm.artisan_title", "Artisans & Guilds"),
                    StatusText = $"{workshops} {T("ui.settlement.workshops", "Workshops")}",
                    StatusColor = new Color(0.64f, 0.42f, 0.14f, 1f),
                    CostOrTag = $"{hc * 100f:F0}% {T("card.realm.skill", "Skill")}",
                    Description = T("card.realm.artisan_desc", "Potters, weavers, bronzesmiths, and stone cutters raising civic wealth."),
                    ShowProgress = true,
                    Progress01 = hc,
                    ProgressTone = CardBarTone.Yellow,
                    PrimaryAction = IsFeatureOpen(FeatureUnlockId.ConstructionPanel) ? new GameplayCardAction
                    {
                        ButtonLabel = $"{T("ui.construction.foundry", "Build Workshop")} ({D(180f)})",
                        Interactable = treasury >= 180f,
                        Execute = () =>
                        {
                            ExecuteCivicBuild("Bronze Foundry", 180f, false, "foundry");
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                        }
                    } : null
                };
                cArtisan.SetMetrics(
                    new CardMetricItem { Label = T("card.realm.skill", "Craft"), ValueText = $"{hc * 100f:F0}%", Progress01 = hc, Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("ui.settlement.workshops", "Shops"), ValueText = $"{workshops}", Progress01 = Mathf.Clamp01(workshops / 10f), Tone = CardBarTone.Blue });
                _cardScratch.Add(cArtisan);

                var cHousing = new GameplayCardItem
                {
                    Id = "pop_housing",
                    PortraitKey = CardPortraitCatalog.PopHousing,
                    Title = T("card.realm.housing_title", "Mudbrick Quarters & Order"),
                    StatusText = $"{order * 100f:F0}% {T("ui.settlement.order", "Order")}",
                    StatusColor = order > 0.55f ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.78f, 0.28f, 0.20f, 1f),
                    CostOrTag = $"{cityPop}/{housing}",
                    Description = T("card.realm.housing_desc", "City residential quarters and Medjay watch balancing crowding and municipal calm."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(cityPop / (float)Mathf.Max(1, housing)),
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.locate_map", "Focus City"),
                        Interactable = true,
                        Execute = () => FocusCity(_inspectedSettlementId)
                    },
                    SecondaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.next_city", "Next City"),
                        Interactable = true,
                        IsPrimary = false,
                        Execute = () => StepSettlement(+1)
                    }
                };
                cHousing.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.order", "Order"), ValueText = $"{order * 100f:F0}%", Progress01 = order, Tone = CardBarTone.Green },
                    new CardMetricItem { Label = T("ui.settlement.housing", "Housing"), ValueText = $"{housing:N0}", Progress01 = Mathf.Clamp01(housing / 3000f), Tone = CardBarTone.Blue });
                _cardScratch.Add(cHousing);

                var cFlock = new GameplayCardItem
                {
                    Id = "pop_herds",
                    PortraitKey = CardPortraitCatalog.PopSheep,
                    Title = T("card.realm.herds_title", "Pastoral Flocks"),
                    StatusText = T("card.status.active", "Grazing"),
                    StatusColor = new Color(0.22f, 0.48f, 0.20f, 1f),
                    CostOrTag = LocalizedSettlementName(_inspectedSettlementId),
                    Description = T("card.realm.herds_desc", "Delta and oasis herds supplying wool, leather, and sacrificial temple offerings."),
                    ShowProgress = true,
                    Progress01 = 0.72f,
                    ProgressTone = CardBarTone.Green,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.next_city", "Next City"),
                        Interactable = true,
                        Execute = () => StepSettlement(+1)
                    }
                };
                cFlock.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.pop", "City Pop"), ValueText = $"{cityPop:N0}", Progress01 = Mathf.Clamp01(cityPop / 5000f), Tone = CardBarTone.Green });
                _cardScratch.Add(cFlock);

                // Card 5: Unified Workforce Allocation & Priority Policy
                var wfCity = world.GetSettlement(_inspectedSettlementId);
                var wf = wfCity?.Workforce;
                uint wfFarmers = wf?.Farmers ?? 0;
                uint wfArtisans = wf?.Artisans ?? 0;
                uint wfLaborers = wf?.Laborers ?? 0;
                uint wfSoldiers = wf?.Soldiers ?? 0;
                uint wfMerchants = (wf?.Merchants ?? 0) + (wf?.Officials ?? 0) + (wf?.Specialists ?? 0);
                uint wfIdle = wf?.Unassigned ?? 0;
                uint wfPriests = wf?.Priests ?? 0;
                uint wfScribes = wf?.Scribes ?? 0;
                var curFocus = wf?.FocusMode ?? WorkforceFocusMode.Balanced;
                byte nextFocus = (byte)(((int)curFocus + 1) % 6);
                string focusLbl = LocalizedFocusName(curFocus);
                string nextFocusLbl = LocalizedFocusName((WorkforceFocusMode)nextFocus);
                float empRate = wf != null ? wf.EmploymentRate01 : 0.85f;
                var cWorkforce = new GameplayCardItem
                {
                    Id = "con_workforce",
                    PortraitKey = CardPortraitCatalog.PopPeasant,
                    Title = T("card.wf.title", "Royal Workforce Charter"),
                    StatusText = $"{empRate * 100f:F0}% {T("card.wf.employed", "Employed")}",
                    StatusColor = wfIdle > 0 ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.WarningInk,
                    CostOrTag = focusLbl,
                    Description = $"{T("card.wf.farms", "Farms")}: {wfFarmers} · {T("card.wf.crafts", "Craft")}: {wfArtisans} · {T("card.wf.priests", "Priests")}: {wfPriests} · {T("card.wf.scribes", "Scribes")}: {wfScribes} · {T("card.wf.soldiers", "Army")}: {wfSoldiers} · {T("card.wf.idle", "Free")}: {wfIdle}",
                    ShowProgress = true,
                    Progress01 = empRate,
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = $"{T("card.wf.shift_focus", "Priority")}: {nextFocusLbl}",
                        Interactable = true,
                        PreviewFactory = () => MakePreview(
                            new SetWorkforceFocusCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, nextFocus),
                            $"{T("card.wf.shift_focus", "Shift Labor Priority")}: {nextFocusLbl}",
                            T("prev.wf.eff", "Reallocates available citizens without double-counting toward the chosen royal sector."),
                            T("prev.wf.risk", "Low-priority sectors may run understaffed when population is scarce."),
                            T("prev.time.now", "Immediate")),
                        Execute = () => ExecuteSetWorkforceFocus(_inspectedSettlementId, nextFocus)
                    }
                };
                cWorkforce.SetMetrics(
                    new CardMetricItem { Label = T("card.wf.farms", "Farmers"), ValueText = $"{wfFarmers}", Progress01 = Mathf.Clamp01(wfFarmers / Math.Max(1f, (float)cityPop)), Tone = CardBarTone.Green },
                    new CardMetricItem { Label = T("card.wf.crafts", "Artisans"), ValueText = $"{wfArtisans + wfLaborers}", Progress01 = Mathf.Clamp01((wfArtisans + wfLaborers) / Math.Max(1f, (float)cityPop * 0.4f)), Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.wf.scribes_priests", "Clergy/Scribe"), ValueText = $"{wfPriests + wfScribes}", Progress01 = Mathf.Clamp01((wfPriests + wfScribes) / Math.Max(1f, (float)cityPop * 0.1f)), Tone = CardBarTone.Blue });
                _cardScratch.Add(cWorkforce);

                // Card 5b: Population Needs & Literacy Coupling
                float overallNeeds = wf?.OverallNeedSatisfaction01 ?? 0.78f;
                float litRate = wf?.EducationLiteracyRate01 ?? 0.15f;
                string unmetTok = wf != null ? LocalizeSimText(wf.PrimaryUnmetNeedToken) : LocalizeSimText("None");
                bool canFestNeed = overallNeeds >= 0.72f && IsFeatureOpen(FeatureUnlockId.CultureAndTemples);
                bool canTradeNeed = overallNeeds < 0.72f && IsFeatureOpen(FeatureUnlockId.TradeAndMarkets);
                var cNeeds = new GameplayCardItem
                {
                    Id = "pop_needs",
                    PortraitKey = CardPortraitCatalog.PopHousing,
                    Title = T("card.needs.title", "Household Needs & Literacy"),
                    StatusText = $"{overallNeeds * 100f:F0}% {T("card.needs.satisfied", "Satisfied")}",
                    StatusColor = overallNeeds >= 0.72f ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.WarningInk,
                    CostOrTag = $"{T("card.needs.literacy", "Literacy")} {litRate * 100f:F0}%",
                    Description = overallNeeds >= 0.72f
                        ? T("card.needs.ok_desc", "Bread, housing, linen garments, pottery, tools, and sanctuaries keep households content and lower unrest.")
                        : $"{T("card.needs.gap_prefix", "Primary unmet household need")}: {unmetTok}.",
                    ShowProgress = true,
                    Progress01 = overallNeeds,
                    ProgressTone = overallNeeds >= 0.72f ? CardBarTone.Green : CardBarTone.Red,
                    PrimaryAction = (canFestNeed || canTradeNeed) ? new GameplayCardAction
                    {
                        ButtonLabel = canFestNeed ? T("card.cul.host_fest", "Host Festival") : T("card.ent.open_trade", "Supply Goods"),
                        Interactable = !canFestNeed || treasury >= 110f,
                        Execute = () =>
                        {
                            if (canFestNeed) ExecuteHostFestival(_inspectedSettlementId);
                            else { _commShowDiplo = false; OpenDrawer(DrawerTab.Commerce); }
                        }
                    } : null
                };
                cNeeds.SetMetrics(
                    new CardMetricItem { Label = T("card.needs.goods", "Household"), ValueText = $"{(wf?.HouseholdGoodsNeed01 ?? 0.75f) * 100f:F0}%", Progress01 = wf?.HouseholdGoodsNeed01 ?? 0.75f, Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.needs.tools", "Tools/Linen"), ValueText = $"{(((wf?.ToolsNeed01 ?? 0.75f) + (wf?.ClothingNeed01 ?? 0.75f)) * 50f):F0}%", Progress01 = ((wf?.ToolsNeed01 ?? 0.75f) + (wf?.ClothingNeed01 ?? 0.75f)) * 0.5f, Tone = CardBarTone.Green },
                    new CardMetricItem { Label = T("card.needs.literacy", "Literacy"), ValueText = $"{litRate * 100f:F0}%", Progress01 = Mathf.Clamp01(litRate / 0.6f), Tone = CardBarTone.Blue });
                _cardScratch.Add(cNeeds);

                // Card 6: Live Production Chains & Supply Bottleneck Diagnostics
                SupplyChainAndBottleneckSystem.CollectLiveBottlenecks(world, _inspectedSettlementId, _uiBottlenecks);
                int totalCityWs = wfCity?.Workshops?.Count ?? 0;
                int blockedWs = _uiBottlenecks.Count;
                int okWs = Math.Max(0, totalCityWs - blockedWs);
                string bottleDesc = blockedWs > 0
                    ? $"{LocalizeSimText(_uiBottlenecks[0].FacilityName)}: {LocalizeSimText(_uiBottlenecks[0].ReasonCode)}."
                    : T("card.prod.ok_desc", "Grain->Flour->Bread, Flax->Linen, Copper->Bronze, Clay->Pottery & Joinery chains operating cleanly.");
                DrawerTab bottleTarget = blockedWs > 0 ? DrawerTab.Commerce : DrawerTab.Construction;
                var cBottleneck = new GameplayCardItem
                {
                    Id = "pop_bottlenecks",
                    PortraitKey = CardPortraitCatalog.ConFoundry,
                    Title = T("card.prod.title", "Production Chains & Bottlenecks"),
                    StatusText = blockedWs > 0 ? $"{blockedWs} {T("card.prod.stalled", "Stalled")}" : $"{okWs}/{totalCityWs} {T("card.status.operational", "Operating")}",
                    StatusColor = blockedWs > 0 ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                    CostOrTag = T("card.chain.tag", "Supply Chain"),
                    Description = bottleDesc,
                    ShowProgress = true,
                    Progress01 = totalCityWs > 0 ? (float)okWs / totalCityWs : 1f,
                    ProgressTone = blockedWs > 0 ? CardBarTone.Red : CardBarTone.Green,
                    PrimaryAction = IsDrawerUnlocked(bottleTarget, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = blockedWs > 0 ? T("card.trd.open_commerce", "Supply & Trade") : T("card.ent.open_build", "Inspect Works"),
                        Interactable = true,
                        Execute = () => OpenDrawer(bottleTarget)
                    } : null
                };
                cBottleneck.SetMetrics(
                    new CardMetricItem { Label = T("card.prod.operating", "Running"), ValueText = $"{okWs}/{totalCityWs}", Progress01 = totalCityWs > 0 ? (float)okWs / totalCityWs : 1f, Tone = CardBarTone.Green },
                    new CardMetricItem { Label = T("card.prod.blocked", "Blocked"), ValueText = $"{blockedWs}", Progress01 = totalCityWs > 0 ? (float)blockedWs / totalCityWs : 0f, Tone = blockedWs > 0 ? CardBarTone.Red : CardBarTone.Yellow });
                _cardScratch.Add(cBottleneck);
            }
            else // Scribes & Research
            {
                bool schoolDone = _schoolChartered;
                if (!schoolDone && world.Institutions != null)
                {
                    for (int i = 0; i < world.Institutions.Count; i++)
                    {
                        var inst = world.Institutions[i];
                        if (inst != null && inst.KingdomId == _presentation.PlayerKingdomId &&
                            inst.Category == Game.Simulation.Government.InstitutionCategory.ScribalChanceryAndArchives)
                        {
                            schoolDone = true;
                            break;
                        }
                    }
                }
                var cSchool = new GameplayCardItem
                {
                    Id = "pop_school",
                    PortraitKey = CardPortraitCatalog.PopScribe,
                    Title = T("ui.school.charter", "House of Life Scribal School"),
                    StatusText = schoolDone ? T("card.status.chartered", "Chartered") : T("card.status.ready", "Open"),
                    StatusColor = schoolDone ? new Color(0.18f, 0.50f, 0.22f, 1f) : new Color(0.60f, 0.42f, 0.14f, 1f),
                    CostOrTag = schoolDone ? T("card.status.active", "Active") : D(120f),
                    Description = T("card.realm.school_desc", "Educates junior scribes in hieratic accounting, land surveying, and medicine."),
                    ShowProgress = true,
                    Progress01 = schoolDone ? 1f : Mathf.Clamp01(treasury / 120f),
                    ProgressTone = CardBarTone.Blue,
                    CanAfford = schoolDone || treasury >= 120f,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = schoolDone ? T("card.status.chartered", "Chartered") : $"{T("ui.school.charter", "Charter School")} ({D(120f)})",
                        Interactable = !schoolDone && treasury >= 120f,
                        PreviewFactory = () => MakePreview(
                            new EstablishScribalAcademyCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 120f),
                            T("ui.school.charter", "House of Life Scribal School"),
                            T("prev.res.school_eff", "Establishes permanent Scribal Chancery boosting literacy & research."),
                            T("prev.res.school_risk", "Adds modest monthly administrative maintenance."),
                            T("prev.time.now", "Immediate")),
                        Execute = () =>
                        {
                            ExecuteCharterSchool();
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                        }
                    }
                };
                cSchool.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.treasury", "Treasury"), ValueText = D(treasury), Progress01 = Mathf.Clamp01(treasury / 400f), Tone = CardBarTone.Yellow });
                _cardScratch.Add(cSchool);

                float th = 0f, ex = 0f;
                if (world.ResearchProjects != null && world.ResearchProjects.Count > 0)
                {
                    var rp = world.ResearchProjects[0];
                    th = rp.RequiredTheoreticalProgress > 0f ? Mathf.Clamp01(rp.AccumulatedTheoreticalProgress / rp.RequiredTheoreticalProgress) : 0f;
                    ex = rp.RequiredExperimentalProgress > 0f ? Mathf.Clamp01(rp.AccumulatedExperimentalProgress / rp.RequiredExperimentalProgress) : 0f;
                }
                float avgRes = (th + ex) * 0.5f;

                var cPapyrus = new GameplayCardItem
                {
                    Id = "pop_research",
                    PortraitKey = CardPortraitCatalog.PopPapyrus,
                    Title = T("ui.research.fund", "Royal Papyrus Research"),
                    StatusText = $"{avgRes * 100f:F0}%",
                    StatusColor = new Color(0.20f, 0.44f, 0.64f, 1f),
                    CostOrTag = DebenFull(90f),
                    Description = T("card.realm.research_desc", "Advances theoretical texts and practical trials across hydrology, astronomy, and law."),
                    ShowProgress = true,
                    Progress01 = avgRes,
                    ProgressTone = CardBarTone.Blue,
                    CanAfford = treasury >= 90f,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = $"{T("ui.research.fund", "Fund Research")} ({D(90f)})",
                        Interactable = treasury >= 90f,
                        PreviewFactory = () => MakePreview(
                            new FundResearchProblemCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, 1, 90f),
                            T("ui.research.fund", "Fund Royal Research"),
                            T("prev.res.fund_eff", "Allocates 90 Deben endowment to advance Bronze Age treatises."),
                            T("prev.res.fund_risk", "Translates into breakthroughs over upcoming months."),
                            T("prev.time.30d", "~30 days")),
                        Execute = ExecuteFundResearch
                    }
                };
                cPapyrus.SetMetrics(
                    new CardMetricItem { Label = T("ui.research.theory", "Theory"), ValueText = $"{th * 100f:F0}%", Progress01 = th, Tone = CardBarTone.Blue },
                    new CardMetricItem { Label = T("ui.research.practice", "Trial"), ValueText = $"{ex * 100f:F0}%", Progress01 = ex, Tone = CardBarTone.Green });
                _cardScratch.Add(cPapyrus);

                var cBronze = new GameplayCardItem
                {
                    Id = "pop_metallurgy",
                    PortraitKey = CardPortraitCatalog.PopMetallurgy,
                    Title = T("ui.research.adopt_tech", "Bronze Casting Standard"),
                    StatusText = T("card.status.ready", "Standard Ready"),
                    StatusColor = new Color(0.72f, 0.48f, 0.14f, 1f),
                    CostOrTag = T("card.realm.metallurgy", "Metallurgy"),
                    Description = T("card.realm.metal_desc", "Standardizes bellows furnaces and tin-bronze alloys for stronger chisels and spears."),
                    ShowProgress = true,
                    Progress01 = ex,
                    ProgressTone = CardBarTone.Yellow,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("ui.research.adopt_tech", "Adopt Standard"),
                        Interactable = true,
                        Execute = () =>
                        {
                            ExecuteAdoptTech();
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                        }
                    }
                };
                cBronze.SetMetrics(
                    new CardMetricItem { Label = T("ui.research.practice", "Trial"), ValueText = $"{ex * 100f:F0}%", Progress01 = ex, Tone = CardBarTone.Yellow });
                _cardScratch.Add(cBronze);

                // Interactive Bronze Age Tech Tree Cards (Prerequisites + Live Commission + Effects)
                if (world.Technologies != null)
                {
                    int techCardsShown = 0;
                    for (int t = 0; t < world.Technologies.Count && techCardsShown < 6; t++)
                    {
                        var tech = world.Technologies[t];
                        if (tech == null || tech.KingdomId != _presentation.PlayerKingdomId) continue;

                        bool unlocked = tech.CanManufacture;
                        bool prereqMet = tech.ArePrerequisitesMet(world.Technologies);
                        ResearchProject activeProj = null;
                        for (int rpIdx = 0; rpIdx < world.ResearchProjects.Count; rpIdx++)
                        {
                            if (world.ResearchProjects[rpIdx].ProjectId == tech.TechnologyId && !world.ResearchProjects[rpIdx].IsCompleted)
                            {
                                activeProj = world.ResearchProjects[rpIdx];
                                break;
                            }
                        }

                        // Prioritize actionable / active / unlocked summary cards
                        if (!unlocked && !prereqMet && activeProj == null && techCardsShown >= 4) continue;

                        string tName = LocalizeSimText(tech.Identifier);
                        float tProg = unlocked ? 1f : (activeProj != null && activeProj.RequiredTheoreticalProgress > 0f
                            ? Mathf.Clamp01(activeProj.AccumulatedTheoreticalProgress / activeProj.RequiredTheoreticalProgress)
                            : 0f);
                        string statusTxt = unlocked
                            ? T("card.tech.unlocked", "Unlocked")
                            : (activeProj != null ? $"{tProg * 100f:F0}% {T("card.status.active", "Researching")}" : (prereqMet ? T("card.status.ready", "Available") : T("card.tech.locked", "Prereq Locked")));
                        string descTxt = !prereqMet && tech.PrerequisiteTechId > 0
                            ? $"{T("card.tech.requires", "Requires")}: {LocalizeTechId(world, tech.PrerequisiteTechId)}"
                            : LocalizeTechEffectSummary(tech.TechnologyId, isRtl);

                        ushort capturedTechId = tech.TechnologyId;
                        bool canCommission = !unlocked && prereqMet && activeProj == null && treasury >= 80f;
                        var cTech = new GameplayCardItem
                        {
                            Id = $"tech_{tech.TechnologyId}",
                            PortraitKey = tech.Domain == ResearchDomain.MetallurgyAndAlloying ? CardPortraitCatalog.PopMetallurgy : CardPortraitCatalog.PopPapyrus,
                            Title = tName,
                            StatusText = statusTxt,
                            StatusColor = unlocked ? BronzeAgeTheme.SuccessInk : (activeProj != null || prereqMet ? BronzeAgeTheme.InfoInk : BronzeAgeTheme.WarningInk),
                            CostOrTag = unlocked ? T("card.tech.active_bonus", "Active Bonus") : D(80f),
                            Description = descTxt,
                            ShowProgress = true,
                            Progress01 = tProg,
                            ProgressTone = unlocked ? CardBarTone.Green : CardBarTone.Blue,
                            CanAfford = unlocked || canCommission,
                            PrimaryAction = new GameplayCardAction
                            {
                                ButtonLabel = unlocked ? T("card.tech.unlocked", "Adopted") : (activeProj != null ? T("card.status.active", "In Progress") : $"{T("card.tech.commission", "Research")} ({D(80f)})"),
                                Interactable = canCommission,
                                Execute = () => ExecuteCommissionTech(capturedTechId, 80f)
                            }
                        };
                        _cardScratch.Add(cTech);
                        techCardsShown++;
                    }
                }
            }

            _realmCards.SetItems(_cardScratch, isRtl, RefreshActiveDrawer);
        }

        // -------------------------------------------------------------------------
        // 4. MILITARY & ARMIES VISUAL CARDS
        // -------------------------------------------------------------------------
        private void RefreshMilitaryCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || world.Formations == null || world.Formations.Count == 0 || _militaryCards == null) return;

            int idx = 0;
            for (int i = 0; i < world.Formations.Count; i++)
            {
                if (world.Formations[i].FormationId == _inspectedFormationId) { idx = i; break; }
            }
            var f = world.Formations[idx];
            _inspectedFormationId = f.FormationId;

            float treasury = GetPlayerTreasury();
            bool fortified = _presentation.LivingWorld?.Military?.Formations != null
                && _presentation.LivingWorld.Military.Formations.TryGetValue(f.FormationId, out var milDesc)
                && milDesc.IsFortifiedCamp;

            SetLabel(_cardMilBanner,
                FormatDynamic($"{LocalizedFormationName(f.Name, f.FormationId)} ({idx + 1}/{world.Formations.Count}) — {f.TotalHeadcount} {T("ui.military.soldiers", "Troops")}", 48),
                TextAnchor.MiddleCenter);

            _cardScratch.Clear();

            // Card 1: Royal Guard / Command Overview
            float combatPower01 = Mathf.Clamp01(f.CalculateEffectiveCombatPower() / 450f);
            var cGuard = new GameplayCardItem
            {
                Id = "mil_guard",
                PortraitKey = CardPortraitCatalog.MilGuard,
                Title = T("card.mil.guard_title", "Royal Guard & Command"),
                StatusText = $"{f.VeteransCount} {T("ui.military.veterans", "Vets")}",
                StatusColor = new Color(0.18f, 0.48f, 0.22f, 1f),
                CostOrTag = $"{f.TotalHeadcount} {T("ui.military.soldiers", "Troops")}",
                Description = T("card.mil.guard_desc", "Standing Medjay and royal household detachment protecting Nile strongholds."),
                ShowProgress = true,
                Progress01 = f.Morale,
                ProgressTone = CardBarTone.Green,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.military.focus", "Focus Camp"),
                    Interactable = true,
                    Execute = FocusSelectedFormation
                },
                SecondaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("card.mil.next_regiment", "Next Regiment"),
                    Interactable = world.Formations.Count > 1,
                    IsPrimary = false,
                    Execute = () => StepFormation(+1)
                }
            };
            cGuard.SetMetrics(
                new CardMetricItem { Label = T("ui.military.morale", "Morale"), ValueText = $"{f.Morale * 100f:F0}%", Progress01 = f.Morale, Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("ui.military.readiness", "Ready"), ValueText = $"{f.TrainingReadiness * 100f:F0}%", Progress01 = f.TrainingReadiness, Tone = CardBarTone.Blue },
                new CardMetricItem { Label = T("card.mil.cohesion", "Cohesion"), ValueText = $"{f.Cohesion * 100f:F0}%", Progress01 = f.Cohesion, Tone = CardBarTone.Yellow });
            _cardScratch.Add(cGuard);

            // Card 2: Nile Spearmen Levy (Recruit)
            var cInfantry = new GameplayCardItem
            {
                Id = "mil_infantry",
                PortraitKey = CardPortraitCatalog.MilInfantry,
                Title = T("ui.military.recruit", "Recruit Spearmen (+25)"),
                StatusText = $"{f.RecruitsCount} {T("ui.military.recruits", "Recruits")}",
                StatusColor = new Color(0.24f, 0.48f, 0.22f, 1f),
                CostOrTag = DebenFull(100f),
                Description = T("card.mil.infantry_desc", "Enlist Bronze-tipped spearmen and shield bearers into active service from city levies."),
                ShowProgress = true,
                Progress01 = Mathf.Clamp01(f.TotalHeadcount / 500f),
                ProgressTone = CardBarTone.Green,
                CanAfford = treasury >= 100f,
                LockOrCostReason = treasury < 100f ? T("card.need_100_deben", "Requires 100 Deben") : string.Empty,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.military.recruit_btn", "Enlist +25 Spearmen (100 Deben)"),
                    Interactable = treasury >= 100f,
                    PreviewFactory = () => MakePreview(
                        new RecruitSoldiersCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, f.FormationId, 25),
                        T("ui.military.recruit", "Recruit Spearmen (+25)"),
                        T("prev.mil.rec_eff", "Enlists +25 Bronze-tipped spearmen into garrison ranks."),
                        T("prev.mil.rec_risk", "New levies lower average drill until trained."),
                        T("prev.time.now", "Immediate")),
                    Execute = () =>
                    {
                        ExecuteRecruitSoldiers();
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.MilitaryFormation, f.FormationId);
                    }
                }
            };
            cInfantry.SetMetrics(
                new CardMetricItem { Label = T("ui.military.soldiers", "Headcount"), ValueText = $"{f.TotalHeadcount}", Progress01 = Mathf.Clamp01(f.TotalHeadcount / 500f), Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("ui.settlement.treasury", "Treasury"), ValueText = D(treasury), Progress01 = Mathf.Clamp01(treasury / 300f), Tone = CardBarTone.Yellow });
            _cardScratch.Add(cInfantry);

            // Card 3: Drill Grounds
            var cDrill = new GameplayCardItem
            {
                Id = "mil_drill",
                PortraitKey = CardPortraitCatalog.MilDrill,
                Title = T("ui.military.drill", "Regimental Drill Grounds"),
                StatusText = $"{f.TrainingReadiness * 100f:F0}% {T("ui.military.readiness", "Ready")}",
                StatusColor = new Color(0.20f, 0.44f, 0.64f, 1f),
                CostOrTag = T("card.mil.drill_cost", "14-Day Drill"),
                Description = T("card.mil.drill_desc", "Fourteen-day shield wall and spear maneuvers improving unit cohesion and discipline."),
                ShowProgress = true,
                Progress01 = f.TrainingReadiness,
                ProgressTone = CardBarTone.Blue,
                CanAfford = true,
                LockOrCostReason = string.Empty,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.military.drill_btn", "14-Day Shield & Spear Drill (+15%)"),
                    Interactable = true,
                    PreviewFactory = () => MakePreview(
                        new TrainRegimentCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, f.FormationId, 14),
                        T("ui.military.drill", "Regimental Drill Grounds"),
                        T("prev.mil.drill_eff", "Raises formation readiness and shield-wall cohesion."),
                        T("prev.mil.drill_risk", "Tires unit briefly while drilling 14 days."),
                        T("prev.time.14d", "14 days")),
                    Execute = () =>
                    {
                        ExecuteTrainRegiment();
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.MilitaryFormation, f.FormationId);
                    }
                }
            };
            cDrill.SetMetrics(
                new CardMetricItem { Label = T("ui.military.readiness", "Drill"), ValueText = $"{f.TrainingReadiness * 100f:F0}%", Progress01 = f.TrainingReadiness, Tone = CardBarTone.Blue },
                new CardMetricItem { Label = T("ui.military.trained", "Trained"), ValueText = $"{f.TrainedSoldiersCount}", Progress01 = Mathf.Clamp01(f.TrainedSoldiersCount / (float)Mathf.Max(1, f.TotalHeadcount)), Tone = CardBarTone.Green });
            _cardScratch.Add(cDrill);

            // Card 4: Fortifications & Gate Watch
            var cFort = new GameplayCardItem
            {
                Id = "mil_fort",
                PortraitKey = CardPortraitCatalog.MilFort,
                Title = T("ui.military.fortify", "Border Palisade & Watch"),
                StatusText = fortified ? T("card.mil.fortified", "Fortified") : T("card.mil.field_camp", "Open Camp"),
                StatusColor = fortified ? new Color(0.18f, 0.50f, 0.22f, 1f) : new Color(0.70f, 0.46f, 0.14f, 1f),
                CostOrTag = DebenFull(140f),
                Description = T("card.mil.fort_desc", "Raise fortified mudbrick towers and defensive ditches along Sinai and river approaches."),
                ShowProgress = true,
                Progress01 = fortified ? 1f : 0.35f,
                ProgressTone = CardBarTone.Yellow,
                CanAfford = treasury >= 140f,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = $"{T("ui.military.fortify", "Fortify Camp")} ({D(140f)})",
                    Interactable = treasury >= 140f,
                    PreviewFactory = () => MakePreview(
                        new EstablishFortificationCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 140f),
                        T("ui.military.fortify", "Fortify Border Camp"),
                        T("prev.mil.fort_eff", "Raises mudbrick watchtowers, defensive ditches & battle alert."),
                        T("prev.mil.fort_risk", "Draws 140 Deben silver from royal vaults."),
                        T("prev.time.now", "Immediate")),
                    Execute = () =>
                    {
                        ExecuteFortifyCamp();
                        _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.MilitaryFormation, f.FormationId);
                    }
                }
            };
            cFort.SetMetrics(
                new CardMetricItem { Label = T("ui.military.morale", "Morale"), ValueText = $"{f.Morale * 100f:F0}%", Progress01 = f.Morale, Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("card.cost", "Cost"), ValueText = D(140f), Progress01 = Mathf.Clamp01(treasury / 140f), Tone = CardBarTone.Yellow });
            _cardScratch.Add(cFort);

            // Card 5: Chariotry & Scouts
            var cChariot = new GameplayCardItem
            {
                Id = "mil_chariot",
                PortraitKey = CardPortraitCatalog.MilChariot,
                Title = T("card.mil.chariot_title", "Chariotry & Desert Scouts"),
                StatusText = $"{f.EquippedChariotsCount} {T("card.mil.chariots", "Chariots")}",
                StatusColor = new Color(0.68f, 0.46f, 0.14f, 1f),
                CostOrTag = LocalizedSettlementName(f.SettlementId),
                Description = T("card.mil.chariot_desc", "Fast horse-drawn reconnaissance detachments shielding caravan routes and border passes."),
                ShowProgress = true,
                Progress01 = combatPower01,
                ProgressTone = CardBarTone.Yellow,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("ui.military.focus", "Focus Camp"),
                    Interactable = true,
                    Execute = FocusSelectedFormation
                }
            };
            cChariot.SetMetrics(
                new CardMetricItem { Label = T("card.mil.power", "Power"), ValueText = $"{f.CalculateEffectiveCombatPower():F0}", Progress01 = combatPower01, Tone = CardBarTone.Yellow },
                new CardMetricItem { Label = T("ui.military.morale", "Morale"), ValueText = $"{f.Morale * 100f:F0}%", Progress01 = f.Morale, Tone = CardBarTone.Green });
            _cardScratch.Add(cChariot);

            // Card 6: Military Supply Chain & Garrison Mobilization
            var cMilChain = new GameplayCardItem
            {
                Id = "mil_chain",
                PortraitKey = CardPortraitCatalog.MilBarracks,
                Title = T("card.mil.chain_title", "Levy -> Drill -> Garrison -> Border"),
                StatusText = f.TrainingReadiness >= 0.70f ? T("card.mil.combat_ready", "Ready") : T("card.warn.needs_drill", "Needs Drill"),
                StatusColor = f.TrainingReadiness >= 0.70f ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.WarningInk,
                CostOrTag = T("card.chain.tag", "Supply Chain"),
                Description = T("card.mil.chain_desc", "Municipal population supplies recruits; Sinai bronze equips spears; grain granaries sustain full mobilization."),
                ShowProgress = true,
                Progress01 = f.TrainingReadiness,
                ProgressTone = CardBarTone.Blue,
                PrimaryAction = new GameplayCardAction
                {
                    ButtonLabel = T("card.mil.mobilize", "Mobilize Garrison"),
                    Interactable = true,
                    PreviewFactory = () => MakePreview(
                        new MobilizeGarrisonCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, f.SettlementId, true),
                        T("card.mil.mobilize", "Mobilize City Garrison"),
                        T("prev.mil.mob_eff", "Raises regional guard readiness and border patrol vigilance."),
                        T("prev.mil.mob_risk", "Increases daily rations while garrison stands mobilized."),
                        T("prev.time.now", "Immediate")),
                    Execute = () => ExecuteMobilizeGarrison(f.SettlementId)
                },
                SecondaryAction = IsOverlayLensUnlocked(MapLayerType.Military, world.Progression) ? new GameplayCardAction
                {
                    ButtonLabel = T("ui.overlay.mil", "Military Map Layer"),
                    Interactable = true,
                    IsPrimary = false,
                    Execute = () => SelectOverlayLens(MapLayerType.Military)
                } : null
            };
            cMilChain.SetMetrics(
                new CardMetricItem { Label = T("ui.military.soldiers", "Armed"), ValueText = $"{f.TotalHeadcount}", Progress01 = Mathf.Clamp01(f.TotalHeadcount / 500f), Tone = CardBarTone.Green },
                new CardMetricItem { Label = T("card.mil.gear", "Bronze Arms"), ValueText = $"{f.EquippedWeaponsCount}", Progress01 = Mathf.Clamp01(f.EquippedWeaponsCount / 400f), Tone = CardBarTone.Yellow });
            _cardScratch.Add(cMilChain);

            _militaryCards.SetItems(_cardScratch, LocalizationManager.Instance.IsRTL, RefreshActiveDrawer);
        }

        // -------------------------------------------------------------------------
        // 5. COMMERCE & DIPLOMACY VISUAL CARDS
        // -------------------------------------------------------------------------
        private void RefreshCommerceCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || _commerceCards == null) return;

            bool isRtl = LocalizationManager.Instance.IsRTL;
            bool diploOpen = IsFeatureOpen(FeatureUnlockId.DiplomacyAndEnvoys);
            if (!diploOpen) _commShowDiplo = false;
            if (_commTabDiploBtn != null) _commTabDiploBtn.gameObject.SetActive(diploOpen);

            SetLabel(_commTabTradeBtn, FormatDynamic(T("ui.commerce.tab_trade", "Trade & Market"), 26), TextAnchor.MiddleCenter);
            SetLabel(_commTabDiploBtn, FormatDynamic(T("ui.commerce.tab_diplo", "Foreign Diplomacy"), 26), TextAnchor.MiddleCenter);
            if (_commTabTradeBtn != null) _commTabTradeBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(diploOpen ? (isRtl ? 182f : -182f) : 0f, -110f);
            if (_commTabDiploBtn != null) _commTabDiploBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(isRtl ? -182f : 182f, -110f);
            HighlightFilterPill(_commTabTradeBtn, !_commShowDiplo);
            HighlightFilterPill(_commTabDiploBtn, _commShowDiplo);

            _presentation.EconomyDashboard?.Refresh(world);
            _presentation.WorldAffairs?.Refresh(world);

            float treasury = GetPlayerTreasury();
            var mkt = world.GetMarket(_inspectedSettlementId);
            float wheatStock = 0f, wheatPrice = 1.0f, copperPrice = 4.2f, cedarPrice = 6.0f;
            if (mkt != null)
            {
                if (mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wr)) { wheatStock = wr.CurrentStock; wheatPrice = wr.LastSpotPrice; }
                if (mkt.TryGetRecord(CommodityType.CopperIngot, out var cr)) copperPrice = cr.LastSpotPrice;
                if (mkt.TryGetRecord(CommodityType.CedarTimber, out var trRec)) cedarPrice = trRec.LastSpotPrice;
            }
            int activeVessels = _presentation.LivingWorld?.Maritime?.Vessels?.Count ?? 4;
            float polityGranary = world.GetPolity(_presentation.PlayerKingdomId)?.GranaryGrainTons ?? wheatStock;

            _cardScratch.Clear();

            if (!_commShowDiplo)
            {
                // Card 1: Byblos Cedar Sea Voyage
                var cByblos = new GameplayCardItem
                {
                    Id = "trd_voyage",
                    PortraitKey = CardPortraitCatalog.TrdVoyage,
                    Title = T("ui.trade.byblos_short", "Byblos Cedar Fleet"),
                    StatusText = "+" + DebenFull(540f),
                    StatusColor = polityGranary >= 220f ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.76f, 0.28f, 0.22f, 1f),
                    CostOrTag = Tons(220f) + " " + T("card.ag.stock", "Grain"),
                    Description = T("card.trd.byblos_desc", "Dispatch sea-going merchant fleet to Byblos trading surplus Nile wheat for prized Levant cedar."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(polityGranary / 220f),
                    ProgressTone = polityGranary >= 220f ? CardBarTone.Green : CardBarTone.Red,
                    CanAfford = polityGranary >= 220f,
                    LockOrCostReason = polityGranary < 220f ? T("card.trd.need_220t", "Needs 220t Emmer Grain surplus") : string.Empty,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = $"{T("card.trd.sail_byblos", "Sail to Byblos")} (+{D(540f)})",
                        Interactable = polityGranary >= 220f,
                        PreviewFactory = () => MakePreview(
                            new DispatchTradeCaravanCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 220f, 540f),
                            T("ui.trade.byblos_short", "Byblos Cedar Fleet"),
                            T("prev.trd.byblos_eff", "Exports 220t grain & imports +540 Deben silver value."),
                            T("prev.trd.byblos_risk", "Check granary buffer before exporting large grain cargoes."),
                            T("prev.time.15d", "~15 days voyage")),
                        Execute = () =>
                        {
                            ExecuteTradeCaravan(3, 220f, 540f);
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.TradeRoute, 1);
                        }
                    },
                    SecondaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.trd.focus_byblos", "View Coast"),
                        Interactable = true,
                        IsPrimary = false,
                        Execute = () => FocusCity(3)
                    }
                };
                cByblos.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.granary", "Granary"), ValueText = Tons(polityGranary), Progress01 = Mathf.Clamp01(polityGranary / 500f), Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.trd.cedar", "Cedar"), ValueText = D(cedarPrice), Progress01 = 0.72f, Tone = CardBarTone.Green });
                _cardScratch.Add(cByblos);

                // Card 2: Sinai Copper Caravan
                var cSinai = new GameplayCardItem
                {
                    Id = "trd_caravan",
                    PortraitKey = CardPortraitCatalog.TrdCaravan,
                    Title = T("ui.trade.sinai_short", "Sinai Copper Caravan"),
                    StatusText = "+" + DebenFull(280f),
                    StatusColor = polityGranary >= 80f ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.76f, 0.28f, 0.22f, 1f),
                    CostOrTag = Tons(80f) + " " + T("card.ag.stock", "Grain"),
                    Description = T("card.trd.sinai_desc", "Overland desert caravan provisioning Timna miners with grain in exchange for smelted copper."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(polityGranary / 80f),
                    ProgressTone = polityGranary >= 80f ? CardBarTone.Green : CardBarTone.Red,
                    CanAfford = polityGranary >= 80f,
                    LockOrCostReason = polityGranary < 80f ? T("card.trd.need_80t", "Needs 80t Emmer Grain") : string.Empty,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = $"{T("card.trd.send_sinai", "Send Caravan")} (+{D(280f)})",
                        Interactable = polityGranary >= 80f,
                        PreviewFactory = () => MakePreview(
                            new DispatchTradeCaravanCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 80f, 280f),
                            T("ui.trade.sinai_short", "Sinai Copper Caravan"),
                            T("prev.trd.sinai_eff", "Exports 80t grain to Timna miners for +280 Deben copper yield."),
                            T("prev.trd.sinai_risk", "Smaller cargo load ideal when reserves are tight."),
                            T("prev.time.10d", "~10 days overland")),
                        Execute = () =>
                        {
                            ExecuteTradeCaravan(4, 80f, 280f);
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, 4);
                        }
                    },
                    SecondaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.trd.focus_sinai", "View Timna"),
                        Interactable = true,
                        IsPrimary = false,
                        Execute = () => FocusCity(4)
                    }
                };
                cSinai.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.granary", "Granary"), ValueText = Tons(polityGranary), Progress01 = Mathf.Clamp01(polityGranary / 500f), Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.trd.copper", "Copper"), ValueText = D(copperPrice), Progress01 = 0.65f, Tone = CardBarTone.Blue });
                _cardScratch.Add(cSinai);

                // Card 3: Municipal Bazaar Charter
                var cBazaar = new GameplayCardItem
                {
                    Id = "trd_bazaar",
                    PortraitKey = CardPortraitCatalog.TrdBazaar,
                    Title = T("ui.commerce.market_short", "Charter City Bazaar"),
                    StatusText = T("card.status.ready", "Open"),
                    StatusColor = new Color(0.64f, 0.44f, 0.14f, 1f),
                    CostOrTag = DebenFull(100f),
                    Description = T("card.con.market_desc", "Expands waterfront merchant stalls and price stability across local food and tools."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(treasury / 100f),
                    ProgressTone = CardBarTone.Yellow,
                    CanAfford = treasury >= 100f,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = $"{T("ui.commerce.market_short", "Charter Bazaar")} ({D(100f)})",
                        Interactable = treasury >= 100f,
                        PreviewFactory = () => MakePreview(
                            new EstablishMarketplaceCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedSettlementId, 100f),
                            T("ui.commerce.market_short", "Charter City Bazaar"),
                            T("prev.trd.mkt_eff", "Expands waterfront merchant stalls & tariff receipts."),
                            T("prev.trd.mkt_risk", "Deducts 100 Deben founding capital from treasury."),
                            T("prev.time.now", "Immediate")),
                        Execute = () =>
                        {
                            ExecuteEstablishMarket();
                            _legacy?.TriggerDomainPhysicalFeedback(SelectionEntityType.Settlement, _inspectedSettlementId);
                        }
                    }
                };
                cBazaar.SetMetrics(
                    new CardMetricItem { Label = T("ui.settlement.treasury", "Treasury"), ValueText = D(treasury), Progress01 = Mathf.Clamp01(treasury / 400f), Tone = CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.trd.wheat_price", "Grain Spot"), ValueText = D(wheatPrice), Progress01 = Mathf.Clamp01(wheatPrice / 3f), Tone = CardBarTone.Blue });
                _cardScratch.Add(cBazaar);

                // Card 4: Nile River Fleet
                var cFleet = new GameplayCardItem
                {
                    Id = "trd_fleet",
                    PortraitKey = CardPortraitCatalog.TrdFleet,
                    Title = T("card.trd.fleet_title", "Royal Nile River Fleet"),
                    StatusText = $"{activeVessels} {T("card.trd.vessels", "Vessels")}",
                    StatusColor = new Color(0.18f, 0.46f, 0.66f, 1f),
                    CostOrTag = T("card.trd.river_active", "Cruising"),
                    Description = T("card.trd.fleet_desc", "Feluccas, grain barges, and warships ferrying cargo between Thebes, Memphis, and Per-Ramses."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(activeVessels / 6f),
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.locate_map", "View Nile Harbor"),
                        Interactable = true,
                        Execute = () => FocusCity(1)
                    },
                    SecondaryAction = IsOverlayLensUnlocked(MapLayerType.Trade, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = T("ui.overlay.trade", "Trade Map Layer"),
                        Interactable = true,
                        IsPrimary = false,
                        Execute = () => SelectOverlayLens(MapLayerType.Trade)
                    } : null
                };
                cFleet.SetMetrics(
                    new CardMetricItem { Label = T("card.trd.vessels", "Active Ships"), ValueText = $"{activeVessels}", Progress01 = Mathf.Clamp01(activeVessels / 8f), Tone = CardBarTone.Blue });
                _cardScratch.Add(cFleet);

                // Card 5: Trade Route Comparison (Maritime Cedar vs Overland Copper)
                var cCompareTrade = new GameplayCardItem
                {
                    Id = "trd_compare",
                    PortraitKey = CardPortraitCatalog.TrdDock,
                    Title = T("card.trd.compare_title", "Trade Corridors Comparison"),
                    StatusText = $"2.45 {T("card.trd.vs", "vs")} 3.50 {T("card.trd.deben_per_ton", "d/t")}",
                    StatusColor = BronzeAgeTheme.StatusInfo,
                    CostOrTag = T("card.compare.tag", "Route Analysis"),
                    Description = T("card.trd.compare_desc", "Byblos Sea Fleet brings +540d per 220t grain (2.45 d/t, high bulk). Sinai Caravan earns +280d per 80t (3.50 d/t, low reserve risk)."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(polityGranary / 220f),
                    ProgressTone = CardBarTone.Yellow,
                    PrimaryAction = IsOverlayLensUnlocked(MapLayerType.Trade, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = T("ui.overlay.trade", "Highlight Routes"),
                        Interactable = true,
                        Execute = () => SelectOverlayLens(MapLayerType.Trade)
                    } : null
                };
                cCompareTrade.SetMetrics(
                    new CardMetricItem { Label = T("ui.trade.byblos_short", "Byblos"), ValueText = $"{Tons(220f)} -> +{D(540f)}", Progress01 = Mathf.Clamp01(polityGranary / 220f), Tone = CardBarTone.Blue },
                    new CardMetricItem { Label = T("ui.trade.sinai_short", "Sinai"), ValueText = $"{Tons(80f)} -> +{D(280f)}", Progress01 = Mathf.Clamp01(polityGranary / 80f), Tone = CardBarTone.Green });
                _cardScratch.Add(cCompareTrade);

                // Card 6: National Economic Trends, Deltas & Physical Warehouse Capacity
                var nd = _presentation.EconomyDashboard?.NationalDashboard;
                string tDelta = _deltaTreasury >= 0 ? $"+{D(_deltaTreasury)}" : D(_deltaTreasury);
                string gDelta = _deltaGranary >= 0 ? $"+{Tons(_deltaGranary)}" : Tons(_deltaGranary);
                float storedTotal = 0f, storageCap = 0f;
                if (world.Trade?.Storages != null)
                {
                    for (int st = 0; st < world.Trade.Storages.Count; st++)
                    {
                        var sf = world.Trade.Storages[st];
                        if (sf.SettlementId == _inspectedSettlementId || sf.KingdomId == _presentation.PlayerKingdomId)
                        {
                            storedTotal += sf.TotalStoredTons;
                            storageCap += sf.CapacityTons;
                        }
                    }
                }
                bool warehouseTight = storageCap > 0f && (storedTotal / storageCap) > 0.88f;
                bool grainTight = polityGranary < 150f;
                DrawerTab econTargetTab = grainTight ? DrawerTab.Farmland : DrawerTab.Construction;
                var cEconTrend = new GameplayCardItem
                {
                    Id = "trd_econ",
                    PortraitKey = CardPortraitCatalog.TrdBazaar,
                    Title = T("card.econ.dashboard_title", "Kingdom Economy & Storage"),
                    StatusText = grainTight ? T("card.warn.low_silo", "Grain Bottleneck") : (warehouseTight ? T("card.warn.silo_full", "Storage Near Full") : $"{tDelta} · {gDelta}"),
                    StatusColor = (grainTight || warehouseTight) ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                    CostOrTag = storageCap > 0f ? $"{storedTotal:F0}/{Tons(storageCap)}" : (nd != null ? $"{T("card.trd.gdp", "GDP")} {D(nd.GrossDomesticProductDeben)}" : DebenFull(treasury)),
                    Description = grainTight
                        ? T("card.econ.warn_grain", "Royal silo buffer fell below 150t! Sow fields and open sluice canals before trade or famine hits.")
                        : T("card.econ.ok_desc", "Net treasury & grain deltas reflect tax receipts, active shipments, wages, and warehouse capacity."),
                    ShowProgress = true,
                    Progress01 = storageCap > 0f ? Mathf.Clamp01(storedTotal / storageCap) : Mathf.Clamp01(polityGranary / 1000f),
                    ProgressTone = (grainTight || warehouseTight) ? CardBarTone.Red : CardBarTone.Green,
                    PrimaryAction = IsDrawerUnlocked(econTargetTab, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = grainTight ? T("card.chr.inspect_farms", "Fix Grain in Farmland") : T("card.con.upgrade_civic", "Expand Silos"),
                        Interactable = true,
                        Execute = () => OpenDrawer(econTargetTab)
                    } : null,
                    SecondaryAction = IsOverlayLensUnlocked(MapLayerType.Economy, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = T("ui.overlay.econ", "Economy Map Layer"),
                        Interactable = true,
                        IsPrimary = false,
                        Execute = () => SelectOverlayLens(MapLayerType.Economy)
                    } : null
                };
                cEconTrend.SetMetrics(
                    new CardMetricItem { Label = T("card.econ.delta_silver", "Treasury Delta"), ValueText = tDelta, Progress01 = Mathf.Clamp01(treasury / 1200f), Tone = _deltaTreasury >= 0 ? CardBarTone.Green : CardBarTone.Red },
                    new CardMetricItem { Label = T("card.econ.delta_grain", "Granary Delta"), ValueText = gDelta, Progress01 = Mathf.Clamp01(polityGranary / 1000f), Tone = grainTight ? CardBarTone.Red : CardBarTone.Yellow },
                    new CardMetricItem { Label = T("card.econ.warehouse", "Warehouse"), ValueText = storageCap > 0f ? $"{storedTotal:F0}/{Tons(storageCap)}" : T("card.status.ok", "OK"), Progress01 = storageCap > 0f ? Mathf.Clamp01(storedTotal / storageCap) : 0.5f, Tone = warehouseTight ? CardBarTone.Red : CardBarTone.Blue });
                _cardScratch.Add(cEconTrend);

                // Card 7: Guided Multi-Step Trade Route Planner (Destination, Commodity, Transport, Capacity, Cost, Risk)
                CommodityType[] exportOpts =
                {
                    CommodityType.GrainEmmerWheat, CommodityType.WheatFlour, CommodityType.LinenTextiles,
                    CommodityType.Pottery, CommodityType.PapyrusGoods, CommodityType.BronzeIngot
                };
                CommodityType chosenCommodity = exportOpts[_routeCargoIndex % exportOpts.Length];
                TransportMode[] modeOpts =
                {
                    TransportMode.CoastalMerchantGalley, TransportMode.NileRiverBarge, TransportMode.PackDonkey, TransportMode.OxCart
                };
                TransportMode chosenMode = _routeDestId == 3
                    ? TransportMode.CoastalMerchantGalley
                    : (_routeDestId == 4 ? TransportMode.PackDonkey : modeOpts[_routeModeIndex % modeOpts.Length]);
                float modeCap = CommandProcessor.GetTransportCapacityTons(chosenMode);
                float wCargo = Math.Min(modeCap, _routeDestId == 3 && !_routeSmallCargo ? 220f : 80f);
                float availOriginStock = CommandProcessor.GetSettlementDispatchableStock(world, world.GetPolity(_presentation.PlayerKingdomId), _routeOrigId, chosenCommodity);
                float transitCost = _routeDestId == 3 ? 25f : 12f;
                float routeRisk = _routeDestId == 4 ? 0.12f : 0.04f;
                float expectedSilver = (float)Math.Round(wCargo * (chosenCommodity == CommodityType.BronzeIngot ? 8.5f : (chosenCommodity == CommodityType.LinenTextiles ? 5.0f : 2.45f)), 0);
                if (chosenCommodity == CommodityType.GrainEmmerWheat) expectedSilver = _routeDestId == 3 && !_routeSmallCargo ? 540f : 280f;
                string commLabel = LocalizedCommodityName(chosenCommodity);
                string wTransport = chosenMode switch
                {
                    TransportMode.CoastalMerchantGalley => T("card.trd.transport_sea", "Cedar Barge Fleet"),
                    TransportMode.NileRiverBarge => T("card.trd.transport_barge", "Nile River Barge"),
                    TransportMode.OxCart => T("card.trd.transport_ox", "Heavy Ox Cart"),
                    _ => T("card.trd.transport_land", "Sinai Donkey Caravan")
                };
                bool canDispatchWizard = availOriginStock >= wCargo && treasury >= transitCost && _routeOrigId != _routeDestId;
                var cWizard = new GameplayCardItem
                {
                    Id = "trd_wizard",
                    PortraitKey = _routeDestId == 3 ? CardPortraitCatalog.TrdVoyage : CardPortraitCatalog.TrdCaravan,
                    Title = T("card.trd.wizard_title", "Guided Trade Route Setup"),
                    StatusText = $"{LocalizedSettlementName(_routeOrigId)} -> {LocalizedSettlementName(_routeDestId)}",
                    StatusColor = canDispatchWizard ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.DangerInk,
                    CostOrTag = $"{Tons(wCargo)} {commLabel} -> +{DebenFull(expectedSilver)}",
                    Description = $"{T("card.trd.step_trans", "Mode")}: {wTransport} ({wCargo:F0}/{Tons(modeCap)}) · {T("card.trd.cost_risk", "Cost/Risk")}: {D(transitCost)} / {routeRisk * 100f:F0}% · {T("card.trd.avail_orig", "Avail")}: {Tons(availOriginStock)}",
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(availOriginStock / Math.Max(1f, wCargo)),
                    ProgressTone = canDispatchWizard ? CardBarTone.Green : CardBarTone.Red,
                    CanAfford = canDispatchWizard,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = $"{T("card.trd.dispatch_route", "Launch Route")} (+{D(expectedSilver)})",
                        Interactable = canDispatchWizard,
                        PreviewFactory = () => MakePreview(
                            new DispatchGuidedCargoCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _routeOrigId, _routeDestId, chosenCommodity, wCargo, chosenMode, transitCost, expectedSilver, routeRisk),
                            $"{LocalizedSettlementName(_routeOrigId)} -> {LocalizedSettlementName(_routeDestId)}",
                            $"{wTransport}: {Tons(wCargo)} {commLabel} -> +{DebenFull(expectedSilver)} {T("card.trd.on_arrival", "on arrival")}",
                            $"{T("prev.trd.risk", "Deducts cargo at origin & transit fee now.")} ({routeRisk * 100f:F0}% {T("card.trd.risk_lbl", "risk")})",
                            _routeDestId == 3 ? T("prev.time.15d", "~10-15 days voyage") : T("prev.time.10d", "~8-12 days overland")),
                        Execute = () => ExecuteGuidedCargoShipment(_routeOrigId, _routeDestId, chosenCommodity, wCargo, chosenMode, transitCost, expectedSilver, routeRisk)
                    },
                    SecondaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.trd.cycle_route", "Change Route / Goods"),
                        Interactable = true,
                        IsPrimary = false,
                        Execute = CycleTradeRouteConfig
                    }
                };
                cWizard.SetMetrics(
                    new CardMetricItem { Label = T("card.trd.avail_orig", "Origin Stock"), ValueText = Tons(availOriginStock), Progress01 = Mathf.Clamp01(availOriginStock / Math.Max(1f, wCargo)), Tone = canDispatchWizard ? CardBarTone.Green : CardBarTone.Red },
                    new CardMetricItem { Label = T("card.trd.expected_gain", "On Arrival"), ValueText = DebenFull(expectedSilver), Progress01 = 0.85f, Tone = CardBarTone.Yellow });
                _cardScratch.Add(cWizard);

                // Card 8: Live Transit Shipment Tracker
                int inFlightCount = world.ActiveShipments.Count;
                string transitSummary = inFlightCount == 0
                    ? T("card.trd.no_transit", "No player or merchant shipments currently crossing Nile corridors.")
                    : $"{Tons(world.ActiveShipments[0].DispatchedQuantity)} {LocalizedCommodityName(world.ActiveShipments[0].Commodity)} ({world.ActiveShipments[0].Progress01 * 100f:F0}%) -> +{DebenFull(world.ActiveShipments[0].ExpectedSilverRevenueDeben)}";
                float leadProgress = inFlightCount > 0 ? world.ActiveShipments[0].Progress01 : 0f;
                var cTransit = new GameplayCardItem
                {
                    Id = "trd_active_cargo",
                    PortraitKey = CardPortraitCatalog.TrdFleet,
                    Title = T("card.trd.tracker_title", "Active Logistics & Shipments"),
                    StatusText = $"{inFlightCount} {T("card.trd.in_transit", "In Transit")}",
                    StatusColor = inFlightCount > 0 ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.InkMuted,
                    CostOrTag = inFlightCount > 0 ? $"{leadProgress * 100f:F0}%" : T("card.status.idle", "Docked"),
                    Description = transitSummary,
                    ShowProgress = true,
                    Progress01 = leadProgress,
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = IsOverlayLensUnlocked(MapLayerType.Trade, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = T("ui.overlay.trade", "Track on Map"),
                        Interactable = true,
                        Execute = () => SelectOverlayLens(MapLayerType.Trade)
                    } : null
                };
                _cardScratch.Add(cTransit);
            }
            else // Diplomacy Cards across real foreign kingdoms + Royal Envoy card
            {
                uint[] foreignIds = { 3, 2, 4 }; // Byblos, Per-Ramses, Timna/Sinai
                string[] portraitKeys = { CardPortraitCatalog.TrdVoyage, CardPortraitCatalog.TrdDock, CardPortraitCatalog.TrdCopper };
                for (int k = 0; k < foreignIds.Length; k++)
                {
                    uint fkId = foreignIds[k];
                    var fk = world.GetPolity(fkId);
                    var rel = world.Diplomacy?.FindRelationship(_presentation.PlayerKingdomId, fkId);
                    float trust = rel != null ? rel.Trust : 0.50f;
                    float respect = rel != null ? rel.Respect : 0.50f;
                    float hostil = rel != null ? rel.Hostility : 0.15f;

                    int treatyCount = 0;
                    if (world.Diplomacy?.Treaties != null)
                    {
                        for (int t = 0; t < world.Diplomacy.Treaties.Count; t++)
                        {
                            var tr = world.Diplomacy.Treaties[t];
                            if (tr != null && tr.IsActive && !tr.IsBroken &&
                                ((tr.SignatoryA == _presentation.PlayerKingdomId && tr.SignatoryB == fkId) ||
                                 (tr.SignatoryB == _presentation.PlayerKingdomId && tr.SignatoryA == fkId)))
                                treatyCount++;
                        }
                    }

                    uint capturedFk = fkId;
                    float pactDiscount = world.Diplomacy?.GetActiveTradeTariffDiscount(_presentation.PlayerKingdomId, fkId) ?? 0f;
                    var cKing = new GameplayCardItem
                    {
                        Id = $"diplo_k_{fkId}",
                        PortraitKey = portraitKeys[k],
                        Title = LocalizedForeignKingdom(fkId, fk?.Name),
                        StatusText = pactDiscount > 0f
                            ? $"{T("ui.diplo.trust", "Trust")} {trust * 100f:F0}% (-{pactDiscount * 100f:F0}% {T("card.diplo.tariff_lbl", "Tariff")})"
                            : $"{T("ui.diplo.trust", "Trust")} {trust * 100f:F0}%",
                        StatusColor = hostil > 0.45f ? new Color(0.80f, 0.28f, 0.22f, 1f) : new Color(0.18f, 0.50f, 0.24f, 1f),
                        CostOrTag = $"{treatyCount} {T("ui.diplo.treaties", "Pacts")}",
                        Description = T("card.diplo.desc", "Negotiate bilateral trade charters, alliances, or deliver ceremonial gifts to strengthen ties."),
                        ShowProgress = true,
                        Progress01 = trust,
                        ProgressTone = hostil > 0.45f ? CardBarTone.Red : CardBarTone.Green,
                        PrimaryAction = new GameplayCardAction
                        {
                            ButtonLabel = pactDiscount > 0f ? T("ui.diplo.renew_pact", "Expand Trade Accord") : T("ui.diplo.propose_pact", "Propose Trade Pact"),
                            Interactable = true,
                            PreviewFactory = () => MakePreview(
                                new NegotiateTradeAgreementCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, capturedFk, 0.15f),
                                T("ui.diplo.propose_pact", "Propose Trade Pact"),
                                T("prev.dip.pact_eff", "Enters formal bilateral commerce treaty with 15% tariff bonus."),
                                T("prev.dip.pact_risk", "Acceptance depends on bilateral trust and goodwill."),
                                T("prev.time.now", "Immediate")),
                            Execute = () =>
                            {
                                _inspectedForeignKingdomId = capturedFk;
                                ExecuteNegotiateTradePact(capturedFk, 0.15f);
                            }
                        },
                        SecondaryAction = new GameplayCardAction
                        {
                            ButtonLabel = $"{T("ui.diplo.gift", "Send Gift")} ({D(120f)})",
                            Interactable = treasury >= 120f,
                            IsPrimary = false,
                            PreviewFactory = () => MakePreview(
                                new SendDiplomaticGiftCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, capturedFk, 120f),
                                T("ui.diplo.gift", "Send Diplomatic Gift"),
                                T("prev.dip.gift_eff", "Dispatches 120 Deben goldwork gift to foreign court."),
                                T("prev.dip.gift_risk", "Raises trust before negotiating treaties or alliances."),
                                T("prev.time.now", "Immediate")),
                            Execute = () =>
                            {
                                _inspectedForeignKingdomId = capturedFk;
                                ExecuteSendGift();
                            }
                        }
                    };
                    cKing.SetMetrics(
                        new CardMetricItem { Label = T("ui.diplo.trust", "Trust"), ValueText = $"{trust * 100f:F0}%", Progress01 = trust, Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("ui.diplo.respect", "Respect"), ValueText = $"{respect * 100f:F0}%", Progress01 = respect, Tone = CardBarTone.Blue },
                        new CardMetricItem { Label = T("ui.diplo.hostility", "Hostile"), ValueText = $"{hostil * 100f:F0}%", Progress01 = hostil, Tone = CardBarTone.Red });
                    _cardScratch.Add(cKing);
                }

                // Diplomacy Envoy & Active Treaties Summary Card
                int activeTreatiesTotal = 0;
                if (world.Diplomacy?.Treaties != null)
                    for (int t = 0; t < world.Diplomacy.Treaties.Count; t++)
                        if (world.Diplomacy.Treaties[t] != null && world.Diplomacy.Treaties[t].IsActive && !world.Diplomacy.Treaties[t].IsBroken)
                            activeTreatiesTotal++;

                var cEnvoy = new GameplayCardItem
                {
                    Id = "diplo_envoy",
                    PortraitKey = CardPortraitCatalog.PopCourt,
                    Title = T("card.diplo.envoy_title", "Royal Envoys & Court Missions"),
                    StatusText = $"{activeTreatiesTotal} {T("card.diplo.active_pacts", "Active Pacts")}",
                    StatusColor = BronzeAgeTheme.InfoInk,
                    CostOrTag = LocalizeKingdomName(_inspectedForeignKingdomId),
                    Description = T("card.diplo.envoy_desc", "Dispatch Amarna-letter scribes to maintain royal brotherhood, deter raiding, and secure Levant cedar & Sinai turquoise lanes."),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(activeTreatiesTotal / 3f),
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = new GameplayCardAction
                    {
                        ButtonLabel = $"{T("card.diplo.send_envoy", "Dispatch Envoy")} -> {LocalizedSettlementName(_inspectedForeignKingdomId)}",
                        Interactable = true,
                        PreviewFactory = () => MakePreview(
                            new DispatchDiplomaticEnvoyCommand(0, _presentation.PlayerKingdomId, _presentation.PlayerKingdomId, world.Clock.CurrentDate, _inspectedForeignKingdomId, "Trade & Friendship Accord"),
                            T("card.diplo.send_envoy", "Dispatch Royal Envoy"),
                            T("prev.dip.envoy_eff", "Opens high-level diplomatic mission to strengthen trust & prestige."),
                            T("prev.dip.pact_risk", "Outcome develops over upcoming court letters."),
                            T("prev.time.15d", "~15 days mission")),
                        Execute = () => ExecuteSendEnvoy(_inspectedForeignKingdomId)
                    },
                    SecondaryAction = new GameplayCardAction
                    {
                        ButtonLabel = T("card.diplo.next_partner", "Next Kingdom"),
                        Interactable = true,
                        IsPrimary = false,
                        Execute = () => StepForeignKingdom(+1)
                    }
                };
                _cardScratch.Add(cEnvoy);
            }

            _commerceCards.SetItems(_cardScratch, isRtl, RefreshActiveDrawer);
        }

        // -------------------------------------------------------------------------
        // 6. CHRONICLE & CAUSAL WHY? VISUAL CARDS
        // -------------------------------------------------------------------------
        private void RefreshChronicleCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || _chronicleCards == null) return;

            bool isRtl = LocalizationManager.Instance.IsRTL;
            SetLabel(_chronTabHistoryBtn, FormatDynamic(T("ui.chron.tab_history", "Chronicle & Why"), 26), TextAnchor.MiddleCenter);
            SetLabel(_chronTabGoalsBtn, FormatDynamic(T("ui.chron.tab_goals", "Goals & Regions"), 26), TextAnchor.MiddleCenter);
            if (_chronTabHistoryBtn != null) _chronTabHistoryBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(isRtl ? 182f : -182f, -110f);
            if (_chronTabGoalsBtn != null) _chronTabGoalsBtn.GetComponent<RectTransform>().anchoredPosition = new Vector2(isRtl ? -182f : 182f, -110f);
            HighlightFilterPill(_chronTabHistoryBtn, !_chronShowGoals);
            HighlightFilterPill(_chronTabGoalsBtn, _chronShowGoals);

            _presentation.ChronicleBrowser?.Refresh(world);
            _cardScratch.Clear();

            if (!_chronShowGoals)
            {
                // Causal Why? Card 1: Grain & Flood Factors
                _presentation.CausalExplainer?.ExplainCommodityPriceChange(world, _inspectedSettlementId, CommodityType.GrainEmmerWheat);
                float devGrain = _presentation.CausalExplainer?.TotalDeltaPercentage ?? 0f;
                var grainCard = new GameplayCardItem
                {
                    Id = "chr_why_grain",
                    PortraitKey = CardPortraitCatalog.ChrFlood,
                    Title = T("ui.chronicle.why_grain", "Why? Grain & Flood"),
                    StatusText = $"{(devGrain >= 0 ? "+" : "")}{devGrain:F0}%",
                    StatusColor = new Color(0.20f, 0.46f, 0.64f, 1f),
                    CostOrTag = T("card.chr.causal", "Causal Analysis"),
                    Description = isRtl ? T("card.chr.grain_desc", "منسوب فيضان النيل الموسمي ورطوبة الأحواض ومخزون الصوامع.") : (_presentation.CausalExplainer?.DetailedNarrativeExplanation ?? T("card.chr.grain_desc", "Seasonal Nile inundation height, basin moisture, and granary reserve levels.")),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(0.5f + devGrain / 100f),
                    ProgressTone = CardBarTone.Blue,
                    PrimaryAction = IsFeatureOpen(FeatureUnlockId.FarmlandPanel) ? new GameplayCardAction
                    {
                        ButtonLabel = T("card.chr.inspect_farms", "Open Farmland"),
                        Interactable = true,
                        Execute = () => OpenDrawer(DrawerTab.Farmland)
                    } : null
                };
                AttachCausalMetrics(grainCard, _presentation.CausalExplainer?.Factors);
                _cardScratch.Add(grainCard);

                // Causal Why? Card 2: Crown Legitimacy Factors
                _presentation.CausalExplainer?.ExplainRulerLegitimacy(world, _presentation.PlayerKingdomId);
                float devLeg = _presentation.CausalExplainer?.TotalDeltaPercentage ?? 0f;
                var legCard = new GameplayCardItem
                {
                    Id = "chr_why_legit",
                    PortraitKey = CardPortraitCatalog.ChrDecree,
                    Title = T("ui.chronicle.why_legit", "Why? Crown Legitimacy"),
                    StatusText = $"{(devLeg >= 0 ? "+" : "")}{devLeg:F0}%",
                    StatusColor = new Color(0.68f, 0.48f, 0.14f, 1f),
                    CostOrTag = T("card.chr.causal", "Causal Analysis"),
                    Description = isRtl ? T("card.chr.legit_desc", "رعاية المعابد والأمن الغذائي واستقرار النظام والأطراف.") : (_presentation.CausalExplainer?.DetailedNarrativeExplanation ?? T("card.chr.legit_desc", "Temple patronage, civic food security, public order, and border stability.")),
                    ShowProgress = true,
                    Progress01 = Mathf.Clamp01(0.5f + devLeg / 100f),
                    ProgressTone = CardBarTone.Yellow,
                    PrimaryAction = IsDrawerUnlocked(DrawerTab.Realm, world.Progression) ? new GameplayCardAction
                    {
                        ButtonLabel = T("card.chr.inspect_court", "Open Royal Court"),
                        Interactable = true,
                        Execute = () => OpenDrawer(DrawerTab.Realm)
                    } : null
                };
                AttachCausalMetrics(legCard, _presentation.CausalExplainer?.Factors);
                _cardScratch.Add(legCard);

                // Recent Chronicle timeline events
                var events = _presentation.ChronicleBrowser?.FilteredEvents;
                if (events != null)
                {
                    for (int i = 0; i < events.Count && i < 6; i++)
                    {
                        var evt = events[i];
                        string portrait = evt.EventType switch
                        {
                            InternationalEventType.BattleCommenced or InternationalEventType.BattleConcluded or InternationalEventType.WarDeclared => CardPortraitCatalog.MilInfantry,
                            InternationalEventType.TradeCaravanDelivered or InternationalEventType.TradeCaravanDispatched => CardPortraitCatalog.TrdCaravan,
                            InternationalEventType.AidReliefDelivered or InternationalEventType.AidMissionDispatched => CardPortraitCatalog.AgWheat,
                            _ => CardPortraitCatalog.ChrChronicle
                        };
                        string arLine = FormatArabicChronicleLine(evt.EventType, evt.NarrativeSummary);
                        string title = isRtl
                            ? arLine
                            : (string.IsNullOrEmpty(evt.NarrativeSummary) ? evt.EventType.ToString() : evt.NarrativeSummary);
                        string yearStr = $"{Mathf.Abs(evt.OccurrenceDate.Year)} {T("ui.date.bce", "BCE")}";

                        var evCard = new GameplayCardItem
                        {
                            Id = $"chr_evt_{i}",
                            PortraitKey = portrait,
                            Title = title,
                            StatusText = yearStr,
                            StatusColor = new Color(0.45f, 0.30f, 0.14f, 1f),
                            CostOrTag = T("card.chr.record", "Royal Seal"),
                            Description = isRtl ? arLine : (evt.NarrativeSummary ?? title),
                            ShowProgress = false,
                            PrimaryAction = new GameplayCardAction
                            {
                                ButtonLabel = T("card.locate_map", "Focus Thebes"),
                                Interactable = true,
                                Execute = () => FocusCity(1)
                            }
                        };
                        _cardScratch.Add(evCard);
                    }
                }
            }
            else
            {
                // Tab 2: Guided Path of Civilization Tasks + Economic Health / Royal Relief + Kingdom Goals
                AppendChronicleProgressionCards(world);
                bool showLegacySandboxGoals = world.Progression == null || !world.Progression.IsGuidedChronicle || world.Progression.ChronicleCompleted;
                var objs = showLegacySandboxGoals ? _presentation.Campaign?.CampaignState?.Objectives : null;
                if (objs != null)
                {
                    for (int i = 0; i < objs.Count; i++)
                    {
                        var obj = objs[i];
                        string objPortrait = obj.Category switch
                        {
                            Game.Gameplay.Campaign.ObjectiveCategory.Survival => CardPortraitCatalog.AgWheat,
                            Game.Gameplay.Campaign.ObjectiveCategory.Economic => CardPortraitCatalog.TrdCaravan,
                            Game.Gameplay.Campaign.ObjectiveCategory.Military => CardPortraitCatalog.MilInfantry,
                            Game.Gameplay.Campaign.ObjectiveCategory.Political => CardPortraitCatalog.PopCourt,
                            _ => CardPortraitCatalog.ConTemple
                        };
                        bool completed = obj.Status == Game.Gameplay.Campaign.ObjectiveStatus.Completed;
                        bool failed = obj.Status == Game.Gameplay.Campaign.ObjectiveStatus.Failed;
                        string statusLbl = completed ? T("card.goal.done", "Complete")
                            : (failed ? T("card.goal.failed", "Failed") : $"{obj.Progress * 100f:F0}%");
                        Color stColor = completed ? BronzeAgeTheme.SuccessInk : (failed ? BronzeAgeTheme.DangerInk : BronzeAgeTheme.GoldInk);

                        DrawerTab objTab = obj.Category switch
                        {
                            Game.Gameplay.Campaign.ObjectiveCategory.Survival => DrawerTab.Farmland,
                            Game.Gameplay.Campaign.ObjectiveCategory.Military => DrawerTab.Military,
                            Game.Gameplay.Campaign.ObjectiveCategory.Economic => DrawerTab.Commerce,
                            _ => DrawerTab.Construction
                        };
                        var goalCard = new GameplayCardItem
                        {
                            Id = $"chr_goal_{i}",
                            PortraitKey = objPortrait,
                            Title = LocalizeSimText(obj.Title),
                            StatusText = statusLbl,
                            StatusColor = stColor,
                            CostOrTag = T("card.goal.royal_mandate", "Dynastic Mandate"),
                            Description = LocalizeSimText(obj.Description),
                            ShowProgress = true,
                            Progress01 = obj.Progress,
                            ProgressTone = completed ? CardBarTone.Green : (failed ? CardBarTone.Red : CardBarTone.Yellow),
                            PrimaryAction = IsDrawerUnlocked(objTab, world.Progression) ? new GameplayCardAction
                            {
                                ButtonLabel = T("card.goal.open_advisor", "Open Relevant Domain"),
                                Interactable = true,
                                Execute = () => OpenDrawer(objTab)
                            } : null
                        };
                        goalCard.SetMetrics(
                            new CardMetricItem { Label = T("card.goal.current", "Current"), ValueText = $"{obj.CurrentValue:F0}", Progress01 = obj.Progress, Tone = CardBarTone.Green },
                            new CardMetricItem { Label = T("card.goal.target", "Target"), ValueText = $"{obj.TargetValue:F0}", Progress01 = 1f, Tone = CardBarTone.Yellow });
                        _cardScratch.Add(goalCard);
                    }
                }

                // Regional Settlement Comparison (Thebes, Per-Ramses, Byblos, Timna)
                uint[] regionIds = { 1, 2, 3, 4 };
                foreach (uint sid in regionIds)
                {
                    var s = world.GetSettlement(sid);
                    if (s == null) continue;
                    var m = world.GetMarket(sid);
                    var k = world.GetPolity(s.KingdomId);
                    float wStock = 0f, cStock = 0f;
                    if (m != null && m.TryGetRecord(CommodityType.GrainEmmerWheat, out var wr)) wStock = wr.CurrentStock;
                    if (m != null && m.TryGetRecord(CommodityType.CopperIngot, out var cr)) cStock = cr.CurrentStock;
                    bool isPlayer = s.KingdomId == _presentation.PlayerKingdomId;
                    string cityTitle = $"{LocalizedSettlementName(sid)} — {(isPlayer ? T("ui.kingdom.kemet_short", "Kingdom of Kemet") : LocalizeKingdomName(s.KingdomId))}";

                    var regCard = new GameplayCardItem
                    {
                        Id = $"chr_reg_{sid}",
                        PortraitKey = sid == 3 ? CardPortraitCatalog.TrdVoyage : (sid == 4 ? CardPortraitCatalog.TrdCopper : CardPortraitCatalog.ConPalace),
                        Title = cityTitle,
                        StatusText = isPlayer ? T("card.region.crown", "Royal Crown") : T("card.region.neighbor", "Neighboring Realm"),
                        StatusColor = isPlayer ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.InfoInk,
                        CostOrTag = $"{T("ui.hud.pop", "Pop")}: {s.TotalPopulation:N0}",
                        Description = isPlayer
                            ? T("card.region.home_desc", "Core Egyptian Nome under your direct administration, taxation, and irrigation.")
                            : T("card.region.foreign_desc", "Trade partner city holding vital cedar, tin, or Sinai copper resources."),
                        ShowProgress = true,
                        Progress01 = k != null ? k.Stability : 0.7f,
                        ProgressTone = isPlayer ? CardBarTone.Green : CardBarTone.Blue,
                        PrimaryAction = new GameplayCardAction
                        {
                            ButtonLabel = $"{T("card.focus_city", "Focus")} {LocalizedSettlementName(sid)}",
                            Interactable = true,
                            Execute = () => FocusCity(sid)
                        }
                    };
                    regCard.SetMetrics(
                        new CardMetricItem { Label = T("card.ag.wheat", "Wheat"), ValueText = Tons(wStock), Progress01 = Mathf.Clamp01(wStock / 1000f), Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("card.trd.copper", "Copper"), ValueText = Tons(cStock), Progress01 = Mathf.Clamp01(cStock / 250f), Tone = CardBarTone.Yellow },
                        new CardMetricItem { Label = T("ui.gov.stability", "Stability"), ValueText = $"{(k?.Stability ?? 0.7f) * 100f:F0}%", Progress01 = k?.Stability ?? 0.7f, Tone = CardBarTone.Blue });
                    _cardScratch.Add(regCard);
                }

                // Browsable Bronze Age Glossary & Concepts Reference
                var glossary = _presentation.Campaign?.Tutorial?.GetAllGlossaryItems();
                if (glossary != null && glossary.Length > 0)
                {
                    var term = glossary[_glossaryIndex % glossary.Length];
                    var gCard = new GameplayCardItem
                    {
                        Id = "chr_glossary",
                        PortraitKey = CardPortraitCatalog.PopPapyrus,
                        Title = $"{T("card.chr.glossary", "Royal Lexicon")}: {LocalizeSimText(term.Term)}",
                        StatusText = $"{(_glossaryIndex % glossary.Length) + 1}/{glossary.Length}",
                        StatusColor = BronzeAgeTheme.InfoInk,
                        CostOrTag = LocalizeSimText(term.Category),
                        Description = isRtl ? T($"glossary.ar.{term.Term}", $"{LocalizeSimText(term.Term)} — {term.Definition}") : $"{term.Definition} {term.HistoricalSignificance}",
                        ShowProgress = false,
                        PrimaryAction = new GameplayCardAction
                        {
                            ButtonLabel = T("card.chr.next_term", "Next Concept"),
                            Interactable = true,
                            Execute = () =>
                            {
                                _glossaryIndex = (_glossaryIndex + 1) % glossary.Length;
                                RefreshChronicleCards();
                            }
                        },
                        SecondaryAction = new GameplayCardAction
                        {
                            ButtonLabel = T("card.chr.restore_alerts", "Restore Advisor Alerts"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = RestoreAdvisorAlerts
                        }
                    };
                    _cardScratch.Add(gCard);
                }
            }

            _chronicleCards.SetItems(_cardScratch, isRtl, RefreshActiveDrawer);
        }

        private static void AttachCausalMetrics(GameplayCardItem card, IReadOnlyList<Game.Presentation.UI.CausalFactorItem> factors)
        {
            if (factors == null || factors.Count == 0) return;
            int count = Mathf.Min(3, factors.Count);
            if (count == 1)
            {
                card.SetMetrics(ToMetric(factors[0]));
            }
            else if (count == 2)
            {
                card.SetMetrics(ToMetric(factors[0]), ToMetric(factors[1]));
            }
            else
            {
                card.SetMetrics(ToMetric(factors[0]), ToMetric(factors[1]), ToMetric(factors[2]));
            }
        }

        private static CardMetricItem ToMetric(Game.Presentation.UI.CausalFactorItem fac)
        {
            float abs = Mathf.Clamp01(Mathf.Abs(fac.ImpactPercentage) / 50f);
            bool pos = fac.IsPositive;
            return new CardMetricItem
            {
                Label = LocalizedShortFactor(fac.Description),
                ValueText = $"{(pos ? "+" : "")}{fac.ImpactPercentage:F0}%",
                Progress01 = abs,
                Tone = pos ? CardBarTone.Green : CardBarTone.Red
            };
        }

        // -------------------------------------------------------------------------
        // 7. SETTINGS VISUAL CARDS
        // -------------------------------------------------------------------------
        private void RefreshSettingsCards()
        {
            if (_settingsCards == null) return;
            bool isRtl = LocalizationManager.Instance.IsRTL;
            string curLang = isRtl ? "العربية" : "English";
            int qLevel = QualitySettings.GetQualityLevel();
            string qLabel = qLevel == 0 ? T("ui.settings.low", "Low")
                : (qLevel == 1 ? T("ui.settings.balanced", "Balanced") : T("ui.settings.high", "High"));
            string onStr = T("ui.settings.on", "On");
            string offStr = T("ui.settings.off", "Off");
            bool autoPause = _legacy?.Settings != null ? _legacy.Settings.AutoPauseOnCrisis : true;

            _cardScratch.Clear();
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_save",
                PortraitKey = CardPortraitCatalog.PopTax,
                Title = T("ui.common.save", "Save / Load Chronicle"),
                StatusText = T("card.set.slot1", "Slot 1"),
                StatusColor = new Color(0.20f, 0.46f, 0.64f, 1f),
                CostOrTag = T("card.set.save_tag", "Archive"),
                Description = T("card.set.save_desc", "Preserve deterministic world state to local device storage or restore immediately."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = T("ui.common.save", "Save"), Execute = ExecuteSaveSlot1 },
                SecondaryAction = new GameplayCardAction { ButtonLabel = T("ui.common.load", "Load"), IsPrimary = false, Execute = ExecuteLoadSlot1 }
            });
            AppendSettingsProgressionCards();
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_lang",
                PortraitKey = CardPortraitCatalog.PopScribe,
                Title = T("ui.lang.current", "Language"),
                StatusText = curLang,
                StatusColor = new Color(0.20f, 0.46f, 0.64f, 1f),
                CostOrTag = T("card.set.lang_tag", "Script"),
                Description = T("card.set.lang_desc", "Switch between English and Arabic script with mirrored RTL panels."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = T("card.set.switch_lang", "Switch Language"), Execute = ToggleLiveLanguage }
            });
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_qual",
                PortraitKey = CardPortraitCatalog.ConTemple,
                Title = T("ui.settings.quality", "Graphics Quality"),
                StatusText = qLabel,
                StatusColor = new Color(0.64f, 0.44f, 0.14f, 1f),
                CostOrTag = T("card.set.qual_tag", "Engine"),
                Description = T("card.set.qual_desc", "Adjust terrain LOD, shader complexity, and mobile battery efficiency."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.quality", "Quality")}: {qLabel}", Execute = CycleQualityLevel }
            });
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_shad",
                PortraitKey = CardPortraitCatalog.ConPalace,
                Title = T("ui.settings.shadows", "Dynamic Sun Shadows"),
                StatusText = _shadowsEnabled ? onStr : offStr,
                StatusColor = _shadowsEnabled ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.55f, 0.40f, 0.25f, 1f),
                CostOrTag = T("card.set.shad_tag", "Light"),
                Description = T("card.set.shad_desc", "Real-time directional shadows across pyramids, obelisks, and Nile palm groves."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.shadows", "Shadows")}: {(_shadowsEnabled ? onStr : offStr)}", Execute = ToggleDynamicShadows }
            });
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_pause",
                PortraitKey = CardPortraitCatalog.ChrCrisis,
                Title = T("ui.settings.autopause", "Crisis Auto-Pause"),
                StatusText = autoPause ? onStr : offStr,
                StatusColor = autoPause ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.55f, 0.40f, 0.25f, 1f),
                CostOrTag = T("card.set.pause_tag", "Safety"),
                Description = T("card.set.pause_desc", "Automatically pauses simulation speed when critical crises strike your realm."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.autopause", "Auto-Pause")}: {(autoPause ? onStr : offStr)}", Execute = ToggleCrisisAutoPause }
            });
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_audio",
                PortraitKey = CardPortraitCatalog.TrdFleet,
                Title = T("ui.settings.audio", "Royal Soundscape"),
                StatusText = _audioEnabled ? onStr : offStr,
                StatusColor = _audioEnabled ? new Color(0.18f, 0.48f, 0.22f, 1f) : new Color(0.55f, 0.40f, 0.25f, 1f),
                CostOrTag = T("card.set.audio_tag", "Sound"),
                Description = T("card.set.audio_desc", "Ambient Nile soundscape, ceremonial drums, and construction UI feedback cues."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.audio", "Sound")}: {(_audioEnabled ? onStr : offStr)}", Execute = ToggleAudioMaster }
            });
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_haptics",
                PortraitKey = CardPortraitCatalog.ConTemple,
                Title = T("ui.settings.haptics", "Tactile Haptics"),
                StatusText = _hapticsEnabled ? onStr : offStr,
                StatusColor = _hapticsEnabled ? BronzeAgeTheme.SuccessInk : BronzeAgeTheme.WarningInk,
                CostOrTag = T("card.set.haptics_tag", "Feedback"),
                Description = T("card.set.haptics_desc", "Subtle device vibration on royal decrees, construction completion, and battle alerts."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.haptics", "Haptics")}: {(_hapticsEnabled ? onStr : offStr)}", Execute = ToggleHaptics }
            });
            string sensLbl = _cameraSensitivity < 0.85f ? T("ui.settings.sens_low", "Gentle (0.7x)")
                : (_cameraSensitivity < 1.30f ? T("ui.settings.sens_med", "Standard (1.0x)") : T("ui.settings.sens_high", "Swift (1.5x)"));
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_cam_sens",
                PortraitKey = CardPortraitCatalog.TrdVoyage,
                Title = T("ui.settings.cam_sens", "Camera Touch Sensitivity"),
                StatusText = sensLbl,
                StatusColor = BronzeAgeTheme.InfoInk,
                CostOrTag = T("card.set.cam_tag", "Navigation"),
                Description = T("card.set.cam_desc", "Adjusts pan drag speed and two-finger pinch zoom responsiveness."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.cam_sens_btn", "Touch Speed")}: {sensLbl}", Execute = CycleCameraSensitivity }
            });
            string scaleLbl = _uiScale < 0.94f ? T("ui.settings.scale_sm", "Compact 0.9x")
                : (_uiScale < 1.05f ? T("ui.settings.scale_md", "Standard 1.0x") : T("ui.settings.scale_lg", "Large 1.1x"));
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_uiscale",
                PortraitKey = CardPortraitCatalog.ConMarket,
                Title = T("ui.settings.ui_scale", "HUD Interface Scale"),
                StatusText = scaleLbl,
                StatusColor = BronzeAgeTheme.GoldInk,
                CostOrTag = T("card.set.layout_tag", "Readability"),
                Description = T("card.set.uiscale_desc", "Scales HUD bars, card decks, and portraits for tablet or compact phone comfort."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.ui_scale_btn", "Scale")}: {scaleLbl}", Execute = CycleUiScale }
            });
            string notifLbl = _advisorCritOnly ? T("ui.settings.notif_crit", "Urgent Only") : T("ui.settings.notif_all", "All Briefings");
            _cardScratch.Add(new GameplayCardItem
            {
                Id = "set_notif",
                PortraitKey = CardPortraitCatalog.ChrChronicle,
                Title = T("ui.settings.advisor_mode", "Advisor Notifications"),
                StatusText = notifLbl,
                StatusColor = _advisorCritOnly ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                CostOrTag = T("card.set.notif_tag", "Alerts"),
                Description = T("card.set.notif_desc", "Choose whether the Royal Advisor surfaces all opportunities or urgent crises only."),
                PrimaryAction = new GameplayCardAction { ButtonLabel = $"{T("ui.settings.mode_btn", "Filter")}: {notifLbl}", Execute = ToggleAdvisorCritOnly },
                SecondaryAction = new GameplayCardAction { ButtonLabel = T("ui.settings.restore_guide", "Restart Guide"), IsPrimary = false, Execute = RestartOnboardingGuide }
            });

            _settingsCards.SetItems(_cardScratch, isRtl, RefreshActiveDrawer);
        }

        private void RefreshEntityInspectorCards()
        {
            var world = _presentation?.AuthoritativeWorld;
            if (world == null || _entityCards == null) return;

            bool isRtl = LocalizationManager.Instance.IsRTL;
            float treasury = GetPlayerTreasury();
            var polity = world.GetPolity(_presentation.PlayerKingdomId);
            uint sid = _inspectedSettlementId > 0 && _inspectedSettlementId <= 4 ? _inspectedSettlementId : 1;
            var date = world.Clock.CurrentDate;
            uint kid = _presentation.PlayerKingdomId;

            _cardScratch.Clear();
            string bannerTitle = T("ui.inspector.world_entity", "World Entity Inspector");

            switch (_entityType)
            {
                case SelectionEntityType.AgriculturalRegion:
                {
                    if (world.Parcels == null || world.Parcels.Count == 0) break;
                    var parcel = world.Parcels[0];
                    for (int i = 0; i < world.Parcels.Count; i++)
                        if (world.Parcels[i].ParcelId == _entityId) { parcel = world.Parcels[i]; break; }

                    bannerTitle = $"{T("ui.farmland.parcel", "Parcel")} #{parcel.ParcelId} — {GrowthStageLocalized(parcel.GrowthStage)}";
                    bool dryOrFallow = parcel.NormalizedMoisture < 0.35f || parcel.GrowthStage == CropGrowthStage.Fallow;
                    bool canSowEnt = IsFeatureOpen(FeatureUnlockId.FarmlandPanel);
                    bool canIrrigEnt = IsFeatureOpen(FeatureUnlockId.IrrigationControls);
                    bool showSow = parcel.GrowthStage == CropGrowthStage.Fallow || !canIrrigEnt;
                    GameplayCardAction parcelPrimary = null;
                    if (showSow && canSowEnt)
                    {
                        parcelPrimary = new GameplayCardAction
                        {
                            ButtonLabel = T("ui.farmland.sow_wheat", "Sow Emmer Wheat"),
                            Interactable = true,
                            PreviewFactory = () => MakePreview(
                                new PrioritizeCropCultivationCommand(0, kid, kid, date, sid, 1),
                                T("ui.farmland.sow_wheat", "Sow Emmer Wheat"),
                                T("prev.ag.sow_eff", "Allocates basin labor & emmer seed to yield grain at harvest."),
                                T("prev.ag.sow_risk", "Low Nile moisture reduces yield without sluice irrigation."),
                                T("prev.time.90d", "~90 days")),
                            Execute = () => ExecutePlantCrop(1)
                        };
                    }
                    else if (!showSow && canIrrigEnt)
                    {
                        parcelPrimary = new GameplayCardAction
                        {
                            ButtonLabel = $"{T("ui.farmland.irrigate", "Open Sluice")} ({D(120f)})",
                            Interactable = treasury >= 120f,
                            PreviewFactory = () => MakePreview(
                                new AuthorizeIrrigationCanalCommand(0, kid, kid, date, sid, 120f),
                                T("ui.farmland.irrigate", "Open Basin Sluice"),
                                T("prev.ag.sluice_eff", "Raises basin water access & reduces salt."),
                                T("prev.ag.sluice_risk", "Harvest boost takes effect next season."),
                                T("prev.time.30d", "~30 days")),
                            Execute = ExecuteIrrigation
                        };
                    }
                    var card = new GameplayCardItem
                    {
                        Id = "ent_parcel",
                        PortraitKey = parcel.CurrentCropId == 2 ? CardPortraitCatalog.AgBarley : (parcel.GrowthStage == CropGrowthStage.Fallow ? CardPortraitCatalog.AgParcel : CardPortraitCatalog.AgWheat),
                        Title = $"{T("ui.farmland.parcel", "Nile Basin Parcel")} #{parcel.ParcelId}",
                        StatusText = dryOrFallow ? T("card.warn.needs_care", "Needs Water/Seed") : GrowthStageLocalized(parcel.GrowthStage),
                        StatusColor = dryOrFallow ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                        CostOrTag = $"{T("card.ag.crop", "Crop")}: {CropNameLocalized(parcel.CurrentCropId)}",
                        Description = dryOrFallow
                            ? T("card.ent.parcel_warn", "Basin soil is dry or fallow. Open sluice gates or sow Emmer Wheat before the inundation recedes.")
                            : T("card.ag.basin_desc", "Alluvial Nile basin plot. Moisture and mineral fertility determine seasonal grain yield."),
                        ShowProgress = true,
                        Progress01 = parcel.NormalizedMoisture,
                        ProgressTone = CardBarTone.Blue,
                        CanAfford = true,
                        PrimaryAction = parcelPrimary,
                        SecondaryAction = canSowEnt ? new GameplayCardAction
                        {
                            ButtonLabel = T("card.chr.inspect_farms", "Open Farmland"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => OpenDrawer(DrawerTab.Farmland)
                        } : null
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("ui.farmland.moisture", "Moisture"), ValueText = $"{parcel.NormalizedMoisture * 100f:F0}%", Progress01 = parcel.NormalizedMoisture, Tone = CardBarTone.Blue },
                        new CardMetricItem { Label = T("ui.farmland.fertility", "Fertility"), ValueText = $"{parcel.NormalizedFertility * 100f:F0}%", Progress01 = parcel.NormalizedFertility, Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("ui.farmland.salinity", "Salinity"), ValueText = $"{parcel.NormalizedSalinity * 100f:F0}%", Progress01 = 1f - parcel.NormalizedSalinity, Tone = CardBarTone.Yellow });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.Building:
                {
                    uint cityId = _entitySecondaryId > 0 && _entitySecondaryId <= 4 ? _entitySecondaryId : sid;
                    var city = world.GetSettlement(cityId);
                    var muni = world.Municipalities?.GetMunicipality(cityId);
                    var mkt = world.GetMarket(cityId);
                    float wStock = 0f;
                    if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wr)) wStock = wr.CurrentStock;

                    string tag = _entityCategoryTag ?? string.Empty;
                    string pKey = tag switch
                    {
                        "CylindricalGranarySilo" => CardPortraitCatalog.ConGranary,
                        "CrucibleSmeltingWorkshop" => CardPortraitCatalog.ConFoundry,
                        "MonumentalPylonTemple" => CardPortraitCatalog.ConTemple,
                        "MilitaryBarracks" => CardPortraitCatalog.MilBarracks,
                        "HarborWaterfrontQuay" => CardPortraitCatalog.TrdDock,
                        _ => CardPortraitCatalog.ConPalace
                    };
                    string bTitle = tag switch
                    {
                        "CylindricalGranarySilo" => T("card.ent.bldg_granary", "Royal Grain Silo"),
                        "CrucibleSmeltingWorkshop" => T("card.ent.bldg_foundry", "Bronze Smelting Workshop"),
                        "MonumentalPylonTemple" => T("card.ent.bldg_temple", "Solar Pylon Temple"),
                        "MilitaryBarracks" => T("card.ent.bldg_barracks", "Nile Garrison Barracks"),
                        "HarborWaterfrontQuay" => T("card.ent.bldg_harbor", "River Waterfront Quay"),
                        _ => T("card.ent.bldg_archive", "Nomarch Archive Palace")
                    };
                    bannerTitle = $"{bTitle} ({LocalizedSettlementName(cityId)})";
                    bool lowOrder = muni != null && muni.PublicOrderIndex < 0.55f;
                    int workshops = city?.Workshops?.Count ?? 0;
                    SupplyChainAndBottleneckSystem.CollectLiveBottlenecks(world, cityId, _uiBottlenecks);
                    int cityStalled = _uiBottlenecks.Count;
                    int cityRunning = Math.Max(0, workshops - cityStalled);
                    string bStatus = lowOrder
                        ? T("card.warn.unrest", "Low Order")
                        : (tag == "CrucibleSmeltingWorkshop" && cityStalled > 0
                            ? $"{cityRunning}/{workshops} {T("card.prod.stalled", "Bottleneck")}"
                            : T("card.status.operational", "Operational"));
                    string bExtra = tag == "CrucibleSmeltingWorkshop" && cityStalled > 0
                        ? $" [{LocalizeSimText(_uiBottlenecks[0].FacilityName)}: {LocalizeSimText(_uiBottlenecks[0].ReasonCode)}]"
                        : string.Empty;
                    // Canonical English building name & semantic key so Arabic titles never misclassify progression actions
                    string canonicalBldgName = tag switch
                    {
                        "CylindricalGranarySilo" => "Royal Grain Silo",
                        "CrucibleSmeltingWorkshop" => "Bronze Smelting Workshop",
                        "MonumentalPylonTemple" => "Solar Pylon Temple",
                        "MilitaryBarracks" => "Nile Garrison Barracks",
                        "HarborWaterfrontQuay" => "River Waterfront Quay",
                        _ => "Mudbrick Housing Quarters"
                    };
                    string semanticKey = tag switch
                    {
                        "CylindricalGranarySilo" => "granary",
                        "CrucibleSmeltingWorkshop" => "foundry",
                        "MonumentalPylonTemple" => "temple",
                        _ => "housing"
                    };
                    bool bldgActionAllowed = tag == "MilitaryBarracks"
                        ? IsFeatureOpen(FeatureUnlockId.MilitaryDefense)
                        : (semanticKey == "temple"
                            ? IsFeatureOpen(FeatureUnlockId.CultureAndTemples) && IsFeatureOpen(FeatureUnlockId.ConstructionPanel)
                            : IsFeatureOpen(FeatureUnlockId.ConstructionPanel));
                    DrawerTab bldgSecondaryTab = tag == "HarborWaterfrontQuay" ? DrawerTab.Commerce : DrawerTab.Construction;

                    var card = new GameplayCardItem
                    {
                        Id = "ent_building",
                        PortraitKey = pKey,
                        Title = bTitle,
                        StatusText = bStatus,
                        StatusColor = (lowOrder || cityStalled > 0) ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                        CostOrTag = $"{LocalizedSettlementName(cityId)} #{_entityId}",
                        Description = (tag switch
                        {
                            "CylindricalGranarySilo" => T("card.ent.desc_granary", "Stores seasonal wheat & barley tithes against drought and famine."),
                            "CrucibleSmeltingWorkshop" => T("card.ent.desc_foundry", "Forges copper tools and bronze spearheads from imported Sinai ore."),
                            "MonumentalPylonTemple" => T("card.ent.desc_temple", "Upholds cosmic Ma'at, royal legitimacy, and priestly grain stores."),
                            "MilitaryBarracks" => T("card.ent.desc_barracks", "Musters, drills, and provisions standing garrison infantry."),
                            "HarborWaterfrontQuay" => T("card.ent.desc_harbor", "Loads Nile grain barges and receives timber ships from Byblos."),
                            _ => T("card.ent.desc_archive", "Coordinates scribes, census rolls, and royal nome administration.")
                        }) + bExtra,
                        ShowProgress = true,
                        Progress01 = muni != null ? muni.PublicOrderIndex : 0.8f,
                        ProgressTone = lowOrder ? CardBarTone.Red : CardBarTone.Green,
                        PrimaryAction = bldgActionAllowed ? new GameplayCardAction
                        {
                            ButtonLabel = tag == "MilitaryBarracks"
                                ? $"{T("ui.mil.recruit", "Enlist +25")} ({D(100f)})"
                                : $"{T("card.con.upgrade_civic", "Expand Civic Work")} ({D(140f)})",
                            Interactable = tag == "MilitaryBarracks" ? treasury >= 100f : treasury >= 140f,
                            PreviewFactory = () => tag == "MilitaryBarracks"
                                ? MakePreview(
                                    new RecruitSoldiersCommand(0, kid, kid, date, _inspectedFormationId, 25),
                                    T("ui.mil.recruit", "Enlist +25 Conscripts"),
                                    T("prev.mil.recruit_eff", "+25 infantry into selected regiment."),
                                    T("prev.mil.recruit_risk", "Increases grain demand & lowers readiness."),
                                    T("prev.time.instant", "Immediate"))
                                : MakePreview(
                                    new ConstructCivicBuildingCommand(0, kid, kid, date, cityId, canonicalBldgName, 140f) { SemanticBuildingKey = semanticKey },
                                    bTitle,
                                    T("prev.con.civic_eff", "Expands urban workshop output & public order."),
                                    T("prev.con.risk", "Ongoing modest upkeep in city budget."),
                                    T("prev.time.60d", "~60 days")),
                            Execute = () =>
                            {
                                if (tag == "MilitaryBarracks") ExecuteRecruitSoldiers();
                                else ExecuteCivicBuild(canonicalBldgName, 140f, true, semanticKey);
                            }
                        } : null,
                        SecondaryAction = IsDrawerUnlocked(bldgSecondaryTab, world.Progression) ? new GameplayCardAction
                        {
                            ButtonLabel = tag == "HarborWaterfrontQuay" ? T("card.ent.open_trade", "Open Trade") : T("card.ent.open_build", "Open Construction"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => OpenDrawer(bldgSecondaryTab)
                        } : null
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("card.ag.wheat", "Wheat"), ValueText = Tons(wStock), Progress01 = Mathf.Clamp01(wStock / 1000f), Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("card.ent.workshops", "Workshops"), ValueText = $"{workshops}", Progress01 = Mathf.Clamp01(workshops / 6f), Tone = CardBarTone.Yellow },
                        new CardMetricItem { Label = T("ui.gov.stability", "Public Order"), ValueText = $"{(muni != null ? muni.PublicOrderIndex : 0.8f) * 100f:F0}%", Progress01 = muni != null ? muni.PublicOrderIndex : 0.8f, Tone = CardBarTone.Blue });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.MonumentProject:
                {
                    MonumentProject proj = null;
                    if (world.Monuments?.Projects != null)
                        for (int i = 0; i < world.Monuments.Projects.Count; i++)
                            if (world.Monuments.Projects[i].ProjectId == _entityId) { proj = world.Monuments.Projects[i]; break; }
                    if (proj == null && world.Monuments?.Projects != null && world.Monuments.Projects.Count > 0)
                        proj = world.Monuments.Projects[0];
                    if (proj == null) break;

                    bannerTitle = LocalizedMonumentName(proj.Name);
                    float pct = Mathf.Clamp01(proj.TotalProgress);
                    var card = new GameplayCardItem
                    {
                        Id = "ent_monument",
                        PortraitKey = pct < 0.35f ? CardPortraitCatalog.ConScaffold : CardPortraitCatalog.ConTemple,
                        Title = LocalizedMonumentName(proj.Name),
                        StatusText = $"{pct * 100f:F0}%",
                        StatusColor = BronzeAgeTheme.GoldInk,
                        CostOrTag = LocalizedPhase(proj.CurrentPhase),
                        Description = T("card.con.monument_desc", "Active stone monument overseen by royal architects. Draws seasonal quarry labor and bronze tools."),
                        ShowProgress = true,
                        Progress01 = pct,
                        ProgressTone = CardBarTone.Yellow,
                        PrimaryAction = IsFeatureOpen(FeatureUnlockId.ConstructionPanel) ? new GameplayCardAction
                        {
                            ButtonLabel = T("card.ent.open_build", "Open Construction"),
                            Interactable = true,
                            Execute = () => OpenDrawer(DrawerTab.Construction)
                        } : null,
                        SecondaryAction = new GameplayCardAction
                        {
                            ButtonLabel = T("card.locate_map", "Focus Site"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => FocusCity(proj.SettlementId > 0 ? proj.SettlementId : 1)
                        }
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("ui.con.phase", "Stage"), ValueText = $"{pct * 100f:F0}%", Progress01 = pct, Tone = CardBarTone.Yellow },
                        new CardMetricItem { Label = T("ui.con.condition", "Stone Integrity"), ValueText = $"{proj.StructuralCondition * 100f:F0}%", Progress01 = proj.StructuralCondition, Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("card.ent.budget_spent", "Allocated"), ValueText = DebenFull(proj.AllocatedBudgetDeben), Progress01 = Mathf.Clamp01(proj.SpentBudgetDeben / Mathf.Max(1f, proj.AllocatedBudgetDeben)), Tone = CardBarTone.Blue });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.MilitaryFormation:
                {
                    MilitaryFormation form = null;
                    for (int i = 0; i < world.Formations.Count; i++)
                        if (world.Formations[i].FormationId == _entityId) { form = world.Formations[i]; break; }
                    if (form == null && world.Formations.Count > 0) form = world.Formations[0];
                    if (form == null) break;

                    bannerTitle = LocalizedFormationName(form.Name, form.FormationId);
                    uint headcount = form.RecruitsCount + form.TrainedSoldiersCount + form.VeteransCount;
                    bool lowReady = form.TrainingReadiness < 0.65f || form.Morale < 0.60f;
                    bool milOpen = IsFeatureOpen(FeatureUnlockId.MilitaryDefense);
                    var card = new GameplayCardItem
                    {
                        Id = "ent_military",
                        PortraitKey = CardPortraitCatalog.MilGuard,
                        Title = bannerTitle,
                        StatusText = lowReady ? T("card.warn.needs_drill", "Needs Drill") : T("card.mil.combat_ready", "Combat Ready"),
                        StatusColor = lowReady ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                        CostOrTag = $"{T("ui.mil.strength", "Strength")}: {headcount}",
                        Description = lowReady
                            ? T("card.ent.mil_warn", "Cohesion or readiness is below campaign standard. Drill this regiment in camp before deployment.")
                            : T("card.mil.regiment_desc", "Primary field regiment standing guard over the Upper Nile border and trade caravans."),
                        ShowProgress = true,
                        Progress01 = form.TrainingReadiness,
                        ProgressTone = CardBarTone.Green,
                        PrimaryAction = milOpen ? new GameplayCardAction
                        {
                            ButtonLabel = T("ui.military.drill_btn", "14-Day Shield & Spear Drill (+15%)"),
                            Interactable = true,
                            PreviewFactory = () => MakePreview(
                                new TrainRegimentCommand(0, kid, kid, date, form.FormationId, 14),
                                T("ui.mil.drill", "Drill Regiment (14 Days)"),
                                T("prev.mil.drill_eff", "Raises training readiness, cohesion & combat effectiveness."),
                                T("prev.mil.drill_risk", "Small temporary stamina dip during march exercises."),
                                T("prev.time.14d", "14 days")),
                            Execute = ExecuteTrainRegiment
                        } : null,
                        SecondaryAction = milOpen ? new GameplayCardAction
                        {
                            ButtonLabel = T("card.ent.open_mil", "Open Military"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => OpenDrawer(DrawerTab.Military)
                        } : null
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("ui.mil.readiness", "Readiness"), ValueText = $"{form.TrainingReadiness * 100f:F0}%", Progress01 = form.TrainingReadiness, Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("ui.mil.morale", "Morale"), ValueText = $"{form.Morale * 100f:F0}%", Progress01 = form.Morale, Tone = CardBarTone.Blue },
                        new CardMetricItem { Label = T("ui.mil.cohesion", "Cohesion"), ValueText = $"{form.Cohesion * 100f:F0}%", Progress01 = form.Cohesion, Tone = CardBarTone.Yellow });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.TradeRoute:
                case SelectionEntityType.Fleet:
                {
                    bannerTitle = $"{T("card.ent.maritime_vessel", "Royal Nile & Sea Vessel")} #{_entityId}";
                    float wheatStock = 0f;
                    var mkt = world.GetMarket(1);
                    if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wr)) wheatStock = wr.CurrentStock;
                    float granary = polity?.GranaryGrainTons ?? wheatStock;
                    bool tradeOpen = IsFeatureOpen(FeatureUnlockId.TradeAndMarkets);
                    var card = new GameplayCardItem
                    {
                        Id = "ent_vessel",
                        PortraitKey = CardPortraitCatalog.TrdVoyage,
                        Title = bannerTitle,
                        StatusText = T("card.status.sailing", "Nile Corridor"),
                        StatusColor = BronzeAgeTheme.InfoInk,
                        CostOrTag = T("card.trd.voyage_tag", "Maritime Route"),
                        Description = T("card.ent.vessel_desc", "Flat-bottomed cedar cargo barge ferrying Egyptian emmer grain to Byblos and returning with silver & timber."),
                        ShowProgress = true,
                        Progress01 = Mathf.Clamp01(granary / 600f),
                        ProgressTone = CardBarTone.Blue,
                        PrimaryAction = tradeOpen ? new GameplayCardAction
                        {
                            ButtonLabel = $"{T("card.trd.dispatch_byblos", "Byblos Grain Fleet")} ({Tons(220f)})",
                            Interactable = granary >= 220f,
                            PreviewFactory = () => MakePreview(
                                new DispatchTradeCaravanCommand(0, kid, kid, date, 1, 220f, 540f),
                                T("card.trd.dispatch_byblos", "Byblos Grain Fleet"),
                                T("prev.trd.byblos_eff", "Exports 220t grain for ~540d silver revenue & Levantine cedar ties."),
                                T("prev.trd.risk", "Lowers local grain reserves; check harvest forecast first."),
                                T("prev.time.45d", "~45 days")),
                            Execute = () => ExecuteTradeCaravan(3, 220f, 540f)
                        } : null,
                        SecondaryAction = tradeOpen ? new GameplayCardAction
                        {
                            ButtonLabel = T("card.ent.open_trade", "Open Trade"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => OpenDrawer(DrawerTab.Commerce)
                        } : null
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("ui.farmland.granary", "Crown Granary"), ValueText = Tons(granary), Progress01 = Mathf.Clamp01(granary / 1000f), Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("card.ent.return_est", "Net Return"), ValueText = DebenFull(540f), Progress01 = 0.78f, Tone = CardBarTone.Yellow });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.Infrastructure:
                {
                    uint depCity = _entitySecondaryId > 0 && _entitySecondaryId <= 4 ? _entitySecondaryId : 1;
                    string depName = string.IsNullOrEmpty(_entityCategoryTag) ? T("card.ent.depot", "River Logistics Depot") : LocalizeSimText(_entityCategoryTag);
                    bannerTitle = $"{depName} ({LocalizedSettlementName(depCity)})";
                    bool tradeOpenInf = IsFeatureOpen(FeatureUnlockId.TradeAndMarkets);
                    bool irrigOpenInf = IsOverlayLensUnlocked(MapLayerType.Infrastructure, world.Progression);
                    var card = new GameplayCardItem
                    {
                        Id = "ent_infra",
                        PortraitKey = CardPortraitCatalog.ConMarket,
                        Title = depName,
                        StatusText = T("card.status.operational", "Operational"),
                        StatusColor = BronzeAgeTheme.SuccessInk,
                        CostOrTag = LocalizedSettlementName(depCity),
                        Description = T("card.ent.infra_desc", "Nile ferry hub and royal storehouse linking urban markets with surrounding irrigation basins."),
                        ShowProgress = true,
                        Progress01 = Mathf.Clamp01(treasury / 600f),
                        ProgressTone = CardBarTone.Yellow,
                        PrimaryAction = tradeOpenInf ? new GameplayCardAction
                        {
                            ButtonLabel = $"{T("card.con.market", "Establish Bazaar")} ({D(100f)})",
                            Interactable = treasury >= 100f,
                            PreviewFactory = () => MakePreview(
                                new EstablishMarketplaceCommand(0, kid, kid, date, depCity, 100f),
                                T("card.con.market", "Establish Bazaar"),
                                T("prev.con.market_eff", "Boosts trade flow, tariff collection & urban price stability."),
                                T("prev.con.risk", "Uses timber & treasury for stalls."),
                                T("prev.time.45d", "~45 days")),
                            Execute = ExecuteEstablishMarket
                        } : null,
                        SecondaryAction = irrigOpenInf ? new GameplayCardAction
                        {
                            ButtonLabel = T("card.ent.overlay_infra", "Irrigation Lens"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => SelectOverlayLens(MapLayerType.Infrastructure)
                        } : null
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("ui.hud.treasury", "Treasury"), ValueText = DebenFull(treasury), Progress01 = Mathf.Clamp01(treasury / 1200f), Tone = CardBarTone.Yellow },
                        new CardMetricItem { Label = T("card.ent.depot_city", "Nome Hub"), ValueText = LocalizedSettlementName(depCity), Progress01 = 0.85f, Tone = CardBarTone.Blue });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.ResourceSite:
                {
                    bool isFayum = _entityId == 9001 || _entityCategoryTag == "FayumOasis";
                    bannerTitle = isFayum ? T("card.ent.fayum", "Fayum Lush Oasis Basin") : T("card.ent.saqqara", "Memphis & Saqqara Necropolis");
                    var mkt = world.GetMarket(1);
                    float wStock = 0f, cStock = 0f;
                    if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wr)) wStock = wr.CurrentStock;
                    if (mkt != null && mkt.TryGetRecord(CommodityType.CopperIngot, out var cr)) cStock = cr.CurrentStock;
                    DrawerTab siteTab = isFayum ? DrawerTab.Farmland : DrawerTab.Construction;
                    var card = new GameplayCardItem
                    {
                        Id = "ent_site",
                        PortraitKey = isFayum ? CardPortraitCatalog.AgSluice : CardPortraitCatalog.ConTomb,
                        Title = bannerTitle,
                        StatusText = isFayum ? T("card.ent.oasis_fert", "Rich Silt") : T("card.ent.sacred_quarry", "Sacred Stone"),
                        StatusColor = BronzeAgeTheme.SuccessInk,
                        CostOrTag = T("card.ent.landmark", "Nile Landmark"),
                        Description = isFayum
                            ? T("card.ent.fayum_desc", "Lake Moeris overflow basin feeding lush reeds, figs, and royal irrigated grain estates.")
                            : T("card.ent.saqqara_desc", "Step Pyramid stoneworking precinct and white-wall administrative heritage site near Memphis."),
                        ShowProgress = true,
                        Progress01 = 0.85f,
                        ProgressTone = isFayum ? CardBarTone.Blue : CardBarTone.Yellow,
                        PrimaryAction = IsDrawerUnlocked(siteTab, world.Progression) ? new GameplayCardAction
                        {
                            ButtonLabel = isFayum ? T("card.chr.inspect_farms", "Open Farmland") : T("card.ent.open_build", "Open Construction"),
                            Interactable = true,
                            Execute = () => OpenDrawer(siteTab)
                        } : null
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("card.ag.wheat", "Wheat"), ValueText = Tons(wStock), Progress01 = Mathf.Clamp01(wStock / 1000f), Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("card.trd.copper", "Copper"), ValueText = Tons(cStock), Progress01 = Mathf.Clamp01(cStock / 250f), Tone = CardBarTone.Yellow });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.CitizenWorker:
                {
                    uint role = _entitySecondaryId;
                    bannerTitle = role switch
                    {
                        0 => T("card.ent.cit_scribe", "Royal Census Scribe"),
                        1 => T("card.ent.cit_porter", "River Quay Merchant Porter"),
                        2 => T("card.ent.cit_guard", "Medjay City Watchman"),
                        _ => T("card.ent.cit_artisan", "Nile Craft & Field Worker")
                    };
                    string pKey = role switch
                    {
                        0 => CardPortraitCatalog.PopScribe,
                        1 => CardPortraitCatalog.TrdBazaar,
                        2 => CardPortraitCatalog.MilGuard,
                        _ => CardPortraitCatalog.PopPeasant
                    };
                    float stab = polity?.Stability ?? 0.8f;
                    float disc = polity?.PublicDiscontent ?? 0.1f;
                    bool citActionOpen = role == 0
                        ? IsFeatureOpen(FeatureUnlockId.EducationAndResearch)
                        : IsFeatureOpen(FeatureUnlockId.FarmlandPanel);
                    var card = new GameplayCardItem
                    {
                        Id = "ent_citizen",
                        PortraitKey = pKey,
                        Title = bannerTitle,
                        StatusText = disc > 0.35f ? T("card.warn.unrest", "Restless") : T("card.status.content", "Content"),
                        StatusColor = disc > 0.35f ? BronzeAgeTheme.WarningInk : BronzeAgeTheme.SuccessInk,
                        CostOrTag = LocalizedSettlementName(sid),
                        Description = T("card.ent.cit_desc", "Living citizen carrying out daily tasks between grain silos, workshops, and Nile quays."),
                        ShowProgress = true,
                        Progress01 = stab,
                        ProgressTone = CardBarTone.Green,
                        PrimaryAction = citActionOpen ? new GameplayCardAction
                        {
                            ButtonLabel = role == 0 ? $"{T("ui.tech.charter_school", "Scribal School")} ({D(120f)})" : $"{T("card.ag.relief", "Grain Relief")} ({Tons(50f)})",
                            Interactable = role == 0 ? treasury >= 120f : (polity?.GranaryGrainTons ?? 0f) >= 50f,
                            PreviewFactory = () => role == 0
                                ? MakePreview(
                                    new EstablishScribalAcademyCommand(0, kid, kid, date, sid, 120f),
                                    T("ui.tech.charter_school", "Charter Scribal School"),
                                    T("prev.pop.school_eff", "Trains royal scribes, unlocking bronze & calendar research."),
                                    T("prev.pop.school_risk", "Requires sustained treasury upkeep."),
                                    T("prev.time.45d", "~45 days"))
                                : MakePreview(
                                    new EmergencyGrainReleaseCommand(0, kid, kid, date, sid, 50f),
                                    T("card.ag.relief", "Release Emergency Grain"),
                                    T("prev.pop.relief_eff", "Distributes 50t wheat to citizens, lowering hunger & unrest."),
                                    T("prev.pop.relief_risk", "Reduces royal granary buffer by 50t."),
                                    T("prev.time.instant", "Immediate")),
                            Execute = () => { if (role == 0) ExecuteCharterSchool(); else ExecuteGrainRelief(); }
                        } : null,
                        SecondaryAction = IsDrawerUnlocked(DrawerTab.Realm, world.Progression) ? new GameplayCardAction
                        {
                            ButtonLabel = T("card.ent.open_realm", "Open Court & People"),
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => OpenDrawer(DrawerTab.Realm)
                        } : null
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("ui.gov.stability", "Stability"), ValueText = $"{stab * 100f:F0}%", Progress01 = stab, Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("ui.gov.discontent", "Discontent"), ValueText = $"{disc * 100f:F0}%", Progress01 = disc, Tone = CardBarTone.Red });
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.LivestockAnimal:
                {
                    uint species = _entitySecondaryId;
                    bannerTitle = species switch
                    {
                        0 => T("card.ent.ani_ox", "Ploughing Nile Ox"),
                        1 => T("card.ent.ani_sheep", "Alluvial Wool Herd"),
                        _ => T("card.ent.ani_horse", "Royal Chariot Steed")
                    };
                    DrawerTab aniTab = species == 2 ? DrawerTab.Military : DrawerTab.Farmland;
                    var card = new GameplayCardItem
                    {
                        Id = "ent_animal",
                        PortraitKey = species == 0 ? CardPortraitCatalog.AgOxen : (species == 1 ? CardPortraitCatalog.PopSheep : CardPortraitCatalog.MilChariot),
                        Title = bannerTitle,
                        StatusText = T("card.status.healthy", "Vital"),
                        StatusColor = BronzeAgeTheme.SuccessInk,
                        CostOrTag = species == 2 ? T("ui.nav.military", "Military") : T("ui.nav.farmland", "Agronomy"),
                        Description = species switch
                        {
                            0 => T("card.ent.ox_desc", "Draft ox ploughing silt furrows to prepare Nile fields for autumn sowing."),
                            1 => T("card.ent.sheep_desc", "Pastoral flock supplying temple wool, dairy, and natural manure fertilization."),
                            _ => T("card.ent.horse_desc", "Noble warhorse trained for light bronze-rimmed pharaonic chariots.")
                        },
                        ShowProgress = true,
                        Progress01 = 0.88f,
                        ProgressTone = CardBarTone.Green,
                        PrimaryAction = IsDrawerUnlocked(aniTab, world.Progression) ? new GameplayCardAction
                        {
                            ButtonLabel = species == 2 ? T("card.ent.open_mil", "Open Military") : T("card.chr.inspect_farms", "Open Farmland"),
                            Interactable = true,
                            Execute = () => OpenDrawer(aniTab)
                        } : null
                    };
                    _cardScratch.Add(card);
                    break;
                }
                case SelectionEntityType.Settlement:
                default:
                {
                    uint cityId = _entityId > 0 && _entityId <= 4 ? _entityId : sid;
                    var city = world.GetSettlement(cityId);
                    var muni = world.Municipalities?.GetMunicipality(cityId);
                    var mkt = world.GetMarket(cityId);
                    var cityPol = world.GetPolity(city?.KingdomId ?? 1);
                    float wStock = 0f;
                    if (mkt != null && mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var wr)) wStock = wr.CurrentStock;
                    string kLabel = (city?.KingdomId ?? 1) == kid ? T("ui.kingdom.kemet_short", "Kingdom of Kemet") : LocalizeKingdomName(city?.KingdomId ?? 1);
                    bannerTitle = $"{LocalizedSettlementName(cityId)} — {kLabel}";
                    bool isOwnCity = city?.KingdomId == kid;
                    DrawerTab cityTargetTab = isOwnCity ? DrawerTab.Realm : DrawerTab.Commerce;
                    var card = new GameplayCardItem
                    {
                        Id = "ent_settlement",
                        PortraitKey = cityId == 3 ? CardPortraitCatalog.TrdVoyage : (cityId == 4 ? CardPortraitCatalog.TrdCopper : CardPortraitCatalog.ConPalace),
                        Title = bannerTitle,
                        StatusText = isOwnCity ? T("card.region.crown", "Royal Crown") : T("card.region.neighbor", "Neighboring Realm"),
                        StatusColor = BronzeAgeTheme.GoldInk,
                        CostOrTag = $"{T("ui.hud.pop", "Pop")}: {city?.TotalPopulation ?? 0:N0}",
                        Description = T("card.ent.city_desc", "Major settlement along the Bronze Age eastern Mediterranean corridor."),
                        ShowProgress = true,
                        Progress01 = cityPol?.Stability ?? 0.8f,
                        ProgressTone = CardBarTone.Yellow,
                        PrimaryAction = IsDrawerUnlocked(cityTargetTab, world.Progression) ? new GameplayCardAction
                        {
                            ButtonLabel = isOwnCity ? T("card.ent.open_realm", "Open Court & People") : T("card.ent.open_trade", "Open Trade & Diplomacy"),
                            Interactable = true,
                            Execute = () =>
                            {
                                if (isOwnCity) OpenDrawer(DrawerTab.Realm);
                                else { _commShowDiplo = IsFeatureOpen(FeatureUnlockId.DiplomacyAndEnvoys); OpenDrawer(DrawerTab.Commerce); }
                            }
                        } : null,
                        SecondaryAction = new GameplayCardAction
                        {
                            ButtonLabel = $"{T("card.focus_city", "Focus")} {LocalizedSettlementName(cityId)}",
                            Interactable = true,
                            IsPrimary = false,
                            Execute = () => FocusCity(cityId)
                        }
                    };
                    card.SetMetrics(
                        new CardMetricItem { Label = T("card.ag.wheat", "Wheat"), ValueText = Tons(wStock), Progress01 = Mathf.Clamp01(wStock / 1000f), Tone = CardBarTone.Green },
                        new CardMetricItem { Label = T("ui.gov.stability", "Public Order"), ValueText = $"{(muni?.PublicOrderIndex ?? 0.8f) * 100f:F0}%", Progress01 = muni?.PublicOrderIndex ?? 0.8f, Tone = CardBarTone.Blue },
                        new CardMetricItem { Label = T("ui.hud.treasury", "Treasury"), ValueText = DebenFull(cityPol?.TreasurySilverDeben ?? treasury), Progress01 = Mathf.Clamp01((cityPol?.TreasurySilverDeben ?? treasury) / 1200f), Tone = CardBarTone.Yellow });
                    _cardScratch.Add(card);
                    break;
                }
            }

            SetLabel(_cardEntityBanner, FormatDynamic(bannerTitle, 48), TextAnchor.MiddleCenter);
            _entityCards.SetItems(_cardScratch, isRtl, RefreshActiveDrawer);
        }

        private void HighlightFilterPill(Button btn, bool active)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            var txt = btn.GetComponentInChildren<Text>();
            if (img != null)
            {
                img.sprite = _catalog != null ? (active ? _catalog.uiButtonBrown : _catalog.uiButtonBeige) : img.sprite;
                img.color = active ? BronzeFill : ParchmentFill;
            }
            if (txt != null)
            {
                txt.color = active ? InkLight : InkDark;
            }
        }

        private string LocalizedCommodityName(CommodityType c) => c switch
        {
            CommodityType.GrainEmmerWheat => T("card.ag.wheat", "Wheat"),
            CommodityType.WheatFlour => T("card.comm.flour", "Flour"),
            CommodityType.BreadLoaves => T("card.comm.bread", "Bread"),
            CommodityType.FlaxFiber => T("card.comm.flax", "Flax"),
            CommodityType.LinenTextiles => T("card.comm.linen", "Linen"),
            CommodityType.Pottery => T("card.comm.pottery", "Pottery"),
            CommodityType.PapyrusGoods => T("card.comm.papyrus", "Papyrus"),
            CommodityType.BronzeIngot => T("card.comm.bronze", "Bronze"),
            CommodityType.CedarTimber => T("card.comm.cedar", "Cedar"),
            CommodityType.CopperOre => T("card.comm.copper", "Copper"),
            CommodityType.MeatPreserved => T("card.comm.meat", "Meat"),
            _ => LocalizeSimText(c.ToString())
        };

        private string LocalizedFocusName(WorkforceFocusMode m) => m switch
        {
            WorkforceFocusMode.AgrarianHarvest => T("card.wf.focus_agri", "Agrarian"),
            WorkforceFocusMode.IndustrialProduction => T("card.wf.focus_ind", "Industry"),
            WorkforceFocusMode.MonumentCorvee => T("card.wf.focus_mon", "Works"),
            WorkforceFocusMode.CommerceAndTrade => T("card.wf.focus_trd", "Trade"),
            WorkforceFocusMode.MilitaryDefense => T("card.wf.focus_mil", "Defense"),
            _ => T("card.wf.focus_bal", "Balanced")
        };

        private string LocalizeTechId(SimulationWorld world, ushort techId)
        {
            if (world?.Technologies != null)
            {
                for (int i = 0; i < world.Technologies.Count; i++)
                    if (world.Technologies[i].TechnologyId == techId)
                        return LocalizeSimText(world.Technologies[i].Identifier);
            }
            return "#" + techId;
        }

        private static string LocalizeTechEffectSummary(ushort techId, bool rtl) => techId switch
        {
            1 => rtl ? "+22% إنتاج المسبك البرونزي و+10% لكفاءة الورش." : "+22% Bronze Foundry & +10% workshop craft output.",
            2 => rtl ? "+15% غلة الأحواض النيلية وتحسين حفظ الرطوبة." : "+15% Nile harvest yields & soil moisture retention.",
            3 => rtl ? "+10% كفاءة جباية الضرائب وسرعة السجلات." : "+10% cadastral tax collection efficiency.",
            4 => rtl ? "+8% حفظ الغلال و+15% سرعة البناء الطوبي." : "+8% grain preservation & +15% construction speed.",
            5 => rtl ? "+25% كفاءة أفران الفخار وتخزين الحبوب." : "+25% kiln pottery efficiency.",
            6 => rtl ? "+28% مقاومة لمواسم الجفاف النيلي والري." : "+28% harvest yield mitigation during low Nile flood.",
            7 => rtl ? "+30% سرعة تشييد الصروح والمنشآت الحجرية." : "+30% monumental stone construction speed.",
            8 => rtl ? "+28% سرعة السفن البحرية و-35% مخاطر الإبحار." : "+28% galley speed & -35% maritime transit risk.",
            9 => rtl ? "+14% صهر خام النحاس من صحراء سيناء." : "+14% copper smelting yield.",
            10 => rtl ? "+10% غلة زراعية وتنبؤ موسمي بمقياس النيل." : "+10% harvest yield via Nilometer flood calibration.",
            11 => rtl ? "+25% إنتاج الكتان الملكي وتلبية كساء السكان." : "+25% royal linen weaving efficiency.",
            12 => rtl ? "+20% القوة القتالية للعربات الحربية والرماة." : "+20% army combat power with composite bow chariots.",
            13 => rtl ? "+12% دقة الجباية وتقليل الهدر الإداري 3%." : "+12% tax audit yield & -3% corruption shrinkage.",
            14 => rtl ? "+12% كفاءة الورش الفاخرة والقيشاني والتصدير." : "+12% artisan guild productivity & prestige goods.",
            15 => rtl ? "+15% القوة القتالية للمشاة المدرعة بالبرونز." : "+15% bronze infantry & khopesh combat power.",
            _ => rtl ? "يفتح تحسينات حضارية واقتصادية دائمة." : "Unlocks permanent economic or civic capabilities."
        };
    }
}
