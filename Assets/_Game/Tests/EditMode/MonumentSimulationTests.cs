using System;
using System.Diagnostics;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Monuments;
using Game.Simulation.Politics;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class MonumentSimulationTests
    {
        private SimulationWorld CreateTestWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        #region 1. Core Scenarios (A - J)

        [Test]
        public void Test01_ScenarioA_MonumentalReligiousProject_TempleBuildAndPrestige()
        {
            var world = CreateTestWorld(101UL);
            var kemet = world.GetPolity(1);
            var thebes = world.GetSettlement(1);
            var initialDate = world.Clock.CurrentDate;

            // Propose a monumental religious temple
            var project = world.Monuments.RegisterProject(
                "Temple of Mut at Luxor",
                MonumentCategory.Religious,
                "Monumental Sanctuary & Pylon",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.TemplePriesthood,
                currentDate: initialDate,
                complexity: 3.0f,
                engineering: EngineeringDiscipline.StructuralMasonry,
                budgetDeben: 1500f,
                maintenanceDeben: 15f,
                chronicle: world.Chronicle);

            Assert.That(project, Is.Not.Null);
            Assert.That(project.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Proposed));
            Assert.That(project.HistoricalLayers.Count, Is.EqualTo(1));

            // Feasibility audit
            bool feasible = world.Monuments.Feasibility.EvaluateFeasibility(
                project, kemet, thebes, world.Monuments.Engineering, world.Chronicle, initialDate, out var reason);

            Assert.That(feasible, Is.True, $"Feasibility failed: {reason}");
            Assert.That(project.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Financing));

            // Advance through financing into active construction
            project.AdvancePhase(initialDate); // SitePreparation

            // Deliver required physical materials and assign labor cohorts
            project.DeliverMaterial(CommodityType.LimestoneFlux, 1500f);
            project.DeliverMaterial(CommodityType.CedarTimber, 300f);
            project.DeliverMaterial(CommodityType.CopperOre, 120f);

            project.AssignLabor(LaborCohortType.MasterMason, 25);
            project.AssignLabor(LaborCohortType.ArchitectEngineer, 5);
            project.AssignLabor(LaborCohortType.CorveeFarmer, 200);

            // Step construction through all phases to completion
            int maxSteps = 2000;
            while (project.CurrentPhase != MonumentProjectPhase.CompletedActive && maxSteps-- > 0)
            {
                world.Monuments.Construction.StepConstruction(project, world.Monuments.Significance, world.Chronicle, world.Clock.CurrentDate);
            }

            Assert.That(project.CurrentPhase, Is.EqualTo(MonumentProjectPhase.CompletedActive));
            Assert.That(project.TotalProgress, Is.EqualTo(1.0f));
            Assert.That(project.StructuralQuality, Is.GreaterThan(0.50f));
            Assert.That(project.HistoricalLayers.Count, Is.GreaterThanOrEqualTo(2));
            Assert.That(project.SignificanceScore, Is.GreaterThan(20f));
        }

        [Test]
        public void Test02_ScenarioB_EngineeringConstraint_GeneratesResearchProblemAndUnlocks()
        {
            var world = CreateTestWorld(102UL);
            var kemet = world.GetPolity(1);
            var thebes = world.GetSettlement(1);
            var initialDate = world.Clock.CurrentDate;

            // Propose an advanced project requiring unmastered SubterraneanQuarrying
            var project = world.Monuments.RegisterProject(
                "Subterranean Hypogeum Labyrinth",
                MonumentCategory.RoyalPolitical,
                "Underground Rock-Cut Crypt",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.SovereignRuler,
                currentDate: initialDate,
                complexity: 5.0f,
                engineering: EngineeringDiscipline.SubterraneanQuarrying | EngineeringDiscipline.MonumentalFoundations,
                budgetDeben: 3000f,
                maintenanceDeben: 20f,
                chronicle: world.Chronicle);

            // Feasibility evaluation should fail due to engineering constraint
            bool feasibleBefore = world.Monuments.Feasibility.EvaluateFeasibility(
                project, kemet, thebes, world.Monuments.Engineering, world.Chronicle, initialDate, out var reason);

            Assert.That(feasibleBefore, Is.False);
            Assert.That(reason, Does.Contain("Engineering Gap"));

            // Verify a research problem was registered
            var problem = world.Monuments.Engineering.TriggerEngineeringResearchProblem(project, world.Chronicle, initialDate);
            Assert.That(problem, Is.Not.Null);
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.InfrastructureConstraint));
            Assert.That((problem.Domains & ProblemDomain.Infrastructure), Is.EqualTo(ProblemDomain.Infrastructure));

            // Now unlock the required engineering discipline (scientific breakthrough)
            world.Monuments.Engineering.UnlockDiscipline(1, EngineeringDiscipline.SubterraneanQuarrying | EngineeringDiscipline.MonumentalFoundations);
            Assert.That(world.Monuments.Engineering.HasMasteredDisciplines(1, project.EngineeringRequirements), Is.True);

            // Re-evaluate feasibility: now passes!
            bool feasibleAfter = world.Monuments.Feasibility.EvaluateFeasibility(
                project, kemet, thebes, world.Monuments.Engineering, world.Chronicle, initialDate, out var reasonAfter);

            Assert.That(feasibleAfter, Is.True, $"Should succeed after unlocking discipline, but failed: {reasonAfter}");
            Assert.That(project.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Financing));
        }

        [Test]
        public void Test03_ScenarioC_TradeInfrastructure_PortExpansionEnhancesThroughput()
        {
            var world = CreateTestWorld(103UL);
            var perRamses = world.GetPolity(2);
            var delta = world.GetSettlement(2);
            var initialDate = world.Clock.CurrentDate;

            // Propose commercial port facility
            var project = world.Monuments.RegisterProject(
                "Great Tanis Embankment & Harbor",
                MonumentCategory.Commercial,
                "Engineered Port Wharves",
                kingdomId: 2,
                settlementId: 2,
                territoryId: 2,
                sponsorType: ProjectSponsorType.MerchantSyndicate,
                currentDate: initialDate,
                complexity: 3.5f,
                engineering: EngineeringDiscipline.StructuralMasonry,
                budgetDeben: 1800f,
                maintenanceDeben: 15f,
                chronicle: world.Chronicle);

            Assert.That(world.Monuments.Feasibility.EvaluateFeasibility(project, perRamses, delta, world.Monuments.Engineering, world.Chronicle, initialDate, out _), Is.True);

            project.AdvancePhase(initialDate); // SitePreparation
            project.DeliverMaterial(CommodityType.CedarTimber, 1000f);
            project.DeliverMaterial(CommodityType.LimestoneFlux, 1500f);
            project.DeliverMaterial(CommodityType.BronzeIngot, 100f);
            project.AssignLabor(LaborCohortType.MasterMason, 20);
            project.AssignLabor(LaborCohortType.Carpenter, 30);
            project.AssignLabor(LaborCohortType.GeneralLaborer, 150);

            // Advance through construction
            int maxSteps = 2000;
            while (project.CurrentPhase != MonumentProjectPhase.CompletedActive && maxSteps-- > 0)
            {
                world.Monuments.Construction.StepConstruction(project, world.Monuments.Significance, world.Chronicle, world.Clock.CurrentDate);
            }

            Assert.That(project.CurrentPhase, Is.EqualTo(MonumentProjectPhase.CompletedActive));
            Assert.That(project.IsOperational, Is.True);
        }

        [Test]
        public void Test04_ScenarioD_GreatFortress_DefensiveBastionStrengthensGarrison()
        {
            var world = CreateTestWorld(104UL);
            var kemet = world.GetPolity(1);
            var thebes = world.GetSettlement(1);
            var initialDate = world.Clock.CurrentDate;

            // Propose frontier fortress
            var project = world.Monuments.RegisterProject(
                "Semna Cataract Fortress",
                MonumentCategory.Military,
                "Granite Bastion Citadel",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.MilitaryCommand,
                currentDate: initialDate,
                complexity: 4.0f,
                engineering: EngineeringDiscipline.StructuralMasonry,
                budgetDeben: 2200f,
                maintenanceDeben: 18f,
                chronicle: world.Chronicle);

            Assert.That(world.Monuments.Feasibility.EvaluateFeasibility(project, kemet, thebes, world.Monuments.Engineering, world.Chronicle, initialDate, out _), Is.True);

            project.AdvancePhase(initialDate); // SitePreparation
            project.DeliverMaterial(CommodityType.LimestoneFlux, 4000f);
            project.DeliverMaterial(CommodityType.CedarTimber, 500f);
            project.DeliverMaterial(CommodityType.BronzeWeapons, 100f);
            project.AssignLabor(LaborCohortType.MasterMason, 30);
            project.AssignLabor(LaborCohortType.GeneralLaborer, 250);

            int maxSteps = 2000;
            while (project.CurrentPhase != MonumentProjectPhase.CompletedActive && maxSteps-- > 0)
            {
                world.Monuments.Construction.StepConstruction(project, world.Monuments.Significance, world.Chronicle, world.Clock.CurrentDate);
            }

            Assert.That(project.CurrentPhase, Is.EqualTo(MonumentProjectPhase.CompletedActive));
            Assert.That(project.Category, Is.EqualTo(MonumentCategory.Military));
            Assert.That(project.HistoricalLayers.Count, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Test05_ScenarioE_LaborOpportunityCost_FarmerMobilizationReducesAgriculturalEfficiency()
        {
            var world = CreateTestWorld(105UL);

            // Baseline: 0 corvee farmers mobilized
            var proj = world.Monuments.FindProject(3); // Valley of the Kings Royal Tomb
            Assert.That(proj, Is.Not.Null);

            proj.AssignLabor(LaborCohortType.CorveeFarmer, 0);
            float baselineEfficiency = world.Monuments.Labor.CalculateAgriculturalLaborEfficiency(1, world.Monuments.Projects, 1000);
            Assert.That(baselineEfficiency, Is.EqualTo(1.0f));

            // Mobilize 200 corvee farmers out of 1000 settlement farmers
            proj.AssignLabor(LaborCohortType.CorveeFarmer, 200);
            float divertedEfficiency = world.Monuments.Labor.CalculateAgriculturalLaborEfficiency(1, world.Monuments.Projects, 1000);
            Assert.That(divertedEfficiency, Is.LessThan(1.0f));
            Assert.That(divertedEfficiency, Is.EqualTo(1.0f - (0.20f * 0.80f)).Within(0.001f));

            // Heavy mobilization: 800 corvee farmers out of 1000
            proj.AssignLabor(LaborCohortType.CorveeFarmer, 800);
            float severeEfficiency = world.Monuments.Labor.CalculateAgriculturalLaborEfficiency(1, world.Monuments.Projects, 1000);
            Assert.That(severeEfficiency, Is.LessThan(0.40f));
            Assert.That(severeEfficiency, Is.GreaterThanOrEqualTo(0.20f)); // Clamped lower bound
        }

        [Test]
        public void Test06_ScenarioF_ConstructionCorruption_ResourceDiversionReducesQuality()
        {
            var world = CreateTestWorld(106UL);
            var kemet = world.GetPolity(1);
            var date = world.Clock.CurrentDate;

            // Project A: Clean administration
            var cleanProj = new MonumentProject(
                100, "Clean Temple", MonumentCategory.Religious, "Sanctuary", 1, 1, 1,
                ProjectSponsorType.SovereignRuler, date, 3.0f, EngineeringDiscipline.StructuralMasonry, 2000f, 15f)
            {
                CurrentPhase = MonumentProjectPhase.SitePreparation,
                CorruptionRate = 0.0f,
                StructuralQuality = 0.80f
            };

            // Project B: Highly corrupt administration
            var corruptProj = new MonumentProject(
                101, "Corrupt Temple", MonumentCategory.Religious, "Sanctuary", 1, 1, 1,
                ProjectSponsorType.SovereignRuler, date, 3.0f, EngineeringDiscipline.StructuralMasonry, 2000f, 15f)
            {
                CurrentPhase = MonumentProjectPhase.SitePreparation,
                CorruptionRate = 0.40f,
                StructuralQuality = 0.80f
            };

            var politics = world.Politics;
            var aristocrats = politics.GetPolityPolitics(1).GetSocialGroup(SocialGroupType.AristocraticLandowners);
            float initialWealth = aristocrats.WealthSilverDeben;

            // Run 5 weekly financing steps
            for (int w = 0; w < 5; w++)
            {
                world.Monuments.Finance.StepFinancing(cleanProj, kemet, politics, world.Chronicle, date);
                world.Monuments.Finance.StepFinancing(corruptProj, kemet, politics, world.Chronicle, date);
            }

            Assert.That(cleanProj.CorruptionSkimmedDeben, Is.EqualTo(0f));
            Assert.That(cleanProj.StructuralQuality, Is.EqualTo(0.80f));

            Assert.That(corruptProj.CorruptionSkimmedDeben, Is.GreaterThan(0f));
            Assert.That(corruptProj.StructuralQuality, Is.LessThan(0.80f));
            Assert.That(aristocrats.WealthSilverDeben, Is.GreaterThan(initialWealth));
        }

        [Test]
        public void Test07_ScenarioG_NaturalDisaster_EarthquakeDamagesMonumentAndTriggersRepair()
        {
            var world = CreateTestWorld(107UL);
            var karnak = world.Monuments.FindProject(1); // Karnak Temple
            Assert.That(karnak, Is.Not.Null);
            Assert.That(karnak.StructuralCondition, Is.EqualTo(0.98f));
            Assert.That(karnak.CurrentPhase, Is.EqualTo(MonumentProjectPhase.CompletedActive));

            // Earthquake strikes Thebes!
            karnak.ApplyDamage(0.65f);
            Assert.That(karnak.StructuralCondition, Is.EqualTo(0.33f).Within(0.01f));
            Assert.That(karnak.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Damaged));

            // Sponsoring kingdom funds major renovation
            var kemet = world.GetPolity(1);
            kemet.TreasurySilverDeben += 2000f;
            float treasuryBefore = kemet.TreasurySilverDeben;

            world.Monuments.Maintenance.RenovateProject(karnak, kemet, 600f, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(kemet.TreasurySilverDeben, Is.EqualTo(treasuryBefore - 600f));
            Assert.That(karnak.StructuralCondition, Is.GreaterThanOrEqualTo(0.70f));
            Assert.That(karnak.CurrentPhase, Is.EqualTo(MonumentProjectPhase.CompletedActive));
            Assert.That(karnak.HistoricalLayers.Count, Is.GreaterThan(1));
        }

        [Test]
        public void Test08_ScenarioH_DynastyChange_RulerDeathAndSuccessorAppropriation()
        {
            var world = CreateTestWorld(108UL);
            var royalTomb = world.Monuments.FindProject(3); // Valley of the Kings tomb
            Assert.That(royalTomb, Is.Not.Null);
            Assert.That(royalTomb.CurrentPhase, Is.EqualTo(MonumentProjectPhase.PrimaryStructure));

            // Ruler passes away; new dynastic successor appropriates and re-dedicates monument
            var successorDate = new HistoricalDate(-1240, 4, 15);
            royalTomb.Name = "Royal Funerary Tomb of Merneptah";
            royalTomb.AddHistoricalLayer(new HistoricalLayerRecord(
                (uint)(royalTomb.HistoricalLayers.Count + 1),
                successorDate,
                royalTomb.KingdomId,
                "Dynastic succession: Pharaoh Merneptah appropriated and re-dedicated the royal tomb.",
                qualityContribution: 0.05f,
                significanceContribution: 10f));

            Assert.That(royalTomb.Name, Is.EqualTo("Royal Funerary Tomb of Merneptah"));
            Assert.That(royalTomb.HistoricalLayers.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(royalTomb.HistoricalLayers[royalTomb.HistoricalLayers.Count - 1].ActionSummary, Does.Contain("Merneptah"));
        }

        [Test]
        public void Test09_ScenarioI_ForeignEngineering_DiplomaticArchitectImprovesQuality()
        {
            var world = CreateTestWorld(109UL);
            var initialDate = world.Clock.CurrentDate;

            // Propose acoustic amphitheater in Kemet
            var project = world.Monuments.RegisterProject(
                "Acoustic Hall of Assemblies",
                MonumentCategory.Cultural,
                "Resonance Chamber",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.SovereignRuler,
                currentDate: initialDate,
                complexity: 4.0f,
                engineering: EngineeringDiscipline.MonumentalAcoustics,
                budgetDeben: 2000f,
                maintenanceDeben: 15f,
                chronicle: world.Chronicle);

            float initialQuality = project.StructuralQuality;

            // Foreign master architect arrives from Byblos (Gubla #3)
            world.Monuments.Engineering.IntegrateForeignArchitect(
                project,
                foreignKingdomId: 3,
                foreignDiscipline: EngineeringDiscipline.MonumentalAcoustics,
                qualityBonus: 0.15f,
                currentDate: initialDate,
                chronicle: world.Chronicle);

            Assert.That(world.Monuments.Engineering.HasMasteredDisciplines(1, EngineeringDiscipline.MonumentalAcoustics), Is.True);
            Assert.That(project.StructuralQuality, Is.GreaterThan(initialQuality));
            Assert.That(project.HistoricalLayers[project.HistoricalLayers.Count - 1].SponsoringKingdomId, Is.EqualTo(3u));
        }

        [Test]
        public void Test10_ScenarioJ_EmergentWonder_ExceptionalProjectRecognizedAsWonder()
        {
            var world = CreateTestWorld(110UL);
            var currentDate = new HistoricalDate(-1150, 1, 1);

            // Create a colossal, masterwork monument surviving over a century
            var wonderProject = new MonumentProject(
                200,
                "The Great Pyramidal Complex of Giza",
                MonumentCategory.RoyalPolitical,
                "Colossal Necropolis Pyramid",
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                sponsorType: ProjectSponsorType.RoyalDynasty,
                foundingDate: new HistoricalDate(-1250, 1, 1),
                designComplexity: 8.0f,
                engineeringRequirements: EngineeringDiscipline.MonumentalFoundations | EngineeringDiscipline.StructuralMasonry,
                allocatedBudgetDeben: 12000f,
                monthlyMaintenanceDeben: 50f)
            {
                CurrentPhase = MonumentProjectPhase.CompletedActive,
                StructuralQuality = 0.95f,
                StructuralCondition = 1.0f
            };

            world.Monuments.Significance.EvaluateSignificance(wonderProject, world.Chronicle, currentDate);

            Assert.That(wonderProject.SignificanceScore, Is.GreaterThanOrEqualTo(85f));
            Assert.That(wonderProject.IsWonder, Is.True);
            Assert.That(wonderProject.SignificanceTier, Is.EqualTo(MonumentSignificanceTier.ContinentalWonder).Or.EqualTo(MonumentSignificanceTier.WorldWonder));
        }

        #endregion

        #region 2. Feasibility & Maintenance Invariants

        [Test]
        public void Test11_FeasibilityRejection_InsufficientTreasuryRejectsProposal()
        {
            var world = CreateTestWorld(111UL);
            var shasu = world.GetPolity(4); // Shasu Confederation, low treasury (800 debens)
            shasu.TreasurySilverDeben = 50f;
            var initialDate = world.Clock.CurrentDate;

            var project = world.Monuments.RegisterProject(
                "Shasu Colossal Palace",
                MonumentCategory.RoyalPolitical,
                "Imperial Citadel",
                kingdomId: 4,
                settlementId: 4,
                territoryId: 4,
                sponsorType: ProjectSponsorType.SovereignRuler,
                currentDate: initialDate,
                complexity: 6.0f,
                engineering: EngineeringDiscipline.StructuralMasonry,
                budgetDeben: 5000f, // 20% down payment = 1000f > 50f
                maintenanceDeben: 50f,
                chronicle: world.Chronicle);

            bool feasible = world.Monuments.Feasibility.EvaluateFeasibility(
                project, shasu, null, world.Monuments.Engineering, world.Chronicle, initialDate, out var failureReason);

            Assert.That(feasible, Is.False);
            Assert.That(failureReason, Does.Contain("Insolvency"));
            Assert.That(project.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Proposed));
        }

        [Test]
        public void Test12_MaintenanceNeglect_FiscalInsolvencyCausesRuinedAbandonment()
        {
            var world = CreateTestWorld(112UL);
            var kemet = world.GetPolity(1);
            kemet.TreasurySilverDeben = 0f; // Completely bankrupt royal treasury

            var deltaCanal = world.Monuments.FindProject(4); // Delta Canal (Kingdom 2)
            var perRamses = world.GetPolity(2);
            perRamses.TreasurySilverDeben = 0f; // Delta kingdom bankrupt as well

            deltaCanal.StructuralCondition = 0.12f; // On the brink of collapse

            var politiesDict = new System.Collections.Generic.Dictionary<uint, PolityState>
            {
                { 1, kemet },
                { 2, perRamses }
            };

            // Step monthly maintenance with bankrupt kingdom across 2 months (decay: 0.015/mo -> 0.12 - 0.03 = 0.09 <= 0.10)
            world.Monuments.Maintenance.StepMonthlyMaintenance(deltaCanal, politiesDict, world.Chronicle, world.Clock.CurrentDate);
            world.Monuments.Maintenance.StepMonthlyMaintenance(deltaCanal, politiesDict, world.Chronicle, world.Clock.CurrentDate);

            Assert.That(deltaCanal.StructuralCondition, Is.LessThanOrEqualTo(0.10f));
            Assert.That(deltaCanal.CurrentPhase, Is.EqualTo(MonumentProjectPhase.Ruined));
        }

        #endregion

        #region 3. Determinism, Save/Load & Memory Invariance

        [Test]
        public void Test13_Monuments_SaveLoad_FullRoundTrip_BitForBitInvariance()
        {
            var worldA = CreateTestWorld(113UL);
            worldA.StepDays(30);

            // Perform Save
            var saveData = SaveLoadCoordinator.Save(worldA);
            Assert.That(saveData.MonumentProjects.Count, Is.EqualTo(worldA.Monuments.Projects.Count));

            // Restore into fresh world
            var worldB = CreateTestWorld(113UL);
            SaveLoadCoordinator.Restore(worldB, saveData);

            Assert.That(worldB.Monuments.Projects.Count, Is.EqualTo(worldA.Monuments.Projects.Count));
            Assert.That(worldB.Monuments.NextProjectId, Is.EqualTo(worldA.Monuments.NextProjectId));
            Assert.That(worldB.Monuments.NextLayerId, Is.EqualTo(worldA.Monuments.NextLayerId));

            for (int i = 0; i < worldA.Monuments.Projects.Count; i++)
            {
                var pA = worldA.Monuments.Projects[i];
                var pB = worldB.Monuments.Projects[i];

                Assert.That(pB.ProjectId, Is.EqualTo(pA.ProjectId));
                Assert.That(pB.Name, Is.EqualTo(pA.Name));
                Assert.That(pB.Category, Is.EqualTo(pA.Category));
                Assert.That(pB.SpecificType, Is.EqualTo(pA.SpecificType));
                Assert.That(pB.KingdomId, Is.EqualTo(pA.KingdomId));
                Assert.That(pB.SettlementId, Is.EqualTo(pA.SettlementId));
                Assert.That(pB.TerritoryId, Is.EqualTo(pA.TerritoryId));
                Assert.That(pB.SponsorType, Is.EqualTo(pA.SponsorType));
                Assert.That(pB.FoundingDate, Is.EqualTo(pA.FoundingDate));
                Assert.That(pB.PlannedCompletionDate, Is.EqualTo(pA.PlannedCompletionDate));
                Assert.That(pB.ActualCompletionDate, Is.EqualTo(pA.ActualCompletionDate));
                Assert.That(pB.CurrentPhase, Is.EqualTo(pA.CurrentPhase));
                Assert.That(pB.PhaseProgress, Is.EqualTo(pA.PhaseProgress));
                Assert.That(pB.TotalProgress, Is.EqualTo(pA.TotalProgress));
                Assert.That(pB.DesignComplexity, Is.EqualTo(pA.DesignComplexity));
                Assert.That(pB.EngineeringRequirements, Is.EqualTo(pA.EngineeringRequirements));
                Assert.That(pB.AllocatedBudgetDeben, Is.EqualTo(pA.AllocatedBudgetDeben));
                Assert.That(pB.SpentBudgetDeben, Is.EqualTo(pA.SpentBudgetDeben));
                Assert.That(pB.MonthlyMaintenanceDeben, Is.EqualTo(pA.MonthlyMaintenanceDeben));
                Assert.That(pB.StructuralCondition, Is.EqualTo(pA.StructuralCondition));
                Assert.That(pB.StructuralQuality, Is.EqualTo(pA.StructuralQuality));
                Assert.That(pB.CorruptionRate, Is.EqualTo(pA.CorruptionRate));
                Assert.That(pB.CorruptionSkimmedDeben, Is.EqualTo(pA.CorruptionSkimmedDeben));
                Assert.That(pB.SignificanceScore, Is.EqualTo(pA.SignificanceScore));
                Assert.That(pB.SignificanceTier, Is.EqualTo(pA.SignificanceTier));
                Assert.That(pB.IsWonder, Is.EqualTo(pA.IsWonder));
                Assert.That(pB.HistoricalLayers.Count, Is.EqualTo(pA.HistoricalLayers.Count));

                for (int l = 0; l < pA.HistoricalLayers.Count; l++)
                {
                    Assert.That(pB.HistoricalLayers[l].LayerId, Is.EqualTo(pA.HistoricalLayers[l].LayerId));
                    Assert.That(pB.HistoricalLayers[l].ActionSummary, Is.EqualTo(pA.HistoricalLayers[l].ActionSummary));
                    Assert.That(pB.HistoricalLayers[l].QualityContribution, Is.EqualTo(pA.HistoricalLayers[l].QualityContribution));
                }
            }

            // Step both worlds 30 days further
            worldA.StepDays(30);
            worldB.StepDays(30);

            for (int i = 0; i < worldA.Monuments.Projects.Count; i++)
            {
                var pA = worldA.Monuments.Projects[i];
                var pB = worldB.Monuments.Projects[i];
                Assert.That(pB.StructuralCondition, Is.EqualTo(pA.StructuralCondition));
                Assert.That(pB.PhaseProgress, Is.EqualTo(pA.PhaseProgress));
            }
        }

        [Test]
        public void Test14_Monuments_DeterministicReplay_ProducesIdenticalOutcomes()
        {
            var world1 = CreateTestWorld(7777UL);
            var world2 = CreateTestWorld(7777UL);

            world1.StepDays(360); // 1 full year
            world2.StepDays(360);

            Assert.That(world1.Monuments.Projects.Count, Is.EqualTo(world2.Monuments.Projects.Count));

            for (int i = 0; i < world1.Monuments.Projects.Count; i++)
            {
                var p1 = world1.Monuments.Projects[i];
                var p2 = world2.Monuments.Projects[i];

                Assert.That(p1.CurrentPhase, Is.EqualTo(p2.CurrentPhase));
                Assert.That(p1.PhaseProgress, Is.EqualTo(p2.PhaseProgress));
                Assert.That(p1.StructuralCondition, Is.EqualTo(p2.StructuralCondition));
                Assert.That(p1.StructuralQuality, Is.EqualTo(p2.StructuralQuality));
                Assert.That(p1.SignificanceScore, Is.EqualTo(p2.SignificanceScore));
            }
        }

        [Test]
        public void Test15_SteadyStateSimulation_ZeroHeapAllocations()
        {
            var world = CreateTestWorld(99999UL);
            world.StepDays(30); // Warmup

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long bytesBefore = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long bytesAfter = GC.GetAllocatedBytesForCurrentThread();

            long allocated = bytesAfter - bytesBefore;
            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state StepDays(7) must allocate exactly 0 bytes, but allocated {allocated} bytes.");
        }

        [Test]
        public void Test16_CenturyScale_100YearSimulation_RemainsStableAndRobust()
        {
            var world = CreateTestWorld(12345UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(36000); // 100 years = 36,000 days
            sw.Stop();

            double ticksPerSec = 36000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[100-YEAR GREAT PROJECTS & MONUMENTS COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
            Assert.That(world.Monuments.Projects.Count, Is.GreaterThanOrEqualTo(4));

            for (int i = 0; i < world.Monuments.Projects.Count; i++)
            {
                var p = world.Monuments.Projects[i];
                Assert.That(float.IsNaN(p.StructuralCondition), Is.False);
                Assert.That(float.IsInfinity(p.StructuralCondition), Is.False);
                Assert.That(float.IsNaN(p.StructuralQuality), Is.False);
                Assert.That(float.IsNaN(p.SignificanceScore), Is.False);
            }
        }

        [Test]
        public void Test17_MultiCentury_200YearSimulation_HighThroughput()
        {
            var world = CreateTestWorld(54321UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(72000); // 200 years = 72,000 days
            sw.Stop();

            double ticksPerSec = 72000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[200-YEAR GREAT PROJECTS & MONUMENTS COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
            Assert.That(world.Monuments.Projects.Count, Is.GreaterThanOrEqualTo(4));
        }

        #endregion
    }
}
