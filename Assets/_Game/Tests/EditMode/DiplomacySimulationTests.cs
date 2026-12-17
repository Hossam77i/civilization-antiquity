using System;
using System.Diagnostics;
using Game.Core.Random;
using Game.Simulation.Diplomacy;
using Game.Simulation.Politics;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class DiplomacySimulationTests
    {
        private SimulationWorld CreateTestWorld(ulong seed = 4242UL)
        {
            return BronzeAgeNileScenario.CreateDefault(seed);
        }

        #region 1. Core Scenarios (A - I)

        [Test]
        public void Test01_ScenarioA_AllianceCounterBalancing_RisingHegemonSpursDefensiveCoalition()
        {
            var world = CreateTestWorld(101UL);
            // Kemet expands aggressively into a regional hegemon (>55% of regional wealth).
            var kemet = world.GetPolity(1);
            kemet.TreasurySilverDeben = 30000f;
            kemet.GranaryGrainTons = 5000f;

            // Per-Ramses (2) and Gubla (3) are secondary states with trust.
            // On monthly step, balance of power evaluation triggers defensive counter-balancing alliance!
            world.StepDays(35); // Run past month boundary

            bool allianceFound = false;
            for (int i = 0; i < world.Diplomacy.Treaties.Count; i++)
            {
                var t = world.Diplomacy.Treaties[i];
                if (t.IsActive && t.MutualDefense && t.IsParty(2) && t.IsParty(3))
                {
                    allianceFound = true;
                    Assert.That(t.Type, Is.EqualTo(TreatyType.DefensiveAlliance));
                    break;
                }
            }

            Assert.That(allianceFound, Is.True, "Secondary polities must form defensive counter-balancing alliance against hegemon.");
        }

        [Test]
        public void Test02_ScenarioB_TreatyViolationsAndCausalMemory_UnprovokedInvasionCollapsesTrust()
        {
            var world = CreateTestWorld(102UL);
            var initialRel = world.Diplomacy.FindRelationship(1, 3);
            Assert.That(initialRel, Is.Not.Null);
            float initialTrust = initialRel.Trust;
            Assert.That(initialTrust, Is.GreaterThan(0.50f));

            // Kemet declares unprovoked war on Gubla
            world.Diplomacy.DeclareWar(1, 3, world.Clock.CurrentDate, "Imperial Territorial Expansion", world.Chronicle);

            var postRel = world.Diplomacy.FindRelationship(1, 3);
            Assert.That(postRel.AtWar, Is.True);
            Assert.That(postRel.Trust, Is.EqualTo(0.0f));
            Assert.That(postRel.Hostility, Is.EqualTo(1.0f));
            Assert.That(postRel.GrievanceDebt, Is.GreaterThanOrEqualTo(500f));

            // Verify memory entry was recorded
            bool hasInvasionMemory = false;
            for (int i = 0; i < postRel.Memories.Count; i++)
            {
                if (postRel.Memories[i].MemoryType == DiplomaticMemoryType.UnprovokedInvasion)
                {
                    hasInvasionMemory = true;
                    Assert.That(postRel.Memories[i].Impact, Is.LessThan(-0.70f));
                    break;
                }
            }
            Assert.That(hasInvasionMemory, Is.True, "Unprovoked invasion memory must be causal and recorded.");
        }

        [Test]
        public void Test03_ScenarioC_ForeignClaimantAndSuccessionInterference_AltersSuccessionOdds()
        {
            var world = CreateTestWorld(103UL);
            var polState = world.GetPolityPolitics(1);
            Assert.That(polState.Succession.CandidateCount, Is.GreaterThan(0));

            // Add an external claimant backed by Gubla (3)
            var rivalClaimant = new SuccessionCandidate(
                agentId: 199,
                name: "Prince Amenmesses (Exiled Claimant)",
                dynastyId: 1,
                ageYears: 28,
                claimStrength: 0.30f,
                backingFactionId: 0,
                prestige: 0.40f);
            polState.Succession.AddCandidate(rivalClaimant);

            // Gubla covertly finances rival claimant
            world.Diplomacy.AddForeignInterference(3, 1, targetClaimantId: 199, monthlyFunding: 150f, date: world.Clock.CurrentDate, chronicle: world.Chronicle);

            float initialClaimStrength = rivalClaimant.ClaimStrength;

            // Step weekly for 6 weeks
            world.StepDays(42);

            Assert.That(rivalClaimant.ClaimStrength, Is.GreaterThan(initialClaimStrength), "Foreign financial interference must boost claimant legitimacy/strength.");
        }

        [Test]
        public void Test04_ScenarioD_RebelProxiesAndDeniableWarfare_DestabilizesRivalWithoutWar()
        {
            var world = CreateTestWorld(104UL);
            var polState = world.GetPolityPolitics(1);
            var militaryFaction = polState.FindFaction(3); // Chariot & Military Command
            Assert.That(militaryFaction, Is.Not.Null);

            float initialWealth = militaryFaction.WealthScore;

            // Gubla (3) covertly funds domestic faction in Kemet (1) without declaring war
            world.Diplomacy.AddForeignInterference(3, 1, targetFactionId: 3, monthlyFunding: 200f, date: world.Clock.CurrentDate, chronicle: world.Chronicle);

            // Step weekly for 8 weeks
            world.StepDays(56);

            Assert.That(militaryFaction.WealthScore, Is.GreaterThan(initialWealth), "Covert proxy funding must elevate target faction's wealth score.");
            var rel = world.Diplomacy.FindRelationship(1, 3);
            Assert.That(rel.AtWar, Is.False, "Deniable proxy funding must not trigger immediate overt war state.");
        }

        [Test]
        public void Test05_ScenarioE_SponsoredPiracy_DisruptsMaritimeTradeAndHarvestsPlunder()
        {
            var world = CreateTestWorld(105UL);
            var pirates = world.Diplomacy.FindNonStateActor(3); // Lukka Maritime Raiders
            Assert.That(pirates, Is.Not.Null);
            Assert.That(pirates.Type, Is.EqualTo(NonStateActorType.PirateFlotilla));

            float initialWealth = pirates.WealthDeben;

            // Step 35 days (5 weekly checks)
            world.StepDays(35);

            // Pirates raid target coastal settlements when unsubsidized and aggressive
            Assert.That(pirates.WealthDeben, Is.GreaterThanOrEqualTo(initialWealth));
        }

        [Test]
        public void Test06_ScenarioF_RefugeeFlow_DisplacedCraftsmenIntegrateAndDiffuseTraditions()
        {
            var world = CreateTestWorld(106UL);
            var thebes = world.GetSettlement(1);
            uint initialPop = thebes.TotalPopulation;

            // Dispatch refugee wave from Sinai territory (4) to Thebes (1)
            world.Diplomacy.DispatchRefugeeFlow(
                originTerritoryId: 4,
                destinationSettlementId: 1,
                headcount: 150,
                skillLevel: 0.70f,
                craftSpec: 1, // BronzeWorking
                culturalTradition: "Levantine Metallurgy",
                transitDays: 14,
                carriesEpidemic: false,
                date: world.Clock.CurrentDate,
                chronicle: world.Chronicle);

            // Advance 7 days (mid-transit)
            world.StepDays(7);
            Assert.That(thebes.TotalPopulation, Is.EqualTo(initialPop), "Refugees must not arrive before transit days elapse.");

            // Advance remaining 8 days (arrival)
            world.StepDays(8);
            Assert.That(thebes.TotalPopulation, Is.EqualTo(initialPop + 150), "Refugees must integrate into destination settlement population upon arrival.");
        }

        [Test]
        public void Test07_ScenarioG_MercenaryContractDefault_TurnsRogueAndRevolts()
        {
            var world = CreateTestWorld(107UL);
            var kemet = world.GetPolity(1);
            var mercenaries = world.Diplomacy.FindNonStateActor(4); // Medjay Desert Auxiliaries
            Assert.That(mercenaries, Is.Not.Null);

            // Hire mercenaries for 100 deben/month for 180 days
            world.Diplomacy.HireMercenaryCompany(mercenaries.ActorId, 1, 100f, 180, world.Clock.CurrentDate, world.Chronicle);
            Assert.That(mercenaries.IsUnderContract, Is.True);

            // Drain Kemet's treasury to simulate sovereign default
            kemet.TreasurySilverDeben = 10f;

            // Step past month boundary (31 days)
            world.StepDays(31);

            Assert.That(mercenaries.IsUnderContract, Is.False, "Defaulted mercenary company must immediately cancel contract.");
            Assert.That(mercenaries.Aggression, Is.EqualTo(1.0f), "Betrayed mercenaries must turn hyper-aggressive rogue.");

            var rel = world.Diplomacy.FindRelationship(mercenaries.ActorId, 1);
            Assert.That(rel.Hostility, Is.GreaterThanOrEqualTo(0.95f));
            Assert.That(rel.Trust, Is.EqualTo(0.0f));
        }

        [Test]
        public void Test08_ScenarioH_TribalClientPartialCompliance_SubsidiesRestrainRaiding()
        {
            var world = CreateTestWorld(108UL);
            var nomads = world.Diplomacy.FindNonStateActor(1); // Shasu Pastoral Host
            Assert.That(nomads, Is.Not.Null);

            // Pay generous monthly subsidy from Kemet
            world.Diplomacy.PaySubsidy(nomads.ActorId, 1, 100f);
            Assert.That(nomads.SubsidizedByKingdomId, Is.EqualTo(1));

            int raidsBefore = nomads.RaidCount;
            // Step 30 days
            world.StepDays(30);

            Assert.That(nomads.RaidCount, Is.EqualTo(raidsBefore), "Subsidized client tribe must refrain from predatory raiding.");
        }

        [Test]
        public void Test09_ScenarioI_IntelligenceDeception_DisseminatedBeliefDiffersFromReality()
        {
            var world = CreateTestWorld(109UL);

            // Plant deceptive intel: Kemet tricks Gubla into believing Kemet only has 300 soldiers (actual is 1500)
            world.Diplomacy.RecordIntelligence(
                observerId: 3,
                subjectId: 1,
                topic: IntelligenceTopic.MilitaryStrength,
                estimatedVal: 300f,
                actualVal: 1500f,
                confidence: 0.85f,
                date: world.Clock.CurrentDate,
                reliability: InformationReliabilityTier.SecondHandReport,
                isDeception: true);

            var report = world.Diplomacy.GetIntelligence(3, 1, IntelligenceTopic.MilitaryStrength);
            Assert.That(report, Is.Not.Null);
            Assert.That(report.IsDeception, Is.True);
            Assert.That(report.EstimatedValue, Is.EqualTo(300f));
            Assert.That(report.ActualValue, Is.EqualTo(1500f));
            Assert.That(report.Confidence, Is.EqualTo(0.85f));
            Assert.That(report.EstimatedValue, Is.Not.EqualTo(report.ActualValue), "Belief must strictly diverge from reality in deception.");
        }

        #endregion

        #region 2. Multi-Dimensional Relations & Dynamics

        [Test]
        public void Test10_MultiDimensionalRelations_CompositeDispositionCalculation()
        {
            var rel = new DiplomaticRelationship(1, 2)
            {
                Trust = 0.90f,
                Respect = 0.80f,
                EconomicInterdependence = 0.70f,
                Hostility = 0.05f,
                GrievanceDebt = 0f,
                AtWar = false
            };

            float disp = rel.ComputeDisposition(1, new HistoricalDate(-1250, 1, 1));
            Assert.That(disp, Is.GreaterThan(0.40f), "High trust and economic interdependence must yield strongly positive disposition.");

            // Introduce war and grievances
            rel.AtWar = true;
            rel.Hostility = 0.90f;
            rel.GrievanceDebt = 600f;

            float dispAtWar = rel.ComputeDisposition(1, new HistoricalDate(-1250, 1, 1));
            Assert.That(dispAtWar, Is.LessThan(0.0f), "War and grievances must drive composite disposition deeply negative.");
        }

        [Test]
        public void Test11_GenerationalMemory_AttenuatesOverDecadesViaExponentialDecay()
        {
            var memory = new DiplomaticMemory(1, DiplomaticMemoryType.GenerousAidSent, new HistoricalDate(-1250, 1, 1), 0.80f, 0.05f);

            float weightYear0 = memory.GetEffectiveWeight(new HistoricalDate(-1250, 1, 1));
            Assert.That(weightYear0, Is.EqualTo(0.80f));

            // 14 years later (~one half-life for 0.05 decay)
            float weightYear14 = memory.GetEffectiveWeight(new HistoricalDate(-1236, 1, 1));
            Assert.That(weightYear14, Is.LessThan(0.45f).And.GreaterThan(0.35f));

            // 50 years later
            float weightYear50 = memory.GetEffectiveWeight(new HistoricalDate(-1200, 1, 1));
            Assert.That(weightYear50, Is.LessThan(0.10f), "Memory must attenuate to negligible levels over half a century.");
        }

        [Test]
        public void Test12_Treaties_TributeTransfersWealth_AndDetectsInsolvencyDefault()
        {
            var world = CreateTestWorld(112UL);
            var kemet = world.GetPolity(1);
            var perRamses = world.GetPolity(2);

            float kemetInitialTreasury = kemet.TreasurySilverDeben;
            float perRamsesInitialTreasury = perRamses.TreasurySilverDeben;

            // Vassalage treaty: Per-Ramses (2) pays 120 deben/year (10 deben/month) to Kemet (1)
            world.Diplomacy.ProposeTreaty(
                TreatyType.VassalageTributePact,
                signatoryA: 2,
                signatoryB: 1,
                signDate: world.Clock.CurrentDate,
                annualTribute: 120f);

            // Step monthly diplomacy obligations directly
            world.Diplomacy.StepMonthly(world.Clock.CurrentDate, world.PolitiesMap, world.Chronicle);

            Assert.That(perRamses.TreasurySilverDeben, Is.EqualTo(perRamsesInitialTreasury - 10f));
            Assert.That(kemet.TreasurySilverDeben, Is.EqualTo(kemetInitialTreasury + 10f));
        }

        [Test]
        public void Test13_DiplomaticMission_PhysicalTravelDaysAndCargoDelivery()
        {
            var world = CreateTestWorld(113UL);
            var gubla = world.GetPolity(3);
            float gublaInitialSilver = gubla.TreasurySilverDeben;

            // Dispatch envoy from Kemet to Gubla with 250 silver
            world.Diplomacy.DispatchMission(
                originId: 1,
                destinationId: 3,
                type: DiplomaticMissionType.ForeignAidDelivery,
                envoyName: "Royal Scribe Hori",
                skill: 0.85f,
                transitDays: 20,
                silver: 250f,
                grain: 50f,
                proposedTreaty: null,
                chronicle: world.Chronicle,
                date: world.Clock.CurrentDate);

            // Step 10 days (in transit)
            world.StepDays(10);
            Assert.That(gubla.TreasurySilverDeben, Is.EqualTo(gublaInitialSilver));

            // Step remaining 11 days (arrived)
            world.StepDays(11);
            Assert.That(gubla.TreasurySilverDeben, Is.EqualTo(gublaInitialSilver + 250f), "Carried cargo must physically arrive and transfer to destination polity.");
        }

        [Test]
        public void Test14_IntelligenceReport_ConfidenceDecaysWithFreshness()
        {
            var report = new IntelligenceReport(
                1, 1, 2, IntelligenceTopic.EconomicTreasury, 3000f, 3200f, 0.90f,
                new HistoricalDate(-1250, 1, 1), InformationReliabilityTier.DiplomaticDispatch);

            Assert.That(report.Confidence, Is.EqualTo(0.90f));

            // Advance 10 weekly cycles (70 days)
            for (int w = 0; w < 10; w++)
            {
                report.StepWeekly(7);
            }

            Assert.That(report.Confidence, Is.LessThan(0.75f), "Intelligence confidence must attenuate as freshness degrades.");
            Assert.That(report.FreshnessDays, Is.EqualTo(70));
        }

        [Test]
        public void Test15_CovertOperations_InfiltrationProgressAndCounterIntelDiscovery()
        {
            var world = CreateTestWorld(115UL);

            // Launch reconnaissance operation
            var op = world.Diplomacy.LaunchCovertOperation(
                initiatorId: 1,
                targetId: 3,
                opType: EspionageMissionType.MilitaryReconnaissance,
                startDate: world.Clock.CurrentDate,
                monthlyFunding: 40f,
                initialInfiltration: 0.50f,
                discoveryRisk: 0.01f);

            Assert.That(op.Status, Is.EqualTo(EspionageStatus.Active));
            float initialProgress = op.Progress;

            // Step 21 days (3 weekly cycles)
            world.StepDays(21);

            Assert.That(op.Progress, Is.GreaterThan(initialProgress), "Covert operation must progress towards execution over time.");
        }

        [Test]
        public void Test16_EconomicFeedback_TradeTreatyConcessionsIncreaseEconomicInterdependence()
        {
            var world = CreateTestWorld(116UL);
            var rel = world.Diplomacy.FindRelationship(1, 3);
            Assert.That(rel, Is.Not.Null);

            float initialInterdep = rel.EconomicInterdependence;
            world.Diplomacy.ProposeTreaty(TreatyType.BilateralTradeAgreement, 1, 3, world.Clock.CurrentDate, tariffDiscount: 0.50f);

            Assert.That(rel.EconomicInterdependence, Is.GreaterThan(initialInterdep), "Trade agreement tariff reductions must causally expand economic interdependence.");
        }

        [Test]
        public void Test17_MilitaryFeedback_MutualDefensePactTriggersJointWarEntry()
        {
            var world = CreateTestWorld(117UL);
            // Kemet (1) and Per-Ramses (2) have a mutual defense alliance
            // Shasu (4) attacks Per-Ramses (2)
            world.Diplomacy.DeclareWar(4, 2, world.Clock.CurrentDate, "Sinai Bedouin Incursion", world.Chronicle);

            var allyRel = world.Diplomacy.FindRelationship(1, 4);
            Assert.That(allyRel.AtWar, Is.True, "Mutual defense signatory must automatically enter war in defense of ally.");
            Assert.That(allyRel.Hostility, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test18_RefugeeEpidemic_CarriesHealthRiskAcrossBorders()
        {
            var world = CreateTestWorld(118UL);

            var flow = world.Diplomacy.DispatchRefugeeFlow(
                originTerritoryId: 4,
                destinationSettlementId: 1,
                headcount: 200,
                skillLevel: 0.50f,
                craftSpec: 2,
                culturalTradition: "Foreign Labor",
                transitDays: 1,
                carriesEpidemic: true,
                date: world.Clock.CurrentDate,
                chronicle: world.Chronicle);

            Assert.That(flow.CarriesEpidemic, Is.True);
            world.StepDays(2);
            Assert.That(flow.HasArrived, Is.True);
        }

        #endregion

        #region 3. Determinism, Save/Load & Steady-State Verification

        [Test]
        public void Test19_Diplomacy_SaveLoad_FullRoundTrip_BitForBitInvariance()
        {
            var world = CreateTestWorld(99999UL);
            world.StepDays(35);

            var rel = world.Diplomacy.FindRelationship(1, 2);
            Assert.That(rel, Is.Not.Null);

            // Save to DTO
            var saveData = world.SaveState();
            Assert.That(saveData.DiplomaticRelationships.Count, Is.GreaterThan(0));
            Assert.That(saveData.Treaties.Count, Is.GreaterThan(0));
            Assert.That(saveData.NonStateActors.Count, Is.GreaterThan(0));

            // Restore into clean world
            var restoredWorld = BronzeAgeNileScenario.CreateDefault(88888UL);
            restoredWorld.RestoreState(saveData);

            var restoredRel = restoredWorld.Diplomacy.FindRelationship(1, 2);
            Assert.That(restoredRel, Is.Not.Null);
            Assert.That(restoredRel.Trust, Is.EqualTo(rel.Trust));
            Assert.That(restoredRel.Hostility, Is.EqualTo(rel.Hostility));
            Assert.That(restoredRel.EconomicInterdependence, Is.EqualTo(rel.EconomicInterdependence));
            Assert.That(restoredWorld.Diplomacy.Treaties.Count, Is.EqualTo(world.Diplomacy.Treaties.Count));
            Assert.That(restoredWorld.Diplomacy.NonStateActors.Count, Is.EqualTo(world.Diplomacy.NonStateActors.Count));

            // Continue both worlds 30 days; assert exact invariance
            world.StepDays(30);
            restoredWorld.StepDays(30);

            Assert.That(restoredRel.Trust, Is.EqualTo(rel.Trust));
            Assert.That(restoredRel.Hostility, Is.EqualTo(rel.Hostility));
        }

        [Test]
        public void Test20_Diplomacy_DeterministicReplay_ProducesIdenticalOutcomes()
        {
            var worldA = CreateTestWorld(77123UL);
            var worldB = CreateTestWorld(77123UL);

            worldA.StepDays(60);
            worldB.StepDays(60);

            var relA = worldA.Diplomacy.FindRelationship(1, 3);
            var relB = worldB.Diplomacy.FindRelationship(1, 3);

            Assert.That(relA.Trust, Is.EqualTo(relB.Trust));
            Assert.That(relA.Hostility, Is.EqualTo(relB.Hostility));
            Assert.That(relA.ComputeDisposition(1, worldA.Clock.CurrentDate), Is.EqualTo(relB.ComputeDisposition(1, worldB.Clock.CurrentDate)));
        }

        [Test]
        public void Test21_SteadyStateSimulation_ZeroHeapAllocations()
        {
            var world = CreateTestWorld(55555UL);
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
        public void Test22_CenturyScale_100YearSimulation_RemainsStableAndRobust()
        {
            var world = CreateTestWorld(33333UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(36000); // 100 years = 36,000 days
            sw.Stop();

            double ticksPerSec = 36000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[100-YEAR DIPLOMACY RUN COMPLETE] 36,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");

            for (uint i = 1; i <= 3; i++)
            {
                for (uint j = i + 1; j <= 4; j++)
                {
                    var rel = world.Diplomacy.FindRelationship(i, j);
                    if (rel != null)
                    {
                        float disp = rel.ComputeDisposition(i, world.Clock.CurrentDate);
                        Assert.That(disp, Is.GreaterThanOrEqualTo(-1.0f).And.LessThanOrEqualTo(1.0f));
                    }
                }
            }
        }

        [Test]
        public void Test23_MultiCentury_200YearSimulation_HighThroughput()
        {
            var world = CreateTestWorld(44444UL);

            var sw = Stopwatch.StartNew();
            world.StepDays(72000); // 200 years = 72,000 days
            sw.Stop();

            double ticksPerSec = 72000.0 / (sw.ElapsedMilliseconds / 1000.0);
            Console.WriteLine($"\n[200-YEAR DIPLOMACY RUN COMPLETE] 72,000 days in {sw.ElapsedMilliseconds} ms ({ticksPerSec:F0} ticks/sec).\n");

            Assert.That(ticksPerSec, Is.GreaterThan(25000.0), "Throughput must exceed 25,000 days/sec.");
        }

        #endregion
    }
}
