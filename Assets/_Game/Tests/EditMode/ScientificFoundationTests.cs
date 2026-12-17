using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science;
using Game.Science.Engines;
using Game.Science.Events;
using Game.Science.Serialization;
using Game.Science.SimLOD;
using Game.Simulation.Chronicle;
using Game.Simulation.Engines;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Tests.EditMode
{
    [TestFixture]
    public sealed class ScientificFoundationTests
    {
        private IndividualAgentState CreateSpecialist(
            uint id,
            string name,
            SkillTier skill = SkillTier.TierIV_SeniorSpecialist,
            ProfessionCategory profession = ProfessionCategory.SpecialistDiplomatScholar)
        {
            return new IndividualAgentState(
                id,
                1,
                1,
                1,
                name,
                AgeBracket.Adult,
                profession,
                skill,
                initialWealth: 100f);
        }

        private IndividualAgentState CreateSpecialist(
            uint id,
            string name,
            ProfessionCategory profession,
            SkillTier skill)
        {
            return new IndividualAgentState(
                id,
                1,
                1,
                1,
                name,
                AgeBracket.Adult,
                profession,
                skill,
                initialWealth: 100f);
        }

        private ResearchInstitution CreateInstitution(
            uint id,
            string name = "Royal Metallurgical Foundry",
            ResearchInstitutionCategory category = ResearchInstitutionCategory.Laboratory,
            float apparatusTier = 0.75f,
            int scrollCount = 25,
            ushort researcherCapacity = 5,
            ushort apprenticeCapacity = 10,
            float monthlyBudget = 30f)
        {
            return new ResearchInstitution(
                id,
                1,
                1,
                name,
                category,
                apparatusTier,
                scrollCount,
                researcherCapacity,
                apprenticeCapacity,
                monthlyBudget);
        }

        #region 1. Functional Tests: Observations & Hypotheses

        [Test]
        public void Test01_ObservationCreation_WithAgentSkillsAndContext_ComputesQualityCorrectly()
        {
            var obsEngine = new ObservationEngine();
            var scholar = CreateSpecialist(101, "Imhotep", ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierV_MasterExpert);
            var date = new HistoricalDate(-1350, 4, 15);

            var obs = obsEngine.RecordObservation(
                scholar,
                ScientificDomain.Metallurgy,
                1,
                1,
                date,
                "Malachite.CrucibleReduction",
                measuredValue: 1085f,
                expectedValue: 1080f,
                apparatusTier: 0.80f,
                environmentalContext: 0.60f,
                documentationQuality: 0.85f,
                provenance: "KilnTrial#1");

            Assert.That(obs.ObservationId, Is.EqualTo(1u));
            Assert.That(obs.ObserverAgentId, Is.EqualTo(101u));
            Assert.That(obs.Domain, Is.EqualTo(ScientificDomain.Metallurgy));
            Assert.That(obs.ObservationQuality, Is.GreaterThan(0.70f));
            Assert.That(obs.ReplicationCount, Is.EqualTo((ushort)1));
        }

        [Test]
        public void Test02_ObservationReplication_IncrementsCountAndImprovesQuality()
        {
            var obsEngine = new ObservationEngine();
            var scholarA = CreateSpecialist(101, "Scholar A", SkillTier.TierIII_Craftsman);
            var scholarB = CreateSpecialist(102, "Scholar B", SkillTier.TierIV_SeniorSpecialist);
            var rng = new DeterministicRandom(RandomStreamId.Science, 42UL);

            var obs = obsEngine.RecordObservation(
                scholarA,
                ScientificDomain.CeramicsAndRefractories,
                1,
                1,
                new HistoricalDate(-1300, 1, 1),
                "RefractoryClay.HighAluminaShrinkage",
                12.5f,
                12.0f,
                apparatusTier: 0.60f);

            float initialQuality = obs.ObservationQuality;
            bool replicated = false;
            for (int attempt = 0; attempt < 3 && !replicated; attempt++)
            {
                replicated = obsEngine.ReplicateObservation(obs, scholarB, 0.75f, rng);
            }

            Assert.That(replicated, Is.True);
            Assert.That(obs.ReplicationCount, Is.EqualTo((ushort)2));
            Assert.That(obs.ObservationQuality, Is.GreaterThanOrEqualTo(initialQuality));
        }

        [Test]
        public void Test03_HypothesisFormulation_FromObservations_ComputesConfidence()
        {
            var obsEngine = new ObservationEngine();
            var hypEngine = new HypothesisEngine();
            var scholar = CreateSpecialist(101, "Aristotle", SkillTier.TierIV_SeniorSpecialist);

            var obs1 = obsEngine.RecordObservation(scholar, ScientificDomain.MechanicsAndKinetics, 1, 1, new HistoricalDate(-350, 1, 1), "Lever.TorqueBalance", 10f, 10f, 0.7f);
            var obs2 = obsEngine.RecordObservation(scholar, ScientificDomain.MechanicsAndKinetics, 1, 1, new HistoricalDate(-350, 1, 5), "Lever.DisplacementRatio", 2f, 2f, 0.8f);

            var hyp = hypEngine.FormulateHypothesis(
                scholar,
                new[] { obs1, obs2 },
                ScientificDomain.MechanicsAndKinetics,
                "Lever.LawOfTheLever",
                "Effort multiplied by effort arm equals resistance multiplied by resistance arm",
                new HistoricalDate(-350, 1, 10),
                "CompoundPulleyCrane");

            Assert.That(hyp.HypothesisId, Is.EqualTo(1u));
            Assert.That(hyp.Domain, Is.EqualTo(ScientificDomain.MechanicsAndKinetics));
            Assert.That(hyp.Confidence, Is.InRange(0.40f, 0.75f));
            Assert.That(hyp.Status, Is.EqualTo(HypothesisStatus.Proposed));
            Assert.That(hyp.OriginatingObservationIds.Count, Is.EqualTo(2));
        }

        [Test]
        public void Test04_HypothesisEvaluation_SupportingObservation_IncreasesConfidence()
        {
            var obsEngine = new ObservationEngine();
            var hypEngine = new HypothesisEngine();
            var scholar = CreateSpecialist(101, "Archimedes", SkillTier.TierV_MasterExpert);

            var obs1 = obsEngine.RecordObservation(scholar, ScientificDomain.HydraulicsAndPneumatics, 1, 1, new HistoricalDate(-250, 1, 1), "Buoyancy.DisplacedVolume", 1.0f, 1.0f, 0.9f);
            var hyp = hypEngine.FormulateHypothesis(scholar, new[] { obs1 }, ScientificDomain.HydraulicsAndPneumatics, "Hydrostatics.DisplacementLaw", "Crown displacement matches gold density", new HistoricalDate(-250, 1, 2));

            hyp.SetStatus(HypothesisStatus.UnderTesting);
            float startConf = hyp.Confidence;

            var supportiveObs = obsEngine.RecordObservation(scholar, ScientificDomain.HydraulicsAndPneumatics, 1, 1, new HistoricalDate(-250, 1, 3), "Buoyancy.SilverDeviation", 1.05f, 1.00f, 0.85f);
            hypEngine.EvaluateEvidence(hyp, supportiveObs, toleranceThreshold: 0.10f);

            Assert.That(hyp.Confidence, Is.GreaterThan(startConf));
            Assert.That(hyp.SupportingObservationIds.Contains(supportiveObs.ObservationId), Is.True);
        }

        [Test]
        public void Test05_HypothesisEvaluation_ContradictoryObservation_RefutesHypothesis()
        {
            var obsEngine = new ObservationEngine();
            var hypEngine = new HypothesisEngine();
            var scholar = CreateSpecialist(101, "Alchemist", SkillTier.TierII_Journeyman);

            var obs1 = obsEngine.RecordObservation(scholar, ScientificDomain.Metallurgy, 1, 1, new HistoricalDate(-1200, 1, 1), "LeadTransmutation.ColorShift", 1.0f, 1.0f, 0.3f);
            var hyp = hypEngine.FormulateHypothesis(scholar, new[] { obs1 }, ScientificDomain.Metallurgy, "Transmutation.SulfurMercury", "Roasting lead with sulfur creates silver", new HistoricalDate(-1200, 1, 2));

            hyp.SetStatus(HypothesisStatus.UnderTesting);

            // Three heavily contradictory observations (e.g. cupellation leaves zero silver residue)
            for (int i = 0; i < 3; i++)
            {
                var contraObs = obsEngine.RecordObservation(scholar, ScientificDomain.Metallurgy, 1, 1, new HistoricalDate(-1200, 1, (byte)(3 + i)), "Transmutation.AssayCheck", 0.0f, 1.0f, 0.90f);
                hypEngine.EvaluateEvidence(hyp, contraObs, toleranceThreshold: 0.10f);
            }

            Assert.That(hyp.Confidence, Is.LessThan(0.20f));
            Assert.That(hyp.Status, Is.EqualTo(HypothesisStatus.Refuted));
        }

        #endregion

        #region 2. Functional Tests: Experiments & Outcomes

        [Test]
        public void Test06_ExperimentLifecycle_ProposedToCompleted_AdvancesCorrectly()
        {
            var expEngine = new ExperimentEngine();
            var obsEngine = new ObservationEngine();
            var scholar = CreateSpecialist(201, "Master Heron", SkillTier.TierIV_SeniorSpecialist);
            var inst = CreateInstitution(1, "Alexandria Musaeum");
            var hyp = new ScientificHypothesis(1, new uint[] { 1 }, 201, "Pneumatics.SteamExpansion", "Steam pressure expands forcefully", ScientificDomain.HydraulicsAndPneumatics, new HistoricalDate(50, 1, 1));
            var rng = new DeterministicRandom(RandomStreamId.Science, 777UL);

            var exp = expEngine.ProposeExperiment(
                scholar,
                null,
                inst,
                hyp,
                ScientificDomain.HydraulicsAndPneumatics,
                "Aeolipile.RotationalThrust",
                new HistoricalDate(50, 1, 1),
                durationDays: 10,
                fundingSilver: 25f);

            Assert.That(exp.Lifecycle, Is.EqualTo(ExperimentLifecycle.Prepared));

            var observations = new List<ScientificObservation>();
            for (int d = 0; d < 10; d++)
            {
                expEngine.StepExperiment(exp, inst, scholar, hyp, obsEngine, new HistoricalDate(50, 1, (byte)(1 + d)), rng, observations);
            }

            Assert.That(exp.Lifecycle, Is.EqualTo(ExperimentLifecycle.Completed));
            Assert.That(exp.Outcome, Is.Not.EqualTo(ExperimentOutcome.None));
            Assert.That(observations.Count, Is.GreaterThan(0));
        }

        [Test]
        public void Test07_ExperimentOutcome_Success_YieldsHighKnowledgeAndAccuracy()
        {
            var expEngine = new ExperimentEngine();
            var obsEngine = new ObservationEngine();
            var master = CreateSpecialist(201, "Senior Metallurgist", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Royal High-Temperature Foundry", apparatusTier: 0.95f);
            var hyp = new ScientificHypothesis(1, new uint[] { 1 }, 201, "TinBronze.TenPercentEutectic", "Adding 10% tin lowers melt temp to 950C", ScientificDomain.Metallurgy, new HistoricalDate(-1500, 1, 1), initialConfidence: 0.85f);
            var rng = new DeterministicRandom(RandomStreamId.Science, 2UL);

            var exp = expEngine.ProposeExperiment(master, null, inst, hyp, ScientificDomain.Metallurgy, "CrucibleMeltTrial", new HistoricalDate(-1500, 1, 1), durationDays: 4, fundingSilver: 50f, expectedValue: 950f);

            var observations = new List<ScientificObservation>();
            for (int d = 0; d < 4; d++)
            {
                expEngine.StepExperiment(exp, inst, master, hyp, obsEngine, new HistoricalDate(-1500, 1, (byte)(1 + d)), rng, observations);
            }

            Assert.That(exp.Outcome, Is.EqualTo(ExperimentOutcome.Success));
            Assert.That(exp.ActualObservationValue, Is.InRange(900f, 1050f));
            Assert.That(exp.ResultingKnowledgeDelta, Is.GreaterThan(0.25f));
        }

        [Test]
        public void Test08_ExperimentOutcome_Failure_YieldsNegativeBoundaryKnowledge_ScalesWithInvestigator()
        {
            var expEngine = new ExperimentEngine();
            var obsEngine = new ObservationEngine();
            var master = CreateSpecialist(201, "Master Scholar", SkillTier.TierV_MasterExpert);
            var novice = CreateSpecialist(202, "Novice Scribe", SkillTier.TierI_Apprentice);
            var inst = CreateInstitution(1, "Trial Laboratory", apparatusTier: 0.40f);
            var hyp = new ScientificHypothesis(1, new uint[] { 1 }, 201, "ExtremeFluxRatio", "Adding 60% limestone accelerates smelting", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1), initialConfidence: 0.30f);

            // Seed guaranteed to trigger failure roll
            var rngMaster = new DeterministicRandom(RandomStreamId.Science, 555UL);
            var rngNovice = new DeterministicRandom(RandomStreamId.Science, 555UL);

            var expMaster = expEngine.ProposeExperiment(master, null, inst, hyp, ScientificDomain.Metallurgy, "HeavyFluxTrial", new HistoricalDate(-1400, 1, 1), durationDays: 2, fundingSilver: 5f);
            var expNovice = expEngine.ProposeExperiment(novice, null, inst, hyp, ScientificDomain.Metallurgy, "HeavyFluxTrial", new HistoricalDate(-1400, 1, 1), durationDays: 2, fundingSilver: 5f);

            for (int d = 0; d < 2; d++)
            {
                expEngine.StepExperiment(expMaster, inst, master, hyp, obsEngine, new HistoricalDate(-1400, 1, (byte)(1 + d)), rngMaster, null);
                expEngine.StepExperiment(expNovice, inst, novice, hyp, obsEngine, new HistoricalDate(-1400, 1, (byte)(1 + d)), rngNovice, null);
            }

            Assert.That(expMaster.Outcome, Is.EqualTo(ExperimentOutcome.Failure));
            Assert.That(expNovice.Outcome, Is.EqualTo(ExperimentOutcome.Failure));

            // Crucial architectural rule: Failure knowledge delta is greater for master than novice!
            Assert.That(expMaster.ResultingKnowledgeDelta, Is.GreaterThan(expNovice.ResultingKnowledgeDelta));
            Assert.That(expMaster.ResultingKnowledgeDelta, Is.GreaterThan(0.01f));
        }

        [Test]
        public void Test09_ExperimentOutcome_UnexpectedResult_YieldsSerendipitousObservation()
        {
            var expEngine = new ExperimentEngine();
            var obsEngine = new ObservationEngine();
            var scholar = CreateSpecialist(201, "Potter Alchemist", SkillTier.TierIII_Craftsman);
            var inst = CreateInstitution(1, "Glaze Kiln", apparatusTier: 0.50f);
            var hyp = new ScientificHypothesis(1, new uint[] { 1 }, 201, "AshGlazeMixture", "Testing oak ash on stoneware", ScientificDomain.CeramicsAndRefractories, new HistoricalDate(-1100, 1, 1), initialConfidence: 0.50f);

            // Seed that triggers unexpected result roll (> 0.96)
            var rng = new DeterministicRandom(RandomStreamId.Science, 15UL);

            var exp = expEngine.ProposeExperiment(scholar, null, inst, hyp, ScientificDomain.CeramicsAndRefractories, "VitreousTrial", new HistoricalDate(-1100, 1, 1), durationDays: 2, fundingSilver: 20f);

            var observations = new List<ScientificObservation>();
            for (int d = 0; d < 2; d++)
            {
                expEngine.StepExperiment(exp, inst, scholar, hyp, obsEngine, new HistoricalDate(-1100, 1, (byte)(1 + d)), rng, observations);
            }

            Assert.That(exp.Outcome, Is.EqualTo(ExperimentOutcome.UnexpectedResult));
            Assert.That(exp.ActualObservationValue, Is.GreaterThan(exp.ExpectedObservationValue * 1.5f));
            Assert.That(observations.Count, Is.EqualTo(1));
        }

        #endregion

        #region 3. Functional Tests: Scientific Knowledge & Quality

        [Test]
        public void Test10_KnowledgeSynthesis_FromSupportedHypothesis_InitializesQualityVector()
        {
            var obsEngine = new ObservationEngine();
            var hypEngine = new HypothesisEngine();
            var knowEngine = new KnowledgeEngine();
            var scholar = CreateSpecialist(301, "Archytas", SkillTier.TierV_MasterExpert);

            var obs = obsEngine.RecordObservation(scholar, ScientificDomain.MechanicsAndKinetics, 1, 1, new HistoricalDate(-400, 1, 1), "Screw.PitchTorque", 5.0f, 5.0f, 0.85f);
            var hyp = hypEngine.FormulateHypothesis(scholar, new[] { obs }, ScientificDomain.MechanicsAndKinetics, "Screw.ArchimedeanThread", "Thread pitch converts rotational force into linear thrust", new HistoricalDate(-400, 1, 2));

            // Strengthen hypothesis
            hyp.AddSupportingObservation(obs.ObservationId, 0.25f);
            hyp.AddSupportingObservation(obs.ObservationId, 0.25f);

            var knowledge = knowEngine.SynthesizeKnowledge(
                hyp,
                new[] { obs },
                scholar.AgentId,
                1,
                new HistoricalDate(-400, 2, 1),
                initialCodificationLevel: 0.60f);

            Assert.That(knowledge.KnowledgeId, Is.EqualTo(1u));
            Assert.That(knowledge.Domain, Is.EqualTo(ScientificDomain.MechanicsAndKinetics));
            Assert.That(knowledge.Tier, Is.EqualTo(EpistemologicalTier.ScientificKnowledge));
            Assert.That(knowledge.Quality.Completeness, Is.GreaterThan(0.60f));
            Assert.That(knowledge.Quality.Accuracy, Is.GreaterThan(0.60f));
            Assert.That(knowledge.Quality.Specificity, Is.GreaterThan(0.60f));
            Assert.That(knowledge.Accessibility, Is.EqualTo(KnowledgeAccessibility.Accessible));
        }

        [Test]
        public void Test11_KnowledgeReplication_IndependentReplication_UpdatesBayesianQualityAndVerification()
        {
            var knowEngine = new KnowledgeEngine();
            var quality = new QualityVector(0.50f, 0.50f, 0.50f, 0.50f);
            var knowledge = new ScientificKnowledge(1, ScientificDomain.Metallurgy, "BronzeSmelting", new uint[] { 1 }, new uint[] { 1 }, quality, 101, 1, new HistoricalDate(-1500, 1, 1));

            Assert.That(knowledge.VerificationState, Is.EqualTo(VerificationState.Unverified));
            float initialComposite = knowledge.Quality.ComputeCompositeIndex(knowledge.TotalReplications);

            // Three independent replications
            for (int i = 0; i < 3; i++)
            {
                var evidence = new QualityVector(0.85f, 0.90f, 0.80f, 0.88f);
                knowEngine.IncorporateReplicationEvidence(knowledge, evidence, isIndependentInstitution: true);
            }

            Assert.That(knowledge.TotalReplications, Is.EqualTo(3));
            Assert.That(knowledge.VerificationState, Is.EqualTo(VerificationState.PeerVerified));
            Assert.That(knowledge.Quality.ComputeCompositeIndex(knowledge.TotalReplications), Is.GreaterThan(initialComposite));
        }

        [Test]
        public void Test12_KnowledgeDecay_UnpracticedTacitTraditions_DecayOverTime()
        {
            var knowEngine = new KnowledgeEngine();
            var quality = new QualityVector(0.80f, 0.80f, 0.80f, 0.80f);
            // Oral, unwritten tradition (Codification = 0.0) with zero practice (Frequency = 0.0)
            var oralKnowledge = new ScientificKnowledge(1, ScientificDomain.MedicineAndPharmacology, "HerbalFeverBark", new uint[] { 1 }, new uint[] { 1 }, quality, 101, 1, new HistoricalDate(-1000, 1, 1), codificationLevel: 0.0f)
            {
                ActivePracticeFrequency = 0.0f
            };

            float startComposite = oralKnowledge.Quality.ComputeCompositeIndex(oralKnowledge.TotalReplications);

            // 10 years of neglect
            for (int y = 0; y < 10; y++)
            {
                knowEngine.ExecuteAnnualDecay(new[] { oralKnowledge }, baseDecayRate: 0.08f);
            }

            float finalComposite = oralKnowledge.Quality.ComputeCompositeIndex(oralKnowledge.TotalReplications);
            Assert.That(finalComposite, Is.LessThan(startComposite));
        }

        [Test]
        public void Test13_KnowledgeAccessibility_LostLocally_CanBeRediscoveredInScriptorium()
        {
            var knowEngine = new KnowledgeEngine();
            var inst = CreateInstitution(1, "Temple of Thoth Scriptorium", scrollCount: 30);
            var knowledge = new ScientificKnowledge(1, ScientificDomain.NavigationAndAstronomy, "PrecessionOfEquinoxes", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 101, 1, new HistoricalDate(-1200, 1, 1));

            knowledge.SetAccessibility(KnowledgeAccessibility.LostLocally);
            Assert.That(knowledge.Accessibility, Is.EqualTo(KnowledgeAccessibility.LostLocally));

            bool rediscovered = knowEngine.TryRediscoverKnowledge(knowledge, inst, scholarAcumen: 0.85f);
            Assert.That(rediscovered, Is.True);
            Assert.That(knowledge.Accessibility, Is.EqualTo(KnowledgeAccessibility.Accessible));
        }

        #endregion

        #region 4. Functional Tests: Techniques, Prototypes & Validation

        [Test]
        public void Test14_TechniqueDerivation_EnforcesSkillAndApparatusPrerequisites()
        {
            var techEngine = new TechniqueEngine();
            var knowledge = new ScientificKnowledge(1, ScientificDomain.Metallurgy, "ArsenicAlloyReduction", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 101, 1, new HistoricalDate(-1600, 1, 1));

            var technique = techEngine.DeriveTechnique(
                knowledge,
                "ArsenicalBronzeSmelting",
                "Smelt copper carbonate with 4% stibnite/arsenic sulfide",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierIII_Craftsman,
                requiredApparatusTier: 0.60f,
                documentedDate: new HistoricalDate(-1600, 2, 1));

            Assert.That(technique.TechniqueId, Is.EqualTo(1u));
            Assert.That(knowledge.Tier, Is.EqualTo(EpistemologicalTier.Technique));

            var apprentice = CreateSpecialist(1, "Apprentice", ProfessionCategory.CraftMetallurgist, SkillTier.TierI_Apprentice);
            var master = CreateSpecialist(2, "Master Smith", ProfessionCategory.CraftMetallurgist, SkillTier.TierIV_SeniorSpecialist);
            var scribe = CreateSpecialist(3, "Scribe", ProfessionCategory.SpecialistScribeAdministrator, SkillTier.TierV_MasterExpert);

            Assert.That(techEngine.CanAgentExecuteTechnique(technique, apprentice, 0.70f), Is.False, "Apprentice lacks required skill tier III");
            Assert.That(techEngine.CanAgentExecuteTechnique(technique, scribe, 0.70f), Is.False, "Scribe lacks required metallurgical profession");
            Assert.That(techEngine.CanAgentExecuteTechnique(technique, master, 0.50f), Is.False, "Lacks required apparatus tier 0.60");
            Assert.That(techEngine.CanAgentExecuteTechnique(technique, master, 0.70f), Is.True, "Master smith with adequate apparatus can execute");
        }

        [Test]
        public void Test15_TechniqueExecution_MasterArtisanPractices_ImprovesReproducibility()
        {
            var techEngine = new TechniqueEngine();
            var knowledge = new ScientificKnowledge(1, ScientificDomain.CeramicsAndRefractories, "CoreFormedGlass", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 101, 1, new HistoricalDate(-1400, 1, 1));
            var technique = techEngine.DeriveTechnique(knowledge, "CoreGlassWinding", "Wind molten soda-lime glass around sand core", ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 0.5f, new HistoricalDate(-1400, 2, 1));

            var master = CreateSpecialist(10, "Khaemwaset", ProfessionCategory.CraftMetallurgist, SkillTier.TierIV_SeniorSpecialist);
            float startRep = technique.Reproducibility;

            for (int i = 0; i < 5; i++)
            {
                techEngine.PracticeTechnique(technique, master, 0.75f);
            }

            Assert.That(technique.Reproducibility, Is.GreaterThan(startRep));
            Assert.That(technique.Status, Is.AtLeast(TechniqueStatus.Documented));
        }

        [Test]
        public void Test16_PrototypeFabrication_AndTesting_RecordsDefectsAndValidationState()
        {
            var techEngine = new TechniqueEngine();
            var protoEngine = new PrototypeEngine();
            var rng = new DeterministicRandom(RandomStreamId.Science, 12345UL);

            var knowledge = new ScientificKnowledge(1, ScientificDomain.Metallurgy, "QuenchedSteel", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 101, 1, new HistoricalDate(-1000, 1, 1));
            var technique = techEngine.DeriveTechnique(knowledge, "OilQuenchBlade", "Rapid cooling in olive oil", ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 0.6f, new HistoricalDate(-1000, 2, 1));
            var master = CreateSpecialist(1, "Tubal-Cain", ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert);

            var prototype = protoEngine.FabricatePrototype(
                technique,
                new[] { master },
                null,
                "QuenchedIronChisel#1",
                new HistoricalDate(-1000, 2, 15),
                new[] { "WroughtIron", "OliveOil" });

            Assert.That(prototype.PrototypeId, Is.EqualTo(1u));
            Assert.That(prototype.ValidationState, Is.EqualTo(PrototypeValidationState.Unvalidated));

            // Conduct 5 test cycles
            for (int t = 0; t < 5; t++)
            {
                protoEngine.TestPrototype(prototype, technique, testingRigor: 0.30f, rng);
            }

            Assert.That(prototype.IterationCount, Is.GreaterThanOrEqualTo((ushort)5));
            Assert.That(prototype.ValidationState, Is.Not.EqualTo(PrototypeValidationState.Unvalidated));
        }

        [Test]
        public void Test17_ValidationTesting_IndependentReplications_FullyValidatesTechnique()
        {
            var techEngine = new TechniqueEngine();
            var protoEngine = new PrototypeEngine();
            var valEngine = new ValidationEngine();
            var rng = new DeterministicRandom(RandomStreamId.Science, 8888UL);

            var knowledge = new ScientificKnowledge(1, ScientificDomain.ArchitectureAndStatics, "KeystoneArch", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 101, 1, new HistoricalDate(-300, 1, 1));
            var technique = techEngine.DeriveTechnique(knowledge, "VoussoirCutting", "Cut tapered stones for barrel vault", ProfessionCategory.CraftMason, SkillTier.TierIII_Craftsman, 0.5f, new HistoricalDate(-300, 2, 1));
            var master = CreateSpecialist(1, "Vitruvius", ProfessionCategory.CraftMason, SkillTier.TierV_MasterExpert);

            var prototype = protoEngine.FabricatePrototype(technique, new[] { master }, null, "VaultArchMockup", new HistoricalDate(-300, 3, 1));
            prototype.RecordTest(0.85f, hadDefect: false);
            prototype.RecordTest(0.90f, hadDefect: false);

            var validation = valEngine.InitiateValidation(prototype, technique, new HistoricalDate(-300, 4, 1));

            // Three independent engineers test in separate cities
            for (uint city = 1; city <= 3; city++)
            {
                var foreignEngineer = CreateSpecialist(100 + city, $"Engineer{city}", ProfessionCategory.CraftMason, SkillTier.TierIV_SeniorSpecialist);
                var foreignInst = CreateInstitution(city, $"Guildhall{city}", apparatusTier: 0.80f);

                valEngine.ConductValidationTest(validation, prototype, technique, knowledge, foreignEngineer, foreignInst, rng);
            }

            Assert.That(validation.IndependentReplications, Is.EqualTo((ushort)3));
            Assert.That(validation.IsFullyValidated, Is.True);
            Assert.That(knowledge.Tier, Is.EqualTo(EpistemologicalTier.ValidatedProcess));
        }

        #endregion

        #region 5. Functional Tests: Institutions & Knowledge Transfer

        [Test]
        public void Test18_ResearchInstitution_ApparatusDegradationAndRepair()
        {
            var inst = CreateInstitution(1, "Thebes High Foundry", apparatusTier: 0.85f);
            Assert.That(inst.ApparatusTier, Is.EqualTo(0.85f));

            inst.DegradeApparatus(0.15f);
            Assert.That(inst.ApparatusTier, Is.EqualTo(0.70f).Within(0.001f));

            inst.RepairApparatus(0.10f);
            Assert.That(inst.ApparatusTier, Is.EqualTo(0.80f).Within(0.001f));
        }

        [Test]
        public void Test19_ResearchInstitution_ResearcherAndApprenticeCapacityEnforced()
        {
            var inst = CreateInstitution(1, "Athens Academy", researcherCapacity: 2, apprenticeCapacity: 3);

            Assert.That(inst.AssignResearcher(101), Is.True);
            Assert.That(inst.AssignResearcher(102), Is.True);
            Assert.That(inst.AssignResearcher(103), Is.False, "Exceeds capacity of 2");

            Assert.That(inst.EnrollApprentice(201), Is.True);
            Assert.That(inst.EnrollApprentice(202), Is.True);
            Assert.That(inst.EnrollApprentice(203), Is.True);
            Assert.That(inst.EnrollApprentice(204), Is.False, "Exceeds capacity of 3");

            Assert.That(inst.RemoveResearcher(101), Is.True);
            Assert.That(inst.AssignResearcher(103), Is.True, "Can assign after removal");
        }

        [Test]
        public void Test20_KnowledgeTransfer_PersonToPerson_MentorshipApprenticeshipAdvancesTraining()
        {
            var transfer = new KnowledgeTransferEngine();
            var techEngine = new TechniqueEngine();

            var master = CreateSpecialist(1, "Master Goldsmith", SkillTier.TierV_MasterExpert);
            var apprentice = CreateSpecialist(2, "Apprentice Goldsmith", SkillTier.TierI_Apprentice);
            var knowledge = new ScientificKnowledge(1, ScientificDomain.Metallurgy, "GranulationWelding", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 1, 1, new HistoricalDate(-1200, 1, 1));
            var technique = techEngine.DeriveTechnique(knowledge, "GoldGranulation", "Micro-soldering with copper salts", ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 0.6f, new HistoricalDate(-1200, 2, 1));

            float startEd = apprentice.EducationProgress;
            bool transferred = transfer.TransferPersonToPerson(master, apprentice, technique, out float fidelity);

            Assert.That(transferred, Is.True);
            Assert.That(fidelity, Is.GreaterThan(0.60f));
            Assert.That(apprentice.EducationProgress, Is.GreaterThan(startEd));
        }

        [Test]
        public void Test21_KnowledgeTransfer_PersonToInstitution_ScriptoriumArchivingPreservesCodification()
        {
            var transfer = new KnowledgeTransferEngine();
            var scholar = CreateSpecialist(1, "Eratosthenes", SkillTier.TierV_MasterExpert);
            var inst = CreateInstitution(1, "Library of Alexandria", scrollCount: 100);
            var knowledge = new ScientificKnowledge(1, ScientificDomain.NavigationAndAstronomy, "EarthCircumferenceMeasurement", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 1, 1, new HistoricalDate(-240, 1, 1), codificationLevel: 0.20f);

            bool archived = transfer.TransferPersonToInstitution(scholar, inst, knowledge);

            Assert.That(archived, Is.True);
            Assert.That(inst.StoredKnowledgeIds.Contains(knowledge.KnowledgeId), Is.True);
            Assert.That(knowledge.CodificationLevel, Is.GreaterThan(0.30f));
            Assert.That(inst.ArchiveScrollCount, Is.EqualTo(101));
        }

        [Test]
        public void Test22_KnowledgeTransfer_InstitutionToPerson_ScholarReadsArchivedTreatises()
        {
            var transfer = new KnowledgeTransferEngine();
            var inst = CreateInstitution(1, "Pergamon Library", scrollCount: 50);
            var knowledge = new ScientificKnowledge(1, ScientificDomain.MedicineAndPharmacology, "AnatomyArterialPulse", new uint[] { 1 }, new uint[] { 1 }, QualityVector.Baseline, 1, 1, new HistoricalDate(160, 1, 1));
            inst.StoreKnowledge(knowledge.KnowledgeId);

            var visitingScholar = CreateSpecialist(2, "Galen", ProfessionCategory.SpecialistPhysicianHealer, SkillTier.TierIV_SeniorSpecialist);
            float startEd = visitingScholar.EducationProgress;

            bool studied = transfer.TransferInstitutionToPerson(inst, visitingScholar, knowledge, out float learningFidelity);

            Assert.That(studied, Is.True);
            Assert.That(learningFidelity, Is.GreaterThan(0.60f));
            Assert.That(visitingScholar.EducationProgress, Is.GreaterThan(startEd));
        }

        #endregion

        #region 6. Determinism & Save/Load Tests

        [Test]
        public void Test23_Determinism_IdenticalSeeds_ProduceBitwiseIdenticalScientificHistory()
        {
            var world1 = new SimulationWorld(9999UL, new HistoricalDate(-1400, 1, 1));
            var world2 = new SimulationWorld(9999UL, new HistoricalDate(-1400, 1, 1));

            var scholar1 = CreateSpecialist(101, "Amenhotep", ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierIV_SeniorSpecialist);
            var scholar2 = CreateSpecialist(101, "Amenhotep", ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierIV_SeniorSpecialist);
            world1.AddIndividualAgent(scholar1);
            world2.AddIndividualAgent(scholar2);

            var inst1 = CreateInstitution(1, "Thebes Foundry");
            var inst2 = CreateInstitution(1, "Thebes Foundry");
            world1.AddResearchInstitution(inst1);
            world2.AddResearchInstitution(inst2);

            var hyp1 = new ScientificHypothesis(1, new uint[] { 1 }, 101, "CopperReduction", "Carbon reduces malachite", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1));
            var hyp2 = new ScientificHypothesis(1, new uint[] { 1 }, 101, "CopperReduction", "Carbon reduces malachite", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1));
            world1.AddHypothesis(hyp1);
            world2.AddHypothesis(hyp2);

            var exp1 = world1.Science.Experiments.ProposeExperiment(scholar1, null, inst1, hyp1, ScientificDomain.Metallurgy, "CrucibleSmelt", new HistoricalDate(-1400, 1, 1), durationDays: 14);
            var exp2 = world2.Science.Experiments.ProposeExperiment(scholar2, null, inst2, hyp2, ScientificDomain.Metallurgy, "CrucibleSmelt", new HistoricalDate(-1400, 1, 1), durationDays: 14);
            world1.AddExperiment(exp1);
            world2.AddExperiment(exp2);

            world1.StepDays(28);
            world2.StepDays(28);

            Assert.That(world1.Experiments[0].Lifecycle, Is.EqualTo(world2.Experiments[0].Lifecycle));
            Assert.That(world1.Experiments[0].Outcome, Is.EqualTo(world2.Experiments[0].Outcome));
            Assert.That(world1.Experiments[0].ActualObservationValue, Is.EqualTo(world2.Experiments[0].ActualObservationValue));
            Assert.That(world1.Experiments[0].ResultingKnowledgeDelta, Is.EqualTo(world2.Experiments[0].ResultingKnowledgeDelta));
            Assert.That(world1.Observations.Count, Is.EqualTo(world2.Observations.Count));
            Assert.That(world1.Observations[0].ObservationQuality, Is.EqualTo(world2.Observations[0].ObservationQuality));
        }

        [Test]
        public void Test24_Determinism_DivergentSeeds_ProduceDivergentOutcomes()
        {
            var world1 = new SimulationWorld(1111UL, new HistoricalDate(-1400, 1, 1));
            var world2 = new SimulationWorld(9999UL, new HistoricalDate(-1400, 1, 1));

            var scholar1 = CreateSpecialist(101, "Amenhotep", ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierIV_SeniorSpecialist);
            var scholar2 = CreateSpecialist(101, "Amenhotep", ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierIV_SeniorSpecialist);
            world1.AddIndividualAgent(scholar1);
            world2.AddIndividualAgent(scholar2);

            var inst1 = CreateInstitution(1, "Foundry");
            var inst2 = CreateInstitution(1, "Foundry");
            world1.AddResearchInstitution(inst1);
            world2.AddResearchInstitution(inst2);

            var hyp1 = new ScientificHypothesis(1, new uint[] { 1 }, 101, "CopperReduction", "Carbon reduces malachite", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1));
            var hyp2 = new ScientificHypothesis(1, new uint[] { 1 }, 101, "CopperReduction", "Carbon reduces malachite", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1));
            world1.AddHypothesis(hyp1);
            world2.AddHypothesis(hyp2);

            var exp1 = world1.Science.Experiments.ProposeExperiment(scholar1, null, inst1, hyp1, ScientificDomain.Metallurgy, "CrucibleSmelt", new HistoricalDate(-1400, 1, 1), durationDays: 14);
            var exp2 = world2.Science.Experiments.ProposeExperiment(scholar2, null, inst2, hyp2, ScientificDomain.Metallurgy, "CrucibleSmelt", new HistoricalDate(-1400, 1, 1), durationDays: 14);
            world1.AddExperiment(exp1);
            world2.AddExperiment(exp2);

            world1.StepDays(28);
            world2.StepDays(28);

            // While both complete, their actual stochastic values should reflect different PRNG streams
            Assert.That(world1.Experiments[0].ActualObservationValue, Is.Not.EqualTo(world2.Experiments[0].ActualObservationValue));
        }

        [Test]
        public void Test25_SaveLoad_FullRoundTrip_PreservesAllScientificStateBitForBit()
        {
            var world = new SimulationWorld(4242UL, new HistoricalDate(-1300, 1, 1));
            var scholar = CreateSpecialist(101, "Sennedjem", ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert);
            world.AddIndividualAgent(scholar);

            var inst = CreateInstitution(1, "Palace Workshop", apparatusTier: 0.88f, scrollCount: 40);
            world.AddResearchInstitution(inst);

            var obs = world.Science.Observations.RecordObservation(scholar, ScientificDomain.Metallurgy, 1, 1, new HistoricalDate(-1300, 1, 1), "TinAlloyHardness", 120f, 115f, 0.88f);
            world.AddObservation(obs);

            var hyp = world.Science.Hypotheses.FormulateHypothesis(scholar, new[] { obs }, ScientificDomain.Metallurgy, "TinBronzeHardening", "Tin lattice strain hardens copper", new HistoricalDate(-1300, 1, 2));
            world.AddHypothesis(hyp);

            var know = world.Science.Knowledge.SynthesizeKnowledge(hyp, new[] { obs }, scholar.AgentId, inst.InstitutionId, new HistoricalDate(-1300, 1, 5), 0.70f);
            world.AddScientificKnowledge(know);

            var tech = world.Science.Techniques.DeriveTechnique(know, "CastHardBronze", "Cast 10% tin bronze into stone molds", ProfessionCategory.CraftMetallurgist, SkillTier.TierIII_Craftsman, 0.60f, new HistoricalDate(-1300, 1, 6));
            world.AddTechnique(tech);

            var proto = world.Science.Prototypes.FabricatePrototype(tech, new[] { scholar }, inst, "BronzeAxe#1", new HistoricalDate(-1300, 1, 10));
            proto.RecordTest(0.85f, hadDefect: false);
            world.AddPrototype(proto);

            var val = world.Science.Validations.InitiateValidation(proto, tech, new HistoricalDate(-1300, 1, 15));
            world.AddValidationRecord(val);

            // Save state
            var savedData = SaveLoadCoordinator.Save(world);
            Assert.That(savedData.ScienceData, Is.Not.Null);

            // Restore state into new world
            var restoredWorld = new SimulationWorld(1UL, new HistoricalDate(-1000, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, savedData);

            // Assert bit-for-bit equivalence
            Assert.That(restoredWorld.Observations.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Observations[0].PhenomenonTag, Is.EqualTo("TinAlloyHardness"));
            Assert.That(restoredWorld.Observations[0].ObservationQuality, Is.EqualTo(obs.ObservationQuality));

            Assert.That(restoredWorld.Hypotheses.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Hypotheses[0].Confidence, Is.EqualTo(hyp.Confidence));

            Assert.That(restoredWorld.ScientificKnowledge.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.ScientificKnowledge[0].CanonicalTag, Is.EqualTo("TinBronzeHardening"));
            Assert.That(restoredWorld.ScientificKnowledge[0].Quality.Completeness, Is.EqualTo(know.Quality.Completeness));

            Assert.That(restoredWorld.Techniques.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Techniques[0].ProcedureTag, Is.EqualTo("CastHardBronze"));

            Assert.That(restoredWorld.Prototypes.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Prototypes[0].PerformanceMetric, Is.EqualTo(proto.PerformanceMetric));

            Assert.That(restoredWorld.Validations.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.Validations[0].PrototypeId, Is.EqualTo(val.PrototypeId));

            Assert.That(restoredWorld.ResearchInstitutions.Count, Is.EqualTo(1));
            Assert.That(restoredWorld.ResearchInstitutions[0].ApparatusTier, Is.EqualTo(inst.ApparatusTier));
        }

        [Test]
        public void Test26_SaveLoad_MidpointContinuation_MatchesContinuousRunExactly()
        {
            ulong seed = 778899UL;
            var continuousWorld = new SimulationWorld(seed, new HistoricalDate(-1400, 1, 1));
            var midpointWorld = new SimulationWorld(seed, new HistoricalDate(-1400, 1, 1));

            var scholar1 = CreateSpecialist(101, "Amenemhat", ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierV_MasterExpert);
            var scholar2 = CreateSpecialist(101, "Amenemhat", ProfessionCategory.SpecialistDiplomatScholar, SkillTier.TierV_MasterExpert);
            continuousWorld.AddIndividualAgent(scholar1);
            midpointWorld.AddIndividualAgent(scholar2);

            var inst1 = CreateInstitution(1, "Thebes High Lab", apparatusTier: 0.80f);
            var inst2 = CreateInstitution(1, "Thebes High Lab", apparatusTier: 0.80f);
            continuousWorld.AddResearchInstitution(inst1);
            midpointWorld.AddResearchInstitution(inst2);

            var hyp1 = new ScientificHypothesis(1, new uint[] { 1 }, 101, "FurnaceBlastDraft", "Forced air raises flame temp", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1));
            var hyp2 = new ScientificHypothesis(1, new uint[] { 1 }, 101, "FurnaceBlastDraft", "Forced air raises flame temp", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1));
            continuousWorld.AddHypothesis(hyp1);
            midpointWorld.AddHypothesis(hyp2);

            var exp1 = continuousWorld.Science.Experiments.ProposeExperiment(scholar1, null, inst1, hyp1, ScientificDomain.Metallurgy, "BlastSmelting", new HistoricalDate(-1400, 1, 1), durationDays: 20);
            var exp2 = midpointWorld.Science.Experiments.ProposeExperiment(scholar2, null, inst2, hyp2, ScientificDomain.Metallurgy, "BlastSmelting", new HistoricalDate(-1400, 1, 1), durationDays: 20);
            continuousWorld.AddExperiment(exp1);
            midpointWorld.AddExperiment(exp2);

            // Run continuous world for 28 days
            continuousWorld.StepDays(28);

            // Run midpoint world for 14 days, save, restore into fresh world, and run remaining 14 days
            midpointWorld.StepDays(14);
            var savedMidpoint = SaveLoadCoordinator.Save(midpointWorld);

            var restoredWorld = new SimulationWorld(1UL, new HistoricalDate(-1000, 1, 1));
            SaveLoadCoordinator.Restore(restoredWorld, savedMidpoint);
            restoredWorld.StepDays(14);

            Assert.That(restoredWorld.Clock.CurrentDate, Is.EqualTo(continuousWorld.Clock.CurrentDate));
            Assert.That(restoredWorld.Experiments[0].Lifecycle, Is.EqualTo(continuousWorld.Experiments[0].Lifecycle));
            Assert.That(restoredWorld.Experiments[0].Outcome, Is.EqualTo(continuousWorld.Experiments[0].Outcome));
            Assert.That(restoredWorld.Experiments[0].ActualObservationValue, Is.EqualTo(continuousWorld.Experiments[0].ActualObservationValue));
            Assert.That(restoredWorld.Observations.Count, Is.EqualTo(continuousWorld.Observations.Count));
            Assert.That(restoredWorld.Observations[0].ObservationQuality, Is.EqualTo(continuousWorld.Observations[0].ObservationQuality));
        }

        #endregion

        #region 7. SimLOD, Causality, Conservation & Performance

        [Test]
        public void Test27_SimLOD_DemotionAndPromotion_PreservesKnowledgeCountAndQualityInvariants()
        {
            var lodCoordinator = new ScienceLODCoordinator();
            var profile = new RegionalScienceProfile(1, ScienceLODTier.LOD0_Microscopic);

            var k1 = new ScientificKnowledge(1, ScientificDomain.Metallurgy, "BronzeAlloy", new uint[] { 1 }, new uint[] { 1 }, new QualityVector(0.8f, 0.8f, 0.8f, 0.8f), 1, 1, new HistoricalDate(-1500, 1, 1));
            var k2 = new ScientificKnowledge(2, ScientificDomain.AgronomyAndBotany, "CropRotation", new uint[] { 2 }, new uint[] { 2 }, new QualityVector(0.7f, 0.7f, 0.7f, 0.7f), 2, 1, new HistoricalDate(-1500, 1, 1));
            var regionalKnowledge = new[] { k1, k2 };
            var inst = CreateInstitution(1, "District Lab", apparatusTier: 0.75f);

            // Demote to LOD 2
            lodCoordinator.DemoteToLOD2(profile, regionalKnowledge, new[] { inst }, null);

            Assert.That(profile.CurrentLOD, Is.EqualTo(ScienceLODTier.LOD2_Regional));
            Assert.That(profile.KnownKnowledgeCount, Is.EqualTo(2));
            Assert.That(profile.MeanKnowledgeQuality, Is.GreaterThan(0.25f));
            Assert.That(profile.ApparatusTierAverage, Is.EqualTo(0.75f));

            // Promote back to LOD 0
            lodCoordinator.PromoteToLOD0(profile, regionalKnowledge);
            Assert.That(profile.CurrentLOD, Is.EqualTo(ScienceLODTier.LOD0_Microscopic));
            Assert.That(regionalKnowledge[0].CanonicalTag, Is.EqualTo("BronzeAlloy"), "Knowledge items preserved bitwise");
            Assert.That(regionalKnowledge[1].CanonicalTag, Is.EqualTo("CropRotation"), "Knowledge items preserved bitwise");
        }

        [Test]
        public void Test28_Causality_ChronicleTracing_FromObservationToValidation()
        {
            var chronicle = new SimulationChronicle(1);
            var date = new HistoricalDate(-1400, 1, 1);

            // 1. Observation recorded
            var rec1 = chronicle.RecordEvent(0, InternationalEventType.ScientificObservationRecorded, 1, 1, 1, date, 1, "Discovered copper beads in campfire");
            Assert.That(rec1.ParentRecordId, Is.EqualTo(0u));

            // 2. Hypothesis proposed
            var rec2 = chronicle.RecordEvent(rec1.RecordId, InternationalEventType.ScientificHypothesisProposed, 1, 1, 1, date.AddDays(2), 1, "Hypothesized reduction under charcoal heat");
            Assert.That(rec2.ParentRecordId, Is.EqualTo(rec1.RecordId));

            // 3. Experiment completed
            var rec3 = chronicle.RecordEvent(rec2.RecordId, InternationalEventType.ScientificExperimentCompleted, 1, 1, 1, date.AddDays(15), 2, "Crucible trial successfully melted metallic copper");
            Assert.That(rec3.ParentRecordId, Is.EqualTo(rec2.RecordId));

            // 4. Technique developed
            var rec4 = chronicle.RecordEvent(rec3.RecordId, InternationalEventType.ScientificTechniqueDeveloped, 1, 1, 1, date.AddDays(20), 1, "Standardized charcoal-to-ore charge ratio");
            Assert.That(rec4.ParentRecordId, Is.EqualTo(rec3.RecordId));

            // 5. Validation completed
            var rec5 = chronicle.RecordEvent(rec4.RecordId, InternationalEventType.ScientificValidationCompleted, 1, 1, 1, date.AddDays(45), 3, "Independent foundry verified 95% yield");
            Assert.That(rec5.ParentRecordId, Is.EqualTo(rec4.RecordId));

            // Trace backward from validation to root observation
            Assert.That(chronicle.TryGetRecord(rec5.ParentRecordId, out var p4), Is.True);
            Assert.That(chronicle.TryGetRecord(p4.ParentRecordId, out var p3), Is.True);
            Assert.That(chronicle.TryGetRecord(p3.ParentRecordId, out var p2), Is.True);
            Assert.That(chronicle.TryGetRecord(p2.ParentRecordId, out var p1), Is.True);
            Assert.That(p1.RecordId, Is.EqualTo(rec1.RecordId));
        }

        [Test]
        public void Test29_Conservation_NoFreeKnowledgeOrCapabilitiesWithoutCausalProcess()
        {
            var world = new SimulationWorld(12345UL, new HistoricalDate(-1400, 1, 1));

            // Run simulation 1 year without any researchers or institutions
            world.StepDays(360);

            // Assert zero spontaneous observations, hypotheses, or knowledge generated
            Assert.That(world.Observations.Count, Is.EqualTo(0));
            Assert.That(world.Hypotheses.Count, Is.EqualTo(0));
            Assert.That(world.ScientificKnowledge.Count, Is.EqualTo(0));
            Assert.That(world.Techniques.Count, Is.EqualTo(0));
            Assert.That(world.Prototypes.Count, Is.EqualTo(0));
            Assert.That(world.Validations.Count, Is.EqualTo(0));
        }

        [Test]
        public void Test30_Performance_SteadyStateStepDays7_ZeroManagedAllocationsWithActiveScience()
        {
            var world = new SimulationWorld(98765UL, new HistoricalDate(-1400, 1, 1));
            var scholar = CreateSpecialist(101, "Lead Metallurgist", ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert);
            world.AddIndividualAgent(scholar);

            var inst = CreateInstitution(1, "Steady State Lab");
            world.AddResearchInstitution(inst);

            var hyp = new ScientificHypothesis(1, new uint[] { 1 }, 101, "SlagFluidity", "Adding limestone lowers slag viscosity", ScientificDomain.Metallurgy, new HistoricalDate(-1400, 1, 1));
            world.AddHypothesis(hyp);

            // Warm up JIT and pre-allocated buffers
            world.StepDays(14);

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            long memoryBefore = GC.GetAllocatedBytesForCurrentThread();

            // Execute steady-state weekly step
            world.StepDays(7);

            long memoryAfter = GC.GetAllocatedBytesForCurrentThread();
            long allocated = memoryAfter - memoryBefore;

            Assert.That(allocated, Is.EqualTo(0L), $"Steady-state StepDays(7) with science subsystem active must allocate 0 bytes, but allocated {allocated} bytes.");
        }

        #endregion

        #region 8. End-to-End Minimal Integration Scenario (Section 18)

        [Test]
        public void Test31_FullCausalIntegration_ObservationToValidation_EndToEnd()
        {
            // Scenario:
            // Researcher observes a phenomenon -> forms a hypothesis -> conducts an experiment ->
            // produces observations -> updates scientific knowledge -> develops a technique ->
            // creates a prototype -> runs validation.
            var world = new SimulationWorld(13579UL, new HistoricalDate(-1500, 1, 1));
            var scholar = CreateSpecialist(101, "Sneferu", ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert);
            world.AddIndividualAgent(scholar);

            var foundry = CreateInstitution(1, "Palace Bronze Foundry", apparatusTier: 0.90f, scrollCount: 35);
            world.AddResearchInstitution(foundry);

            // Step 1: Researcher observes a phenomenon
            var obs1 = world.Science.Observations.RecordObservation(
                scholar,
                ScientificDomain.Metallurgy,
                1,
                1,
                world.Clock.CurrentDate,
                "CopperOre.ColorTransition",
                measuredValue: 1085f,
                expectedValue: 1080f,
                apparatusTier: foundry.ApparatusTier,
                provenance: "SmeltingObservation#1");
            world.AddObservation(obs1);

            Assert.That(world.Observations.Count, Is.EqualTo(1));
            Assert.That(obs1.ObservationQuality, Is.GreaterThan(0.70f));

            // Step 2: Forms a hypothesis
            var hyp = world.Science.Hypotheses.FormulateHypothesis(
                scholar,
                new[] { obs1 },
                ScientificDomain.Metallurgy,
                "TinCopperAlloy.HardnessCeiling",
                "Adding 10-12% cassiterite tin to copper increases cutting edge hardness by 100%",
                world.Clock.CurrentDate,
                targetTechniqueTag: "PrecisionBronzeBladeCasting");
            world.AddHypothesis(hyp);

            Assert.That(world.Hypotheses.Count, Is.EqualTo(1));
            Assert.That(hyp.Confidence, Is.GreaterThan(0.40f));

            // Step 3: Conducts an experiment
            var exp = world.Science.Experiments.ProposeExperiment(
                scholar,
                null,
                foundry,
                hyp,
                ScientificDomain.Metallurgy,
                "ControlledCrucibleAlloySmelt",
                world.Clock.CurrentDate,
                durationDays: 14,
                fundingSilver: 30f,
                expectedValue: 120f);
            world.AddExperiment(exp);

            Assert.That(exp.Lifecycle, Is.EqualTo(ExperimentLifecycle.Prepared));

            // Step 4: Step experiment to produce observations and completion
            world.StepDays(14);

            Assert.That(exp.Lifecycle, Is.EqualTo(ExperimentLifecycle.Completed));
            Assert.That(exp.Outcome, Is.EqualTo(ExperimentOutcome.Success));
            Assert.That(world.Observations.Count, Is.GreaterThan(1), "Experiment produced new observations");

            // Step 5: Updates scientific knowledge
            hyp.AddSupportingObservation(world.Observations[1].ObservationId, 0.35f);
            var knowledge = world.Science.Knowledge.SynthesizeKnowledge(
                hyp,
                world.Observations.ToArray(),
                scholar.AgentId,
                foundry.InstitutionId,
                world.Clock.CurrentDate,
                initialCodificationLevel: 0.65f);
            world.AddScientificKnowledge(knowledge);

            Assert.That(world.ScientificKnowledge.Count, Is.EqualTo(1));
            Assert.That(knowledge.Tier, Is.EqualTo(EpistemologicalTier.ScientificKnowledge));

            // Step 6: Develops a practical technique
            var technique = world.Science.Techniques.DeriveTechnique(
                knowledge,
                "PrecisionBronzeBladeCasting",
                "Charge crucible with 88% refined copper, 12% tin ore, charcoal dust flux, pour into stone mold at 1000C",
                ProfessionCategory.CraftMetallurgist,
                SkillTier.TierIII_Craftsman,
                requiredApparatusTier: 0.70f,
                documentedDate: world.Clock.CurrentDate);
            world.AddTechnique(technique);

            Assert.That(world.Techniques.Count, Is.EqualTo(1));
            Assert.That(knowledge.Tier, Is.EqualTo(EpistemologicalTier.Technique));
            Assert.That(technique.Reproducibility, Is.GreaterThan(0.50f));

            // Step 7: Creates a physical prototype
            var prototype = world.Science.Prototypes.FabricatePrototype(
                technique,
                new[] { scholar },
                foundry,
                "KhopeshBladePrototype#1",
                world.Clock.CurrentDate,
                new[] { "CopperIngot", "TinOre", "Charcoal" });
            world.AddPrototype(prototype);

            Assert.That(world.Prototypes.Count, Is.EqualTo(1));
            Assert.That(prototype.ValidationState, Is.EqualTo(PrototypeValidationState.Unvalidated));

            // Test the prototype twice
            world.Science.Prototypes.TestPrototype(prototype, technique, 0.20f, world.RandomProvider.Science);
            world.Science.Prototypes.TestPrototype(prototype, technique, 0.20f, world.RandomProvider.Science);

            // Step 8: Runs multi-institution validation
            var validation = world.Science.Validations.InitiateValidation(prototype, technique, world.Clock.CurrentDate);
            world.AddValidationRecord(validation);

            // Independent validation tests by separate master smiths until fully validated
            for (uint instId = 2; instId <= 6 && !validation.IsFullyValidated; instId++)
            {
                var foreignSmith = CreateSpecialist(200 + instId, $"IndependentSmith{instId}", ProfessionCategory.CraftMetallurgist, SkillTier.TierV_MasterExpert);
                var foreignShop = CreateInstitution(instId, $"ProvincialFoundry{instId}", apparatusTier: 0.95f);

                world.Science.Validations.ConductValidationTest(
                    validation,
                    prototype,
                    technique,
                    knowledge,
                    foreignSmith,
                    foreignShop,
                    world.RandomProvider.Science);
            }

            Assert.That(validation.IndependentReplications, Is.GreaterThanOrEqualTo((ushort)3));
            Assert.That(validation.IsFullyValidated, Is.True);
            Assert.That(knowledge.Tier, Is.EqualTo(EpistemologicalTier.ValidatedProcess), "Knowledge advanced to ValidatedProcess");

            // Verify entire causal chain in chronicle
            Assert.That(world.Chronicle.AllRecords.Count, Is.GreaterThan(0));
        }

        #endregion
    }
}
