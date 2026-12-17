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
    /// Scenario 4: Old Kingdom Genesis — The Pyramid Age (~2500 BCE).
    /// Focuses on early dynastic Nile unification, monumental ashlar quarrying at Tura and Aswan,
    /// centralized scribal grain redistribution, and royal pyramid complex construction at Giza.
    /// Fully deterministic simulation builder.
    /// </summary>
    public static class OldKingdomGenesisScenario
    {
        public const ulong DefaultSeed = 2500UL;
        public const int DefaultInitialYearBce = -2500;

        public static SimulationWorld CreateDefault(ulong seed = DefaultSeed)
        {
            var initialDate = new HistoricalDate(DefaultInitialYearBce, 1, 1);
            var world = new SimulationWorld(seed, initialDate);
            world.Hydrology.Policy = HydrologyPolicy.DefaultNile;

            // 1. Polities
            var memphis = new PolityState(30, "Old Kingdom of Egypt (Memphis)", initialTreasuryDeben: 6500f, initialGrainTons: 2500f, capitalId: 301);
            var elephantine = new PolityState(31, "Southern March of Abu (Elephantine)", initialTreasuryDeben: 1800f, initialGrainTons: 600f, capitalId: 302);
            var libyanOasis = new PolityState(32, "Libyan Oasis Confederations", initialTreasuryDeben: 900f, initialGrainTons: 350f, capitalId: 303);
            var sinaiMining = new PolityState(33, "Sinai Malachite Expedition Outpost", initialTreasuryDeben: 1400f, initialGrainTons: 250f, capitalId: 304);

            memphis.Structure = GovernmentStructure.CreateBronzeAgePalaceMonarchy();
            memphis.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.AgriculturalHarvestTithes, 0.20f));
            memphis.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.ResourceExtractionRoyalty, 0.12f));
            memphis.AddActivePolicy(new ActivePolicy(PolicyType.StandardTaxation, "policy.pyramid_corvee", "Royal Edict of the Divine Pyramid Labor Conscription"));

            world.AddPolity(memphis);
            world.AddPolity(elephantine);
            world.AddPolity(libyanOasis);
            world.AddPolity(sinaiMining);

            // 2. Settlements
            var memphisCity = new SettlementState(301, 30, 30, "Memphis (Inebu-hedj - White Walls)", 301);
            var abuCity = new SettlementState(302, 31, 31, "Elephantine (Abu - Ivory Port)", 302);
            var siwaOasis = new SettlementState(303, 32, 32, "Siwa Oasis Camps", 303);
            var magharaMine = new SettlementState(304, 33, 33, "Wadi Maghara Mines", 304);

            world.AddSettlement(memphisCity);
            world.AddSettlement(abuCity);
            world.AddSettlement(siwaOasis);
            world.AddSettlement(magharaMine);

            var memphisFarmers = new DemographicCohort(301, 30, 301, 30, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, 5200);
            var memphisMasons = new DemographicCohort(302, 30, 301, 30, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierIII_Craftsman, 800);
            memphisCity.AddCohort(memphisFarmers);
            memphisCity.AddCohort(memphisMasons);
            world.AddCohort(memphisFarmers);
            world.AddCohort(memphisMasons);

            // 3. Markets (Limestone, Granite, Grain, Copper)
            var memphisMarket = new MarketState(301, 301, 30, "Memphis Royal Harbor & Granary Wharf", taxRate: 0.05f, securityRisk: 0.02f, storageCap: 15000f);
            memphisMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 2200f,
                DailySupply = 60f,
                DailyDemand = 50f,
                BaselinePrice = 0.85f,
                ElasticityExponent = 1.8f,
                LastSpotPrice = 0.85f
            });
            memphisMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.LimestoneFlux,
                CurrentStock = 1800f,
                DailySupply = 35f,
                DailyDemand = 30f,
                BaselinePrice = 1.20f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 1.20f
            });
            memphisMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GraniteAshlar,
                CurrentStock = 600f,
                DailySupply = 12f,
                DailyDemand = 10f,
                BaselinePrice = 4.50f,
                ElasticityExponent = 1.1f,
                LastSpotPrice = 4.50f
            });
            memphisMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 1400f,
                DailySupply = 20f,
                DailyDemand = 18f,
                BaselinePrice = 3.80f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 3.80f
            });
            memphisMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GoldUnits,
                CurrentStock = 450f,
                DailySupply = 5f,
                DailyDemand = 4f,
                BaselinePrice = 30.0f,
                ElasticityExponent = 1.0f,
                LastSpotPrice = 30.0f
            });

            world.AddMarket(memphisMarket);

            // 4. Agricultural Basins
            var pyramidEmmer = new CropDefinition(
                1,
                "crop.emmer_wheat",
                "Emmer Wheat",
                3200,
                optimalTempC: 26f,
                baseTempC: 10f,
                droughtTolerance: 0.60f,
                floodTolerance: 0.85f,
                salinityTolerance: 0.35f,
                totalGdd: 1800,
                plantStartDay: 120,
                plantEndDay: 150,
                stages: Array.Empty<CropStageProfile>(),
                baseYieldKg: 1500f,
                seedKg: 120f,
                laborHours: 100f,
                perishability: 0.001f,
                harvestCommodityId: (ushort)CommodityType.GrainEmmerWheat);

            world.RegisterCrop(pyramidEmmer);

            for (uint p = 301; p <= 306; p++)
            {
                var parcel = FieldParcelState.CreateDefault(p, 30, 301, SoilType.AlluvialSilt);
                parcel.IrrigationAccess = IrrigationAccessLevel.NaturalBasin;
                parcel.BaseFertility = 240;
                parcel.SoilMoisture = 240;
                world.AddParcel(parcel);
            }

            // 5. Military Guard
            var pharaohArchers = new MilitaryFormation(301, 30, 301, "Pharaoh's Royal Bodyguard & Mace Cohort", FormationType.SpearmenInfantry, recruits: 50, trainedSoldiers: 250, veterans: 50, officerSkill: 1.5f);
            pharaohArchers.EquippedWeaponsCount = 300;
            pharaohArchers.Morale = 0.90f;
            pharaohArchers.Cohesion = 0.90f;
            world.AddFormation(pharaohArchers);

            // 6. Diplomacy & Alliances
            var relMemphisElephantine = world.Diplomacy.GetOrCreateRelationship(30, 31);
            relMemphisElephantine.Trust = 0.90f;
            relMemphisElephantine.Hostility = 0.02f;
            relMemphisElephantine.MilitaryCooperation = 0.80f;
            world.Diplomacy.ProposeTreaty(TreatyType.DefensiveAlliance, 30, 31, initialDate, 0, mutualDefense: true);

            var relMemphisSinai = world.Diplomacy.GetOrCreateRelationship(30, 33);
            relMemphisSinai.Trust = 0.85f;
            relMemphisSinai.Hostility = 0.05f;
            relMemphisSinai.EconomicInterdependence = 0.85f;
            world.Diplomacy.ProposeTreaty(TreatyType.BilateralTradeAgreement, 30, 33, initialDate, 7200, tariffDiscount: 0.35f);

            // 7. Trade Routes
            var nodeMemphis = world.Trade.RegisterNode(TradeNodeType.MarketCenter, 30, 301, "Memphis Central Quay", 0f, 0f);
            var nodeElephantine = world.Trade.RegisterNode(TradeNodeType.MarketCenter, 31, 302, "First Cataract Elephantine Gate", 0f, -800f);
            var nodeSinai = world.Trade.RegisterNode(TradeNodeType.MiningDepot, 33, 304, "Wadi Maghara Staging Camp", 350f, 150f);

            world.Trade.RegisterRoute(nodeMemphis.NodeId, nodeElephantine.NodeId, 800f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 45f, 0.008f, 0.02f, 600f);
            world.Trade.RegisterRoute(nodeMemphis.NodeId, nodeSinai.NodeId, 350f, EdgeTerrainType.DesertCaravanTrack, TransportMode.PackDonkey, 25f, 0.020f, 0.10f, 200f);

            // 8. Monument: Great Pyramid of Giza (Horizon of Khufu)
            var gizaPyramid = new MonumentProject(
                301,
                "The Great Pyramid Complex at Giza (Akhet Khufu)",
                MonumentCategory.RoyalPolitical,
                "Monumental Ashlar Limestone Pyramid",
                kingdomId: 30,
                settlementId: 301,
                territoryId: 30,
                sponsorType: ProjectSponsorType.SovereignRuler,
                foundingDate: new HistoricalDate(-2550, 1, 1),
                designComplexity: 7.0f,
                engineeringRequirements: EngineeringDiscipline.MonumentalFoundations | EngineeringDiscipline.StructuralMasonry,
                allocatedBudgetDeben: 25000f,
                monthlyMaintenanceDeben: 50f)
            {
                PlannedCompletionDate = new HistoricalDate(-2520, 1, 1),
                CurrentPhase = MonumentProjectPhase.PrimaryStructure,
                TotalProgress = 0.70f,
                PhaseProgress = 0.70f,
                StructuralQuality = 0.98f,
                StructuralCondition = 1.0f,
                SignificanceScore = 98f,
                SignificanceTier = MonumentSignificanceTier.ContinentalWonder,
                IsWonder = true
            };
            world.Monuments.RestoreProject(gizaPyramid);

            // 9. Chronicle Record
            world.Chronicle.RecordEvent(0, InternationalEventType.StrategicDependencyElevated, 30, 30, 30, initialDate, 1,
                "Year 2500 BCE: The 4th Dynasty flourishes from Memphis. Thousands of corvée stonemasons haul Tura limestone blocks across the Giza plateau as the Great Pyramid rises toward the sun.");

            return world;
        }
    }
}
