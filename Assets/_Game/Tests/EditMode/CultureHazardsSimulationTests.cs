using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.Science.Engines;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Engines;
using Game.Simulation.Hazards;
using Game.Simulation.Health;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class CultureHazardsSimulationTests
    {
        [Test]
        public void Test01_CulturalElements_RegistryAndHistoricalPresets()
        {
            var world = BronzeAgeNileScenario.CreateDefault(201UL);
            var culture = world.Culture;

            Assert.That(culture.Elements.Count, Is.GreaterThanOrEqualTo(7));
            Assert.That(culture.Elements.ContainsKey(CulturalElement.AmunRaSolarRitualsId), Is.True);
            Assert.That(culture.Elements.ContainsKey(CulturalElement.ThebanMonumentalAshlarId), Is.True);
            Assert.That(culture.Elements.ContainsKey(CulturalElement.PhoenicianCedarShipwrightryId), Is.True);
            Assert.That(culture.Elements.ContainsKey(CulturalElement.CanaanitePurpleDyeingId), Is.True);
            Assert.That(culture.Elements.ContainsKey(CulturalElement.BronzeReliefEngravingId), Is.True);
            Assert.That(culture.Elements.ContainsKey(CulturalElement.NiloticBreadAndBeerCuisineId), Is.True);
            Assert.That(culture.Elements.ContainsKey(CulturalElement.PharaonicChanceryProtocolId), Is.True);

            var amunRa = culture.Elements[CulturalElement.AmunRaSolarRitualsId];
            Assert.That(amunRa.Category, Is.EqualTo(CulturalCategory.ReligionAndRitual));
            Assert.That(amunRa.InherentPrestige, Is.GreaterThan(0.80f));
            Assert.That(amunRa.AssociatedCommodity, Is.EqualTo(CommodityType.IncenseMyrrh));
        }

        [Test]
        public void Test02_LanguageDefinition_FamiliesAndIntelligibility()
        {
            var world = BronzeAgeNileScenario.CreateDefault(202UL);
            var culture = world.Culture;

            var middleEgyptian = culture.Languages[LanguageDefinition.MiddleEgyptianId];
            var lateEgyptian = culture.Languages[LanguageDefinition.LateEgyptianId];
            var byblianPhoenician = culture.Languages[LanguageDefinition.ByblianPhoenicianId];
            var shasuCanaanite = culture.Languages[LanguageDefinition.ShasuProtoCanaaniteId];
            var akkadian = culture.Languages[LanguageDefinition.DiplomaticAkkadianId];

            // Same language = 1.0
            Assert.That(middleEgyptian.CalculateIntelligibility(middleEgyptian), Is.EqualTo(1.0f));

            // Same family (Egyptian Afroasiatic) = 0.70
            Assert.That(middleEgyptian.CalculateIntelligibility(lateEgyptian), Is.EqualTo(0.70f));

            // Same Northwest Semitic family (Phoenician vs Shasu Canaanite) = 0.70
            Assert.That(byblianPhoenician.CalculateIntelligibility(shasuCanaanite), Is.EqualTo(0.70f));

            // Related Semitic macro-family branches (Northwest Semitic vs East Semitic Akkadian) = 0.50
            Assert.That(byblianPhoenician.CalculateIntelligibility(akkadian), Is.EqualTo(0.50f));

            // Different family (Afroasiatic Egyptian vs Northwest Semitic) = 0.15
            Assert.That(middleEgyptian.CalculateIntelligibility(byblianPhoenician), Is.EqualTo(0.15f));
        }

        [Test]
        public void Test03_CulturalInstitutions_StaffPrestigeAndDiffusionBoost()
        {
            var world = BronzeAgeNileScenario.CreateDefault(203UL);
            var thebesCulture = world.GetSettlementCulture(1);

            Assert.That(thebesCulture.Institutions.Count, Is.GreaterThanOrEqualTo(1));
            var temple = thebesCulture.Institutions[0];

            float prestigeScore = temple.CalculatePrestigeScore();
            Assert.That(prestigeScore, Is.GreaterThan(30f));
            Assert.That(temple.DiffusionBonusMultiplier, Is.GreaterThanOrEqualTo(1.20f));
        }

        [Test]
        public void Test04_CulturalFestivals_ExecutionAndCommodityConsumption()
        {
            var world = BronzeAgeNileScenario.CreateDefault(204UL);
            uint settlementId = 1; // Thebes
            var market = world.GetMarket(settlementId);

            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var initialGrain);
            float startingGrain = initialGrain.CurrentStock;

            // Launch Opet Inundation Festival (7 days)
            var festival = world.Culture.LaunchFestival(
                settlementId,
                "Great Opet Inundation Festival",
                FestivalType.NileInundationOpetFestival,
                CulturalElement.AmunRaSolarRitualsId,
                durationDays: 7,
                world.Clock.CurrentDate,
                world.Chronicle);

            Assert.That(festival.IsActive, Is.True);
            Assert.That(festival.DaysRemaining, Is.EqualTo((byte)7));

            // Step 1 day
            world.Culture.StepDaily(world.Clock.CurrentDate, world.SettlementsMap, world.MarketsMap, world.Chronicle);

            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var afterGrain);
            Assert.That(afterGrain.CurrentStock, Is.LessThan(startingGrain),
                "Festival must consume grain from local market daily.");
            Assert.That(festival.DaysRemaining, Is.EqualTo((byte)6));

            // Complete festival duration
            for (int d = 0; d < 7; d++)
            {
                world.Culture.StepDaily(world.Clock.CurrentDate, world.SettlementsMap, world.MarketsMap, world.Chronicle);
            }

            Assert.That(festival.IsActive, Is.False, "Festival must naturally conclude when duration completes.");
        }

        [Test]
        public void Test05_CulturalDiffusion_TradeShipmentTransmitsCulture()
        {
            var world = BronzeAgeNileScenario.CreateDefault(205UL);

            var thebesCulture = world.GetSettlementCulture(1);
            var byblosCulture = world.GetSettlementCulture(3);

            thebesCulture.SetElementAdoption(CulturalElement.AmunRaSolarRitualsId, 0.85f);
            byblosCulture.SetElementAdoption(CulturalElement.AmunRaSolarRitualsId, 0.05f);

            // Active trade shipment from Thebes (1) to Byblos (3)
            var shipment = new ActiveTransitShipment(
                shipmentId: 201,
                contractId: 1,
                mode: TransportMode.PackDonkey,
                originMarketId: 1,
                destMarketId: 3,
                commodity: CommodityType.LinenTextiles,
                quantity: 40,
                initialEdgeId: 1,
                dispatchedDate: world.Clock.CurrentDate,
                escortSoldiers: 10,
                dailyGrainFeedKg: 5f);
            world.AddShipment(shipment);

            float initialByblosShare = byblosCulture.GetElementAdoption(CulturalElement.AmunRaSolarRitualsId);

            // Step weekly diffusion
            world.Culture.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.RandomProvider.Culture,
                world.Chronicle);

            float postByblosShare = byblosCulture.GetElementAdoption(CulturalElement.AmunRaSolarRitualsId);
            Assert.That(postByblosShare, Is.GreaterThan(initialByblosShare),
                "Active trade shipment must causally diffuse cultural element adoption from origin to destination settlement.");
        }

        [Test]
        public void Test06_CulturalHybridization_CoexistingTraditionsElevatePrestige()
        {
            var world = BronzeAgeNileScenario.CreateDefault(206UL);
            var byblosCulture = world.GetSettlementCulture(3);

            // Seed two robust coexisting traditions (Byblian Shipwrightry + Canaanite Purple Dyeing)
            byblosCulture.SetElementAdoption(CulturalElement.PhoenicianCedarShipwrightryId, 0.40f);
            byblosCulture.SetElementAdoption(CulturalElement.CanaanitePurpleDyeingId, 0.35f);

            float initialPrestige = byblosCulture.CulturalPrestige;

            world.Culture.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.RandomProvider.Culture,
                world.Chronicle);

            Assert.That(byblosCulture.CulturalPrestige, Is.GreaterThanOrEqualTo(initialPrestige),
                "Coexisting harmonious cultural traditions must elevate civic prestige.");
        }

        [Test]
        public void Test07_LiteracyEmergence_ScribalAcademiesElevateLiteracyRate()
        {
            var world = BronzeAgeNileScenario.CreateDefault(207UL);
            var thebesCulture = world.GetSettlementCulture(1);

            // Add Scribal Academy
            thebesCulture.AddInstitution(new CulturalInstitution(
                world.Culture.NextInstitutionId++,
                1,
                "Theban Royal Chancery Scribal Academy",
                CulturalInstitutionType.ScribalAcademyAndLibrary,
                tier: 2,
                staffHeadcount: 30,
                staffPrestige: 0.85f));

            float initialLiteracy = thebesCulture.LiteracyRate;

            // Step monthly
            world.Culture.StepMonthly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.Science,
                world.Chronicle);

            Assert.That(thebesCulture.LiteracyRate, Is.GreaterThan(initialLiteracy),
                "Scribal academies and institutional archives must causally elevate literacy rate over time.");
        }

        [Test]
        public void Test08_TourismAttractions_EffectiveAttractivenessDegradationAndRepair()
        {
            var world = BronzeAgeNileScenario.CreateDefault(208UL);
            var attraction = new TourismAttraction(
                10,
                1,
                "Colossi of Memnon",
                AttractionType.MonumentalArchitecture,
                baseAttractiveness: 80f,
                preservationCondition: 1.0f,
                accessibilityScore: 0.90f);

            float initialEff = attraction.EffectiveAttractiveness;
            Assert.That(initialEff, Is.GreaterThan(60f));

            // Damage attraction by 50%
            attraction.ApplyDamage(0.50f);
            Assert.That(attraction.PreservationCondition, Is.EqualTo(0.50f));
            Assert.That(attraction.EffectiveAttractiveness, Is.LessThan(initialEff));

            // Repair attraction by 40%
            attraction.Repair(0.40f);
            Assert.That(attraction.PreservationCondition, Is.EqualTo(0.90f));
            Assert.That(attraction.EffectiveAttractiveness, Is.GreaterThan(50f));
        }

        [Test]
        public void Test09_TouristFlows_AttractionGeneratesTravelersAndSpending()
        {
            var world = BronzeAgeNileScenario.CreateDefault(209UL);

            var thebes = world.GetSettlement(1);
            var thebesCulture = world.GetSettlementCulture(1);
            thebesCulture.TourismReputation = 90.0f;

            // Ensure Thebes has a major attraction
            thebesCulture.Attractions.Clear();
            thebesCulture.AddAttraction(new TourismAttraction(
                101,
                1,
                "Great Temple of Amun-Ra",
                AttractionType.MonumentalArchitecture,
                baseAttractiveness: 90f,
                preservationCondition: 1.0f,
                accessibilityScore: 0.95f));

            thebesCulture.MonthlyHospitalityRevenueDeben = 0f;
            thebesCulture.MonthlyTouristArrivals = 0;

            world.Culture.StepWeekly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.MarketsMap,
                world.ActiveShipments as List<ActiveTransitShipment>,
                world.RandomProvider.Culture,
                world.Chronicle);

            Assert.That(thebesCulture.MonthlyTouristArrivals, Is.GreaterThan(0u),
                "Prominent cultural attractions and high reputation must generate tourist arrivals from regional centers.");
            Assert.That(thebesCulture.MonthlyHospitalityRevenueDeben, Is.GreaterThan(0f));
        }

        [Test]
        public void Test10_TourismReputation_DisastersCollapseReputation_PeaceRestores()
        {
            var world = BronzeAgeNileScenario.CreateDefault(210UL);
            var thebesCulture = world.GetSettlementCulture(1);
            thebesCulture.TourismReputation = 80.0f;

            // Trigger disaster in Thebes
            world.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SevereCatastrophe, 1);

            Assert.That(thebesCulture.TourismReputation, Is.LessThan(50.0f),
                "Severe natural catastrophes must collapse tourism reputation.");

            float collapsedRep = thebesCulture.TourismReputation;

            // Step monthly in peacetime to observe gradual reputation recovery
            for (int m = 0; m < 5; m++)
            {
                world.Culture.StepMonthly(
                    world.Clock.CurrentDate,
                    world.SettlementsMap,
                    world.Municipalities.AllMunicipalitiesMap,
                    world.MarketsMap,
                    world.Science,
                    world.Chronicle);
            }

            Assert.That(thebesCulture.TourismReputation, Is.GreaterThan(collapsedRep),
                "Peacetime stability and civic safety must gradually restore tourism reputation.");
        }

        [Test]
        public void Test11_HospitalityEconomy_TouristsDepositTaxRevenue()
        {
            var world = BronzeAgeNileScenario.CreateDefault(211UL);
            var thebesMuni = world.GetMunicipality(1);
            var thebesCulture = world.GetSettlementCulture(1);

            float initialTreasury = thebesMuni.MunicipalTreasuryDeben;
            thebesCulture.MonthlyHospitalityRevenueDeben = 100.0f; // 100 deben tourist expenditure

            world.Culture.StepMonthly(
                world.Clock.CurrentDate,
                world.SettlementsMap,
                world.Municipalities.AllMunicipalitiesMap,
                world.MarketsMap,
                world.Science,
                world.Chronicle);

            Assert.That(thebesMuni.MunicipalTreasuryDeben, Is.GreaterThan(initialTreasury),
                "Municipal hospitality tax from tourist spending must be deposited into municipal treasury.");
        }

        [Test]
        public void Test12_NaturalHazard_GeographicVulnerabilityConstraints()
        {
            var world = BronzeAgeNileScenario.CreateDefault(212UL);
            var hazards = world.Hazards;

            var thebesProfile = hazards.GetOrCreateTerritoryProfile(1);
            var byblosProfile = hazards.GetOrCreateTerritoryProfile(3);
            var timnaProfile = hazards.GetOrCreateTerritoryProfile(4);

            thebesProfile.FloodVulnerability = 0.50f;
            thebesProfile.SeismicVulnerability = 0.05f;

            byblosProfile.SeismicVulnerability = 0.60f;
            byblosProfile.FloodVulnerability = 0.05f;

            timnaProfile.FlashFloodVulnerability = 0.70f;
            timnaProfile.FloodVulnerability = 0.0f;

            Assert.That(thebesProfile.GetVulnerability(HazardType.RiverineFlood), Is.GreaterThan(byblosProfile.GetVulnerability(HazardType.RiverineFlood)));
            Assert.That(byblosProfile.GetVulnerability(HazardType.SeismicEarthquake), Is.GreaterThan(thebesProfile.GetVulnerability(HazardType.SeismicEarthquake)));
            Assert.That(timnaProfile.GetVulnerability(HazardType.FlashFloodTorrents), Is.GreaterThan(thebesProfile.GetVulnerability(HazardType.FlashFloodTorrents)));
        }

        [Test]
        public void Test13_DisasterImpact_DemographicCasualtyConservation()
        {
            var world = BronzeAgeNileScenario.CreateDefault(213UL);
            var thebes = world.GetSettlement(1);
            uint initialPop = thebes.TotalPopulation;

            // Trigger Severe Catastrophe Flood
            var disaster = world.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SevereCatastrophe, 1);

            Assert.That(disaster, Is.Not.Null);
            Assert.That(disaster.TotalFatalitiesSustained, Is.GreaterThan(0u));
            Assert.That(thebes.TotalPopulation, Is.EqualTo(initialPop - disaster.TotalFatalitiesSustained),
                "Disaster fatalities must decrement physical cohorts directly, conserving demographic state.");
        }

        [Test]
        public void Test14_DisasterImpact_InfrastructureDestructionAndOvercrowding()
        {
            var world = BronzeAgeNileScenario.CreateDefault(214UL);
            var thebesMuni = world.GetMunicipality(1);
            var thebes = world.GetSettlement(1);

            uint initialHousing = thebesMuni.TotalHousingCapacity;
            float initialSanitation = thebesMuni.OverallSanitationIndex;

            var disaster = world.TriggerNaturalDisaster(HazardType.SeismicEarthquake, HazardMagnitudeTier.SevereCatastrophe, 1);

            Assert.That(thebesMuni.TotalHousingCapacity, Is.LessThan(initialHousing),
                "Earthquake destruction must reduce physical municipal housing capacity.");
            Assert.That(thebesMuni.OverallSanitationIndex, Is.LessThan(initialSanitation),
                "Structural damage to conduits and cisterns must lower sanitation index.");
        }

        [Test]
        public void Test15_DisasterCrossSystem_SecondaryHealthSepsisTrigger()
        {
            var world = BronzeAgeNileScenario.CreateDefault(215UL);
            var thebesHealth = world.GetSettlementHealth(1);
            thebesHealth.ClearAll();

            // Earthquake causes physical crush trauma, triggering battlefield wound sepsis
            var disaster = world.TriggerNaturalDisaster(HazardType.SeismicEarthquake, HazardMagnitudeTier.SevereCatastrophe, 1);

            Assert.That(thebesHealth.TryGetActiveOutbreak(DiseaseDefinition.BattlefieldWoundSepsisId, out var outbreak), Is.True);
            Assert.That(outbreak.ExposedCount, Is.GreaterThan(0u),
                "Earthquake trauma and crush wounds must inject secondary wound sepsis outbreak into HealthEngine.");
        }

        [Test]
        public void Test16_DisasterCrossSystem_MarketStockDestruction()
        {
            var world = BronzeAgeNileScenario.CreateDefault(216UL);
            var market = world.GetMarket(1);

            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var initialGrain);
            float startingGrain = initialGrain.CurrentStock;

            world.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SevereCatastrophe, 1);

            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var afterGrain);
            Assert.That(afterGrain.CurrentStock, Is.LessThan(startingGrain),
                "Riverine flood inundation must destroy stored grain stock in riverside warehouses.");
        }

        [Test]
        public void Test17_EmergencyResponse_GranaryDispensesEmergencyRations()
        {
            var world = BronzeAgeNileScenario.CreateDefault(217UL);
            var market = world.GetMarket(1);

            var disaster = world.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SevereCatastrophe, 1);
            disaster.CurrentPhase = DisasterResponsePhase.EmergencyReliefDistribution;
            disaster.PhaseDaysRemaining = 5;

            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var initialGrain);
            float grainBefore = initialGrain.CurrentStock;

            world.Hazards.StepDaily(world.Clock.CurrentDate, world.SettlementsMap, world.MarketsMap, world.Chronicle);

            market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainAfter);
            Assert.That(grainAfter.CurrentStock, Is.LessThan(grainBefore),
                "Emergency relief phase must dispense grain rations from granary to feed displaced survivors.");
        }

        [Test]
        public void Test18_DisasterReconstruction_CivicLaborRestoresInfrastructure()
        {
            var world = BronzeAgeNileScenario.CreateDefault(218UL);
            var thebesMuni = world.GetMunicipality(1);

            world.TriggerNaturalDisaster(HazardType.SeismicEarthquake, HazardMagnitudeTier.SignificantDisaster, 1);
            Assert.That(world.Hazards.ReconstructionProjects.Count, Is.GreaterThanOrEqualTo(1));

            var project = world.Hazards.ReconstructionProjects[0];
            uint housingBeforeRecon = thebesMuni.TotalHousingCapacity;

            // Step weekly to complete reconstruction project
            for (int w = 0; w < 30; w++)
            {
                world.Hazards.StepWeekly(
                    world.Clock.CurrentDate,
                    world.SettlementsMap,
                    world.Municipalities.AllMunicipalitiesMap,
                    world.MarketsMap,
                    world.Culture,
                    world.RandomProvider.NaturalHazards,
                    world.Chronicle);
            }

            Assert.That(thebesMuni.TotalHousingCapacity, Is.GreaterThan(housingBeforeRecon),
                "Completed civic reconstruction project must restore housing capacity and repair infrastructure.");
        }

        [Test]
        public void Test19_DisasterScienceLoop_GeneratesEngineeringConstraintProblem()
        {
            var world = BronzeAgeNileScenario.CreateDefault(219UL);
            world.Science.ProblemQueue.Clear();

            // Severe earthquake creates structural failures
            world.TriggerNaturalDisaster(HazardType.SeismicEarthquake, HazardMagnitudeTier.SevereCatastrophe, 1);

            Assert.That(world.Science.ProblemQueue.Count, Is.GreaterThanOrEqualTo(1));

            var activeProblems = new List<ResearchProblem>();
            world.Science.ProblemQueue.PopulateActiveProblems(activeProblems);

            bool foundEngineeringProblem = false;
            for (int i = 0; i < activeProblems.Count; i++)
            {
                if (activeProblems[i].Category == ProblemCategory.InfrastructureConstraint &&
                    (activeProblems[i].Domains & ProblemDomain.Infrastructure) != 0)
                {
                    foundEngineeringProblem = true;
                    break;
                }
            }

            Assert.That(foundEngineeringProblem, Is.True,
                "Catastrophic natural disaster must causally inject an InfrastructureConstraint problem into Science.ProblemQueue.");
        }

        [Test]
        public void Test20_HistoricalMemory_RecordsDisasterInChronicleAndMemory()
        {
            var world = BronzeAgeNileScenario.CreateDefault(220UL);
            var thebesCulture = world.GetSettlementCulture(1);
            thebesCulture.Memories.Clear();

            world.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SevereCatastrophe, 1);

            Assert.That(thebesCulture.Memories.Count, Is.GreaterThanOrEqualTo(1));
            var memory = thebesCulture.Memories[0];

            Assert.That(memory.EventType, Is.EqualTo(InternationalEventType.NaturalDisasterDamageSustained));
            Assert.That(memory.ImpactMagnitude, Is.LessThan(0f), "Disaster memory must have negative grievance/grief magnitude.");

            float initialMag = memory.ImpactMagnitude;
            for (int m = 0; m < 12; m++)
            {
                memory.StepMonthly();
            }

            Assert.That(memory.ImpactMagnitude, Is.GreaterThan(initialMag),
                "Historical disaster memory must gradually attenuate over decades of generational succession.");
        }

        [Test]
        public void Test21_BitForBitDeterminism_IdenticalRunsProduceIdenticalCultureAndHazards()
        {
            const ulong seed = 888999UL;

            var worldA = BronzeAgeNileScenario.CreateDefault(seed);
            worldA.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SevereCatastrophe, 1);
            worldA.StepDays(30);

            var worldB = BronzeAgeNileScenario.CreateDefault(seed);
            worldB.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SevereCatastrophe, 1);
            worldB.StepDays(30);

            var cA = worldA.GetSettlementCulture(1);
            var cB = worldB.GetSettlementCulture(1);

            Assert.That(cB.CulturalPrestige, Is.EqualTo(cA.CulturalPrestige));
            Assert.That(cB.TourismReputation, Is.EqualTo(cA.TourismReputation));
            Assert.That(cB.SocialCohesion, Is.EqualTo(cA.SocialCohesion));
            Assert.That(cB.LiteracyRate, Is.EqualTo(cA.LiteracyRate));

            Assert.That(worldB.GetSettlement(1).TotalPopulation, Is.EqualTo(worldA.GetSettlement(1).TotalPopulation));
        }

        [Test]
        public void Test22_SaveLoad_MidpointByteInvariance()
        {
            const ulong seed = 555666UL;

            // Continuous 60 days
            var worldContinuous = BronzeAgeNileScenario.CreateDefault(seed);
            worldContinuous.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SignificantDisaster, 1);
            worldContinuous.StepDays(60);

            // Midpoint save at 30 days and restore
            var worldMidpoint = BronzeAgeNileScenario.CreateDefault(seed);
            worldMidpoint.TriggerNaturalDisaster(HazardType.RiverineFlood, HazardMagnitudeTier.SignificantDisaster, 1);
            worldMidpoint.StepDays(30);

            var saveDto = SaveLoadCoordinator.Save(worldMidpoint);

            var worldRestored = BronzeAgeNileScenario.CreateDefault(seed);
            worldRestored.ClearAll();
            SaveLoadCoordinator.Restore(worldRestored, saveDto);
            worldRestored.StepDays(30);

            var cCont = worldContinuous.GetSettlementCulture(1);
            var cRest = worldRestored.GetSettlementCulture(1);

            Assert.That(cRest.CulturalPrestige, Is.EqualTo(cCont.CulturalPrestige));
            Assert.That(cRest.SocialCohesion, Is.EqualTo(cCont.SocialCohesion));
            Assert.That(worldRestored.GetSettlement(1).TotalPopulation, Is.EqualTo(worldContinuous.GetSettlement(1).TotalPopulation));
        }

        [Test]
        public void Test23_Performance_ZeroManagedAllocationsInSteadyState()
        {
            var world = BronzeAgeNileScenario.CreateDefault(777888UL);

            // Warm up
            world.StepDays(14);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long before = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(allocated, Is.EqualTo(0L),
                $"Culture, Tourism, and Natural Hazards systems must allocate 0 managed heap bytes during steady-state weekly steps, but allocated {allocated} bytes.");
        }

        [Test]
        public void Test24_LongRunStability_100YearMultiCitySimulation()
        {
            var world = BronzeAgeNileScenario.CreateDefault(999111UL);

            world.StepDays(360); // JIT Warmup
            var sw = System.Diagnostics.Stopwatch.StartNew();
            world.StepDays(36000); // 100 years
            sw.Stop();

            double ticksPerSec = 36000.0 / Math.Max(0.001, sw.Elapsed.TotalSeconds);
            TestContext.Out.WriteLine($"[100-YEAR CULTURE & HAZARDS COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0),
                "100-year full culture & hazards simulation must sustain > 25,000 ticks/second.");

            uint[] populatedSettlements = new uint[] { 1, 3, 4 };
            for (int i = 0; i < populatedSettlements.Length; i++)
            {
                uint sId = populatedSettlements[i];
                var settlement = world.GetSettlement(sId);
                var sCulture = world.GetSettlementCulture(sId);

                Assert.That(settlement.TotalPopulation, Is.GreaterThan(0u), $"Settlement {sId} must maintain positive population.");
                Assert.That(float.IsNaN(sCulture.CulturalPrestige), Is.False);
                Assert.That(float.IsInfinity(sCulture.CulturalPrestige), Is.False);
                Assert.That(sCulture.CulturalPrestige, Is.GreaterThanOrEqualTo(0.0f));
            }
        }

        [Test]
        public void Test25_LongRunStability_200YearSimulationStability()
        {
            var world = BronzeAgeNileScenario.CreateDefault(333222UL);

            var sw = System.Diagnostics.Stopwatch.StartNew();
            world.StepDays(72000); // 200 years
            sw.Stop();

            double ticksPerSec = 72000.0 / Math.Max(0.001, sw.Elapsed.TotalSeconds);
            TestContext.Out.WriteLine($"[200-YEAR CULTURE & HAZARDS COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0),
                "200-year full culture & hazards simulation must sustain > 25,000 ticks/second.");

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
