using System;
using System.Collections.Generic;
using System.IO;
using Game.Civics;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Engines;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Health;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class HealthSimulationTests
    {
        [Test]
        public void Test01_DiseaseDefinition_RegistryAndHistoricalPresets()
        {
            var world = BronzeAgeNileScenario.CreateDefault(101UL);
            var health = world.Health;

            Assert.That(health.Diseases.Count, Is.GreaterThanOrEqualTo(6));
            Assert.That(health.Diseases.ContainsKey(DiseaseDefinition.DysenteryId), Is.True);
            Assert.That(health.Diseases.ContainsKey(DiseaseDefinition.MalariaCampFeverId), Is.True);
            Assert.That(health.Diseases.ContainsKey(DiseaseDefinition.OphthalmiaTrachomaId), Is.True);
            Assert.That(health.Diseases.ContainsKey(DiseaseDefinition.BronchialEpidemicId), Is.True);
            Assert.That(health.Diseases.ContainsKey(DiseaseDefinition.ScurvyMalnutritionId), Is.True);
            Assert.That(health.Diseases.ContainsKey(DiseaseDefinition.BattlefieldWoundSepsisId), Is.True);

            var dysentery = health.Diseases[DiseaseDefinition.DysenteryId];
            Assert.That(dysentery.Class, Is.EqualTo(DiseaseClass.Waterborne));
            Assert.That(dysentery.WaterStressSensitivity, Is.GreaterThan(1.5f));
            Assert.That(dysentery.SanitationSensitivity, Is.GreaterThan(1.5f));
            Assert.That(dysentery.RequiredRemedyId, Is.EqualTo(RemedyDefinition.WillowBarkInfusionId));
        }

        [Test]
        public void Test02_PharmaceuticalRemedy_RegistryAndHistoricalPresets()
        {
            var world = BronzeAgeNileScenario.CreateDefault(102UL);
            var health = world.Health;

            Assert.That(health.Remedies.Count, Is.GreaterThanOrEqualTo(5));
            Assert.That(health.Remedies.ContainsKey(RemedyDefinition.WillowBarkInfusionId), Is.True);
            Assert.That(health.Remedies.ContainsKey(RemedyDefinition.HerbalFeverTinctureId), Is.True);
            Assert.That(health.Remedies.ContainsKey(RemedyDefinition.AntisepticHoneyMyrrhWashId), Is.True);
            Assert.That(health.Remedies.ContainsKey(RemedyDefinition.GarlicOnionExtractId), Is.True);
            Assert.That(health.Remedies.ContainsKey(RemedyDefinition.MineralSulfurSalveId), Is.True);

            var honeyWash = health.Remedies[RemedyDefinition.AntisepticHoneyMyrrhWashId];
            Assert.That(honeyWash.Type, Is.EqualTo(RemedyType.AntisepticPoultice));
            Assert.That(honeyWash.PrimaryCommodityInput, Is.EqualTo(CommodityType.IncenseMyrrh));
            Assert.That(honeyWash.MortalityReductionRate, Is.GreaterThanOrEqualTo(0.70f));
            Assert.That(honeyWash.BaseShelfLifeDays, Is.GreaterThanOrEqualTo(180));
        }

        [Test]
        public void Test03_DiseaseLifecycle_ExposedToIncubatingToSymptomaticToResolution()
        {
            var def = DiseaseDefinition.CreateDysentery();
            var outbreak = new DiseaseOutbreakState(1, 1, def.DiseaseId, initialExposed: 100);

            Assert.That(outbreak.IsActive, Is.True);
            Assert.That(outbreak.ExposedCount, Is.EqualTo(100u));
            Assert.That(outbreak.IncubatingCount, Is.EqualTo(0u));
            Assert.That(outbreak.SymptomaticCount, Is.EqualTo(0u));

            // Step 1: Exposed move into Incubating
            outbreak.StepDaily(def, medicalEfficacy: 0f, remedyEfficacy: 0f, out _, out _, out _);
            Assert.That(outbreak.IncubatingCount, Is.GreaterThan(0u));

            // Advance through incubation days (4 days)
            for (int day = 0; day < 5; day++)
            {
                outbreak.StepDaily(def, medicalEfficacy: 0f, remedyEfficacy: 0f, out _, out _, out _);
            }

            Assert.That(outbreak.SymptomaticCount, Is.GreaterThan(0u));
            Assert.That(outbreak.PeakSymptomatic, Is.GreaterThan(0u));

            // Advance through infectious period (14 days) to observe resolution
            uint totalFatalities = outbreak.TotalFatalities;
            uint totalRecoveries = outbreak.TotalRecoveries;

            for (int day = 0; day < 20; day++)
            {
                outbreak.StepDaily(def, medicalEfficacy: 0.5f, remedyEfficacy: 0.6f, out uint deaths, out uint recovered, out _);
                totalFatalities += deaths;
                totalRecoveries += recovered;
            }

            Assert.That(totalRecoveries + totalFatalities, Is.GreaterThan(0u));
            Assert.That(outbreak.TotalFatalities, Is.EqualTo(totalFatalities));
            Assert.That(outbreak.TotalRecoveries, Is.EqualTo(totalRecoveries));
        }

        [Test]
        public void Test04_WaterborneEpidemic_WaterStressSurgesDysenteryExposure()
        {
            var world = BronzeAgeNileScenario.CreateDefault(103UL);
            uint settlementId = 1; // Thebes
            var thebesMuni = world.GetMunicipality(settlementId);

            // Induce acute water stress (demand 2000 > capacity 600)
            thebesMuni.WaterSupplyCapacity = 100f;
            thebesMuni.CurrentDailyWaterDemand = 1000f;
            thebesMuni.WaterStressIndex = 0.90f;
            thebesMuni.OverallSanitationIndex = 0.30f;

            var sHealth = world.GetSettlementHealth(settlementId);
            sHealth.ClearAll();

            // Execute weekly public health dynamics
            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(sHealth.TryGetActiveOutbreak(DiseaseDefinition.DysenteryId, out var outbreak), Is.True);
            Assert.That(outbreak.IsActive, Is.True);
            Assert.That(outbreak.ExposedCount, Is.GreaterThan(10u));
        }

        [Test]
        public void Test05_SanitationMitigation_HighSanitationReducesTransmission()
        {
            var world = BronzeAgeNileScenario.CreateDefault(104UL);
            var thebesMuni = world.GetMunicipality(1);

            // High sanitation infrastructure
            thebesMuni.WaterStressIndex = 0.40f;
            thebesMuni.OverallSanitationIndex = 0.95f; // Well-flushed drainage conduits & clean latrines

            var sHealth = world.GetSettlementHealth(1);
            sHealth.ClearAll();

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            sHealth.TryGetActiveOutbreak(DiseaseDefinition.DysenteryId, out var highSanOutbreak);
            uint highSanExposed = highSanOutbreak?.ExposedCount ?? 0;

            // Contrast with degraded sanitation
            thebesMuni.OverallSanitationIndex = 0.20f;
            sHealth.ClearAll();

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            sHealth.TryGetActiveOutbreak(DiseaseDefinition.DysenteryId, out var lowSanOutbreak);
            uint lowSanExposed = lowSanOutbreak?.ExposedCount ?? 0;

            Assert.That(lowSanExposed, Is.GreaterThan(highSanExposed),
                "Degraded sanitation must causally amplify waterborne epidemic exposure compared to pristine sanitation.");
        }

        [Test]
        public void Test06_OvercrowdingPestilence_HighDensityTriggersRespiratoryPestilence()
        {
            var world = BronzeAgeNileScenario.CreateDefault(105UL);
            var thebesMuni = world.GetMunicipality(1);
            var thebesSettlement = world.GetSettlement(1);

            // Restrict housing capacity to 1500 compared to 4610 population (overcrowding ratio > 3.0)
            thebesMuni.Districts[0].HousingCapacity = 1500u;
            for (int i = 1; i < thebesMuni.Districts.Count; i++)
            {
                thebesMuni.Districts[i].HousingCapacity = 0u;
            }

            var sHealth = world.GetSettlementHealth(1);
            sHealth.ClearAll();

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(sHealth.TryGetActiveOutbreak(DiseaseDefinition.BronchialEpidemicId, out var outbreak), Is.True);
            Assert.That(outbreak.ExposedCount, Is.GreaterThan(0u));
        }

        [Test]
        public void Test07_NutritionalDeficiency_FoodShortageTriggersScurvy()
        {
            var world = BronzeAgeNileScenario.CreateDefault(106UL);
            var muni = world.GetMunicipality(1);
            muni.FoodSecurityMonths = 0.2f; // Severe grain deficit

            var sHealth = world.GetSettlementHealth(1);
            sHealth.ClearAll();

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(sHealth.TryGetActiveOutbreak(DiseaseDefinition.ScurvyMalnutritionId, out var outbreak), Is.True);
            Assert.That(outbreak.ExposedCount, Is.GreaterThan(0u));
        }

        [Test]
        public void Test08_MedicalInstitutions_PhysiciansAndInpatientBedsReduceFatality()
        {
            var def = DiseaseDefinition.CreateDysentery();

            // Scenario A: No medical institution (untreated outbreak)
            var untreated = new DiseaseOutbreakState(10, 1, def.DiseaseId, initialExposed: 200);
            for (int d = 0; d < 25; d++)
            {
                untreated.StepDaily(def, medicalEfficacy: 0f, remedyEfficacy: 0f, out _, out _, out _);
            }

            // Scenario B: Civic Infirmary with physicians and beds (treated outbreak)
            var treated = new DiseaseOutbreakState(11, 2, def.DiseaseId, initialExposed: 200);
            var infirmary = new MedicalInstitution(1, 2, "Thebes Civic Infirmary", MedicalInstitutionType.CivicInfirmary, tier: 2, bedCapacity: 100, physicianHeadcount: 10, physicianSkill: 2.0f);
            float efficacy = infirmary.CalculateClinicalEfficacy(def.RequiredRemedyId);

            for (int d = 0; d < 25; d++)
            {
                treated.StepDaily(def, medicalEfficacy: efficacy, remedyEfficacy: 0f, out _, out _, out _);
            }

            Assert.That(treated.TotalFatalities, Is.LessThan(untreated.TotalFatalities),
                "Medical institutions and physicians must causally lower clinical fatalities compared to untreated outbreaks.");
            Assert.That(treated.TotalRecoveries, Is.GreaterThan(untreated.TotalRecoveries));
        }

        [Test]
        public void Test09_PharmaceuticalRemedies_TargetedRemedyAcceleratesRecovery()
        {
            var def = DiseaseDefinition.CreateDysentery();
            var remedy = RemedyDefinition.CreateWillowBarkInfusion();

            var outbreakWithRemedy = new DiseaseOutbreakState(20, 1, def.DiseaseId, initialExposed: 150);
            var outbreakNoRemedy = new DiseaseOutbreakState(21, 2, def.DiseaseId, initialExposed: 150);

            for (int d = 0; d < 20; d++)
            {
                outbreakWithRemedy.StepDaily(def, medicalEfficacy: 0.3f, remedyEfficacy: remedy.MortalityReductionRate, out _, out _, out _);
                outbreakNoRemedy.StepDaily(def, medicalEfficacy: 0.3f, remedyEfficacy: 0f, out _, out _, out _);
            }

            Assert.That(outbreakWithRemedy.TotalFatalities, Is.LessThan(outbreakNoRemedy.TotalFatalities),
                "Targeted pharmaceutical remedies must significantly cut case fatalities.");
        }

        [Test]
        public void Test10_RemedyShelfLife_DegradationAndAging()
        {
            var batch = new RemedyStockBatch(RemedyDefinition.WillowBarkInfusionId, doses: 50f, shelfLifeDays: 30);
            Assert.That(batch.IsSpoiled, Is.False);
            Assert.That(batch.DaysUntilSpoiled, Is.EqualTo((ushort)30));

            batch.AgeDays(15);
            Assert.That(batch.DaysUntilSpoiled, Is.EqualTo((ushort)15));
            Assert.That(batch.IsSpoiled, Is.False);

            batch.AgeDays(20);
            Assert.That(batch.DaysUntilSpoiled, Is.EqualTo((ushort)0));
            Assert.That(batch.IsSpoiled, Is.True);
        }

        [Test]
        public void Test11_MilitaryCampaignHealth_StarvingFormationSuffersCampDisease()
        {
            var world = BronzeAgeNileScenario.CreateDefault(107UL);
            var formation = new MilitaryFormation(10, 1, 1, "1st Theban Royal Chariots", FormationType.SpearmenInfantry, recruits: 50, trainedSoldiers: 150, veterans: 50);
            formation.Supply = new MilitarySupplyStatus(rationsDays: 0f, waterDays: 0f); // Starving and dehydrated in wilderness
            world.AddFormation(formation);

            uint initialHeadcount = formation.TotalHeadcount;
            float initialMorale = formation.Morale;

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(formation.TotalHeadcount, Is.LessThan(initialHeadcount),
                "Starvation and dehydration in field campaign must cause non-combat camp disease casualties.");
            Assert.That(formation.Morale, Is.LessThan(initialMorale));
        }

        [Test]
        public void Test12_MilitaryWoundSepsis_AntisepticWashPreventsSepsisCasualties()
        {
            var world = BronzeAgeNileScenario.CreateDefault(108UL);

            // Formation A: Suffers casualties but settlement has NO antiseptic wash
            var formA = new MilitaryFormation(20, 1, 1, "Pharaoh's Guard A", FormationType.SpearmenInfantry, recruits: 100, trainedSoldiers: 100, veterans: 100);
            formA.CasualtiesHistory = 50;
            world.AddFormation(formA);

            var sHealth1 = world.GetSettlementHealth(1);
            sHealth1.ConsumeRemedyStock(RemedyDefinition.AntisepticHoneyMyrrhWashId, 1000f); // Drain all antiseptic

            uint preAHeadcount = formA.TotalHeadcount;

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(formA.TotalHeadcount, Is.LessThan(preAHeadcount),
                "Untreated traumatic battle wounds without antiseptic wash must cause sepsis casualties.");

            // Formation B: Settlement has abundant Antiseptic Honey & Myrrh Wash
            var formB = new MilitaryFormation(21, 1, 2, "Pharaoh's Guard B", FormationType.SpearmenInfantry, recruits: 100, trainedSoldiers: 100, veterans: 100);
            formB.CasualtiesHistory = 50;
            world.AddFormation(formB);

            var sHealth2 = world.GetSettlementHealth(2);
            sHealth2.AddRemedyStock(RemedyDefinition.AntisepticHoneyMyrrhWashId, 50f);

            uint preBHeadcount = formB.TotalHeadcount;

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(formB.TotalHeadcount, Is.EqualTo(preBHeadcount),
                "Antiseptic Honey & Myrrh wash must successfully prevent wound sepsis losses.");
        }

        [Test]
        public void Test13_TradeRouteContagion_CaravanSpreadsContagionAcrossSettlements()
        {
            var world = BronzeAgeNileScenario.CreateDefault(109UL);

            // Seed an active outbreak in Thebes (settlement 1)
            var outb = world.DeclareEpidemicOutbreak(1, DiseaseDefinition.BronchialEpidemicId, initialExposed: 50);
            outb.SymptomaticCount = 40; // High symptomatic prevalence

            // Dispatch active cargo shipment from Thebes (1) to Byblos (3)
            var shipment = new ActiveTransitShipment(
                shipmentId: 101,
                contractId: 1,
                mode: TransportMode.PackDonkey,
                originMarketId: 1,
                destMarketId: 3,
                commodity: CommodityType.LinenTextiles,
                quantity: 50,
                initialEdgeId: 1,
                dispatchedDate: world.Clock.CurrentDate,
                escortSoldiers: 10,
                dailyGrainFeedKg: 5f);
            world.AddShipment(shipment);

            var byblosHealth = world.GetSettlementHealth(3);
            byblosHealth.ClearAll();

            // Step weekly dynamics
            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(byblosHealth.TryGetActiveOutbreak(DiseaseDefinition.BronchialEpidemicId, out var byblosOutbreak), Is.True);
            Assert.That(byblosOutbreak.ExposedCount, Is.GreaterThan(0u),
                "Active trade shipment from infected origin market must transmit contagion to destination settlement.");
        }

        [Test]
        public void Test14_PublicHealthQuarantine_HaltsContagionSpread()
        {
            var world = BronzeAgeNileScenario.CreateDefault(110UL);

            world.DeclareEpidemicOutbreak(1, DiseaseDefinition.BronchialEpidemicId, initialExposed: 50);
            var thebesOutbreak = world.GetSettlementHealth(1).Outbreaks[3];
            thebesOutbreak.SymptomaticCount = 40;

            // Enact quarantine in destination settlement (Byblos 3)
            world.EnactEpidemicResponse(3, EpidemicResponsePolicy.Quarantine, durationDays: 30);
            var byblosHealth = world.GetSettlementHealth(3);
            Assert.That(byblosHealth.ActivePolicy, Is.EqualTo(EpidemicResponsePolicy.Quarantine));

            var shipment = new ActiveTransitShipment(102, 1, TransportMode.PackDonkey, 1, 3, CommodityType.CedarTimber, 20, 1, world.Clock.CurrentDate, 5, 2f);
            world.AddShipment(shipment);

            world.Health.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.Formations as List<MilitaryFormation>,
                world.RandomProvider.Health,
                world.Chronicle);

            Assert.That(byblosHealth.TryGetActiveOutbreak(DiseaseDefinition.BronchialEpidemicId, out _), Is.False,
                "Enacted quarantine cordon must halt inter-settlement contagion transmission.");
        }

        [Test]
        public void Test15_MedicalResearchLoop_HighFatalitiesGenerateResearchProblem()
        {
            var world = BronzeAgeNileScenario.CreateDefault(111UL);
            var thebesHealth = world.GetSettlementHealth(1);
            thebesHealth.TotalHistoricalFatalities = 40; // Exceeds research threshold

            world.Science.ProblemQueue.Clear();

            // Run monthly public health step
            world.Health.StepMonthly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.Science,
                world.Chronicle);

            Assert.That(world.Science.ProblemQueue.Count, Is.GreaterThanOrEqualTo(1));

            var activeProblems = new List<ResearchProblem>();
            world.Science.ProblemQueue.PopulateActiveProblems(activeProblems);

            bool foundHealthProblem = false;
            for (int i = 0; i < activeProblems.Count; i++)
            {
                if (activeProblems[i].Category == ProblemCategory.HealthConstraint &&
                    (activeProblems[i].Domains & ProblemDomain.Health) != 0)
                {
                    foundHealthProblem = true;
                    break;
                }
            }

            Assert.That(foundHealthProblem, Is.True,
                "High epidemiological mortality must causally inject a HealthConstraint research problem into Science.ProblemQueue.");
        }

        [Test]
        public void Test16_EconomicFeedback_SymptomaticSicknessReducesLaborAndRevenue()
        {
            var world = BronzeAgeNileScenario.CreateDefault(112UL);
            var sHealth = world.GetSettlementHealth(1);
            var settlement = world.GetSettlement(1);

            // Introduce massive symptomatic sickness (e.g. 2500 sick out of 4610 pop)
            var outb = world.DeclareEpidemicOutbreak(1, DiseaseDefinition.DysenteryId, initialExposed: 0);
            outb.SymptomaticCount = 2500;

            world.Health.StepDaily(world.Clock.CurrentDate, world.SettlementsMap, world.Municipalities.AllMunicipalitiesMap);

            Assert.That(sHealth.EffectiveLaborMultiplier, Is.LessThan(0.70f),
                "Severe symptomatic pestilence must drop effective labor participation below 70%.");
            Assert.That(sHealth.OverallHealthScore, Is.LessThan(0.60f));
            Assert.That(settlement.Cohorts[0].Health, Is.LessThan(0.60f));
        }

        [Test]
        public void Test17_DemographicConservation_FatalitiesDecrementRealCohorts()
        {
            var world = BronzeAgeNileScenario.CreateDefault(113UL);
            var settlement = world.GetSettlement(1);
            uint initialPop = settlement.TotalPopulation;

            var outb = world.DeclareEpidemicOutbreak(1, DiseaseDefinition.DysenteryId, initialExposed: 0);
            outb.SymptomaticCount = 100; // 100 symptomatic patients

            var def = world.Health.Diseases[DiseaseDefinition.DysenteryId];

            // Step daily: some symptomatic patients will succumb to fatalities
            uint prevDeaths = outb.TotalFatalities;
            world.Health.StepDaily(world.Clock.CurrentDate, world.SettlementsMap, world.Municipalities.AllMunicipalitiesMap);

            uint newDeaths = outb.TotalFatalities - prevDeaths;
            if (newDeaths > 0)
            {
                Assert.That(settlement.TotalPopulation, Is.EqualTo(initialPop - newDeaths),
                    "Epidemic fatalities must decrement physical cohorts directly, conserving demographic state.");
            }
        }

        [Test]
        public void Test18_UrbanSpecialization_MedicalInstitutionsBoostSanatoriumCenterScore()
        {
            var world = BronzeAgeNileScenario.CreateDefault(114UL);
            var muni = world.GetMunicipality(1);
            var settlement = world.GetSettlement(1);

            muni.OverallSanitationIndex = 0.95f;
            muni.WaterStressIndex = 0.0f;

            // Add physician cohort
            settlement.AddCohort(new DemographicCohort(
                cohortId: 999,
                kingdomId: 1,
                settlementId: 1,
                territoryId: 1,
                age: AgeBracket.Adult,
                profession: ProfessionCategory.SpecialistPhysicianHealer,
                skill: SkillTier.TierIV_SeniorSpecialist,
                headcount: 50));

            // Evaluate specialization score
            world.Municipalities.SpecializationEvaluator.EvaluateSpecialization(
                muni,
                settlement,
                world.GetPolity(1),
                world.GetMarket(1),
                new List<FieldParcelState>());

            float medicalScore = muni.GetSpecializationScore(UrbanSpecializationType.MedicalAndSanatoriumCenter);
            Assert.That(medicalScore, Is.GreaterThanOrEqualTo(70f),
                "Physicians, high sanitation, and medical infrastructure must elevate MedicalAndSanatoriumCenter specialization score.");
        }

        [Test]
        public void Test19_BitForBitDeterminism_IdenticalRunsProduceIdenticalEpidemics()
        {
            const ulong seed = 777777UL;

            var worldA = BronzeAgeNileScenario.CreateDefault(seed);
            worldA.DeclareEpidemicOutbreak(1, DiseaseDefinition.DysenteryId, initialExposed: 100);
            worldA.StepDays(30);

            var worldB = BronzeAgeNileScenario.CreateDefault(seed);
            worldB.DeclareEpidemicOutbreak(1, DiseaseDefinition.DysenteryId, initialExposed: 100);
            worldB.StepDays(30);

            var hA = worldA.GetSettlementHealth(1).Outbreaks[0];
            var hB = worldB.GetSettlementHealth(1).Outbreaks[0];

            Assert.That(hB.ExposedCount, Is.EqualTo(hA.ExposedCount));
            Assert.That(hB.IncubatingCount, Is.EqualTo(hA.IncubatingCount));
            Assert.That(hB.SymptomaticCount, Is.EqualTo(hA.SymptomaticCount));
            Assert.That(hB.RecoveringCount, Is.EqualTo(hA.RecoveringCount));
            Assert.That(hB.TotalFatalities, Is.EqualTo(hA.TotalFatalities));
            Assert.That(hB.TotalRecoveries, Is.EqualTo(hA.TotalRecoveries));
        }

        [Test]
        public void Test20_SaveLoad_MidpointByteInvariance()
        {
            const ulong seed = 444444UL;

            // Continuous 60 days
            var worldContinuous = BronzeAgeNileScenario.CreateDefault(seed);
            worldContinuous.DeclareEpidemicOutbreak(1, DiseaseDefinition.DysenteryId, initialExposed: 80);
            worldContinuous.StepDays(60);

            // Midpoint save at 30 days and restore
            var worldMidpoint = BronzeAgeNileScenario.CreateDefault(seed);
            worldMidpoint.DeclareEpidemicOutbreak(1, DiseaseDefinition.DysenteryId, initialExposed: 80);
            worldMidpoint.StepDays(30);

            var saveDto = SaveLoadCoordinator.Save(worldMidpoint);

            var worldRestored = BronzeAgeNileScenario.CreateDefault(seed);
            worldRestored.ClearAll();
            SaveLoadCoordinator.Restore(worldRestored, saveDto);
            worldRestored.StepDays(30);

            var outbCont = worldContinuous.GetSettlementHealth(1).Outbreaks[0];
            var outbRest = worldRestored.GetSettlementHealth(1).Outbreaks[0];

            Assert.That(outbRest.TotalFatalities, Is.EqualTo(outbCont.TotalFatalities));
            Assert.That(outbRest.TotalRecoveries, Is.EqualTo(outbCont.TotalRecoveries));
            Assert.That(outbRest.SymptomaticCount, Is.EqualTo(outbCont.SymptomaticCount));
            Assert.That(worldRestored.GetSettlement(1).TotalPopulation, Is.EqualTo(worldContinuous.GetSettlement(1).TotalPopulation));
        }

        [Test]
        public void Test21_Performance_ZeroManagedAllocationsInSteadyState()
        {
            var world = BronzeAgeNileScenario.CreateDefault(555555UL);

            // Warm up
            world.StepDays(14);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long before = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(allocated, Is.EqualTo(0L),
                $"Public health and medical systems must allocate 0 managed heap bytes during steady-state weekly steps, but allocated {allocated} bytes.");
        }

        [Test]
        public void Test22_LongRunStability_100YearMultiCitySimulation()
        {
            var world = BronzeAgeNileScenario.CreateDefault(999999UL);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            world.StepDays(36000); // 100 years
            sw.Stop();

            double ticksPerSec = 36000.0 / Math.Max(0.001, sw.Elapsed.TotalSeconds);
            TestContext.Out.WriteLine($"[100-YEAR HEALTH & PUBLIC SANITATION COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0),
                "100-year full health simulation must sustain > 25,000 ticks/second.");

            uint[] populatedSettlements = new uint[] { 1, 3, 4 };
            for (int i = 0; i < populatedSettlements.Length; i++)
            {
                uint sId = populatedSettlements[i];
                var settlement = world.GetSettlement(sId);
                var sHealth = world.GetSettlementHealth(sId);

                Assert.That(settlement.TotalPopulation, Is.GreaterThan(0u), $"Settlement {sId} must maintain positive population.");
                Assert.That(float.IsNaN(sHealth.OverallHealthScore), Is.False);
                Assert.That(float.IsInfinity(sHealth.OverallHealthScore), Is.False);
                Assert.That(sHealth.OverallHealthScore, Is.InRange(0.0f, 1.0f));
            }
        }

        [Test]
        public void Test23_LongRunStability_200YearSimulationStability()
        {
            var world = BronzeAgeNileScenario.CreateDefault(1234567UL);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            world.StepDays(72000); // 200 years
            sw.Stop();

            double ticksPerSec = 72000.0 / Math.Max(0.001, sw.Elapsed.TotalSeconds);
            TestContext.Out.WriteLine($"[200-YEAR HEALTH & PUBLIC SANITATION COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0),
                "200-year full health simulation must sustain > 25,000 ticks/second.");

            uint[] populatedSettlements = new uint[] { 1, 3, 4 };
            for (int i = 0; i < populatedSettlements.Length; i++)
            {
                uint sId = populatedSettlements[i];
                var settlement = world.GetSettlement(sId);
                Assert.That(settlement.TotalPopulation, Is.GreaterThan(0u));
            }
        }
    }
}
