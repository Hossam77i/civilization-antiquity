using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Constructs and empirically tests physical experimental prototype specimens (Tier 5).
    /// Tracks mechanical performance, defect rates, and iterative refinements.
    /// </summary>
    public sealed class PrototypeEngine
    {
        private uint _nextPrototypeId;

        public PrototypeEngine(uint initialPrototypeId = 1)
        {
            _nextPrototypeId = initialPrototypeId;
        }

        public uint NextPrototypeId => _nextPrototypeId;

        public void RestoreNextId(uint nextId)
        {
            _nextPrototypeId = Math.Max(_nextPrototypeId, nextId);
        }

        /// <summary>
        /// Fabricates a new physical experimental prototype specimen based on a technique.
        /// </summary>
        public Prototype FabricatePrototype(
            ScientificTechnique technique,
            IReadOnlyCollection<IndividualAgentState> creators,
            ResearchInstitution institution,
            string artifactDesignation,
            HistoricalDate createdDate,
            IReadOnlyCollection<string> materialReferences = null)
        {
            if (technique == null) throw new ArgumentNullException(nameof(technique));

            uint id = _nextPrototypeId++;

            var creatorIds = new List<uint>();
            float totalSkill = 0f;
            if (creators != null)
            {
                foreach (var c in creators)
                {
                    if (c != null)
                    {
                        creatorIds.Add(c.AgentId);
                        totalSkill += (byte)c.SkillTier / 5.0f;
                    }
                }
            }

            float meanSkill = creatorIds.Count > 0 ? totalSkill / creatorIds.Count : 0.40f;
            float apparatus = institution?.ApparatusTier ?? 0.5f;

            // Initial performance derived from technique reproducibility and artisan craft skill
            float initialPerformance = Math.Clamp((technique.Reproducibility * 0.50f) + (meanSkill * 0.30f) + (apparatus * 0.20f), 0.10f, 0.90f);

            return new Prototype(
                id,
                technique.TechniqueId,
                artifactDesignation,
                creatorIds,
                institution?.InstitutionId ?? 0,
                createdDate,
                initialPerformance,
                materialReferences);
        }

        /// <summary>
        /// Conducts a physical stress or functional test on a prototype.
        /// </summary>
        public bool TestPrototype(
            Prototype prototype,
            ScientificTechnique technique,
            float testingRigor,
            IRandomStream random)
        {
            if (prototype == null) return false;

            float defectProbability = Math.Clamp(1.0f - prototype.PerformanceMetric + (testingRigor * 0.20f), 0.05f, 0.85f);
            float roll = (float)random.NextDouble();
            bool hadDefect = roll < defectProbability;

            float measuredPerformance = Math.Clamp(
                prototype.PerformanceMetric + (hadDefect ? -0.15f : 0.08f) + ((float)random.NextDouble() * 0.10f - 0.05f),
                0.05f,
                0.99f);

            prototype.RecordTest(measuredPerformance, hadDefect);
            return !hadDefect;
        }
    }
}
