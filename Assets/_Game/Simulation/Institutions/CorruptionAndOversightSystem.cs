using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Models causal bureaucratic corruption, venality, extortion,
    /// royal anti-corruption audits, asset forfeiture, and administrative reforms.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class CorruptionAndOversightSystem
    {
        private readonly List<AuditRecord> _audits = new(16);
        private readonly List<ActiveAdministrativeReformRecord> _reforms = new(16);
        private uint _nextAuditId = 1;
        private uint _nextReformId = 1;

        public IReadOnlyList<AuditRecord> Audits => _audits;
        public IReadOnlyList<ActiveAdministrativeReformRecord> Reforms => _reforms;

        public float TotalAssetsSeizedDeben { get; set; }
        public int TotalAuditsConducted { get; set; }
        public int TotalCorruptOfficialsUncovered { get; set; }

        public CorruptionAndOversightSystem()
        {
        }

        public void Clear()
        {
            _audits.Clear();
            _reforms.Clear();
            _nextAuditId = 1;
            _nextReformId = 1;
            TotalAssetsSeizedDeben = 0f;
            TotalAuditsConducted = 0;
            TotalCorruptOfficialsUncovered = 0;
        }

        public AuditRecord DispatchAudit(
            uint kingdomId,
            uint targetInstitutionId,
            uint auditorOfficialId,
            int durationDays = 60)
        {
            var audit = new AuditRecord(
                _nextAuditId++,
                kingdomId,
                targetInstitutionId,
                auditorOfficialId,
                Math.Max(10, durationDays));

            _audits.Add(audit);
            return audit;
        }

        public ActiveAdministrativeReformRecord EnactReform(
            uint kingdomId,
            AdministrativeReformType reformType,
            float monthlyBudgetCostDeben,
            int enactedYear)
        {
            for (int i = 0; i < _reforms.Count; i++)
            {
                if (_reforms[i].KingdomId == kingdomId && _reforms[i].ReformType == reformType)
                {
                    var existing = _reforms[i];
                    existing.MonthlyBudgetCostDeben = monthlyBudgetCostDeben;
                    return existing;
                }
            }

            // Bureaucratic resistance starts high for meritocracy & anti-corruption
            float resistance = reformType switch
            {
                AdministrativeReformType.AntiCorruptionInspectorate => 0.65f,
                AdministrativeReformType.CivilServiceMeritocracy => 0.70f,
                AdministrativeReformType.CentralizedLandCadastre => 0.50f,
                AdministrativeReformType.JudicialSeparationOfPowers => 0.60f,
                _ => 0.35f
            };

            var reform = new ActiveAdministrativeReformRecord(
                _nextReformId++,
                kingdomId,
                reformType,
                implementationProgress: 0.05f,
                bureaucraticResistance: resistance,
                monthlyBudgetCostDeben: Math.Max(0.5f, monthlyBudgetCostDeben),
                enactedYear: enactedYear);

            _reforms.Add(reform);
            return reform;
        }

        public bool IsReformActive(uint kingdomId, AdministrativeReformType reformType)
        {
            for (int i = 0; i < _reforms.Count; i++)
            {
                if (_reforms[i].KingdomId == kingdomId && _reforms[i].ReformType == reformType)
                    return _reforms[i].IsFullyImplemented || _reforms[i].ImplementationProgress >= 0.80f;
            }
            return false;
        }

        /// <summary>
        /// Monthly step: progresses ongoing audits, executes asset seizures,
        /// and advances structural reforms against bureaucratic friction.
        /// Zero managed allocations.
        /// </summary>
        public void StepMonthly(
            uint kingdomId,
            IList<AdministrativeInstitutionRecord> institutions,
            AdministrativePersonnelSystem personnel)
        {
            // 1. Process audits
            for (int i = 0; i < _audits.Count; i++)
            {
                var a = _audits[i];
                if (a.KingdomId != kingdomId || a.IsCompleted) continue;

                a.DaysRemaining -= 30;
                if (a.DaysRemaining <= 0)
                {
                    CompleteAudit(a, institutions, personnel);
                }
            }

            // 2. Advance active reforms
            for (int i = 0; i < _reforms.Count; i++)
            {
                var r = _reforms[i];
                if (r.KingdomId != kingdomId || r.IsFullyImplemented) continue;

                // Progress slowed by bureaucratic resistance, accelerated by budget
                float progressStep = (0.05f / (1.0f + r.BureaucraticResistance)) * (r.MonthlyBudgetCostDeben / 2.0f);
                r.ImplementationProgress = Math.Clamp(r.ImplementationProgress + progressStep, 0f, 1.0f);

                // Resistance erodes gradually as reform becomes entrenched
                r.BureaucraticResistance = Math.Clamp(r.BureaucraticResistance - 0.02f, 0.05f, 1.0f);

                if (r.ImplementationProgress >= 1.0f)
                {
                    r.IsFullyImplemented = true;
                }
            }
        }

        private void CompleteAudit(
            AuditRecord a,
            IList<AdministrativeInstitutionRecord> institutions,
            AdministrativePersonnelSystem personnel)
        {
            a.IsCompleted = true;
            TotalAuditsConducted++;

            // Find institution
            AdministrativeInstitutionRecord targetInst = null;
            if (institutions != null)
            {
                for (int i = 0; i < institutions.Count; i++)
                {
                    if (institutions[i].InstitutionId == a.TargetInstitutionId)
                    {
                        targetInst = institutions[i];
                        break;
                    }
                }
            }

            float instCorruption = targetInst != null ? targetInst.CorruptionRate : 0.25f;

            // Find auditor official if present
            float auditorIntegrity = 0.80f;
            if (personnel != null)
            {
                for (int i = 0; i < personnel.Officials.Count; i++)
                {
                    if (personnel.Officials[i].OfficialId == a.AuditorOfficialId)
                    {
                        auditorIntegrity = 1.0f - personnel.Officials[i].CorruptionTemptation;
                        break;
                    }
                }
            }

            // If auditor is bribed, verdict is falsely clean
            if (auditorIntegrity < 0.35f && instCorruption > 0.30f)
            {
                a.Verdict = AuditVerdict.Clean;
                return;
            }

            if (instCorruption >= 0.50f)
            {
                a.Verdict = AuditVerdict.GrossTreasonCorruption;
                a.UncoveredEmbezzlementDeben = 150f + (instCorruption * 300f);
                a.SeizedAssetsDeben = a.UncoveredEmbezzlementDeben * 0.70f;
                TotalCorruptOfficialsUncovered += 3;

                if (targetInst != null)
                {
                    targetInst.CorruptionRate = Math.Clamp(targetInst.CorruptionRate - 0.30f, 0.05f, 1.0f);
                }
            }
            else if (instCorruption >= 0.25f)
            {
                a.Verdict = AuditVerdict.MajorEmbezzlement;
                a.UncoveredEmbezzlementDeben = 60f + (instCorruption * 150f);
                a.SeizedAssetsDeben = a.UncoveredEmbezzlementDeben * 0.50f;
                TotalCorruptOfficialsUncovered += 1;

                if (targetInst != null)
                {
                    targetInst.CorruptionRate = Math.Clamp(targetInst.CorruptionRate - 0.15f, 0.05f, 1.0f);
                }
            }
            else if (instCorruption >= 0.10f)
            {
                a.Verdict = AuditVerdict.MinorDiscrepancy;
                a.UncoveredEmbezzlementDeben = 20f;
                a.SeizedAssetsDeben = 10f;
            }
            else
            {
                a.Verdict = AuditVerdict.Clean;
            }

            TotalAssetsSeizedDeben += a.SeizedAssetsDeben;
        }
    }
}
