using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Simulates the judicial apparatus, courts, magistrates, case filing,
    /// evidence evaluation, hearing backlogs, verdicts, appeals, and procedural justice.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class CourtAndJusticeSystem
    {
        private readonly List<CourtCaseRecord> _cases = new(64);
        private uint _nextCaseId = 1;

        public IReadOnlyList<CourtCaseRecord> Cases => _cases;

        public int TotalCasesResolved { get; set; }
        public int TotalWrongfulConvictions { get; set; }
        public int TotalAppealsHeard { get; set; }
        public float PublicTrustInJustice { get; set; } = 0.70f;

        public CourtAndJusticeSystem()
        {
        }

        public void Clear()
        {
            _cases.Clear();
            _nextCaseId = 1;
            TotalCasesResolved = 0;
            TotalWrongfulConvictions = 0;
            TotalAppealsHeard = 0;
            PublicTrustInJustice = 0.70f;
        }

        public CourtCaseRecord FileCase(
            uint kingdomId,
            uint settlementId,
            LegalDomain domain,
            CourtJurisdictionType jurisdiction,
            uint plaintiffCohortId,
            uint defendantCohortId,
            float claimValueDeben,
            EvidenceType primaryEvidence,
            float evidenceStrength,
            int currentYear)
        {
            var caseRecord = new CourtCaseRecord(
                _nextCaseId++,
                kingdomId,
                settlementId,
                domain,
                jurisdiction,
                plaintiffCohortId,
                defendantCohortId,
                claimValueDeben,
                primaryEvidence,
                Math.Clamp(evidenceStrength, 0.05f, 1.0f),
                currentYear);

            _cases.Add(caseRecord);
            return caseRecord;
        }

        public int GetBacklogCount(uint kingdomId)
        {
            int count = 0;
            for (int i = 0; i < _cases.Count; i++)
            {
                if (_cases[i].KingdomId == kingdomId && !_cases[i].IsResolved)
                    count++;
            }
            return count;
        }

        public float GetAverageDaysInProcess(uint kingdomId)
        {
            int sum = 0;
            int count = 0;
            for (int i = 0; i < _cases.Count; i++)
            {
                if (_cases[i].KingdomId == kingdomId)
                {
                    sum += _cases[i].DaysInProcess;
                    count++;
                }
            }
            return count > 0 ? (float)sum / count : 0f;
        }

        /// <summary>
        /// Monthly judicial step: progresses active cases through investigation, hearing, and verdict.
        /// Zero managed allocations.
        /// </summary>
        public void StepMonthly(uint kingdomId, float judicialIntegrity, float proceduralCapacity)
        {
            float integrity = Math.Clamp(judicialIntegrity, 0.10f, 0.99f);
            float capacity = Math.Clamp(proceduralCapacity, 0.10f, 2.0f);
            int resolvedThisMonth = 0;

            for (int i = 0; i < _cases.Count; i++)
            {
                var c = _cases[i];
                if (c.KingdomId != kingdomId || c.IsResolved) continue;

                c.DaysInProcess += 30;

                // Threshold days required to resolve depends on jurisdiction & backlog
                int requiredDays = c.Jurisdiction switch
                {
                    CourtJurisdictionType.LocalMagistrate => 30,
                    CourtJurisdictionType.CommercialTribunal => 60,
                    CourtJurisdictionType.ProvincialCourt => 90,
                    CourtJurisdictionType.ReligiousEcclesiasticalCourt => 90,
                    CourtJurisdictionType.RoyalHighCourt => 180,
                    _ => 60
                };

                // High capacity accelerates resolution
                if (c.DaysInProcess >= (int)(requiredDays / capacity))
                {
                    ResolveCase(c, integrity);
                    resolvedThisMonth++;
                }
            }

            // Update public trust in justice
            int backlog = GetBacklogCount(kingdomId);
            float backlogPenalty = Math.Clamp(backlog * 0.005f, 0f, 0.25f);
            float integrityBonus = (integrity - 0.50f) * 0.10f;
            PublicTrustInJustice = Math.Clamp(PublicTrustInJustice + integrityBonus - backlogPenalty, 0.10f, 0.95f);
        }

        private void ResolveCase(CourtCaseRecord c, float integrity)
        {
            c.IsResolved = true;
            TotalCasesResolved++;

            // Verdict based on evidence strength modified by judicial corruption/integrity
            float convictionChance = c.EvidenceStrength;

            // In low-integrity courts, random corruption or bias affects outcomes
            if (integrity < 0.50f)
            {
                // In corrupt courts, judicial bias and extortion drive arbitrary convictions
                float corruptionBias = (0.50f - integrity) * 1.1f;
                convictionChance = Math.Clamp(c.EvidenceStrength + corruptionBias, 0f, 1f);
            }

            if (convictionChance >= 0.55f)
            {
                c.Verdict = CaseVerdictType.Convicted;
                c.Punishment = DeterminePunishment(c.Domain, c.ClaimValueDeben);
                c.CompensationAwardedDeben = c.ClaimValueDeben * (0.8f + (integrity * 0.2f));

                // Wrongful judgment detection: weak evidence convicted due to low integrity
                if (c.EvidenceStrength < 0.35f && integrity < 0.60f)
                {
                    c.IsWrongfulJudgment = true;
                    TotalWrongfulConvictions++;
                }
            }
            else if (convictionChance <= 0.30f)
            {
                c.Verdict = CaseVerdictType.Acquitted;
                c.Punishment = PunishmentType.None;
            }
            else
            {
                c.Verdict = CaseVerdictType.Settled;
                c.Punishment = PunishmentType.FineRestitution;
                c.CompensationAwardedDeben = c.ClaimValueDeben * 0.5f;
            }

            // Appeal check: high-value cases or wrongful convictions appeal to Royal High Court
            if (!c.WasAppealed && c.Jurisdiction != CourtJurisdictionType.RoyalHighCourt && (c.ClaimValueDeben >= 100f || c.IsWrongfulJudgment))
            {
                c.WasAppealed = true;
                c.Jurisdiction = CourtJurisdictionType.RoyalHighCourt;
                c.IsResolved = false; // Send back to royal court docket
                TotalAppealsHeard++;
            }
        }

        private PunishmentType DeterminePunishment(LegalDomain domain, float valueDeben)
        {
            switch (domain)
            {
                case LegalDomain.CriminalJustice:
                    if (valueDeben >= 200f) return PunishmentType.ExecutionCapital;
                    if (valueDeben >= 50f) return PunishmentType.EnslavementBondage;
                    return PunishmentType.CorporealPunishment;

                case LegalDomain.PublicOrderAndTreason:
                    return PunishmentType.ExecutionCapital;

                case LegalDomain.CommercialContracts:
                case LegalDomain.DebtAndCredit:
                case LegalDomain.PropertyRights:
                    if (valueDeben >= 300f) return PunishmentType.EnslavementBondage;
                    return PunishmentType.FineRestitution;

                default:
                    return PunishmentType.FineRestitution;
            }
        }
    }
}
