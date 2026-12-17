using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Manages codified statutory law, customary legal traditions, legal pluralism,
    /// property rights protection, contract enforcement, and commercial predictability.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class LegalSystem
    {
        private readonly List<LegalStatuteRecord> _statutes = new(32);
        private uint _nextStatuteId = 1;

        public IReadOnlyList<LegalStatuteRecord> Statutes => _statutes;

        public LegalSystem()
        {
        }

        public void Clear()
        {
            _statutes.Clear();
            _nextStatuteId = 1;
        }

        public LegalStatuteRecord CodifyStatute(
            uint kingdomId,
            LegalDomain domain,
            LegalTradition tradition,
            string codeTitle,
            float severityFactor,
            float proceduralClarity,
            float propertyProtectionLevel,
            float enforcementRigidity,
            int enactedYear)
        {
            // If statute in this domain already exists for kingdom, update it
            for (int i = 0; i < _statutes.Count; i++)
            {
                if (_statutes[i].KingdomId == kingdomId && _statutes[i].Domain == domain)
                {
                    var existing = _statutes[i];
                    existing.Tradition = tradition;
                    existing.CodeTitle = codeTitle ?? existing.CodeTitle;
                    existing.SeverityFactor = Math.Clamp(severityFactor, 0.1f, 3.0f);
                    existing.ProceduralClarity = Math.Clamp(proceduralClarity, 0.05f, 1.0f);
                    existing.PropertyProtectionLevel = Math.Clamp(propertyProtectionLevel, 0.05f, 1.0f);
                    existing.EnforcementRigidity = Math.Clamp(enforcementRigidity, 0.05f, 1.0f);
                    existing.EnactedYear = enactedYear;
                    return existing;
                }
            }

            var statute = new LegalStatuteRecord(
                _nextStatuteId++,
                kingdomId,
                domain,
                tradition,
                codeTitle,
                Math.Clamp(severityFactor, 0.1f, 3.0f),
                Math.Clamp(proceduralClarity, 0.05f, 1.0f),
                Math.Clamp(propertyProtectionLevel, 0.05f, 1.0f),
                Math.Clamp(enforcementRigidity, 0.05f, 1.0f),
                enactedYear);

            _statutes.Add(statute);
            return statute;
        }

        public LegalStatuteRecord GetStatute(uint kingdomId, LegalDomain domain)
        {
            for (int i = 0; i < _statutes.Count; i++)
            {
                if (_statutes[i].KingdomId == kingdomId && _statutes[i].Domain == domain)
                    return _statutes[i];
            }
            return null;
        }

        /// <summary>
        /// Calculates overall property rights security (0.0 to 1.0).
        /// High protection secures land ownership, incentivizes capital improvement and long-term investment.
        /// </summary>
        public float GetPropertyRightsSecurity(uint kingdomId)
        {
            var propStatute = GetStatute(kingdomId, LegalDomain.PropertyRights);
            var landStatute = GetStatute(kingdomId, LegalDomain.WaterAndLandRights);

            float baseSecurity = 0.50f;
            if (propStatute != null)
            {
                baseSecurity = (propStatute.PropertyProtectionLevel * 0.6f) + (propStatute.ProceduralClarity * 0.4f);
            }
            if (landStatute != null)
            {
                baseSecurity = (baseSecurity * 0.7f) + (landStatute.PropertyProtectionLevel * 0.3f);
            }

            return Math.Clamp(baseSecurity, 0.05f, 0.98f);
        }

        /// <summary>
        /// Calculates contract enforcement predictability (0.0 to 1.0).
        /// Strong statutory enforcement reduces commercial disputes and defaults.
        /// </summary>
        public float GetContractEnforcementPredictability(uint kingdomId)
        {
            var commStatute = GetStatute(kingdomId, LegalDomain.CommercialContracts);
            var debtStatute = GetStatute(kingdomId, LegalDomain.DebtAndCredit);

            float predictability = 0.45f;
            if (commStatute != null)
            {
                predictability = (commStatute.ProceduralClarity * 0.5f) + (commStatute.EnforcementRigidity * 0.5f);
            }
            if (debtStatute != null)
            {
                predictability = (predictability * 0.7f) + (debtStatute.ProceduralClarity * 0.3f);
            }

            return Math.Clamp(predictability, 0.05f, 0.98f);
        }

        /// <summary>
        /// Transaction cost penalty applied to market and trade operations (0.05 to 0.40).
        /// Low predictability and high arbitrary severity impose heavy risk premiums.
        /// </summary>
        public float ComputeCommercialTransactionCost(uint kingdomId)
        {
            float predictability = GetContractEnforcementPredictability(kingdomId);
            float propertySecurity = GetPropertyRightsSecurity(kingdomId);

            float avgSecurity = (predictability + propertySecurity) * 0.5f;
            // High security -> low transaction cost (e.g., 0.05); low security -> high cost (e.g., 0.35)
            return Math.Clamp(0.35f - (avgSecurity * 0.30f), 0.05f, 0.40f);
        }

        /// <summary>
        /// Resolves legal pluralism tension when traditional customary law clashes with royal statutory decrees.
        /// Returns cohesion factor (0.0 to 1.0).
        /// </summary>
        public float EvaluateLegalPluralismHarmonization(uint kingdomId)
        {
            int codifiedCount = 0;
            int customaryCount = 0;
            int religiousCount = 0;

            for (int i = 0; i < _statutes.Count; i++)
            {
                if (_statutes[i].KingdomId != kingdomId) continue;
                switch (_statutes[i].Tradition)
                {
                    case LegalTradition.CodifiedStatutory:
                    case LegalTradition.AutocraticDecree:
                        codifiedCount++;
                        break;
                    case LegalTradition.CustomaryCommon:
                        customaryCount++;
                        break;
                    case LegalTradition.ReligiousSacred:
                        religiousCount++;
                        break;
                }
            }

            int total = codifiedCount + customaryCount + religiousCount;
            if (total == 0) return 0.50f;

            // Coherent single-tradition legal regimes have higher harmonization;
            // deep splits create jurisdictional conflicts unless harmonized.
            float maxTradition = Math.Max(codifiedCount, Math.Max(customaryCount, religiousCount));
            float uniformity = maxTradition / total;

            return Math.Clamp(0.40f + (uniformity * 0.55f), 0.20f, 0.95f);
        }
    }
}
