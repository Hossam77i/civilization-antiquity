using System;
using System.Collections.Generic;
using System.Linq;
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
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class GovernmentStateCapacityTests
    {
        #region 1. Tax Assessment from Actual Economic Output

        [Test]
        public void Test01_TaxAssessment_FromActualEconomicOutput_ComputesAssessableBaseCorrectly()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);

            // Step 245 days through inundation and emergence into harvest
            world.StepDays(245);

            // Verify tax assessments were recorded
            Assert.That(kemet.RecentTaxAssessments.Count, Is.GreaterThan(0));

            // Verify assessable tax base corresponds to real economic activity
            var harvestAssessment = kemet.RecentTaxAssessments.FirstOrDefault(a => a.ObligationType == TaxObligationType.AgriculturalHarvestTithes);
            Assert.That(harvestAssessment, Is.Not.Null);
            Assert.That(harvestAssessment.AssessableTaxBase, Is.GreaterThan(0f));
            Assert.That(harvestAssessment.NominalTaxAssessed, Is.EqualTo((harvestAssessment.AssessableTaxBase - 5.0f) * 0.15f).Within(0.01f));
        }

        #endregion

        #region 2. Tax Collection Efficiency

        [Test]
        public void Test02_TaxCollectionEfficiency_CadastralBureauImpactsNetCollection()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var cadastralBureau = world.Institutions.FirstOrDefault(i => i.Category == InstitutionCategory.ScribalChanceryAndArchives);
            Assert.That(cadastralBureau, Is.Not.Null);

            // High efficiency bureau
            cadastralBureau.PhysicalIntegrity = 1.0f;
            cadastralBureau.CorruptionLevel = 0.05f;
            cadastralBureau.RecomputeOperationalEfficiency(1.6f, 1);
            float highEfficiency = cadastralBureau.OperationalEfficiency;

            // Step 30 days
            world.StepDays(30);
            var kemet = world.GetPolity(1);
            var assessment1 = kemet.RecentTaxAssessments.LastOrDefault();
            Assert.That(assessment1, Is.Not.Null);
            Assert.That(assessment1.CollectionEfficiency, Is.GreaterThanOrEqualTo(0.70f));
            Assert.That(highEfficiency, Is.GreaterThan(0.70f));
        }

        #endregion

        #region 3. Administrative Capacity Affecting Collection

        [Test]
        public void Test03_AdministrativeCapacity_TrainedOfficialsRaiseRevenue()
        {
            var worldA = BronzeAgeNileScenario.CreateDefault(12345UL);
            var worldB = BronzeAgeNileScenario.CreateDefault(12345UL);

            // In worldB, strip all staff from institutions
            foreach (var inst in worldB.Institutions)
            {
                inst.ClearStaff();
            }

            worldA.StepDays(30);
            worldB.StepDays(30);

            var kemetA = worldA.GetPolity(1);
            var kemetB = worldB.GetPolity(1);

            Assert.That(kemetA.Capacity.AdministrativeCapacity, Is.GreaterThan(kemetB.Capacity.AdministrativeCapacity));
        }

        #endregion

        #region 4. Corruption Causing Revenue Leakage

        [Test]
        public void Test04_Corruption_OfficialCorruptionCausesRevenueLeakage()
        {
            var record = new TaxAssessmentRecord
            {
                KingdomId = 1,
                ObligationType = TaxObligationType.MarketTransactionTariff,
                AssessableTaxBase = 1000f,
                NominalTaxAssessed = 50f,
                AdministrativeReachFactor = 1.0f,
                ComplianceRate = 1.0f,
                CollectionEfficiency = 1.0f,
                CorruptionLeakageRatio = 0.25f // 25% leakage
            };

            record.ComputeCollection();

            // Nominal = 50, Leakage = 25% -> Actual = 37.5
            Assert.That(record.ActualCollectedAmount, Is.EqualTo(37.5f).Within(0.001f));
        }

        #endregion

        #region 5. Treasury Revenue Multi-Asset Deposits

        [Test]
        public void Test05_TreasuryRevenue_MultiAssetDepositsGrainAndSilver()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);

            float initialGrain = kemet.GranaryGrainTons;
            float initialSilver = kemet.TreasurySilverDeben;

            // Advance through a harvest cycle (120 days)
            world.StepDays(120);

            Assert.That(kemet.GranaryGrainTons, Is.GreaterThan(0f));
            Assert.That(kemet.TreasurySilverDeben, Is.GreaterThan(0f));
        }

        #endregion

        #region 6. Treasury Expenditure Deducts Silver

        [Test]
        public void Test06_TreasuryExpenditure_BudgetDisbursementsDeductSilver()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);
            kemet.TreasurySilverDeben = 500f;

            // Clear tax policies so only expenditure runs without offsetting revenue
            kemet.ClearTaxPolicies();

            world.StepDays(30);

            Assert.That(kemet.Budget.TotalLastExpended, Is.GreaterThan(0f));
            Assert.That(kemet.Budget.LastAdministrationExpended, Is.GreaterThan(0f));
            Assert.That(kemet.TreasurySilverDeben, Is.LessThan(500f));
        }

        #endregion

        #region 7. Budget Tradeoffs (Opportunity Costs)

        [Test]
        public void Test07_BudgetTradeoffs_OpportunityCostsEnforced()
        {
            var worldMilitaryPriority = BronzeAgeNileScenario.CreateDefault(12345UL);
            var worldInfraPriority = BronzeAgeNileScenario.CreateDefault(12345UL);

            var kemetMil = worldMilitaryPriority.GetPolity(1);
            kemetMil.Budget.AdministrationShare = 0.20f;
            kemetMil.Budget.MilitaryShare = 0.70f;
            kemetMil.Budget.InfrastructureShare = 0.01f;
            kemetMil.Budget.EducationShare = 0.04f;
            kemetMil.Budget.ResearchShare = 0.02f;
            kemetMil.Budget.EmergencyReliefShare = 0.03f;

            var kemetInfra = worldInfraPriority.GetPolity(1);
            kemetInfra.Budget.AdministrationShare = 0.10f;
            kemetInfra.Budget.MilitaryShare = 0.10f;
            kemetInfra.Budget.InfrastructureShare = 0.65f;
            kemetInfra.Budget.EducationShare = 0.05f;
            kemetInfra.Budget.ResearchShare = 0.05f;
            kemetInfra.Budget.EmergencyReliefShare = 0.05f;

            worldMilitaryPriority.StepDays(30);
            worldInfraPriority.StepDays(30);

            Assert.That(kemetMil.Budget.LastMilitaryExpended, Is.GreaterThan(kemetInfra.Budget.LastMilitaryExpended));
            Assert.That(kemetInfra.Budget.LastInfrastructureExpended, Is.GreaterThan(kemetMil.Budget.LastInfrastructureExpended));
        }

        #endregion

        #region 8. Government-Funded Military Capacity

        [Test]
        public void Test08_GovernmentFunded_MilitaryCapacity_ReadinessBoosted()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);
            kemet.Budget.MilitaryShare = 0.50f;
            kemet.Budget.NormalizeShares();

            var guard = world.Formations[0];
            float initialReadiness = guard.TrainingReadiness;

            world.StepDays(60);

            Assert.That(guard.TrainingReadiness, Is.GreaterThan(initialReadiness));
            Assert.That(kemet.Capacity.MilitaryCapacity, Is.GreaterThanOrEqualTo(0.50f));
        }

        #endregion

        #region 9. Government-Funded Education Capacity

        [Test]
        public void Test09_GovernmentFunded_EducationCapacity_AdvancesTraining()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);
            kemet.Budget.EducationShare = 0.30f;
            kemet.Budget.NormalizeShares();

            world.StepDays(30);

            Assert.That(kemet.Budget.LastEducationExpended, Is.GreaterThan(0f));
            Assert.That(kemet.Capacity.EducationalCapacity, Is.GreaterThanOrEqualTo(0.60f));
        }

        #endregion

        #region 10. Government-Funded Infrastructure

        [Test]
        public void Test10_GovernmentFunded_Infrastructure_AdvancesProjectConstruction()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);
            kemet.Budget.InfrastructureShare = 0.40f;
            kemet.Budget.NormalizeShares();

            var project = world.PublicProjects[0];
            float initialExpended = project.ExpendedCapital;

            world.StepDays(30);

            Assert.That(project.ExpendedCapital, Is.GreaterThan(initialExpended));
            Assert.That(project.CompletedLaborHours, Is.GreaterThan(0f));
        }

        #endregion

        #region 11. Market Development Reducing Transaction Costs

        [Test]
        public void Test11_MarketDevelopment_CompletedInfrastructureReducesTransportCosts()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var project = world.PublicProjects[0];
            var def = world.ProjectDefinitions[1];

            // Manually finish construction
            project.ExpendedCapital = def.TargetTotalCapital;
            project.CompletedLaborHours = def.TargetLaborHoursTotal;
            project.CompletedEngineeringHours = def.TargetEngineeringHoursTotal;

            world.StepDays(7); // Triggers weekly infrastructure audit

            Assert.That(project.Stage, Is.EqualTo(ProjectLifecycleStage.ActiveOperation));
            Assert.That(def.RouteTransportCostReductionRatio, Is.EqualTo(0.25f));
        }

        #endregion

        #region 12. Administrative Distance Reducing Effectiveness

        [Test]
        public void Test12_AdministrativeDistance_ReducesReachAndCollection()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);

            // Create a distant settlement 400km away
            var distantSettlement = new SettlementState(99, 1, 99, "Distant Border Outpost", 99);
            world.AddSettlement(distantSettlement);

            var recordNear = new TaxAssessmentRecord
            {
                KingdomId = 1,
                ObligationType = TaxObligationType.PropertySilverTax,
                AssessableTaxBase = 100f,
                NominalTaxAssessed = 10f,
                AdministrativeReachFactor = 1.0f, // At capital
                ComplianceRate = 0.9f,
                CollectionEfficiency = 0.9f,
                CorruptionLeakageRatio = 0.05f
            };
            recordNear.ComputeCollection();

            var recordFar = new TaxAssessmentRecord
            {
                KingdomId = 1,
                ObligationType = TaxObligationType.PropertySilverTax,
                AssessableTaxBase = 100f,
                NominalTaxAssessed = 10f,
                AdministrativeReachFactor = 0.50f, // 400km away from 450km max reach
                ComplianceRate = 0.9f,
                CollectionEfficiency = 0.9f,
                CorruptionLeakageRatio = 0.15f // Higher frontier leakage
            };
            recordFar.ComputeCollection();

            Assert.That(recordNear.ActualCollectedAmount, Is.GreaterThan(recordFar.ActualCollectedAmount));
        }

        #endregion

        #region 13. Poor Harvest Triggers Emergency Relief

        [Test]
        public void Test13_PoorHarvest_FamineTriggersEmergencyRelief()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);
            kemet.GranaryGrainTons = 300f;
            kemet.PublicDiscontent = 0.65f; // Severe discontent / food shortage

            world.StepDays(30);

            // Emergency relief should have been disbursed, consuming granary grain and easing discontent
            Assert.That(kemet.GranaryGrainTons, Is.LessThan(300f));
            Assert.That(kemet.PublicDiscontent, Is.LessThan(0.65f));
        }

        #endregion

        #region 14. Excessive Taxation Feedback (Laffer Effect)

        [Test]
        public void Test14_ExcessiveTaxation_SurgesDiscontentAndCollapsesCompliance()
        {
            var worldNormal = BronzeAgeNileScenario.CreateDefault(12345UL);
            var worldOppressive = BronzeAgeNileScenario.CreateDefault(12345UL);

            var kemetOppressive = worldOppressive.GetPolity(1);
            foreach (var policy in kemetOppressive.TaxPolicies)
            {
                policy.RatePercentage = 0.60f; // Oppressive 60% tax rate
            }

            worldNormal.StepDays(60);
            worldOppressive.StepDays(60);

            var kemetNorm = worldNormal.GetPolity(1);

            Assert.That(kemetOppressive.PublicDiscontent, Is.GreaterThan(kemetNorm.PublicDiscontent));
            Assert.That(kemetOppressive.Legitimacy, Is.LessThan(kemetNorm.Legitimacy));

            var oppressiveAssessment = kemetOppressive.RecentTaxAssessments.LastOrDefault();
            var normalAssessment = kemetNorm.RecentTaxAssessments.LastOrDefault();

            Assert.That(oppressiveAssessment.ComplianceRate, Is.LessThan(normalAssessment.ComplianceRate));
        }

        #endregion

        #region 15. Institution Staffing Affecting State Capacity

        [Test]
        public void Test15_InstitutionStaffing_VacantBureausLowerStateCapacity()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);

            // Fully staffed initially
            world.StepDays(30);
            float staffedAdminCap = kemet.Capacity.AdministrativeCapacity;

            // Empty all bureaus
            foreach (var inst in world.Institutions)
            {
                inst.ClearStaff();
            }

            world.StepDays(30);
            float unstaffedAdminCap = kemet.Capacity.AdministrativeCapacity;

            Assert.That(unstaffedAdminCap, Is.LessThan(staffedAdminCap));
        }

        #endregion

        #region 16. Individual Official Skill Affecting Institutional Effectiveness

        [Test]
        public void Test16_OfficialSkill_MasterVsApprenticeInstitutionalEffectiveness()
        {
            var institutionA = new GovernmentInstitution(1, 1, 1, InstitutionCategory.TaxAndCadastralAssessment, "Bureau A", 10f, 1);
            var master = new IndividualAgentState(1, 1, 1, 1, "Master Scribe", AgeBracket.Adult, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierV_MasterExpert);
            institutionA.AddStaffAgent(master.AgentId);
            institutionA.RecomputeOperationalEfficiency(1.6f, 1);

            var institutionB = new GovernmentInstitution(2, 1, 1, InstitutionCategory.TaxAndCadastralAssessment, "Bureau B", 10f, 2);
            var apprentice = new IndividualAgentState(2, 1, 1, 1, "Apprentice Scribe", AgeBracket.Youth, ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierI_Apprentice);
            institutionB.AddStaffAgent(apprentice.AgentId);
            institutionB.RecomputeOperationalEfficiency(1.0f, 1);

            Assert.That(institutionA.OperationalEfficiency, Is.GreaterThan(institutionB.OperationalEfficiency));
        }

        #endregion

        #region 17. Save/Load Parity for Government State

        [Test]
        public void Test17_SaveLoadParity_GovernmentStateRestoredLosslessly()
        {
            var world = BronzeAgeNileScenario.CreateDefault(54321UL);
            world.StepDays(60);

            var kemetOrig = world.GetPolity(1);
            float origTreasury = kemetOrig.TreasurySilverDeben;
            float origGrain = kemetOrig.GranaryGrainTons;
            float origAdminCap = kemetOrig.Capacity.AdministrativeCapacity;
            int origInstitutionsCount = world.Institutions.Count;
            int origProjectsCount = world.PublicProjects.Count;

            // Serialize
            var saveData = world.SaveState();

            // Deserialize into new world
            var restoredWorld = new SimulationWorld(54321UL, new HistoricalDate(-1250, 1, 1));
            restoredWorld.RestoreState(saveData);

            Assert.That(restoredWorld.Institutions.Count, Is.EqualTo(origInstitutionsCount));
            Assert.That(restoredWorld.PublicProjects.Count, Is.EqualTo(origProjectsCount));

            var kemetRestored = restoredWorld.GetPolity(1);
            Assert.That(kemetRestored.TreasurySilverDeben, Is.EqualTo(origTreasury).Within(0.001f));
            Assert.That(kemetRestored.GranaryGrainTons, Is.EqualTo(origGrain).Within(0.001f));
            Assert.That(kemetRestored.Capacity.AdministrativeCapacity, Is.EqualTo(origAdminCap).Within(0.001f));
            Assert.That(kemetRestored.TaxPolicies.Count, Is.EqualTo(kemetOrig.TaxPolicies.Count));
            Assert.That(kemetRestored.Budget.MilitaryShare, Is.EqualTo(kemetOrig.Budget.MilitaryShare).Within(0.001f));
        }

        #endregion

        #region 18. Deterministic Replay for Government

        [Test]
        public void Test18_DeterministicReplay_IdenticalSeedsProduceBitIdenticalGovernmentState()
        {
            var world1 = BronzeAgeNileScenario.CreateDefault(88888UL);
            var world2 = BronzeAgeNileScenario.CreateDefault(88888UL);

            world1.StepDays(180);
            world2.StepDays(180);

            var k1 = world1.GetPolity(1);
            var k2 = world2.GetPolity(1);

            Assert.That(k2.TreasurySilverDeben, Is.EqualTo(k1.TreasurySilverDeben).Within(0.0001f));
            Assert.That(k2.GranaryGrainTons, Is.EqualTo(k1.GranaryGrainTons).Within(0.0001f));
            Assert.That(k2.Legitimacy, Is.EqualTo(k1.Legitimacy).Within(0.0001f));
            Assert.That(k2.Stability, Is.EqualTo(k1.Stability).Within(0.0001f));
            Assert.That(k2.PublicDiscontent, Is.EqualTo(k1.PublicDiscontent).Within(0.0001f));
            Assert.That(k2.Capacity.AdministrativeCapacity, Is.EqualTo(k1.Capacity.AdministrativeCapacity).Within(0.0001f));
            Assert.That(k2.Capacity.FiscalCapacity, Is.EqualTo(k1.Capacity.FiscalCapacity).Within(0.0001f));
        }

        #endregion

        #region 19. SimLOD Aggregation Parity

        [Test]
        public void Test19_SimLOD_AggregationParity_LOD0OfficialsMatchAggregateCapacity()
        {
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            world.StepDays(30);

            var kemet = world.GetPolity(1);
            var palace = world.Institutions.First(i => i.Category == InstitutionCategory.PalaceAdministration);

            // LOD 0 official Paser
            var paser = world.GetIndividualAgent(201);
            Assert.That(paser.AffiliatedInstitutionId, Is.EqualTo(palace.InstitutionId));
            Assert.That(paser.OfficeTitle, Does.Contain("Vizier"));

            // Bureau efficiency aggregates Paser's skill (Tier V Master = 1.6 skill multiplier)
            Assert.That(palace.OperationalEfficiency, Is.GreaterThan(0.80f));
            Assert.That(kemet.Capacity.AdministrativeCapacity, Is.GreaterThan(0.50f));
        }

        #endregion

        #region 20. Zero-Allocation StepDays(7) with Government Active

        [Test]
        public void Test20_ZeroAllocation_SteadyStateStepDays7_WithGovernmentActive()
        {
            var world = BronzeAgeNileScenario.CreateDefault(77777UL);

            // Warm up to stabilize collections, JIT paths, and calendar state
            world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Run steady-state weekly step
            world.StepDays(7);

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long allocatedBytes = memoryAfter - memoryBefore;

            Assert.That(allocatedBytes, Is.EqualTo(0L),
                $"Steady-state StepDays(7) with Government active must allocate 0 bytes, but allocated {allocatedBytes} bytes.");
        }

        #endregion

        #region Emergent Closed-Loop Integration Tests

        [Test]
        public void EmergentLoop_PositiveFiscalGrowthLoop_SurplusToInfrastructureToTradeExpansion()
        {
            // Causal Loop:
            // Agriculture -> Harvest -> Surplus -> Tax Assessment -> Collection -> Treasury
            // -> Budget -> Infrastructure -> Transport Friction Reduction -> Trade Expansion -> Larger Tax Base
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);

            // Prioritize infrastructure
            kemet.Budget.InfrastructureShare = 0.50f;
            kemet.Budget.NormalizeShares();

            float initialGrain = kemet.GranaryGrainTons;
            var fayumProject = world.PublicProjects[0];
            float initialProjectCapital = fayumProject.ExpendedCapital;

            // Simulate 245 days across the full agricultural and fiscal cycle
            world.StepDays(245);

            // 1. Harvest produced surplus and was taxed into granary
            Assert.That(kemet.RecentTaxAssessments.Any(a => a.ObligationType == TaxObligationType.AgriculturalHarvestTithes), Is.True);
            Assert.That(kemet.GranaryGrainTons, Is.GreaterThan(0f));

            // 2. Budget allocated to infrastructure advanced the project
            Assert.That(fayumProject.ExpendedCapital, Is.GreaterThan(initialProjectCapital));
            Assert.That(fayumProject.CompletedLaborHours, Is.GreaterThan(0f));

            // 3. State capacity grew
            Assert.That(kemet.Capacity.FiscalCapacity, Is.GreaterThan(0.30f));
            Assert.That(kemet.Capacity.AdministrativeCapacity, Is.GreaterThan(0.40f));
        }

        [Test]
        public void EmergentLoop_NegativeOverTaxationLoop_HighTaxesToDiscontentToNonCompliance()
        {
            // Causal Loop:
            // High Tax Burden -> Reduced Economic Activity / Surging Discontent / Collapsing Compliance
            // -> Reduced Tax Base -> Lower Revenue -> Treasury Pressure -> Reduced Public Spending -> Lower State Capacity
            var world = BronzeAgeNileScenario.CreateDefault(12345UL);
            var kemet = world.GetPolity(1);

            // Set crushing 70% tax rates across all categories
            foreach (var policy in kemet.TaxPolicies)
            {
                policy.RatePercentage = 0.70f;
            }

            // Step 120 days
            world.StepDays(120);

            // Discontent surges under predatory extraction
            Assert.That(kemet.PublicDiscontent, Is.GreaterThan(0.30f));

            // Compliance collapses
            var latestAssessment = kemet.RecentTaxAssessments.LastOrDefault();
            Assert.That(latestAssessment, Is.Not.Null);
            Assert.That(latestAssessment.ComplianceRate, Is.LessThan(0.70f));

            // Stability and legitimacy drop
            Assert.That(kemet.Legitimacy, Is.LessThan(0.85f));
        }

        #endregion
    }
}
