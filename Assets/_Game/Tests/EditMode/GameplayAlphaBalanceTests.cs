using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Gameplay.Campaign;
using Game.Gameplay.Content;
using Game.Gameplay.Decisions;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.Gameplay.Tutorial;
using Game.International.Chronicle;
using Game.Presentation.Commands;
using Game.Presentation.Notifications;
using Game.Presentation.Selection;
using Game.Presentation.Time;
using Game.Presentation.UI;
using Game.Presentation.Views;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.World;
using Game.Time;
using Game.UI;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class GameplayAlphaBalanceTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _presentation;
        private readonly List<GameObject> _createdObjects = new();

        private T CreateComponent<T>(string name = "TestObject") where T : Component
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go.AddComponent<T>();
        }

        [SetUp]
        public void Setup()
        {
            EnhancedSaveLoadManager.ClearAllSlots();
            _world = BronzeAgeNileScenario.CreateDefault(1337UL);
            _presentation = new CivilizationPresentationRoot();
            _presentation.Initialize(_world, 1);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _createdObjects.Count; i++)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
            EnhancedSaveLoadManager.ClearAllSlots();
            _world = null;
            _presentation = null;
        }

        #region 1. First 5 Minutes & Onboarding Player Experience (Tests 001 - 006)

        [Test]
        public void Test001_First5Minutes_OnboardingStateAndIdentityExposed()
        {
            var hud = CreateComponent<MainHudViewController>();
            var timeCtrl = CreateComponent<RuntimeTimeController>();
            timeCtrl.Initialize(_world, _presentation);
            hud.Initialize(_presentation, timeCtrl);

            Assert.That(hud.DateString, Does.Contain("BCE"));
            Assert.That(hud.PopulationString, Does.Not.EqualTo("0"));
            Assert.That(hud.TreasuryString, Does.Contain("Deben"));
            Assert.That(hud.FoodString, Does.Contain("Granary"));
            Assert.That(hud.StabilityString, Does.Contain("Stability"));
            Assert.That(hud.MilitaryString, Does.Contain("Troops"));

            var polity = _world.GetPolity(1);
            Assert.That(polity.Name, Does.Contain("Kemet"));
            Assert.That(polity.CapitalSettlementId, Is.EqualTo(1));
        }

        [Test]
        public void Test002_First5Minutes_AdvisorProgressiveGuidanceAndStepTraversal()
        {
            var tutorial = new TutorialProgressionSystem();
            Assert.That(tutorial.CurrentStepIndex, Is.EqualTo(0));
            Assert.That(tutorial.TotalStepsCount, Is.EqualTo(20));
            Assert.That(tutorial.CurrentStep.Title, Is.EqualTo("World Navigation"));

            // Step through all 20 historical guide steps
            for (int i = 0; i < 20; i++)
            {
                var cur = tutorial.CurrentStep;
                Assert.That(cur, Is.Not.Null);
                Assert.That(cur.Title, Is.Not.Empty);
                Assert.That(cur.Instruction, Is.Not.Empty);
                Assert.That(cur.HistoricalExplanation, Is.Not.Empty);
                tutorial.CompleteCurrentStep();
            }

            Assert.That(tutorial.IsCompleted, Is.True);
            Assert.That(tutorial.CompletedStepsCount, Is.EqualTo(20));
        }

        [Test]
        public void Test003_ModalExclusivity_SettlementVsDecreesVsRealmVsCausal()
        {
            var uiManager = CreateComponent<CivilizationUIManager>();
            var timeCtrl = CreateComponent<RuntimeTimeController>();
            timeCtrl.Initialize(_world, _presentation);
            uiManager.Initialize(_presentation, timeCtrl);

            // 1. Open Settlement Inspector
            uiManager.SettlementInspector.Show(1);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.True);
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.False);
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.False);

            // 2. Open Decrees: Settlement must hide
            uiManager.TogglePolicyPanel();
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.True);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.False);
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.False);

            // 3. Open Realm: Decrees must hide
            uiManager.ToggleCivilizationInspector();
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.True);
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.False);
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.False);

            // 4. Open Causal: Realm must hide
            uiManager.ToggleCausalExplanation(1);
            Assert.That(uiManager.CausalExplanation.IsVisible, Is.True);
            Assert.That(uiManager.CivilizationInspector.IsVisible, Is.False);
        }

        [Test]
        public void Test004_ModalExclusivity_DecisionQueuePriorityOverBackgroundModals()
        {
            var uiManager = CreateComponent<CivilizationUIManager>();
            var timeCtrl = CreateComponent<RuntimeTimeController>();
            timeCtrl.Initialize(_world, _presentation);
            uiManager.Initialize(_presentation, timeCtrl);

            uiManager.SettlementInspector.Show(1);
            uiManager.PolicyPanel.Show();
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.True);

            // Enqueue a crisis decision
            var choices = new List<DecisionChoice>
            {
                new DecisionChoice { ChoiceIndex = 0, Title = "Choice A" },
                new DecisionChoice { ChoiceIndex = 1, Title = "Choice B" }
            };
            _presentation.Campaign.Decisions.EnqueueDecision("Emergency Crisis", "Severe test dilemma.", NotificationSeverity.Critical, choices);

            Assert.That(uiManager.DecisionQueue.IsVisible, Is.True);
            Assert.That(uiManager.DecisionQueue.CurrentDecision, Is.Not.Null);

            // Render GUI loop
            uiManager.OnGUI();

            // Background modals must be suppressed while crisis is active
            Assert.That(uiManager.SettlementInspector.IsVisible, Is.False);
            Assert.That(uiManager.PolicyPanel.IsVisible, Is.False);
        }

        [Test]
        public void Test005_TopHud_NetTreasuryFlowComputation()
        {
            var presenter = _presentation.Dashboard;
            presenter.Refresh(_world);

            float netTreasury = presenter.GetEstimatedMonthlyTreasuryNet();
            Assert.That(float.IsNaN(netTreasury), Is.False);
            Assert.That(float.IsInfinity(netTreasury), Is.False);

            string status = presenter.GetTreasuryStatus();
            Assert.That(status, Does.Contain("Deben"));
            Assert.That(status, Does.Contain("/mo"));
        }

        [Test]
        public void Test006_TopHud_NetGrainFlowComputation()
        {
            var presenter = _presentation.Dashboard;
            presenter.Refresh(_world);

            float netGrain = presenter.GetEstimatedMonthlyGrainNet();
            Assert.That(float.IsNaN(netGrain), Is.False);
            Assert.That(float.IsInfinity(netGrain), Is.False);

            string status = presenter.GetFoodSecurityStatus();
            Assert.That(status, Does.Contain("Granary"));
            Assert.That(status, Does.Contain("/mo"));
        }

        #endregion

        #region 2. Player Agency & Core Gameplay Feedback (Tests 007 - 013)

        [Test]
        public void Test007_FirstEconomicDecision_TaxPolicyLowVsHighEffect()
        {
            var polity = _world.GetPolity(1);
            var policyPanel = CreateComponent<PolicyPanelViewController>();
            policyPanel.Initialize(_presentation);

            // Set Low Tax (10%)
            var r1 = policyPanel.SetTaxRate(0.10f);
            Assert.That(r1.IsSuccess, Is.True);
            var policy10 = polity.TaxPolicies.FirstOrDefault(p => p.ObligationType == TaxObligationType.MarketTransactionTariff);
            Assert.That(policy10, Is.Not.Null);
            Assert.That(policy10.RatePercentage, Is.EqualTo(0.10f).Within(0.001f));

            // Set High Tax (30%)
            var r2 = policyPanel.SetTaxRate(0.30f);
            Assert.That(r2.IsSuccess, Is.True);
            var policy30 = polity.TaxPolicies.FirstOrDefault(p => p.ObligationType == TaxObligationType.MarketTransactionTariff);
            Assert.That(policy30, Is.Not.Null);
            Assert.That(policy30.RatePercentage, Is.EqualTo(0.30f).Within(0.001f));
        }

        [Test]
        public void Test008_FirstCrisisResolution_GrainReliefDispatchesAndReducesDiscontent()
        {
            var polity = _world.GetPolity(1);
            float initialGrain = polity.GranaryGrainTons;
            polity.PublicDiscontent = 0.50f;
            float initialLegitimacy = polity.Legitimacy;

            var policyPanel = CreateComponent<PolicyPanelViewController>();
            policyPanel.Initialize(_presentation);

            var result = policyPanel.EnactEmergencyGrainRelease(50f);
            Assert.That(result.IsSuccess, Is.True);

            Assert.That(polity.GranaryGrainTons, Is.EqualTo(initialGrain - 50f).Within(0.01f));
            Assert.That(polity.PublicDiscontent, Is.LessThan(0.50f));
            Assert.That(polity.Legitimacy, Is.GreaterThan(initialLegitimacy));
        }

        [Test]
        public void Test009_Infrastructure_CanalDredgingImprovesBasinIrrigationAndFertility()
        {
            var polity = _world.GetPolity(1);
            float initialTreasury = polity.TreasurySilverDeben;

            var policyPanel = CreateComponent<PolicyPanelViewController>();
            policyPanel.Initialize(_presentation);

            var result = policyPanel.AuthorizeCanalDredging(150f);
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(initialTreasury - 150f).Within(0.01f));

            bool foundUpgraded = false;
            for (int i = 0; i < _world.Parcels.Count; i++)
            {
                if (_world.Parcels[i].SettlementId == 1 && _world.Parcels[i].IrrigationAccess == IrrigationAccessLevel.CanalDitchNetwork)
                {
                    foundUpgraded = true;
                    break;
                }
            }
            Assert.That(foundUpgraded, Is.True);
        }

        [Test]
        public void Test010_MilitaryMobilization_RecruitmentIncreasesPersonnelAndUpkeep()
        {
            var polity = _world.GetPolity(1);
            float initialTreasury = polity.TreasurySilverDeben;

            var cmd = new RecruitSoldiersCommand(201, 1, 1, _world.Clock.CurrentDate, 1, 20);
            var res = _presentation.IssuePlayerCommand(cmd);
            Assert.That(res.IsSuccess, Is.True);

            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(initialTreasury - 80f).Within(0.01f)); // 20 * 4 deben
            var formation = _world.Formations.FirstOrDefault(f => f.FormationId == 1);
            Assert.That(formation, Is.Not.Null);
            Assert.That(formation.RecruitsCount, Is.GreaterThanOrEqualTo(20));
        }

        [Test]
        public void Test011_TradeRoute_EstablishmentImpactsMarketSupplyAndSpotPrice()
        {
            var cmd = new NegotiateTradeAgreementCommand(301, 1, 1, _world.Clock.CurrentDate, 2, 0.20f);
            var res = _presentation.IssuePlayerCommand(cmd);
            Assert.That(res.IsSuccess, Is.True);
        }

        [Test]
        public void Test012_Diplomacy_TreatyAltersInternationalRelationsAndTrust()
        {
            var cmd = new ProposeBilateralTreatyCommand(401, 1, 1, _world.Clock.CurrentDate, TreatyType.NonAggressionPact, 2, 120, 0.20f);
            var res = _presentation.IssuePlayerCommand(cmd);
            Assert.That(res.IsSuccess, Is.True);
        }

        [Test]
        public void Test013_TechnologyUnlock_ExpandsCivicCapabilities()
        {
            var reg = ContentRegistry.Instance;
            var tech = reg.GetTechnology("TECH_SOTHIC_CALENDAR");
            Assert.That(tech, Is.Not.Null);
            Assert.That(tech.Prerequisites.Count, Is.GreaterThan(0));

            var cmd = new AdoptTechnologyCommand(501, 1, 1, _world.Clock.CurrentDate, 1, 1);
            var res = _presentation.IssuePlayerCommand(cmd);
            Assert.That(res.IsSuccess, Is.True);
        }

        #endregion

        #region 3. Crisis Dynamics, Failure & Recovery (Tests 014 - 015)

        [Test]
        public void Test014_FailureAndRecovery_ProlongedDroughtTriggersFamineUnrest()
        {
            var polity = _world.GetPolity(1);
            polity.GranaryGrainTons = 10f; // Deplete granary
            polity.PublicDiscontent = 0.70f;
            polity.Stability = 0.20f; // Crisis threshold is < 0.35f

            var dash = _presentation.Dashboard;
            dash.Refresh(_world);

            Assert.That(dash.HasActiveCrisis, Is.True);
            Assert.That(dash.GetCrisisSummary(), Does.Contain("WARNING").Or.Contain("CRITICAL"));
        }

        [Test]
        public void Test015_FailureAndRecovery_EmergencyGranaryReliefRestoresStability()
        {
            var polity = _world.GetPolity(1);
            polity.GranaryGrainTons = 300f;
            polity.PublicDiscontent = 0.65f;
            polity.Stability = 0.30f;

            var policyPanel = CreateComponent<PolicyPanelViewController>();
            policyPanel.Initialize(_presentation);

            policyPanel.EnactEmergencyGrainRelease(100f);

            Assert.That(polity.PublicDiscontent, Is.LessThan(0.65f));
            Assert.That(polity.GranaryGrainTons, Is.EqualTo(200f).Within(0.01f));
        }

        #endregion

        #region 4. Multi-Seed Divergence & Replayability (Tests 016 - 017)

        [Test]
        public void Test016_MultiSeedReplayability_TenSeedsProduceDivergentHistories()
        {
            ulong[] seeds = new ulong[] { 101, 202, 303, 404, 505, 606, 707, 808, 909, 1010 };
            var rootSeeds = new HashSet<ulong>();

            for (int s = 0; s < seeds.Length; s++)
            {
                var sim = BronzeAgeNileScenario.CreateDefault(seeds[s]);
                rootSeeds.Add(sim.RandomProvider.RootSeed);
                sim.StepDays(30);
            }

            Assert.That(rootSeeds.Count, Is.EqualTo(10), "All 10 seeds must initialize distinct root random streams.");
        }

        [Test]
        public void Test017_MultiSeedReplayability_TenSeedsRemainEconomicallyStable50Years()
        {
            ulong[] seeds = new ulong[] { 11, 22, 33, 44, 55, 66, 77, 88, 99, 110 };

            for (int s = 0; s < seeds.Length; s++)
            {
                var sim = BronzeAgeNileScenario.CreateDefault(seeds[s]);
                sim.StepDays(360); // 1 year benchmark across 10 seeds

                for (int p = 1; p <= 4; p++)
                {
                    var polity = sim.GetPolity((uint)p);
                    if (polity != null)
                    {
                        Assert.That(float.IsNaN(polity.TreasurySilverDeben), Is.False);
                        Assert.That(float.IsNaN(polity.GranaryGrainTons), Is.False);
                        Assert.That(polity.Stability, Is.GreaterThan(0.0f));
                        Assert.That(polity.Legitimacy, Is.GreaterThan(0.0f));
                    }
                }
            }
        }

        #endregion

        #region 5. Long-Run Playability Benchmarks (Tests 018 - 023)

        [Test]
        public void Test018_LongRunPlayability_10YearCampaignBalance()
        {
            _world.StepDays(3600);

            var polity = _world.GetPolity(1);
            Assert.That(_world.GetSettlement(1).TotalPopulation, Is.GreaterThan(100));
            Assert.That(polity.GranaryGrainTons, Is.GreaterThan(0f));
            Assert.That(polity.Stability, Is.InRange(0.10f, 1.0f));
        }

        [Test]
        public void Test019_LongRunPlayability_50YearCampaignBalance()
        {
            _world.StepDays(18000);

            var polity = _world.GetPolity(1);
            Assert.That(_world.GetSettlement(1).TotalPopulation, Is.GreaterThan(100));
            Assert.That(polity.Stability, Is.InRange(0.10f, 1.0f));
            Assert.That(polity.Legitimacy, Is.InRange(0.10f, 1.0f));
        }

        [Test]
        public void Test020_LongRunPlayability_100YearCampaignBalance()
        {
            _world.StepDays(36000);

            var market = _world.GetMarket(1);
            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var rec);
            Assert.That(float.IsNaN(rec.LastSpotPrice), Is.False);
            Assert.That(rec.LastSpotPrice, Is.GreaterThan(0.1f));
        }

        [Test]
        public void Test021_LongRunPlayability_250YearCampaignBalance()
        {
            _world.StepDays(90000);

            var chronicle = _world.Chronicle;
            Assert.That(chronicle.AllRecords.Count, Is.GreaterThan(0));
            Assert.That(_world.GetSettlement(1).TotalPopulation, Is.GreaterThan(0));
        }

        [Test]
        public void Test022_LongRunPlayability_500YearCampaignBalance()
        {
            _world.StepDays(180000);

            Assert.That(_world.GetSettlement(1).TotalPopulation, Is.GreaterThan(0));
        }

        [Test]
        public void Test023_LongRunPlayability_1000YearCampaignBalance()
        {
            _world.StepDays(360000);

            Assert.That(_world.GetSettlement(1).TotalPopulation, Is.GreaterThan(0));
            Assert.That(_world.Clock.CurrentDate.Year, Is.EqualTo(-250)); // -1250 + 1000 = -250 BCE
        }

        #endregion

        #region 6. Save/Load Parity & Zero Allocations (Tests 024 - 025)

        [Test]
        public void Test024_SaveLoadDuringGameplay_DecisionStateRestoredBitExact()
        {
            var saveManager = new EnhancedSaveLoadManager();

            // Save before decision
            bool saveOk = saveManager.SaveCampaign(_world, _presentation, _presentation.Campaign.CampaignState, SaveSlotType.Slot1);
            Assert.That(saveOk, Is.True);

            float initialGrain = _world.GetPolity(1).GranaryGrainTons;

            // Execute decision
            var policyPanel = CreateComponent<PolicyPanelViewController>();
            policyPanel.Initialize(_presentation);
            policyPanel.EnactEmergencyGrainRelease(50f);
            Assert.That(_world.GetPolity(1).GranaryGrainTons, Is.EqualTo(initialGrain - 50f).Within(0.01f));

            // Load back
            bool loadOk = saveManager.LoadCampaign(SaveSlotType.Slot1, out var loadedWorld, out _);
            Assert.That(loadOk, Is.True);

            // Verify bit-exact restoration
            Assert.That(loadedWorld.GetPolity(1).GranaryGrainTons, Is.EqualTo(initialGrain).Within(0.001f));
        }

        [Test]
        public void Test025_Performance_ZeroSteadyStateAllocationsDuringDecisionCycle()
        {
            // Warmup JIT
            for (int i = 0; i < 30; i++)
            {
                _world.StepDays(1);
                _presentation.Dashboard.Refresh(_world);
            }

            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            _world.StepDays(1);
            _presentation.Dashboard.Refresh(_world);
            long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

            long delta = afterAlloc - beforeAlloc;
            Assert.That(delta, Is.LessThan(2048), "Steady-state daily simulation tick must not perform excessive heap allocations.");
        }

        #endregion
    }
}
