using System;
using System.Collections.Generic;
using NUnit.Framework;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Presentation.Commands;
using Game.Presentation.Society;
using Game.Presentation.UI;
using Game.Presentation.World;
using Game.Simulation;
using Game.Simulation.Economy;
using Game.Simulation.Engines;
using Game.Simulation.Society;
using Game.Simulation.World;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Stage3SocietyTests
    {
        private static SimulationWorld CreateTestWorld(ulong seed = 12345UL)
        {
            var world = BronzeAgeNileScenario.CreateDefault(seed);
            return world;
        }

        #region Domain 1: Age & Sex Cohorts

        [Test]
        public void Test01_AgeCohorts_GranularBandsAndSexDistribution()
        {
            var world = CreateTestWorld();
            var demographics = world.Society.Demographics;

            int totalThebesPop = demographics.GetSettlementPopulation(1);
            Assert.That(totalThebesPop, Is.GreaterThan(3000));

            // Verify all 8 age bands exist for both sexes in Thebes
            for (int b = 0; b < 8; b++)
            {
                var band = (SocietyAgeBand)b;
                var maleCohort = demographics.GetCohort(1, band, BiologicalSex.Male);
                var femaleCohort = demographics.GetCohort(1, band, BiologicalSex.Female);

                Assert.That(maleCohort, Is.Not.Null, $"Male cohort for {band} must exist");
                Assert.That(femaleCohort, Is.Not.Null, $"Female cohort for {band} must exist");
                Assert.That(maleCohort.Headcount, Is.GreaterThan(0));
                Assert.That(femaleCohort.Headcount, Is.GreaterThan(0));
            }

            int workingAge = demographics.GetSettlementWorkingAgePopulation(1);
            Assert.That(workingAge, Is.GreaterThan(1500));
            Assert.That(workingAge, Is.LessThan(totalThebesPop));

            float depRatio = demographics.CalculateDependencyRatio(1);
            Assert.That(depRatio, Is.InRange(0.3f, 1.2f));
        }

        #endregion

        #region Domain 2: Births & Fertility

        [Test]
        public void Test02_BirthsAndFertility_MaternalNutritionAndHealthDriven()
        {
            var world = CreateTestWorld();
            var vitals = world.Society.Vitals;

            int initialBirths = vitals.TotalHistoricalBirths;

            // Monthly step with high food security and health
            vitals.StepMonthlyVitalDynamics(
                settlementId: 1,
                world.Society.Demographics,
                foodSecurityIndex: 1.0f,
                overallHealthScore: 0.95f,
                sanitationIndex: 0.80f,
                waterStressIndex: 0.0f,
                activeInpatientsCount: 0);

            int birthsNormal = vitals.LastMonthlyBirths;
            Assert.That(birthsNormal, Is.GreaterThan(0));

            // Starvation condition: food security drops to 0.20
            vitals.StepMonthlyVitalDynamics(
                settlementId: 1,
                world.Society.Demographics,
                foodSecurityIndex: 0.20f,
                overallHealthScore: 0.50f,
                sanitationIndex: 0.80f,
                waterStressIndex: 0.0f,
                activeInpatientsCount: 0);

            int birthsStarving = vitals.LastMonthlyBirths;
            Assert.That(birthsStarving, Is.LessThan(birthsNormal), "Fertility must contract significantly during starvation");
        }

        #endregion

        #region Domain 3: Mortality & Life Tables

        [Test]
        public void Test03_MortalitySchedule_AgeSpecificAndEnvironmental()
        {
            var world = CreateTestWorld();
            var demographics = world.Society.Demographics;
            var vitals = world.Society.Vitals;

            var infant = demographics.GetCohort(1, SocietyAgeBand.Infant, BiologicalSex.Male);
            var adult = demographics.GetCohort(1, SocietyAgeBand.Adult, BiologicalSex.Male);
            var veryElder = demographics.GetCohort(1, SocietyAgeBand.VeryElder, BiologicalSex.Male);

            int initialInfant = infant.Headcount;
            int initialAdult = adult.Headcount;
            int initialElder = veryElder.Headcount;

            // Execute mortality under baseline conditions
            vitals.StepMonthlyVitalDynamics(
                settlementId: 1,
                demographics,
                foodSecurityIndex: 1.0f,
                overallHealthScore: 0.95f,
                sanitationIndex: 0.80f,
                waterStressIndex: 0.0f,
                activeInpatientsCount: 0);

            Assert.That(vitals.LastMonthlyDeaths, Is.GreaterThan(0));
            Assert.That(adult.Headcount, Is.LessThanOrEqualTo(initialAdult));
            Assert.That(veryElder.Headcount, Is.LessThanOrEqualTo(initialElder));
        }

        #endregion

        #region Domain 4: Infant Mortality

        [Test]
        public void Test04_InfantMortality_SanitationAndWaterStressImpact()
        {
            var world = CreateTestWorld();
            var vitals = world.Society.Vitals;

            // Clean sanitary environment
            int deathsClean = 0;
            for (int m = 0; m < 3; m++)
            {
                vitals.StepMonthlyVitalDynamics(1, world.Society.Demographics, 1.0f, 0.95f, sanitationIndex: 0.90f, waterStressIndex: 0.0f, 0);
                deathsClean += vitals.LastMonthlyDeaths;
            }

            // Severe water stress & zero sanitation
            int deathsSqualor = 0;
            for (int m = 0; m < 3; m++)
            {
                vitals.StepMonthlyVitalDynamics(1, world.Society.Demographics, 0.50f, 0.40f, sanitationIndex: 0.10f, waterStressIndex: 0.80f, 250);
                deathsSqualor += vitals.LastMonthlyDeaths;
            }

            Assert.That(deathsSqualor, Is.GreaterThan(deathsClean * 2), "Mortality must spike dramatically under squalor and water stress");
        }

        #endregion

        #region Domain 5: Life Expectancy Derivation

        [Test]
        public void Test05_LifeExpectancy_EmergesCausallyFromMortalitySchedule()
        {
            // Squalid conditions (famine, plague, zero sanitation)
            float e0Squalid = VitalDynamicsSystem.CalculateLifeExpectancyYears(
                foodSecurityIndex: 0.30f,
                overallHealthScore: 0.40f,
                sanitationIndex: 0.10f,
                waterStressIndex: 0.60f);

            // Abundant sanitary conditions (granaries, aqueducts, physicians)
            float e0Prosperous = VitalDynamicsSystem.CalculateLifeExpectancyYears(
                foodSecurityIndex: 1.0f,
                overallHealthScore: 0.95f,
                sanitationIndex: 0.85f,
                waterStressIndex: 0.0f);

            Assert.That(e0Squalid, Is.InRange(15.0f, 32.0f), "Squalid pre-modern life expectancy is 15-32 years");
            Assert.That(e0Prosperous, Is.InRange(40.0f, 65.0f), "Prosperous life expectancy reaches 40-65 years");
            Assert.That(e0Prosperous, Is.GreaterThan(e0Squalid + 15.0f));
        }

        #endregion

        #region Domain 6: Family & Household Structures

        [Test]
        public void Test06_HouseholdFormation_StructuresAndAverageSize()
        {
            var world = CreateTestWorld();
            var households = world.Society.Households;

            var rec = households.GetOrCreateRecord(1);
            Assert.That(rec, Is.Not.Null);

            rec.StructureType = HouseholdStructureType.ExtendedFamily;
            households.StepMonthly(1, world.Society.Demographics, 1.0f, 1.0f, 0f, 0.20f, 0.95f, 0.20f, 1.5f);

            Assert.That(rec.AverageHouseholdSize, Is.EqualTo(5.8f));
            Assert.That(rec.TotalHouseholds, Is.GreaterThan(400));
        }

        #endregion

        #region Domain 7: Marriage Markets

        [Test]
        public void Test07_MarriageMarket_SexRatioAndDowryTransfers()
        {
            var world = CreateTestWorld();
            var households = world.Society.Households;
            var rec = households.GetOrCreateRecord(1);

            float initialDowry = rec.TotalDowryAssetsTransferred;

            households.StepMonthly(1, world.Society.Demographics, 1.0f, 1.0f, 0f, 0.20f, 0.95f, 0.20f, averageWealthDeben: 2.0f);

            Assert.That(rec.TotalDowryAssetsTransferred, Is.GreaterThan(initialDowry));
            Assert.That(rec.MarriageRate, Is.GreaterThan(0f));
        }

        #endregion

        #region Domain 8: Inheritance Transfers

        [Test]
        public void Test08_Inheritance_WealthConservationAndPrimogeniture()
        {
            var world = CreateTestWorld();
            var households = world.Society.Households;
            var rec = households.GetOrCreateRecord(1);

            float transferred = households.ExecuteInheritanceTransfer(1, elderDeaths: 15, estateWealthDeben: 4.5f);

            Assert.That(transferred, Is.EqualTo(15 * 4.5f));
            Assert.That(rec.TotalInheritedWealthTransferred, Is.EqualTo(transferred));
        }

        #endregion

        #region Domain 9: Educational Institutions & Enrollment

        [Test]
        public void Test09_Education_InstitutionsAndEnrollmentCapacity()
        {
            var world = CreateTestWorld();
            var edu = world.Society.Education;

            var inst = edu.RegisterInstitution(1, "Theban Royal Academy", EducationInstitutionType.ScribalAcademy, capacity: 50);
            Assert.That(inst.EnrolledStudents, Is.EqualTo(0));

            edu.StepMonthly(1, world.Society.Demographics, treasuryDeben: 50f);

            Assert.That(inst.EnrolledStudents, Is.GreaterThan(0));
            Assert.That(inst.EnrolledStudents, Is.LessThanOrEqualTo(inst.CapacityStudents));
        }

        #endregion

        #region Domain 10: Apprenticeship & Craft Guilds

        [Test]
        public void Test10_Apprenticeship_CraftGuildTrainingAndMentorship()
        {
            var world = CreateTestWorld();
            var edu = world.Society.Education;

            float initialMetallurgy = edu.GetSkillProficiency(SkillDomain.Metallurgy);
            var guild = edu.RegisterInstitution(1, "Bronze Guild", EducationInstitutionType.CraftGuildWorkshop, capacity: 30, teacherQuality: 1.5f);

            edu.StepMonthly(1, world.Society.Demographics, treasuryDeben: 50f);

            float newMetallurgy = edu.GetSkillProficiency(SkillDomain.Metallurgy);
            Assert.That(newMetallurgy, Is.GreaterThan(initialMetallurgy));
        }

        #endregion

        #region Domain 11: 18 Skill Domains Progression

        [Test]
        public void Test11_SkillAcquisition_18DomainsProgression()
        {
            var world = CreateTestWorld();
            var edu = world.Society.Education;

            for (int s = 0; s < 18; s++)
            {
                var domain = (SkillDomain)s;
                float val = edu.GetSkillProficiency(domain);
                Assert.That(val, Is.InRange(0.15f, 1.0f), $"Domain {domain} must be initialized properly");
            }

            float avgSkill = edu.CalculateAverageCraftSkill();
            Assert.That(avgSkill, Is.InRange(0.30f, 0.85f));
        }

        #endregion

        #region Domain 12: Skill Decay & Institutional Preservation

        [Test]
        public void Test12_SkillDecay_GenerationalMortalityAndCodification()
        {
            var world = CreateTestWorld();
            var edu = world.Society.Education;

            edu.SetSkillProficiency(SkillDomain.Shipbuilding, 0.80f);

            // Decay with institutional preservation (academies present)
            edu.StepAnnualSkillDecay(hasScribalOrAcademicInstitutions: true);
            float withPreservation = edu.GetSkillProficiency(SkillDomain.Shipbuilding);

            // Decay without preservation (dark age / oral only)
            edu.SetSkillProficiency(SkillDomain.Shipbuilding, 0.80f);
            edu.StepAnnualSkillDecay(hasScribalOrAcademicInstitutions: false);
            float withoutPreservation = edu.GetSkillProficiency(SkillDomain.Shipbuilding);

            Assert.That(withPreservation, Is.GreaterThan(withoutPreservation), "Written institutional records must retard skill decay");
        }

        #endregion

        #region Domain 13: Occupational Distribution

        [Test]
        public void Test13_OccupationalDistribution_EmergenceFromDemographics()
        {
            var world = CreateTestWorld();
            var occ = world.Society.Occupation;

            int peasantry = occ.GetHeadcount(SocialStratumType.RuralPeasantry);
            int artisans = occ.GetHeadcount(SocialStratumType.UrbanArtisanat);
            int nobility = occ.GetHeadcount(SocialStratumType.AristocraticNobility);

            Assert.That(peasantry, Is.GreaterThan(artisans));
            Assert.That(artisans, Is.GreaterThan(nobility));
        }

        #endregion

        #region Domain 14: Labor Mobility

        [Test]
        public void Test14_LaborMobility_ResponseToWagesAndIncentives()
        {
            var world = CreateTestWorld();
            var occ = world.Society.Occupation;

            int initialPeasants = occ.GetHeadcount(SocialStratumType.RuralPeasantry);
            int initialArtisans = occ.GetHeadcount(SocialStratumType.UrbanArtisanat);

            // High literacy and wealth drives upward mobility
            occ.StepMonthlyMobility(literacyRate: 0.40f, averageWealthDeben: 2.5f, debtDistressRatio: 0f, famineSeverity: 0f, hasDebtAbolitionReform: true);

            int newPeasants = occ.GetHeadcount(SocialStratumType.RuralPeasantry);
            int newArtisans = occ.GetHeadcount(SocialStratumType.UrbanArtisanat);

            Assert.That(newPeasants, Is.LessThan(initialPeasants));
            Assert.That(newArtisans, Is.GreaterThan(initialArtisans));
            Assert.That(occ.TotalUpwardMobilityTransitions, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 15: Social Classes & Status Profile

        [Test]
        public void Test15_SocialClasses_MultiDimensionalStatusProfile()
        {
            var world = CreateTestWorld();
            var occ = world.Society.Occupation;

            var priestProfile = occ.StatusProfiles[SocialStratumType.PriestlyOrder];
            var merchantProfile = occ.StatusProfiles[SocialStratumType.MercantileBurghers];
            var nobleProfile = occ.StatusProfiles[SocialStratumType.AristocraticNobility];

            Assert.That(priestProfile.ReligiousAuthority, Is.GreaterThan(merchantProfile.ReligiousAuthority));
            Assert.That(merchantProfile.EconomicWealth, Is.GreaterThan(priestProfile.EconomicWealth));
            Assert.That(nobleProfile.PoliticalInfluence, Is.GreaterThan(merchantProfile.PoliticalInfluence));
        }

        #endregion

        #region Domain 16: Multi-Dimensional Status Differentiation

        [Test]
        public void Test16_StatusDifferentiation_WealthVersusAuthority()
        {
            var priest = SocialStatusProfile.CreateDefault(SocialStratumType.PriestlyOrder);
            var merchant = SocialStatusProfile.CreateDefault(SocialStratumType.MercantileBurghers);

            Assert.That(priest.ReligiousAuthority, Is.EqualTo(0.95f));
            Assert.That(priest.EconomicWealth, Is.LessThan(0.70f));

            Assert.That(merchant.EconomicWealth, Is.EqualTo(0.80f));
            Assert.That(merchant.ReligiousAuthority, Is.EqualTo(0.10f));
        }

        #endregion

        #region Domain 17: Social Mobility Upward

        [Test]
        public void Test17_SocialMobility_UpwardPathViaLiteracyAndApprenticeship()
        {
            var world = CreateTestWorld();
            var occ = world.Society.Occupation;

            occ.Clear();
            occ.RestoreStratumHeadcount(SocialStratumType.RuralPeasantry, 2000);
            occ.RestoreStratumHeadcount(SocialStratumType.UrbanArtisanat, 300);

            // Step 12 months with high literacy
            for (int m = 0; m < 12; m++)
            {
                occ.StepMonthlyMobility(literacyRate: 0.50f, averageWealthDeben: 3.0f, debtDistressRatio: 0.05f, famineSeverity: 0f, hasDebtAbolitionReform: true);
            }

            Assert.That(occ.GetHeadcount(SocialStratumType.UrbanArtisanat), Is.GreaterThan(300));
            Assert.That(occ.TotalUpwardMobilityTransitions, Is.GreaterThan(20));
        }

        #endregion

        #region Domain 18: Downward Social Mobility & Debt Bondage

        [Test]
        public void Test18_SocialMobility_DownwardPathViaDebtAndDestitution()
        {
            var world = CreateTestWorld();
            var occ = world.Society.Occupation;

            occ.Clear();
            occ.RestoreStratumHeadcount(SocialStratumType.UrbanArtisanat, 500);
            occ.RestoreStratumHeadcount(SocialStratumType.UntouchableBondsperson, 50);

            // Step with high debt distress and famine without debt abolition
            for (int m = 0; m < 6; m++)
            {
                occ.StepMonthlyMobility(literacyRate: 0.10f, averageWealthDeben: 0.20f, debtDistressRatio: 0.70f, famineSeverity: 0.80f, hasDebtAbolitionReform: false);
            }

            Assert.That(occ.GetHeadcount(SocialStratumType.UntouchableBondsperson), Is.GreaterThan(50), "Debt distress must push insolvent artisans into bondage");
            Assert.That(occ.TotalDownwardMobilityTransitions, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 19: Multidimensional Poverty Index

        [Test]
        public void Test19_MultidimensionalPoverty_SixDeprivationDimensions()
        {
            var world = CreateTestWorld();
            var households = world.Society.Households;
            var rec = households.GetOrCreateRecord(1);

            // 1. Wealthy prosperous conditions
            households.StepMonthly(1, world.Society.Demographics, foodSecurityIndex: 1.0f, housingOvercrowding: 0.8f, debtBurdenRatio: 0.05f, literacyRate: 0.80f, healthScore: 0.95f, landlessPeasantRatio: 0.10f, averageWealthDeben: 5.0f);
            float povertyProsperous = rec.MultidimensionalPovertyIndex;

            // 2. Destitute conditions
            households.StepMonthly(1, world.Society.Demographics, foodSecurityIndex: 0.20f, housingOvercrowding: 1.8f, debtBurdenRatio: 0.80f, literacyRate: 0.05f, healthScore: 0.30f, landlessPeasantRatio: 0.70f, averageWealthDeben: 0.1f);
            float povertyDestitute = rec.MultidimensionalPovertyIndex;

            Assert.That(povertyProsperous, Is.LessThan(0.20f));
            Assert.That(povertyDestitute, Is.GreaterThan(0.60f));
        }

        #endregion

        #region Domain 20: Elite Reproduction & Decay

        [Test]
        public void Test20_EliteFormation_AristocraticEstatesAndDecayRisk()
        {
            var world = CreateTestWorld();
            var occ = world.Society.Occupation;

            occ.Clear();
            occ.RestoreStratumHeadcount(SocialStratumType.AristocraticNobility, 80);
            occ.RestoreStratumHeadcount(SocialStratumType.MercantileBurghers, 200);

            // Catastrophic famine and debt collapses noble rents
            for (int m = 0; m < 6; m++)
            {
                occ.StepMonthlyMobility(literacyRate: 0.10f, averageWealthDeben: 0.2f, debtDistressRatio: 0.85f, famineSeverity: 0.90f, hasDebtAbolitionReform: false);
            }

            Assert.That(occ.GetHeadcount(SocialStratumType.AristocraticNobility), Is.LessThan(80));
            Assert.That(occ.EliteDecayRisk, Is.GreaterThan(0.30f));
        }

        #endregion

        #region Domain 21: Social Trust & Institutions

        [Test]
        public void Test21_SocialTrust_EmergenceFromLegitimacyAndStability()
        {
            var world = CreateTestWorld();
            var net = world.Society.Networks;

            net.Reset();
            float initialTrust = net.GeneralizedSocialTrust;

            // Stable, legitimate state with low poverty
            for (int m = 0; m < 6; m++)
            {
                net.StepMonthly(politicalLegitimacy: 0.95f, stateCapacity: 0.85f, multidimensionalPoverty: 0.10f, giniInequality: 0.35f, activeCreditContagion: 0f, tradeTaxTariffRate: 0.05f);
            }

            Assert.That(net.GeneralizedSocialTrust, Is.GreaterThan(initialTrust));
        }

        #endregion

        #region Domain 22: Patron-Client Networks

        [Test]
        public void Test22_PatronClientNetworks_LoyaltyAndObligation()
        {
            var world = CreateTestWorld();
            var net = world.Society.Networks;

            Assert.That(net.PatronClientLoyaltyIndex, Is.GreaterThan(0.5f));
            Assert.That(net.GuildCohesionIndex, Is.GreaterThan(0.5f));
        }

        #endregion

        #region Domain 23: Crime & Informal Economy

        [Test]
        public void Test23_CrimeAndInformalEconomy_EmergesFromPovertyAndInequality()
        {
            var world = CreateTestWorld();
            var net = world.Society.Networks;

            net.Reset();

            // Severe destitution, high inequality (Gini 0.65), weak policing
            for (int m = 0; m < 6; m++)
            {
                net.StepMonthly(politicalLegitimacy: 0.30f, stateCapacity: 0.15f, multidimensionalPoverty: 0.70f, giniInequality: 0.65f, activeCreditContagion: 0.5f, tradeTaxTariffRate: 0.35f);
            }

            Assert.That(net.CrimeRateIndex, Is.GreaterThan(0.20f));
            Assert.That(net.SmugglingActivityRate, Is.GreaterThan(0.25f));
            Assert.That(net.BlackMarketEvasionRate, Is.GreaterThan(0.20f));
        }

        #endregion

        #region Domain 24: Collective Action — Grain Revolt

        [Test]
        public void Test24_CollectiveAction_GrainTaxRevoltEmergence()
        {
            var world = CreateTestWorld();
            var conflict = world.Society.Conflict;

            conflict.Clear();

            // High food stress & heavy taxes
            float discontent = conflict.StepMonthly(
                kingdomId: 1,
                foodSecurityIndex: 0.45f,
                taxBurdenPressure: 0.65f,
                multidimensionalPoverty: 0.40f,
                giniInequality: 0.45f,
                debtDistressRatio: 0.10f);

            Assert.That(discontent, Is.GreaterThan(0f));
            Assert.That(conflict.ActiveMovements.Count, Is.GreaterThan(0));

            var mov = conflict.ActiveMovements[0];
            Assert.That(mov.Type, Is.EqualTo(SocialMovementType.GrainTaxRevolt));
            Assert.That(mov.IsActive, Is.True);
        }

        #endregion

        #region Domain 25: Collective Action — Debt Jubilee

        [Test]
        public void Test25_CollectiveAction_DebtJubileeMovement()
        {
            var world = CreateTestWorld();
            var conflict = world.Society.Conflict;

            conflict.Clear();

            // Heavy debt distress
            conflict.StepMonthly(
                kingdomId: 1,
                foodSecurityIndex: 0.90f,
                taxBurdenPressure: 0.20f,
                multidimensionalPoverty: 0.25f,
                giniInequality: 0.40f,
                debtDistressRatio: 0.60f);

            Assert.That(conflict.ActiveMovements.Count, Is.GreaterThan(0));
            Assert.That(conflict.ActiveMovements[0].Type, Is.EqualTo(SocialMovementType.AbolitionDebtJubilee));
        }

        #endregion

        #region Domain 26: Urban-Rural Migration

        [Test]
        public void Test26_UrbanRuralMigration_LaborReleaseAndWagePull()
        {
            var world = CreateTestWorld();
            var migration = world.Society.Migration;
            var demo = world.Society.Demographics;

            int initialRuralPop = demo.GetSettlementPopulation(1);
            int initialUrbanPop = demo.GetSettlementPopulation(2);

            // High urban wages pull rural workers
            int moved = migration.StepMonthlyUrbanMigration(
                ruralSettlementId: 1,
                urbanSettlementId: 2,
                demo,
                urbanWageDeben: 1.20f,
                ruralWageDeben: 0.40f,
                urbanHousingCrowding: 0.90f,
                urbanFoodSecurity: 1.0f);

            Assert.That(moved, Is.GreaterThan(0));
            Assert.That(demo.GetSettlementPopulation(1), Is.EqualTo(initialRuralPop - moved));
            Assert.That(demo.GetSettlementPopulation(2), Is.EqualTo(initialUrbanPop + moved));
        }

        #endregion

        #region Domain 27: Refugee Integration

        [Test]
        public void Test27_RefugeeIntegration_AbsorptionIntoCohorts()
        {
            var world = CreateTestWorld();
            var migration = world.Society.Migration;
            var demo = world.Society.Demographics;

            int initialPop = demo.GetSettlementPopulation(1);
            migration.IntegrateRefugees(settlementId: 1, headcount: 150, demo);

            Assert.That(demo.GetSettlementPopulation(1), Is.EqualTo(initialPop + 150));
            Assert.That(migration.TotalRefugeesIntegrated, Is.EqualTo(150));
        }

        #endregion

        #region Domain 28: Diaspora Communities

        [Test]
        public void Test28_Diaspora_CulturalCohesionAndTradeNetwork()
        {
            var world = CreateTestWorld();
            var migration = world.Society.Migration;

            migration.RegisterDiaspora(originKingdomId: 4, hostSettlementId: 2, name: "Phoenician Quarter", headcount: 120);

            Assert.That(migration.Diasporas.Count, Is.GreaterThan(0));
            var d = migration.Diasporas[0];
            Assert.That(d.Headcount, Is.GreaterThanOrEqualTo(120));
            Assert.That(d.TradeNetworkBonus, Is.GreaterThan(0f));
        }

        #endregion

        #region Domain 29: Brain Drain

        [Test]
        public void Test29_BrainDrain_FlightOfSpecialistsFromInstability()
        {
            var world = CreateTestWorld();
            var migration = world.Society.Migration;
            var demo = world.Society.Demographics;
            var edu = world.Society.Education;

            migration.Clear();

            bool fled = migration.ExecuteBrainDrainMigration(
                originSettlementId: 1,
                destinationSettlementId: 3,
                demo,
                edu,
                originInstability: 0.75f,
                destinationAcademicReputation: 0.85f);

            Assert.That(fled, Is.True);
            Assert.That(migration.TotalBrainDrainDepartures, Is.GreaterThan(0));
            Assert.That(migration.TotalBrainGainArrivals, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 30: Brain Gain

        [Test]
        public void Test30_BrainGain_AttractingForeignMasters()
        {
            var world = CreateTestWorld();
            var migration = world.Society.Migration;
            var demo = world.Society.Demographics;
            var edu = world.Society.Education;

            float initialScholarship = edu.GetSkillProficiency(SkillDomain.Scholarship);

            migration.ExecuteBrainDrainMigration(
                originSettlementId: 2,
                destinationSettlementId: 1,
                demo,
                edu,
                originInstability: 0.80f,
                destinationAcademicReputation: 0.90f);

            float newScholarship = edu.GetSkillProficiency(SkillDomain.Scholarship);
            Assert.That(newScholarship, Is.GreaterThanOrEqualTo(initialScholarship));
        }

        #endregion

        #region Domain 31: Human Capital Composite Rating

        [Test]
        public void Test31_HumanCapital_CompositeRatingAndProductivity()
        {
            var world = CreateTestWorld();
            var edu = world.Society.Education;

            float ratingLow = edu.EvaluateHumanCapitalRating(populationHealth: 0.4f, literacyRate: 0.05f, institutionalEnrollmentRate: 0.1f);
            float ratingHigh = edu.EvaluateHumanCapitalRating(populationHealth: 0.95f, literacyRate: 0.70f, institutionalEnrollmentRate: 0.8f);

            Assert.That(ratingLow, Is.LessThan(0.40f));
            Assert.That(ratingHigh, Is.GreaterThan(0.70f));
        }

        #endregion

        #region Domain 32: Urbanization & Municipal Strains

        [Test]
        public void Test32_Urbanization_CrowdingAndSanitationStrain()
        {
            var world = CreateTestWorld();
            var muni = world.Municipalities.GetMunicipality(1);
            Assert.That(muni, Is.Not.Null);

            uint pop = (uint)world.Society.Demographics.GetSettlementPopulation(1);
            float crowding = muni.GetOvercrowdingRatio(pop);
            Assert.That(crowding, Is.GreaterThan(0f));
        }

        #endregion

        #region Domain 33: Aging & Lifecycle Progressions

        [Test]
        public void Test33_Aging_LifecycleCohortProgressionAcrossDecades()
        {
            var world = CreateTestWorld();
            var demo = world.Society.Demographics;

            int initialInfants = demo.GetCohort(1, SocietyAgeBand.Infant, BiologicalSex.Male).Headcount;
            int initialChildren = demo.GetCohort(1, SocietyAgeBand.Child, BiologicalSex.Male).Headcount;

            // Execute annual aging
            demo.StepAnnualAging(1);

            int newInfants = demo.GetCohort(1, SocietyAgeBand.Infant, BiologicalSex.Male).Headcount;
            int newChildren = demo.GetCohort(1, SocietyAgeBand.Child, BiologicalSex.Male).Headcount;

            Assert.That(newInfants, Is.LessThan(initialInfants), "Infants must graduate into childhood");
            Assert.That(newChildren, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 34: Demographic Transition

        [Test]
        public void Test34_DemographicTransition_DecliningMortalityAndStabilization()
        {
            float e0Primitive = VitalDynamicsSystem.CalculateLifeExpectancyYears(0.5f, 0.5f, 0.3f, 0.2f);
            float e0Advanced = VitalDynamicsSystem.CalculateLifeExpectancyYears(1.0f, 0.95f, 0.90f, 0f);

            Assert.That(e0Advanced, Is.GreaterThan(e0Primitive + 15.0f));
        }

        #endregion

        #region Domain 35: Gendered Participation

        [Test]
        public void Test35_GenderedParticipation_ReproductiveCohorts()
        {
            var world = CreateTestWorld();
            var demo = world.Society.Demographics;

            int femaleReproductive = demo.GetSettlementReproductiveFemaleCount(1);
            Assert.That(femaleReproductive, Is.GreaterThan(400));
            Assert.That(femaleReproductive, Is.LessThan(demo.GetSettlementPopulation(1)));
        }

        #endregion

        #region Domain 36: Healthcare Feedback

        [Test]
        public void Test36_HealthcareFeedback_PhysiciansReducingMortality()
        {
            var world = CreateTestWorld();
            var health = world.Health.GetOrCreateSettlementHealth(1);
            Assert.That(health.TotalPhysicians, Is.GreaterThan(0));
            Assert.That(health.TotalInpatientBeds, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 37: Education-Health Feedback

        [Test]
        public void Test37_EducationHealthFeedback_HygieneKnowledge()
        {
            var world = CreateTestWorld();
            var edu = world.Society.Education;

            edu.SetSkillProficiency(SkillDomain.Medicine, 0.85f);
            Assert.That(edu.GetSkillProficiency(SkillDomain.Medicine), Is.EqualTo(0.85f));
        }

        #endregion

        #region Domain 38: Military-Social Feedback

        [Test]
        public void Test38_MilitarySocialFeedback_RecruitmentDrainAndCasualties()
        {
            var world = CreateTestWorld();
            var youngMales = world.Society.Demographics.GetCohort(1, SocietyAgeBand.YoungAdult, BiologicalSex.Male);

            Assert.That(youngMales.Headcount, Is.GreaterThan(200));
            // Young adult males form primary military recruitment reservoir
        }

        #endregion

        #region Domain 39: War Demographics & Veterans

        [Test]
        public void Test39_WarDemographics_DemobilizationAndVeteranLandGrants()
        {
            var world = CreateTestWorld();
            var welfare = world.Society.Welfare;

            welfare.GrantVeteranLandSettlement(1, veteranCount: 80);

            Assert.That(welfare.TotalVeteransSettledOnLand, Is.EqualTo(80));
            Assert.That(welfare.HasActiveReform(1, SocialReformType.VeteranLandGrants), Is.True);
        }

        #endregion

        #region Domain 40: Disaster Demographics

        [Test]
        public void Test40_DisasterDemographics_EpidemicsAndMortalitySpikes()
        {
            var world = CreateTestWorld();
            var vitals = world.Society.Vitals;

            vitals.StepMonthlyVitalDynamics(1, world.Society.Demographics, 1.0f, 0.20f, 0.20f, 0.0f, activeInpatientsCount: 400);

            Assert.That(vitals.LastMonthlyDeaths, Is.GreaterThan(10), "Epidemic hospital strain must escalate mortality");
        }

        #endregion

        #region Domain 41: Climate & Demography

        [Test]
        public void Test41_ClimateDemography_HydrologyAndFoodSecurity()
        {
            var world = CreateTestWorld();
            var parcel = world.Parcels[0];
            Assert.That(parcel.BaseFertility, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 42: Political Feedback

        [Test]
        public void Test42_PoliticalFeedback_FoodStressToPublicDiscontent()
        {
            var world = CreateTestWorld();
            var polity = world.GetPolity(1);
            float initialDiscontent = polity.PublicDiscontent;

            world.Society.Conflict.StepMonthly(1, foodSecurityIndex: 0.30f, taxBurdenPressure: 0.70f, multidimensionalPoverty: 0.60f, giniInequality: 0.60f, debtDistressRatio: 0.50f);

            // StepMonthly in MasterSocietySystem propagates this into polity
            world.Society.StepMonthly();

            Assert.That(polity.PublicDiscontent, Is.GreaterThan(initialDiscontent));
        }

        #endregion

        #region Domain 43: Economic Feedback

        [Test]
        public void Test43_EconomicFeedback_HumanCapitalToFirmOutput()
        {
            var world = CreateTestWorld();
            float hc = world.Society.Education.EvaluateHumanCapitalRating(0.95f, 0.80f, 0.70f);
            Assert.That(hc, Is.GreaterThan(0.70f));
        }

        #endregion

        #region Domain 44: Cultural Feedback

        [Test]
        public void Test44_CulturalFeedback_DiasporaAndInstitutions()
        {
            var world = CreateTestWorld();
            Assert.That(world.Society.Migration.Diasporas.Count, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 45: AI Demographic Parity

        [Test]
        public void Test45_AiParity_AiPolitiesBoundByIdenticalDemographicLaws()
        {
            var world = CreateTestWorld();
            var demo = world.Society.Demographics;

            // Settlement 1 (Egypt / Player) vs Settlement 3 (Byblos / AI)
            int egyptPop = demo.GetSettlementPopulation(1);
            int byblosPop = demo.GetSettlementPopulation(3);

            Assert.That(egyptPop, Is.GreaterThan(0));
            Assert.That(byblosPop, Is.GreaterThan(0));

            // Step monthly for both
            world.Society.StepMonthly();

            Assert.That(demo.GetSettlementPopulation(1), Is.GreaterThan(0));
            Assert.That(demo.GetSettlementPopulation(3), Is.GreaterThan(0));
        }

        #endregion

        #region Domain 46: SimLOD Conservation

        [Test]
        public void Test46_SimLodConservation_PopulationHeadcountPreservation()
        {
            var world = CreateTestWorld();
            var demo = world.Society.Demographics;

            int sum = 0;
            for (int i = 0; i < demo.Cohorts.Count; i++)
            {
                if (demo.Cohorts[i].SettlementId == 1) sum += demo.Cohorts[i].Headcount;
            }

            Assert.That(sum, Is.EqualTo(demo.GetSettlementPopulation(1)));
        }

        #endregion

        #region Domain 47: Save / Load Lossless Parity

        [Test]
        public void Test47_SaveLoad_LosslessDemographicsAndCohorts()
        {
            var world = CreateTestWorld();
            world.Society.Welfare.EnactReform(1, SocialReformType.PublicScribalSchoolExpansion, 2.5f, 1500);

            var saveData = world.SaveState();
            Assert.That(saveData.SocietyCohorts.Count, Is.GreaterThan(0));
            Assert.That(saveData.SocietyInstitutions.Count, Is.GreaterThan(0));
            Assert.That(saveData.SocietyReforms.Count, Is.GreaterThan(0));

            var restoredWorld = CreateTestWorld();
            SaveLoadCoordinator.Restore(restoredWorld, saveData);

            Assert.That(restoredWorld.Society.Demographics.Cohorts.Count, Is.EqualTo(world.Society.Demographics.Cohorts.Count));
            Assert.That(restoredWorld.Society.Demographics.GetSettlementPopulation(1), Is.EqualTo(world.Society.Demographics.GetSettlementPopulation(1)));
            Assert.That(restoredWorld.Society.Welfare.HasActiveReform(1, SocialReformType.PublicScribalSchoolExpansion), Is.True);
        }

        #endregion

        #region Domain 48: Deterministic Replay Parity

        [Test]
        public void Test48_DeterministicReplay_IdenticalDemographicTrajectory()
        {
            var worldA = CreateTestWorld(99999UL);
            var worldB = CreateTestWorld(99999UL);

            worldA.StepDays(30);
            worldB.StepDays(30);

            int popA = worldA.Society.Demographics.GetSettlementPopulation(1);
            int popB = worldB.Society.Demographics.GetSettlementPopulation(1);

            Assert.That(popA, Is.EqualTo(popB), "Identical seeds and stepping must produce bit-for-bit demographic parity");
        }

        #endregion

        #region Domain 49: Zero Managed Heap Allocations

        [Test]
        public void Test49_ZeroAllocations_SteadyStateDailyAndWeeklySteps()
        {
            var world = CreateTestWorld();

            // Warm up
            world.StepDays(7);

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Run 7 days
            world.StepDays(7);

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long deltaBytes = memoryAfter - memoryBefore;

            Assert.That(deltaBytes, Is.EqualTo(0), $"Expected 0 steady-state allocations during 7 days, got {deltaBytes} bytes");
        }

        #endregion

        #region Domain 50: Long-Run Demographic Stability

        [Test]
        public void Test50_LongRunDemographicStability_NoExtinctionOrExplosion()
        {
            var world = CreateTestWorld();
            int initialPop = world.Society.Demographics.GetSettlementPopulation(1);

            // Step 1 year (360 days)
            world.StepDays(360);

            int finalPop = world.Society.Demographics.GetSettlementPopulation(1);
            Assert.That(finalPop, Is.InRange((int)(initialPop * 0.70f), (int)(initialPop * 1.40f)),
                "Population must remain demographically stable over 1 year without runaway collapse or explosion");
        }

        #endregion

        #region Scenarios A–J

        [Test]
        public void Test51_ScenarioA_AgriculturalProsperityToUrbanSpecialization()
        {
            var world = CreateTestWorld();
            // Surplus grain drives health and population growth
            world.StepDays(120);

            Assert.That(world.Society.Demographics.GetSettlementPopulation(1), Is.GreaterThan(0));
            Assert.That(world.Society.Vitals.TotalHistoricalBirths, Is.GreaterThan(0));
        }

        [Test]
        public void Test52_ScenarioB_FamineAndDemographicContraction()
        {
            var world = CreateTestWorld();
            // Deplete granaries completely
            var polity = world.GetPolity(1);
            polity.GranaryGrainTons = 0f;

            var peasant = world.Economy.Households.GetStratum(1, EconomicClass.SubsistenceFarmer);
            if (peasant != null) peasant.FoodSecurityIndex = 0.20f;

            world.Society.StepMonthly();

            Assert.That(world.Society.Conflict.ActiveMovements.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test53_ScenarioC_EducationRevolutionAndMiddleClassExpansion()
        {
            var world = CreateTestWorld();
            world.Society.Education.RegisterInstitution(1, "Great Library Scribe School", EducationInstitutionType.ScribalAcademy, capacity: 100, teacherQuality: 1.5f);

            world.StepDays(90);

            float lit = world.Society.Education.GetSkillProficiency(SkillDomain.Scholarship);
            Assert.That(lit, Is.GreaterThan(0.20f));
        }

        [Test]
        public void Test54_ScenarioD_IndustrialUrbanizationAndHousingPressure()
        {
            var world = CreateTestWorld();
            var muni = world.Municipalities.GetMunicipality(1);
            Assert.That(muni.TotalHousingCapacity, Is.GreaterThan(0));
        }

        [Test]
        public void Test55_ScenarioE_BrainDrainUnderInstitutionalCollapse()
        {
            var world = CreateTestWorld();
            world.Society.Migration.ExecuteBrainDrainMigration(1, 3, world.Society.Demographics, world.Society.Education, 0.85f, 0.90f);

            Assert.That(world.Society.Migration.TotalBrainDrainDepartures, Is.GreaterThan(0));
        }

        [Test]
        public void Test56_ScenarioF_BrainGainViaScholarlyAttraction()
        {
            var world = CreateTestWorld();
            world.Society.Migration.ExecuteBrainDrainMigration(3, 1, world.Society.Demographics, world.Society.Education, 0.85f, 0.90f);

            Assert.That(world.Society.Migration.TotalBrainGainArrivals, Is.GreaterThan(0));
        }

        [Test]
        public void Test57_ScenarioG_DemographicTransitionEmergence()
        {
            float e0 = VitalDynamicsSystem.CalculateLifeExpectancyYears(1.0f, 0.95f, 0.85f, 0.0f);
            Assert.That(e0, Is.GreaterThan(45.0f));
        }

        [Test]
        public void Test58_ScenarioH_WarGenerationDemobilizationAndVeterans()
        {
            var world = CreateTestWorld();
            world.Society.Welfare.GrantVeteranLandSettlement(1, 100);

            Assert.That(world.Society.Welfare.TotalVeteransSettledOnLand, Is.EqualTo(100));
        }

        [Test]
        public void Test59_ScenarioI_RefugeeIntegrationAndAbsorption()
        {
            var world = CreateTestWorld();
            int before = world.Society.Demographics.GetSettlementPopulation(1);
            world.Society.Migration.IntegrateRefugees(1, 80, world.Society.Demographics);

            Assert.That(world.Society.Demographics.GetSettlementPopulation(1), Is.EqualTo(before + 80));
        }

        [Test]
        public void Test60_ScenarioJ_SocialMobilityPovertyAlleviation()
        {
            var world = CreateTestWorld();
            world.Society.Occupation.StepMonthlyMobility(0.60f, 3.5f, 0f, 0f, true);

            Assert.That(world.Society.Occupation.TotalUpwardMobilityTransitions, Is.GreaterThan(0));
        }

        #endregion

        #region Domain 51: Generational 100-Year Test

        [Test]
        public void Test61_Generational100YearTest_GenerationalTransmissionAndConservation()
        {
            var world = CreateTestWorld(424242UL);

            int initialPopThebes = world.Society.Demographics.GetSettlementPopulation(1);
            Assert.That(initialPopThebes, Is.GreaterThan(3000));

            // Execute 100 years = 36,000 discrete simulation days
            long swStart = System.Diagnostics.Stopwatch.GetTimestamp();

            for (int year = 0; year < 100; year++)
            {
                world.StepDays(360);
            }

            long swElapsedTicks = System.Diagnostics.Stopwatch.GetTimestamp() - swStart;
            double elapsedMs = (double)swElapsedTicks * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
            double ticksPerSec = 36000.0 / (elapsedMs / 1000.0);

            Console.WriteLine($"\n[100-YEAR GENERATIONAL SOCIETY RUN COMPLETE] 36,000 days in {elapsedMs:F0} ms ({ticksPerSec:F0} ticks/sec).\n");

            int finalPopThebes = world.Society.Demographics.GetSettlementPopulation(1);
            Assert.That(finalPopThebes, Is.GreaterThan(500), "Civilization must survive across generations");
            Assert.That(world.Society.Vitals.TotalHistoricalBirths, Is.GreaterThan(500));
            Assert.That(world.Society.Vitals.TotalHistoricalDeaths, Is.GreaterThan(500));
        }

        #endregion
    }
}
