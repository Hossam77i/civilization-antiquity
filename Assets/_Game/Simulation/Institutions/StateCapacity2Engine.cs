using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Evaluates the 12 orthogonal dimensions of State Capacity 2.0.
    /// Synthesizes Institutional Legitimacy and State Fragility indices.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state evaluations.
    /// </summary>
    public sealed class StateCapacity2Engine
    {
        public StateCapacity2Engine()
        {
        }

        /// <summary>
        /// Evaluates full multidimensional State Capacity 2.0 profile for a polity.
        /// Zero managed allocations.
        /// </summary>
        public StateCapacity2Profile EvaluateProfile(
            uint kingdomId,
            IReadOnlyList<AdministrativeInstitutionRecord> institutions,
            LegalSystem legal,
            CourtAndJusticeSystem courts,
            AdministrativePersonnelSystem personnel,
            StateInformationAndCensusSystem info,
            CommunicationAndLatencySystem comms,
            ProvincialGovernanceSystem provincial,
            TaxAdministrationSystem tax,
            PublicServicesSystem services,
            CorruptionAndOversightSystem oversight,
            int currentYear)
        {
            var profile = new StateCapacity2Profile();

            // 1. Administrative Reach
            float reachSum = 0f;
            int instCount = 0;
            if (institutions != null)
            {
                for (int i = 0; i < institutions.Count; i++)
                {
                    if (institutions[i].KingdomId == kingdomId)
                    {
                        reachSum += (institutions[i].ReachRadiusKm / 300f) * institutions[i].OperationalEfficiency;
                        instCount++;
                    }
                }
            }
            float baseReach = instCount > 0 ? (reachSum / instCount) : 0.30f;
            profile.AdministrativeReach = Math.Clamp(baseReach, 0.05f, 0.98f);

            // 2. Fiscal Extraction Efficiency
            float cadastre = info?.GetCadastralCompleteness(kingdomId) ?? 0.30f;
            float corruptionLeakage = personnel?.GetAverageCorruption(kingdomId) ?? 0.20f;
            profile.FiscalExtractionEfficiency = Math.Clamp((cadastre * 0.7f) + ((1.0f - corruptionLeakage) * 0.3f), 0.05f, 0.98f);

            // 3. Legal Clarity & Rule of Law
            float propertySec = legal?.GetPropertyRightsSecurity(kingdomId) ?? 0.50f;
            float contractPred = legal?.GetContractEnforcementPredictability(kingdomId) ?? 0.50f;
            float harmonization = legal?.EvaluateLegalPluralismHarmonization(kingdomId) ?? 0.60f;
            profile.LegalClarityAndRuleOfLaw = Math.Clamp((propertySec * 0.4f) + (contractPred * 0.4f) + (harmonization * 0.2f), 0.05f, 0.98f);

            // 4. Judicial Throughput & Fairness
            int backlog = courts?.GetBacklogCount(kingdomId) ?? 0;
            float backlogDrain = Math.Clamp(backlog * 0.02f, 0f, 0.50f);
            float publicTrust = courts?.PublicTrustInJustice ?? 0.65f;
            profile.JudicialThroughputAndFairness = Math.Clamp(publicTrust - backlogDrain, 0.05f, 0.98f);

            // 5. Enforcement & Coercive Power
            float avgCompliance = 0.70f;
            if (provincial != null && provincial.Provinces.Count > 0)
            {
                float compSum = 0f;
                int pCount = 0;
                for (int i = 0; i < provincial.Provinces.Count; i++)
                {
                    if (provincial.Provinces[i].KingdomId == kingdomId)
                    {
                        compSum += provincial.Provinces[i].AdministrativeComplianceRate;
                        pCount++;
                    }
                }
                if (pCount > 0) avgCompliance = compSum / pCount;
            }
            profile.EnforcementCoercivePower = Math.Clamp(avgCompliance, 0.05f, 0.98f);

            // 6. Information Quality & Cadastre
            profile.InformationQualityAndCadastre = Math.Clamp(info?.GetInformationAccuracy(kingdomId, currentYear) ?? 0.40f, 0.05f, 0.98f);

            // 7. Communication Speed
            float speedQuality = (comms != null) ? (comms.RoadNetworkQualityMultiplier * 0.6f + comms.RiverTransitBonusMultiplier * 0.4f) / 1.5f : 0.60f;
            profile.CommunicationSpeed = Math.Clamp(speedQuality, 0.05f, 0.98f);

            // 8. Infrastructure Quality
            profile.InfrastructureQuality = Math.Clamp(services?.GetAverageInfrastructureCondition(kingdomId) ?? 0.50f, 0.05f, 0.98f);

            // 9. Crisis Response Readiness
            var granary = services?.GetService(kingdomId, 1, PublicServiceType.GranarySurplusReserve);
            float granaryFactor = granary != null ? granary.MaintenanceCondition : 0.40f;
            profile.CrisisResponseReadiness = Math.Clamp(granaryFactor, 0.05f, 0.98f);

            // 10. Anti-Corruption Integrity
            float avgCorruption = personnel?.GetAverageCorruption(kingdomId) ?? 0.20f;
            bool hasInspectorate = oversight?.IsReformActive(kingdomId, AdministrativeReformType.AntiCorruptionInspectorate) ?? false;
            float inspectorateBonus = hasInspectorate ? 0.15f : 0f;
            profile.AntiCorruptionIntegrity = Math.Clamp((1.0f - avgCorruption) + inspectorateBonus, 0.05f, 0.98f);

            // 11. Institutional Memory
            float archiveHealth = 1.0f;
            var census = info?.GetCensus(kingdomId, 1);
            if (census != null) archiveHealth = 1.0f - census.ArchiveDegradation;
            profile.InstitutionalMemory = Math.Clamp(archiveHealth, 0.05f, 0.98f);

            // 12. Bureaucratic Meritocracy
            profile.BureaucraticMeritocracy = Math.Clamp(personnel?.GetMeritocracyRatio(kingdomId) ?? 0.25f, 0.05f, 0.98f);

            // Synthesis: Institutional Legitimacy Score
            profile.InstitutionalLegitimacyScore = Math.Clamp(
                (profile.LegalClarityAndRuleOfLaw * 0.25f) +
                (profile.JudicialThroughputAndFairness * 0.20f) +
                (profile.InfrastructureQuality * 0.20f) +
                (profile.AntiCorruptionIntegrity * 0.20f) +
                (profile.CrisisResponseReadiness * 0.15f),
                0.05f, 0.98f);

            // Synthesis: State Fragility Index (inverse of composite capacity + center-periphery tension)
            float fragilityBase = 1.0f - profile.CompositeCapacity;
            if (provincial != null && provincial.TotalRebellionsTriggered > 0)
            {
                fragilityBase += 0.15f;
            }
            profile.StateFragilityIndex = Math.Clamp(fragilityBase, 0.02f, 0.98f);

            return profile;
        }
    }
}
