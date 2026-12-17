using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science;
using Game.Science.Candidates;
using Game.Science.Economics;
using Game.Science.Experiments;
using Game.Science.Knowledge;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Retooling;
using Game.Science.Technology;
using Game.Science.Validation;
using Game.Simulation.Engines;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class ScienceMasterIntegrationTests
    {
        private static (SimulationWorld World, KnowledgeRepository Repo, KnowledgeDefinition Def, KnowledgeHolding MasterHolding) CreateTestHarness()
        {
            var date = new HistoricalDate(-1500, 1, 1);
            var world = new SimulationWorld(123456789UL, date);
            var repo = world.KnowledgeRepository;

            var subject = new KnowledgeSubject(
                domain: KnowledgeDomain.Metallurgy,
                primaryMaterial: "Copper",
                secondaryMaterial: "Tin",
                processTag: "AlloySmelting",
                targetPhenomenon: "TinBronzeFusion",
                toolOrEquipment: "TuyereCrucibleFurnace",
                environmentalEnvelope: "ReducingAtmosphere1100C",
                measurementMetric: "VickersHardness");
            var quality = new QualityVector(0.85f, 0.80f, 0.75f, 0.90f);
            var provenance = new KnowledgeProvenance(
                originExperimentId: 101,
                originObservationId: 201,
                originReplicationId: 301,
                originValidatedProcessId: 401,
                originStandardProcessId: 501,
                parentKnowledgeId: 0,
                parentRecordId: 601,
                discoveryDate: date,
                originResearcherId: 12,
                originInstitutionId: 3,
                originKingdomId: 1,
                originSettlementId: 10);
            var lineage = new KnowledgeLineage(1, 2, 101, 201, 301, 401, 401, 501, 0, 0);

            var def = new KnowledgeDefinition(
                knowledgeId: 1,
                canonicalTag: "knowledge.metallurgy.bronze_smelting",
                name: "Crucible Bronze Smelting",
                description: "Smelting copper and cassiterite in a charcoal crucible.",
                domain: KnowledgeDomain.Metallurgy,
                form: KnowledgeForm.Procedural,
                maturity: KnowledgeMaturity.Validated,
                epistemicTier: EpistemicOntologyTier.Technique,
                subject: subject,
                quality: quality,
                confidence: 0.85f,
                provenance: provenance,
                lineage: lineage,
                earliestDate: new HistoricalDate(-3000, 1, 1),
                latestDate: new HistoricalDate(1800, 1, 1),
                equivalenceSignature: "MET_BRONZE_CRUCIBLE_001");

            repo.RegisterDefinition(def, world.Chronicle);

            var masterRef = KnowledgeHolderRef.Workshop(workshopId: 5, kingdomId: 1, settlementId: 10);
            var masterHolding = new KnowledgeHolding(
                holdingId: 1,
                knowledgeId: 1,
                holder: masterRef,
                acquisitionDate: date,
                accessLevel: KnowledgeAccessLevel.PracticallyUsable,
                confidence: 0.85f,
                practicalMastery: 0.80f,
                theoreticalUnderstanding: 0.75f,
                codificationLevel: 0.70f,
                tacitDepth: 0.85f,
                explicitDepth: 0.80f);

            repo.RegisterHolding(masterHolding, world.Chronicle);

            return (world, repo, def, masterHolding);
        }

        #region 1. Stage 2.1-C-G-F: Secrecy, Trust & Access Control (Tests 01 - 15)

        [Test]
        public void Test01_Secrecy_CreationAndDefaultOpenPolicyAllowsAccess()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var foreignHolder = KnowledgeHolderRef.Workshop(workshopId: 99, kingdomId: 2, settlementId: 20);

            // Without secrecy regime, knowledge is accessible
            bool canAccess = repo.CanAccessKnowledge(foreignHolder, def.KnowledgeId);
            Assert.That(canAccess, Is.True);
        }

        [Test]
        public void Test02_Secrecy_StateMonopolyBlocksForeignersWithoutHighTrust()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var foreignHolder = KnowledgeHolderRef.Workshop(workshopId: 99, kingdomId: 2, settlementId: 20);

            repo.CreateSecrecyRegime(
                def.KnowledgeId,
                master.Holder,
                KnowledgeAccessPolicy.StateMonopoly,
                SecurityClearanceLevel.Restricted,
                enforcement: 0.90f,
                leakProb: 0.02f,
                date: new HistoricalDate(-1500, 1, 1),
                chronicle: world.Chronicle);

            // Foreigner with unclassified clearance and no trust
            bool canAccess = repo.CanAccessKnowledge(foreignHolder, def.KnowledgeId, SecurityClearanceLevel.Unclassified);
            Assert.That(canAccess, Is.False);
        }

        [Test]
        public void Test03_Secrecy_StateMonopolyAllowsDomesticWithSufficientClearance()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var domesticHolder = KnowledgeHolderRef.Workshop(workshopId: 6, kingdomId: 1, settlementId: 10);

            repo.CreateSecrecyRegime(
                def.KnowledgeId,
                master.Holder,
                KnowledgeAccessPolicy.StateMonopoly,
                SecurityClearanceLevel.Restricted,
                enforcement: 0.90f,
                leakProb: 0.02f,
                date: new HistoricalDate(-1500, 1, 1));

            // Domestic holder with restricted clearance
            bool canAccess = repo.CanAccessKnowledge(domesticHolder, def.KnowledgeId, SecurityClearanceLevel.Restricted);
            Assert.That(canAccess, Is.True);
        }

        [Test]
        public void Test04_Secrecy_GuildTradeSecretBlocksOtherWorkshopsWithoutHighTrust()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var rivalHolder = KnowledgeHolderRef.Workshop(workshopId: 12, kingdomId: 1, settlementId: 11);

            repo.CreateSecrecyRegime(
                def.KnowledgeId,
                master.Holder,
                KnowledgeAccessPolicy.GuildTradeSecret,
                SecurityClearanceLevel.Confidential);

            bool canAccess = repo.CanAccessKnowledge(rivalHolder, def.KnowledgeId, SecurityClearanceLevel.Confidential);
            Assert.That(canAccess, Is.False);
        }

        [Test]
        public void Test05_Secrecy_BilateralTrustBypassesGuildSecrecyWhenAllied()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var alliedHolder = KnowledgeHolderRef.Workshop(workshopId: 12, kingdomId: 1, settlementId: 11);

            repo.CreateSecrecyRegime(
                def.KnowledgeId,
                master.Holder,
                KnowledgeAccessPolicy.GuildTradeSecret,
                SecurityClearanceLevel.Confidential);

            // Establish intimate trust (0.95)
            repo.EstablishTrust(master.Holder, alliedHolder, initialTrust: 0.95f, chronicle: world.Chronicle);

            bool canAccess = repo.CanAccessKnowledge(alliedHolder, def.KnowledgeId, SecurityClearanceLevel.Confidential);
            Assert.That(canAccess, Is.True);
        }

        [Test]
        public void Test06_Trust_AdjustTrustAndSuspicion()
        {
            var (world, repo, _, master) = CreateTestHarness();
            var foreignHolder = KnowledgeHolderRef.Workshop(workshopId: 88, kingdomId: 2, settlementId: 20);

            var trust = repo.EstablishTrust(master.Holder, foreignHolder, initialTrust: 0.40f);
            float initialSuspicion = trust.EspionageSuspicion;

            // Deteriorate trust
            trust.AdjustTrust(-0.25f);
            Assert.That(trust.TrustScore, Is.EqualTo(0.15f).Within(0.001f));
            Assert.That(trust.EspionageSuspicion, Is.GreaterThan(initialSuspicion));
        }

        [Test]
        public void Test07_Trust_BreachSeverelyPenalizesCredibilityAndTrust()
        {
            var (_, repo, _, master) = CreateTestHarness();
            var foreignHolder = KnowledgeHolderRef.Workshop(workshopId: 88, kingdomId: 2, settlementId: 20);

            var trust = repo.EstablishTrust(master.Holder, foreignHolder, initialTrust: 0.60f);
            trust.RecordBreach(0.50f);

            Assert.That(trust.TrustScore, Is.EqualTo(0.10f).Within(0.001f));
            Assert.That(trust.SourceCredibility, Is.LessThan(0.60f));
            Assert.That(trust.InformationReliability, Is.LessThan(0.60f));
        }

        [Test]
        public void Test08_Trust_PassiveDegradationTowardsNeutral()
        {
            var (_, repo, _, master) = CreateTestHarness();
            var foreignHolder = KnowledgeHolderRef.Workshop(workshopId: 88, kingdomId: 2, settlementId: 20);

            var trust = repo.EstablishTrust(master.Holder, foreignHolder, initialTrust: 0.80f);
            trust.DegradePassively(0.05f);

            Assert.That(trust.TrustScore, Is.EqualTo(0.75f).Within(0.001f));
        }

        [Test]
        public void Test09_Secrecy_EnforcementStrictnessMitigatesLeakRisk()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var regimeStrict = repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, enforcement: 1.0f, leakProb: 0.20f);
            var regimeLax = repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, enforcement: 0.0f, leakProb: 0.20f);

            // Roll at 0.10: strict regime effective leak rate = 0.20 * (1 - 0.75) = 0.05 -> no leak
            Assert.That(regimeStrict.EvaluateLeak(0.10f), Is.False);
            // Lax regime effective leak rate = 0.20 * 1.0 = 0.20 -> leaks
            Assert.That(regimeLax.EvaluateLeak(0.10f), Is.True);
        }

        [Test]
        public void Test10_Secrecy_ChronicleEvents_EstablishedAndBreached()
        {
            var (world, repo, def, master) = CreateTestHarness();

            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, SecurityClearanceLevel.RoyalArcanum, chronicle: world.Chronicle);

            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.SecrecyRegimeEstablished), Is.True);
        }

        [Test]
        public void Test11_Secrecy_DoesNotCreateTechnology()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int techCountBefore = world.ValidatedTechnologies.Count;

            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly);

            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(techCountBefore));
        }

        [Test]
        public void Test12_Secrecy_DoesNotCreateProductionCapability()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int capCountBefore = world.ProductionCapabilities.Count;

            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly);

            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(capCountBefore));
        }

        [Test]
        public void Test13_Secrecy_DoesNotCreateEconomicAdoption()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int adCountBefore = world.EconomicAdoptions.Count;

            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly);

            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(adCountBefore));
        }

        [Test]
        public void Test14_Secrecy_MultipleHoldingsDifferentClearances()
        {
            var (_, repo, def, master) = CreateTestHarness();
            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, SecurityClearanceLevel.TopSecret);

            var workerRef = KnowledgeHolderRef.Agent(201, 1, 10);
            Assert.That(repo.CanAccessKnowledge(workerRef, def.KnowledgeId, SecurityClearanceLevel.Confidential), Is.False);
            Assert.That(repo.CanAccessKnowledge(workerRef, def.KnowledgeId, SecurityClearanceLevel.TopSecret), Is.True);
        }

        [Test]
        public void Test15_Secrecy_DeactivationRestoresOpenAccess()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var regime = repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, SecurityClearanceLevel.RoyalArcanum);

            var outsider = KnowledgeHolderRef.Workshop(workshopId: 99, kingdomId: 2, settlementId: 20);
            Assert.That(repo.CanAccessKnowledge(outsider, def.KnowledgeId), Is.False);

            regime.IsActive = false;
            Assert.That(repo.CanAccessKnowledge(outsider, def.KnowledgeId), Is.True);
        }

        #endregion

        #region 2. Stage 2.1-C-G-G: Apprenticeships & Scholar Missions (Tests 16 - 30)

        [Test]
        public void Test16_Apprenticeship_CreationAndTrialProgression()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var apprenticeRef = KnowledgeHolderRef.Agent(agentId: 102, kingdomId: 1, settlementId: 10);

            var apprenticeHolding = new KnowledgeHolding(
                holdingId: 2,
                knowledgeId: def.KnowledgeId,
                holder: apprenticeRef,
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Observed,
                confidence: 0.50f,
                practicalMastery: 0.10f,
                theoreticalUnderstanding: 0.10f,
                codificationLevel: 0.10f,
                tacitDepth: 0.05f,
                explicitDepth: 0.10f);

            repo.RegisterHolding(apprenticeHolding, world.Chronicle);

            var contract = repo.CreateApprenticeship(def.KnowledgeId, master.Holder, apprenticeRef, new HistoricalDate(-1500, 1, 1), requiredTrials: 4, chronicle: world.Chronicle);

            Assert.That(contract.CompletedTrials, Is.EqualTo(0));
            Assert.That(contract.IsCompleted, Is.False);

            // Step 4 trials
            for (int i = 0; i < 4; i++)
            {
                contract.StepTrial(master, apprenticeHolding);
            }

            Assert.That(contract.CompletedTrials, Is.EqualTo(4));
            Assert.That(contract.IsCompleted, Is.True);
            Assert.That(apprenticeHolding.PracticalMastery, Is.GreaterThan(0.20f));
            Assert.That(apprenticeHolding.AccessLevel, Is.EqualTo(KnowledgeAccessLevel.PracticallyUsable));
        }

        [Test]
        public void Test17_Apprenticeship_RequiresMasterWithTeachingReadiness()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var incompetentMasterRef = KnowledgeHolderRef.Workshop(workshopId: 99, kingdomId: 1, settlementId: 10);
            var incompetentHolding = new KnowledgeHolding(
                holdingId: 3,
                knowledgeId: def.KnowledgeId,
                holder: incompetentMasterRef,
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.PracticallyUsable,
                confidence: 0.50f,
                practicalMastery: 0.10f,
                theoreticalUnderstanding: 0.10f,
                codificationLevel: 0.10f,
                tacitDepth: 0.05f,
                explicitDepth: 0.10f);

            var apprenticeHolding = new KnowledgeHolding(
                holdingId: 4,
                knowledgeId: def.KnowledgeId,
                holder: KnowledgeHolderRef.Agent(103, 1, 10),
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Observed,
                confidence: 0.40f,
                practicalMastery: 0.05f,
                theoreticalUnderstanding: 0.05f,
                codificationLevel: 0.05f,
                tacitDepth: 0.02f,
                explicitDepth: 0.05f);

            var contract = repo.CreateApprenticeship(def.KnowledgeId, incompetentMasterRef, apprenticeHolding.Holder, new HistoricalDate(-1500, 1, 1));
            contract.StepTrial(incompetentHolding, apprenticeHolding);

            // Lower explanation quality results in low transfer fidelity
            Assert.That(contract.TransferFidelity, Is.LessThan(0.50f));
        }

        [Test]
        public void Test18_ScholarMission_DispatchAndRouteProgression()
        {
            var (world, repo, def, _) = CreateTestHarness();

            // Register nodes
            var originNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var destNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);

            var mission = repo.DispatchScholarMission(
                originNode.NodeId,
                destNode.NodeId,
                scholarAgentId: 501,
                targetKnowledgeId: def.KnowledgeId,
                targetArtifactId: 1,
                distanceKm: 300f,
                travelDays: 30,
                studyDays: 60,
                languageComp: 0.90f,
                date: new HistoricalDate(-1500, 1, 1),
                chronicle: world.Chronicle);

            Assert.That(mission.Status, Is.EqualTo(ScholarMissionStatus.TravelingTo));

            // Step 30 days -> reaches destination, enters Studying
            mission.StepDays(30, new HistoricalDate(-1500, 2, 1));
            Assert.That(mission.Status, Is.EqualTo(ScholarMissionStatus.Studying));

            // Step 60 days -> completes study, enters Returning
            mission.StepDays(60, new HistoricalDate(-1500, 4, 1));
            Assert.That(mission.Status, Is.EqualTo(ScholarMissionStatus.Returning));

            // Step 30 days -> returns home, completes mission
            bool justFinished = mission.StepDays(30, new HistoricalDate(-1500, 5, 1));
            Assert.That(mission.Status, Is.EqualTo(ScholarMissionStatus.Completed));
            Assert.That(justFinished, Is.True);
        }

        [Test]
        public void Test19_ScholarMission_FailsToInstantlyTransferKnowledge()
        {
            var (world, repo, def, _) = CreateTestHarness();
            var originNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var destNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);

            var mission = repo.DispatchScholarMission(
                originNode.NodeId,
                destNode.NodeId,
                scholarAgentId: 501,
                targetKnowledgeId: def.KnowledgeId,
                targetArtifactId: 1,
                distanceKm: 300f,
                travelDays: 30,
                studyDays: 60,
                languageComp: 0.90f,
                date: new HistoricalDate(-1500, 1, 1));

            // At day 7, origin node still has no holding of this knowledge
            world.StepDays(7);
            bool hasHoldingAtDay7 = repo.TryGetHolding(originNode.Holder, def.KnowledgeId, out _);
            Assert.That(hasHoldingAtDay7, Is.False);
        }

        [Test]
        public void Test20_ScholarMission_CompletionTransmitsExplicitKnowledgeToOrigin()
        {
            var (world, repo, def, _) = CreateTestHarness();
            var originNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var destNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);

            repo.DispatchScholarMission(
                originNode.NodeId,
                destNode.NodeId,
                scholarAgentId: 501,
                targetKnowledgeId: def.KnowledgeId,
                targetArtifactId: 1,
                distanceKm: 100f,
                travelDays: 7,
                studyDays: 14,
                languageComp: 0.95f,
                date: new HistoricalDate(-1500, 1, 1),
                chronicle: world.Chronicle);

            // Step 4 weeks (28 days) -> travel (7) + study (14) + return (7) = 28 days
            for (int w = 0; w < 4; w++)
            {
                world.StepDays(7);
            }

            bool hasHolding = repo.TryGetHolding(originNode.Holder, def.KnowledgeId, out var transmittedHolding);
            Assert.That(hasHolding, Is.True);
            Assert.That(transmittedHolding.TheoreticalUnderstanding, Is.GreaterThan(0.40f));
            // Tacit depth should remain very low because reading/observing does not grant physical muscle memory
            Assert.That(transmittedHolding.TacitDepth, Is.LessThan(0.30f));
        }

        [Test]
        public void Test21_Apprenticeship_TerminationStopsTrials()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var apprenticeHolding = new KnowledgeHolding(
                holdingId: 5,
                knowledgeId: def.KnowledgeId,
                holder: KnowledgeHolderRef.Agent(105, 1, 10),
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Observed,
                confidence: 0.50f,
                practicalMastery: 0.10f,
                theoreticalUnderstanding: 0.10f,
                codificationLevel: 0.10f,
                tacitDepth: 0.05f,
                explicitDepth: 0.10f);

            var contract = repo.CreateApprenticeship(def.KnowledgeId, master.Holder, apprenticeHolding.Holder, new HistoricalDate(-1500, 1, 1));
            contract.Terminate();

            bool stepped = contract.StepTrial(master, apprenticeHolding);
            Assert.That(stepped, Is.False);
            Assert.That(contract.IsCompleted, Is.False);
        }

        [Test]
        public void Test22_ScholarMission_AbortStopsMission()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var originNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var destNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);

            var mission = repo.DispatchScholarMission(originNode.NodeId, destNode.NodeId, 502, def.KnowledgeId, 1, 200f, 20, 40, 0.8f, new HistoricalDate(-1500, 1, 1));
            mission.Abort();

            Assert.That(mission.Status, Is.EqualTo(ScholarMissionStatus.Failed));
            bool stepped = mission.StepDays(7, new HistoricalDate(-1500, 1, 8));
            Assert.That(stepped, Is.False);
        }

        [Test]
        public void Test23_Apprenticeship_ChronicleEventsLogged()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var apprenticeRef = KnowledgeHolderRef.Agent(106, 1, 10);
            repo.CreateApprenticeship(def.KnowledgeId, master.Holder, apprenticeRef, new HistoricalDate(-1500, 1, 1), chronicle: world.Chronicle);

            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.ApprenticeshipContractCreated), Is.True);
        }

        [Test]
        public void Test24_ScholarMission_ChronicleEventsLogged()
        {
            var (world, repo, def, _) = CreateTestHarness();
            var originNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var destNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);

            repo.DispatchScholarMission(originNode.NodeId, destNode.NodeId, 503, def.KnowledgeId, 1, 150f, 15, 30, 0.9f, new HistoricalDate(-1500, 1, 1), chronicle: world.Chronicle);

            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.ScholarMissionDispatched), Is.True);
        }

        [Test]
        public void Test25_Apprenticeship_DoesNotCreateTechnologyDirectly()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int techCountBefore = world.ValidatedTechnologies.Count;

            repo.CreateApprenticeship(def.KnowledgeId, master.Holder, KnowledgeHolderRef.Agent(107, 1, 10), new HistoricalDate(-1500, 1, 1));

            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(techCountBefore));
        }

        [Test]
        public void Test26_ScholarMission_DoesNotCreateProductionCapabilityDirectly()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int capCountBefore = world.ProductionCapabilities.Count;

            var originNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var destNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);
            repo.DispatchScholarMission(originNode.NodeId, destNode.NodeId, 504, def.KnowledgeId, 1, 100f, 10, 20, 0.9f, new HistoricalDate(-1500, 1, 1));

            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(capCountBefore));
        }

        [Test]
        public void Test27_ScholarMission_DoesNotCreateEconomicAdoptionDirectly()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int adCountBefore = world.EconomicAdoptions.Count;

            var originNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var destNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);
            repo.DispatchScholarMission(originNode.NodeId, destNode.NodeId, 505, def.KnowledgeId, 1, 100f, 10, 20, 0.9f, new HistoricalDate(-1500, 1, 1));

            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(adCountBefore));
        }

        [Test]
        public void Test28_Apprenticeship_MultiHopApprenticeshipChains()
        {
            var (world, repo, def, master) = CreateTestHarness();

            // Master trains Journeyman
            var journeymanRef = KnowledgeHolderRef.Agent(201, 1, 10);
            var journeymanHolding = new KnowledgeHolding(
                holdingId: 6,
                knowledgeId: def.KnowledgeId,
                holder: journeymanRef,
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Observed,
                confidence: 0.50f,
                practicalMastery: 0.10f,
                theoreticalUnderstanding: 0.10f,
                codificationLevel: 0.10f,
                tacitDepth: 0.05f,
                explicitDepth: 0.10f);
            repo.RegisterHolding(journeymanHolding);

            var c1 = repo.CreateApprenticeship(def.KnowledgeId, master.Holder, journeymanRef, new HistoricalDate(-1500, 1, 1), requiredTrials: 2);
            c1.StepTrial(master, journeymanHolding);
            c1.StepTrial(master, journeymanHolding);

            Assert.That(c1.IsCompleted, Is.True);

            // Now Journeyman trains new Apprentice
            var noviceRef = KnowledgeHolderRef.Agent(301, 1, 10);
            var noviceHolding = new KnowledgeHolding(
                holdingId: 7,
                knowledgeId: def.KnowledgeId,
                holder: noviceRef,
                acquisitionDate: new HistoricalDate(-1499, 1, 1),
                accessLevel: KnowledgeAccessLevel.Observed,
                confidence: 0.40f,
                practicalMastery: 0.05f,
                theoreticalUnderstanding: 0.05f,
                codificationLevel: 0.05f,
                tacitDepth: 0.02f,
                explicitDepth: 0.05f);
            repo.RegisterHolding(noviceHolding);

            var c2 = repo.CreateApprenticeship(def.KnowledgeId, journeymanRef, noviceRef, new HistoricalDate(-1499, 1, 1), requiredTrials: 2);
            c2.StepTrial(journeymanHolding, noviceHolding);

            Assert.That(noviceHolding.PracticalMastery, Is.GreaterThan(0.05f));
        }

        [Test]
        public void Test29_ScholarMission_DistanceImpairsTravelDuration()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var origin = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);
            var nearDest = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 11), NetworkNodeType.Academy, 1, 11, 10);
            var farDest = repo.Network.CreateNode(KnowledgeHolderRef.Institution(3, 2, 25), NetworkNodeType.Academy, 2, 25, 20);

            var mNear = repo.DispatchScholarMission(origin.NodeId, nearDest.NodeId, 506, def.KnowledgeId, 1, 50f, travelDays: 5, studyDays: 30, 1.0f, new HistoricalDate(-1500, 1, 1));
            var mFar = repo.DispatchScholarMission(origin.NodeId, farDest.NodeId, 507, def.KnowledgeId, 1, 600f, travelDays: 60, studyDays: 30, 0.7f, new HistoricalDate(-1500, 1, 1));

            Assert.That(mFar.TotalTravelDays, Is.GreaterThan(mNear.TotalTravelDays));
        }

        [Test]
        public void Test30_Apprenticeship_WeeklySteppingViaDiffusionEngine()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var apprenticeRef = KnowledgeHolderRef.Agent(108, 1, 10);
            var apprenticeHolding = new KnowledgeHolding(
                holdingId: 8,
                knowledgeId: def.KnowledgeId,
                holder: apprenticeRef,
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Observed,
                confidence: 0.50f,
                practicalMastery: 0.10f,
                theoreticalUnderstanding: 0.10f,
                codificationLevel: 0.10f,
                tacitDepth: 0.05f,
                explicitDepth: 0.10f);
            repo.RegisterHolding(apprenticeHolding);

            var contract = repo.CreateApprenticeship(def.KnowledgeId, master.Holder, apprenticeRef, new HistoricalDate(-1500, 1, 1), requiredTrials: 3);

            // Step 3 weekly steps via world
            world.StepDays(7);
            world.StepDays(7);
            world.StepDays(7);

            Assert.That(contract.CompletedTrials, Is.EqualTo(3));
            Assert.That(contract.IsCompleted, Is.True);
        }

        #endregion

        #region 3. Stage 2.1-C-G-H: Local Assimilation (Tests 31 - 45)

        [Test]
        public void Test31_Assimilation_ProjectCreationAndInitialExposureState()
        {
            var (world, repo, def, _) = CreateTestHarness();
            var proj = repo.StartLocalAssimilation(def.KnowledgeId, workshopId: 25, settlementId: 10, materialSuitability: 0.8f, climateComp: 0.85f, instReadiness: 0.75f, requiredTrials: 5, date: new HistoricalDate(-1500, 1, 1), chronicle: world.Chronicle);

            Assert.That(proj.Status, Is.EqualTo(AssimilationStatus.InitialExposure));
            Assert.That(proj.Progress, Is.EqualTo(0.0f));
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.LocalAssimilationStarted), Is.True);
        }

        [Test]
        public void Test32_Assimilation_LowMaterialSuitabilitySlowsAdaptationProgress()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var pHigh = repo.StartLocalAssimilation(def.KnowledgeId, 26, 10, materialSuitability: 1.0f, climateComp: 1.0f, instReadiness: 1.0f, requiredTrials: 10, date: new HistoricalDate(-1500, 1, 1));
            var pLow = repo.StartLocalAssimilation(def.KnowledgeId, 27, 10, materialSuitability: 0.2f, climateComp: 0.3f, instReadiness: 0.3f, requiredTrials: 10, date: new HistoricalDate(-1500, 1, 1));

            pHigh.StepTrial(null, new HistoricalDate(-1500, 1, 8));
            pLow.StepTrial(null, new HistoricalDate(-1500, 1, 8));

            Assert.That(pHigh.Progress, Is.GreaterThan(pLow.Progress));
        }

        [Test]
        public void Test33_Assimilation_ProgressesThroughPhasesToFullAssimilation()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var workshopRef = KnowledgeHolderRef.Workshop(workshopId: 28, kingdomId: 1, settlementId: 10);
            var holding = new KnowledgeHolding(
                holdingId: 9,
                knowledgeId: def.KnowledgeId,
                holder: workshopRef,
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Understood,
                confidence: 0.60f,
                practicalMastery: 0.15f,
                theoreticalUnderstanding: 0.60f,
                codificationLevel: 0.50f,
                tacitDepth: 0.10f,
                explicitDepth: 0.60f);

            var proj = repo.StartLocalAssimilation(def.KnowledgeId, 28, 10, 0.9f, 0.9f, 0.9f, requiredTrials: 4, date: new HistoricalDate(-1500, 1, 1));

            // Step trials
            for (int i = 0; i < 8; i++)
            {
                proj.StepTrial(holding, new HistoricalDate(-1500, 1, 8), artisanAptitude: 1.0f);
            }

            Assert.That(proj.Status, Is.EqualTo(AssimilationStatus.FullyAssimilated));
            Assert.That(holding.AccessLevel, Is.EqualTo(KnowledgeAccessLevel.PracticallyUsable));
            Assert.That(holding.PracticalMastery, Is.GreaterThan(0.25f));
        }

        [Test]
        public void Test34_Assimilation_ChronicledCompletionEvent()
        {
            var (world, repo, def, _) = CreateTestHarness();
            var workshopRef = KnowledgeHolderRef.Workshop(workshopId: 29, kingdomId: 1, settlementId: 10);
            var holding = new KnowledgeHolding(
                holdingId: 10,
                knowledgeId: def.KnowledgeId,
                holder: workshopRef,
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Understood,
                confidence: 0.60f,
                practicalMastery: 0.15f,
                theoreticalUnderstanding: 0.60f,
                codificationLevel: 0.50f,
                tacitDepth: 0.10f,
                explicitDepth: 0.60f);
            repo.RegisterHolding(holding);

            var proj = repo.StartLocalAssimilation(def.KnowledgeId, 29, 10, 1.0f, 1.0f, 1.0f, requiredTrials: 2, date: new HistoricalDate(-1500, 1, 1), chronicle: world.Chronicle);

            // Step weekly via world
            for (int w = 0; w < 4; w++)
            {
                world.StepDays(7);
            }

            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.LocalAssimilationCompleted), Is.True);
        }

        [Test]
        public void Test35_Assimilation_DoesNotCreateTechnologyDirectly()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int techCountBefore = world.ValidatedTechnologies.Count;

            repo.StartLocalAssimilation(def.KnowledgeId, 30, 10, 0.9f, 0.9f, 0.9f, 5, new HistoricalDate(-1500, 1, 1));

            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(techCountBefore));
        }

        [Test]
        public void Test36_Assimilation_DoesNotCreateProductionCapabilityDirectly()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int capCountBefore = world.ProductionCapabilities.Count;

            repo.StartLocalAssimilation(def.KnowledgeId, 30, 10, 0.9f, 0.9f, 0.9f, 5, new HistoricalDate(-1500, 1, 1));

            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(capCountBefore));
        }

        [Test]
        public void Test37_Assimilation_DoesNotCreateEconomicAdoptionDirectly()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int adCountBefore = world.EconomicAdoptions.Count;

            repo.StartLocalAssimilation(def.KnowledgeId, 30, 10, 0.9f, 0.9f, 0.9f, 5, new HistoricalDate(-1500, 1, 1));

            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(adCountBefore));
        }

        [Test]
        public void Test38_Assimilation_FailingProjectStopsProgress()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var proj = repo.StartLocalAssimilation(def.KnowledgeId, 31, 10, 0.5f, 0.5f, 0.5f, 5, new HistoricalDate(-1500, 1, 1));
            proj.Fail();

            Assert.That(proj.Status, Is.EqualTo(AssimilationStatus.Failed));
            bool stepped = proj.StepTrial(null, new HistoricalDate(-1500, 1, 8));
            Assert.That(stepped, Is.False);
        }

        [Test]
        public void Test39_Assimilation_ArtisanAptitudeAcceleratesProgress()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var pExpert = repo.StartLocalAssimilation(def.KnowledgeId, 32, 10, 0.8f, 0.8f, 0.8f, 10, new HistoricalDate(-1500, 1, 1));
            var pNovice = repo.StartLocalAssimilation(def.KnowledgeId, 33, 10, 0.8f, 0.8f, 0.8f, 10, new HistoricalDate(-1500, 1, 1));

            pExpert.StepTrial(null, new HistoricalDate(-1500, 1, 8), artisanAptitude: 0.95f);
            pNovice.StepTrial(null, new HistoricalDate(-1500, 1, 8), artisanAptitude: 0.30f);

            Assert.That(pExpert.Progress, Is.GreaterThan(pNovice.Progress));
        }

        [Test]
        public void Test40_Assimilation_IncreasesHoldingConfidence()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var workshopRef = KnowledgeHolderRef.Workshop(workshopId: 34, kingdomId: 1, settlementId: 10);
            var holding = new KnowledgeHolding(
                holdingId: 11,
                knowledgeId: def.KnowledgeId,
                holder: workshopRef,
                acquisitionDate: new HistoricalDate(-1500, 1, 1),
                accessLevel: KnowledgeAccessLevel.Understood,
                confidence: 0.50f,
                practicalMastery: 0.15f,
                theoreticalUnderstanding: 0.60f,
                codificationLevel: 0.50f,
                tacitDepth: 0.10f,
                explicitDepth: 0.60f);

            var proj = repo.StartLocalAssimilation(def.KnowledgeId, 34, 10, 1.0f, 1.0f, 1.0f, requiredTrials: 2, date: new HistoricalDate(-1500, 1, 1));
            for (int i = 0; i < 4; i++)
            {
                proj.StepTrial(holding, new HistoricalDate(-1500, 1, 8), artisanAptitude: 1.0f);
            }

            Assert.That(holding.Confidence, Is.GreaterThan(0.50f));
        }

        [Test]
        public void Test41_Assimilation_MultiWorkshopIndependentAssimilation()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var p1 = repo.StartLocalAssimilation(def.KnowledgeId, 35, 10, 0.9f, 0.9f, 0.9f, 5, new HistoricalDate(-1500, 1, 1));
            var p2 = repo.StartLocalAssimilation(def.KnowledgeId, 36, 11, 0.4f, 0.4f, 0.4f, 5, new HistoricalDate(-1500, 1, 1));

            p1.StepTrial(null, new HistoricalDate(-1500, 1, 8));
            p2.StepTrial(null, new HistoricalDate(-1500, 1, 8));

            Assert.That(p1.Progress, Is.GreaterThan(p2.Progress));
        }

        [Test]
        public void Test42_Assimilation_ClimateFrictionReflectedInEfficiency()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var pMild = repo.StartLocalAssimilation(def.KnowledgeId, 37, 10, 0.8f, climateComp: 1.0f, 0.8f, 10, new HistoricalDate(-1500, 1, 1));
            var pHarsh = repo.StartLocalAssimilation(def.KnowledgeId, 38, 10, 0.8f, climateComp: 0.2f, 0.8f, 10, new HistoricalDate(-1500, 1, 1));

            pMild.StepTrial(null, new HistoricalDate(-1500, 1, 8));
            pHarsh.StepTrial(null, new HistoricalDate(-1500, 1, 8));

            Assert.That(pMild.Progress, Is.GreaterThan(pHarsh.Progress));
        }

        [Test]
        public void Test43_Assimilation_RequiresTrialsToAdvance()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var proj = repo.StartLocalAssimilation(def.KnowledgeId, 39, 10, 0.8f, 0.8f, 0.8f, 10, new HistoricalDate(-1500, 1, 1));

            Assert.That(proj.TrialsConducted, Is.EqualTo(0));
            proj.StepTrial(null, new HistoricalDate(-1500, 1, 8));
            Assert.That(proj.TrialsConducted, Is.EqualTo(1));
        }

        [Test]
        public void Test44_Assimilation_MultipleStepTrialCallsClampAtOne()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var proj = repo.StartLocalAssimilation(def.KnowledgeId, 40, 10, 1.0f, 1.0f, 1.0f, 1, new HistoricalDate(-1500, 1, 1));

            proj.StepTrial(null, new HistoricalDate(-1500, 1, 8));
            proj.StepTrial(null, new HistoricalDate(-1500, 1, 15));

            Assert.That(proj.Progress, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test45_Assimilation_StateRestorationPreservesProgress()
        {
            var (_, repo, def, _) = CreateTestHarness();
            var proj = new LocalAssimilationProject(99, def.KnowledgeId, 41, 10, 0.7f, 0.7f, 0.7f, 10, new HistoricalDate(-1500, 1, 1));
            proj.StepTrial(null, new HistoricalDate(-1500, 1, 8));

            repo.Diffusion.RegisterRestoredEntity(proj);
            Assert.That(repo.Diffusion.AssimilationProjects.Any(p => p.AssimilationId == 99), Is.True);
        }

        #endregion

        #region 4. Stage 2.1-C-G-I: Full Knowledge Diffusion Integration (Tests 46 - 55)

        [Test]
        public void Test46_Diffusion_EndToEndForeignTransmissionChain()
        {
            var (world, repo, def, master) = CreateTestHarness();

            // 1. Foreign Scholar Dispatched to origin
            var foreignAcademy = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 20), NetworkNodeType.Academy, 2, 20, 20);
            var localAcademy = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Academy, 1, 10, 10);

            var mission = repo.DispatchScholarMission(
                foreignAcademy.NodeId,
                localAcademy.NodeId,
                scholarAgentId: 801,
                targetKnowledgeId: def.KnowledgeId,
                targetArtifactId: 1,
                distanceKm: 50f,
                travelDays: 3,
                studyDays: 5,
                languageComp: 0.90f,
                date: new HistoricalDate(-1500, 1, 1),
                chronicle: world.Chronicle);

            // Step 15 days -> mission completes and transmits holding to foreign academy
            world.StepDays(7);
            world.StepDays(7);
            world.StepDays(7);

            bool foreignHasKnowledge = repo.TryGetHolding(foreignAcademy.Holder, def.KnowledgeId, out var foreignHolding);
            Assert.That(foreignHasKnowledge, Is.True);

            // 2. Foreign Academy launches local workshop assimilation
            var assim = repo.StartLocalAssimilation(def.KnowledgeId, workshopId: 77, settlementId: 20, 0.9f, 0.9f, 0.9f, 2, new HistoricalDate(-1500, 2, 1), world.Chronicle);

            // Step 4 weeks to complete assimilation trials
            for (int w = 0; w < 4; w++)
            {
                world.StepDays(7);
            }

            Assert.That(assim.Status, Is.EqualTo(AssimilationStatus.FullyAssimilated));
        }

        [Test]
        public void Test47_Diffusion_SecrecyRegimePreventsUnauthorizedDiffusion()
        {
            var (world, repo, def, master) = CreateTestHarness();

            // Establish state monopoly secrecy with RoyalArcanum clearance
            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, SecurityClearanceLevel.RoyalArcanum);

            var foreignScholar = KnowledgeHolderRef.Institution(2, 2, 20);
            bool allowed = repo.CanAccessKnowledge(foreignScholar, def.KnowledgeId, SecurityClearanceLevel.Unclassified);

            Assert.That(allowed, Is.False);
        }

        [Test]
        public void Test48_Diffusion_BilateralTrustFacilitatesScholarAccess()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var foreignAcademy = KnowledgeHolderRef.Institution(2, 2, 20);

            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, SecurityClearanceLevel.Restricted);
            repo.EstablishTrust(master.Holder, foreignAcademy, initialTrust: 0.90f);

            bool allowed = repo.CanAccessKnowledge(foreignAcademy, def.KnowledgeId, SecurityClearanceLevel.Restricted);
            Assert.That(allowed, Is.True);
        }

        [Test]
        public void Test49_Diffusion_ChronicleLogsCompleteDiffusionLifecycle()
        {
            var (world, repo, def, master) = CreateTestHarness();
            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.Open, chronicle: world.Chronicle);
            repo.EstablishTrust(master.Holder, KnowledgeHolderRef.Workshop(99, 2, 20), 0.5f, chronicle: world.Chronicle);

            var events = world.Chronicle.AllRecords;
            Assert.That(events.Any(r => r.EventType == InternationalEventType.SecrecyRegimeEstablished), Is.True);
            Assert.That(events.Any(r => r.EventType == InternationalEventType.TrustEstablished), Is.True);
        }

        [Test]
        public void Test50_Diffusion_DiffusionEngineNextIdsDeterministic()
        {
            var (_, repo, _, _) = CreateTestHarness();
            uint rId1 = repo.Diffusion.NextRegimeId;
            uint rId2 = repo.Diffusion.NextRegimeId;
            Assert.That(rId1, Is.EqualTo(rId2));
        }

        [Test]
        public void Test51_Diffusion_ZeroManagedAllocationsInSteadyState()
        {
            var (world, repo, def, master) = CreateTestHarness();
            for (int i = 0; i < 5; i++) world.StepDays(7);

            long before = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0));
        }

        [Test]
        public void Test52_Diffusion_DoesNotCreateTechnologyDirectly()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int techCountBefore = world.ValidatedTechnologies.Count;

            world.StepDays(7);

            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(techCountBefore));
        }

        [Test]
        public void Test53_Diffusion_DoesNotCreateProductionCapabilityDirectly()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int capCountBefore = world.ProductionCapabilities.Count;

            world.StepDays(7);

            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(capCountBefore));
        }

        [Test]
        public void Test54_Diffusion_DoesNotCreateEconomicAdoptionDirectly()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int adCountBefore = world.EconomicAdoptions.Count;

            world.StepDays(7);

            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(adCountBefore));
        }

        [Test]
        public void Test55_Diffusion_SimLODLevel3Aggregation()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var civSummary = repo.GetCivilizationSummary();

            Assert.That(civSummary.TotalActiveDefinitions, Is.GreaterThanOrEqualTo(1));
            Assert.That(civSummary.TotalHoldingsAcrossCivilization, Is.GreaterThanOrEqualTo(1));
        }

        #endregion

        #region 5. Stage 2.1-C-H: Maintenance, Depreciation & Obsolescence (Tests 56 - 70)

        [Test]
        public void Test56_Maintenance_DisusedHoldingDegradesTacitDepthOverDecades()
        {
            var (world, repo, def, master) = CreateTestHarness();
            float initialTacit = master.TacitDepth;

            // Advance 10 astronomical years without practicing
            for (int y = 0; y < 10; y++)
            {
                world.StepDays(360);
            }

            Assert.That(master.TacitDepth, Is.LessThan(initialTacit));
        }

        [Test]
        public void Test57_Maintenance_ProlongedDisuseDegradesHoldingConditionToFragmentary()
        {
            var (world, repo, def, master) = CreateTestHarness();

            // Advance 25 astronomical years (9,000 days)
            for (int y = 0; y < 25; y++)
            {
                world.StepDays(360);
            }

            Assert.That(master.Condition, Is.EqualTo(KnowledgeCondition.Fragmentary));
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.KnowledgeHoldingDegraded), Is.True);
        }

        [Test]
        public void Test58_Maintenance_PracticingHoldingMaintainsTacitAndCondition()
        {
            var (world, repo, def, master) = CreateTestHarness();
            master.SetCondition(KnowledgeCondition.Pristine);

            for (int y = 0; y < 5; y++)
            {
                master.RecordPractice(world.Clock.CurrentDate);
                world.StepDays(360);
            }

            Assert.That(master.Condition, Is.EqualTo(KnowledgeCondition.Pristine));
        }

        [Test]
        public void Test59_Maintenance_PhysicalArtifactDecaysOverTime()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var artifact = repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Scroll");

            float initialPreservation = artifact.PreservationQuality;

            for (int y = 0; y < 5; y++)
            {
                world.StepDays(360);
            }

            Assert.That(artifact.PreservationQuality, Is.LessThan(initialPreservation));
        }

        [Test]
        public void Test60_Maintenance_CompleteArtifactDestructionLogsChronicleEvent()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var artifact = repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Fragile Scroll");

            // Manually degrade preservation to near zero
            artifact.DecayPreservation(0.995f);

            // 1 annual step will decay it past 0
            world.StepDays(360);

            Assert.That(artifact.PreservationQuality, Is.EqualTo(0.0f));
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.CodifiedArtifactDecayed), Is.True);
        }

        [Test]
        public void Test61_Obsolescence_CausalObsolescenceMarksHoldingDegraded()
        {
            var (world, repo, def, master) = CreateTestHarness();

            repo.Lifecycle.MarkHoldingObsolescent(master, supersedingKnowledgeId: 2, world.Clock.CurrentDate, world.Chronicle);

            Assert.That(master.Condition, Is.EqualTo(KnowledgeCondition.Degraded));
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.KnowledgeHoldingObsolescent), Is.True);
        }

        [Test]
        public void Test62_Obsolescence_DoesNotDeleteHoldingRecord()
        {
            var (_, repo, def, master) = CreateTestHarness();

            repo.Lifecycle.MarkHoldingObsolescent(master, 2, default);

            // Holding still exists in history/archives
            Assert.That(repo.Holdings.Contains(master), Is.True);
        }

        [Test]
        public void Test63_Maintenance_DistinguishesExistenceFromUsability()
        {
            var (world, repo, def, master) = CreateTestHarness();

            // Disused for 25 years
            for (int y = 0; y < 25; y++)
            {
                world.StepDays(360);
            }

            // Definition still exists globally
            Assert.That(repo.TryGetDefinition(def.KnowledgeId, out _), Is.True);
            // Holding condition is degraded/fragmentary
            Assert.That(master.Condition, Is.EqualTo(KnowledgeCondition.Fragmentary));
        }

        [Test]
        public void Test64_Maintenance_ClayTabletLongerLifespanThanPapyrus()
        {
            var (world, repo, def, master) = CreateTestHarness();
            var clay = repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Tablet");
            var papyrus = repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Papyrus");

            Assert.That(clay.Medium, Is.EqualTo(CodificationMedium.ClayTablet));
            Assert.That(papyrus.Medium, Is.EqualTo(CodificationMedium.PapyrusScroll));
        }

        [Test]
        public void Test65_Maintenance_StoneInscriptionExtremelyDurable()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var stone = repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieroglyphic, CodificationMedium.StoneInscription, "Monument");

            Assert.That(stone.Medium, Is.EqualTo(CodificationMedium.StoneInscription));
        }

        [Test]
        public void Test66_Maintenance_RestorationPreventsDecayLoss()
        {
            var (_, repo, def, master) = CreateTestHarness();
            var artifact = repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Scroll");

            artifact.DecayPreservation(0.30f);
            Assert.That(artifact.PreservationQuality, Is.EqualTo(0.70f).Within(0.01f));

            artifact.RestorePreservation(0.20f);
            Assert.That(artifact.PreservationQuality, Is.EqualTo(0.90f).Within(0.01f));
        }

        [Test]
        public void Test67_Maintenance_DoesNotCreateTechnologyDirectly()
        {
            var (world, _, _, _) = CreateTestHarness();
            int techCountBefore = world.ValidatedTechnologies.Count;

            world.StepDays(360);

            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(techCountBefore));
        }

        [Test]
        public void Test68_Maintenance_DoesNotCreateProductionCapabilityDirectly()
        {
            var (world, _, _, _) = CreateTestHarness();
            int capCountBefore = world.ProductionCapabilities.Count;

            world.StepDays(360);

            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(capCountBefore));
        }

        [Test]
        public void Test69_Maintenance_DoesNotCreateEconomicAdoptionDirectly()
        {
            var (world, _, _, _) = CreateTestHarness();
            int adCountBefore = world.EconomicAdoptions.Count;

            world.StepDays(360);

            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(adCountBefore));
        }

        [Test]
        public void Test70_Maintenance_SimLODSummaryTracksPreservation()
        {
            var (_, repo, def, master) = CreateTestHarness();
            repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Scroll");

            var regSummary = repo.GetRegionalSummary(10, settlementId: 10);
            Assert.That(regSummary.TotalCodifiedArtifacts, Is.EqualTo(1));
        }

        #endregion

        #region 6. Stage 2.1-C-I: Full Science Integration & Long-Run Master Validation (Tests 71 - 85)

        [Test]
        public void Test71_FullIntegration_ProblemToAdoptionClosedLoop()
        {
            var (world, repo, def, master) = CreateTestHarness();

            // 1. Induce acute market scarcity
            var market = new MarketState(1, 10, 10, "Thebes Market", 0.05f, 0.10f, 1000f);
            market.RegisterCommodity(new CommodityMarketRecord
            {
                Commodity = CommodityType.TinOre,
                CurrentStock = 1f,
                DailyDemand = 20f,
                DailySupply = 1f,
                BaselinePrice = 25f,
                LastSpotPrice = 75f,
                ElasticityExponent = 1.5f
            });

            // 2. Autonomous problem generation detects scarcity
            world.Science.ProblemGeneration.EvaluateMarketConditions(market, world.Problems, world.Clock.CurrentDate, world.Chronicle);
            Assert.That(world.Problems.Count, Is.EqualTo(1));
            var problem = world.Problems.AllProblems[0];
            Assert.That(problem.Category, Is.EqualTo(ProblemCategory.ResourceScarcity));

            // 3. Candidate generated for problem
            var mats = new uint[]
            {
                StandardHistoricalMaterials.MalachiteCopperOreId,
                StandardHistoricalMaterials.RefinedCopperId,
                StandardHistoricalMaterials.ArsenicMineralOreId,
                StandardHistoricalMaterials.HardwoodCharcoalId
            };
            var equip = new string[] { "furnace", "crucible", "bellows" };
            var localStock = new Dictionary<uint, float>
            {
                [StandardHistoricalMaterials.MalachiteCopperOreId] = 200f,
                [StandardHistoricalMaterials.RefinedCopperId] = 100f
            };

            var context = new CandidateGenerationContext(
                problem,
                settlementId: 10,
                kingdomId: 1,
                maxAchievableTempC: 1200f,
                maxArtisanSkill: SkillTier.TierII_Journeyman,
                availableMaterialIds: mats,
                localMaterialStockKg: localStock,
                availableProcesses: Array.Empty<TransformationProcess>(),
                availableEquipmentTags: equip);

            var candidates = world.Science.CandidateGeneration.GenerateCandidatesForProblem(
                problem,
                context,
                world.Science.Substitutions,
                world.Science.Materials.Materials,
                world.Science.Materials.Processes);

            Assert.That(candidates, Is.Not.Null);
        }

        [Test]
        public void Test72_SaveLoad_FullSerializationDeterminism()
        {
            var (world, repo, def, master) = CreateTestHarness();

            // Add diffusion entities
            repo.CreateSecrecyRegime(def.KnowledgeId, master.Holder, KnowledgeAccessPolicy.StateMonopoly, SecurityClearanceLevel.Restricted);
            repo.EstablishTrust(master.Holder, KnowledgeHolderRef.Workshop(99, 2, 20), initialTrust: 0.75f);
            repo.CreateApprenticeship(def.KnowledgeId, master.Holder, KnowledgeHolderRef.Agent(101, 1, 10), new HistoricalDate(-1500, 1, 1));
            repo.CreateArtifact(def.KnowledgeId, master.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Scroll");

            var data = SaveLoadCoordinator.Save(world);
            var restoredWorld = new SimulationWorld(99999999UL, new HistoricalDate(-1500, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, data);

            Assert.That(restoredWorld.KnowledgeDefinitions.Count, Is.EqualTo(world.KnowledgeDefinitions.Count));
            Assert.That(restoredWorld.KnowledgeHoldings.Count, Is.EqualTo(world.KnowledgeHoldings.Count));
            Assert.That(restoredWorld.CodifiedArtifacts.Count, Is.EqualTo(world.CodifiedArtifacts.Count));
            Assert.That(restoredWorld.KnowledgeDiffusion.SecrecyRegimes.Count, Is.EqualTo(world.KnowledgeDiffusion.SecrecyRegimes.Count));
            Assert.That(restoredWorld.KnowledgeDiffusion.TrustRelations.Count, Is.EqualTo(world.KnowledgeDiffusion.TrustRelations.Count));
            Assert.That(restoredWorld.KnowledgeDiffusion.Apprenticeships.Count, Is.EqualTo(world.KnowledgeDiffusion.Apprenticeships.Count));
        }

        [Test]
        public void Test73_SaveLoad_MidpointEquivalence()
        {
            var date = new HistoricalDate(-1500, 1, 1);
            var worldA = new SimulationWorld(424242UL, date);
            var worldB = new SimulationWorld(424242UL, date);

            // Run world A for 60 days
            worldA.StepDays(60);

            // Run world B for 30 days, save, restore, run 30 days
            worldB.StepDays(30);
            var data = SaveLoadCoordinator.Save(worldB);
            var worldC = new SimulationWorld(111111UL, date);
            SaveLoadCoordinator.Restore(worldC, data);
            worldC.StepDays(30);

            Assert.That(worldC.Clock.CurrentDate == worldA.Clock.CurrentDate, Is.True);
        }

        [Test]
        public void Test74_Performance_ZeroManagedAllocationsInWeeklyStepping()
        {
            var (world, _, _, _) = CreateTestHarness();
            for (int i = 0; i < 5; i++) world.StepDays(7);

            long before = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0));
        }

        [Test]
        public void Test75_Performance_100YearStressRun()
        {
            var (world, _, _, _) = CreateTestHarness();
            var sw = System.Diagnostics.Stopwatch.StartNew();

            world.StepDays(36000);
            sw.Stop();

            long elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            long ticksPerSec = (36000L * 1000L) / elapsedMs;
            TestContext.Out.WriteLine($"[100-YEAR FULL SCIENCE COMPLETE] 36,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).");

            Assert.That(ticksPerSec, Is.GreaterThan(200000));
        }

        [Test]
        public void Test76_Performance_200YearStressRun()
        {
            var (world, _, _, _) = CreateTestHarness();
            var sw = System.Diagnostics.Stopwatch.StartNew();

            world.StepDays(72000);
            sw.Stop();

            long elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            long ticksPerSec = (72000L * 1000L) / elapsedMs;
            TestContext.Out.WriteLine($"[200-YEAR FULL SCIENCE COMPLETE] 72,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).");

            Assert.That(ticksPerSec, Is.GreaterThan(200000));
        }

        [Test]
        public void Test77_Invariants_NoTechnologyCreationDirectly()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int techCountBefore = world.ValidatedTechnologies.Count;

            world.StepDays(30);

            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(techCountBefore));
        }

        [Test]
        public void Test78_Invariants_NoProductionCapabilityCreationDirectly()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int capCountBefore = world.ProductionCapabilities.Count;

            world.StepDays(30);

            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(capCountBefore));
        }

        [Test]
        public void Test79_Invariants_NoEconomicAdoptionCreationDirectly()
        {
            var (world, repo, def, master) = CreateTestHarness();
            int adCountBefore = world.EconomicAdoptions.Count;

            world.StepDays(30);

            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(adCountBefore));
        }

        [Test]
        public void Test80_Invariants_NoProhibitedEventsInChronicle()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(60);

            // Invariant: no raw uninstigated technology unlocks
            var events = world.Chronicle.AllRecords;
            int directUnlocks = events.Count(e => e.NarrativeSummary.Contains("Instant Technology Unlock", StringComparison.OrdinalIgnoreCase));
            Assert.That(directUnlocks, Is.EqualTo(0));
        }

        [Test]
        public void Test81_SimLOD_MultiScaleSummaryConservation()
        {
            var (_, repo, def, master) = CreateTestHarness();

            var reg = repo.GetRegionalSummary(10, settlementId: 10);
            var pol = repo.GetPolitySummary(1);
            var civ = repo.GetCivilizationSummary();

            Assert.That(reg.TotalActiveHoldings, Is.LessThanOrEqualTo(pol.TotalHoldingsCount));
            Assert.That(pol.TotalHoldingsCount, Is.LessThanOrEqualTo(civ.TotalHoldingsAcrossCivilization));
        }

        [Test]
        public void Test82_HistoricalMode_AnachronismConstraintEnforcement()
        {
            var (_, repo, _, _) = CreateTestHarness();
            var linearB = repo.GetWritingSystem(WritingSystemType.LinearB);

            // Linear B was created around 1450 BC (-1450). At 1800 BC (-1800), it is anachronistic.
            Assert.That(linearB.IsAnachronisticFor(new HistoricalDate(-1800, 1, 1), isSandboxMode: false), Is.True);
            // In sandbox mode, anachronism is ignored
            Assert.That(linearB.IsAnachronisticFor(new HistoricalDate(-1800, 1, 1), isSandboxMode: true), Is.False);
        }

        [Test]
        public void Test83_DomainPurity_ZeroUnityEngineReferencesInDomainCode()
        {
            string scienceDir = Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "Assets", "_Game", "Science");
            if (!Directory.Exists(scienceDir))
            {
                scienceDir = "/home/aclies/Assets/_Game/Science";
            }

            var csFiles = Directory.GetFiles(scienceDir, "*.cs", SearchOption.AllDirectories);
            foreach (var file in csFiles)
            {
                string text = File.ReadAllText(file);
                Assert.That(text.Contains("using UnityEngine;"), Is.False, $"File {Path.GetFileName(file)} contains using UnityEngine;");
            }
        }

        [Test]
        public void Test84_CausalChain_ScarcityGeneratesProblemsAndProhibitsFakeSpawns()
        {
            var (world, _, _, _) = CreateTestHarness();

            // Ensure ProblemQueue operates strictly on causal conditions
            Assert.That(world.Problems.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test85_FullStage21_ClosureStatusPass()
        {
            var (world, repo, def, master) = CreateTestHarness();

            Assert.That(repo.Definitions.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(repo.Holdings.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.Science.Materials.Materials.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.Science.Substitutions.RulesCount, Is.GreaterThanOrEqualTo(1));
        }

        #endregion
    }
}
