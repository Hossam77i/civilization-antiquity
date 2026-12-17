using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.Science;
using Game.Science.Knowledge;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class KnowledgeNetworksAndTranslationTests
    {
        private (SimulationWorld world, KnowledgeRepository repo, KnowledgeDefinition sampleDef, KnowledgeHolding sampleHolding) CreateTestHarness()
        {
            var date = new HistoricalDate(-1500, 1, 1);
            var world = new SimulationWorld(887766UL, date);
            var repo = world.Science.KnowledgeRepository;

            var subject = new KnowledgeSubject(
                domain: KnowledgeDomain.Metallurgy,
                primaryMaterial: "Copper",
                secondaryMaterial: "Tin",
                processTag: "AlloySmelting",
                targetPhenomenon: "TinBronzeFusion",
                toolOrEquipment: "TuyereCrucibleFurnace",
                environmentalEnvelope: "ReducingAtmosphere1100C",
                measurementMetric: "VickersHardness");

            var quality = new QualityVector(0.85f, 0.90f, 0.80f, 0.88f);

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
                confidence: 0.82f,
                provenance: provenance,
                lineage: lineage,
                earliestDate: new HistoricalDate(-3000, 1, 1),
                latestDate: new HistoricalDate(1800, 1, 1),
                equivalenceSignature: "MET_BRONZE_CRUCIBLE_001");

            repo.RegisterDefinition(def, world.Chronicle);

            var holderRef = KnowledgeHolderRef.Workshop(workshopId: 5, kingdomId: 1, settlementId: 10);
            var holding = new KnowledgeHolding(
                holdingId: 1,
                knowledgeId: 1,
                holder: holderRef,
                acquisitionDate: date,
                accessLevel: KnowledgeAccessLevel.PracticallyUsable,
                confidence: 0.80f,
                practicalMastery: 0.65f,
                theoreticalUnderstanding: 0.40f,
                codificationLevel: 0.30f,
                tacitDepth: 0.70f,
                explicitDepth: 0.35f);

            repo.RegisterHolding(holding, world.Chronicle);

            return (world, repo, def, holding);
        }

        #region 1. Stage 2.1-C-G-B: Tacit Knowledge & Practical Expertise (Tests 01 - 20)

        [Test]
        public void Test01_Tacit_SeparateFromExplicit_HighTacitLowExplicit()
        {
            var (_, _, _, holding) = CreateTestHarness();
            holding.UpdateDepths(tacit: 0.90f, explicitDepth: 0.15f, codification: 0.10f);
            holding.UpdateMastery(practical: 0.85f, theoretical: 0.20f);

            Assert.That(holding.TacitDepth, Is.EqualTo(0.90f));
            Assert.That(holding.ExplicitDepth, Is.EqualTo(0.15f));
            Assert.That(holding.PracticalMastery, Is.GreaterThan(holding.TheoreticalUnderstanding));
        }

        [Test]
        public void Test02_Tacit_SeparateFromExplicit_HighExplicitLowTacit()
        {
            var (_, _, _, holding) = CreateTestHarness();
            holding.UpdateDepths(tacit: 0.10f, explicitDepth: 0.95f, codification: 0.80f);
            holding.UpdateMastery(practical: 0.15f, theoretical: 0.90f);

            Assert.That(holding.TacitDepth, Is.EqualTo(0.10f));
            Assert.That(holding.ExplicitDepth, Is.EqualTo(0.95f));
            Assert.That(holding.TheoreticalUnderstanding, Is.GreaterThan(holding.PracticalMastery));
        }

        [Test]
        public void Test03_Tacit_PracticalMasteryBounds()
        {
            var (_, _, _, holding) = CreateTestHarness();
            holding.UpdateMastery(-0.5f, 1.8f);

            Assert.That(holding.PracticalMastery, Is.EqualTo(0.0f));
            Assert.That(holding.TheoreticalUnderstanding, Is.EqualTo(1.0f));
        }

        [Test]
        public void Test04_Tacit_DiminishingReturns_FormulaVerification()
        {
            var (_, _, _, holding) = CreateTestHarness();
            holding.UpdateMastery(0.50f, 0.50f);
            holding.UpdateDepths(0.50f, 0.50f, 0.50f);

            // Practice delta: amount * (1.0 - current) * 0.50
            // For amount=0.5, current=0.5: delta = 0.5 * 0.5 * 0.50 = 0.125
            holding.AdvancePracticalExperience(0.50f, 1);

            Assert.That(holding.PracticalMastery, Is.EqualTo(0.625f).Within(0.001f));
        }

        [Test]
        public void Test05_Tacit_AdvancementViaRepetitivePractice()
        {
            var (_, repo, _, holding) = CreateTestHarness();
            float initialMastery = holding.PracticalMastery;
            float initialTacit = holding.TacitDepth;

            repo.AdvanceHoldingPractice(holding.HoldingId, 0.8f, trials: 5);

            Assert.That(holding.PracticalMastery, Is.GreaterThan(initialMastery));
            Assert.That(holding.TacitDepth, Is.GreaterThan(initialTacit));
            Assert.That(holding.ExperienceEvidenceCount, Is.EqualTo(5));
        }

        [Test]
        public void Test06_Tacit_AdvancementViaTheoreticalResearch()
        {
            var (_, repo, _, holding) = CreateTestHarness();
            float initialTheory = holding.TheoreticalUnderstanding;
            float initialExplicit = holding.ExplicitDepth;

            repo.AdvanceHoldingResearch(holding.HoldingId, 0.6f);

            Assert.That(holding.TheoreticalUnderstanding, Is.GreaterThan(initialTheory));
            Assert.That(holding.ExplicitDepth, Is.GreaterThan(initialExplicit));
        }

        [Test]
        public void Test07_Tacit_CausalImpact_ProcessVariabilityModifier()
        {
            var (_, _, _, holding) = CreateTestHarness();

            holding.UpdateMastery(0.0f, 0.0f);
            holding.UpdateDepths(0.0f, 0.0f, 0.0f);
            float lowMasteryVar = holding.ComputeProcessVariabilityModifier();

            holding.UpdateMastery(1.0f, 0.5f);
            holding.UpdateDepths(1.0f, 0.5f, 0.5f);
            float highMasteryVar = holding.ComputeProcessVariabilityModifier();

            Assert.That(lowMasteryVar, Is.EqualTo(1.0f).Within(0.01f));
            Assert.That(highMasteryVar, Is.EqualTo(0.20f).Within(0.01f));
            Assert.That(highMasteryVar, Is.LessThan(lowMasteryVar));
        }

        [Test]
        public void Test08_Tacit_CausalImpact_DefectProbabilityModifier()
        {
            var (_, _, _, holding) = CreateTestHarness();

            holding.UpdateMastery(0.0f, 0.0f);
            holding.UpdateDepths(0.0f, 0.0f, 0.0f);
            float lowMasteryDefect = holding.ComputeDefectProbabilityModifier();

            holding.UpdateMastery(1.0f, 0.0f);
            holding.UpdateDepths(1.0f, 0.0f, 0.0f);
            float highMasteryDefect = holding.ComputeDefectProbabilityModifier();

            Assert.That(lowMasteryDefect, Is.EqualTo(1.0f).Within(0.01f));
            Assert.That(highMasteryDefect, Is.EqualTo(0.15f).Within(0.01f));
            Assert.That(highMasteryDefect, Is.LessThan(lowMasteryDefect));
        }

        [Test]
        public void Test09_Tacit_CausalImpact_ExecutionReliability()
        {
            var (_, _, _, holding) = CreateTestHarness();

            holding.UpdateMastery(1.0f, 1.0f);
            holding.UpdateDepths(1.0f, 1.0f, 1.0f);
            float maxReliability = holding.ComputeExecutionReliability();

            holding.UpdateMastery(0.1f, 0.1f);
            holding.UpdateDepths(0.1f, 0.1f, 0.1f);
            float minReliability = holding.ComputeExecutionReliability();

            Assert.That(maxReliability, Is.EqualTo(1.0f).Within(0.01f));
            Assert.That(minReliability, Is.LessThan(0.40f));
            Assert.That(minReliability, Is.LessThan(maxReliability));
        }

        [Test]
        public void Test10_Tacit_CausalImpact_DocumentationFidelity()
        {
            var (_, _, _, holding) = CreateTestHarness();

            // High tacit artisan with low explicit understanding
            holding.UpdateMastery(1.0f, 0.1f);
            holding.UpdateDepths(0.9f, 0.1f, 0.1f);
            float artisanDoc = holding.ComputeDocumentationFidelity();

            // High explicit scholar with lower mastery
            holding.UpdateMastery(0.3f, 0.9f);
            holding.UpdateDepths(0.2f, 0.9f, 0.8f);
            float scholarDoc = holding.ComputeDocumentationFidelity();

            Assert.That(scholarDoc, Is.GreaterThan(artisanDoc));
        }

        [Test]
        public void Test11_Tacit_CausalImpact_ExplanationQuality()
        {
            var (_, _, _, holding) = CreateTestHarness();

            holding.UpdateMastery(0.9f, 0.9f);
            holding.UpdateDepths(0.8f, 0.8f, 0.7f);
            holding.UpdateTeachingReadiness();
            float masterExplanation = holding.ComputeExplanationQuality();

            holding.UpdateMastery(0.2f, 0.2f);
            holding.UpdateDepths(0.2f, 0.2f, 0.2f);
            holding.UpdateTeachingReadiness();
            float noviceExplanation = holding.ComputeExplanationQuality();

            Assert.That(masterExplanation, Is.GreaterThan(0.8f));
            Assert.That(noviceExplanation, Is.LessThan(0.3f));
        }

        [Test]
        public void Test12_Tacit_TeachingReadiness_CalculatedFromMasteryAndTacit()
        {
            var (_, _, _, holding) = CreateTestHarness();
            holding.UpdateMastery(0.8f, 0.6f);
            holding.UpdateDepths(0.7f, 0.5f, 0.4f);
            holding.UpdateTeachingReadiness();

            // 0.8*0.45 + 0.6*0.35 + 0.7*0.20 = 0.36 + 0.21 + 0.14 = 0.71
            Assert.That(holding.TeachingReadiness, Is.EqualTo(0.71f).Within(0.01f));
        }

        [Test]
        public void Test13_Tacit_TeachingReadiness_UpdatesWithExperience()
        {
            var (_, _, _, holding) = CreateTestHarness();
            holding.RecordExperience(3);

            Assert.That(holding.ExperienceEvidenceCount, Is.EqualTo(3));
            Assert.That(holding.TeachingReadiness, Is.GreaterThan(0.0f));
        }

        [Test]
        public void Test14_Tacit_MultiHolderDivergence_SameDefinition()
        {
            var (_, repo, def, holding1) = CreateTestHarness();

            var holder2Ref = KnowledgeHolderRef.Workshop(workshopId: 8, kingdomId: 1, settlementId: 12);
            var holding2 = repo.CreateHolding(def.KnowledgeId, holder2Ref, new HistoricalDate(-1490, 1, 1),
                practicalMastery: 0.10f, theoreticalUnderstanding: 0.70f);

            repo.AdvanceHoldingPractice(holding1.HoldingId, 0.5f);
            repo.AdvanceHoldingResearch(holding2.HoldingId, 0.5f);

            Assert.That(holding1.PracticalMastery, Is.GreaterThan(holding2.PracticalMastery));
            Assert.That(holding2.TheoreticalUnderstanding, Is.GreaterThan(holding1.TheoreticalUnderstanding));
        }

        [Test]
        public void Test15_Tacit_IndividualVsInstitutionalHoldings()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var agentRef = KnowledgeHolderRef.Agent(agentId: 42, kingdomId: 1, settlementId: 10);
            var instRef = KnowledgeHolderRef.Institution(institutionId: 7, kingdomId: 1, settlementId: 10);

            var hAgent = repo.CreateHolding(def.KnowledgeId, agentRef, new HistoricalDate(-1500, 1, 1), practicalMastery: 0.8f);
            var hInst = repo.CreateHolding(def.KnowledgeId, instRef, new HistoricalDate(-1500, 1, 1), practicalMastery: 0.2f);

            Assert.That(hAgent.Holder.HolderType, Is.EqualTo(KnowledgeHolderType.IndividualAgent));
            Assert.That(hInst.Holder.HolderType, Is.EqualTo(KnowledgeHolderType.ResearchInstitution));
            Assert.That(hAgent.PracticalMastery, Is.Not.EqualTo(hInst.PracticalMastery));
        }

        [Test]
        public void Test16_Tacit_ChronicleEvents_PracticeLogged()
        {
            var (world, repo, _, holding) = CreateTestHarness();
            int countBefore = world.Chronicle.AllRecords.Count;

            repo.AdvanceHoldingPractice(holding.HoldingId, 0.4f, trials: 2, world.Chronicle, world.Clock.CurrentDate);

            int countAfter = world.Chronicle.AllRecords.Count;
            Assert.That(countAfter, Is.GreaterThan(countBefore));

            var evt = world.Chronicle.AllRecords.Last();
            Assert.That(evt.EventType, Is.EqualTo(InternationalEventType.ExpertiseGainedFromPractice));
        }

        [Test]
        public void Test17_Tacit_ChronicleEvents_ResearchLogged()
        {
            var (world, repo, _, holding) = CreateTestHarness();
            int countBefore = world.Chronicle.AllRecords.Count;

            repo.AdvanceHoldingResearch(holding.HoldingId, 0.4f, world.Chronicle, world.Clock.CurrentDate);

            int countAfter = world.Chronicle.AllRecords.Count;
            Assert.That(countAfter, Is.GreaterThan(countBefore));

            var evt = world.Chronicle.AllRecords.Last();
            Assert.That(evt.EventType, Is.EqualTo(InternationalEventType.ExpertiseGainedFromResearch));
        }

        [Test]
        public void Test18_Tacit_ConditionAndAccessLevel_IndependentFromMastery()
        {
            var (_, _, _, holding) = CreateTestHarness();
            float mastery = holding.PracticalMastery;

            holding.SetAccessLevel(KnowledgeAccessLevel.Observed);
            holding.SetCondition(KnowledgeCondition.Fragmentary);

            Assert.That(holding.PracticalMastery, Is.EqualTo(mastery));
            Assert.That(holding.AccessLevel, Is.EqualTo(KnowledgeAccessLevel.Observed));
            Assert.That(holding.Condition, Is.EqualTo(KnowledgeCondition.Fragmentary));
        }

        [Test]
        public void Test19_Tacit_HistoricalAvailabilityValidation()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var modernSubject = new KnowledgeSubject(KnowledgeDomain.Metallurgy, "Titanium", null, "VacuumArcRemelting", "RefractoryAlloy", "VacuumFurnace", "Vacuum", "YieldStrength");
            var modernDef = new KnowledgeDefinition(99, "knowledge.metallurgy.titanium", "Titanium Smelting", "",
                KnowledgeDomain.Metallurgy, KnowledgeForm.Procedural, KnowledgeMaturity.Validated, EpistemicOntologyTier.ScientificKnowledge,
                modernSubject, new QualityVector(0.9f, 0.9f, 0.9f, 0.9f), 0.9f, default, default, earliestDate: new HistoricalDate(1950, 1, 1));

            bool availableInBronzeAge = repo.ValidateHistoricalAvailability(modernDef, new HistoricalDate(-1500, 1, 1), isSandboxMode: false);
            Assert.That(availableInBronzeAge, Is.False);
        }

        [Test]
        public void Test20_Tacit_SandboxMode_BypassesHistoricalCheck()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var modernSubject = new KnowledgeSubject(KnowledgeDomain.Metallurgy, "Titanium", null, "VacuumArcRemelting", "RefractoryAlloy", "VacuumFurnace", "Vacuum", "YieldStrength");
            var modernDef = new KnowledgeDefinition(99, "knowledge.metallurgy.titanium", "Titanium Smelting", "",
                KnowledgeDomain.Metallurgy, KnowledgeForm.Procedural, KnowledgeMaturity.Validated, EpistemicOntologyTier.ScientificKnowledge,
                modernSubject, new QualityVector(0.9f, 0.9f, 0.9f, 0.9f), 0.9f, default, default, earliestDate: new HistoricalDate(1950, 1, 1));

            bool availableInSandbox = repo.ValidateHistoricalAvailability(modernDef, new HistoricalDate(-1500, 1, 1), isSandboxMode: true);
            Assert.That(availableInSandbox, Is.True);
        }

        #endregion

        #region 2. Stage 2.1-C-G-C: Codified Knowledge & Material Artifacts (Tests 21 - 40)

        [Test]
        public void Test21_Codified_MediumsSupported()
        {
            var mediums = (CodificationMedium[])Enum.GetValues(typeof(CodificationMedium));
            Assert.That(mediums.Length, Is.GreaterThanOrEqualTo(7));
            Assert.That(mediums, Contains.Item(CodificationMedium.ClayTablet));
            Assert.That(mediums, Contains.Item(CodificationMedium.PapyrusScroll));
            Assert.That(mediums, Contains.Item(CodificationMedium.ParchmentCodex));
            Assert.That(mediums, Contains.Item(CodificationMedium.StoneInscription));
        }

        [Test]
        public void Test22_Codified_WritingSystemsSupported()
        {
            var systems = WritingSystemDefinition.CreateStandardHistoricalWritingSystems();
            Assert.That(systems.Count, Is.GreaterThanOrEqualTo(10));
            Assert.That(systems.Any(s => s.Type == WritingSystemType.MesopotamianCuneiform), Is.True);
            Assert.That(systems.Any(s => s.Type == WritingSystemType.EgyptianHieratic), Is.True);
            Assert.That(systems.Any(s => s.Type == WritingSystemType.LinearB), Is.True);
        }

        [Test]
        public void Test23_Codified_AuthorExpertiseImpact_ProceduralCompleteness()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var authorRef = KnowledgeHolderRef.Agent(10, 1, 10);
            var artifact = repo.CreateArtifact(
                def.KnowledgeId,
                authorRef,
                institutionId: 1,
                creationDate: new HistoricalDate(-1500, 1, 1),
                languageId: 2, // Akkadian
                writingSystem: WritingSystemType.MesopotamianCuneiform,
                medium: CodificationMedium.ClayTablet,
                title: "Bronze Alloy Smelting Tablet",
                proceduralCompleteness: 0.85f,
                measurementPrecision: 0.70f);

            Assert.That(artifact.ProceduralCompleteness, Is.EqualTo(0.85f));
            Assert.That(artifact.Medium, Is.EqualTo(CodificationMedium.ClayTablet));
        }

        [Test]
        public void Test24_Codified_AuthorExpertiseImpact_MeasurementPrecision()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var cuneiform = repo.GetWritingSystem(WritingSystemType.MesopotamianCuneiform);
            var protoSinaitic = repo.GetWritingSystem(WritingSystemType.ProtoSinaitic);

            Assert.That(cuneiform.NumericPrecision, Is.GreaterThan(protoSinaitic.NumericPrecision));
        }

        [Test]
        public void Test25_Codified_DiagrammaticCompleteness_BoundedByWritingSystem()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var hieroglyphic = repo.GetWritingSystem(WritingSystemType.EgyptianHieroglyphic);
            var linearB = repo.GetWritingSystem(WritingSystemType.LinearB);

            Assert.That(hieroglyphic.DiagrammaticCapability, Is.GreaterThan(0.80f));
            Assert.That(linearB.DiagrammaticCapability, Is.LessThan(0.30f));
        }

        [Test]
        public void Test26_Codified_CompositeCodificationFidelity()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var artifact = repo.CreateArtifact(
                def.KnowledgeId,
                KnowledgeHolderRef.Agent(10, 1, 10),
                1,
                new HistoricalDate(-1500, 1, 1),
                2,
                WritingSystemType.MesopotamianCuneiform,
                CodificationMedium.ClayTablet,
                "Smelting Manual",
                proceduralCompleteness: 0.80f,
                measurementPrecision: 0.70f,
                diagrammaticCompleteness: 0.50f,
                abstractionLevel: 0.60f);

            // 0.80*0.40 + 0.70*0.30 + 0.50*0.20 + 0.60*0.10 = 0.32 + 0.21 + 0.10 + 0.06 = 0.69
            float fidelity = artifact.CalculateCompositeCodificationFidelity();
            Assert.That(fidelity, Is.EqualTo(0.69f).Within(0.01f));
        }

        [Test]
        public void Test27_Codified_PreservationDecay()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var artifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(10, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.PapyrusScroll, "Scroll");

            float initFidelity = artifact.CalculateCompositeCodificationFidelity();
            artifact.DecayPreservation(0.30f);

            Assert.That(artifact.PreservationQuality, Is.EqualTo(0.70f).Within(0.01f));
            Assert.That(artifact.CalculateCompositeCodificationFidelity(), Is.LessThan(initFidelity));
        }

        [Test]
        public void Test28_Codified_PreservationRestoration()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var artifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(10, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Tablet");

            artifact.DecayPreservation(0.50f);
            artifact.RestorePreservation(0.25f);

            Assert.That(artifact.PreservationQuality, Is.EqualTo(0.75f).Within(0.01f));
        }

        [Test]
        public void Test29_Codified_ArtifactVersioning_ChildPointsToParent()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var parent = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(10, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Tablet v1", version: 1);

            var child = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(10, 1, 10), 1,
                new HistoricalDate(-1480, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Tablet v2", version: 2, parentArtifactId: parent.ArtifactId);

            Assert.That(child.ParentArtifactId, Is.EqualTo(parent.ArtifactId));
            Assert.That(child.Version, Is.EqualTo(2));
        }

        [Test]
        public void Test30_Codified_Repository_RegisterAndRetrieveById()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var artifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(10, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Egyptian Papyrus");

            var fetched = repo.GetArtifact(artifact.ArtifactId);
            Assert.That(fetched, Is.Not.Null);
            Assert.That(fetched.ArtifactId, Is.EqualTo(artifact.ArtifactId));
            Assert.That(fetched.Title, Is.EqualTo("Egyptian Papyrus"));
        }

        [Test]
        public void Test31_Codified_Repository_FilterByKnowledgeId()
        {
            var (_, repo, def, _) = CreateTestHarness();

            repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Doc A");
            repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(2, 1, 10), 1, new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Doc B");

            var list = repo.GetArtifactsForKnowledge(def.KnowledgeId);
            Assert.That(list.Count, Is.GreaterThanOrEqualTo(2));
        }

        [Test]
        public void Test32_Codified_Repository_FilterByHolder()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var author = KnowledgeHolderRef.Agent(15, 1, 10);
            repo.CreateArtifact(def.KnowledgeId, author, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Author Doc");

            var list = repo.GetArtifactsForHolder(KnowledgeHolderType.IndividualAgent, 15);
            Assert.That(list.Count, Is.EqualTo(1));
            Assert.That(list[0].Title, Is.EqualTo("Author Doc"));
        }

        [Test]
        public void Test33_Codified_ChronicleEvent_CreatedLogged()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int countBefore = world.Chronicle.AllRecords.Count;

            repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Papyrus", chronicle: world.Chronicle);

            int countAfter = world.Chronicle.AllRecords.Count;
            Assert.That(countAfter, Is.GreaterThan(countBefore));

            var evt = world.Chronicle.AllRecords.Last();
            Assert.That(evt.EventType, Is.EqualTo(InternationalEventType.CodifiedArtifactCreated));
        }

        [Test]
        public void Test34_Codified_HistoricalGating_AnachronisticScriptRejected()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var demotic = repo.GetWritingSystem(WritingSystemType.EgyptianDemotic);
            bool isAnachronistic = demotic.IsAnachronisticFor(new HistoricalDate(-1500, 1, 1), isSandboxMode: false);

            Assert.That(isAnachronistic, Is.True);
        }

        [Test]
        public void Test35_Codified_HistoricalGating_AnachronisticLanguageRejected()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var phoenician = repo.GetLanguage(7); // Earliest date: -1200 BC
            bool isAnachronistic = phoenician.IsAnachronisticFor(new HistoricalDate(-1500, 1, 1), isSandboxMode: false);

            Assert.That(isAnachronistic, Is.True);
        }

        [Test]
        public void Test36_Codified_SandboxMode_PermitsAnachronisms()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var demotic = repo.GetWritingSystem(WritingSystemType.EgyptianDemotic);
            bool isAnachronisticInSandbox = demotic.IsAnachronisticFor(new HistoricalDate(-1500, 1, 1), isSandboxMode: true);

            Assert.That(isAnachronisticInSandbox, Is.False);
        }

        [Test]
        public void Test37_Codified_DoesNotDuplicateKnowledgeDefinition()
        {
            var (_, repo, def, _) = CreateTestHarness();
            int defCountBefore = repo.Definitions.Count;

            repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Tablet Copy");

            Assert.That(repo.Definitions.Count, Is.EqualTo(defCountBefore));
        }

        [Test]
        public void Test38_Codified_LimitationsStoredExplicitly()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var artifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Recipe",
                knownLimitations: "Inaccurate temperatures; requires visual ember color check.");

            Assert.That(artifact.KnownLimitations, Contains.Substring("Inaccurate temperatures"));
        }

        [Test]
        public void Test39_Codified_TitleAndSummary_Defaults()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var artifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, title: "");

            Assert.That(artifact.Title, Does.StartWith("Artifact #"));
            Assert.That(artifact.Summary, Is.Not.Null);
        }

        [Test]
        public void Test40_Codified_MultiArtifactsPerKnowledge()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var art1 = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Hieratic Papyrus");
            var art2 = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(2, 2, 20), 2, new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Cuneiform Tablet");

            Assert.That(art1.ArtifactId, Is.Not.EqualTo(art2.ArtifactId));
            Assert.That(art1.KnowledgeId, Is.EqualTo(art2.KnowledgeId));
        }

        #endregion

        #region 3. Stage 2.1-C-G-D: Knowledge Networks & Transmission Infrastructure (Tests 41 - 58)

        [Test]
        public void Test41_Network_NodeTypesSupported()
        {
            var types = (NetworkNodeType[])Enum.GetValues(typeof(NetworkNodeType));
            Assert.That(types.Length, Is.GreaterThanOrEqualTo(9));
            Assert.That(types, Contains.Item(NetworkNodeType.Individual));
            Assert.That(types, Contains.Item(NetworkNodeType.Workshop));
            Assert.That(types, Contains.Item(NetworkNodeType.ResearchInstitution));
            Assert.That(types, Contains.Item(NetworkNodeType.Academy));
            Assert.That(types, Contains.Item(NetworkNodeType.Temple));
        }

        [Test]
        public void Test42_Network_EdgeTypesSupported()
        {
            var types = (NetworkEdgeType[])Enum.GetValues(typeof(NetworkEdgeType));
            Assert.That(types.Length, Is.GreaterThanOrEqualTo(8));
            Assert.That(types, Contains.Item(NetworkEdgeType.Scholarly));
            Assert.That(types, Contains.Item(NetworkEdgeType.Commercial));
            Assert.That(types, Contains.Item(NetworkEdgeType.Institutional));
            Assert.That(types, Contains.Item(NetworkEdgeType.Geographic));
        }

        [Test]
        public void Test43_Network_NodeRegistrationAndLookup()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var holder = KnowledgeHolderRef.Institution(1, 1, 10);
            var node = repo.Network.CreateNode(holder, NetworkNodeType.Temple, kingdomId: 1, settlementId: 10, territoryId: 100);

            Assert.That(repo.Network.TryGetNode(node.NodeId, out var fetched), Is.True);
            Assert.That(fetched.NodeType, Is.EqualTo(NetworkNodeType.Temple));
            Assert.That(repo.Network.TryGetNodeForHolder(holder, out _), Is.True);
        }

        [Test]
        public void Test44_Network_EdgeRegistrationAndLookup()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var nodeA = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.Temple, 1, 10);
            var nodeB = repo.Network.CreateNode(KnowledgeHolderRef.Workshop(2, 1, 20), NetworkNodeType.Workshop, 1, 20);

            var edge = repo.Network.CreateEdge(nodeA.NodeId, nodeB.NodeId, NetworkEdgeType.Geographic, distanceKm: 50f);

            Assert.That(repo.Network.TryGetEdge(edge.EdgeId, out var fetched), Is.True);
            Assert.That(fetched.EdgeType, Is.EqualTo(NetworkEdgeType.Geographic));
            Assert.That(repo.Network.TryGetEdge(nodeA.NodeId, nodeB.NodeId, out _), Is.True);
        }

        [Test]
        public void Test45_Network_TransmissionFriction_DistanceImpact()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);
            var n3 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(3, 1, 3), NetworkNodeType.Temple);

            var edgeShort = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Commercial, distanceKm: 50f);
            var edgeLong = repo.Network.CreateEdge(n1.NodeId, n3.NodeId, NetworkEdgeType.Commercial, distanceKm: 500f);

            float frictionShort = repo.Network.CalculateTransmissionFriction(edgeShort.EdgeId);
            float frictionLong = repo.Network.CalculateTransmissionFriction(edgeLong.EdgeId);

            Assert.That(frictionLong, Is.GreaterThan(frictionShort));
        }

        [Test]
        public void Test46_Network_TransmissionFriction_RouteQualityImpact()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);

            var edgePaved = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Institutional, distanceKm: 100f, routeQuality: 0.90f);
            float frictionPaved = repo.Network.CalculateTransmissionFriction(edgePaved.EdgeId);

            edgePaved.UpdateQuality(routeQuality: 0.20f, contactFrequency: 12f);
            float frictionRough = repo.Network.CalculateTransmissionFriction(edgePaved.EdgeId);

            Assert.That(frictionRough, Is.GreaterThan(frictionPaved));
        }

        [Test]
        public void Test47_Network_TransmissionFriction_LanguageCompatibilityImpact()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 2, 2), NetworkNodeType.Temple);

            var edgeSameLang = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Commercial, languageCompatibility: 0.95f);
            float frictionSame = repo.Network.CalculateTransmissionFriction(edgeSameLang.EdgeId);

            edgeSameLang.UpdateCompatibilities(languageCompatibility: 0.20f, institutionalCompatibility: 0.70f);
            float frictionForeign = repo.Network.CalculateTransmissionFriction(edgeSameLang.EdgeId);

            Assert.That(frictionForeign, Is.GreaterThan(frictionSame));
        }

        [Test]
        public void Test48_Network_TransmissionFriction_InstitutionalCompatibilityImpact()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);

            var edgeGuild = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Professional, institutionalCompatibility: 0.90f);
            float frictionGuild = repo.Network.CalculateTransmissionFriction(edgeGuild.EdgeId);

            edgeGuild.UpdateCompatibilities(languageCompatibility: 0.80f, institutionalCompatibility: 0.20f);
            float frictionAlien = repo.Network.CalculateTransmissionFriction(edgeGuild.EdgeId);

            Assert.That(frictionAlien, Is.GreaterThan(frictionGuild));
        }

        [Test]
        public void Test49_Network_TransmissionPotential_Calculation()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);

            var edge = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Institutional,
                transmissionCapacity: 0.8f, reliability: 0.9f, routeQuality: 0.8f, languageCompatibility: 0.9f);

            float potential = repo.Network.CalculateTransmissionPotential(edge.EdgeId);
            Assert.That(potential, Is.GreaterThan(0.3f));
            Assert.That(potential, Is.LessThanOrEqualTo(1.0f));
        }

        [Test]
        public void Test50_Network_ShortestPath_DirectFriction()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);

            var edge = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Institutional);
            float directFriction = repo.Network.CalculateTransmissionFriction(edge.EdgeId);

            float pathFriction = repo.Network.FindShortestFrictionPath(n1.NodeId, n2.NodeId);
            Assert.That(pathFriction, Is.EqualTo(directFriction).Within(0.001f));
        }

        [Test]
        public void Test51_Network_ShortestPath_MultiHopFriction()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);
            var n3 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(3, 1, 3), NetworkNodeType.Temple);

            repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Commercial);
            repo.Network.CreateEdge(n2.NodeId, n3.NodeId, NetworkEdgeType.Commercial);

            float pathFriction = repo.Network.FindShortestFrictionPath(n1.NodeId, n3.NodeId);
            Assert.That(pathFriction, Is.GreaterThan(0.0f));
            Assert.That(pathFriction, Is.LessThan(float.MaxValue));
        }

        [Test]
        public void Test52_Network_CrossPolityConnectivity()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var egyptNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, kingdomId: 1, settlementId: 10), NetworkNodeType.Temple, kingdomId: 1);
            var babylonNode = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, kingdomId: 2, settlementId: 20), NetworkNodeType.GovernmentBureau, kingdomId: 2);

            var edge = repo.Network.CreateEdge(egyptNode.NodeId, babylonNode.NodeId, NetworkEdgeType.Commercial, distanceKm: 800f);

            Assert.That(repo.Network.AreNodesConnected(egyptNode.NodeId, babylonNode.NodeId), Is.True);
            Assert.That(edge.DistanceKm, Is.EqualTo(800f));
        }

        [Test]
        public void Test53_Network_OutgoingEdgesForNode()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);
            var n3 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(3, 1, 3), NetworkNodeType.Temple);

            repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Geographic);
            repo.Network.CreateEdge(n1.NodeId, n3.NodeId, NetworkEdgeType.Commercial);

            var outgoing = repo.Network.GetOutgoingEdges(n1.NodeId);
            Assert.That(outgoing.Count, Is.EqualTo(2));
        }

        [Test]
        public void Test54_Network_InactiveNodeOrEdge_ExcludedFromTransmission()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);

            var edge = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Institutional);
            edge.SetActive(false);

            float potential = repo.Network.CalculateTransmissionPotential(edge.EdgeId);
            Assert.That(potential, Is.EqualTo(0.0f));

            float friction = repo.Network.FindShortestFrictionPath(n1.NodeId, n2.NodeId);
            Assert.That(friction, Is.EqualTo(float.MaxValue));
        }

        [Test]
        public void Test55_Network_UpdateEdge_RouteImprovement()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 1), NetworkNodeType.Temple);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 2), NetworkNodeType.Temple);

            var edge = repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Commercial, routeQuality: 0.3f);
            float initPotential = repo.Network.CalculateTransmissionPotential(edge.EdgeId);

            edge.UpdateQuality(routeQuality: 0.9f, contactFrequency: 30f);
            float upgradedPotential = repo.Network.CalculateTransmissionPotential(edge.EdgeId);

            Assert.That(upgradedPotential, Is.GreaterThan(initPotential));
        }

        [Test]
        public void Test56_Network_ChronicleEvents_NodeAndEdgeLogged()
        {
            var (world, repo, _, _) = CreateTestHarness();
            int countBefore = world.Chronicle.AllRecords.Count;

            var node = repo.Network.CreateNode(KnowledgeHolderRef.Institution(1, 1, 10), NetworkNodeType.GovernmentBureau, chronicle: world.Chronicle);
            repo.Network.CreateEdge(node.NodeId, node.NodeId, NetworkEdgeType.Institutional, chronicle: world.Chronicle);

            int countAfter = world.Chronicle.AllRecords.Count;
            Assert.That(countAfter, Is.GreaterThanOrEqualTo(countBefore + 2));

            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.KnowledgeNetworkNodeRegistered), Is.True);
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.KnowledgeNetworkEdgeCreated), Is.True);
        }

        [Test]
        public void Test57_Network_PureTopology_NoAutomaticDiffusion()
        {
            var (world, repo, _, _) = CreateTestHarness();

            // Populate network
            var n1 = repo.Network.CreateNode(KnowledgeHolderRef.Workshop(5, 1, 10), NetworkNodeType.Workshop);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Workshop(9, 2, 20), NetworkNodeType.Workshop);
            repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Commercial);

            // Step 30 days
            world.StepDays(30);

            // Verify no new holdings were created automatically for n2
            var n2Holdings = repo.GetHoldingsForHolder(KnowledgeHolderType.Workshop, 9);
            Assert.That(n2Holdings.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test58_Network_Invariant_ZeroDiffusionEvents()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            var events = world.Chronicle.AllRecords;
            int diffusionCount = events.Count(e => e.NarrativeSummary.Contains("Diffusion", StringComparison.OrdinalIgnoreCase));
            Assert.That(diffusionCount, Is.EqualTo(0));
        }

        #endregion

        #region 4. Stage 2.1-C-G-E: Translation & Cultural / Linguistic Friction (Tests 59 - 76)

        [Test]
        public void Test59_Translation_SameLanguageFamily_HighFidelity()
        {
            var (_, repo, def, holding) = CreateTestHarness();
            holding.UpdateMastery(0.90f, 0.90f);
            holding.UpdateDepths(0.85f, 0.90f, 0.80f);

            var sourceArtifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), languageId: 2, writingSystem: WritingSystemType.MesopotamianCuneiform, medium: CodificationMedium.ClayTablet, title: "Akkadian Smelting");

            // Akkadian (Afroasiatic) to Ancient Egyptian (Afroasiatic) -> Same Family
            var (translated, record) = repo.TranslateArtifact(
                sourceArtifactId: sourceArtifact.ArtifactId,
                targetLanguageId: 1, // Ancient Egyptian
                targetWritingSystem: WritingSystemType.EgyptianHieratic,
                targetMedium: CodificationMedium.PapyrusScroll,
                translatorHoldingId: holding.HoldingId,
                translationDate: new HistoricalDate(-1490, 1, 1));

            Assert.That(record.FidelityScore, Is.GreaterThan(0.60f));
            Assert.That(translated.LanguageId, Is.EqualTo(1));
            Assert.That(translated.WritingSystem, Is.EqualTo(WritingSystemType.EgyptianHieratic));
        }

        [Test]
        public void Test60_Translation_CrossLanguageFamily_HigherFriction()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var sourceArtifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), languageId: 2, writingSystem: WritingSystemType.MesopotamianCuneiform, medium: CodificationMedium.ClayTablet, title: "Akkadian Smelting");

            // Akkadian (Afroasiatic) to Mycenaean Greek (Indo-European) -> Cross Family
            var (translated, record) = repo.TranslateArtifact(
                sourceArtifactId: sourceArtifact.ArtifactId,
                targetLanguageId: 4, // Mycenaean Greek
                targetWritingSystem: WritingSystemType.LinearB,
                targetMedium: CodificationMedium.ClayTablet,
                translatorHoldingId: 1,
                translationDate: new HistoricalDate(-1490, 1, 1));

            Assert.That(record.TerminologyCoverage, Is.LessThan(0.70f));
            Assert.That(record.FidelityScore, Is.LessThan(0.70f));
        }

        [Test]
        public void Test61_Translation_LanguageIsolate_HighFriction()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var sumerian = repo.GetLanguage(3); // Sumerian (Isolate)
            var greek = repo.GetLanguage(4); // Greek (Indo-European)

            float similarity = sumerian.CalculateLinguisticSimilarity(greek);
            Assert.That(similarity, Is.EqualTo(0.40f).Within(0.01f));
        }

        [Test]
        public void Test62_Translation_TerminologyCoverageGap()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var sourceArtifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), languageId: 2, writingSystem: WritingSystemType.MesopotamianCuneiform, medium: CodificationMedium.ClayTablet, title: "Technical Recipe");

            var (_, record) = repo.TranslateArtifact(
                sourceArtifact.ArtifactId,
                targetLanguageId: 4,
                targetWritingSystem: WritingSystemType.LinearB,
                targetMedium: CodificationMedium.ClayTablet,
                translatorHoldingId: 0,
                translationDate: new HistoricalDate(-1490, 1, 1));

            Assert.That(record.TerminologyCoverage, Is.LessThan(0.60f));
        }

        [Test]
        public void Test63_Translation_ConceptualModelMismatch()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var sourceArtifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Theory", abstractionLevel: 0.85f);

            var (_, record) = repo.TranslateArtifact(
                sourceArtifact.ArtifactId,
                targetLanguageId: 4,
                targetWritingSystem: WritingSystemType.LinearB, // Concrete inventory script
                targetMedium: CodificationMedium.ClayTablet,
                translatorHoldingId: 0,
                translationDate: new HistoricalDate(-1490, 1, 1));

            Assert.That(record.ConceptualCompatibility, Is.LessThan(0.70f));
        }

        [Test]
        public void Test64_Translation_MeasurementSystemMismatch()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var sourceArtifact = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Precise Metallurgy", measurementPrecision: 0.90f);

            var (_, record) = repo.TranslateArtifact(
                sourceArtifact.ArtifactId,
                targetLanguageId: 4,
                targetWritingSystem: WritingSystemType.LinearB, // Lower numeric precision
                targetMedium: CodificationMedium.ClayTablet,
                translatorHoldingId: 0,
                translationDate: new HistoricalDate(-1490, 1, 1));

            Assert.That(record.MeasurementMismatch, Is.GreaterThan(0.10f));
        }

        [Test]
        public void Test65_Translation_TranslatorExpertise_ImprovesFidelity()
        {
            var (_, repo, def, holding) = CreateTestHarness();
            holding.UpdateMastery(0.9f, 0.9f);
            holding.UpdateDepths(0.9f, 0.9f, 0.8f);

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source");

            var (_, expertRecord) = repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, holding.HoldingId, new HistoricalDate(-1490, 1, 1));
            var (_, noviceRecord) = repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, 0, new HistoricalDate(-1490, 1, 1));

            Assert.That(expertRecord.FidelityScore, Is.GreaterThan(noviceRecord.FidelityScore));
        }

        [Test]
        public void Test66_Translation_IncompetentTranslator_DegradesFidelity()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var badHolding = repo.CreateHolding(def.KnowledgeId, KnowledgeHolderRef.Agent(99, 1, 1), new HistoricalDate(-1500, 1, 1),
                practicalMastery: 0.05f, theoreticalUnderstanding: 0.05f);

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source");

            var (_, record) = repo.TranslateArtifact(source.ArtifactId, 4, WritingSystemType.LinearB, CodificationMedium.ClayTablet, badHolding.HoldingId, new HistoricalDate(-1490, 1, 1));

            Assert.That(record.FidelityScore, Is.LessThan(0.50f));
        }

        [Test]
        public void Test67_Translation_GeneratesNewCodifiedArtifact()
        {
            var (_, repo, def, _) = CreateTestHarness();
            int countBefore = repo.Artifacts.Count;

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source Tablet");

            var (translated, _) = repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, 1, new HistoricalDate(-1490, 1, 1));

            Assert.That(repo.Artifacts.Count, Is.EqualTo(countBefore + 2)); // source + translated
            Assert.That(translated.ArtifactId, Is.Not.EqualTo(source.ArtifactId));
            Assert.That(translated.ParentArtifactId, Is.EqualTo(source.ArtifactId));
        }

        [Test]
        public void Test68_Translation_TranslatedArtifact_ParentLineagePreserved()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source Tablet");

            var (translated, _) = repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, 1, new HistoricalDate(-1490, 1, 1));

            Assert.That(translated.ParentArtifactId, Is.EqualTo(source.ArtifactId));
        }

        [Test]
        public void Test69_Translation_FrictionWarningRecorded()
        {
            var (world, repo, def, _) = CreateTestHarness();

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Complex Theory", abstractionLevel: 0.95f, measurementPrecision: 0.95f);

            // Cross-family without translator -> fidelity drops below 0.60
            repo.TranslateArtifact(source.ArtifactId, 4, WritingSystemType.LinearB, CodificationMedium.ClayTablet, 0, new HistoricalDate(-1490, 1, 1), chronicle: world.Chronicle);

            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.TranslationImpairedByFriction), Is.True);
        }

        [Test]
        public void Test70_Translation_ChronicledEvents_AttemptedAndCompleted()
        {
            var (world, repo, def, holding) = CreateTestHarness();
            holding.UpdateMastery(0.90f, 0.90f);
            holding.UpdateDepths(0.85f, 0.90f, 0.80f);

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Smelting Text");

            repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, holding.HoldingId, new HistoricalDate(-1490, 1, 1), chronicle: world.Chronicle);

            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.TranslationAttempted), Is.True);
            Assert.That(world.Chronicle.AllRecords.Any(r => r.EventType == InternationalEventType.TranslationCompleted), Is.True);
        }

        [Test]
        public void Test71_Translation_DoesNotCreateTechnology()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int techCountBefore = world.ValidatedTechnologies.Count;

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source");

            repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, 1, new HistoricalDate(-1490, 1, 1));

            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(techCountBefore));
        }

        [Test]
        public void Test72_Translation_DoesNotCreateProductionCapability()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int capCountBefore = world.ProductionCapabilities.Count;

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source");

            repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, 1, new HistoricalDate(-1490, 1, 1));

            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(capCountBefore));
        }

        [Test]
        public void Test73_Translation_DoesNotCreateEconomicAdoption()
        {
            var (world, repo, def, _) = CreateTestHarness();
            int adCountBefore = world.EconomicAdoptions.Count;

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source");

            repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, 1, new HistoricalDate(-1490, 1, 1));

            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(adCountBefore));
        }

        [Test]
        public void Test74_Translation_DoesNotGrantInstantMastery()
        {
            var (_, repo, def, holding) = CreateTestHarness();
            float masteryBefore = holding.PracticalMastery;

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source");

            repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, holding.HoldingId, new HistoricalDate(-1490, 1, 1));

            // Translation does NOT magically increase practical mastery of smelting
            Assert.That(holding.PracticalMastery, Is.EqualTo(masteryBefore));
        }

        [Test]
        public void Test75_Translation_HistoricalAvailabilityCheck()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var linearB = repo.GetWritingSystem(WritingSystemType.LinearB); // Earliest date: -1450 BC
            bool isAnachronisticAt1600BC = linearB.IsAnachronisticFor(new HistoricalDate(-1600, 1, 1), isSandboxMode: false);

            Assert.That(isAnachronisticAt1600BC, Is.True);
        }

        [Test]
        public void Test76_Translation_LimitationNotesAppended()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var source = repo.CreateArtifact(def.KnowledgeId, KnowledgeHolderRef.Agent(1, 1, 10), 1,
                new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Technical Smelting", abstractionLevel: 0.9f);

            var (_, record) = repo.TranslateArtifact(source.ArtifactId, 4, WritingSystemType.LinearB, CodificationMedium.ClayTablet, 0, new HistoricalDate(-1490, 1, 1));

            Assert.That(record.LimitationNotes, Is.Not.Empty);
            Assert.That(record.LimitationNotes, Does.Contain("Measurement mismatch").Or.Contain("rounding error"));
        }

        #endregion

        #region 5. Multi-Scale SimLOD, Persistence, Allocations & Stress Runs (Tests 77 - 84)

        [Test]
        public void Test77_SimLOD_LOD1_RegionalSummary_IncludesArtifactsNodesAndTacit()
        {
            var (_, repo, def, holding) = CreateTestHarness();

            repo.CreateArtifact(def.KnowledgeId, holding.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Scroll");
            repo.Network.CreateNode(holding.Holder, NetworkNodeType.Workshop, kingdomId: 1, settlementId: 10, territoryId: 10);

            var summary = repo.GetRegionalSummary(10, settlementId: 10);

            Assert.That(summary.TotalCodifiedArtifacts, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.NetworkNodeCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.AverageTacitDepth, Is.GreaterThan(0.0f));
        }

        [Test]
        public void Test78_SimLOD_LOD2_PolitySummary_IncludesArtifactsEdgesAndMastery()
        {
            var (_, repo, def, holding) = CreateTestHarness();

            repo.CreateArtifact(def.KnowledgeId, holding.Holder, 1, new HistoricalDate(-1500, 1, 1), 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, "Scroll");
            var n1 = repo.Network.CreateNode(holding.Holder, NetworkNodeType.Workshop, kingdomId: 1);
            var n2 = repo.Network.CreateNode(holding.Holder, NetworkNodeType.GovernmentBureau, kingdomId: 1);
            repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Institutional);

            var summary = repo.GetPolitySummary(1);

            Assert.That(summary.TotalCodifiedArtifacts, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.NetworkEdgeCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.AveragePracticalMastery, Is.GreaterThan(0.0f));
        }

        [Test]
        public void Test79_SimLOD_LOD3_CivilizationSummary_IncludesArtifactsEdgesAndTranslations()
        {
            var (_, repo, def, holding) = CreateTestHarness();

            var source = repo.CreateArtifact(def.KnowledgeId, holding.Holder, 1, new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Source");
            repo.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, holding.HoldingId, new HistoricalDate(-1490, 1, 1));

            var n1 = repo.Network.CreateNode(holding.Holder, NetworkNodeType.Workshop);
            var n2 = repo.Network.CreateNode(holding.Holder, NetworkNodeType.GovernmentBureau);
            repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Institutional);

            var summary = repo.GetCivilizationSummary();

            Assert.That(summary.TotalCivilizationArtifacts, Is.GreaterThanOrEqualTo(2));
            Assert.That(summary.TotalNetworkEdges, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.ActiveTranslationsCount, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test80_SaveLoad_FullRoundTrip_BitForBitRestoration()
        {
            var (worldA, repoA, defA, holdingA) = CreateTestHarness();

            // Populate C-G-B, C-G-C, C-G-D, C-G-E state
            holdingA.AdvancePracticalExperience(0.3f, 3);
            var source = repoA.CreateArtifact(defA.KnowledgeId, holdingA.Holder, 1, new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Original Tablet");
            var (translated, transRecord) = repoA.TranslateArtifact(source.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, holdingA.HoldingId, new HistoricalDate(-1495, 1, 1));

            var n1 = repoA.Network.CreateNode(holdingA.Holder, NetworkNodeType.Workshop, kingdomId: 1, settlementId: 10);
            var n2 = repoA.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 20), NetworkNodeType.Temple, kingdomId: 1, settlementId: 20);
            var edge = repoA.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Geographic, distanceKm: 75f);

            // Save state
            var saveData = worldA.SaveState();

            // Restore in fresh world
            var worldB = new SimulationWorld(111111UL, new HistoricalDate(-1500, 1, 1));
            worldB.RestoreState(saveData);

            // Assert exact restoration
            Assert.That(worldB.KnowledgeDefinitions.Count, Is.EqualTo(worldA.KnowledgeDefinitions.Count));
            Assert.That(worldB.KnowledgeHoldings.Count, Is.EqualTo(worldA.KnowledgeHoldings.Count));
            Assert.That(worldB.CodifiedArtifacts.Count, Is.EqualTo(worldA.CodifiedArtifacts.Count));
            Assert.That(worldB.KnowledgeNetwork.Nodes.Count, Is.EqualTo(worldA.KnowledgeNetwork.Nodes.Count));
            Assert.That(worldB.KnowledgeNetwork.Edges.Count, Is.EqualTo(worldA.KnowledgeNetwork.Edges.Count));
            Assert.That(worldB.TranslationEngine.Translations.Count, Is.EqualTo(worldA.TranslationEngine.Translations.Count));

            var restoredHolding = worldB.KnowledgeRepository.GetHolding(holdingA.HoldingId);
            Assert.That(restoredHolding.PracticalMastery, Is.EqualTo(holdingA.PracticalMastery).Within(0.0001f));
            Assert.That(restoredHolding.ExperienceEvidenceCount, Is.EqualTo(holdingA.ExperienceEvidenceCount));

            var restoredSource = worldB.KnowledgeRepository.GetArtifact(source.ArtifactId);
            Assert.That(restoredSource.Title, Is.EqualTo(source.Title));

            var restoredTranslated = worldB.KnowledgeRepository.GetArtifact(translated.ArtifactId);
            Assert.That(restoredTranslated.ParentArtifactId, Is.EqualTo(source.ArtifactId));

            var restoredEdge = worldB.KnowledgeNetwork.GetEdge(edge.EdgeId);
            Assert.That(restoredEdge.DistanceKm, Is.EqualTo(75f).Within(0.001f));
        }

        [Test]
        public void Test81_SaveLoad_Determinism_MidpointSaveLoadEquivalence()
        {
            // Continuous 60-day baseline
            var (worldBaseline, _, _, _) = CreateTestHarness();
            worldBaseline.StepDays(60);

            // Midpoint 30-day branch, save, restore, step remaining 30 days
            var (worldBranchA, _, _, _) = CreateTestHarness();
            worldBranchA.StepDays(30);

            var saveState = worldBranchA.SaveState();
            var worldBranchB = new SimulationWorld(999999UL, new HistoricalDate(-1500, 1, 1));
            worldBranchB.RestoreState(saveState);
            worldBranchB.StepDays(30);

            Assert.That(worldBranchB.Clock.TotalDaysElapsed, Is.EqualTo(worldBaseline.Clock.TotalDaysElapsed));
            Assert.That(worldBranchB.KnowledgeDefinitions.Count, Is.EqualTo(worldBaseline.KnowledgeDefinitions.Count));
            Assert.That(worldBranchB.KnowledgeHoldings.Count, Is.EqualTo(worldBaseline.KnowledgeHoldings.Count));

            var defBase = worldBaseline.KnowledgeRepository.GetDefinition(1);
            var defBranch = worldBranchB.KnowledgeRepository.GetDefinition(1);
            Assert.That(defBranch.Confidence, Is.EqualTo(defBase.Confidence).Within(0.001f));
        }

        [Test]
        public void Test82_Performance_ZeroManagedAllocations_SteadyStateWeeklyStep()
        {
            var (world, repo, def, holding) = CreateTestHarness();

            // Populate full network, artifacts, and translation structures
            var art = repo.CreateArtifact(def.KnowledgeId, holding.Holder, 1, new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Tablet");
            repo.TranslateArtifact(art.ArtifactId, 1, WritingSystemType.EgyptianHieratic, CodificationMedium.PapyrusScroll, holding.HoldingId, new HistoricalDate(-1495, 1, 1));
            var n1 = repo.Network.CreateNode(holding.Holder, NetworkNodeType.Workshop, kingdomId: 1, settlementId: 10);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 20), NetworkNodeType.Temple, kingdomId: 1, settlementId: 20);
            repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Geographic, distanceKm: 50f);

            // Warm-up step
            world.StepDays(7);

            // Allocation measurement
            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

            long allocated = afterAlloc - beforeAlloc;
            Assert.That(allocated, Is.EqualTo(0), "Steady-state world.StepDays(7) with knowledge network and artifacts must produce 0 managed heap allocations.");
        }

        [Test]
        public void Test83_Stress_CenturyScale_100YearAnd200YearRuns()
        {
            var (world, repo, def, holding) = CreateTestHarness();

            repo.CreateArtifact(def.KnowledgeId, holding.Holder, 1, new HistoricalDate(-1500, 1, 1), 2, WritingSystemType.MesopotamianCuneiform, CodificationMedium.ClayTablet, "Tablet");
            var n1 = repo.Network.CreateNode(holding.Holder, NetworkNodeType.Workshop, kingdomId: 1, settlementId: 10);
            var n2 = repo.Network.CreateNode(KnowledgeHolderRef.Institution(2, 1, 20), NetworkNodeType.Temple, kingdomId: 1, settlementId: 20);
            repo.Network.CreateEdge(n1.NodeId, n2.NodeId, NetworkEdgeType.Geographic, distanceKm: 50f);

            // 100-Year run
            var sw = Stopwatch.StartNew();
            world.StepDays(36000);
            sw.Stop();

            long elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            long ticksPerSec = (36000L * 1000L) / elapsedMs;
            Console.WriteLine($"\n[100-YEAR KNOWLEDGE NETWORKS RUN COMPLETE] 36,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1400));
            Assert.That(ticksPerSec, Is.GreaterThan(100000L));

            // 200-Year run
            sw.Restart();
            world.StepDays(36000); // Step another 100 years to reach 200 years total
            sw.Stop();

            elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            ticksPerSec = (36000L * 1000L) / elapsedMs;
            Console.WriteLine($"\n[200-YEAR KNOWLEDGE NETWORKS RUN COMPLETE] 72,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1300));
            Assert.That(ticksPerSec, Is.GreaterThan(100000L));
        }

        [Test]
        public void Test84_Invariants_StrictZeroProhibitedEvents()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            var events = world.Chronicle.AllRecords;

            int transferCount = events.Count(e => e.NarrativeSummary.Contains("KnowledgeTransfer", StringComparison.OrdinalIgnoreCase));
            int diffusionCount = events.Count(e => e.NarrativeSummary.Contains("Diffusion", StringComparison.OrdinalIgnoreCase));
            int apprenticeshipCount = events.Count(e => e.NarrativeSummary.Contains("ApprenticeshipMission", StringComparison.OrdinalIgnoreCase));
            int scholarCount = events.Count(e => e.NarrativeSummary.Contains("ScholarMission", StringComparison.OrdinalIgnoreCase));
            int secrecyCount = events.Count(e => e.NarrativeSummary.Contains("Secrecy", StringComparison.OrdinalIgnoreCase));
            int obsolescenceCount = events.Count(e => e.NarrativeSummary.Contains("Obsolescence", StringComparison.OrdinalIgnoreCase));

            Assert.That(transferCount, Is.EqualTo(0), "KnowledgeTransferEvents must be 0");
            Assert.That(diffusionCount, Is.EqualTo(0), "KnowledgeDiffusionEvents must be 0");
            Assert.That(apprenticeshipCount, Is.EqualTo(0), "ApprenticeshipEvents must be 0");
            Assert.That(scholarCount, Is.EqualTo(0), "ScholarMissionEvents must be 0");
            Assert.That(secrecyCount, Is.EqualTo(0), "SecrecyEvents must be 0");
            Assert.That(obsolescenceCount, Is.EqualTo(0), "ObsolescenceEvents must be 0");
        }

        #endregion
    }
}
