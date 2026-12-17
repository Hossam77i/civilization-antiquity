using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Economy.Projects;
using Game.International.Chronicle;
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
    /// Scenario 2: Year of Chaos — The Late Bronze Age Collapse (~1177 BCE).
    /// Simulates the catastrophic convergence of Mediterranean drought, Sea Peoples invasions,
    /// tin trade route severance, and state survival challenges under Ramesses III.
    /// Fully deterministic simulation builder.
    /// </summary>
    public static class BronzeAgeCollapseScenario
    {
        public const ulong DefaultSeed = 1177UL;
        public const int DefaultInitialYearBce = -1177;

        public static SimulationWorld CreateDefault(ulong seed = DefaultSeed)
        {
            var initialDate = new HistoricalDate(DefaultInitialYearBce, 1, 1);
            var world = new SimulationWorld(seed, initialDate);
            world.Hydrology.Policy = HydrologyPolicy.DefaultNile;

            // 1. Polities
            var egypt = new PolityState(1, "Kingdom of Egypt (Ramesses III)", initialTreasuryDeben: 4200f, initialGrainTons: 1200f, capitalId: 1);
            var seaPeoples = new PolityState(2, "Sea Peoples Raider Coalition", initialTreasuryDeben: 1200f, initialGrainTons: 350f, capitalId: 2);
            var ugarit = new PolityState(3, "Besieged City-State of Ugarit", initialTreasuryDeben: 3500f, initialGrainTons: 400f, capitalId: 3);
            var hazor = new PolityState(4, "Canaanite Bastion of Hazor", initialTreasuryDeben: 1800f, initialGrainTons: 650f, capitalId: 4);
            var byblos = new PolityState(5, "Merchant Enclave of Byblos", initialTreasuryDeben: 6000f, initialGrainTons: 450f, capitalId: 5);

            egypt.Structure = GovernmentStructure.CreateBronzeAgePalaceMonarchy();
            egypt.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.AgriculturalHarvestTithes, 0.18f));
            egypt.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.MarketTransactionTariff, 0.08f));
            egypt.AddActivePolicy(new ActivePolicy(PolicyType.StandardTaxation, "policy.ramesside_conscription", "Royal Edict of Emergency Military Conscription & Grain Rations"));

            world.AddPolity(egypt);
            world.AddPolity(seaPeoples);
            world.AddPolity(ugarit);
            world.AddPolity(hazor);
            world.AddPolity(byblos);

            // 2. Settlements
            var piRamesses = new SettlementState(1, 1, 1, "Pi-Ramesses (Delta Capital)", 1);
            var gazaCamp = new SettlementState(2, 2, 2, "Gaza Sea Peoples Beachhead", 2);
            var ugaritCity = new SettlementState(3, 3, 3, "Ugarit (Ras Shamra)", 3);
            var hazorCity = new SettlementState(4, 4, 4, "Hazor Upper City", 4);
            var byblosCity = new SettlementState(5, 5, 5, "Gubla Harbor", 5);

            world.AddSettlement(piRamesses);
            world.AddSettlement(gazaCamp);
            world.AddSettlement(ugaritCity);
            world.AddSettlement(hazorCity);
            world.AddSettlement(byblosCity);

            // 3. Markets (Tin Supply Shock & High Food Scarcity)
            var deltaMarket = new MarketState(1, 1, 1, "Pi-Ramesses Arsenal Market", taxRate: 0.08f, securityRisk: 0.08f, storageCap: 9000f);
            deltaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 650f,
                DailySupply = 28f,
                DailyDemand = 35f,
                BaselinePrice = 1.6f,
                ElasticityExponent = 2.0f,
                LastSpotPrice = 1.6f
            });
            deltaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 1200f,
                DailySupply = 15f,
                DailyDemand = 18f,
                BaselinePrice = 5.5f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 5.5f
            });
            deltaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinIngot,
                CurrentStock = 15f, // Severe tin scarcity due to route severance
                DailySupply = 0.5f,
                DailyDemand = 8f,
                BaselinePrice = 28.0f,
                ElasticityExponent = 1.8f,
                LastSpotPrice = 28.0f
            });
            deltaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = 25f,
                DailySupply = 2f,
                DailyDemand = 10f,
                BaselinePrice = 22.0f,
                ElasticityExponent = 1.4f,
                LastSpotPrice = 22.0f
            });
            deltaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.IronBloom,
                CurrentStock = 20f,
                DailySupply = 1f,
                DailyDemand = 4f,
                BaselinePrice = 16.0f,
                ElasticityExponent = 1.3f,
                LastSpotPrice = 16.0f
            });

            var ugaritMarket = new MarketState(3, 3, 3, "Ugarit International Quay", taxRate: 0.06f, securityRisk: 0.15f, storageCap: 6000f);
            ugaritMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 300f,
                DailySupply = 12f,
                DailyDemand = 22f,
                BaselinePrice = 2.2f,
                ElasticityExponent = 2.2f,
                LastSpotPrice = 2.2f
            });
            ugaritMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CedarTimber,
                CurrentStock = 500f,
                DailySupply = 8f,
                DailyDemand = 10f,
                BaselinePrice = 9.0f,
                ElasticityExponent = 1.3f,
                LastSpotPrice = 9.0f
            });

            world.AddMarket(deltaMarket);
            world.AddMarket(ugaritMarket);

            // 4. Agriculture & Field Basins
            var deltaCrop = new CropDefinition(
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
                baseYieldKg: 1200f,
                seedKg: 120f,
                laborHours: 100f,
                perishability: 0.001f,
                harvestCommodityId: (ushort)CommodityType.GrainEmmerWheat);
            world.RegisterCrop(deltaCrop);

            for (uint p = 101; p <= 106; p++)
            {
                var parcel = FieldParcelState.CreateDefault(p, 1, 1, SoilType.AlluvialSilt);
                parcel.IrrigationAccess = IrrigationAccessLevel.CanalDitchNetwork;
                parcel.BaseFertility = 180; // Lower fertility due to drought
                parcel.SoilMoisture = 160;
                world.AddParcel(parcel);
            }

            // 5. Military Formations
            var deltaDefense = new MilitaryFormation(101, 1, 1, "Pharaoh's Delta Shore Guard", FormationType.SpearmenInfantry, recruits: 100, trainedSoldiers: 250, veterans: 100, officerSkill: 1.6f);
            deltaDefense.EquippedWeaponsCount = 350;
            piRamesses.AddFormation(deltaDefense);
            world.AddFormation(deltaDefense);

            var seaPeoplesHost = new MilitaryFormation(102, 2, 2, "Sherden & Peleset War Band", FormationType.SpearmenInfantry, recruits: 80, trainedSoldiers: 320, veterans: 200, officerSkill: 1.8f);
            seaPeoplesHost.EquippedWeaponsCount = 520;
            gazaCamp.AddFormation(seaPeoplesHost);
            world.AddFormation(seaPeoplesHost);

            var ugaritChariots = new MilitaryFormation(103, 3, 3, "Ugarit Royal Maryannu", FormationType.ChariotBrigade, recruits: 20, trainedSoldiers: 70, veterans: 30, officerSkill: 1.3f);
            ugaritChariots.EquippedWeaponsCount = 100;
            ugaritCity.AddFormation(ugaritChariots);
            world.AddFormation(ugaritChariots);

            // 6. Diplomacy & Crisis Relationships
            var relEgyptSeaPeoples = world.Diplomacy.GetOrCreateRelationship(1, 2);
            relEgyptSeaPeoples.Trust = 0.05f;
            relEgyptSeaPeoples.Hostility = 0.95f;
            relEgyptSeaPeoples.GrievanceDebt = 500f;

            var relEgyptUgarit = world.Diplomacy.GetOrCreateRelationship(1, 3);
            relEgyptUgarit.Trust = 0.70f;
            relEgyptUgarit.Hostility = 0.10f;
            relEgyptUgarit.EconomicInterdependence = 0.60f;
            world.Diplomacy.ProposeTreaty(TreatyType.DefensiveAlliance, 1, 3, initialDate, 0, mutualDefense: true);

            var relEgyptByblos = world.Diplomacy.GetOrCreateRelationship(1, 5);
            relEgyptByblos.Trust = 0.80f;
            relEgyptByblos.Hostility = 0.05f;
            relEgyptByblos.EconomicInterdependence = 0.70f;
            world.Diplomacy.ProposeTreaty(TreatyType.BilateralTradeAgreement, 1, 5, initialDate, 1800, tariffDiscount: 0.25f);

            // Non-State Actors
            world.Diplomacy.RegisterNonStateActor("Peleset Coastal Raiders", NonStateActorType.PirateFlotilla, 2, 2, 150, 1200f, 350f, 0.85f);
            world.Diplomacy.RegisterNonStateActor("Habiru Mercenary Outlaws", NonStateActorType.MercenaryCompany, 4, 4, 90, 500f, 220f, 0.50f);

            // 7. Trade Nodes & Blockades
            var nodeDelta = world.Trade.RegisterNode(TradeNodeType.PortHarbor, 1, 1, "Pi-Ramesses Fortified Harbor", 0f, 0f);
            var nodeUgarit = world.Trade.RegisterNode(TradeNodeType.PortHarbor, 3, 3, "Ugarit Blockaded Harbor", 400f, 600f);
            var nodeByblos = world.Trade.RegisterNode(TradeNodeType.PortHarbor, 5, 5, "Byblos Anchorage", 300f, 400f);

            world.Trade.RegisterRoute(nodeDelta.NodeId, nodeByblos.NodeId, 400f, EdgeTerrainType.CoastalSeaLane, TransportMode.CoastalMerchantGalley, 40f, 0.025f, 0.25f, 400f);
            world.Trade.RegisterRoute(nodeByblos.NodeId, nodeUgarit.NodeId, 250f, EdgeTerrainType.CoastalSeaLane, TransportMode.CoastalMerchantGalley, 25f, 0.040f, 0.45f, 200f); // High hazard

            // 8. Chronicle Context
            world.Chronicle.RecordEvent(0, InternationalEventType.DiplomaticCrisisErupted, 1, 1, 1, initialDate, 3,
                "Year 1177 BCE: The Late Bronze Age Collapse engulfs the Mediterranean. Mycenae and Hattusa burn; Sea Peoples war fleets descend on the Delta as Pharaoh Ramesses III mobilizes the realm.");

            return world;
        }
    }
}
