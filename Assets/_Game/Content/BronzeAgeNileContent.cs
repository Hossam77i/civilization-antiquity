using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Crafts;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Simulation.Trade;
using Game.Simulation.World;

namespace Game.Content
{
    /// <summary>
    /// Authoritative historical content pack for the Bronze Age Nile River Valley (~1250 BCE).
    /// Provides declarative definitions for 15 technologies, 5 workshop types, mineral deposits,
    /// and civic institutions, decoupling content authoring from procedural scenario code.
    /// </summary>
    public static class BronzeAgeNileContent
    {
        #region 15 Historically Plausible Technologies

        public static readonly IReadOnlyList<HistoricalTechnologyDefinition> Technologies = new[]
        {
            new HistoricalTechnologyDefinition(1, "tech.bronze_lost_wax_casting", ResearchDomain.MetallurgyAndAlloying, 4, 120f,
                "Alloying copper with tin at precise ratios producing resilient arsenical and classic bronze for tools and bladed weapons.", 9),

            new HistoricalTechnologyDefinition(2, "tech.basin_inundation_control", ResearchDomain.AgricultureAndIrrigation, 3, 100f,
                "Earthen dikes and sluice gates trapping silty Nile floodwaters across regional agricultural basins."),

            new HistoricalTechnologyDefinition(3, "tech.hieroglyphic_administration", ResearchDomain.AdministrationAndCodifiedLaw, 2, 80f,
                "Standardized administrative record-keeping on papyrus rolls for granary yields, labor conscription, and tax assessments."),

            new HistoricalTechnologyDefinition(4, "tech.mudbrick_vaulting_granaries", ResearchDomain.MasonryAndHydraulicEngineering, 3, 90f,
                "Sun-dried Nile mudbrick construction enabling vaulted domed granaries resistant to rodents and seasonal damp."),

            new HistoricalTechnologyDefinition(5, "tech.wheel_thrown_pottery_kilns", ResearchDomain.MetallurgyAndAlloying, 2, 75f,
                "Rotary kick-wheels producing standardized conical vessels and amphorae for domestic storage and Mediterranean maritime shipment."),

            new HistoricalTechnologyDefinition(6, "tech.shaduf_water_lifting", ResearchDomain.MasonryAndHydraulicEngineering, 2, 85f,
                "Levered pivot poles with bucket counterweights elevating river water to elevated terrace plots during low-Nile dry spells.", 2),

            new HistoricalTechnologyDefinition(7, "tech.ashlar_stone_masonry", ResearchDomain.MasonryAndHydraulicEngineering, 4, 150f,
                "Pounding and copper chiseling of Tura limestone and Aswan pink granite for monumental temple pylons and royal monuments.", 4),

            new HistoricalTechnologyDefinition(8, "tech.cedar_seagoing_galleys", ResearchDomain.NavalArchitectureAndSail, 3, 110f,
                "Papyrus river skiffs for domestic Nile shipping paired with mortise-and-tenon Byblos cedar hulls for Levantine trade.", 4),

            new HistoricalTechnologyDefinition(9, "tech.copper_malachite_smelting", ResearchDomain.MetallurgyAndAlloying, 3, 95f,
                "Furnaces driven by blowpipes and foot bellows reducing carbonate copper ores in the Eastern Desert and Sinai."),

            new HistoricalTechnologyDefinition(10, "tech.sothic_calendar_nilometer", ResearchDomain.MathematicsAndAstronomy, 2, 130f,
                "Astronomical observation of Sirius heliacal rising calibrated against Nilometer flood markers to predict annual inundation.", 3, 2),

            new HistoricalTechnologyDefinition(11, "tech.flax_royal_linen_weaving", ResearchDomain.AgricultureAndIrrigation, 2, 80f,
                "Processing Linum usitatissimum fibers into sheer royal byssus linen for royal garments, bandages, and maritime sailcloth."),

            new HistoricalTechnologyDefinition(12, "tech.composite_bow_war_chariot", ResearchDomain.MilitaryDoctrineAndWeapons, 4, 160f,
                "Horn, sinew, and wood laminated recurve bows paired with dual-horse light spoked fighting platforms for mobile warfare.", 1, 8),

            new HistoricalTechnologyDefinition(13, "tech.scribal_granary_accounting", ResearchDomain.AdministrationAndCodifiedLaw, 2, 85f,
                "Clay jar seals, inventory ostraca, and scribal audit checks preventing administrative shrinkage across regional granaries.", 3, 4),

            new HistoricalTechnologyDefinition(14, "tech.faience_gold_granulation", ResearchDomain.MetallurgyAndAlloying, 3, 115f,
                "Crushed quartz sintered with alkaline plant ash into turquoise-blue Egyptian faience charms and royal gold pectorals.", 1, 5),

            new HistoricalTechnologyDefinition(15, "tech.bronze_scale_armor_khopesh", ResearchDomain.MilitaryDoctrineAndWeapons, 4, 140f,
                "Interlocking cast bronze scales stitched to leather corselets paired with sickle-shaped cutting blades for line infantry.", 1)
        };

        #endregion

        #region 5 Distinct Workshop Types

        public static readonly IReadOnlyList<HistoricalWorkshopDefinition> Workshops = new[]
        {
            new HistoricalWorkshopDefinition(1, "Royal Copper & Bronze Foundry", 1,
                CommodityType.CopperOre, CommodityType.BronzeIngot, DailyInputRate: 15f, DailyOutputRate: 10f, MaxCraftsmen: 12),

            new HistoricalWorkshopDefinition(2, "Granary Mill & Emmer Brewery", 2,
                CommodityType.GrainEmmerWheat, CommodityType.Wine, DailyInputRate: 20f, DailyOutputRate: 18f, MaxCraftsmen: 8),

            new HistoricalWorkshopDefinition(3, "Royal Linen Weaving Loom House", 3,
                CommodityType.FlaxFiber, CommodityType.LinenTextiles, DailyInputRate: 10f, DailyOutputRate: 8f, MaxCraftsmen: 10),

            new HistoricalWorkshopDefinition(4, "Terracotta Pottery & Storage Jar Kiln", 4,
                CommodityType.LimestoneFlux, CommodityType.Pottery, DailyInputRate: 12f, DailyOutputRate: 10f, MaxCraftsmen: 6),

            new HistoricalWorkshopDefinition(5, "Papyrus Scriptoria & Tool Manufactory", 5,
                CommodityType.PapyrusReeds, CommodityType.BronzeTools, DailyInputRate: 8f, DailyOutputRate: 6f, MaxCraftsmen: 8)
        };

        #endregion

        #region Historical Mineral Deposits

        public static readonly IReadOnlyList<HistoricalResourceDepositDefinition> Deposits = new[]
        {
            new HistoricalResourceDepositDefinition(101, "Eastern Desert Malachite Vein", CommodityType.CopperOre, ResourceTier.StrategicMetal, false, 45000f, 1, 0.85f),
            new HistoricalResourceDepositDefinition(102, "Sinai Turquoise & Copper Lode", CommodityType.CopperOre, ResourceTier.StrategicMetal, false, 35000f, 4, 0.80f),
            new HistoricalResourceDepositDefinition(103, "Aswan Monumental Red Granite Quarry", CommodityType.LimestoneFlux, ResourceTier.LocalResource, true, 80000f, 1, 0.90f),
            new HistoricalResourceDepositDefinition(104, "Tura Fine White Limestone Quarry", CommodityType.LimestoneFlux, ResourceTier.LocalResource, true, 95000f, 2, 0.92f),
            new HistoricalResourceDepositDefinition(105, "Wadi Allaqi Nubian Gold Placer", CommodityType.GoldUnits, ResourceTier.RarePrecious, false, 15000f, 1, 0.70f),
            new HistoricalResourceDepositDefinition(106, "Nile Delta Papyrus & Flax Marshes", CommodityType.PapyrusReeds, ResourceTier.CommonAlluvial, true, 60000f, 2, 0.95f)
        };

        #endregion

        /// <summary>
        /// Populates the given SimulationWorld with the full historical content pack:
        /// 15 technologies, 7 interconnected Bronze Age production chains, regional workshops & cohorts,
        /// storage hubs, market commodities, and regional agricultural parcels.
        /// </summary>
        public static void LoadIntoWorld(SimulationWorld world)
        {
            if (world == null) return;

            // 1. Register Technologies (avoid duplicate registrations if already present)
            for (int i = 0; i < Technologies.Count; i++)
            {
                var def = Technologies[i];
                TechnologyState existingTech = null;
                for (int t = 0; t < world.Technologies.Count; t++)
                {
                    if (world.Technologies[t].TechnologyId == def.TechId) { existingTech = world.Technologies[t]; break; }
                }
                if (existingTech != null)
                {
                    existingTech.PrerequisiteTechId = def.PrerequisiteTechId;
                    existingTech.PrerequisiteTechId2 = def.PrerequisiteTechId2;
                    continue;
                }

                var tech = new TechnologyState(
                    techId: def.TechId,
                    kingdomId: 1,
                    identifier: def.Name,
                    domain: def.Domain,
                    requiredArtisans: (ushort)def.RequiredArtisans,
                    prerequisiteTechId: def.PrerequisiteTechId,
                    prerequisiteTechId2: def.PrerequisiteTechId2);

                world.AddTechnology(tech);
            }

            // 2. Register Six-Row Barley (CropId = 2) idempotently so drought-hardy barley sowing grows & harvests cleanly
            if (!world.Crops.ContainsKey(2))
            {
                var sixRowBarley = new CropDefinition(
                    2,
                    "crop.six_row_barley",
                    "Six-Row Barley",
                    3100,
                    optimalTempC: 25f,
                    baseTempC: 8f,
                    droughtTolerance: 0.85f,
                    floodTolerance: 0.55f,
                    salinityTolerance: 0.70f,
                    totalGdd: 1550,
                    plantStartDay: 120,
                    plantEndDay: 165,
                    stages: Array.Empty<CropStageProfile>(),
                    baseYieldKg: 1380f,
                    seedKg: 110f,
                    laborHours: 90f,
                    perishability: 0.0008f,
                    harvestCommodityId: (ushort)CommodityType.GrainBarley);
                world.RegisterCrop(sixRowBarley);
            }

            // 2b. Register Full Bronze Age Craft Production Chains (Crafts 3..9, keeping 1..2 intact)
            RegisterBronzeAgeCraftChains(world);

            bool isGuided = world.Progression != null && world.Progression.IsGuidedChronicle;
            if (isGuided)
            {
                // Guided Chronicle starts with a modest village economy; register only missing markets/deposits
                // and a small starter municipality without overwriting starter reserves or pre-building grand workshops.
                EnsureMarketCommodity(world.GetMarket(1), CommodityType.GrainBarley, 20f, 3f, 2f, 0.95f);
                var gThebes = world.GetSettlement(1);
                if (world.Municipalities != null && gThebes != null)
                {
                    var gm = world.Municipalities.GetOrCreateMunicipality(gThebes.SettlementId, gThebes.KingdomId, gThebes.Name);
                    if (gm.Districts.Count == 0)
                    {
                        world.Municipalities.CreateDistrict(gThebes.SettlementId, "Waset Village Hearth", UrbanDistrictType.Residential, 1, 580, 0.8f);
                    }
                    EvaluateInitialMunicipality(world, gm, gThebes, true);
                }
                for (int i = 0; i < Deposits.Count; i++)
                {
                    var dep = Deposits[i];
                    bool exists = false;
                    for (int r = 0; r < world.Resources.Count; r++)
                        if (world.Resources[r].DepositId == dep.DepositId) { exists = true; break; }
                    if (!exists)
                    {
                        world.AddResource(new ResourceDeposit(dep.DepositId, (ushort)dep.SettlementId, dep.Name,
                            dep.ProducedCommodity, dep.Tier, dep.IsRenewable, dep.TotalReserves, dep.Accessibility, 15f));
                    }
                }
                world.Population.ReconcileWorkforceAllocations(world);
                return;
            }

            // 3. Ensure Market Commodities & Regional Storage Facilities
            var thebesMarket = world.GetMarket(1);
            var deltaMarket = world.GetMarket(2);
            var byblosMarket = world.GetMarket(3);

            EnsureMarketCommodity(thebesMarket, CommodityType.GrainEmmerWheat, 1200f, 35f, 32f, 1.0f);
            EnsureMarketCommodity(thebesMarket, CommodityType.GrainBarley, 220f, 12f, 10f, 0.95f);
            EnsureMarketCommodity(thebesMarket, CommodityType.WheatFlour, 140f, 14f, 12f, 2.2f);
            EnsureMarketCommodity(thebesMarket, CommodityType.BreadLoaves, 95f, 18f, 16f, 2.8f);
            EnsureMarketCommodity(thebesMarket, CommodityType.FlaxFiber, 240f, 10f, 8f, 2.6f);
            EnsureMarketCommodity(thebesMarket, CommodityType.LinenTextiles, 80f, 6f, 6f, 7.5f);
            EnsureMarketCommodity(thebesMarket, CommodityType.ClayRaw, 380f, 18f, 12f, 1.2f);
            EnsureMarketCommodity(thebesMarket, CommodityType.Pottery, 110f, 10f, 8f, 3.8f);
            EnsureMarketCommodity(thebesMarket, CommodityType.PapyrusReeds, 190f, 10f, 7f, 2.4f);
            EnsureMarketCommodity(thebesMarket, CommodityType.PapyrusGoods, 60f, 6f, 5f, 6.0f);
            EnsureMarketCommodity(thebesMarket, CommodityType.LivestockSheep, 110f, 5f, 4f, 6.5f);
            EnsureMarketCommodity(thebesMarket, CommodityType.MeatPreserved, 70f, 5f, 5f, 8.0f);
            EnsureMarketCommodity(thebesMarket, CommodityType.HidesLeather, 55f, 4f, 4f, 5.5f);
            EnsureMarketCommodity(thebesMarket, CommodityType.CutTimber, 160f, 10f, 8f, 6.5f);

            EnsureMarketCommodity(deltaMarket, CommodityType.GrainEmmerWheat, 800f, 25f, 24f, 1.1f);
            EnsureMarketCommodity(deltaMarket, CommodityType.FlaxFiber, 600f, 22f, 14f, 2.5f);
            EnsureMarketCommodity(deltaMarket, CommodityType.LinenTextiles, 120f, 10f, 7f, 7.0f);
            EnsureMarketCommodity(deltaMarket, CommodityType.ClayRaw, 450f, 22f, 12f, 1.1f);
            EnsureMarketCommodity(deltaMarket, CommodityType.Pottery, 90f, 10f, 7f, 3.6f);
            EnsureMarketCommodity(deltaMarket, CommodityType.PapyrusReeds, 520f, 28f, 12f, 2.0f);
            EnsureMarketCommodity(deltaMarket, CommodityType.PapyrusGoods, 110f, 12f, 8f, 5.8f);
            EnsureMarketCommodity(deltaMarket, CommodityType.CedarTimber, 300f, 10f, 8f, 8.0f);
            EnsureMarketCommodity(deltaMarket, CommodityType.CutTimber, 110f, 6f, 5f, 6.5f);

            EnsureMarketCommodity(byblosMarket, CommodityType.CedarTimber, 2500f, 50f, 30f, 5.0f);
            EnsureMarketCommodity(byblosMarket, CommodityType.CutTimber, 420f, 22f, 14f, 6.0f);
            EnsureMarketCommodity(byblosMarket, CommodityType.GrainEmmerWheat, 240f, 8f, 18f, 2.4f);

            if (world.Trade != null && !HasStorageForSettlement(world.Trade, 2))
            {
                var thebesCraftStore = world.Trade.RegisterStorage(1, 1, "Thebes Guild Storehouses", StorageFacilityType.MerchantWarehouse, 4500f, 0.80f, 10f);
                thebesCraftStore.AddStock(CommodityType.Pottery, 60f);
                var deltaStorage = world.Trade.RegisterStorage(2, 2, "Per-Ramses Harbor Warehouse", StorageFacilityType.MerchantWarehouse, 2200f, 0.78f, 10f);
                deltaStorage.AddStock(CommodityType.FlaxFiber, 420f);
                deltaStorage.AddStock(CommodityType.PapyrusReeds, 340f);
                deltaStorage.AddStock(CommodityType.Pottery, 80f);
            }

            // 4. Seed Regional Artisans & Workshops across Settlements (idempotent)
            var thebes = world.GetSettlement(1);
            var delta = world.GetSettlement(2);
            var byblos = world.GetSettlement(3);

            if (thebes != null && !HasWorkshop(world, 101))
            {
                var millCohort = AddCohort(world, thebes, 1011, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 18);
                var bakeryCohort = AddCohort(world, thebes, 1012, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 16);
                var loomCohort = AddCohort(world, thebes, 1013, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 18);
                var meatCohort = AddCohort(world, thebes, 1014, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 14);
                var joineryCohort = AddCohort(world, thebes, 1015, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 14);

                AddConfiguredWorkshop(world, thebes, 101, 1, 1, 1, "Theban Royal Bronze Foundry", 101, 1.25f, 12, 8f, true, GetAnyCraftCohort(thebes));
                AddConfiguredWorkshop(world, thebes, 102, 1, 1, 3, "Theban Royal Grain Mill", 102, 1.10f, 16, 4f, true, millCohort);
                AddConfiguredWorkshop(world, thebes, 103, 1, 1, 5, "Theban Royal Linen Loom House", 103, 1.15f, 16, 5f, true, loomCohort);
                AddConfiguredWorkshop(world, thebes, 104, 1, 1, 4, "Theban Hearth Bakery", 104, 1.10f, 14, 4f, true, bakeryCohort);
                AddConfiguredWorkshop(world, thebes, 105, 1, 1, 8, "Theban Smokehouse & Tannery", 105, 1.05f, 12, 4f, true, meatCohort);
                AddConfiguredWorkshop(world, thebes, 106, 1, 1, 9, "Theban Cedar Joinery Yard", 106, 1.15f, 12, 5f, true, joineryCohort);
            }

            if (delta != null && !HasWorkshop(world, 201))
            {
                if (delta.TotalPopulation < 100)
                {
                    AddCohort(world, delta, 2010, 2, 2, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, 1150);
                    AddCohort(world, delta, 2013, 2, 2, AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIII_Craftsman, 30);
                }
                var kilnCohort = AddCohort(world, delta, 2011, 2, 2, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman, 24);
                var papyrusCohort = AddCohort(world, delta, 2012, 2, 2, AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIII_Craftsman, 20);

                AddConfiguredWorkshop(world, delta, 201, 2, 2, 6, "Per-Ramses Amphorae & Kiln Works", 201, 1.10f, 20, 5f, true, kilnCohort);
                AddConfiguredWorkshop(world, delta, 202, 2, 2, 7, "Per-Ramses Papyrus Scriptoria", 202, 1.20f, 16, 6f, true, papyrusCohort);

                // Regional agricultural parcels for Per-Ramses (Delta) & Fayum/Outlying
                if (world.Parcels.Count <= 6)
                {
                    for (uint p = 7; p <= 10; p++)
                    {
                        var dParcel = FieldParcelState.CreateDefault(p, 2, 2, SoilType.AlluvialSilt);
                        dParcel.BaseFertility = 225;
                        dParcel.SoilMoisture = 235;
                        dParcel.IrrigationAccess = IrrigationAccessLevel.CanalDitchNetwork;
                        world.AddParcel(dParcel);
                    }
                }
            }

            if (byblos != null && !HasWorkshop(world, 301))
            {
                var lumberCohort = AddCohort(world, byblos, 3011, 3, 3, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 28);
                AddConfiguredWorkshop(world, byblos, 301, 3, 3, 9, "Byblos Maritime Cedar Mill", 301, 1.35f, 24, 6f, false, lumberCohort);
            }

            // 5. Register Resource Deposits (idempotent)
            for (int i = 0; i < Deposits.Count; i++)
            {
                var dep = Deposits[i];
                bool exists = false;
                for (int r = 0; r < world.Resources.Count; r++)
                {
                    if (world.Resources[r].DepositId == dep.DepositId) { exists = true; break; }
                }
                if (exists) continue;

                world.AddResource(new ResourceDeposit(
                    depositId: dep.DepositId,
                    territoryId: (ushort)dep.SettlementId,
                    name: dep.Name,
                    commodity: dep.ProducedCommodity,
                    tier: dep.Tier,
                    isRenewable: dep.IsRenewable,
                    reservesTons: dep.TotalReserves,
                    accessibility: dep.Accessibility,
                    laborHoursPerTon: 15f));
            }

            world.Population.ReconcileWorkforceAllocations(world);

            // 6. Seed Authentic Regional Districts & Municipal Infrastructure (idempotent)
            if (world.Municipalities != null)
            {
                SeedRegionalDistricts(world, thebes, delta, byblos, world.GetSettlement(4));
            }
        }

        private static void SeedRegionalDistricts(SimulationWorld world, SettlementState thebes, SettlementState delta, SettlementState byblos, SettlementState sinai)
        {
            if (thebes != null)
            {
                var m = world.Municipalities.GetOrCreateMunicipality(thebes.SettlementId, thebes.KingdomId, thebes.Name);
                if (m.Districts.Count <= 1)
                {
                    world.Municipalities.CreateDistrict(thebes.SettlementId, "Theban Temple & Palace Quarter", UrbanDistrictType.AdministrativeCitadel, 1, 750, 1.5f);
                    world.Municipalities.CreateDistrict(thebes.SettlementId, "West Bank Workers Village", UrbanDistrictType.Residential, 1, 1400, 1.0f);
                }
                EvaluateInitialMunicipality(world, m, thebes, true);
            }

            if (delta != null)
            {
                var m = world.Municipalities.GetOrCreateMunicipality(delta.SettlementId, delta.KingdomId, delta.Name);
                if (m.Districts.Count <= 1)
                {
                    world.Municipalities.CreateDistrict(delta.SettlementId, "Per-Ramses River Docks", UrbanDistrictType.HarborWharf, 1, 550, 1.2f);
                    world.Municipalities.CreateDistrict(delta.SettlementId, "Delta Kiln & Papyrus Quarter", UrbanDistrictType.ArtisanCraftQuarter, 1, 650, 1.2f);
                }
                EvaluateInitialMunicipality(world, m, delta, false);
            }

            if (byblos != null)
            {
                var m = world.Municipalities.GetOrCreateMunicipality(byblos.SettlementId, byblos.KingdomId, byblos.Name);
                if (m.Districts.Count <= 1)
                {
                    world.Municipalities.CreateDistrict(byblos.SettlementId, "Byblos Cedar Harbor", UrbanDistrictType.HarborWharf, 1, 500, 1.2f);
                    world.Municipalities.CreateDistrict(byblos.SettlementId, "Levantine Timber Bazaar", UrbanDistrictType.MarketSquare, 1, 450, 1.0f);
                }
                EvaluateInitialMunicipality(world, m, byblos, true);
            }

            if (sinai != null)
            {
                var m = world.Municipalities.GetOrCreateMunicipality(sinai.SettlementId, sinai.KingdomId, sinai.Name);
                if (m.Districts.Count <= 1)
                {
                    world.Municipalities.CreateDistrict(sinai.SettlementId, "Serabit Copper Mining Enclave", UrbanDistrictType.ArtisanCraftQuarter, 1, 350, 1.0f);
                }
                EvaluateInitialMunicipality(world, m, sinai, false);
            }
        }

        private static void EvaluateInitialMunicipality(SimulationWorld world, MunicipalityState m, SettlementState sett, bool isCapital)
        {
            var cult = world.Culture?.GetOrCreateSettlementCulture(sett.SettlementId);
            var mkt = world.GetMarket(sett.AssociatedMarketId);
            var pol = world.GetPolity(sett.KingdomId);
            m.EvaluateDevelopmentProgression(
                sett.TotalPopulation,
                sett.Workshops?.Count ?? 0,
                mkt?.RegisteredCommodities?.Count ?? 4,
                world.Trade?.Routes?.Count ?? 1,
                pol?.Capacity.AdministrativeCapacity ?? 0.5f,
                cult?.CulturalPrestige ?? 15f,
                cult?.Institutions?.Count ?? 0,
                isCapital);
        }

        private static void RegisterBronzeAgeCraftChains(SimulationWorld world)
        {
            // 3: Grain -> Flour
            world.RegisterCraft(new CraftDefinition(3, "craft.grain_milling", "Emmer Grain Milling",
                ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice,
                new[] { new MaterialPortion(CommodityType.GrainEmmerWheat, 4.0f) },
                new[] { new MaterialPortion(CommodityType.WheatFlour, 3.6f) },
                Array.Empty<MaterialPortion>(), 28f));

            // 4: Flour + Cedar fuel -> Bread
            world.RegisterCraft(new CraftDefinition(4, "craft.hearth_baking", "Hearth Bread Baking",
                ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice,
                new[] { new MaterialPortion(CommodityType.WheatFlour, 2.0f), new MaterialPortion(CommodityType.CedarTimber, 0.25f) },
                new[] { new MaterialPortion(CommodityType.BreadLoaves, 2.4f) },
                Array.Empty<MaterialPortion>(), 24f));

            // 5: Flax -> Linen
            world.RegisterCraft(new CraftDefinition(5, "craft.linen_weaving", "Royal Linen Weaving",
                ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman,
                new[] { new MaterialPortion(CommodityType.FlaxFiber, 2.0f) },
                new[] { new MaterialPortion(CommodityType.LinenTextiles, 1.4f) },
                Array.Empty<MaterialPortion>(), 32f));

            // 6: Clay + Cedar -> Pottery
            world.RegisterCraft(new CraftDefinition(6, "craft.kiln_pottery", "Wheel-Thrown Pottery",
                ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman,
                new[] { new MaterialPortion(CommodityType.ClayRaw, 2.5f), new MaterialPortion(CommodityType.CedarTimber, 0.25f) },
                new[] { new MaterialPortion(CommodityType.Pottery, 2.0f) },
                Array.Empty<MaterialPortion>(), 32f));

            // 7: Papyrus Reeds -> Papyrus Goods
            world.RegisterCraft(new CraftDefinition(7, "craft.papyrus_pressing", "Papyrus Scroll Pressing",
                ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierII_Journeyman,
                new[] { new MaterialPortion(CommodityType.PapyrusReeds, 2.0f) },
                new[] { new MaterialPortion(CommodityType.PapyrusGoods, 1.6f) },
                Array.Empty<MaterialPortion>(), 30f));

            // 8: Livestock -> Meat & Hides
            world.RegisterCraft(new CraftDefinition(8, "craft.meat_tanning", "Livestock Butchery & Tanning",
                ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman,
                new[] { new MaterialPortion(CommodityType.LivestockSheep, 1.0f) },
                new[] { new MaterialPortion(CommodityType.MeatPreserved, 1.2f), new MaterialPortion(CommodityType.HidesLeather, 0.8f) },
                Array.Empty<MaterialPortion>(), 34f));

            // 9: Cedar Timber -> Cut Construction Timber
            world.RegisterCraft(new CraftDefinition(9, "craft.timber_joinery", "Cedar Timber Joinery",
                ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman,
                new[] { new MaterialPortion(CommodityType.CedarTimber, 2.0f) },
                new[] { new MaterialPortion(CommodityType.CutTimber, 1.8f) },
                Array.Empty<MaterialPortion>(), 30f));
        }

        private static void EnsureMarketCommodity(MarketState market, CommodityType commodity, float stock, float supply, float demand, float basePrice)
        {
            if (market == null || market.TryGetRecord(commodity, out _)) return;
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = commodity,
                CurrentStock = stock,
                DailySupply = supply,
                DailyDemand = demand,
                BaselinePrice = basePrice,
                ElasticityExponent = 1.25f,
                LastSpotPrice = basePrice
            });
        }

        private static bool HasStorageForSettlement(TradeNetworkEngine trade, uint settlementId)
        {
            for (int i = 0; i < trade.Storages.Count; i++)
                if (trade.Storages[i].SettlementId == settlementId) return true;
            return false;
        }

        private static bool HasWorkshop(SimulationWorld world, uint workshopId)
        {
            for (int i = 0; i < world.Workshops.Count; i++)
                if (world.Workshops[i].WorkshopId == workshopId) return true;
            return false;
        }

        private static DemographicCohort AddCohort(SimulationWorld world, SettlementState settlement, uint cohortId, uint kingdomId, ushort territoryId, AgeBracket age, ProfessionCategory prof, SkillTier skill, uint count)
        {
            var c = new DemographicCohort(cohortId, kingdomId, settlement.SettlementId, territoryId, age, prof, skill, count);
            settlement.AddCohort(c);
            world.AddCohort(c);
            return c;
        }

        private static DemographicCohort GetAnyCraftCohort(SettlementState s)
        {
            for (int i = 0; i < s.Cohorts.Count; i++)
                if (s.Cohorts[i].Profession == ProfessionCategory.CraftMetallurgist) return s.Cohorts[i];
            return null;
        }

        private static void AddConfiguredWorkshop(SimulationWorld world, SettlementState settlement, uint id, uint settlementId, uint kingdomId, ushort craftId, string name, uint masterId, float toolMult, int reqWorkers, float opCost, bool enforceStorage, DemographicCohort cohort)
        {
            var ws = new Workshop(id, settlementId, kingdomId, craftId, name, masterPersonId: masterId, isForeignMaster: false)
            {
                ToolEfficiencyMultiplier = toolMult,
                RequiredWorkers = reqWorkers,
                OperatingCostDebenPerWeek = opCost,
                EnforcesStorageCap = enforceStorage
            };
            if (cohort != null) ws.AssignCohort(cohort);
            settlement.AddWorkshop(ws);
            world.AddWorkshop(ws);
        }
    }
}
