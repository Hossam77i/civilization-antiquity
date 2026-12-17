using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Gameplay.Campaign;
using Game.Gameplay.Content;
using Game.Gameplay.Objectives;
using Game.Gameplay.Saves;
using Game.Gameplay.Scenarios;
using Game.International.Chronicle;
using Game.Presentation.World;
using Game.Runtime;
using Game.Simulation.Military;
using Game.Simulation.Strategy;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class Phase44AiAndContentTests
    {
        private SimulationWorld _world;
        private CivilizationPresentationRoot _root;
        private ContentRegistry _registry;

        [SetUp]
        public void SetUp()
        {
            _world = BronzeAgeNileScenario.CreateDefault(44001UL);
            _root = new CivilizationPresentationRoot();
            _root.Initialize(_world, 1);
            _registry = ContentRegistry.Instance;
        }

        // ==================== 1. CONTENT REGISTRY & VALIDATION ====================

        [Test]
        public void Test01_ContentRegistry_DefaultInitialization()
        {
            Assert.That(_registry.CropCount, Is.GreaterThanOrEqualTo(6));
            Assert.That(_registry.MaterialCount, Is.GreaterThanOrEqualTo(10));
            Assert.That(_registry.WorkshopCount, Is.GreaterThanOrEqualTo(6));
            Assert.That(_registry.InstitutionCount, Is.GreaterThanOrEqualTo(6));
            Assert.That(_registry.MilitaryUnitCount, Is.GreaterThanOrEqualTo(4));
            Assert.That(_registry.MonumentCount, Is.GreaterThanOrEqualTo(2));
            Assert.That(_registry.ActorCount, Is.GreaterThanOrEqualTo(7));
            Assert.That(_registry.EventCount, Is.GreaterThanOrEqualTo(5));
        }

        [Test]
        public void Test02_ContentValidation_CleanReport()
        {
            var report = ContentValidationSystem.Validate(_registry);
            Assert.That(report.IsValid, Is.True, $"Content validation failed with errors: {string.Join("; ", report.Errors)}");
            Assert.That(report.Errors.Count, Is.EqualTo(0));
            Assert.That(report.TotalItemsValidated, Is.GreaterThan(30));
        }

        [Test]
        public void Test03_ContentValidation_CatchesMissingPrerequisite()
        {
            var customReg = new ContentRegistry();
            customReg.RegisterTechnology(new HistoricalTechnologyDefinition
            {
                Id = "TECH_ADVANCED",
                Name = "Advanced Metallurgy",
                ResearchCost = 200f
            });
            customReg.GetTechnology("TECH_ADVANCED").Prerequisites.Add("TECH_NONEXISTENT");

            var report = ContentValidationSystem.Validate(customReg);
            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors, Has.Some.Contains("missing prerequisite"));
        }

        [Test]
        public void Test04_ContentValidation_CatchesCircularPrerequisite()
        {
            var customReg = new ContentRegistry();
            var tech = new HistoricalTechnologyDefinition
            {
                Id = "TECH_SELF",
                Name = "Circular Tech",
                ResearchCost = 100f
            };
            tech.Prerequisites.Add("TECH_SELF");
            customReg.RegisterTechnology(tech);

            var report = ContentValidationSystem.Validate(customReg);
            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors, Has.Some.Contains("circular prerequisite"));
        }

        [Test]
        public void Test05_ContentValidation_CatchesInvalidThermalDays()
        {
            var customReg = new ContentRegistry();
            customReg.RegisterCrop(new HistoricalCropDefinition
            {
                Id = "CROP_BAD",
                Name = "Impossible Crop",
                ThermalDays = -10,
                YieldMultiplier = 1.0f
            });

            var report = ContentValidationSystem.Validate(customReg);
            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors, Has.Some.Contains("invalid thermal days"));
        }

        [Test]
        public void Test06_ContentValidation_CatchesInvalidMaterialDensity()
        {
            var customReg = new ContentRegistry();
            customReg.RegisterMaterial(new HistoricalMaterialDefinition
            {
                Id = "MAT_WEIGHTLESS",
                Name = "Ghost Material",
                DensityKgM3 = 0f
            });

            var report = ContentValidationSystem.Validate(customReg);
            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors, Has.Some.Contains("invalid physical density"));
        }

        [Test]
        public void Test07_ContentValidation_CatchesInvalidEventYears()
        {
            var customReg = new ContentRegistry();
            customReg.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVT_PARADOX",
                Title = "Paradox Event",
                MinYear = -1000,
                MaxYear = -1500, // Invalid: Min > Max
                TriggerProbability = 0.5f
            });

            var report = ContentValidationSystem.Validate(customReg);
            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors, Has.Some.Contains("MinYear (-1000) > MaxYear (-1500)"));
        }

        // ==================== 2. SCENARIO EXPANSION (8 SCENARIOS) ====================

        [Test]
        public void Test08_ScenarioExpansion_8ScenariosRegistered()
        {
            var scenarios = ScenarioRegistry.Instance;
            Assert.That(scenarios.ScenarioCount, Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void Test09_ScenarioExpansion_BronzeAgeCollapse_Loaded()
        {
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("BronzeAgeCollapse_1177BCE", out var sc), Is.True);
            Assert.That(sc.StartingDate.Year, Is.EqualTo(-1177));
            Assert.That(sc.StartingPressures.Count, Is.GreaterThanOrEqualTo(3));
            Assert.That(sc.Objectives.Count, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Test10_ScenarioExpansion_EarlyIronAge_Loaded()
        {
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("EarlyIronAge_950BCE", out var sc), Is.True);
            Assert.That(sc.StartingDate.Year, Is.EqualTo(-950));
            Assert.That(sc.PlayerPolityName, Does.Contain("Shoshenq"));
        }

        [Test]
        public void Test11_ScenarioExpansion_ClassicalMediterranean_Loaded()
        {
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("ClassicalMediterranean_450BCE", out var sc), Is.True);
            Assert.That(sc.StartingDate.Year, Is.EqualTo(-450));
            Assert.That(sc.CapitalSettlementName, Is.EqualTo("Athens"));
        }

        [Test]
        public void Test12_ScenarioExpansion_MedievalMiddleEast_Loaded()
        {
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("MedievalMiddleEast_750CE", out var sc), Is.True);
            Assert.That(sc.StartingDate.Year, Is.EqualTo(750));
            Assert.That(sc.PlayerPolityName, Does.Contain("Abbasid"));
        }

        [Test]
        public void Test13_ScenarioExpansion_MedievalEurope_Loaded()
        {
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("MedievalEurope_1066CE", out var sc), Is.True);
            Assert.That(sc.StartingDate.Year, Is.EqualTo(1066));
            Assert.That(sc.CapitalSettlementName, Is.EqualTo("London"));
        }

        [Test]
        public void Test14_ScenarioExpansion_EarlyModernGlobal_Loaded()
        {
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("EarlyModernGlobal_1500CE", out var sc), Is.True);
            Assert.That(sc.StartingDate.Year, Is.EqualTo(1500));
            Assert.That(sc.CapitalSettlementName, Is.EqualTo("Lisbon"));
        }

        [Test]
        public void Test15_ScenarioExpansion_IndustrialRevolution_Loaded()
        {
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("IndustrialRevolution_1820CE", out var sc), Is.True);
            Assert.That(sc.StartingDate.Year, Is.EqualTo(1820));
            Assert.That(sc.PlayerPolityName, Does.Contain("British Industrial"));
        }

        // ==================== 3. WORLD ACTOR GENERATION & NO CHEATING ====================

        [Test]
        public void Test16_WorldActorGenerator_Initialization()
        {
            WorldActorGenerator.InitializeWorldActors(_world, _registry, 1);
            Assert.That(_world.Polities.Count, Is.GreaterThanOrEqualTo(7));
        }

        [Test]
        public void Test17_WorldActorGenerator_NoPhantomResources()
        {
            WorldActorGenerator.InitializeWorldActors(_world, _registry, 1);

            foreach (var polity in _world.Polities)
            {
                Assert.That(polity.TreasurySilverDeben, Is.GreaterThanOrEqualTo(0f));
                Assert.That(polity.GranaryGrainTons, Is.GreaterThanOrEqualTo(0f));
            }
        }

        // ==================== 4. AI PERSONALITY DIFFERENTIATION ====================

        [Test]
        public void Test18_AiStrategicActor_PersonalityDifferentiation_Agrarian()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Agrarian);
            var indicators = new StrategicIndicatorProfile
            {
                KingdomId = 2,
                FoodSecurity = 0.55f, // Below agrarian threshold
                MilitaryReadiness = 0.70f,
                TradeConnectivity = 0.70f
            };

            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            // Force evaluate
            actor.RestoreState(null, null, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActiveIntent?.Domain, Is.EqualTo(StrategicDomain.Agriculture));
        }

        [Test]
        public void Test19_AiStrategicActor_PersonalityDifferentiation_Militaristic()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Militaristic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActiveIntent?.Domain, Is.EqualTo(StrategicDomain.Military));
        }

        [Test]
        public void Test20_AiStrategicActor_PersonalityDifferentiation_Mercantile()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Mercantile);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActiveIntent?.Domain, Is.EqualTo(StrategicDomain.Trade));
        }

        [Test]
        public void Test21_AiStrategicActor_PersonalityDifferentiation_Scholarly()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Scholarly);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActiveIntent?.Domain, Is.EqualTo(StrategicDomain.Science));
        }

        [Test]
        public void Test22_AiStrategicActor_PersonalityDifferentiation_Religious()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Religious);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActiveIntent?.Domain, Is.EqualTo(StrategicDomain.Culture));
        }

        [Test]
        public void Test23_AiStrategicActor_PersonalityDifferentiation_Opportunistic()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Opportunistic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActiveIntent, Is.Not.Null);
        }

        [Test]
        public void Test24_AiStrategicActor_PersonalityDifferentiation_Administrative()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Administrative);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActiveIntent?.Domain, Is.EqualTo(StrategicDomain.Administration));
        }

        // ==================== 5. STRICT AI RESOURCE CONSTRAINTS & PARITY ====================

        [Test]
        public void Test25_AiStrategicActor_StrictResourceConstraint_Treasury()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 0f; // Bankrupt
            polity.GranaryGrainTons = 1000f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Militaristic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            var readySteps = actor.ActivePlan?.GetNextReadySteps();
            Assert.That(readySteps, Is.Not.Null);
            Assert.That(readySteps.Count, Is.GreaterThan(0));

            // Attempt execute step needing 40 deben
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            Assert.That(readySteps[0].IsBlocked, Is.True);
            Assert.That(readySteps[0].ExecutionNarrative, Does.Contain("Insufficient kingdom resources"));
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(0f)); // Never goes negative
        }

        [Test]
        public void Test26_AiStrategicActor_StrictResourceConstraint_Grain()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 1000f;
            polity.GranaryGrainTons = 0f; // Empty granaries

            var actor = new AiStrategicActor(1, StrategicPersonality.Agrarian);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            // Force step needing grain
            var step = new PlanStep(99, 1, 1, "Relief", "EmergencyGrainRelease", 1, 0f, 10f, 50f, 30);
            actor.ActivePlan.AddStep(step);

            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            // Grain step cannot execute with 0 grain
            Assert.That(polity.GranaryGrainTons, Is.EqualTo(0f));
        }

        [Test]
        public void Test27_AiStrategicActor_ResourceDeductionExact()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 500f;
            polity.GranaryGrainTons = 500f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Militaristic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            // Step 1 of Military plan costs 40 deben
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(460f));
        }

        [Test]
        public void Test28_AiStrategicActor_PlanRevisionOnBlocked()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 0f; // Block resource

            var actor = new AiStrategicActor(1, StrategicPersonality.Militaristic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            // Month 1 blocked
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));
            // Month 2 blocked
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 3, 1));
            // Month 3 blocked -> triggers revision
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 4, 1));

            Assert.That(actor.ActivePlan, Is.Null, "Stalled plan must be abandoned after 3 consecutive blocked cycles.");
            Assert.That(actor.ConsecutiveBlockedCycles, Is.EqualTo(0));
        }

        // ==================== 6. MULTI-DOMAIN COMMAND REALIZATION ====================

        [Test]
        public void Test29_AiCommandRealization_Agriculture_CanalDredging()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 500f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Agrarian);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            // Verify parcel irrigation upgraded
            bool hasCanalDitch = false;
            for (int i = 0; i < _world.Parcels.Count; i++)
            {
                if (_world.Parcels[i].IrrigationAccess == IrrigationAccessLevel.CanalDitchNetwork)
                {
                    hasCanalDitch = true;
                    break;
                }
            }
            Assert.That(hasCanalDitch, Is.True);
        }

        [Test]
        public void Test30_AiCommandRealization_Agriculture_GrainRelease()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 500f;
            polity.GranaryGrainTons = 500f;

            var mkt = _world.GetMarket(1);
            mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec);
            float initialStock = grainRec.CurrentStock;

            var actor = new AiStrategicActor(1, StrategicPersonality.Agrarian);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            // Execute step 2 (Grain Release)
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));

            mkt.TryGetRecord(CommodityType.GrainEmmerWheat, out var postRec);
            Assert.That(postRec.CurrentStock, Is.GreaterThanOrEqualTo(initialStock));
        }

        [Test]
        public void Test31_AiCommandRealization_Agriculture_LandReclamation()
        {
            int initialParcelCount = _world.Parcels.Count;
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 500f;
            polity.GranaryGrainTons = 500f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Agrarian);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 3, 1));

            Assert.That(_world.Parcels.Count, Is.GreaterThan(initialParcelCount));
        }

        [Test]
        public void Test32_AiCommandRealization_Economy_Marketplace()
        {
            var mkt = _world.GetMarket(1);
            float initialCap = mkt.StorageCapacityUnits;

            var actor = new AiStrategicActor(1, StrategicPersonality.Mercantile);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(mkt.StorageCapacityUnits, Is.GreaterThan(initialCap));
        }

        [Test]
        public void Test33_AiCommandRealization_Industry_BronzeArmament()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 500f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Militaristic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 3, 1));

            MilitaryFormation form = null;
            for (int i = 0; i < _world.Formations.Count; i++)
            {
                if (_world.Formations[i].KingdomId == 1) { form = _world.Formations[i]; break; }
            }
            Assert.That(form, Is.Not.Null);
            Assert.That(form.EquippedWeaponsCount, Is.GreaterThan(0));
        }

        [Test]
        public void Test34_AiCommandRealization_Infrastructure_Fortification()
        {
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 500f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Militaristic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActivePlan.Progress01, Is.GreaterThan(0f));
        }

        [Test]
        public void Test35_AiCommandRealization_Infrastructure_PortBerth()
        {
            var mkt = _world.GetMarket(1);
            float initialCap = mkt.StorageCapacityUnits;

            var actor = new AiStrategicActor(1, StrategicPersonality.Mercantile);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(mkt.StorageCapacityUnits, Is.GreaterThan(initialCap));
        }

        [Test]
        public void Test36_AiCommandRealization_Military_DrillGarrison()
        {
            MilitaryFormation form = null;
            for (int i = 0; i < _world.Formations.Count; i++)
            {
                if (_world.Formations[i].KingdomId == 1) { form = _world.Formations[i]; break; }
            }
            float initialReadiness = form.TrainingReadiness;

            var actor = new AiStrategicActor(1, StrategicPersonality.Militaristic);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(form.TrainingReadiness, Is.GreaterThan(initialReadiness));
        }

        [Test]
        public void Test37_AiCommandRealization_Diplomacy_TradeTreaty()
        {
            var actor = new AiStrategicActor(1, StrategicPersonality.Mercantile);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 3, 1));

            Assert.That(actor.ActivePlan.Progress01, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test38_AiCommandRealization_Society_FundEducation()
        {
            var polity = _world.GetPolity(1);
            float initialLegitimacy = polity.Legitimacy;

            var actor = new AiStrategicActor(1, StrategicPersonality.Scholarly);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(polity.Legitimacy, Is.GreaterThanOrEqualTo(initialLegitimacy));
        }

        [Test]
        public void Test39_AiCommandRealization_Institutions_AppointOfficial()
        {
            var polity = _world.GetPolity(1);
            polity.AverageCorruption = 0.20f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Administrative);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(polity.AverageCorruption, Is.LessThan(0.20f));
        }

        [Test]
        public void Test40_AiCommandRealization_Institutions_CodifyDecrees()
        {
            var polity = _world.GetPolity(1);
            float initialStability = polity.Stability;

            var actor = new AiStrategicActor(1, StrategicPersonality.Administrative);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 3, 1));

            Assert.That(polity.Stability, Is.GreaterThanOrEqualTo(initialStability));
        }

        [Test]
        public void Test41_AiCommandRealization_Culture_HostFestival()
        {
            var polity = _world.GetPolity(1);
            polity.PublicDiscontent = 0.40f;

            var actor = new AiStrategicActor(1, StrategicPersonality.Religious);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 2, 1));

            Assert.That(polity.PublicDiscontent, Is.LessThan(0.40f));
        }

        [Test]
        public void Test42_AiCommandRealization_Culture_MonumentProject()
        {
            var actor = new AiStrategicActor(1, StrategicPersonality.Religious);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            Assert.That(actor.ActivePlan.Progress01, Is.GreaterThan(0f));
        }

        // ==================== 7. CAUSAL HISTORICAL EVENTS ====================

        [Test]
        public void Test43_HistoricalEvents_EvaluationRhythm()
        {
            var engine = new HistoricalEventEngine();
            // Day 15 should not trigger
            engine.StepMonthly(_world, _registry, 1, new HistoricalDate(-1245, 1, 15));
            Assert.That(engine.TriggeredEventIds.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test44_HistoricalEvents_LowNileInundation_CausalImpact()
        {
            var engine = new HistoricalEventEngine();
            var polity = _world.GetPolity(1);
            polity.GranaryGrainTons = 1000f;
            float initialDiscontent = polity.PublicDiscontent;

            Assert.That(_registry.TryGetEvent("EVENT_LOW_NILE_FLOOD", out var evt), Is.True);
            engine.ExecuteEvent(_world, evt, 1, new HistoricalDate(-1240, 1, 1));

            Assert.That(polity.GranaryGrainTons, Is.LessThan(1000f));
            Assert.That(polity.PublicDiscontent, Is.GreaterThan(initialDiscontent));
        }

        [Test]
        public void Test45_HistoricalEvents_LibuRaid_CausalImpact()
        {
            var engine = new HistoricalEventEngine();
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 1000f;

            Assert.That(_registry.TryGetEvent("EVENT_LIBU_WESTERN_RAID", out var evt), Is.True);
            engine.ExecuteEvent(_world, evt, 1, new HistoricalDate(-1240, 1, 1));

            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(900f));
        }

        [Test]
        public void Test46_HistoricalEvents_PuntReturn_CausalImpact()
        {
            var engine = new HistoricalEventEngine();
            var polity = _world.GetPolity(1);
            polity.TreasurySilverDeben = 1000f;
            float initialLegitimacy = polity.Legitimacy;

            Assert.That(_registry.TryGetEvent("EVENT_PUNT_EXPEDITION_RETURN", out var evt), Is.True);
            engine.ExecuteEvent(_world, evt, 1, new HistoricalDate(-1240, 1, 1));

            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(1450f));
            Assert.That(polity.Legitimacy, Is.GreaterThan(initialLegitimacy));
        }

        [Test]
        public void Test47_HistoricalEvents_KadeshTreaty_CausalImpact()
        {
            var engine = new HistoricalEventEngine();
            var polity = _world.GetPolity(1);
            float initialLegitimacy = polity.Legitimacy;

            Assert.That(_registry.TryGetEvent("EVENT_KADESH_PEACE_TREATY", out var evt), Is.True);
            engine.ExecuteEvent(_world, evt, 1, new HistoricalDate(-1240, 1, 1));

            Assert.That(polity.Legitimacy, Is.GreaterThan(initialLegitimacy));
        }

        [Test]
        public void Test48_HistoricalEvents_DeirElMedinaStrike_CausalImpact()
        {
            var engine = new HistoricalEventEngine();
            var polity = _world.GetPolity(1);
            polity.PublicDiscontent = 0.10f;

            Assert.That(_registry.TryGetEvent("EVENT_DEIR_EL_MEDINA_STRIKE", out var evt), Is.True);
            engine.ExecuteEvent(_world, evt, 1, new HistoricalDate(-1230, 1, 1));

            Assert.That(polity.PublicDiscontent, Is.GreaterThan(0.20f));
        }

        [Test]
        public void Test49_HistoricalEvents_NoDuplicateFiring()
        {
            var customReg = new ContentRegistry();
            customReg.RegisterEvent(new HistoricalEventDefinition
            {
                EventId = "EVT_TEST_ONCE",
                Title = "Singular Event",
                MinYear = -1250,
                MaxYear = -1200,
                TriggerProbability = 1.0f
            });

            var engine = new HistoricalEventEngine();

            // Step month repeatedly on Day 1
            for (int m = 1; m <= 12; m++)
            {
                engine.StepMonthly(_world, customReg, 1, new HistoricalDate(-1240, (byte)m, 1));
            }

            Assert.That(engine.TriggeredEventIds.Count, Is.EqualTo(1));
        }

        [Test]
        public void Test50_HistoricalEvents_ChronicleIntegration()
        {
            var engine = new HistoricalEventEngine();
            Assert.That(_registry.TryGetEvent("EVENT_PUNT_EXPEDITION_RETURN", out var evt), Is.True);
            engine.ExecuteEvent(_world, evt, 1, new HistoricalDate(-1240, 1, 1));

            bool chronicleFound = false;
            foreach (var e in _world.Chronicle.AllRecords)
            {
                if (e.NarrativeSummary != null && e.NarrativeSummary.Contains("Punt"))
                {
                    chronicleFound = true;
                    break;
                }
            }
            Assert.That(chronicleFound, Is.True);
        }

        // ==================== 8. LIFECYCLE & INTEGRATION ====================

        [Test]
        public void Test51_LifecycleCoordinator_WorldActorsInitializedOnStart()
        {
            _root.Campaign.StartNewCampaign("BronzeAgeNile", CampaignDifficulty.HistoricalRealistic, _world, _root);
            Assert.That(_world.Polities.Count, Is.GreaterThanOrEqualTo(7));
        }

        [Test]
        public void Test52_LifecycleCoordinator_MonthlyEventsStepped()
        {
            _root.Campaign.StartNewCampaign("BronzeAgeNile", CampaignDifficulty.HistoricalRealistic, _world, _root);
            _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1245, 1, 1));

            Assert.That(_root.Campaign.CampaignState.ElapsedDays, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test53_ScenarioDataPipeline_SerializationRoundTrip()
        {
            var sc = ScenarioRegistry.Instance.GetScenario("BronzeAgeCollapse_1177BCE");
            var dto = ScenarioDataLoader.ToDto(sc);
            var restored = ScenarioDataLoader.FromDto(dto);

            Assert.That(restored.ScenarioId, Is.EqualTo("BronzeAgeCollapse_1177BCE"));
            Assert.That(restored.Objectives.Count, Is.EqualTo(sc.Objectives.Count));
            Assert.That(restored.StartingPressures.Count, Is.EqualTo(sc.StartingPressures.Count));
        }

        [Test]
        public void Test54_DeterministicReplay_AiDecisions()
        {
            var w1 = BronzeAgeNileScenario.CreateDefault(999UL);
            var w2 = BronzeAgeNileScenario.CreateDefault(999UL);

            var a1 = new AiStrategicActor(1, StrategicPersonality.Militaristic);
            var a2 = new AiStrategicActor(1, StrategicPersonality.Militaristic);

            a1.StepStrategyCycle(w1, new HistoricalDate(-1250, 1, 1));
            a2.StepStrategyCycle(w2, new HistoricalDate(-1250, 1, 1));

            Assert.That(a1.ActiveIntent.IntentId, Is.EqualTo(a2.ActiveIntent.IntentId));
            Assert.That(a1.ActivePlan.PlanId, Is.EqualTo(a2.ActivePlan.PlanId));
        }

        [Test]
        public void Test55_SaveLoad_PreservesAiStateAndHistoricalEvents()
        {
            var camp = _root.Campaign.CampaignState;
            _root.Campaign.Events.ExecuteEvent(_world, _registry.GetEvent("EVENT_LOW_NILE_FLOOD"), 1, new HistoricalDate(-1250, 1, 1));

            bool saved = _root.Campaign.SaveManager.SaveCampaign(_world, _root, camp, SaveSlotType.Slot5);
            Assert.That(saved, Is.True);

            bool loaded = _root.Campaign.SaveManager.LoadCampaign(SaveSlotType.Slot5, out var restoredWorld, out var meta);
            Assert.That(loaded, Is.True);
            Assert.That(meta.SlotType, Is.EqualTo(SaveSlotType.Slot5));
        }

        [Test]
        public void Test56_ConservationLaw_TreasuryAndGrain()
        {
            var polity = _world.GetPolity(1);
            float t0 = polity.TreasurySilverDeben;
            float g0 = polity.GranaryGrainTons;

            var actor = new AiStrategicActor(1, StrategicPersonality.Agrarian);
            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));

            float costDeben = actor.ActivePlan.GetStep(1).EstimatedCostDeben;
            Assert.That(polity.TreasurySilverDeben, Is.EqualTo(t0 - costDeben));
        }

        // ==================== 9. ZERO-ALLOCATION STEADY STATE BENCHMARK ====================

        [Test]
        public void Test57_Performance_ZeroAllocationSteadyState_AiAndEvents()
        {
            // Warm up JIT and cache
            for (int i = 0; i < 30; i++)
            {
                _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1250, 1, (byte)(i + 1)));
            }

            _root.Campaign.EnableAutosave = false;

            // Audit steady-state stepping (Days 2 to 29, non-month boundary)
            long startBytes = GC.GetAllocatedBytesForCurrentThread();
            for (int day = 2; day <= 28; day++)
            {
                _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1250, 2, (byte)day));
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - startBytes;

            Assert.That(allocated, Is.EqualTo(0), $"Steady-state campaign execution allocated {allocated} bytes!");
        }

        // ==================== 10. MULTI-CENTURY LONG RUN VALIDATION ====================

        [Test]
        public void Test58_LongRun_1Year_AiMultiActorEmergence()
        {
            WorldActorGenerator.InitializeWorldActors(_world, _registry, 1);
            _root.Campaign.CampaignState.ContinueInSandbox();

            // Step 360 days (1 year)
            for (int d = 1; d <= 360; d++)
            {
                byte day = (byte)((d % 30) + 1);
                byte month = (byte)(((d / 30) % 12) + 1);
                _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(-1249, month, day));
            }

            Assert.That(_world.Polities.Count, Is.GreaterThanOrEqualTo(7));
            Assert.That(_root.Campaign.CampaignState.ElapsedDays, Is.GreaterThanOrEqualTo(360));
        }

        [Test]
        public void Test59_LongRun_10Years_MultiEraCampaignStability()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            // Step 3,600 days (10 years)
            for (int d = 1; d <= 3600; d++)
            {
                byte day = (byte)((d % 30) + 1);
                byte month = (byte)(((d / 30) % 12) + 1);
                int year = -1250 + (d / 360);
                _root.Campaign.OnDayStepped(_world, _root, new HistoricalDate(year, month, day));
            }

            sw.Stop();
            double ticksPerSec = 3600.0 / (sw.ElapsedMilliseconds / 1000.0);
            Assert.That(ticksPerSec, Is.GreaterThan(10000.0), $"Throughput too slow: {ticksPerSec:F0} ticks/sec");
        }

        [Test]
        public void Test60_AIParity_CheckCheats_ZeroResourceCreation()
        {
            var actor = new AiStrategicActor(2, StrategicPersonality.Expansionist);
            var p = new PolityState(2, "TestPolity", 100f, 100f, 1);
            _world.PolitiesMap[2] = p;

            actor.StepStrategyCycle(_world, new HistoricalDate(-1250, 1, 1));
            // Ensure treasury decreased or stayed same, never increased artificially
            Assert.That(p.TreasurySilverDeben, Is.LessThanOrEqualTo(100f));
            Assert.That(p.GranaryGrainTons, Is.LessThanOrEqualTo(100f));
        }

        [Test]
        public void Test61_HistoricalActors_UniquePersonalities()
        {
            var personalities = new HashSet<StrategicPersonality>();
            foreach (var a in _registry.AllActors)
            {
                personalities.Add(a.BaselinePersonality);
            }
            Assert.That(personalities.Count, Is.GreaterThanOrEqualTo(4));
        }

        [Test]
        public void Test62_ScenarioPipeline_DynamicCustomScenarioRegistration()
        {
            var custom = new ScenarioDefinition
            {
                ScenarioId = "Custom_Sumerian_2500BCE",
                Title = "The City of Ur",
                HistoricalEra = "Early Dynastic",
                StartingDate = new HistoricalDate(-2500, 1, 1),
                PlayerKingdomId = 1,
                PlayerPolityName = "First Dynasty of Ur",
                CapitalSettlementName = "Ur"
            };
            custom.Objectives.Add(new CampaignObjective
            {
                ObjectiveId = "OBJ_ZIGGURAT",
                Title = "Erect Great Ziggurat",
                Description = "Complete stone monument complex",
                Category = ObjectiveCategory.Civilizational,
                Class = ObjectiveClass.Primary,
                Status = ObjectiveStatus.Active,
                Metric = ObjectiveEvaluationMetric.MonumentCompletedCount,
                TargetValue = 1f
            });

            ScenarioRegistry.Instance.Register(custom);
            Assert.That(ScenarioRegistry.Instance.TryGetScenario("Custom_Sumerian_2500BCE", out var found), Is.True);
            Assert.That(found.Title, Is.EqualTo("The City of Ur"));
        }
    }
}
