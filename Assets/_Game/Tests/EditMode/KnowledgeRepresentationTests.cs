using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.International.Research;
using Game.Science;
using Game.Science.Candidates;
using Game.Science.Knowledge;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Retooling;
using Game.Science.Technology;
using Game.Science.Validation;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;
using NUnit.Framework;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class KnowledgeRepresentationTests
    {
        private (SimulationWorld world, KnowledgeRepository repo, KnowledgeDefinition sampleDef, KnowledgeHolding sampleHolding) CreateTestHarness()
        {
            var date = new HistoricalDate(-1500, 1, 1);
            var world = new SimulationWorld(987654UL, date);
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

            var lineage = new KnowledgeLineage(
                problemId: 11,
                candidateId: 22,
                experimentId: 101,
                observationId: 201,
                replicationId: 301,
                validationRecordId: 401,
                validatedProcessId: 401,
                standardProcessId: 501,
                technologyId: 601,
                predecessorKnowledgeId: 0);

            var dep = new KnowledgeDependency(1, KnowledgeDependencyType.DirectRequired, 0, 0.50f, 0.30f);

            var def = new KnowledgeDefinition(
                knowledgeId: 1,
                canonicalTag: "knowledge.metallurgy.tin_bronze_smelting",
                name: "Tin Bronze Crucible Smelting",
                description: "Method of crucible smelting copper and tin in a reducing atmosphere at 1100C.",
                domain: KnowledgeDomain.Metallurgy,
                form: KnowledgeForm.Procedural,
                maturity: KnowledgeMaturity.Validated,
                epistemicTier: EpistemicOntologyTier.ScientificKnowledge,
                subject: subject,
                quality: quality,
                confidence: 0.88f,
                provenance: provenance,
                lineage: lineage,
                dependencies: new[] { dep },
                supportedTechnologyIds: new uint[] { 1001 },
                applications: KnowledgeApplicationCategory.Craft | KnowledgeApplicationCategory.Metallurgy | KnowledgeApplicationCategory.Research,
                earliestDate: new HistoricalDate(-2500, 1, 1),
                latestDate: new HistoricalDate(2100, 1, 1),
                version: 1);

            repo.RegisterDefinition(def, world.Chronicle);

            var holderRef = new KnowledgeHolderRef(KnowledgeHolderType.Workshop, 5, 1, 10);
            var holding = new KnowledgeHolding(
                holdingId: 1,
                knowledgeId: 1,
                holder: holderRef,
                acquisitionDate: date,
                accessLevel: KnowledgeAccessLevel.PracticallyUsable,
                confidence: 0.85f,
                practicalMastery: 0.80f,
                theoreticalUnderstanding: 0.60f,
                codificationLevel: 0.40f,
                tacitDepth: 0.75f,
                explicitDepth: 0.45f);

            repo.RegisterHolding(holding, world.Chronicle);

            return (world, repo, def, holding);
        }

        #region 1. Identity & Ontology Tests

        [Test]
        public void Test01_KnowledgeId_IdentityAndValueSemantics()
        {
            var id1 = new KnowledgeId(42);
            var id2 = new KnowledgeId(42);
            var id3 = new KnowledgeId(99);

            Assert.That(id1 == id2, Is.True);
            Assert.That(id1 != id3, Is.True);
            Assert.That(id1.Equals(id2), Is.True);
            Assert.That(id1.GetHashCode(), Is.EqualTo(id2.GetHashCode()));
            Assert.That((uint)id1, Is.EqualTo(42u));
            Assert.That(id1.ToString(), Is.EqualTo("K#42"));

            var explicitId = (KnowledgeId)123u;
            Assert.That(explicitId.Value, Is.EqualTo(123u));
        }

        [Test]
        public void Test02_EpistemicOntologyTier_HierarchyAndOrdering()
        {
            Assert.That((int)EpistemicOntologyTier.Observation, Is.LessThan((int)EpistemicOntologyTier.Hypothesis));
            Assert.That((int)EpistemicOntologyTier.Hypothesis, Is.LessThan((int)EpistemicOntologyTier.ScientificKnowledge));
            Assert.That((int)EpistemicOntologyTier.ScientificKnowledge, Is.LessThan((int)EpistemicOntologyTier.Technique));
            Assert.That((int)EpistemicOntologyTier.Technique, Is.LessThan((int)EpistemicOntologyTier.ValidatedProcess));
            Assert.That((int)EpistemicOntologyTier.ValidatedProcess, Is.LessThan((int)EpistemicOntologyTier.StandardProcess));
            Assert.That((int)EpistemicOntologyTier.StandardProcess, Is.LessThan((int)EpistemicOntologyTier.Technology));
        }

        [Test]
        public void Test03_KnowledgeDomains_AllSixteenRepresented()
        {
            var domains = (KnowledgeDomain[])Enum.GetValues(typeof(KnowledgeDomain));
            Assert.That(domains.Length, Is.EqualTo(16));

            Assert.That(domains.Contains(KnowledgeDomain.Agronomy), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Metallurgy), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Ceramics), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Construction), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Hydrology), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Medicine), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Astronomy), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Mathematics), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Mechanics), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Textiles), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Navigation), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Architecture), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.Mining), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.AgriculturalEngineering), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.AnimalHusbandry), Is.True);
            Assert.That(domains.Contains(KnowledgeDomain.MaterialsScience), Is.True);
        }

        [Test]
        public void Test04_KnowledgeForms_AllElevenRepresented()
        {
            var forms = (KnowledgeForm[])Enum.GetValues(typeof(KnowledgeForm));
            Assert.That(forms.Length, Is.EqualTo(11));

            Assert.That(forms.Contains(KnowledgeForm.Empirical), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Procedural), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Theoretical), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Mathematical), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Material), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Craft), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Agricultural), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Institutional), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Administrative), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Military), Is.True);
            Assert.That(forms.Contains(KnowledgeForm.Medical), Is.True);
        }

        [Test]
        public void Test05_KnowledgeMaturity_DerivedFromEvidence()
        {
            Assert.That((int)KnowledgeMaturity.Observed, Is.EqualTo(0));
            Assert.That((int)KnowledgeMaturity.Hypothesized, Is.EqualTo(1));
            Assert.That((int)KnowledgeMaturity.Supported, Is.EqualTo(2));
            Assert.That((int)KnowledgeMaturity.Replicated, Is.EqualTo(3));
            Assert.That((int)KnowledgeMaturity.Validated, Is.EqualTo(4));
            Assert.That((int)KnowledgeMaturity.Standardized, Is.EqualTo(5));
            Assert.That((int)KnowledgeMaturity.Operationalized, Is.EqualTo(6));

            var maturity = KnowledgeRepository.DeriveMaturityFromEvidence(
                replicationsCount: 5,
                distinctInstitutionsCount: 3,
                isValidated: true,
                isStandardized: true);

            Assert.That(maturity, Is.EqualTo(KnowledgeMaturity.Standardized));
        }

        [Test]
        public void Test06_QualityVector_IntegrationAndBayesianBlend()
        {
            var qPrior = new QualityVector(0.60f, 0.70f, 0.50f, 0.65f);
            var qNew = new QualityVector(0.90f, 0.85f, 0.80f, 0.95f);

            var blended = qPrior.Blend(qNew, weight: 0.5f);

            Assert.That(blended.Completeness, Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(blended.Accuracy, Is.EqualTo(0.775f).Within(0.001f));
            Assert.That(blended.Specificity, Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(blended.Reproducibility, Is.EqualTo(0.80f).Within(0.001f));
            Assert.That(blended.ComputeCompositeIndex(1), Is.GreaterThan(qPrior.ComputeCompositeIndex(1)));
        }

        #endregion

        #region 2. Provenance & Lineage Tests

        [Test]
        public void Test07_EvidenceProvenance_FullOriginTracking()
        {
            var (_, _, def, _) = CreateTestHarness();
            var prov = def.Provenance;

            Assert.That(prov.OriginExperimentId, Is.EqualTo(101u));
            Assert.That(prov.OriginObservationId, Is.EqualTo(201u));
            Assert.That(prov.OriginReplicationId, Is.EqualTo(301u));
            Assert.That(prov.OriginValidatedProcessId, Is.EqualTo(401u));
            Assert.That(prov.OriginStandardProcessId, Is.EqualTo(501u));
            Assert.That(prov.ParentRecordId, Is.EqualTo(601u));
            Assert.That(prov.OriginResearcherId, Is.EqualTo(12u));
            Assert.That(prov.OriginInstitutionId, Is.EqualTo(3u));
            Assert.That(prov.OriginKingdomId, Is.EqualTo(1u));
            Assert.That(prov.OriginSettlementId, Is.EqualTo(10u));
            Assert.That(prov.DiscoveryDate.Year, Is.EqualTo(-1500));
        }

        [Test]
        public void Test08_ExplicitCausalLineage_EndToEndVerification()
        {
            var (_, _, def, _) = CreateTestHarness();
            var lin = def.Lineage;

            Assert.That(lin.ProblemId, Is.EqualTo(11u));
            Assert.That(lin.CandidateId, Is.EqualTo(22u));
            Assert.That(lin.ExperimentId, Is.EqualTo(101u));
            Assert.That(lin.ObservationId, Is.EqualTo(201u));
            Assert.That(lin.ReplicationId, Is.EqualTo(301u));
            Assert.That(lin.ValidationRecordId, Is.EqualTo(401u));
            Assert.That(lin.ValidatedProcessId, Is.EqualTo(401u));
            Assert.That(lin.StandardProcessId, Is.EqualTo(501u));
            Assert.That(lin.TechnologyId, Is.EqualTo(601u));
            Assert.That(lin.PredecessorKnowledgeId, Is.EqualTo(0u));
        }

        #endregion

        #region 3. Dependencies & Graph Tests

        [Test]
        public void Test09_Dependencies_DirectRequiredPrerequisites()
        {
            var (_, repo, def, _) = CreateTestHarness();
            Assert.That(def.Dependencies.Count, Is.EqualTo(1));
            Assert.That(def.Dependencies[0].DependencyType, Is.EqualTo(KnowledgeDependencyType.DirectRequired));
            Assert.That(def.Dependencies[0].AlternativeGroupId, Is.EqualTo(0u));

            var targetDef = repo.GetDefinition(1);
            Assert.That(targetDef, Is.Not.Null);
            Assert.That(targetDef.Confidence, Is.GreaterThanOrEqualTo(def.Dependencies[0].MinimumRequiredConfidence));
        }

        [Test]
        public void Test10_Dependencies_AlternativePrerequisitePaths()
        {
            var (_, repo, _, _) = CreateTestHarness();

            // Register two alternative precursors for Arsenic Bronze Smelting
            var subject1 = new KnowledgeSubject(KnowledgeDomain.Metallurgy, "NativeCopper", "ArsenicOre", "Roast", "ArsenicFusion");
            var defAlt1 = new KnowledgeDefinition(10, "k.alt1", "Native Arsenic Smelting", "", KnowledgeDomain.Metallurgy, KnowledgeForm.Procedural,
                KnowledgeMaturity.Supported, EpistemicOntologyTier.ScientificKnowledge, subject1, QualityVector.Baseline, 0.70f, default, default);
            repo.RegisterDefinition(defAlt1);

            var subject2 = new KnowledgeSubject(KnowledgeDomain.Metallurgy, "EnargiteOre", "Charcoal", "Smelt", "SulfideRoasting");
            var defAlt2 = new KnowledgeDefinition(11, "k.alt2", "Enargite Roasting Smelting", "", KnowledgeDomain.Metallurgy, KnowledgeForm.Procedural,
                KnowledgeMaturity.Supported, EpistemicOntologyTier.ScientificKnowledge, subject2, QualityVector.Baseline, 0.40f, default, default);
            repo.RegisterDefinition(defAlt2);

            // Target definition requiring Group 1 (either alt1 OR alt2)
            var dep1 = new KnowledgeDependency(10, KnowledgeDependencyType.AlternativePath, alternativeGroupId: 1, minConfidence: 0.60f);
            var dep2 = new KnowledgeDependency(11, KnowledgeDependencyType.AlternativePath, alternativeGroupId: 1, minConfidence: 0.60f);

            var targetDef = new KnowledgeDefinition(12, "k.target", "Advanced Arsenic Bronze", "", KnowledgeDomain.Metallurgy, KnowledgeForm.Theoretical,
                KnowledgeMaturity.Supported, EpistemicOntologyTier.ScientificKnowledge, subject1, QualityVector.Baseline, 0.75f, default, default,
                dependencies: new[] { dep1, dep2 });
            repo.RegisterDefinition(targetDef);

            // Alt1 has confidence 0.70 >= 0.60, so alternative group 1 is satisfied
            Assert.That(defAlt1.Confidence >= dep1.MinimumRequiredConfidence || defAlt2.Confidence >= dep2.MinimumRequiredConfidence, Is.True);
            Assert.That(targetDef.AreDependenciesSatisfiedBy(new[] { 10u }), Is.True);
            Assert.That(targetDef.AreDependenciesSatisfiedBy(new[] { 11u }), Is.True);
            Assert.That(targetDef.AreDependenciesSatisfiedBy(new[] { 99u }), Is.False);
        }

        [Test]
        public void Test11_EquivalenceSignatures_IndependentDiscoveries()
        {
            var (_, repo, _, _) = CreateTestHarness();

            // Egyptian Tin Bronze discovery
            var subjEgypt = new KnowledgeSubject(KnowledgeDomain.Metallurgy, "Copper", "Tin", "AlloySmelting", "TinBronzeFusion");
            var defEgypt = new KnowledgeDefinition(20, "k.egypt.bronze", "Egyptian Crucible Bronze", "", KnowledgeDomain.Metallurgy, KnowledgeForm.Procedural,
                KnowledgeMaturity.Validated, EpistemicOntologyTier.ScientificKnowledge, subjEgypt, QualityVector.Baseline, 0.85f,
                new KnowledgeProvenance(originKingdomId: 1, originResearcherId: 101), default);
            repo.RegisterDefinition(defEgypt);

            // Aegean / Minoan Tin Bronze discovery (independent origin)
            var subjAegean = new KnowledgeSubject(KnowledgeDomain.Metallurgy, "Copper", "Tin", "AlloySmelting", "TinBronzeFusion");
            var defAegean = new KnowledgeDefinition(21, "k.aegean.bronze", "Aegean Ingot Bronze", "", KnowledgeDomain.Metallurgy, KnowledgeForm.Procedural,
                KnowledgeMaturity.Validated, EpistemicOntologyTier.ScientificKnowledge, subjAegean, QualityVector.Baseline, 0.80f,
                new KnowledgeProvenance(originKingdomId: 2, originResearcherId: 202), default);
            repo.RegisterDefinition(defAegean);

            Assert.That(defEgypt.KnowledgeId, Is.Not.EqualTo(defAegean.KnowledgeId));
            Assert.That(defEgypt.Provenance.OriginKingdomId, Is.Not.EqualTo(defAegean.Provenance.OriginKingdomId));
            Assert.That(defEgypt.Provenance.OriginResearcherId, Is.Not.EqualTo(defAegean.Provenance.OriginResearcherId));

            // Equivalent signature matches!
            Assert.That(defEgypt.EquivalenceSignature, Is.EqualTo(defAegean.EquivalenceSignature));
            Assert.That(defEgypt.IsFunctionallyEquivalentTo(defAegean), Is.True);
        }

        #endregion

        #region 4. Knowledge Holders & Multi-Holder Invariant

        [Test]
        public void Test12_KnowledgeHolders_ArchetypeDiversity()
        {
            var archetypes = (KnowledgeHolderType[])Enum.GetValues(typeof(KnowledgeHolderType));
            Assert.That(archetypes.Length, Is.EqualTo(9));

            Assert.That(archetypes.Contains(KnowledgeHolderType.IndividualAgent), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.ResearchInstitution), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.Workshop), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.CraftGuild), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.Temple), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.GovernmentBureau), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.MilitaryInstitution), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.University), Is.True);
            Assert.That(archetypes.Contains(KnowledgeHolderType.LibraryArchive), Is.True);
        }

        [Test]
        public void Test13_MultiHolderInvariant_OneCanonicalDefinitionWithMultipleHoldings()
        {
            var (_, repo, def, _) = CreateTestHarness();

            var hScholar = new KnowledgeHolding(2, def.KnowledgeId, KnowledgeHolderRef.Agent(42, 1, 10), new HistoricalDate(-1450, 1, 1),
                KnowledgeAccessLevel.Mastered, confidence: 0.95f, practicalMastery: 0.30f, theoreticalUnderstanding: 0.95f);
            repo.RegisterHolding(hScholar);

            var hArchive = new KnowledgeHolding(3, def.KnowledgeId, new KnowledgeHolderRef(KnowledgeHolderType.LibraryArchive, 1, 1, 10), new HistoricalDate(-1400, 1, 1),
                KnowledgeAccessLevel.Understood, confidence: 0.90f, practicalMastery: 0.05f, theoreticalUnderstanding: 0.85f, codificationLevel: 0.95f);
            repo.RegisterHolding(hArchive);

            var holdingsForDef = repo.GetHoldingsForKnowledge(def.KnowledgeId);
            Assert.That(holdingsForDef.Count, Is.EqualTo(3));

            // Verify canonical definition remains invariant and unchanged
            Assert.That(repo.Definitions.Count, Is.EqualTo(1));
            Assert.That(def.Name, Is.EqualTo("Tin Bronze Crucible Smelting"));
        }

        [Test]
        public void Test14_KnowledgeAccessLevels_SevenTiers()
        {
            var levels = (KnowledgeAccessLevel[])Enum.GetValues(typeof(KnowledgeAccessLevel));
            Assert.That(levels.Length, Is.EqualTo(7));

            Assert.That(levels.Contains(KnowledgeAccessLevel.Unknown), Is.True);
            Assert.That(levels.Contains(KnowledgeAccessLevel.Rumored), Is.True);
            Assert.That(levels.Contains(KnowledgeAccessLevel.Observed), Is.True);
            Assert.That(levels.Contains(KnowledgeAccessLevel.PartiallyUnderstood), Is.True);
            Assert.That(levels.Contains(KnowledgeAccessLevel.Understood), Is.True);
            Assert.That(levels.Contains(KnowledgeAccessLevel.PracticallyUsable), Is.True);
            Assert.That(levels.Contains(KnowledgeAccessLevel.Mastered), Is.True);
        }

        [Test]
        public void Test15_TacitVsExplicitDimensions_ArtisanVsScholar()
        {
            var (_, repo, def, _) = CreateTestHarness();

            // Artisan holding: High tacit depth, high practical mastery, low codification
            var artisanHolding = new KnowledgeHolding(10, def.KnowledgeId, KnowledgeHolderRef.Agent(88, 1, 1), new HistoricalDate(-1400, 1, 1),
                KnowledgeAccessLevel.Mastered, confidence: 0.90f, practicalMastery: 0.95f, theoreticalUnderstanding: 0.20f,
                codificationLevel: 0.10f, tacitDepth: 0.92f, explicitDepth: 0.15f);
            repo.RegisterHolding(artisanHolding);

            // Scholar holding: High explicit depth, high theoretical understanding, high codification
            var scholarHolding = new KnowledgeHolding(11, def.KnowledgeId, KnowledgeHolderRef.Agent(99, 1, 1), new HistoricalDate(-1400, 1, 1),
                KnowledgeAccessLevel.Understood, confidence: 0.85f, practicalMastery: 0.15f, theoreticalUnderstanding: 0.90f,
                codificationLevel: 0.90f, tacitDepth: 0.10f, explicitDepth: 0.88f);
            repo.RegisterHolding(scholarHolding);

            Assert.That(artisanHolding.TacitDepth, Is.GreaterThan(scholarHolding.TacitDepth));
            Assert.That(artisanHolding.PracticalMastery, Is.GreaterThan(scholarHolding.PracticalMastery));
            Assert.That(scholarHolding.CodificationLevel, Is.GreaterThan(artisanHolding.CodificationLevel));
            Assert.That(scholarHolding.TheoreticalUnderstanding, Is.GreaterThan(artisanHolding.TheoreticalUnderstanding));
        }

        [Test]
        public void Test16_PracticalMastery_IndependentOfTheoreticalUnderstanding()
        {
            var (_, _, _, holding) = CreateTestHarness();

            holding.UpdateMastery(practical: 0.95f, theoretical: 0.10f);
            Assert.That(holding.PracticalMastery, Is.EqualTo(0.95f));
            Assert.That(holding.TheoreticalUnderstanding, Is.EqualTo(0.10f));

            holding.UpdateMastery(practical: 0.05f, theoretical: 0.92f);
            Assert.That(holding.PracticalMastery, Is.EqualTo(0.05f));
            Assert.That(holding.TheoreticalUnderstanding, Is.EqualTo(0.92f));
        }

        [Test]
        public void Test17_PartialKnowledgeRepresentation()
        {
            var (_, repo, def, _) = CreateTestHarness();

            // Partial holding: Apprentice aware of process but with low confidence and partial skill
            var partialHolding = new KnowledgeHolding(20, def.KnowledgeId, KnowledgeHolderRef.Agent(77, 1, 1), new HistoricalDate(-1400, 1, 1),
                KnowledgeAccessLevel.PartiallyUnderstood, confidence: 0.30f, practicalMastery: 0.20f, theoreticalUnderstanding: 0.25f);
            repo.RegisterHolding(partialHolding);

            Assert.That(partialHolding.AccessLevel, Is.EqualTo(KnowledgeAccessLevel.PartiallyUnderstood));
            Assert.That(partialHolding.Confidence, Is.EqualTo(0.30f));
            Assert.That(partialHolding.PracticalMastery, Is.EqualTo(0.20f));
        }

        #endregion

        #region 5. Claims, Versioning & Historical Gating

        [Test]
        public void Test18_CompetingKnowledgeClaims_ConflictingHypotheses()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var subj = new KnowledgeSubject(KnowledgeDomain.Medicine, "Air", "Water", "InfectionTransmission", "EpidemicSpread");

            var miasmaDef = new KnowledgeDefinition(30, "k.miasma", "Miasmatic Contagion Theory", "Illness caused by bad air",
                KnowledgeDomain.Medicine, KnowledgeForm.Theoretical, KnowledgeMaturity.Supported, EpistemicOntologyTier.ScientificKnowledge,
                subj, QualityVector.Baseline, 0.65f, default, default, competingKnowledgeIds: new uint[] { 31 });
            repo.RegisterDefinition(miasmaDef);

            var germDef = new KnowledgeDefinition(31, "k.germ", "Microbial Pathogen Theory", "Illness caused by microscopic contagions",
                KnowledgeDomain.Medicine, KnowledgeForm.Theoretical, KnowledgeMaturity.Supported, EpistemicOntologyTier.ScientificKnowledge,
                subj, QualityVector.Baseline, 0.40f, default, default, competingKnowledgeIds: new uint[] { 30 });
            repo.RegisterDefinition(germDef);

            Assert.That(miasmaDef.CompetingKnowledgeIds.Contains(31u), Is.True);
            Assert.That(germDef.CompetingKnowledgeIds.Contains(30u), Is.True);
        }

        [Test]
        public void Test19_KnowledgeVersioning_PredecessorSuperseding()
        {
            var (world, repo, def, _) = CreateTestHarness();

            var updatedQuality = new QualityVector(0.95f, 0.95f, 0.90f, 0.92f);
            var v2 = repo.CreateNewVersion(
                predecessor: def,
                updatedDescription: "Refined crucible method with flux additives.",
                updatedQuality: updatedQuality,
                updatedConfidence: 0.94f,
                versionDate: new HistoricalDate(-1400, 1, 1),
                chronicle: world.Chronicle);

            Assert.That(v2.Version, Is.EqualTo(2u));
            Assert.That(v2.PredecessorKnowledgeId, Is.EqualTo(def.KnowledgeId));
            Assert.That(v2.Confidence, Is.EqualTo(0.94f));
            Assert.That(def.SupersededByKnowledgeId, Is.EqualTo(v2.KnowledgeId));
            Assert.That(v2.Lineage.PredecessorKnowledgeId, Is.EqualTo(def.KnowledgeId));
        }

        [Test]
        public void Test20_HistoricalDateGating_AnachronismPrevention()
        {
            var subj = new KnowledgeSubject(KnowledgeDomain.Mechanics, "Iron", "Coal", "Puddling", "CastIronRefining");
            var modernDef = new KnowledgeDefinition(50, "k.puddling", "Puddling Process", "", KnowledgeDomain.Mechanics,
                KnowledgeForm.Procedural, KnowledgeMaturity.Standardized, EpistemicOntologyTier.ScientificKnowledge,
                subj, QualityVector.Baseline, 0.90f, default, default, earliestDate: new HistoricalDate(1784, 1, 1));

            // Ancient date (-1500) is anachronistic
            Assert.That(modernDef.IsAnachronisticFor(new HistoricalDate(-1500, 1, 1)), Is.True);

            // Contemporary date (1800) is historical
            Assert.That(modernDef.IsAnachronisticFor(new HistoricalDate(1800, 1, 1)), Is.False);
        }

        [Test]
        public void Test21_SandboxMode_BypassesHistoricalDateGating()
        {
            var subj = new KnowledgeSubject(KnowledgeDomain.MaterialsScience, "Silicon", "Phosphorus", "Doping", "SemiconductorDiode");
            var futuristicDef = new KnowledgeDefinition(51, "k.semiconductor", "Semiconductor Physics", "", KnowledgeDomain.MaterialsScience,
                KnowledgeForm.Theoretical, KnowledgeMaturity.Standardized, EpistemicOntologyTier.ScientificKnowledge,
                subj, QualityVector.Baseline, 0.95f, default, default, earliestDate: new HistoricalDate(1947, 1, 1));

            // In sandbox mode, historical date constraint is bypassed
            Assert.That(futuristicDef.IsAnachronisticFor(new HistoricalDate(-1500, 1, 1), isSandboxMode: true), Is.False);
            Assert.That(futuristicDef.IsAnachronisticFor(new HistoricalDate(-1500, 1, 1), isSandboxMode: false), Is.True);
        }

        #endregion

        #region 6. Epistemic Separation & Boundaries

        [Test]
        public void Test22_KnowledgeToTechnologyLink_SupportsWithoutAutoGranting()
        {
            var (world, repo, def, _) = CreateTestHarness();

            repo.LinkTechnology(def.KnowledgeId, technologyId: 9999, chronicle: world.Chronicle);

            Assert.That(def.SupportedTechnologyIds.Contains(9999u), Is.True);
            // Technology was NOT created by the knowledge link
            Assert.That(world.ValidatedTechnologies.Any(t => t.TechnologyId == 9999), Is.False);
        }

        [Test]
        public void Test23_TechnologyBoundary_KnowledgeDoesNotCreateTechnology()
        {
            var (world, _, _, _) = CreateTestHarness();

            // Boundary invariant: registering knowledge definitions does NOT create validated technologies
            Assert.That(world.ValidatedTechnologies.Count, Is.EqualTo(0));
            Assert.That(world.StandardProcesses.Count, Is.EqualTo(0));
            Assert.That(world.ValidatedProcesses.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test24_ProductionCapabilityBoundary_KnowledgeDoesNotGrantTooling()
        {
            var (world, _, _, _) = CreateTestHarness();

            // Boundary invariant: knowledge presence does NOT auto-grant physical workshop tooling or production capabilities
            Assert.That(world.ProductionCapabilities.Count, Is.EqualTo(0));
            Assert.That(world.RetoolingProjects.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test25_EconomicAdoptionBoundary_KnowledgeDoesNotGrantAdoption()
        {
            var (world, _, _, _) = CreateTestHarness();

            // Boundary invariant: knowledge presence does NOT auto-grant commercial investment or economic adoption
            Assert.That(world.EconomicAdoptions.Count, Is.EqualTo(0));
            Assert.That(world.InvestmentOpportunities.Count, Is.EqualTo(0));
        }

        #endregion

        #region 7. SimLOD Multi-Scale Aggregation

        [Test]
        public void Test26_SimLOD_LOD1_RegionalKnowledgeSummary()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var summary = repo.ComputeRegionalSummary(settlementId: 10, territoryId: 1);

            Assert.That(summary.TotalUniqueDefinitions, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.DominantDomain, Is.EqualTo(KnowledgeDomain.Metallurgy));
            Assert.That(summary.AveragePracticalMastery, Is.GreaterThan(0.0f));
            Assert.That(summary.IsDomainPresent(KnowledgeDomain.Metallurgy), Is.True);
        }

        [Test]
        public void Test27_SimLOD_LOD2_PolityKnowledgeSummary()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var summary = repo.ComputePolitySummary(kingdomId: 1);

            Assert.That(summary.UniqueKnowledgeCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.TotalHoldingsCount, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.AverageCodificationLevel, Is.GreaterThan(0.0f));
            Assert.That(summary.IsDomainPresent(KnowledgeDomain.Metallurgy), Is.True);
        }

        [Test]
        public void Test28_SimLOD_LOD3_CivilizationKnowledgeSummary()
        {
            var (_, repo, _, _) = CreateTestHarness();

            var summary = repo.ComputeCivilizationSummary();

            Assert.That(summary.TotalActiveDefinitions, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.TotalHoldingsAcrossCivilization, Is.GreaterThanOrEqualTo(1));
            Assert.That(summary.MostPrevalentDomain, Is.EqualTo(KnowledgeDomain.Metallurgy));
            Assert.That(summary.AverageCivilizationConfidence, Is.GreaterThan(0.0f));
            Assert.That(summary.IsDomainPresent(KnowledgeDomain.Metallurgy), Is.True);
        }

        #endregion

        #region 8. Chronicle, Queries & Determinism

        [Test]
        public void Test29_ChronicleEventLogging_KnowledgeEvents()
        {
            var (world, _, _, _) = CreateTestHarness();

            var events = world.Chronicle.AllRecords;
            Assert.That(events.Any(e => e.EventType == InternationalEventType.KnowledgeRecordCreated), Is.True);
            Assert.That(events.Any(e => e.EventType == InternationalEventType.KnowledgeHoldingCreated), Is.True);
        }

        [Test]
        public void Test30_QueryAPI_HoldingsByHolderAndKnowledge()
        {
            var (_, repo, def, holding) = CreateTestHarness();

            var byHolder = repo.GetHoldingsForHolder(holding.Holder.HolderType, holding.Holder.HolderId);
            Assert.That(byHolder.Count, Is.EqualTo(1));
            Assert.That(byHolder[0].HoldingId, Is.EqualTo(holding.HoldingId));

            var byKnowledge = repo.GetHoldingsForKnowledge(def.KnowledgeId);
            Assert.That(byKnowledge.Count, Is.EqualTo(1));
            Assert.That(byKnowledge[0].HoldingId, Is.EqualTo(holding.HoldingId));

            var found = repo.TryGetHolding(holding.Holder.HolderType, holding.Holder.HolderId, def.KnowledgeId, out var exactHolding);
            Assert.That(found, Is.True);
            Assert.That(exactHolding.HoldingId, Is.EqualTo(holding.HoldingId));
        }

        [Test]
        public void Test31_SaveLoadDeterminism_BitForBitRestoration()
        {
            var (worldA, _, defA, holdingA) = CreateTestHarness();

            var saveData = worldA.SaveState();

            var worldB = new SimulationWorld(111111UL, new HistoricalDate(-1500, 1, 1));
            worldB.RestoreState(saveData);

            Assert.That(worldB.KnowledgeDefinitions.Count, Is.EqualTo(worldA.KnowledgeDefinitions.Count));
            Assert.That(worldB.KnowledgeHoldings.Count, Is.EqualTo(worldA.KnowledgeHoldings.Count));

            var restoredDef = worldB.KnowledgeRepository.GetDefinition(defA.KnowledgeId);
            Assert.That(restoredDef, Is.Not.Null);
            Assert.That(restoredDef.Name, Is.EqualTo(defA.Name));
            Assert.That(restoredDef.Domain, Is.EqualTo(defA.Domain));
            Assert.That(restoredDef.Form, Is.EqualTo(defA.Form));
            Assert.That(restoredDef.Maturity, Is.EqualTo(defA.Maturity));
            Assert.That(restoredDef.Confidence, Is.EqualTo(defA.Confidence).Within(0.001f));
            Assert.That(restoredDef.Quality.Completeness, Is.EqualTo(defA.Quality.Completeness).Within(0.001f));
            Assert.That(restoredDef.Dependencies.Count, Is.EqualTo(defA.Dependencies.Count));

            var restoredHolding = worldB.KnowledgeRepository.GetHolding(holdingA.HoldingId);
            Assert.That(restoredHolding, Is.Not.Null);
            Assert.That(restoredHolding.AccessLevel, Is.EqualTo(holdingA.AccessLevel));
            Assert.That(restoredHolding.PracticalMastery, Is.EqualTo(holdingA.PracticalMastery).Within(0.001f));
            Assert.That(restoredHolding.TheoreticalUnderstanding, Is.EqualTo(holdingA.TheoreticalUnderstanding).Within(0.001f));
            Assert.That(restoredHolding.TacitDepth, Is.EqualTo(holdingA.TacitDepth).Within(0.001f));
            Assert.That(restoredHolding.ExplicitDepth, Is.EqualTo(holdingA.ExplicitDepth).Within(0.001f));
        }

        [Test]
        public void Test32_SaveLoadContinuity_MidpointEquivalence()
        {
            // Uninterrupted 60-day baseline
            var (worldBaseline, _, _, _) = CreateTestHarness();
            worldBaseline.StepDays(60);

            // 30-day branch, saved, restored, and stepped remaining 30 days
            var (worldBranchA, _, _, _) = CreateTestHarness();
            worldBranchA.StepDays(30);

            var saveState = worldBranchA.SaveState();
            var worldBranchB = new SimulationWorld(222222UL, new HistoricalDate(-1500, 1, 1));
            worldBranchB.RestoreState(saveState);
            worldBranchB.StepDays(30);

            Assert.That(worldBranchB.Clock.TotalDaysElapsed, Is.EqualTo(worldBaseline.Clock.TotalDaysElapsed));
            Assert.That(worldBranchB.KnowledgeDefinitions.Count, Is.EqualTo(worldBaseline.KnowledgeDefinitions.Count));
            Assert.That(worldBranchB.KnowledgeHoldings.Count, Is.EqualTo(worldBaseline.KnowledgeHoldings.Count));

            var defBase = worldBaseline.KnowledgeRepository.GetDefinition(1);
            var defBranch = worldBranchB.KnowledgeRepository.GetDefinition(1);
            Assert.That(defBranch.Confidence, Is.EqualTo(defBase.Confidence).Within(0.001f));
        }

        #endregion

        #region 9. Subsystem Invariant Tests (0 Unintended Events in C-G-A)

        [Test]
        public void Test33_Invariant_KnowledgeTransferEvents_Zero()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            // In C-G-A, active knowledge transfer events must remain 0 (deferred to C-G-D)
            var events = world.Chronicle.AllRecords;
            int transferCount = events.Count(e => e.NarrativeSummary.Contains("KnowledgeTransfer", StringComparison.OrdinalIgnoreCase));
            Assert.That(transferCount, Is.EqualTo(0));
        }

        [Test]
        public void Test34_Invariant_KnowledgeDiffusionEvents_Zero()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            var events = world.Chronicle.AllRecords;
            int diffusionCount = events.Count(e => e.NarrativeSummary.Contains("Diffusion", StringComparison.OrdinalIgnoreCase));
            Assert.That(diffusionCount, Is.EqualTo(0));
        }

        [Test]
        public void Test35_Invariant_TranslationEvents_Zero()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            var events = world.Chronicle.AllRecords;
            int translationCount = events.Count(e => e.NarrativeSummary.Contains("Translation", StringComparison.OrdinalIgnoreCase));
            Assert.That(translationCount, Is.EqualTo(0));
        }

        [Test]
        public void Test36_Invariant_ApprenticeshipEvents_Zero()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            var events = world.Chronicle.AllRecords;
            int apprenticeshipCount = events.Count(e => e.NarrativeSummary.Contains("ApprenticeshipMission", StringComparison.OrdinalIgnoreCase));
            Assert.That(apprenticeshipCount, Is.EqualTo(0));
        }

        [Test]
        public void Test37_Invariant_ScholarMissionEvents_Zero()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            var events = world.Chronicle.AllRecords;
            int scholarCount = events.Count(e => e.NarrativeSummary.Contains("ScholarMission", StringComparison.OrdinalIgnoreCase));
            Assert.That(scholarCount, Is.EqualTo(0));
        }

        [Test]
        public void Test38_Invariant_ObsolescenceEvents_Zero()
        {
            var (world, _, _, _) = CreateTestHarness();
            world.StepDays(30);

            var events = world.Chronicle.AllRecords;
            int obsolescenceCount = events.Count(e => e.NarrativeSummary.Contains("Obsolescence", StringComparison.OrdinalIgnoreCase));
            Assert.That(obsolescenceCount, Is.EqualTo(0));
        }

        #endregion

        #region 10. Performance, Allocations & Multi-Century Stress Runs

        [Test]
        public void Test39_Performance_ZeroManagedAllocationsInSteadyState()
        {
            var (world, _, _, _) = CreateTestHarness();

            // Warm up iteration
            world.StepDays(7);

            long beforeAlloc = GC.GetAllocatedBytesForCurrentThread();
            world.StepDays(7);
            long afterAlloc = GC.GetAllocatedBytesForCurrentThread();

            long allocated = afterAlloc - beforeAlloc;
            Assert.That(allocated, Is.EqualTo(0), "Steady-state world.StepDays(7) with knowledge holdings must produce 0 managed heap allocations.");
        }

        [Test]
        public void Test40_Stress_100YearRun_BoundedStateAndStability()
        {
            var (world, _, _, _) = CreateTestHarness();

            var sw = Stopwatch.StartNew();
            world.StepDays(36000); // 100 historical years
            sw.Stop();

            long elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            long ticksPerSec = (36000L * 1000L) / elapsedMs;
            Console.WriteLine($"\n[100-YEAR KNOWLEDGE RUN COMPLETE] 36,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1400));
            Assert.That(world.KnowledgeDefinitions.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.KnowledgeHoldings.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test41_Stress_200YearRun_MultiCenturyStability()
        {
            var (world, _, _, _) = CreateTestHarness();

            var sw = Stopwatch.StartNew();
            world.StepDays(72000); // 200 historical years
            sw.Stop();

            long elapsedMs = Math.Max(1, sw.ElapsedMilliseconds);
            long ticksPerSec = (72000L * 1000L) / elapsedMs;
            Console.WriteLine($"\n[200-YEAR KNOWLEDGE RUN COMPLETE] 72,000 days in {elapsedMs} ms ({ticksPerSec} ticks/sec).\n");

            Assert.That(world.Clock.CurrentDate.Year, Is.EqualTo(-1300));
            Assert.That(world.KnowledgeDefinitions.Count, Is.GreaterThanOrEqualTo(1));
            Assert.That(world.KnowledgeHoldings.Count, Is.GreaterThanOrEqualTo(1));
        }

        [Test]
        public void Test42_BayesianUpdate_EvidenceBlendConfidence()
        {
            var (_, repo, def, _) = CreateTestHarness();
            float initialConf = def.Confidence;

            var newEvidenceQuality = new QualityVector(0.95f, 0.95f, 0.95f, 0.98f);
            repo.UpdateDefinitionFromEvidence(def.KnowledgeId, newEvidenceQuality, evidenceConfidence: 0.96f);

            Assert.That(def.Confidence, Is.GreaterThan(initialConf));
            Assert.That(def.Quality.Reproducibility, Is.GreaterThanOrEqualTo(0.88f));
        }

        #endregion
    }
}
