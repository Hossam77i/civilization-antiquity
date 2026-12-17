using System;
using Game.International.Labor;
using Game.Simulation.Population;
using Game.Time;

namespace Game.Science.Engines
{
    /// <summary>
    /// Translates theoretical scientific knowledge into repeatable practical craft recipes and techniques (Tier 4).
    /// Enforces skill requirements, tool prerequisites, and reproducibility maturation.
    /// </summary>
    public sealed class TechniqueEngine
    {
        private uint _nextTechniqueId;

        public TechniqueEngine(uint initialTechniqueId = 1)
        {
            _nextTechniqueId = initialTechniqueId;
        }

        public uint NextTechniqueId => _nextTechniqueId;

        public void RestoreNextId(uint nextId)
        {
            _nextTechniqueId = Math.Max(_nextTechniqueId, nextId);
        }

        /// <summary>
        /// Derives an operational craft technique from verified scientific knowledge.
        /// </summary>
        public ScientificTechnique DeriveTechnique(
            ScientificKnowledge knowledge,
            string procedureTag,
            string description,
            ProfessionCategory requiredProfession,
            SkillTier requiredSkillTier,
            float requiredApparatusTier,
            HistoricalDate documentedDate,
            string requiredConditions = "")
        {
            if (knowledge == null) throw new ArgumentNullException(nameof(knowledge));

            uint id = _nextTechniqueId++;

            // Initial reproducibility reflects knowledge quality specificity and reproducibility
            float initialRep = Math.Clamp(knowledge.Quality.Specificity * 0.5f + knowledge.Quality.Reproducibility * 0.5f, 0.20f, 0.85f);

            var technique = new ScientificTechnique(
                id,
                knowledge.KnowledgeId,
                procedureTag,
                description,
                knowledge.Domain,
                requiredProfession,
                requiredSkillTier,
                requiredApparatusTier,
                documentedDate,
                initialRep,
                requiredConditions);

            // Advance knowledge tier
            knowledge.AdvanceTier(EpistemologicalTier.Technique);

            return technique;
        }

        /// <summary>
        /// Evaluates whether an artisan can execute this technique.
        /// </summary>
        public bool CanAgentExecuteTechnique(ScientificTechnique technique, IndividualAgentState agent, float availableApparatusTier)
        {
            if (technique == null || agent == null) return false;

            if (agent.Profession != technique.RequiredProfession && 
                agent.Profession != ProfessionCategory.SpecialistDiplomatScholar)
            {
                return false;
            }

            if (agent.SkillTier < technique.RequiredSkillTier)
            {
                return false;
            }

            if (availableApparatusTier < technique.RequiredApparatusTier)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Simulates execution of the technique in a workshop, improving its reproducibility.
        /// </summary>
        public bool PracticeTechnique(
            ScientificTechnique technique,
            IndividualAgentState agent,
            float apparatusTier)
        {
            if (!CanAgentExecuteTechnique(technique, agent, apparatusTier))
                return false;

            float skillBonus = (byte)agent.SkillTier * 0.02f;
            technique.ImproveReproducibility(0.04f + skillBonus);
            return true;
        }
    }
}
