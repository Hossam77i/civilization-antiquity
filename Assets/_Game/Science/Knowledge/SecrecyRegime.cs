using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Institutional secrecy and access control regime governing technological or scientific knowledge.
    /// Stage 2.1-C-G-F: Secrecy, Trust & Access Control.
    /// Pure domain entity; zero UnityEngine dependencies.
    /// </summary>
    public sealed class SecrecyRegime
    {
        public uint RegimeId { get; init; }
        public uint KnowledgeId { get; init; }
        public KnowledgeHolderRef AuthorityHolder { get; init; }
        public KnowledgeAccessPolicy Policy { get; set; }
        public SecurityClearanceLevel ClearanceRequired { get; set; }
        public float EnforcementStrictness { get; set; } // 0.0 to 1.0
        public float LeakProbability { get; set; }       // 0.0 to 1.0
        public bool IsActive { get; set; }
        public HistoricalDate EstablishedDate { get; init; }

        public SecrecyRegime(
            uint regimeId,
            uint knowledgeId,
            KnowledgeHolderRef authorityHolder,
            KnowledgeAccessPolicy policy,
            SecurityClearanceLevel clearanceRequired = SecurityClearanceLevel.Unclassified,
            float enforcementStrictness = 0.80f,
            float leakProbability = 0.05f,
            bool isActive = true,
            HistoricalDate establishedDate = default)
        {
            RegimeId = regimeId;
            KnowledgeId = knowledgeId;
            AuthorityHolder = authorityHolder;
            Policy = policy;
            ClearanceRequired = clearanceRequired;
            EnforcementStrictness = Math.Clamp(enforcementStrictness, 0.0f, 1.0f);
            LeakProbability = Math.Clamp(leakProbability, 0.0f, 1.0f);
            IsActive = isActive;
            EstablishedDate = establishedDate;
        }

        /// <summary>
        /// Evaluates whether an external or internal requester is permitted direct access to the knowledge.
        /// </summary>
        public bool CanAccess(
            KnowledgeHolderRef requester,
            SecurityClearanceLevel requesterClearance,
            float bilateralTrust = 0.0f)
        {
            if (!IsActive || Policy == KnowledgeAccessPolicy.Open) return true;

            // Direct authority match
            if (requester.Equals(AuthorityHolder)) return true;

            // Kingdom boundary check
            if (Policy == KnowledgeAccessPolicy.StateMonopoly)
            {
                if (requester.KingdomId == AuthorityHolder.KingdomId)
                {
                    return requesterClearance >= ClearanceRequired;
                }
                // Foreign polities require exceptional bilateral trust and low clearance threshold
                return bilateralTrust >= 0.85f && requesterClearance >= ClearanceRequired;
            }

            if (Policy == KnowledgeAccessPolicy.GuildTradeSecret || Policy == KnowledgeAccessPolicy.WorkshopOnly)
            {
                if (requester.HolderType == AuthorityHolder.HolderType && requester.HolderId == AuthorityHolder.HolderId)
                    return true;

                // Trusted allied workshop in same guild/settlement
                return bilateralTrust >= 0.90f && requesterClearance >= ClearanceRequired;
            }

            if (Policy == KnowledgeAccessPolicy.InstitutionOnly)
            {
                if (requester.HolderId == AuthorityHolder.HolderId && requester.KingdomId == AuthorityHolder.KingdomId)
                    return requesterClearance >= ClearanceRequired;

                return bilateralTrust >= 0.80f && requesterClearance >= ClearanceRequired;
            }

            if (Policy == KnowledgeAccessPolicy.IndividualOnly)
            {
                return requester.Equals(AuthorityHolder);
            }

            // General restricted
            return requesterClearance >= ClearanceRequired;
        }

        /// <summary>
        /// Evaluates stochastic leakage risk mitigated by enforcement strictness.
        /// </summary>
        public bool EvaluateLeak(float roll)
        {
            if (!IsActive || Policy == KnowledgeAccessPolicy.Open) return false;
            float effectiveLeakRate = LeakProbability * (1.0f - EnforcementStrictness * 0.75f);
            return roll < effectiveLeakRate;
        }
    }
}
