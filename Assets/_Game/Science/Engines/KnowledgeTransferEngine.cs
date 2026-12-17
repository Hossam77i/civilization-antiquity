using System;
using Game.Simulation.Population;

namespace Game.Science.Engines
{
    /// <summary>
    /// Models knowledge transfer across human agents and institutional archives:
    /// Person -> Person (Apprenticeship / Mentorship)
    /// Person -> Institution (Codification & Archiving)
    /// Institution -> Person (Scholarly Study of Textual Records)
    /// </summary>
    public sealed class KnowledgeTransferEngine
    {
        /// <summary>
        /// Transfers practical craft knowledge and technique familiarity directly from a master to an apprentice.
        /// </summary>
        public bool TransferPersonToPerson(
            IndividualAgentState master,
            IndividualAgentState apprentice,
            ScientificTechnique technique,
            out float transferFidelity)
        {
            transferFidelity = 0f;
            if (master == null || apprentice == null || technique == null) return false;

            float masterSkill = (byte)master.SkillTier / 5.0f;
            float apprenticeAptitude = Math.Clamp(0.30f + apprentice.EducationProgress * 0.40f, 0.20f, 0.90f);

            // Transfer fidelity
            transferFidelity = Math.Clamp(masterSkill * 0.60f + apprenticeAptitude * 0.40f, 0.10f, 0.95f);

            // Advance apprentice education
            apprentice.AdvanceTraining(transferFidelity * 0.15f);
            return true;
        }

        /// <summary>
        /// A scholar documents a theoretical discovery into institutional archives (papyrus scrolls, clay tablets).
        /// Increases codification level and archive volume.
        /// </summary>
        public bool TransferPersonToInstitution(
            IndividualAgentState researcher,
            ResearchInstitution institution,
            ScientificKnowledge knowledge)
        {
            if (researcher == null || institution == null || knowledge == null) return false;

            float scholarAcumen = (byte)researcher.SkillTier / 5.0f;
            institution.StoreKnowledge(knowledge.KnowledgeId);

            // Codification level increases
            knowledge.CodificationLevel = Math.Min(1.0f, knowledge.CodificationLevel + 0.15f * scholarAcumen);
            return true;
        }

        /// <summary>
        /// A student or visiting scholar studies archived manuscripts in an institutional library.
        /// </summary>
        public bool TransferInstitutionToPerson(
            ResearchInstitution institution,
            IndividualAgentState scholar,
            ScientificKnowledge knowledge,
            out float learningFidelity)
        {
            learningFidelity = 0f;
            if (institution == null || scholar == null || knowledge == null) return false;

            if (!institution.StoredKnowledgeIds.Contains(knowledge.KnowledgeId) && 
                knowledge.Accessibility != KnowledgeAccessibility.Accessible)
            {
                return false;
            }

            float scholarAcumen = (byte)scholar.SkillTier / 5.0f;
            float archiveQuality = Math.Clamp(institution.ArchiveScrollCount / 50.0f, 0.20f, 1.0f);

            learningFidelity = Math.Clamp(scholarAcumen * 0.50f + archiveQuality * 0.30f + knowledge.CodificationLevel * 0.20f, 0.10f, 0.95f);
            scholar.AdvanceTraining(learningFidelity * 0.10f);
            return true;
        }
    }
}
