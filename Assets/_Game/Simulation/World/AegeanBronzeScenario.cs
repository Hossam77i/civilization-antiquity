using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Projects;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Agronomy;
using Game.Time;

namespace Game.Simulation.World
{
    /// <summary>
    /// Scenario B: Aegean Bronze Age (~1300 BCE).
    /// Represents Mycenaean Greece and Minoan Crete under Mediterranean winter-rain hydrology.
    /// Operates on the exact same generic SimulationWorld and subsystem engines as the Nile scenario,
    /// proving complete decoupling from Egyptian/Nile assumptions.
    /// </summary>
    public static class AegeanBronzeScenario
    {
        public static SimulationWorld CreateDefault(ulong masterSeed = 9999UL)
        {
            var initialDate = new HistoricalDate(-1300, 1, 1);
            var world = new SimulationWorld(masterSeed, initialDate);

            // Configure Mediterranean Winter Rain hydrology policy
            world.Hydrology.Policy = HydrologyPolicy.DefaultMediterranean;

            // 1. Polities
            var mycenaePolity = new PolityState(10, "Kingdom of Mycenae", initialTreasuryDeben: 400.0f, initialGrainTons: 850.0f, capitalId: 101);
            mycenaePolity.Structure = GovernmentStructure.CreateAegeanWanaxKingdom();
            mycenaePolity.Budget.AdministrationShare = 0.20f;
            mycenaePolity.Budget.MilitaryShare = 0.35f;
            mycenaePolity.Budget.InfrastructureShare = 0.20f;
            mycenaePolity.Budget.EducationShare = 0.10f;
            mycenaePolity.Budget.ResearchShare = 0.10f;
            mycenaePolity.Budget.EmergencyReliefShare = 0.05f;
            mycenaePolity.Budget.NormalizeShares();

            mycenaePolity.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.AgriculturalHarvestTithes, 0.10f));
            mycenaePolity.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.MarketTransactionTariff, 0.04f));
            mycenaePolity.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.ResourceExtractionRoyalty, 0.08f));
            mycenaePolity.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.PropertySilverTax, 0.02f));

            mycenaePolity.AddActivePolicy(new ActivePolicy(PolicyType.StandardTaxation, "policy.wanax_tithes", "Wanax Decree of Agricultural and Trade Tithes"));

            var knossosPolity = new PolityState(11, "Minoan Knossos", initialTreasuryDeben: 600.0f, initialGrainTons: 1100.0f, capitalId: 102);
            knossosPolity.Structure = GovernmentStructure.CreateBronzeAgePalaceMonarchy();
            knossosPolity.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.AgriculturalHarvestTithes, 0.12f));
            knossosPolity.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.MarketTransactionTariff, 0.05f));

            world.AddPolity(mycenaePolity);
            world.AddPolity(knossosPolity);

            // 2. Settlements
            var mycenae = new SettlementState(101, 10, 10, "Mycenae Citadel", 101);
            var knossos = new SettlementState(102, 11, 11, "Knossos Palace Harbor", 102);

            world.AddSettlement(mycenae);
            world.AddSettlement(knossos);

            // 3. Markets
            var mycenaeMarket = new MarketState(101, 101, 10, "Mycenae Agora", taxRate: 0.03f, securityRisk: 0.02f, storageCap: 8000f);
            mycenaeMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.OliveOil,
                CurrentStock = 600f,
                DailySupply = 20f,
                DailyDemand = 8f,
                BaselinePrice = 2.0f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 2.0f
            });
            mycenaeMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 1200f,
                DailySupply = 25f,
                DailyDemand = 10f,
                BaselinePrice = 2.8f,
                ElasticityExponent = 1.1f,
                LastSpotPrice = 2.8f
            });
            mycenaeMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CedarTimber,
                CurrentStock = 100f,
                DailySupply = 3f,
                DailyDemand = 12f,
                BaselinePrice = 7.5f,
                ElasticityExponent = 1.4f,
                LastSpotPrice = 7.5f
            });
            mycenaeMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = 15f,
                DailySupply = 2f,
                DailyDemand = 8f,
                BaselinePrice = 16.0f,
                ElasticityExponent = 1.3f,
                LastSpotPrice = 16.0f
            });
            mycenaeMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainBarley,
                CurrentStock = 900f,
                DailySupply = 30f,
                DailyDemand = 25f,
                BaselinePrice = 1.0f,
                ElasticityExponent = 1.5f,
                LastSpotPrice = 1.0f
            });

            var knossosMarket = new MarketState(102, 102, 11, "Knossos Harbor Exchange", taxRate: 0.04f, securityRisk: 0.01f, storageCap: 10000f);
            knossosMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.OliveOil,
                CurrentStock = 50f,
                DailySupply = 4f,
                DailyDemand = 25f,
                BaselinePrice = 5.5f,
                ElasticityExponent = 1.3f,
                LastSpotPrice = 5.5f
            });
            knossosMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CedarTimber,
                CurrentStock = 1800f,
                DailySupply = 40f,
                DailyDemand = 15f,
                BaselinePrice = 3.5f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 3.5f
            });
            knossosMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = 60f,
                DailySupply = 5f,
                DailyDemand = 5f,
                BaselinePrice = 12.0f,
                ElasticityExponent = 1.1f,
                LastSpotPrice = 12.0f
            });
            knossosMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainBarley,
                CurrentStock = 1200f,
                DailySupply = 35f,
                DailyDemand = 30f,
                BaselinePrice = 0.9f,
                ElasticityExponent = 1.5f,
                LastSpotPrice = 0.9f
            });

            world.AddMarket(mycenaeMarket);
            world.AddMarket(knossosMarket);

            // 4. Crops
            var barley = new CropDefinition(
                10,
                "crop.aegean_barley",
                "Aegean Winter Barley",
                2500,
                optimalTempC: 20f,
                baseTempC: 6f,
                droughtTolerance: 0.70f,
                floodTolerance: 0.30f,
                salinityTolerance: 0.40f,
                totalGdd: 1400,
                plantStartDay: 270,
                plantEndDay: 300,
                stages: Array.Empty<CropStageProfile>(),
                baseYieldKg: 1200f,
                seedKg: 100f,
                laborHours: 90f,
                perishability: 0.001f,
                harvestCommodityId: (ushort)CommodityType.GrainBarley);

            world.RegisterCrop(barley);

            // 4b. Agronomic Varieties & Breeds (Stage 2.0 Baseline)
            var aegeanBarley = new AgronomicVariety(
                301,
                10,
                "variety.barley.aegean_two_row",
                "Aegean Two-Row Winter Barley",
                AgronomicVarietyType.UnimprovedLandrace,
                originKingdomId: 10,
                yieldMult: 1.0f,
                waterMult: 1.0f,
                fertMult: 1.0f,
                drought: 0.70f,
                salinity: 0.40f,
                flood: 0.30f,
                gddMult: 1.0f,
                stability: 0.80f,
                perishability: 1.0f,
                nutrition: 1.0f,
                seedRetention: 0.10f,
                preferredSoil: SoilType.Calcareous,
                adaptationScore: 0.88f,
                isLocallyAdapted: true,
                isCommercialized: true,
                tradeoffSummary: "Traditional Mediterranean terraced barley adapted to thin limestone soils.");
            world.RegisterVariety(aegeanBarley);

            var cretanSheep = new LivestockBreed(
                401,
                LivestockSpecies.Sheep,
                LivestockBreedType.WoolFiberSpecialized,
                "breed.sheep.cretan_longwool",
                "Cretan Longwool Sheep",
                originKingdomId: 11,
                generationIndex: 2,
                draftPower: 0.1f,
                milkWeekly: 12.0f,
                meatYield: 38.0f,
                woolQuality: 0.85f,
                endurance: 1.0f,
                diseaseResist: 0.70f,
                droughtTol: 0.75f,
                fertility: 1.1f,
                dailyFeedKg: 1.8f,
                heatTol: 0.80f,
                tradeoffSummary: "High-grade dense fleece specialized for Aegean palace textile export.");
            world.RegisterBreed(cretanSheep);

            var mountainGoat = new LivestockBreed(
                402,
                LivestockSpecies.Goats,
                LivestockBreedType.TraditionalLandrace,
                "breed.goat.aegean_kri_kri",
                "Aegean Rugged Mountain Goat",
                originKingdomId: 10,
                generationIndex: 1,
                draftPower: 0.05f,
                milkWeekly: 10.0f,
                meatYield: 30.0f,
                woolQuality: 0.40f,
                endurance: 1.30f,
                diseaseResist: 0.85f,
                droughtTol: 0.85f,
                fertility: 1.25f,
                dailyFeedKg: 1.2f,
                heatTol: 0.85f,
                tradeoffSummary: "Extremely hardy scrub forager capable of surviving rocky limestone slopes.");
            world.RegisterBreed(mountainGoat);

            var terraceKnowledge = new AgriculturalKnowledgeRecord(
                101,
                10,
                "agriknow.aegean_terrace_water_conservation",
                "Aegean Hillside Terracing & Water Conservation",
                AgriculturalKnowledgeTier.CultivationCapability,
                relatedCropId: 10,
                competence: 0.75f,
                isPublicPractice: true,
                yieldBonus: 0.05f,
                waterBonus: 0.08f);
            world.AddAgriculturalKnowledge(terraceKnowledge);

            // 5. Terraced Field Parcels
            for (uint p = 101; p <= 104; p++)
            {
                var parcel = FieldParcelState.CreateDefault(p, 10, 101, SoilType.Calcareous);
                parcel.BaseFertility = 180;
                parcel.SoilMoisture = 150;
                world.AddParcel(parcel);
            }

            // 6. Natural Resource Deposits
            var laurionCopper = new ResourceDeposit(10, 10, "Laurion Hills Copper Lode", CommodityType.CopperOre, ResourceTier.StrategicMetal, isRenewable: false, reservesTons: 4000f, accessibility: 0.80f, laborHoursPerTon: 16f);
            var cretanPines = new ResourceDeposit(11, 11, "Mount Ida Timber Forest", CommodityType.CedarTimber, ResourceTier.StrategicMetal, isRenewable: true, reservesTons: 9000f, accessibility: 0.70f, laborHoursPerTon: 15f);

            world.AddResource(laurionCopper);
            world.AddResource(cretanPines);

            // 7. Population Cohorts
            var mycenaeanMiners = new DemographicCohort(101, 10, 101, 10, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, headcount: 120);
            var mycenaeanSmiths = new DemographicCohort(102, 10, 101, 10, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, headcount: 25);
            var mycenaeanFarmers = new DemographicCohort(103, 10, 101, 10, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 3000);
            var cretanWoodcutters = new DemographicCohort(104, 11, 102, 11, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 250);

            mycenae.AddCohort(mycenaeanMiners);
            mycenae.AddCohort(mycenaeanSmiths);
            mycenae.AddCohort(mycenaeanFarmers);
            knossos.AddCohort(cretanWoodcutters);

            world.AddCohort(mycenaeanMiners);
            world.AddCohort(mycenaeanSmiths);
            world.AddCohort(mycenaeanFarmers);
            world.AddCohort(cretanWoodcutters);

            // 8. Extraction Jobs
            var laurionJob = new ResourceExtractionJob(10, laurionCopper.DepositId, mycenae.SettlementId, mycenaeanMiners.CohortId, 360f, true);
            world.AddExtractionJob(laurionJob);

            // 9. Crafts & Workshops
            var weaponsCraft = new CraftDefinition(
                10,
                "craft.mycenaean_swords",
                "Mycenaean Bronze Naue II Swords",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
                primaryInput: CommodityType.CopperOre,
                primaryInputQty: 2.5f,
                secondaryInput: CommodityType.CedarTimber,
                secondaryInputQty: 0.5f,
                output: CommodityType.BronzeWeapons,
                outputQty: 1.0f,
                laborHours: 14f);
            world.RegisterCraft(weaponsCraft);

            var armory = new Workshop(101, 101, 10, 10, "Mycenae Royal Armory", masterPersonId: 501, isForeignMaster: false, enterpriseId: 10);
            armory.AssignCohort(mycenaeanSmiths);
            mycenae.AddWorkshop(armory);
            world.AddWorkshop(armory);

            var wanaxArmoryEnterprise = new Enterprise(10, 10, "Wanax Palace Workshops", 600f, false, 501, EnterpriseOwnershipType.StateOwned);
            wanaxArmoryEnterprise.AddWorkshop(armory.WorkshopId);
            world.AddEnterprise(wanaxArmoryEnterprise);

            // 10. Military Formation
            var palaceGuard = new MilitaryFormation(101, 10, 101, "Mycenaean Citadel Guard", FormationType.SpearmenInfantry, recruits: 30, trainedSoldiers: 90, veterans: 30, officerSkill: 1.4f);
            palaceGuard.EquippedWeaponsCount = 120;
            mycenae.AddFormation(palaceGuard);
            world.AddFormation(palaceGuard);

            // 11. Individual Agent (LOD 0)
            var chiefSmith = new IndividualAgentState(501, 10, 101, 10, "Karpathos Master Armorer", AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIV_SeniorSpecialist, initialWealth: 60f, isForeign: false)
            {
                AffiliatedWorkshopId = armory.WorkshopId,
                EmployerEnterpriseId = wanaxArmoryEnterprise.EnterpriseId
            };
            world.AddIndividualAgent(chiefSmith);

            // 12. Government Institutions & Officials
            var lawagetas = new IndividualAgentState(601, 10, 101, 10, "Echelos Lawagetas", AgeBracket.Adult, ProfessionCategory.SpecialistMilitaryInstructor, SkillTier.TierV_MasterExpert, initialWealth: 200f)
            {
                AffiliatedInstitutionId = 102,
                OfficeTitle = "Leader of the Host (Lawagetas)",
                Loyalty = 0.92f,
                MonthlySalarySilverDeben = 14f
            };
            var scribeArchivist = new IndividualAgentState(602, 10, 101, 10, "Alkaios Linear B Scribe", AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIV_SeniorSpecialist, initialWealth: 110f)
            {
                AffiliatedInstitutionId = 103,
                OfficeTitle = "Master of the Linear B Archives",
                Loyalty = 0.88f,
                MonthlySalarySilverDeben = 10f
            };
            world.AddIndividualAgent(lawagetas);
            world.AddIndividualAgent(scribeArchivist);

            var megaronPalace = new GovernmentInstitution(101, 10, 101, InstitutionCategory.PalaceAdministration, "Wanax Megaron Central Palace", 9.0f, lawagetas.AgentId);
            megaronPalace.AddStaffAgent(lawagetas.AgentId);

            var militaryBureau = new GovernmentInstitution(102, 10, 101, InstitutionCategory.MilitaryCommandAndArmory, "Lawagetas War Office & Chariot Registry", 8.0f, lawagetas.AgentId);
            militaryBureau.AddStaffAgent(lawagetas.AgentId);

            var tabletArchive = new GovernmentInstitution(103, 10, 101, InstitutionCategory.TaxAndCadastralAssessment, "Linear B Tablet Administrative Archive", 7.0f, scribeArchivist.AgentId);
            tabletArchive.AddStaffAgent(scribeArchivist.AgentId);

            world.AddInstitution(megaronPalace);
            world.AddInstitution(militaryBureau);
            world.AddInstitution(tabletArchive);

            // 13. Public Infrastructure Projects
            var roadDef = new ProjectDefinition(10, "project.cyclopean_road", "Cyclopean Highway & Bridge", InfrastructureCategory.PavedRoadNetwork, totalCapital: 250f, totalLaborHours: 5000f, totalEngineeringHours: 400f, maintenanceRate: 0.02f, arableExpansionHectares: 0f, transportCostReduction: 0.30f);
            world.RegisterProjectDefinition(roadDef);

            var roadProject = new ProjectState(10, 10, 10, 101, "Argolid Cyclopean Highway")
            {
                Stage = ProjectLifecycleStage.Construction,
                PledgedCapital = 120f
            };
            world.AddProject(roadProject);

            // Initial Chronicle entry
            world.Chronicle.RecordEvent(0, International.Chronicle.InternationalEventType.ProductionCycleCompleted, 10, 10, 10, initialDate, 1,
                "The Aegean Bronze vertical slice begins at Mycenae and Knossos in Year -1300 BCE; Mediterranean winter hydrology established.");

            return world;
        }
    }
}
