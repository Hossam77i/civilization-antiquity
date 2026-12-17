using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.International.Chronicle;
using Game.Science.Candidates;
using Game.Science.Economics;
using Game.Science.Events;
using Game.Science.Experiments;
using Game.Science.Knowledge;
using Game.Science.Materials;
using Game.Science.Problems;
using Game.Science.Retooling;
using Game.Simulation.Chronicle;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Master coordinator of the scientific simulation subsystem.
    /// Orchestrates observation recording, hypothesis testing, experiment lifecycles,
    /// knowledge formalization, technique derivation, prototyping, independent validation,
    /// physical material synthesis, pyrotechnic transformation, and resource substitution.
    /// Free of UnityEngine dependencies; strictly deterministic.
    /// </summary>
    public sealed class ScienceEngine
    {
        public ObservationEngine Observations { get; }
        public HypothesisEngine Hypotheses { get; }
        public ExperimentEngine Experiments { get; }
        public KnowledgeEngine Knowledge { get; }
        public TechniqueEngine Techniques { get; }
        public PrototypeEngine Prototypes { get; }
        public ValidationEngine Validations { get; }
        public KnowledgeTransferEngine Transfer { get; }
        public MaterialSynthesisEngine Materials { get; }
        public MaterialSubstitutionEngine Substitutions { get; }
        public ProblemGenerationEngine ProblemGeneration { get; }
        public ProblemQueue ProblemQueue { get; }
        public CandidateGenerationEngine CandidateGeneration { get; }
        public ExperimentExecutionEngine ExperimentExecution { get; }
        public Game.Science.Validation.TechnologyValidationEngine TechnologyValidation { get; }
        public WorkshopRetoolingEngine Retooling { get; }
        public EconomicAdoptionEngine EconomicAdoption { get; }
        public KnowledgeRepository KnowledgeRepository { get; }

        public ScienceEngine()
        {
            Observations = new ObservationEngine();
            Hypotheses = new HypothesisEngine();
            Experiments = new ExperimentEngine();
            Knowledge = new KnowledgeEngine();
            Techniques = new TechniqueEngine();
            Prototypes = new PrototypeEngine();
            Validations = new ValidationEngine();
            Transfer = new KnowledgeTransferEngine();
            Materials = new MaterialSynthesisEngine();
            Substitutions = new MaterialSubstitutionEngine();
            ProblemGeneration = new ProblemGenerationEngine();
            ProblemQueue = new ProblemQueue();
            CandidateGeneration = new CandidateGenerationEngine();
            ExperimentExecution = new ExperimentExecutionEngine();
            TechnologyValidation = new Game.Science.Validation.TechnologyValidationEngine();
            Retooling = new WorkshopRetoolingEngine();
            EconomicAdoption = new EconomicAdoptionEngine();
            KnowledgeRepository = new KnowledgeRepository();

            StandardHistoricalMaterials.RegisterAll(Materials, Substitutions);
        }

        /// <summary>
        /// Weekly simulation step advancing active research experiments.
        /// </summary>
        public void ExecuteWeeklyStep(
            IList<ResearchExperiment> experiments,
            IDictionary<uint, ResearchInstitution> institutions,
            IDictionary<uint, IndividualAgentState> agents,
            IDictionary<uint, ScientificHypothesis> hypotheses,
            IDictionary<uint, ScientificKnowledge> knowledgeRecords,
            HistoricalDate currentDate,
            IRandomStream random,
            SimulationChronicle chronicle = null,
            IList<ScientificObservation> newObservationsSink = null)
        {
            if (experiments == null || experiments.Count == 0) return;

            for (int i = 0; i < experiments.Count; i++)
            {
                var exp = experiments[i];
                if (exp == null || exp.Lifecycle == ExperimentLifecycle.Completed) continue;

                institutions.TryGetValue(exp.InstitutionId, out var inst);
                agents.TryGetValue(exp.LeadResearcherId, out var lead);
                hypotheses.TryGetValue(exp.HypothesisId, out var hyp);

                if (hyp == null) continue;

                int initialObsCount = newObservationsSink?.Count ?? 0;

                // Step the experiment 7 days
                for (int day = 0; day < 7; day++)
                {
                    Experiments.StepExperiment(
                        exp,
                        inst,
                        lead,
                        hyp,
                        Observations,
                        currentDate,
                        random,
                        newObservationsSink);

                    if (newObservationsSink != null && newObservationsSink.Count > initialObsCount)
                    {
                        for (int oIdx = initialObsCount; oIdx < newObservationsSink.Count; oIdx++)
                        {
                            var obs = newObservationsSink[oIdx];
                            Hypotheses.EvaluateEvidence(hyp, obs);

                            if (chronicle != null)
                            {
                                chronicle.RecordEvent(
                                    exp.ExperimentId,
                                    InternationalEventType.ScientificObservationRecorded,
                                    inst?.PolityId ?? 1,
                                    inst?.SettlementId ?? 1,
                                    1,
                                    currentDate,
                                    1,
                                    $"Observation recorded in {obs.Domain} ({obs.PhenomenonTag}) via Experiment #{exp.ExperimentId}.");
                            }
                        }
                        initialObsCount = newObservationsSink.Count;
                    }

                    if (exp.Lifecycle == ExperimentLifecycle.Completed)
                    {
                        if (chronicle != null)
                        {
                            chronicle.RecordEvent(
                                exp.HypothesisId,
                                InternationalEventType.ScientificExperimentCompleted,
                                inst?.PolityId ?? 1,
                                inst?.SettlementId ?? 1,
                                1,
                                currentDate,
                                exp.Outcome == ExperimentOutcome.Success ? (byte)2 : (byte)1,
                                $"Experiment #{exp.ExperimentId} completed with outcome '{exp.Outcome}'. Resulting Knowledge Delta: {exp.ResultingKnowledgeDelta:F2}.");
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// Monthly simulation step for apprentice training and institutional maintenance.
        /// </summary>
        public void ExecuteMonthlyStep(
            IList<ResearchInstitution> institutions,
            IDictionary<uint, IndividualAgentState> agents,
            IDictionary<uint, ScientificKnowledge> knowledgeRecords,
            IDictionary<uint, ScientificTechnique> techniques,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (institutions == null) return;

            for (int i = 0; i < institutions.Count; i++)
            {
                var inst = institutions[i];
                if (inst == null || !inst.IsOperational) continue;

                // Apprentices learn from active researchers
                if (inst.ActiveResearcherIds.Count > 0 && inst.ActiveApprenticeIds.Count > 0)
                {
                    uint masterId = inst.ActiveResearcherIds[0];
                    agents.TryGetValue(masterId, out var master);

                    for (int a = 0; a < inst.ActiveApprenticeIds.Count; a++)
                    {
                        uint apprenticeId = inst.ActiveApprenticeIds[a];
                        if (agents.TryGetValue(apprenticeId, out var apprentice) && master != null)
                        {
                            apprentice.AdvanceTraining(0.04f * ((byte)master.SkillTier / 5.0f));
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Annual step executing knowledge decay on unpracticed and tacit knowledge items.
        /// </summary>
        public void ExecuteAnnualStep(
            IEnumerable<ScientificKnowledge> knowledgeRecords,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            Knowledge.ExecuteAnnualDecay(knowledgeRecords, baseDecayRate: 0.04f);
        }
    }
}
