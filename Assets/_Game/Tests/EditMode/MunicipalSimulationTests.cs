using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Civics;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class MunicipalSimulationTests
    {
        [Test]
        public void Test01_Municipality_InitializationAndDefaults()
        {
            var world = BronzeAgeNileScenario.CreateDefault(101UL);
            var thebesMuni = world.GetMunicipality(1);

            Assert.That(thebesMuni, Is.Not.Null);
            Assert.That(thebesMuni.SettlementId, Is.EqualTo(1u));
            Assert.That(thebesMuni.Districts.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(thebesMuni.Infrastructures.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(thebesMuni.WaterSupplyCapacity, Is.GreaterThan(100f));
            Assert.That(thebesMuni.TotalHousingCapacity, Is.GreaterThanOrEqualTo(4500u));
            Assert.That(thebesMuni.MunicipalTreasuryDeben, Is.GreaterThanOrEqualTo(50f));
        }

        [Test]
        public void Test02_District_HousingCapacityAndExpansion()
        {
            var district = new UrbanDistrict(1, 1, "Thebes North Residential", UrbanDistrictType.Residential, level: 1);
            Assert.That(district.HousingCapacity, Is.EqualTo(400u));
            Assert.That(district.Level, Is.EqualTo(1));

            // Expand to Level 3
            district.ExpandDistrict(3);
            Assert.That(district.Level, Is.EqualTo(3));
            Assert.That(district.HousingCapacity, Is.EqualTo(1200u));
            Assert.That(district.MonthlyMaintenanceCostDeben, Is.GreaterThan(1.0f));

            // Max level clamped to 5
            district.ExpandDistrict(6);
            Assert.That(district.Level, Is.EqualTo(5));
            Assert.That(district.HousingCapacity, Is.EqualTo(2000u));
        }

        [Test]
        public void Test03_Infrastructure_WaterCarryingCapacityAndStress()
        {
            var muni = new MunicipalityState(1, 1, "Memphis");
            var aqueduct = new MunicipalInfrastructure(1, 1, "Royal Aqueduct", InfrastructureType.AqueductCisternSystem, tier: 1, operationalCapacity: 200f);
            muni.AddInfrastructure(aqueduct);

            // Population 1,000 -> Demand: (1000 * 0.02) = 20 tons. Capacity: 100 base + 200 = 300 tons. No stress.
            muni.RecalculateCapacities(1000, activeWorkshops: 0);
            Assert.That(muni.WaterSupplyCapacity, Is.EqualTo(300f));
            Assert.That(muni.WaterStressIndex, Is.EqualTo(0f));

            // Massive Population 20,000 -> Demand: 400 tons > 300 tons capacity -> Water Stress!
            muni.RecalculateCapacities(20000, activeWorkshops: 0);
            Assert.That(muni.WaterStressIndex, Is.GreaterThan(0.20f));
            Assert.That(muni.WaterStressIndex, Is.LessThanOrEqualTo(1.0f));
        }

        [Test]
        public void Test04_Infrastructure_MonthlyDecayAndRepair()
        {
            var infra = new MunicipalInfrastructure(1, 1, "Fortified Ramparts", InfrastructureType.DefensiveWallRamparts, tier: 2);
            Assert.That(infra.Durability, Is.EqualTo(1.0f));
            Assert.That(infra.Condition, Is.EqualTo(InfrastructureCondition.Pristine));

            // Unfunded decay across 4 months
            for (int m = 0; m < 4; m++)
            {
                infra.StepMonthlyDecay(funded: false, fundingRatio: 0.0f);
            }

            Assert.That(infra.Durability, Is.LessThan(0.80f));
            Assert.That(infra.Condition, Is.Not.EqualTo(InfrastructureCondition.Pristine));

            // Repair with Deben
            float degradedDurability = infra.Durability;
            infra.Repair(5.0f);
            Assert.That(infra.Durability, Is.GreaterThan(degradedDurability));
        }

        [Test]
        public void Test05_District_SanitationAndOvercrowdingFriction()
        {
            var district = new UrbanDistrict(1, 1, "Dense Slums", UrbanDistrictType.Residential, level: 1, housingCapacity: 500);

            // Overcrowding 2.0x (1000 people in 500 capacity) without drainage
            for (int w = 0; w < 8; w++)
            {
                district.UpdateSanitation(municipalDrainageEfficiency: 0.0f, overcrowdingRatio: 2.0f);
            }

            Assert.That(district.SanitationCondition, Is.LessThan(0.90f));

            // Add municipal drainage efficiency
            float lowSanitation = district.SanitationCondition;
            for (int w = 0; w < 4; w++)
            {
                district.UpdateSanitation(municipalDrainageEfficiency: 0.8f, overcrowdingRatio: 1.0f);
            }

            Assert.That(district.SanitationCondition, Is.GreaterThan(lowSanitation));
        }

        [Test]
        public void Test06_MunicipalTreasury_TaxDepositAndMaintenanceSpending()
        {
            var muni = new MunicipalityState(1, 1, "Thebes");
            muni.MunicipalTreasuryDeben = 10f;

            var dist = new UrbanDistrict(1, 1, "Quarter", UrbanDistrictType.Residential, maintenanceCostDeben: 5f);
            var infra = new MunicipalInfrastructure(1, 1, "Wells", InfrastructureType.AqueductCisternSystem, monthlyMaintenanceCost: 5f);
            muni.AddDistrict(dist);
            muni.AddInfrastructure(infra);

            // Total maintenance = 10 Deben. Treasury has 10 Deben.
            muni.StepMonthlyMaintenance(out float requiredCost, out float fundedRatio);
            Assert.That(requiredCost, Is.EqualTo(10f));
            Assert.That(fundedRatio, Is.EqualTo(1.0f));
            Assert.That(muni.MunicipalTreasuryDeben, Is.EqualTo(0f));

            // Next month: 0 treasury -> deficit!
            muni.StepMonthlyMaintenance(out requiredCost, out fundedRatio);
            Assert.That(fundedRatio, Is.EqualTo(0f));

            // Collect local tariff
            muni.DepositTaxRevenue(25f);
            Assert.That(muni.MunicipalTreasuryDeben, Is.EqualTo(25f));
            muni.StepMonthlyMaintenance(out requiredCost, out fundedRatio);
            Assert.That(fundedRatio, Is.EqualTo(1.0f));
            Assert.That(muni.MunicipalTreasuryDeben, Is.EqualTo(15f));
        }

        [Test]
        public void Test07_PublicOrder_ImpactFromWaterStressAndSanitation()
        {
            var muni = new MunicipalityState(1, 1, "Avaris");
            muni.AddDistrict(new UrbanDistrict(1, 1, "Quarter", UrbanDistrictType.Residential, housingCapacity: 2000));
            muni.RecalculateCapacities(1000, 0);
            float baseOrder = muni.PublicOrderIndex;

            // Induce water stress by surging population demand beyond natural baseline supply (100 tons)
            muni.RecalculateCapacities(8000, activeWorkshops: 20);

            Assert.That(muni.WaterStressIndex, Is.GreaterThan(0.40f));
            Assert.That(muni.PublicOrderIndex, Is.LessThan(baseOrder));

            // Add Civic Forum Plaza
            float stressedOrder = muni.PublicOrderIndex;
            var forum = new MunicipalInfrastructure(1, 1, "Great Forum", InfrastructureType.CivicForumPlaza, tier: 3);
            muni.AddInfrastructure(forum);
            muni.RecalculateCapacities(8000, activeWorkshops: 20);

            Assert.That(muni.PublicOrderIndex, Is.GreaterThan(stressedOrder));
        }

        [Test]
        public void Test08_Demographics_BirthsAndNutritionSensitivity()
        {
            var engine = new MunicipalGrowthEngine { EnableDemographicTurnover = true };
            var muni = new MunicipalityState(1, 1, "Thebes");
            var settlement = new SettlementState(1, 1, 1, "Thebes", 1);

            var adults = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 10000);
            adults.Health = 1.0f;
            adults.FoodSatisfaction = 1.0f;
            var children = new DemographicCohort(2, 1, 1, 1, AgeBracket.Child, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierI_Apprentice, headcount: 2000);
            var elders = new DemographicCohort(3, 1, 1, 1, AgeBracket.Elder, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierIII_Craftsman, headcount: 500);

            settlement.AddCohort(adults);
            settlement.AddCohort(children);
            settlement.AddCohort(elders);

            var rng = new DeterministicRandom(RandomStreamId.Municipalities, 1234UL);

            // Step weekly demographic reproduction
            engine.StepWeeklyDemographics(muni, settlement, rng);

            Assert.That(children.Headcount, Is.GreaterThan(2000u), "Healthy, well-fed population must produce births.");
        }

        [Test]
        public void Test09_Demographics_MortalityFromWaterStress()
        {
            var engine = new MunicipalGrowthEngine { EnableDemographicTurnover = true };
            var muni = new MunicipalityState(1, 1, "DroughtCity");
            muni.WaterStressIndex = 0.80f; // Severe dehydration crisis

            var settlement = new SettlementState(1, 1, 1, "DroughtCity", 1);
            var elders = new DemographicCohort(1, 1, 1, 1, AgeBracket.Elder, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierIII_Craftsman, headcount: 500);
            var adults = new DemographicCohort(2, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 2000);

            settlement.AddCohort(elders);
            settlement.AddCohort(adults);

            var rng = new DeterministicRandom(RandomStreamId.Municipalities, 5678UL);

            engine.StepWeeklyDemographics(muni, settlement, rng);

            Assert.That(elders.Headcount, Is.LessThan(500u), "Vulnerable elders suffer elevated mortality during water crisis.");
        }

        [Test]
        public void Test10_Demographics_MigrationAttractivenessAndFlow()
        {
            var engine = new MunicipalGrowthEngine { EnableDemographicTurnover = true };
            var muni = new MunicipalityState(1, 1, "ProsperousTown");
            muni.FoodSecurityMonths = 18f;
            muni.PublicOrderIndex = 0.95f;
            muni.OverallSanitationIndex = 0.90f;
            muni.WaterStressIndex = 0.0f;

            var settlement = new SettlementState(1, 1, 1, "ProsperousTown", 1);
            var adults = new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 2000);
            settlement.AddCohort(adults);

            var district = new UrbanDistrict(1, 1, "Housing", UrbanDistrictType.Residential, level: 5, housingCapacity: 5000);
            muni.AddDistrict(district);

            var rng = new DeterministicRandom(RandomStreamId.Municipalities, 9999UL);

            engine.StepWeeklyDemographics(muni, settlement, rng);

            Assert.That(muni.NetMigrationBalanceWeekly, Is.GreaterThan(0), "Prosperous, secure city attracts positive net immigration.");
            Assert.That(adults.Headcount, Is.GreaterThan(2000u));
        }

        [Test]
        public void Test11_Specialization_AgriculturalGranaryHub()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(1, 1, "NileGranaryCity");
            var settlement = new SettlementState(1, 1, 1, "NileGranaryCity", 1);
            var polity = new PolityState(1, "Egypt", 100f, initialGrainTons: 1000f);

            // 8 agricultural parcels
            var parcels = new List<FieldParcelState>();
            for (ushort p = 1; p <= 8; p++)
            {
                parcels.Add(FieldParcelState.CreateDefault(p, 1, 1, SoilType.AlluvialSilt));
            }

            // Granary infrastructure
            muni.AddInfrastructure(new MunicipalInfrastructure(1, 1, "Great Silos", InfrastructureType.GranarySiloComplex, tier: 3));

            // Farmer cohorts
            settlement.AddCohort(new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 1500));

            // Transition across 2 cycles
            evaluator.EvaluateSpecialization(muni, settlement, polity, null, parcels);
            evaluator.EvaluateSpecialization(muni, settlement, polity, null, parcels);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.AgriculturalGranaryHub));
            Assert.That(muni.GetSpecializationScore(UrbanSpecializationType.AgriculturalGranaryHub), Is.GreaterThan(50f));
        }

        [Test]
        public void Test12_Specialization_MiningAndSmeltingCenter()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(2, 1, "SinaiMiningCamp");
            var settlement = new SettlementState(2, 1, 2, "SinaiMiningCamp", 2);

            // Smelter workshops
            settlement.AddWorkshop(new Workshop(1, 2, 1, 3, "Copper Smelter I") { ToolEfficiencyMultiplier = 1.5f });
            settlement.AddWorkshop(new Workshop(2, 2, 1, 3, "Bronze Smelter II") { ToolEfficiencyMultiplier = 1.5f });

            // Miner cohorts
            settlement.AddCohort(new DemographicCohort(1, 1, 2, 2, AgeBracket.Adult, ProfessionCategory.MiningLabor, SkillTier.TierII_Journeyman, headcount: 600));

            var market = new MarketState(2, 2, 2, "Sinai Market", 0.05f, 0.1f, 5000f);
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.CopperOre, CurrentStock = 200f });
            market.RegisterCommodity(new CommodityMarketRecord { Commodity = CommodityType.BronzeIngot, CurrentStock = 100f });

            evaluator.EvaluateSpecialization(muni, settlement, null, market, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, market, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.MiningAndSmeltingCenter));
        }

        [Test]
        public void Test13_Specialization_IndustrialCraftsManufactory()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(3, 1, "MemphisArtisans");
            var settlement = new SettlementState(3, 1, 3, "MemphisArtisans", 3);

            // Craft quarter district
            muni.AddDistrict(new UrbanDistrict(1, 3, "Pottery & Bronze Quarter", UrbanDistrictType.ArtisanCraftQuarter, level: 3));

            // Multiple workshops
            settlement.AddWorkshop(new Workshop(1, 3, 1, 1, "Woodworking Guild") { ToolEfficiencyMultiplier = 1.2f });
            settlement.AddWorkshop(new Workshop(2, 3, 1, 2, "Masonry Yard") { ToolEfficiencyMultiplier = 1.2f });

            // Artisan cohorts
            settlement.AddCohort(new DemographicCohort(1, 1, 3, 3, AgeBracket.Adult, ProfessionCategory.CraftCarpenter, SkillTier.TierIII_Craftsman, headcount: 250));
            settlement.AddCohort(new DemographicCohort(2, 1, 3, 3, AgeBracket.Adult, ProfessionCategory.CraftMason, SkillTier.TierIII_Craftsman, headcount: 250));

            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.IndustrialCraftsManufactory));
        }

        [Test]
        public void Test14_Specialization_MaritimeHarborAndShipyard()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(4, 1, "ByblosPort");
            var settlement = new SettlementState(4, 1, 4, "ByblosPort", 4);

            muni.AddDistrict(new UrbanDistrict(1, 4, "Wharves", UrbanDistrictType.HarborWharf, level: 3));
            muni.AddInfrastructure(new MunicipalInfrastructure(1, 4, "Quays & Shipyards", InfrastructureType.HarborQuayWharves, tier: 3));

            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.MaritimeHarborAndShipyard));
        }

        [Test]
        public void Test15_Specialization_FortifiedMilitaryGarrison()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(5, 1, "BuhenFortress");
            var settlement = new SettlementState(5, 1, 5, "BuhenFortress", 5);

            muni.AddDistrict(new UrbanDistrict(1, 5, "Legion Barracks", UrbanDistrictType.MilitaryBarracks, level: 3));
            muni.AddInfrastructure(new MunicipalInfrastructure(1, 5, "High Stone Walls", InfrastructureType.DefensiveWallRamparts, tier: 4));

            var formation = new MilitaryFormation(1, 1, 5, "Garrison Regiment", FormationType.SpearmenInfantry, recruits: 100, trainedSoldiers: 300, veterans: 100, officerSkill: 1.2f);
            settlement.AddFormation(formation);

            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.FortifiedMilitaryGarrison));
        }

        [Test]
        public void Test16_Specialization_ScholarlyAndUniversityCenter()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(6, 1, "HeliopolisHouseOfLife");
            var settlement = new SettlementState(6, 1, 6, "HeliopolisHouseOfLife", 6);

            settlement.AddCohort(new DemographicCohort(1, 1, 6, 6, AgeBracket.Adult, ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierIV_SeniorSpecialist, headcount: 200) { EducationProgress = 0.8f });
            settlement.AddCohort(new DemographicCohort(2, 1, 6, 6, AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIII_Craftsman, headcount: 150));

            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.ScholarlyAndUniversityCenter));
        }

        [Test]
        public void Test17_Specialization_CommercialFinancialEntrepôt()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(7, 1, "MemphisMarketPlace");
            var settlement = new SettlementState(7, 1, 7, "MemphisMarketPlace", 7);

            muni.AddDistrict(new UrbanDistrict(1, 7, "Grand Bazaar", UrbanDistrictType.MarketSquare, level: 3));
            muni.AddInfrastructure(new MunicipalInfrastructure(1, 7, "Paved Thoroughfares", InfrastructureType.PavedThoroughfareRoads, tier: 3));

            var market = new MarketState(7, 7, 7, "Grand Bazaar Market", 0.05f, 0.05f, 10000f);
            for (ushort c = 1; c <= 8; c++)
            {
                market.RegisterCommodity(new CommodityMarketRecord { Commodity = (CommodityType)c, CurrentStock = 50f });
            }

            evaluator.EvaluateSpecialization(muni, settlement, null, market, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, market, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.CommercialFinancialEntrepôt));
        }

        [Test]
        public void Test18_Specialization_SacredTemplePilgrimageSite()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(8, 1, "KarnakTempleCity");
            var settlement = new SettlementState(8, 1, 8, "KarnakTempleCity", 8);

            muni.AddDistrict(new UrbanDistrict(1, 8, "Great Amun-Ra Precinct", UrbanDistrictType.TemplePrecinct, level: 3));
            settlement.AddCohort(new DemographicCohort(1, 1, 8, 8, AgeBracket.Adult, ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierIV_SeniorSpecialist, headcount: 300));

            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.SacredTemplePilgrimageSite));
        }

        [Test]
        public void Test19_Specialization_MedicalAndSanatoriumCenter()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(9, 1, "EpidaurusSanatorium");
            var settlement = new SettlementState(9, 1, 9, "EpidaurusSanatorium", 9);

            muni.OverallSanitationIndex = 0.95f;
            muni.WaterStressIndex = 0.0f;
            settlement.AddCohort(new DemographicCohort(1, 1, 9, 9, AgeBracket.Adult, ProfessionCategory.SpecialistPhysicianHealer, SkillTier.TierIV_SeniorSpecialist, headcount: 200));

            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.MedicalAndSanatoriumCenter));
        }

        [Test]
        public void Test20_Specialization_CulturalAndTourismDestination()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(10, 1, "RhodesColossus");
            var settlement = new SettlementState(10, 1, 10, "RhodesColossus", 10);

            muni.AddInfrastructure(new MunicipalInfrastructure(1, 10, "Civic Forum & Colossus", InfrastructureType.CivicForumPlaza, tier: 4));
            muni.PublicOrderIndex = 0.95f;

            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, null, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.CulturalAndTourismDestination));
        }

        [Test]
        public void Test21_Specialization_AdministrativeCapitalCitadel()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(1, 1, "ThebesCapital");
            var settlement = new SettlementState(1, 1, 1, "ThebesCapital", 1);
            var polity = new PolityState(1, "New Kingdom of Egypt", 500f, 1000f, capitalId: 1);

            muni.AddDistrict(new UrbanDistrict(1, 1, "Royal Palace & Citadel", UrbanDistrictType.AdministrativeCitadel, level: 3));
            settlement.AddCohort(new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierIII_Craftsman, headcount: 200));

            evaluator.EvaluateSpecialization(muni, settlement, polity, null, null);
            evaluator.EvaluateSpecialization(muni, settlement, polity, null, null);

            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.AdministrativeCapitalCitadel));
        }

        [Test]
        public void Test22_Specialization_HysteresisPreventsRapidThrashing()
        {
            var evaluator = new UrbanSpecializationEvaluator();
            var muni = new MunicipalityState(1, 1, "BorderCity");
            var settlement = new SettlementState(1, 1, 1, "BorderCity", 1);
            muni.AddInfrastructure(new MunicipalInfrastructure(1, 1, "Silos", InfrastructureType.GranarySiloComplex, tier: 3));

            // Initial: Unspecialized
            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.UnspecializedTown));

            // Cycle 1: Strong agricultural score emerges
            var parcels = new List<FieldParcelState>();
            for (ushort p = 1; p <= 8; p++) parcels.Add(FieldParcelState.CreateDefault(p, 1, 1, SoilType.AlluvialSilt));
            evaluator.EvaluateSpecialization(muni, settlement, null, null, parcels);

            // After only 1 cycle, hysteresis prevents immediate transition
            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.UnspecializedTown), "Hysteresis requires 2 consecutive dominance cycles.");
            Assert.That(muni.ConsecutiveDominanceCycles, Is.EqualTo(1));

            // Cycle 2: Agricultural continues dominance -> Now transitions!
            evaluator.EvaluateSpecialization(muni, settlement, null, null, parcels);
            Assert.That(muni.CurrentSpecialization, Is.EqualTo(UrbanSpecializationType.AgriculturalGranaryHub));
            Assert.That(muni.ConsecutiveDominanceCycles, Is.EqualTo(0));
        }

        [Test]
        public void Test23_World_DailySteppingUpdatesWaterCarryingCapacity()
        {
            var world = BronzeAgeNileScenario.CreateDefault(123UL);
            var thebesMuni = world.GetMunicipality(1);

            float initialWaterDemand = thebesMuni.CurrentDailyWaterDemand;
            world.StepDay();

            Assert.That(thebesMuni.CurrentDailyWaterDemand, Is.GreaterThan(0f));
            Assert.That(thebesMuni.WaterSupplyCapacity, Is.GreaterThan(thebesMuni.CurrentDailyWaterDemand));
        }

        [Test]
        public void Test24_World_WeeklySteppingUpdatesSanitationAndDemographics()
        {
            var world = BronzeAgeNileScenario.CreateDefault(456UL);
            var thebesMuni = world.GetMunicipality(1);

            // Step 7 days
            world.StepDays(7);

            Assert.That(thebesMuni.OverallSanitationIndex, Is.GreaterThan(0.50f));
            Assert.That(thebesMuni.FoodSecurityMonths, Is.GreaterThan(0f));
        }

        [Test]
        public void Test25_World_MonthlySteppingEvaluatesSpecialization()
        {
            var world = BronzeAgeNileScenario.CreateDefault(789UL);
            var thebesMuni = world.GetMunicipality(1);

            // Thebes is Egypt's capital in the default scenario
            // Step 60 days (2 monthly cycles to clear hysteresis)
            world.StepDays(60);

            Assert.That(thebesMuni.CurrentSpecialization, Is.Not.EqualTo(UrbanSpecializationType.UnspecializedTown));
            Assert.That(thebesMuni.LastMonthlyTaxRevenue, Is.GreaterThan(0f));
            Assert.That(thebesMuni.LastMonthlyMaintenanceSpend, Is.GreaterThan(0f));
        }

        [Test]
        public void Test26_SaveLoad_MunicipalStateFidelity()
        {
            var world = BronzeAgeNileScenario.CreateDefault(321UL);
            world.StepDays(14);

            var originalMuni = world.GetMunicipality(1);
            Assert.That(originalMuni, Is.Not.Null);

            // Save
            var saveData = SaveLoadCoordinator.Save(world);

            // Restore into new world
            var restoredWorld = BronzeAgeNileScenario.CreateDefault(321UL);
            SaveLoadCoordinator.Restore(restoredWorld, saveData);

            var restoredMuni = restoredWorld.GetMunicipality(1);
            Assert.That(restoredMuni, Is.Not.Null);
            Assert.That(restoredMuni.SettlementId, Is.EqualTo(originalMuni.SettlementId));
            Assert.That(restoredMuni.SettlementName, Is.EqualTo(originalMuni.SettlementName));
            Assert.That(restoredMuni.CurrentSpecialization, Is.EqualTo(originalMuni.CurrentSpecialization));
            Assert.That(restoredMuni.MunicipalTreasuryDeben, Is.EqualTo(originalMuni.MunicipalTreasuryDeben).Within(0.01f));
            Assert.That(restoredMuni.WaterSupplyCapacity, Is.EqualTo(originalMuni.WaterSupplyCapacity).Within(0.01f));
            Assert.That(restoredMuni.Districts.Count, Is.EqualTo(originalMuni.Districts.Count));
            Assert.That(restoredMuni.Infrastructures.Count, Is.EqualTo(originalMuni.Infrastructures.Count));

            for (int d = 0; d < originalMuni.Districts.Count; d++)
            {
                Assert.That(restoredMuni.Districts[d].Name, Is.EqualTo(originalMuni.Districts[d].Name));
                Assert.That(restoredMuni.Districts[d].HousingCapacity, Is.EqualTo(originalMuni.Districts[d].HousingCapacity));
            }
        }

        [Test]
        public void Test27_Determinism_IdenticalMunicipalReplay()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(555UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(555UL);

            worldA.StepDays(30);
            worldB.StepDays(30);

            var muniA = worldA.GetMunicipality(1);
            var muniB = worldB.GetMunicipality(1);

            Assert.That(muniA.CurrentSpecialization, Is.EqualTo(muniB.CurrentSpecialization));
            Assert.That(muniA.MunicipalTreasuryDeben, Is.EqualTo(muniB.MunicipalTreasuryDeben).Within(0.0001f));
            Assert.That(muniA.OverallSanitationIndex, Is.EqualTo(muniB.OverallSanitationIndex).Within(0.0001f));
            Assert.That(muniA.PublicOrderIndex, Is.EqualTo(muniB.PublicOrderIndex).Within(0.0001f));
        }

        [Test]
        public void Test28_Performance_ZeroManagedAllocationsInSteadyState()
        {
            var world = BronzeAgeNileScenario.CreateDefault(777UL);

            // Warm up 14 days (within Month 1)
            world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Step 7 days (Days 15 to 22 within Month 1)
            world.StepDays(7);

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long allocated = memoryAfter - memoryBefore;

            Assert.That(allocated, Is.EqualTo(0), $"Municipal weekly steady state must allocate 0 bytes, but allocated {allocated} bytes.");
        }

        [Test]
        public void Test29_CenturyScale_MunicipalSimulationStability()
        {
            var world = BronzeAgeNileScenario.CreateDefault(999UL);
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            // 100-year continuous simulation (36,000 discrete day ticks)
            world.StepDays(36000);
            stopwatch.Stop();

            double ticksPerSec = 36000.0 / stopwatch.Elapsed.TotalSeconds;
            TestContext.Out.WriteLine($"[100-YEAR MUNICIPAL RUN COMPLETE] 36,000 days in {stopwatch.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).");

            var thebesMuni = world.GetMunicipality(1);
            Assert.That(thebesMuni, Is.Not.Null);
            Assert.That(float.IsNaN(thebesMuni.MunicipalTreasuryDeben), Is.False);
            Assert.That(float.IsNaN(thebesMuni.OverallSanitationIndex), Is.False);
            Assert.That(thebesMuni.CurrentSpecialization, Is.Not.EqualTo(UrbanSpecializationType.UnspecializedTown));
            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Century-scale simulation must maintain ultra-high throughput.");
        }
    }
}
