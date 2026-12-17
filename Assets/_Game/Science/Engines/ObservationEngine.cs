using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.International.Labor;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Generates, filters, and records empirical observations from natural encounters,
    /// workshop anomalies, and experimental trials.
    /// </summary>
    public sealed class ObservationEngine
    {
        private uint _nextObservationId;
        private IList<ScientificObservation> _sink;

        public ObservationEngine(uint initialObservationId = 1)
        {
            _nextObservationId = initialObservationId;
        }

        public uint NextObservationId => _nextObservationId;

        public void AttachSink(IList<ScientificObservation> sink)
        {
            _sink = sink;
        }

        public void RestoreNextId(uint nextId)
        {
            _nextObservationId = Math.Max(_nextObservationId, nextId);
        }

        /// <summary>
        /// Creates a discrete empirical observation grounded in an observer agent and physical context.
        /// </summary>
        public ScientificObservation RecordObservation(
            IndividualAgentState observer,
            ScientificDomain domain,
            uint settlementId,
            ushort territoryId,
            HistoricalDate timestamp,
            string phenomenonTag,
            float measuredValue,
            float expectedValue,
            float apparatusTier,
            float environmentalContext = 0.5f,
            float documentationQuality = 0.5f,
            string provenance = "EmpiricalObservation",
            uint parentExperimentId = 0)
        {
            uint id = _nextObservationId++;

            // Skill factor derived from observer's education and experience
            float skillWeight = observer != null ? ((byte)observer.SkillTier * 0.18f + (observer.EducationProgress * 0.10f)) : 0.30f;
            float rawQuality = (skillWeight * 0.40f) + (apparatusTier * 0.35f) + (documentationQuality * 0.25f);
            float finalQuality = Math.Clamp(rawQuality, 0.05f, 0.99f);

            var obs = new ScientificObservation(
                id,
                observer?.AgentId ?? 0,
                domain,
                settlementId,
                territoryId,
                timestamp,
                phenomenonTag,
                measuredValue,
                expectedValue,
                finalQuality,
                environmentalContext,
                documentationQuality,
                provenance,
                parentExperimentId);

            _sink?.Add(obs);
            return obs;
        }

        /// <summary>
        /// Attempts to replicate an existing observation, updating its replication count and quality.
        /// </summary>
        public bool ReplicateObservation(
            ScientificObservation observation,
            IndividualAgentState replicatingAgent,
            float apparatusTier,
            IRandomStream random)
        {
            if (observation == null) return false;

            float observerSkill = replicatingAgent != null ? (byte)replicatingAgent.SkillTier / 5.0f : 0.4f;
            float roll = (float)random.NextDouble();
            float successThreshold = 0.30f + observerSkill * 0.40f + apparatusTier * 0.20f;

            if (roll <= successThreshold)
            {
                observation.RecordReplication(observerSkill * 0.5f);
                return true;
            }

            return false;
        }
    }
}
