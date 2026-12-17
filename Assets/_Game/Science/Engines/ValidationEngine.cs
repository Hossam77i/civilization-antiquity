using System;
using Game.Core.Random;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Coordinates multi-agent and multi-institution independent validation (Tier 6).
    /// Confirms that a prototype and technique reliably function across different workshops.
    /// </summary>
    public sealed class ValidationEngine
    {
        private uint _nextValidationId;

        public ValidationEngine(uint initialValidationId = 1)
        {
            _nextValidationId = initialValidationId;
        }

        public uint NextValidationId => _nextValidationId;

        public void RestoreNextId(uint nextId)
        {
            _nextValidationId = Math.Max(_nextValidationId, nextId);
        }

        public ValidationRecord InitiateValidation(
            Prototype prototype,
            ScientificTechnique technique,
            HistoricalDate validatedDate)
        {
            if (prototype == null) throw new ArgumentNullException(nameof(prototype));
            if (technique == null) throw new ArgumentNullException(nameof(technique));

            uint id = _nextValidationId++;
            return new ValidationRecord(id, prototype.PrototypeId, technique.TechniqueId, validatedDate);
        }

        public bool ConductValidationTest(
            ValidationRecord record,
            Prototype prototype,
            ScientificTechnique technique,
            ScientificKnowledge knowledge,
            IndividualAgentState validatingAgent,
            ResearchInstitution validatingInstitution,
            IRandomStream random)
        {
            if (record == null || prototype == null || technique == null) return false;

            float agentSkill = validatingAgent != null ? (byte)validatingAgent.SkillTier / 5.0f : 0.40f;
            float apparatus = validatingInstitution?.ApparatusTier ?? 0.5f;

            // Probability of replication success
            float successProb = Math.Clamp(
                (prototype.PerformanceMetric * 0.45f) + (technique.Reproducibility * 0.35f) + (agentSkill * 0.20f),
                0.10f,
                0.95f);

            float roll = (float)random.NextDouble();
            bool success = roll <= successProb;
            float evidenceQuality = Math.Clamp((apparatus * 0.60f) + (agentSkill * 0.40f), 0.10f, 0.99f);

            record.RecordIndependentTest(
                validatingAgent?.AgentId ?? 0,
                validatingInstitution?.InstitutionId ?? 0,
                success,
                evidenceQuality);

            if (record.IsFullyValidated && knowledge != null)
            {
                knowledge.AdvanceTier(EpistemologicalTier.ValidatedProcess);
                technique.ImproveReproducibility(0.15f);
            }

            return success;
        }
    }
}
