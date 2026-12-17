using System;
using System.Collections.Generic;

namespace Game.Simulation.Institutions
{
    /// <summary>
    /// Manages civil servants, scribes, magistrates, tax assessors, and provincial governors.
    /// Simulates recruitment, competence, loyalty, corruption temptation, salary payment,
    /// promotion ladders, and bureaucratic professionalization.
    /// Operates under strict simulation purity: 0 UnityEngine references, 0 heap allocations during steady-state ticks.
    /// </summary>
    public sealed class AdministrativePersonnelSystem
    {
        private readonly List<CivilServantRecord> _officials = new(64);
        private uint _nextOfficialId = 1;

        public IReadOnlyList<CivilServantRecord> Officials => _officials;

        public int TotalPromotions { get; set; }
        public int TotalDismissals { get; set; }
        public float SalaryArrearsDebtDeben { get; set; }

        public AdministrativePersonnelSystem()
        {
        }

        public void Clear()
        {
            _officials.Clear();
            _nextOfficialId = 1;
            TotalPromotions = 0;
            TotalDismissals = 0;
            SalaryArrearsDebtDeben = 0f;
        }

        public CivilServantRecord AppointOfficial(
            uint kingdomId,
            uint settlementId,
            string name,
            AdministrativeRank rank,
            InstitutionCategory category,
            AppointmentMechanism appointmentType,
            float competence,
            float loyalty,
            float corruptionTemptation,
            float salaryDeben)
        {
            var official = new CivilServantRecord(
                _nextOfficialId++,
                kingdomId,
                settlementId,
                name,
                rank,
                category,
                appointmentType,
                Math.Clamp(competence, 0.05f, 1.0f),
                Math.Clamp(loyalty, 0.05f, 1.0f),
                Math.Clamp(corruptionTemptation, 0.0f, 1.0f),
                Math.Max(0.5f, salaryDeben),
                tenureYears: 0);

            _officials.Add(official);
            return official;
        }

        public void DismissOfficial(uint officialId)
        {
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].OfficialId == officialId && !_officials[i].IsDismissed)
                {
                    _officials[i].IsDismissed = true;
                    TotalDismissals++;
                    break;
                }
            }
        }

        public void PromoteOfficial(uint officialId)
        {
            for (int i = 0; i < _officials.Count; i++)
            {
                var off = _officials[i];
                if (off.OfficialId == officialId && !off.IsDismissed)
                {
                    if (off.Rank < AdministrativeRank.GrandVizierMinister)
                    {
                        off.Rank = (AdministrativeRank)((byte)off.Rank + 1);
                        off.SalaryDeben *= 1.5f;
                        off.Loyalty = Math.Clamp(off.Loyalty + 0.10f, 0.1f, 1.0f);
                        TotalPromotions++;
                    }
                    break;
                }
            }
        }

        public float GetAverageCompetence(uint kingdomId)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].KingdomId == kingdomId && !_officials[i].IsDismissed)
                {
                    sum += _officials[i].Competence;
                    count++;
                }
            }
            return count > 0 ? sum / count : 0.50f;
        }

        public float GetAverageLoyalty(uint kingdomId)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].KingdomId == kingdomId && !_officials[i].IsDismissed)
                {
                    sum += _officials[i].Loyalty;
                    count++;
                }
            }
            return count > 0 ? sum / count : 0.50f;
        }

        public float GetAverageCorruption(uint kingdomId)
        {
            float sum = 0f;
            int count = 0;
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].KingdomId == kingdomId && !_officials[i].IsDismissed)
                {
                    sum += _officials[i].CorruptionTemptation;
                    count++;
                }
            }
            return count > 0 ? sum / count : 0.20f;
        }

        public float GetMeritocracyRatio(uint kingdomId)
        {
            int meritCount = 0;
            int activeCount = 0;
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].KingdomId == kingdomId && !_officials[i].IsDismissed)
                {
                    activeCount++;
                    if (_officials[i].AppointmentType == AppointmentMechanism.BureaucraticMeritExam)
                        meritCount++;
                }
            }
            return activeCount > 0 ? (float)meritCount / activeCount : 0.20f;
        }

        public float CalculateTotalMonthlyPayroll(uint kingdomId)
        {
            float total = 0f;
            for (int i = 0; i < _officials.Count; i++)
            {
                if (_officials[i].KingdomId == kingdomId && !_officials[i].IsDismissed)
                {
                    total += _officials[i].SalaryDeben;
                }
            }
            return total;
        }

        /// <summary>
        /// Annual step: updates tenure, applies salary payment effects or arrears,
        /// and simulates minor embezzlement leakages.
        /// Zero managed allocations.
        /// </summary>
        public void StepAnnual(uint kingdomId, bool salariesFullyPaid)
        {
            for (int i = 0; i < _officials.Count; i++)
            {
                var off = _officials[i];
                if (off.KingdomId != kingdomId || off.IsDismissed) continue;

                off.TenureYears++;

                // Experience gains
                if (off.Competence < 0.95f)
                {
                    off.Competence = Math.Clamp(off.Competence + 0.01f, 0.05f, 0.98f);
                }

                if (!salariesFullyPaid)
                {
                    // Unpaid officials lose loyalty and their corruption surges
                    off.Loyalty = Math.Clamp(off.Loyalty - 0.15f, 0.05f, 1.0f);
                    off.CorruptionTemptation = Math.Clamp(off.CorruptionTemptation + 0.20f, 0.0f, 0.95f);
                }
                else
                {
                    // Paid on time improves stability
                    off.Loyalty = Math.Clamp(off.Loyalty + 0.02f, 0.05f, 1.0f);
                }

                // If corruption is high, official skims wealth into personal coffers
                if (off.CorruptionTemptation > 0.35f)
                {
                    int skim = (int)(off.SalaryDeben * off.CorruptionTemptation * 2f);
                    off.EmbezzledTotalDeben += skim;
                }
            }
        }
    }
}
