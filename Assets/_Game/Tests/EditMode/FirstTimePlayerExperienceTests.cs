using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Gameplay.Campaign;
using Game.Gameplay.Tutorial;
using Game.International.Labor;
using Game.Presentation.Selection;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class FirstTimePlayerExperienceTests
    {
        private TutorialProgressionSystem _tutorial;
        private SimulationWorld _world;

        [SetUp]
        public void SetUp()
        {
            _tutorial = new TutorialProgressionSystem();
            _world = new SimulationWorld(12345UL, new HistoricalDate(-1250, 1, 15));
            var polity = new PolityState(1, "Kemet", 15000f, 4800f, capitalId: 1);
            _world.AddPolity(polity);

            var s1 = new SettlementState(1, 1, 1, "Thebes", 1);
            s1.AddCohort(new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 30000));
            _world.AddSettlement(s1);
        }

        [Test]
        public void Test01_InitialState_IsAtStepOneWorldNavigation()
        {
            Assert.That(_tutorial.IsTutorialActive, Is.True);
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(0));
            Assert.That(_tutorial.CurrentStep, Is.Not.Null);
            Assert.That(_tutorial.CurrentStep.Title, Does.Contain("World Navigation"));
            Assert.That(_tutorial.CurrentStep.ActionHint, Does.Not.Empty);
            Assert.That(_tutorial.CurrentStep.CostAndConsequence, Does.Not.Empty);
            Assert.That(_tutorial.CurrentStep.WhyItMatters, Does.Not.Empty);
        }

        [Test]
        public void Test02_NotifyCameraMoved_AdvancesStep1()
        {
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(0));
            _tutorial.NotifyCameraMoved();
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(1));
            Assert.That(_tutorial.CurrentStep.Title, Does.Contain("Settlement Inspection"));
        }

        [Test]
        public void Test03_NotifySettlementSelected_AdvancesStep2()
        {
            _tutorial.NotifyCameraMoved(); // Step 0 -> 1
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(1));

            _tutorial.NotifySettlementSelected(1);
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(2));
            Assert.That(_tutorial.CurrentStep.Title, Does.Contain("Time & The River"));
        }

        [Test]
        public void Test04_NotifyTimeSpeedChanged_AdvancesStep3()
        {
            _tutorial.NotifyCameraMoved(); // 0 -> 1
            _tutorial.NotifySettlementSelected(1); // 1 -> 2
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(2));

            _tutorial.NotifyTimeSpeedChanged(isRunning: true);
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(3));
            Assert.That(_tutorial.CurrentStep.Title, Does.Contain("Agricultural Basins"));
        }

        [Test]
        public void Test05_NotifyLayerToggled_AdvancesStep4()
        {
            _tutorial.NotifyCameraMoved(); // 0 -> 1
            _tutorial.NotifySettlementSelected(1); // 1 -> 2
            _tutorial.NotifyTimeSpeedChanged(true); // 2 -> 3
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(3));

            _tutorial.NotifyLayerToggled("Agriculture");
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(4));
            Assert.That(_tutorial.CurrentStep.Title, Does.Contain("Canal"));
        }

        [Test]
        public void Test06_NotifyDecreeEnacted_AdvancesStep5()
        {
            _tutorial.NotifyCameraMoved(); // 0 -> 1
            _tutorial.NotifySettlementSelected(1); // 1 -> 2
            _tutorial.NotifyTimeSpeedChanged(true); // 2 -> 3
            _tutorial.NotifyLayerToggled("Agriculture"); // 3 -> 4
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(4));

            _tutorial.NotifyDecreeEnacted("CanalDredge");
            Assert.That(_tutorial.CurrentStepIndex, Is.EqualTo(5));
        }

        [Test]
        public void Test07_GlossaryCompleteness_AllRequiredHistoricalTermsDefined()
        {
            string[] requiredTerms = new[]
            {
                "Kemet",
                "Akhet",
                "Peret",
                "Shemu",
                "Deben",
                "Corvée",
                "Shaduf",
                "Tabun",
                "Malqaf",
                "Ma'at",
                "Fellah"
            };

            var allItems = _tutorial.GetAllGlossaryItems();
            Assert.That(allItems, Is.Not.Null);
            Assert.That(allItems.Length, Is.GreaterThanOrEqualTo(requiredTerms.Length));

            foreach (var term in requiredTerms)
            {
                var item = _tutorial.GetGlossaryDefinition(term);
                Assert.That(item, Is.Not.Null, $"Missing required glossary term: {term}");
                Assert.That(item.Term, Is.EqualTo(term));
                Assert.That(item.Pronunciation, Does.Not.Empty);
                Assert.That(item.Category, Does.Not.Empty);
                Assert.That(item.Definition, Does.Not.Empty);
                Assert.That(item.HistoricalSignificance, Does.Not.Empty);
            }
        }

        [Test]
        public void Test08_PriorityAssessment_CriticalWhenGrainRunwayLow()
        {
            // Low grain reserves (e.g. 400 tons for 30,000 people ~ <20 days runway)
            _world.Polities[0].GranaryGrainTons = 400f;
            var assessment = _tutorial.EvaluateCurrentPriorities(_world);

            Assert.That(assessment.ThreatLevel, Is.EqualTo(PriorityThreatLevel.Critical));
            Assert.That(assessment.Headline, Does.Contain("CRITICAL"));
            Assert.That(assessment.Recommendation, Does.Contain("Rationing"));
            Assert.That(assessment.DaysOfGrainRunway, Is.LessThan(60f));
        }

        [Test]
        public void Test09_PriorityAssessment_CautionWhenDredgingWindowClosing()
        {
            var lateAkhetWorld = new SimulationWorld(999UL, new HistoricalDate(-1250, 3, 25));
            var polity = new PolityState(1, "Kemet", 15000f, 8000f, capitalId: 1);
            lateAkhetWorld.AddPolity(polity);

            var s1 = new SettlementState(1, 1, 1, "Thebes", 1);
            s1.AddCohort(new DemographicCohort(1, 1, 1, 1, AgeBracket.Adult, ProfessionCategory.BasicAgriculturalLabor, SkillTier.TierII_Journeyman, headcount: 30000));
            lateAkhetWorld.AddSettlement(s1);

            var assessment = _tutorial.EvaluateCurrentPriorities(lateAkhetWorld);
            Assert.That(assessment.ThreatLevel, Is.EqualTo(PriorityThreatLevel.Caution));
            Assert.That(assessment.Headline, Does.Contain("Canal Dredging"));
            Assert.That(assessment.Recommendation, Does.Contain("Dredging"));
        }

        [Test]
        public void Test10_PriorityAssessment_StableWhenReservesAndTimingHealthy()
        {
            _world.Polities[0].GranaryGrainTons = 10000f;
            _world.Polities[0].Stability = 0.90f;

            var assessment = _tutorial.EvaluateCurrentPriorities(_world);
            Assert.That(assessment.ThreatLevel, Is.EqualTo(PriorityThreatLevel.Stable));
            Assert.That(assessment.Headline, Does.Contain("Prosperous"));
        }

        [Test]
        public void Test11_PriorityAssessment_ZeroManagedAllocationSteadyState()
        {
            // Warm up
            _tutorial.EvaluateCurrentPriorities(_world);

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 100; i++)
            {
                _tutorial.EvaluateCurrentPriorities(_world);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0), "EvaluateCurrentPriorities must strictly have 0 B steady-state heap allocations!");
        }

        [Test]
        public void Test12_TutorialViewController_Binding()
        {
            var go = new GameObject("TestPresentation");
            var uiObj = new GameObject("TestUI");
            var root = new CivilizationPresentationRoot();

            var ctrl = uiObj.AddComponent<TutorialViewController>();
            ctrl.Initialize(root);

            Assert.That(ctrl.IsVisible, Is.True);
            Assert.That(ctrl.Tutorial, Is.Not.Null);
            Assert.That(ctrl.TotalStepsCount, Is.EqualTo(20));

            UnityEngine.Object.DestroyImmediate(uiObj);
            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void Test13_FastOnboarding_StartsAtFarmlandDiscoveryStage()
        {
            Assert.That(_tutorial.FastStage, Is.EqualTo(FastOnboardingStage.FarmlandDiscovery));
            Assert.That(_tutorial.IsSandboxModeUnlocked, Is.False);
        }

        [Test]
        public void Test14_FastOnboarding_PlantCropOnParcel_TransitionsToConstructionDiscovery()
        {
            var p1 = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            _world.AddParcel(p1);

            bool success = _tutorial.PlantCropOnParcel(_world, 1, cropId: 1, laborAssigned: 450);

            Assert.That(success, Is.True);
            Assert.That(_world.Parcels[0].CurrentCropId, Is.EqualTo(1));
            Assert.That(_world.Parcels[0].GrowthStage, Is.EqualTo(CropGrowthStage.SeedSown));
            Assert.That(_tutorial.FastStage, Is.EqualTo(FastOnboardingStage.ConstructionDiscovery));
        }

        [Test]
        public void Test15_FastOnboarding_CommissionBuilding_TransitionsToPopulationAndEducation()
        {
            var p1 = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            _world.AddParcel(p1);
            _tutorial.PlantCropOnParcel(_world, 1, 1, 450);

            float initialTreasury = _world.Polities[0].TreasurySilverDeben;
            bool success = _tutorial.CommissionBuilding(_world, "Granary Expansion", 150f, 300);

            Assert.That(success, Is.True);
            Assert.That(_world.Polities[0].TreasurySilverDeben, Is.EqualTo(initialTreasury - 150f));
            Assert.That(_tutorial.FastStage, Is.EqualTo(FastOnboardingStage.PopulationAndEducation));
        }

        [Test]
        public void Test16_FastOnboarding_EstablishScribalSchool_TransitionsToGovernanceAndTrade()
        {
            var p1 = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            _world.AddParcel(p1);
            _tutorial.PlantCropOnParcel(_world, 1, 1, 450);
            _tutorial.CommissionBuilding(_world, "Granary Expansion", 150f, 300);

            float initialTreasury = _world.Polities[0].TreasurySilverDeben;
            bool success = _tutorial.EstablishScribalSchool(_world, 120f);

            Assert.That(success, Is.True);
            Assert.That(_world.Polities[0].TreasurySilverDeben, Is.EqualTo(initialTreasury - 120f));
            Assert.That(_tutorial.FastStage, Is.EqualTo(FastOnboardingStage.GovernanceAndTrade));
        }

        [Test]
        public void Test17_FastOnboarding_DispatchTradeCaravan_UnlocksSandboxFreePlay()
        {
            var p1 = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            _world.AddParcel(p1);
            _tutorial.PlantCropOnParcel(_world, 1, 1, 450);
            _tutorial.CommissionBuilding(_world, "Granary Expansion", 150f, 300);
            _tutorial.EstablishScribalSchool(_world, 120f);

            float initialGrain = _world.Polities[0].GranaryGrainTons;
            float initialSilver = _world.Polities[0].TreasurySilverDeben;

            bool success = _tutorial.DispatchTradeCaravan(_world, exportGrainTons: 100f, importCopperDeben: 350f);

            Assert.That(success, Is.True);
            Assert.That(_world.Polities[0].GranaryGrainTons, Is.EqualTo(initialGrain - 100f));
            Assert.That(_world.Polities[0].TreasurySilverDeben, Is.EqualTo(initialSilver + 350f));
            Assert.That(_tutorial.FastStage, Is.EqualTo(FastOnboardingStage.SandboxFreePlay));
            Assert.That(_tutorial.IsSandboxModeUnlocked, Is.True);
            Assert.That(_tutorial.IsTutorialActive, Is.False);
        }

        [Test]
        public void Test18_FastOnboarding_DirectUnlockSandboxMode_ImmediateFreePlay()
        {
            Assert.That(_tutorial.IsSandboxModeUnlocked, Is.False);
            _tutorial.UnlockSandboxMode();
            Assert.That(_tutorial.FastStage, Is.EqualTo(FastOnboardingStage.SandboxFreePlay));
            Assert.That(_tutorial.IsSandboxModeUnlocked, Is.True);
            Assert.That(_tutorial.IsTutorialActive, Is.False);
        }

        [Test]
        public void Test19_WorldInteractionController_SelectsFarmlandParcelSpatially()
        {
            var go = new GameObject("TestPresentation");
            var root = new CivilizationPresentationRoot();
            root.Initialize(_world, 42U);

            var parcel = FieldParcelState.CreateDefault(1, 1, 1, SoilType.AlluvialSilt);
            _world.AddParcel(parcel);

            var ctrl = go.AddComponent<WorldInteractionController>();
            ctrl.Initialize(root);

            ctrl.SelectAgriculturalParcelById(1);
            Assert.That(root.Selection.SelectedType, Is.EqualTo(SelectionEntityType.AgriculturalRegion));
            Assert.That(root.Selection.SelectedId, Is.EqualTo(1));

            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void Test20_WorldInteractionController_SelectsBuildingSiteSpatially()
        {
            var go = new GameObject("TestPresentation");
            var root = new CivilizationPresentationRoot();
            root.Initialize(_world, 42U);

            var ctrl = go.AddComponent<WorldInteractionController>();
            ctrl.Initialize(root);

            ctrl.SelectBuildingSite(1);
            Assert.That(root.Selection.SelectedType, Is.EqualTo(SelectionEntityType.MonumentProject));
            Assert.That(root.Selection.SelectedId, Is.EqualTo(1));

            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void Test21_CivilizationUIManager_StartupDoesNotShowFullModal()
        {
            var go = new GameObject("TestUI");
            var mgr = go.AddComponent<CivilizationUIManager>();

            Assert.That(mgr.ShowRulerBriefingModal, Is.False, "Player must NOT be trapped in a full-screen modal on startup!");

            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
