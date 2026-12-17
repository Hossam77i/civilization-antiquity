using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.Economy.Projects;
using Game.International.Aid;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Simulation.Crafts;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.Resources;
using Game.Simulation.Diplomacy;
using Game.Simulation.Trade;
using Game.Simulation.Monuments;
using Game.Agronomy;
using Game.Time;

namespace Game.Simulation.World
{
    /// <summary>
    /// Builder for the authoritative Bronze Age Nile River Valley vertical slice scenario (~1250 BCE).
    /// Instantiates historical political entities, settlements, agricultural basins, craft workshops,
    /// markets, military formations, and international connections.
    /// Strictly deterministic and free of presentation dependencies.
    /// </summary>
    public static class BronzeAgeNileScenario
    {
        public const ulong DefaultSeed = 4242UL;
        public const int DefaultInitialYearBce = -1250;

        /// <summary>
        /// Creates and populates a fully initialized SimulationWorld for the Bronze Age Nile vertical slice.
        /// </summary>
        public static SimulationWorld CreateDefault(ulong seed = DefaultSeed)
        {
            var initialDate = new HistoricalDate(DefaultInitialYearBce, 1, 1);
            var world = new SimulationWorld(seed, initialDate);

            // 1. Polities
            var kemet = new PolityState(1, "Kingdom of Kemet (Thebes)", initialTreasuryDeben: 5000f, initialGrainTons: 1500f, capitalId: 1);
            var perRamses = new PolityState(2, "Principality of Per-Ramses (Delta)", initialTreasuryDeben: 3200f, initialGrainTons: 850f, capitalId: 2);
            var gubla = new PolityState(3, "Merchant Principality of Gubla (Byblos)", initialTreasuryDeben: 8500f, initialGrainTons: 350f, capitalId: 3);
            var shasu = new PolityState(4, "Shasu Confederation of the Sinai", initialTreasuryDeben: 800f, initialGrainTons: 120f, capitalId: 4);

            world.AddPolity(kemet);
            world.AddPolity(perRamses);
            world.AddPolity(gubla);
            world.AddPolity(shasu);

            // 2. Settlements
            var thebes = new SettlementState(1, 1, 1, "Thebes (Waset)", 1);
            var delta = new SettlementState(2, 2, 2, "Per-Ramses", 2);
            var byblos = new SettlementState(3, 3, 3, "Gubla (Byblos)", 3);
            var timna = new SettlementState(4, 4, 4, "Timna Encampment", 4);

            // 3. Markets
            var thebesMarket = new MarketState(1, 1, 1, "Thebes Grand Bazaar", taxRate: 0.05f, securityRisk: 0.02f, storageCap: 10000f);
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 1200f,
                DailySupply = 40f,
                DailyDemand = 38f,
                BaselinePrice = 1.0f,
                ElasticityExponent = 1.8f,
                LastSpotPrice = 1.0f
            });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 2500f,
                DailySupply = 25f,
                DailyDemand = 20f,
                BaselinePrice = 4.0f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 4.0f
            });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CedarTimber,
                CurrentStock = 1200f,
                DailySupply = 15f,
                DailyDemand = 10f,
                BaselinePrice = 8.0f,
                ElasticityExponent = 1.4f,
                LastSpotPrice = 8.5f
            });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeIngot,
                CurrentStock = 150f,
                DailySupply = 8f,
                DailyDemand = 8f,
                BaselinePrice = 12.0f,
                ElasticityExponent = 1.1f,
                LastSpotPrice = 12.0f
            });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.LimestoneFlux,
                CurrentStock = 100f,
                DailySupply = 5f,
                DailyDemand = 5f,
                BaselinePrice = 1.5f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 1.5f
            });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeTools,
                CurrentStock = 40f,
                DailySupply = 3f,
                DailyDemand = 6f,
                BaselinePrice = 9.0f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 9.0f
            });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeWeapons,
                CurrentStock = 30f,
                DailySupply = 2f,
                DailyDemand = 8f,
                BaselinePrice = 14.0f,
                ElasticityExponent = 1.3f,
                LastSpotPrice = 14.0f
            });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.SlagByproduct,
                CurrentStock = 0f,
                DailySupply = 0f,
                DailyDemand = 0f,
                BaselinePrice = 0.2f,
                ElasticityExponent = 1.0f,
                LastSpotPrice = 0.2f
            });

            var deltaMarket = new MarketState(2, 2, 2, "Per-Ramses Harbor Market", taxRate: 0.04f, securityRisk: 0.03f, storageCap: 8000f);
            deltaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.GrainEmmerWheat,
                CurrentStock = 800f,
                DailySupply = 25f,
                DailyDemand = 24f,
                BaselinePrice = 1.1f,
                ElasticityExponent = 1.8f,
                LastSpotPrice = 1.1f
            });
            deltaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.FlaxFiber,
                CurrentStock = 600f,
                DailySupply = 20f,
                DailyDemand = 18f,
                BaselinePrice = 2.5f,
                ElasticityExponent = 1.0f,
                LastSpotPrice = 2.5f
            });

            var gublaMarket = new MarketState(3, 3, 3, "Byblos Phoenician Port", taxRate: 0.03f, securityRisk: 0.01f, storageCap: 12000f);
            gublaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CedarTimber,
                CurrentStock = 2500f,
                DailySupply = 50f,
                DailyDemand = 30f,
                BaselinePrice = 5.0f,
                ElasticityExponent = 1.2f,
                LastSpotPrice = 5.0f
            });
            gublaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.BronzeIngot,
                CurrentStock = 400f,
                DailySupply = 15f,
                DailyDemand = 10f,
                BaselinePrice = 10.0f,
                ElasticityExponent = 1.1f,
                LastSpotPrice = 10.0f
            });

            var timnaMarket = new MarketState(4, 4, 4, "Sinai Caravan Exchange", taxRate: 0.02f, securityRisk: 0.08f, storageCap: 3000f);
            timnaMarket.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.CopperOre,
                CurrentStock = 1800f,
                DailySupply = 35f,
                DailyDemand = 15f,
                BaselinePrice = 2.5f,
                ElasticityExponent = 1.1f,
                LastSpotPrice = 2.5f
            });

            world.AddMarket(thebesMarket);
            world.AddMarket(deltaMarket);
            world.AddMarket(gublaMarket);
            world.AddMarket(timnaMarket);

            // 4. Crops
            var emmerWheat = new CropDefinition(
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
                plantStartDay: 120, // Peret sowing window
                plantEndDay: 150,
                stages: Array.Empty<CropStageProfile>(),
                baseYieldKg: 1500f,
                seedKg: 120f,
                laborHours: 100f,
                perishability: 0.001f,
                harvestCommodityId: (ushort)CommodityType.GrainEmmerWheat);

            world.RegisterCrop(emmerWheat);

            // 4b. Agronomic Varieties & Breeds (Stage 2.0 Baseline)
            var fayumEmmer = new AgronomicVariety(
                101,
                1,
                "variety.emmer.fayum_alluvial_traditional",
                "Fayum Alluvial Emmer Landrace",
                AgronomicVarietyType.UnimprovedLandrace,
                originKingdomId: 1,
                yieldMult: 1.0f,
                waterMult: 1.0f,
                fertMult: 1.0f,
                drought: 0.55f,
                salinity: 0.35f,
                flood: 0.85f,
                gddMult: 1.0f,
                stability: 0.75f,
                perishability: 1.0f,
                nutrition: 1.0f,
                seedRetention: 0.12f,
                preferredSoil: SoilType.AlluvialSilt,
                adaptationScore: 0.90f,
                isLocallyAdapted: true,
                isCommercialized: true,
                tradeoffSummary: "Native Nile floodplain emmer landrace optimized for post-Akhet sowing.");
            world.RegisterVariety(fayumEmmer);

            var upperEgyptianBarley = new AgronomicVariety(
                102,
                1,
                "variety.barley.upper_egyptian_hardy",
                "Upper Egyptian Hardy Barley",
                AgronomicVarietyType.DroughtResistant,
                originKingdomId: 1,
                yieldMult: 0.90f,
                waterMult: 0.75f,
                fertMult: 0.80f,
                drought: 0.80f,
                salinity: 0.60f,
                flood: 0.40f,
                gddMult: 0.88f,
                stability: 0.85f,
                preferredSoil: SoilType.SandyLoam,
                adaptationScore: 0.85f,
                isLocallyAdapted: true,
                isCommercialized: true,
                tradeoffSummary: "Drought and salinity resilient landrace sacrificing peak yield for harvest security.");
            world.RegisterVariety(upperEgyptianBarley);

            var damiettaOx = new LivestockBreed(
                201,
                LivestockSpecies.Cattle,
                LivestockBreedType.DraftWorkSpecialized,
                "breed.cattle.damietta_plow_ox",
                "Damietta Heavy Plow Ox",
                originKingdomId: 1,
                generationIndex: 3,
                draftPower: 1.35f,
                milkWeekly: 8.0f,
                meatYield: 220.0f,
                woolQuality: 0.0f,
                endurance: 1.20f,
                diseaseResist: 0.75f,
                droughtTol: 0.50f,
                fertility: 0.90f,
                dailyFeedKg: 12.0f,
                heatTol: 0.80f,
                tradeoffSummary: "High draft muscle for alluvial plowing at the cost of 50% higher daily feed demand.");
            world.RegisterBreed(damiettaOx);

            var sahelianSheep = new LivestockBreed(
                202,
                LivestockSpecies.Sheep,
                LivestockBreedType.TraditionalLandrace,
                "breed.sheep.sahelian_fat_tail",
                "Sahelian Fat-Tailed Sheep",
                originKingdomId: 1,
                generationIndex: 2,
                draftPower: 0.1f,
                milkWeekly: 14.0f,
                meatYield: 45.0f,
                woolQuality: 0.60f,
                endurance: 1.10f,
                diseaseResist: 0.80f,
                droughtTol: 0.85f,
                fertility: 1.20f,
                dailyFeedKg: 2.2f,
                heatTol: 0.90f,
                tradeoffSummary: "Fat-tail nutrient reserve allows endurance through dry seasons with moderate fleece.");
            world.RegisterBreed(sahelianSheep);

            var basinKnowledge = new AgriculturalKnowledgeRecord(
                1,
                1,
                "agriknow.nile_basin_inundation_system",
                "Traditional Nile Basin Inundation & Silt Trapping",
                AgriculturalKnowledgeTier.ProductionCapability,
                relatedCropId: 1,
                competence: 0.85f,
                isPublicPractice: true,
                yieldBonus: 0.05f,
                waterBonus: 0.08f);
            world.AddAgriculturalKnowledge(basinKnowledge);

            // 5. Agricultural Parcels (Thebes Nile Basin)
            for (uint p = 1; p <= 6; p++)
            {
                var parcel = FieldParcelState.CreateDefault(p, 1, 1, SoilType.AlluvialSilt);
                parcel.BaseFertility = 210;
                parcel.SoilMoisture = 180;
                world.AddParcel(parcel);
            }

            // Apply initial seasonal hydrology (Akhet floodwaters)
            world.ExecuteSeasonalHydrologyStep(initialDate);

            // 6. Crafts & Workshops
            var bronzeCraft = new CraftDefinition(
                1,
                "craft.bronze_casting",
                "Bronze Smelting & Tool Casting",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
                primaryInput: CommodityType.CopperOre,
                primaryInputQty: 2.0f,
                secondaryInput: CommodityType.CedarTimber,
                secondaryInputQty: 0.5f,
                output: CommodityType.BronzeIngot,
                outputQty: 1.0f,
                laborHours: 12f);

            world.RegisterCraft(bronzeCraft);

            var multiInputBronzeCraft = new CraftDefinition(
                2,
                "craft.advanced_bronze_tooling",
                "Advanced Bronze Tooling & Weaponry Casting",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierII_Journeyman,
                inputs: new MaterialPortion[]
                {
                    new(CommodityType.CopperOre, 3.0f),
                    new(CommodityType.CedarTimber, 1.0f),
                    new(CommodityType.LimestoneFlux, 0.5f)
                },
                outputs: new MaterialPortion[]
                {
                    new(CommodityType.BronzeWeapons, 1.0f),
                    new(CommodityType.BronzeTools, 1.0f)
                },
                byproducts: new MaterialPortion[]
                {
                    new(CommodityType.SlagByproduct, 0.8f)
                },
                laborHours: 16f,
                requiredTechId: 1,
                requiredTechStage: TechnologyAdoptionStage.TheoreticalKnowledge);
            world.RegisterCraft(multiInputBronzeCraft);

            var thebesBronzeFoundry = new Workshop(1, 1, 1, 1, "Theban Royal Bronze Foundry", masterPersonId: 101, isForeignMaster: false, enterpriseId: 1);
            thebesBronzeFoundry.ToolEfficiencyMultiplier = 1.25f;
            thebesBronzeFoundry.AssignedExpertAgentId = 301;
            thebes.AddWorkshop(thebesBronzeFoundry);
            world.AddWorkshop(thebesBronzeFoundry);

            var royalBronzeWorks = new Enterprise(1, 1, "Theban Royal Metallurgical Bureau", 800f, false, 101, EnterpriseOwnershipType.StateOwned);
            royalBronzeWorks.AddWorkshop(thebesBronzeFoundry.WorkshopId);
            world.AddEnterprise(royalBronzeWorks);

            var byblosFoundry = new Workshop(2, 3, 3, 1, "Byblos Maritime Smelter", masterPersonId: 301, isForeignMaster: true);
            byblosFoundry.ToolEfficiencyMultiplier = 1.50f;
            byblos.AddWorkshop(byblosFoundry);
            world.AddWorkshop(byblosFoundry);

            // 7. Population Cohorts
            var farmersCohort = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 4500);
            var apprenticeArtisans = new DemographicCohort(2, 1, 1, 1, AgeBracket.Youth, ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice, headcount: 60);
            var masterSmiths = new DemographicCohort(3, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, headcount: 30);
            var scribesCohort = new DemographicCohort(4, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIII_Craftsman, headcount: 20);

            thebesBronzeFoundry.AssignCohort(apprenticeArtisans);
            thebesBronzeFoundry.AssignCohort(masterSmiths);

            thebes.AddCohort(farmersCohort);
            thebes.AddCohort(apprenticeArtisans);
            thebes.AddCohort(masterSmiths);
            thebes.AddCohort(scribesCohort);

            world.AddCohort(farmersCohort);
            world.AddCohort(apprenticeArtisans);
            world.AddCohort(masterSmiths);
            world.AddCohort(scribesCohort);

            var byblosMerchants = new DemographicCohort(5, 3, 3, 3, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIV_SeniorSpecialist, headcount: 500);
            byblos.AddCohort(byblosMerchants);
            world.AddCohort(byblosMerchants);

            var sinaiMiners = new DemographicCohort(6, 4, 4, 4, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, headcount: 150);
            timna.AddCohort(sinaiMiners);
            world.AddCohort(sinaiMiners);

            // Individual Agents (LOD 0 Specialists)
            var amenhotep = new IndividualAgentState(101, 1, 1, 1, "Amenhotep", AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, initialWealth: 35f, isForeign: false)
            {
                AffiliatedWorkshopId = thebesBronzeFoundry.WorkshopId,
                EmployerEnterpriseId = royalBronzeWorks.EnterpriseId
            };
            var wenamun = new IndividualAgentState(301, 3, 1, 1, "Wenamun of Byblos", AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert, initialWealth: 150f, isForeign: true)
            {
                AffiliatedWorkshopId = thebesBronzeFoundry.WorkshopId,
                ActiveContractId = 1
            };
            world.AddIndividualAgent(amenhotep);
            world.AddIndividualAgent(wenamun);

            // 8. Natural Resource Deposits
            var timnaCopper = new ResourceDeposit(1, 4, "Timna Valley Copper Mines", CommodityType.CopperOre, ResourceTier.StrategicMetal, isRenewable: false, reservesTons: 5000f, accessibility: 0.85f, laborHoursPerTon: 18f);
            var lebanonCedars = new ResourceDeposit(2, 3, "Mount Lebanon Cedar Forests", CommodityType.CedarTimber, ResourceTier.StrategicMetal, isRenewable: true, reservesTons: 12000f, accessibility: 0.75f, laborHoursPerTon: 14f);

            world.AddResource(timnaCopper);
            world.AddResource(lebanonCedars);

            var copperJob = new ResourceExtractionJob(1, timnaCopper.DepositId, timna.SettlementId, sinaiMiners.CohortId, 450f, true);
            world.AddExtractionJob(copperJob);

            // 9. Military Formations
            var royalGuard = new MilitaryFormation(1, 1, 1, "Theban Royal Guard of Amun", FormationType.SpearmenInfantry, recruits: 40, trainedSoldiers: 120, veterans: 40, officerSkill: 1.5f);
            royalGuard.EquippedWeaponsCount = 160;
            thebes.AddFormation(royalGuard);
            world.AddFormation(royalGuard);

            // 10. Research & Technology
            var bronzeTech = new TechnologyState(1, 1, "tech.improved_bronze_alloys", ResearchDomain.MetallurgyAndAlloying, requiredArtisans: 4);
            bronzeTech.TheoreticalKnowledgeProgress = 0.60f;
            bronzeTech.PrototypeTestingProgress = 0.40f;
            world.AddTechnology(bronzeTech);

            var metallurgyProject = new ResearchProject(1, "proj.metallurgical_advancement", ResearchDomain.MetallurgyAndAlloying, reqTheoretical: 100f, reqExperimental: 60f, initialDate);
            metallurgyProject.AddParticipant(new ResearchParticipant
            {
                KingdomId = 1,
                ContributedScholarsCount = 4,
                ContributedFundingDebenPerMonth = 25f,
                ContributedMaterialValueDeben = 15f,
                IPRight = IntellectualPropertyRight.SoleProprietary,
                OwnershipShareRatio = 1.0f
            });
            world.AddResearchProject(metallurgyProject);

            // 11. International Systems (Expert Contract & Strategic Dependency)
            var foreignContract = new ExpertContract
            {
                ContractId = 1,
                ExpertPersonId = 301,
                OriginKingdomId = 3,
                EmployerKingdomId = 1,
                Profession = ProfessionCategory.CraftMetallurgist,
                SkillTier = SkillTier.TierV_MasterExpert,
                ContractType = ExpertContractType.ApprenticeshipAndTeachingMission,
                MonthlySalaryDeben = 30f,
                DurationMonths = 12,
                ElapsedMonths = 0,
                StartDate = initialDate,
                ExpirationDate = new HistoricalDate(-1249, 1, 1),
                RequiredApprenticeTrainees = 4,
                TrainedApprenticesCount = 0,
                PenaltyEscrowDeposit = 150f,
                IsActive = true
            };
            world.AddExpertContract(foreignContract);

            var cedarDependency = new StrategicDependencyRecord(
                DependencyDimension.CriticalRawMaterialsAndTimber,
                sourceActorId: 3,
                dependentActorId: 1,
                actualReliance: 0.70f,
                strategicCriticality: 0.80f,
                substitutability: 0.25f,
                timeToReplaceMonths: 18,
                exposure: 0.75f,
                confidence: 0.90f);
            world.AddStrategicDependency(cedarDependency);

            // 12. Government Institutions & Scribe Officials
            var vizierPaser = new IndividualAgentState(201, 1, 1, 1, "Paser (Southern Vizier)", AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierV_MasterExpert, initialWealth: 250f)
            {
                AffiliatedInstitutionId = 1,
                OfficeTitle = "Vizier of Upper Egypt",
                Loyalty = 0.95f,
                MonthlySalarySilverDeben = 15f
            };
            var chiefScribe = new IndividualAgentState(202, 1, 1, 1, "Amenhotep son of Hapu", AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierV_MasterExpert, initialWealth: 180f)
            {
                AffiliatedInstitutionId = 2,
                OfficeTitle = "Overseer of the Royal Chancery & Scribes",
                Loyalty = 0.90f,
                MonthlySalarySilverDeben = 12f
            };
            var granaryOverseer = new IndividualAgentState(203, 1, 1, 1, "Sennefer", AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIV_SeniorSpecialist, initialWealth: 120f)
            {
                AffiliatedInstitutionId = 3,
                OfficeTitle = "Overseer of the Double Granary",
                Loyalty = 0.88f,
                MonthlySalarySilverDeben = 10f
            };

            world.AddIndividualAgent(vizierPaser);
            world.AddIndividualAgent(chiefScribe);
            world.AddIndividualAgent(granaryOverseer);

            var palaceCourt = new GovernmentInstitution(1, 1, 1, InstitutionCategory.PalaceAdministration, "Theban Royal Palace & Vizier's Court", 10.0f, vizierPaser.AgentId);
            palaceCourt.AddStaffAgent(vizierPaser.AgentId);

            var scribalChancery = new GovernmentInstitution(2, 1, 1, InstitutionCategory.ScribalChanceryAndArchives, "Chancery of Scribes & Cadastral Assessors", 8.0f, chiefScribe.AgentId);
            scribalChancery.AddStaffAgent(chiefScribe.AgentId);

            var royalGranaryBureau = new GovernmentInstitution(3, 1, 1, InstitutionCategory.GranaryAndRationDepartment, "Double Granary Department of Thebes", 6.0f, granaryOverseer.AgentId);
            royalGranaryBureau.AddStaffAgent(granaryOverseer.AgentId);

            world.AddInstitution(palaceCourt);
            world.AddInstitution(scribalChancery);
            world.AddInstitution(royalGranaryBureau);

            // 13. Public Infrastructure Projects
            var canalDef = new ProjectDefinition(1, "project.fayum_canal", "Fayum Alluvial Canal Extension", InfrastructureCategory.IrrigationCanal, totalCapital: 300f, totalLaborHours: 7200f, totalEngineeringHours: 576f, maintenanceRate: 0.02f, arableExpansionHectares: 50f, transportCostReduction: 0.25f);
            world.RegisterProjectDefinition(canalDef);

            var canalProject = new ProjectState(1, 1, 2, 2, "Fayum Alluvial Irrigation Canal")
            {
                Stage = ProjectLifecycleStage.Construction,
                PledgedCapital = 150f
            };
            world.AddProject(canalProject);

            // Policy
            kemet.AddActivePolicy(new ActivePolicy(PolicyType.StandardTaxation, "policy.pharaonic_tithes", "Royal Edict of Pharaonic Harvest & Trade Tithes"));

            // Register settlements
            world.AddSettlement(thebes);
            world.AddSettlement(delta);
            world.AddSettlement(byblos);
            world.AddSettlement(timna);

            // 14. Stage 2.7 Historical Diplomacy, Treaties & Non-State Actors
            // Relationships
            var relKemetDelta = world.Diplomacy.GetOrCreateRelationship(1, 2);
            relKemetDelta.Trust = 0.85f;
            relKemetDelta.Hostility = 0.05f;
            relKemetDelta.MilitaryCooperation = 0.70f;
            world.Diplomacy.ProposeTreaty(TreatyType.DefensiveAlliance, 1, 2, initialDate, 0, mutualDefense: true);

            var relKemetGubla = world.Diplomacy.GetOrCreateRelationship(1, 3);
            relKemetGubla.Trust = 0.75f;
            relKemetGubla.Hostility = 0.10f;
            relKemetGubla.EconomicInterdependence = 0.65f;
            world.Diplomacy.ProposeTreaty(TreatyType.BilateralTradeAgreement, 1, 3, initialDate, 3600, tariffDiscount: 0.30f);

            var relKemetShasu = world.Diplomacy.GetOrCreateRelationship(1, 4);
            relKemetShasu.Trust = 0.25f;
            relKemetShasu.Hostility = 0.50f;
            relKemetShasu.GrievanceDebt = 150f;

            // Non-State Actors
            world.Diplomacy.RegisterNonStateActor("Shasu Pastoral Host", NonStateActorType.NomadicConfederation, 4, 4, 120, 250f, 180f, 0.40f);
            world.Diplomacy.RegisterNonStateActor("Byblian Cedar Syndicate", NonStateActorType.MerchantSyndicate, 3, 3, 50, 2400f, 60f, 0.10f);
            world.Diplomacy.RegisterNonStateActor("Lukka Maritime Raiders", NonStateActorType.PirateFlotilla, 3, 3, 90, 450f, 220f, 0.65f);
            world.Diplomacy.RegisterNonStateActor("Medjay Desert Auxiliaries", NonStateActorType.MercenaryCompany, 1, 1, 80, 600f, 260f, 0.20f);

            // 15. Stage 2.8 Historical Trade Network, Logistics & Maritime Infrastructure
            // Trade Nodes
            var nodeThebes = world.Trade.RegisterNode(TradeNodeType.MarketCenter, 1, 1, "Thebes River Quay", 0f, 0f);
            var nodeDelta = world.Trade.RegisterNode(TradeNodeType.PortHarbor, 2, 2, "Per-Ramses Port", 0f, 650f);
            var nodeGubla = world.Trade.RegisterNode(TradeNodeType.PortHarbor, 3, 3, "Gubla Maritime Harbor", 350f, 1000f);
            var nodeTimna = world.Trade.RegisterNode(TradeNodeType.CaravanStation, 4, 4, "Timna Desert Oasis", 250f, 500f, isChokepoint: true, chokepoint: ChokepointType.DesertWell);

            // Trade Routes
            world.Trade.RegisterRoute(nodeThebes.NodeId, nodeDelta.NodeId, 650f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 35f, 0.008f, 0.02f, 500f);
            world.Trade.RegisterRoute(nodeDelta.NodeId, nodeThebes.NodeId, 650f, EdgeTerrainType.RiverWaterway, TransportMode.NileSailBoat, 20f, 0.012f, 0.02f, 400f);
            world.Trade.RegisterRoute(nodeDelta.NodeId, nodeGubla.NodeId, 500f, EdgeTerrainType.CoastalSeaLane, TransportMode.CoastalMerchantGalley, 45f, 0.010f, 0.08f, 600f);
            world.Trade.RegisterRoute(nodeGubla.NodeId, nodeDelta.NodeId, 500f, EdgeTerrainType.CoastalSeaLane, TransportMode.CoastalMerchantGalley, 45f, 0.010f, 0.08f, 600f);
            world.Trade.RegisterRoute(nodeDelta.NodeId, nodeTimna.NodeId, 250f, EdgeTerrainType.DesertCaravanTrack, TransportMode.PackDonkey, 25f, 0.025f, 0.15f, 150f);

            // Ports
            world.Trade.RegisterPort(2, 2, "Per-Ramses Delta River Port", PortQualityTier.RiverEstuaryWharf, 8, 150f, 800f, hasShipyard: true, navalSecurity: 0.80f);
            world.Trade.RegisterPort(3, 3, "Gubla Maritime Harbor", PortQualityTier.EngineeredBreakwaterHarbor, 12, 250f, 1500f, hasShipyard: true, navalSecurity: 0.70f);

            // Storage Facilities
            var granaryThebes = world.Trade.RegisterStorage(1, 1, "Thebes Royal Granary Complex", StorageFacilityType.RoyalGranary, 3000f, spoilageProtection: 0.85f, maintenanceDeben: 15f);
            granaryThebes.AddStock(CommodityType.GrainEmmerWheat, 1200f);
            var shedByblos = world.Trade.RegisterStorage(3, 3, "Byblos Timber & Copper Transit Shed", StorageFacilityType.PortTransitShed, 1500f, spoilageProtection: 0.70f, maintenanceDeben: 12f);
            shedByblos.AddStock(CommodityType.CedarTimber, 400f);

            // Customs Border Posts
            world.Trade.RegisterCustomsPost(2, 2, "Delta Customs Quay", tariffRate: 0.05f, transitTollPerTon: 0.40f, strictness: 0.60f, corruption: 0.05f);
            world.Trade.RegisterCustomsPost(3, 3, "Gubla Port Customs", tariffRate: 0.08f, transitTollPerTon: 0.50f, strictness: 0.50f, corruption: 0.10f);

            // Merchant Companies
            world.Trade.RegisterMerchantCompany(1, 1, "Royal Kemet Caravan Guild", initialCapitalDeben: 1500f, riskTolerance: 0.45f, preferredCommodity: CommodityType.GrainEmmerWheat);
            world.Trade.RegisterMerchantCompany(3, 3, "Byblos Maritime Merchant House", initialCapitalDeben: 3500f, riskTolerance: 0.75f, preferredCommodity: CommodityType.CedarTimber);

            // Historical Monuments & Great Projects
            // 1. Great Temple of Amun-Ra at Karnak (Thebes)
            var karnak = new MonumentProject(
                1,
                "Great Temple of Amun-Ra at Karnak",
                MonumentCategory.Religious,
                "Hypostyle Temple Complex",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.SovereignRuler,
                foundingDate: new HistoricalDate(-1500, 1, 1),
                designComplexity: 6.0f,
                engineeringRequirements: EngineeringDiscipline.MonumentalAcoustics | EngineeringDiscipline.StructuralMasonry,
                allocatedBudgetDeben: 8000f,
                monthlyMaintenanceDeben: 25f)
            {
                PlannedCompletionDate = new HistoricalDate(-1350, 1, 1),
                ActualCompletionDate = new HistoricalDate(-1350, 1, 1),
                CurrentPhase = MonumentProjectPhase.CompletedActive,
                TotalProgress = 1.0f,
                PhaseProgress = 1.0f,
                StructuralQuality = 0.90f,
                StructuralCondition = 0.98f,
                SignificanceScore = 88f,
                SignificanceTier = MonumentSignificanceTier.ContinentalWonder,
                IsWonder = true
            };
            karnak.RestoreHistoricalLayer(new HistoricalLayerRecord(
                1,
                new HistoricalDate(-1350, 1, 1),
                1,
                "18th Dynasty Amun-Ra Dedication and Grand Hypostyle Hall",
                qualityContribution: 0.15f,
                significanceContribution: 25f));
            world.Monuments.RestoreProject(karnak);

            // 2. Buhen Frontier Fortress
            var buhen = new MonumentProject(
                2,
                "Buhen Frontier Fortress",
                MonumentCategory.Military,
                "Mudbrick Bastion Fortress",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.SovereignRuler,
                foundingDate: new HistoricalDate(-1800, 1, 1),
                designComplexity: 4.5f,
                engineeringRequirements: EngineeringDiscipline.MonumentalFoundations | EngineeringDiscipline.StructuralMasonry,
                allocatedBudgetDeben: 3500f,
                monthlyMaintenanceDeben: 20f)
            {
                PlannedCompletionDate = new HistoricalDate(-1780, 1, 1),
                ActualCompletionDate = new HistoricalDate(-1780, 1, 1),
                CurrentPhase = MonumentProjectPhase.CompletedActive,
                TotalProgress = 1.0f,
                PhaseProgress = 1.0f,
                StructuralQuality = 0.82f,
                StructuralCondition = 0.85f,
                SignificanceScore = 55f,
                SignificanceTier = MonumentSignificanceTier.National,
                IsWonder = false
            };
            buhen.RestoreHistoricalLayer(new HistoricalLayerRecord(
                2,
                new HistoricalDate(-1780, 1, 1),
                1,
                "Middle Kingdom Southern Frontier Defense Works",
                qualityContribution: 0.10f,
                significanceContribution: 15f));
            world.Monuments.RestoreProject(buhen);

            // 3. Valley of the Kings Royal Tomb
            var royalTomb = new MonumentProject(
                3,
                "Valley of the Kings Royal Tomb",
                MonumentCategory.RoyalPolitical,
                "Hypogeum Rock-Cut Tomb",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.RoyalDynasty,
                foundingDate: new HistoricalDate(-1255, 1, 1),
                designComplexity: 5.0f,
                engineeringRequirements: EngineeringDiscipline.StructuralMasonry,
                allocatedBudgetDeben: 2500f,
                monthlyMaintenanceDeben: 10f)
            {
                PlannedCompletionDate = new HistoricalDate(-1245, 1, 1),
                CurrentPhase = MonumentProjectPhase.PrimaryStructure,
                TotalProgress = 0.40f,
                PhaseProgress = 0.50f,
                StructuralQuality = 0.75f,
                StructuralCondition = 1.0f,
                SignificanceScore = 40f,
                SignificanceTier = MonumentSignificanceTier.National,
                IsWonder = false
            };
            royalTomb.DeliverMaterial(CommodityType.CedarTimber, 50f);
            royalTomb.DeliverMaterial(CommodityType.BronzeTools, 20f);
            world.Monuments.RestoreProject(royalTomb);

            // 4. Delta Irrigation Canal
            var deltaCanal = new MonumentProject(
                4,
                "Eastern Delta Flood Control & Transport Canal",
                MonumentCategory.Hydraulic,
                "Canal & Dike Network",
                kingdomId: 2,
                settlementId: 2,
                territoryId: 2,
                sponsorType: ProjectSponsorType.SovereignRuler,
                foundingDate: new HistoricalDate(-1270, 1, 1),
                designComplexity: 4.0f,
                engineeringRequirements: EngineeringDiscipline.HydraulicEngineering,
                allocatedBudgetDeben: 2200f,
                monthlyMaintenanceDeben: 15f)
            {
                PlannedCompletionDate = new HistoricalDate(-1260, 1, 1),
                ActualCompletionDate = new HistoricalDate(-1260, 1, 1),
                CurrentPhase = MonumentProjectPhase.CompletedActive,
                TotalProgress = 1.0f,
                PhaseProgress = 1.0f,
                StructuralQuality = 0.80f,
                StructuralCondition = 0.92f,
                SignificanceScore = 35f,
                SignificanceTier = MonumentSignificanceTier.Provincial,
                IsWonder = false
            };
            deltaCanal.RestoreHistoricalLayer(new HistoricalLayerRecord(
                3,
                new HistoricalDate(-1260, 1, 1),
                2,
                "Delta Agricultural Basin Dikes and Inundation Outlets",
                qualityContribution: 0.10f,
                significanceContribution: 10f));
            world.Monuments.RestoreProject(deltaCanal);

            world.Monuments.NextProjectId = 5;
            world.Monuments.NextLayerId = 4;

            // Initial Chronicle Entry
            world.Chronicle.RecordEvent(0, InternationalEventType.StrategicDependencyElevated, 1, 1, 1, initialDate, 1,
                "The Kingdom of Kemet vertical slice begins under King Ramses in Year -1250 BCE; royal granaries, flood basins, and bronze workshops prepared.");

            world.Progression.Configure(Game.Simulation.Progression.GamePlayMode.Sandbox, Game.Simulation.Progression.GameDifficultyMode.Standard, 1);

            return world;
        }

        /// <summary>
        /// Creates the progressive "Guided Chronicle" starting Nile settlement:
        /// a modest bronze-age river village at Waset (~520 citizens, limited reserves, 4 raw parcels,
        /// small foundry and river landing, no scribal academy or grand temple yet) designed for gradual growth
        /// across Chapters 1-12 without resource traps or endgame bloat.
        /// </summary>
        public static SimulationWorld CreateGuidedChronicle(
            ulong seed = DefaultSeed,
            Game.Simulation.Progression.GameDifficultyMode difficulty = Game.Simulation.Progression.GameDifficultyMode.Standard)
        {
            var profile = Game.Simulation.Progression.ProgressionCatalog.GetDifficultyProfile(difficulty);
            var initialDate = new HistoricalDate(DefaultInitialYearBce, 1, 1);
            var world = new SimulationWorld(seed, initialDate);
            world.Progression.Configure(Game.Simulation.Progression.GamePlayMode.GuidedChronicle, difficulty, playerKingdomId: 1);

            float startSilver = (float)Math.Round(340f * profile.StartingSilverMultiplier, 1);
            float startGrain = (float)Math.Round(150f * profile.StartingGrainMultiplier, 1);
            float stockMult = profile.StartingMarketStockMultiplier;

            // 1. Polities (Player starts modest; neighbors already trade regionally)
            var waset = new PolityState(1, "Settlement of Waset (Young Thebes)", initialTreasuryDeben: startSilver, initialGrainTons: startGrain, capitalId: 1)
            {
                Stability = 0.74f,
                Legitimacy = 0.72f,
                PublicDiscontent = 0.14f
            };
            var perRamses = new PolityState(2, "Principality of Per-Ramses (Delta)", initialTreasuryDeben: 2200f, initialGrainTons: 650f, capitalId: 2);
            var gubla = new PolityState(3, "Merchant Principality of Gubla (Byblos)", initialTreasuryDeben: 6200f, initialGrainTons: 320f, capitalId: 3);
            var shasu = new PolityState(4, "Shasu Confederation of the Sinai", initialTreasuryDeben: 700f, initialGrainTons: 110f, capitalId: 4);

            world.AddPolity(waset);
            world.AddPolity(perRamses);
            world.AddPolity(gubla);
            world.AddPolity(shasu);

            // Scale Waset court office stipends from imperial capital scale to early village council stipends (~10.5d/mo active)
            var wasetPolitics = world.Politics.GetPolityPolitics(1);
            if (wasetPolitics != null)
            {
                float[] villageStipends = { 4f, 2f, 2f, 2f, 2f };
                for (int o = 0; o < wasetPolitics.OfficeCount && o < villageStipends.Length; o++)
                {
                    var office = wasetPolitics.GetOffice(o);
                    if (office != null) office.MonthlySalaryDeben = villageStipends[o];
                }
            }
            waset.AddTaxPolicy(new TaxObligationPolicy(TaxObligationType.PropertySilverTax, 0.24f, 0f));

            // 2. Settlements
            var thebes = new SettlementState(1, 1, 1, "Waset (Young Thebes)", 1);
            var delta = new SettlementState(2, 2, 2, "Per-Ramses", 2);
            var byblos = new SettlementState(3, 3, 3, "Gubla (Byblos)", 3);
            var timna = new SettlementState(4, 4, 4, "Timna Encampment", 4);

            // 3. Markets (Small starter river exchange < 3500 cap so chartering the Bazaar in Ch 5 is meaningful)
            var thebesMarket = new MarketState(1, 1, 1, "Waset River Landing", taxRate: 0.04f, securityRisk: 0.02f, storageCap: 2000f);
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 140f * stockMult, DailySupply = 6f, DailyDemand = 5f, BaselinePrice = 1.0f, ElasticityExponent = 1.6f, LastSpotPrice = 1.0f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 65f * stockMult, DailySupply = 2f, DailyDemand = 7.5f, BaselinePrice = 4.0f, ElasticityExponent = 1.2f, LastSpotPrice = 4.0f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CedarTimber, CurrentStock = 40f * stockMult, DailySupply = 1.5f, DailyDemand = 5.0f, BaselinePrice = 8.0f, ElasticityExponent = 1.3f, LastSpotPrice = 8.0f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.LimestoneFlux, CurrentStock = 45f * stockMult, DailySupply = 2f, DailyDemand = 2.5f, BaselinePrice = 1.5f, ElasticityExponent = 1.2f, LastSpotPrice = 1.5f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeIngot, CurrentStock = 12f * stockMult, DailySupply = 1.5f, DailyDemand = 1.5f, BaselinePrice = 12.0f, ElasticityExponent = 1.1f, LastSpotPrice = 12.0f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeTools, CurrentStock = 10f * stockMult, DailySupply = 1.2f, DailyDemand = 1.5f, BaselinePrice = 9.0f, ElasticityExponent = 1.2f, LastSpotPrice = 9.0f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeWeapons, CurrentStock = 8f * stockMult, DailySupply = 0.8f, DailyDemand = 1.0f, BaselinePrice = 14.0f, ElasticityExponent = 1.2f, LastSpotPrice = 14.0f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.FlaxFiber, CurrentStock = 25f * stockMult, DailySupply = 2f, DailyDemand = 1.5f, BaselinePrice = 2.5f, ElasticityExponent = 1.1f, LastSpotPrice = 2.5f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.LinenTextiles, CurrentStock = 16f * stockMult, DailySupply = 1f, DailyDemand = 1f, BaselinePrice = 5.5f, ElasticityExponent = 1.1f, LastSpotPrice = 5.5f });
            thebesMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.Pottery, CurrentStock = 24f * stockMult, DailySupply = 1.5f, DailyDemand = 1.2f, BaselinePrice = 3.0f, ElasticityExponent = 1.1f, LastSpotPrice = 3.0f });

            var deltaMarket = new MarketState(2, 2, 2, "Per-Ramses Harbor Market", taxRate: 0.04f, securityRisk: 0.03f, storageCap: 6000f);
            deltaMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.GrainEmmerWheat, CurrentStock = 500f, DailySupply = 18f, DailyDemand = 16f, BaselinePrice = 1.1f, ElasticityExponent = 1.6f, LastSpotPrice = 1.1f });
            deltaMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.FlaxFiber, CurrentStock = 350f, DailySupply = 12f, DailyDemand = 10f, BaselinePrice = 2.5f, ElasticityExponent = 1.0f, LastSpotPrice = 2.5f });

            var gublaMarket = new MarketState(3, 3, 3, "Byblos Phoenician Port", taxRate: 0.03f, securityRisk: 0.02f, storageCap: 9000f);
            gublaMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CedarTimber, CurrentStock = 1800f, DailySupply = 35f, DailyDemand = 22f, BaselinePrice = 5.0f, ElasticityExponent = 1.2f, LastSpotPrice = 5.0f });
            gublaMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeIngot, CurrentStock = 280f, DailySupply = 10f, DailyDemand = 8f, BaselinePrice = 10.0f, ElasticityExponent = 1.1f, LastSpotPrice = 10.0f });

            var timnaMarket = new MarketState(4, 4, 4, "Sinai Caravan Exchange", taxRate: 0.02f, securityRisk: 0.08f, storageCap: 2500f);
            timnaMarket.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 1200f, DailySupply = 25f, DailyDemand = 12f, BaselinePrice = 2.5f, ElasticityExponent = 1.1f, LastSpotPrice = 2.5f });

            world.AddMarket(thebesMarket);
            world.AddMarket(deltaMarket);
            world.AddMarket(gublaMarket);
            world.AddMarket(timnaMarket);

            // 4. Crops & Agronomic Baseline
            var emmerWheat = new CropDefinition(
                1, "crop.emmer_wheat", "Emmer Wheat", 3200,
                optimalTempC: 26f, baseTempC: 10f,
                droughtTolerance: 0.60f, floodTolerance: 0.85f, salinityTolerance: 0.35f,
                totalGdd: 1800, plantStartDay: 120, plantEndDay: 150,
                stages: Array.Empty<CropStageProfile>(),
                baseYieldKg: 1500f, seedKg: 120f, laborHours: 100f, perishability: 0.001f,
                harvestCommodityId: (ushort)CommodityType.GrainEmmerWheat);
            world.RegisterCrop(emmerWheat);

            var fayumEmmer = new AgronomicVariety(
                101, 1, "variety.emmer.fayum_alluvial_traditional", "Fayum Alluvial Emmer Landrace",
                AgronomicVarietyType.UnimprovedLandrace, originKingdomId: 1,
                yieldMult: 1.0f, waterMult: 1.0f, fertMult: 1.0f,
                drought: 0.55f, salinity: 0.35f, flood: 0.85f, gddMult: 1.0f,
                stability: 0.75f, perishability: 1.0f, nutrition: 1.0f, seedRetention: 0.12f,
                preferredSoil: SoilType.AlluvialSilt, adaptationScore: 0.90f,
                isLocallyAdapted: true, isCommercialized: true,
                tradeoffSummary: "Native Nile floodplain emmer landrace.");
            world.RegisterVariety(fayumEmmer);

            var upperEgyptianBarley = new AgronomicVariety(
                102, 1, "variety.barley.upper_egyptian_hardy", "Upper Egyptian Hardy Barley",
                AgronomicVarietyType.DroughtResistant, originKingdomId: 1,
                yieldMult: 0.90f, waterMult: 0.75f, fertMult: 0.80f,
                drought: 0.80f, salinity: 0.60f, flood: 0.40f, gddMult: 0.88f,
                stability: 0.85f, preferredSoil: SoilType.SandyLoam, adaptationScore: 0.85f,
                isLocallyAdapted: true, isCommercialized: true,
                tradeoffSummary: "Drought and salinity resilient barley.");
            world.RegisterVariety(upperEgyptianBarley);

            var damiettaOx = new LivestockBreed(201, LivestockSpecies.Cattle, LivestockBreedType.DraftWorkSpecialized,
                "breed.cattle.damietta_plow_ox", "Damietta Heavy Plow Ox", 1, 2, 1.35f, 8.0f, 220f, 0f, 1.2f, 0.75f, 0.5f, 0.9f, 12f, 0.8f,
                tradeoffSummary: "Draft muscle for plowing alluvial basins.");
            world.RegisterBreed(damiettaOx);

            // 5. 28 Starting Agricultural Basins (Start Fallow/Prepared so player learns sowing & sluice management while supporting growth beyond 850 citizens)
            for (uint p = 1; p <= 28; p++)
            {
                var parcel = FieldParcelState.CreateDefault(p, 1, 1, p <= 18 ? SoilType.AlluvialSilt : SoilType.SandyLoam);
                parcel.BaseFertility = p <= 18 ? (byte)210 : (byte)190;
                parcel.SoilMoisture = p <= 18 ? (byte)175 : (byte)145;
                parcel.GrowthStage = CropGrowthStage.Fallow;
                parcel.CurrentCropId = 0;
                parcel.IrrigationAccess = IrrigationAccessLevel.NaturalBasin;
                world.AddParcel(parcel);
            }
            world.ExecuteSeasonalHydrologyStep(initialDate);

            // 6. Crafts & Small Village Foundry
            var bronzeCraft = new CraftDefinition(
                1, "craft.bronze_casting", "Bronze Smelting & Tool Casting",
                ProfessionCategory.CraftMetallurgist, SkillTier.TierII_Journeyman,
                primaryInput: CommodityType.CopperOre, primaryInputQty: 2.0f,
                secondaryInput: CommodityType.CedarTimber, secondaryInputQty: 0.25f,
                output: CommodityType.BronzeIngot, outputQty: 1.0f, laborHours: 48f);
            world.RegisterCraft(bronzeCraft);

            var copperKiln = new Workshop(1, 1, 1, 1, "Waset Copper & Tool Kiln", masterPersonId: 101, isForeignMaster: false, enterpriseId: 1)
            {
                ToolEfficiencyMultiplier = 1.05f,
                RequiredWorkers = 10
            };
            thebes.AddWorkshop(copperKiln);
            world.AddWorkshop(copperKiln);

            var byblosFoundry = new Workshop(2, 3, 3, 1, "Byblos Maritime Smelter", masterPersonId: 301, isForeignMaster: true);
            byblos.AddWorkshop(byblosFoundry);
            world.AddWorkshop(byblosFoundry);

            // 7. Modest Village Population (520 residents: 485 farmers, 10 quarrymen, 10 artisans, 15 scribes)
            var farmersCohort = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierI_Apprentice, headcount: 485);
            var artisanCohort = new DemographicCohort(2, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice, headcount: 10);
            var elderScribesCohort = new DemographicCohort(3, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierII_Journeyman, headcount: 15);
            var quarrymenCohort = new DemographicCohort(4, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierI_Apprentice, headcount: 10);
            copperKiln.AssignCohort(artisanCohort);

            thebes.AddCohort(farmersCohort);
            thebes.AddCohort(artisanCohort);
            thebes.AddCohort(elderScribesCohort);
            thebes.AddCohort(quarrymenCohort);
            world.AddCohort(farmersCohort);
            world.AddCohort(artisanCohort);
            world.AddCohort(elderScribesCohort);
            world.AddCohort(quarrymenCohort);

            var byblosMerchants = new DemographicCohort(5, 3, 3, 3, AgeBracket.Adult, ProfessionCategory.CraftMetallurgist, SkillTier.TierIV_SeniorSpecialist, headcount: 420);
            byblos.AddCohort(byblosMerchants);
            world.AddCohort(byblosMerchants);

            var sinaiMiners = new DemographicCohort(6, 4, 4, 4, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, headcount: 130);
            timna.AddCohort(sinaiMiners);
            world.AddCohort(sinaiMiners);

            var byblosLoggers = new DemographicCohort(7, 3, 3, 3, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, headcount: 25);
            byblos.AddCohort(byblosLoggers);
            world.AddCohort(byblosLoggers);

            // Small village elder steward (no royal chancery or scribal school yet)
            var villageSteward = new IndividualAgentState(201, 1, 1, 1, "Seneb (Village Elder)", AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierII_Journeyman, initialWealth: 30f)
            {
                AffiliatedInstitutionId = 0,
                OfficeTitle = "Elder of Waset",
                Loyalty = 0.90f,
                MonthlySalarySilverDeben = 3f
            };
            world.AddIndividualAgent(villageSteward);

            // 8. Resource Deposits & Active Extraction
            var timnaCopper = new ResourceDeposit(1, 4, "Timna Valley Copper Mines", CommodityType.CopperOre, ResourceTier.StrategicMetal, isRenewable: false, reservesTons: 120000f, accessibility: 0.85f, laborHoursPerTon: 60f);
            var lebanonCedars = new ResourceDeposit(2, 3, "Mount Lebanon Cedar Forests", CommodityType.CedarTimber, ResourceTier.StrategicMetal, isRenewable: true, reservesTons: 12000f, accessibility: 0.75f, laborHoursPerTon: 50f);
            var wasetQuarry = new ResourceDeposit(103, 1, "Aswan Monumental Red Granite & Limestone Quarry", CommodityType.LimestoneFlux, ResourceTier.LocalResource, isRenewable: true, reservesTons: 80000f, accessibility: 0.90f, laborHoursPerTon: 45f);
            world.AddResource(timnaCopper);
            world.AddResource(lebanonCedars);
            world.AddResource(wasetQuarry);
            world.AddExtractionJob(new ResourceExtractionJob(1, wasetQuarry.DepositId, thebes.SettlementId, quarrymenCohort.CohortId, 200f, true));
            world.AddExtractionJob(new ResourceExtractionJob(2, timnaCopper.DepositId, timna.SettlementId, sinaiMiners.CohortId, 450f, true));
            world.AddExtractionJob(new ResourceExtractionJob(3, lebanonCedars.DepositId, byblos.SettlementId, byblosLoggers.CohortId, 300f, true));

            // 9. Small Village Watch Formation (35 militia guards)
            var villageWatch = new MilitaryFormation(1, 1, 1, "Waset Nile Watch", FormationType.SpearmenInfantry, recruits: 20, trainedSoldiers: 15, veterans: 0, officerSkill: 1.0f)
            {
                EquippedWeaponsCount = 30
            };
            thebes.AddFormation(villageWatch);
            world.AddFormation(villageWatch);

            // 10. Settlements registration
            world.AddSettlement(thebes);
            world.AddSettlement(delta);
            world.AddSettlement(byblos);
            world.AddSettlement(timna);

            // 11. Diplomatic starting posture (Per-Ramses cordial; Byblos open for envoys)
            var relDelta = world.Diplomacy.GetOrCreateRelationship(1, 2);
            relDelta.Trust = 0.65f;
            relDelta.Hostility = 0.08f;

            var relGubla = world.Diplomacy.GetOrCreateRelationship(1, 3);
            relGubla.Trust = 0.55f;
            relGubla.Hostility = 0.12f;

            var relShasu = world.Diplomacy.GetOrCreateRelationship(1, 4);
            relShasu.Trust = 0.30f;
            relShasu.Hostility = 0.42f;

            // 12. Trade Network Nodes, Routes & Modest Storage (Cap 500t so Ch 2 Granary Expansion -> >= 800t triggers cleanly)
            var nodeThebes = world.Trade.RegisterNode(TradeNodeType.MarketCenter, 1, 1, "Waset River Landing", 0f, 0f);
            var nodeDelta = world.Trade.RegisterNode(TradeNodeType.PortHarbor, 2, 2, "Per-Ramses Port", 0f, 650f);
            var nodeGubla = world.Trade.RegisterNode(TradeNodeType.PortHarbor, 3, 3, "Gubla Maritime Harbor", 350f, 1000f);
            var nodeTimna = world.Trade.RegisterNode(TradeNodeType.CaravanStation, 4, 4, "Timna Desert Oasis", 250f, 500f, isChokepoint: true, chokepoint: ChokepointType.DesertWell);

            world.Trade.RegisterRoute(nodeThebes.NodeId, nodeDelta.NodeId, 650f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 35f, 0.008f, 0.02f, 500f);
            world.Trade.RegisterRoute(nodeDelta.NodeId, nodeThebes.NodeId, 650f, EdgeTerrainType.RiverWaterway, TransportMode.NileRiverBarge, 35f, 0.008f, 0.02f, 500f);
            world.Trade.RegisterRoute(nodeDelta.NodeId, nodeGubla.NodeId, 500f, EdgeTerrainType.CoastalSeaLane, TransportMode.CoastalMerchantGalley, 45f, 0.010f, 0.08f, 600f);
            world.Trade.RegisterRoute(nodeGubla.NodeId, nodeDelta.NodeId, 500f, EdgeTerrainType.CoastalSeaLane, TransportMode.CoastalMerchantGalley, 45f, 0.010f, 0.08f, 600f);
            world.Trade.RegisterRoute(nodeDelta.NodeId, nodeTimna.NodeId, 250f, EdgeTerrainType.DesertCaravanTrack, TransportMode.PackDonkey, 25f, 0.025f, 0.15f, 150f);
            world.Trade.RegisterRoute(nodeTimna.NodeId, nodeDelta.NodeId, 250f, EdgeTerrainType.DesertCaravanTrack, TransportMode.PackDonkey, 25f, 0.025f, 0.15f, 150f);

            world.Trade.RegisterCustomsPost(1, 1, "Waset River Customs Quay", tariffRate: 0.04f, transitTollPerTon: 0.25f, strictness: 0.65f, corruption: 0.05f);

            var starterGranary = world.Trade.RegisterStorage(1, 1, "Waset Mudbrick Grain Pit", StorageFacilityType.RoyalGranary, 500f, spoilageProtection: 0.72f, maintenanceDeben: 4f);
            starterGranary.AddStock(CommodityType.GrainEmmerWheat, Math.Min(120f, startGrain));

            world.Trade.RegisterMerchantCompany(1, 1, "Waset Boatmen Guild", initialCapitalDeben: 450f, riskTolerance: 0.35f, preferredCommodity: CommodityType.GrainEmmerWheat);

            // 13. Starter tax policy (gentle early tithe)
            waset.AddActivePolicy(new ActivePolicy(PolicyType.StandardTaxation, "policy.village_tithes", "Early Village Harvest & River Customs"));

            // 14. Evaluate Guided Chronicle initial progression tasks (configured before settlements above)
            world.Population.ReconcileWorkforceAllocations(world);
            Game.Simulation.Progression.GuidedProgressionEngine.EvaluateStep(world, allowAutoRelief: false);

            world.Chronicle.RecordEvent(0, InternationalEventType.ProjectMilestoneReached, 1, 1, 1, initialDate, 1,
                $"Year -1250 BCE: A modest Bronze Age settlement rises at Waset ({difficulty} mode) awaiting wise royal stewardship.");

            return world;
        }
    }
}
