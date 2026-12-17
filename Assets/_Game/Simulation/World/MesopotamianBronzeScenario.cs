using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Economy.Projects;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Crafts;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Monuments;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Simulation.Trade;
using Game.Agronomy;
using Game.Time;

namespace Game.Simulation.World
{
    /// <summary>
    /// Scenario 3: The Fertile Crescent — Mesopotamia & Tigris-Euphrates (~1750 BCE).
    /// Simulates Babylonian irrigation agriculture, spring snowmelt flood mitigation,
    /// soil salinization risk, cuneiform archives, and inter-city trade across Babylon, Ashur, and Elam.
    /// Fully deterministic simulation builder.
    /// </summary>
    public static class MesopotamianBronzeScenario
    {
        public const ulong DefaultSeed = 1750UL;
        public const int DefaultInitialYearBce = -1750;

        public static SimulationWorld CreateDefault(ulong seed = DefaultSeed)
        {
            var initialDate = new HistoricalDate(DefaultInitialYearBce, 1, 1);
            var world = new SimulationWorld(seed, initialDate);
            world.Hydrology.Policy = HydrologyPolicy.DefaultMesopotamian;

            // 1. Polities
            var babylon = new PolityState(20, "Kingdom of Babylonia", initialTreasuryDeben: 4800f, initialGrainTons: 1600f, capitalId: 201);
            var ashur = new PolityState(21, "Kingdom of Ashur (Old Assyria)", initialTreasuryDeben: 2600f, initialGrainTons: 850f, capitalId: 202);
            var mari = new PolityState(22, "Kingdom of Mari (Euphrates Basin)", initialTreasuryDeben: 3100f, initialGrainTons: 900f, capitalId: 203);
            var elam = new PolityState(23, "Highland Kingdom of Elam (Susa)", initialTreasuryDeben: 2200f, initialGrainTons: 1100f, capitalId: 204);

            babylon.Structure = GovernmentStructure.CreateBronzeAgePalaceMonarchy();
            babylon.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.AgriculturalHarvestTithes, 0.15f));
            babylon.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.MarketTransactionTariff, 0.05f));
            babylon.AddActivePolicy(new ActivePolicy(PolicyType.StandardTaxation, "policy.hammurabi_edicts", "Code of Hammurabi: Agricultural Levee & Water Rights Statutes"));

            world.AddPolity(babylon);
            world.AddPolity(ashur);
            world.AddPolity(mari);
            world.AddPolity(elam);

            // 2. Settlements
            var babylonCity = new SettlementState(201, 20, 20, "Babylon (Gate of the Gods)", 201);
            var ashurCity = new SettlementState(202, 21, 21, "Ashur Citadel", 202);
            var mariCity = new SettlementState(203, 22, 22, "Mari Palace City", 203);
            var susaCity = new SettlementState(204, 23, 23, "Susa Royal City", 204);

            world.AddSettlement(babylonCity);
            world.AddSettlement(ashurCity);
            world.AddSettlement(mariCity);
            world.AddSettlement(susaCity);

            var babylonFarmers = new DemographicCohort(201, 20, 201, 20, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, 4800);
            var babylonScribes = new DemographicCohort(202, 20, 201, 20, AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIII_Craftsman, 120);
            babylonCity.AddCohort(babylonFarmers);
            babylonCity.AddCohort(babylonScribes);
            world.AddCohort(babylonFarmers);
            world.AddCohort(babylonScribes);

            // 3. Markets (Barley, Bitumen, Sesame, Lapis, Bronze)
            var babylonMarket = new MarketState(201, 201, 20, "Babylon Central Karum", taxRate: 0.05f, securityRisk: 0.03f, storageCap: 12000f);
            babylonMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainBarley, // Saline-resistant barley is the primary Mesopotamian cereal
                CurrentStock = 1400f,
                DailySupply = 45f,
                DailyDemand = 40f,
                BaselinePrice = 0.90f,
                ElasticityExponent = 1.7f,
                LastSpotPrice = 0.90f
            });
            babylonMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.Dates,
                CurrentStock = 800f,
                DailySupply = 25f,
                DailyDemand = 20f,
                BaselinePrice = 1.20f,
                ElasticityExponent = 1.3f,
                LastSpotPrice = 1.20f
            });
            babylonMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BitumenAsphalt,
                CurrentStock = 600f,
                DailySupply = 15f,
                DailyDemand = 12f,
                BaselinePrice = 3.50f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 3.50f
            });
            babylonMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 1100f,
                DailySupply = 20f,
                DailyDemand = 18f,
                BaselinePrice = 4.20f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 4.20f
            });
            babylonMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.LapisLazuli,
                CurrentStock = 80f,
                DailySupply = 2f,
                DailyDemand = 3f,
                BaselinePrice = 25.0f,
                ElasticityExponent = 1.1f,
                LastSpotPrice = 25.0f
            });

            world.AddMarket(babylonMarket);

            // 4. Agriculture & Irrigation Parcels
            var mesopotamianBarley = new CropDefinition(
                2,
                "crop.six_row_barley",
                "Six-Row Barley",
                3000,
                optimalTempC: 24f,
                baseTempC: 8f,
                droughtTolerance: 0.70f,
                floodTolerance: 0.50f,
                salinityTolerance: 0.80f,
                totalGdd: 1600,
                plantStartDay: 280,
                plantEndDay: 320,
                stages: Array.Empty<CropStageProfile>(),
                baseYieldKg: 1600f,
                seedKg: 110f,
                laborHours: 90f,
                perishability: 0.001f,
                harvestCommodityId: (ushort)CommodityType.GrainBarley);

            world.RegisterCrop(mesopotamianBarley);

            for (uint p = 201; p <= 206; p++)
            {
                var parcel = FieldParcelState.CreateDefault(p, 20, 201, SoilType.HeavyClay);
                parcel.IrrigationAccess = IrrigationAccessLevel.CanalDitchNetwork;
                parcel.BaseFertility = 210;
                parcel.SoilMoisture = 220;
                world.AddParcel(parcel);
            }

            // 5. Military Formations
            var babylonianPhalanx = new MilitaryFormation(201, 20, 201, "Babylonian Royal Guard Cohort", FormationType.SpearmenInfantry, recruits: 50, trainedSoldiers: 300, veterans: 50, officerSkill: 1.4f);
            babylonianPhalanx.EquippedWeaponsCount = 350;
            babylonianPhalanx.Morale = 0.85f;
            babylonianPhalanx.Cohesion = 0.85f;

            var ashurVanguard = new MilitaryFormation(202, 21, 202, "Ashur Chariot Vanguard", FormationType.ChariotBrigade, recruits: 20, trainedSoldiers: 100, veterans: 30, officerSkill: 1.5f);
            ashurVanguard.EquippedChariotsCount = 60;
            ashurVanguard.Morale = 0.88f;
            ashurVanguard.Cohesion = 0.90f;

            world.AddFormation(babylonianPhalanx);
            world.AddFormation(ashurVanguard);

            // 6. Diplomacy & Treaties
            var relBabylonAshur = world.Diplomacy.GetOrCreateRelationship(20, 21);
            relBabylonAshur.Trust = 0.75f;
            relBabylonAshur.Hostility = 0.15f;
            relBabylonAshur.EconomicInterdependence = 0.70f;
            world.Diplomacy.ProposeTreaty(TreatyType.BilateralTradeAgreement, 20, 21, initialDate, 3600, tariffDiscount: 0.20f);

            var relBabylonElam = world.Diplomacy.GetOrCreateRelationship(20, 23);
            relBabylonElam.Trust = 0.45f;
            relBabylonElam.Hostility = 0.40f;
            relBabylonElam.GrievanceDebt = 120f;

            // Non-State Actors
            world.Diplomacy.RegisterNonStateActor("Karum Kanesh Merchant Guild", NonStateActorType.MerchantSyndicate, 21, 202, 60, 3200f, 80f, 0.15f);
            world.Diplomacy.RegisterNonStateActor("Amorite Steppe Nomads", NonStateActorType.NomadicConfederation, 22, 203, 110, 400f, 200f, 0.45f);

            // 7. Trade Routes
            var nodeBabylon = world.Trade.RegisterNode(TradeNodeType.MarketCenter, 20, 201, "Babylon River Quay", 0f, 0f);
            var nodeAshur = world.Trade.RegisterNode(TradeNodeType.MarketCenter, 21, 202, "Ashur Tigris Gate", 0f, 450f);
            var nodeMari = world.Trade.RegisterNode(TradeNodeType.CaravanStation, 22, 203, "Mari Euphrates Station", -300f, 250f);
            var nodeSusa = world.Trade.RegisterNode(TradeNodeType.MarketCenter, 23, 204, "Susa Foothills Wharf", 350f, -100f);

            world.Trade.RegisterRoute(nodeBabylon.NodeId, nodeAshur.NodeId, 450f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 30f, 0.010f, 0.03f, 450f);
            world.Trade.RegisterRoute(nodeBabylon.NodeId, nodeMari.NodeId, 380f, EdgeTerrainType.RiverWaterway, TransportMode.NileSailBoat, 25f, 0.012f, 0.05f, 350f);
            world.Trade.RegisterRoute(nodeBabylon.NodeId, nodeSusa.NodeId, 360f, EdgeTerrainType.PavedRoad, TransportMode.PackDonkey, 28f, 0.015f, 0.06f, 300f);

            // 8. Monument
            var esagila = new MonumentProject(
                201,
                "Great Esagila Temple of Marduk",
                MonumentCategory.Religious,
                "Mesopotamian Ziggurat Precinct",
                kingdomId: 20,
                settlementId: 201,
                territoryId: 20,
                sponsorType: ProjectSponsorType.SovereignRuler,
                foundingDate: new HistoricalDate(-1800, 1, 1),
                designComplexity: 5.5f,
                engineeringRequirements: EngineeringDiscipline.MonumentalFoundations | EngineeringDiscipline.StructuralMasonry,
                allocatedBudgetDeben: 9500f,
                monthlyMaintenanceDeben: 30f)
            {
                PlannedCompletionDate = new HistoricalDate(-1720, 1, 1),
                CurrentPhase = MonumentProjectPhase.PrimaryStructure,
                TotalProgress = 0.65f,
                StructuralQuality = 0.88f,
                StructuralCondition = 0.95f,
                SignificanceScore = 82f,
                SignificanceTier = MonumentSignificanceTier.National
            };
            world.Monuments.RestoreProject(esagila);

            // 9. Chronicle Record
            world.Chronicle.RecordEvent(0, InternationalEventType.StrategicDependencyElevated, 20, 20, 20, initialDate, 1,
                "Year 1750 BCE: Hammurabi reigns in Babylon. The cuneiform legal code governs trade, canal maintenance, and field leases across the alluvial plains of Sumer and Akkad.");

            return world;
        }
    }
}
