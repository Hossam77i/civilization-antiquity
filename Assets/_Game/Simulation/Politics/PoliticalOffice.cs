using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Formal government office conferring administrative, judicial, or military authority.
    /// Staffed by an individual agent whose faction affiliation and competence shape state governance.
    /// </summary>
    public sealed class PoliticalOffice
    {
        public uint OfficeId { get; init; }
        public uint KingdomId { get; init; }
        public PoliticalOfficeType OfficeType { get; init; }
        public string Title { get; init; }
        public uint CurrentHolderAgentId { get; set; }
        public uint AffiliatedFactionId { get; set; }
        public float MonthlySalaryDeben { get; set; }
        public float CorruptionLeakageRate { get; set; } // 0.0 to 0.50 (graft percentage)
        public int TermDurationDays { get; init; }        // 0 = lifetime appointment
        public int DaysInOffice { get; set; }
        public bool IsVacant => CurrentHolderAgentId == 0;

        public PoliticalOffice(
            uint officeId,
            uint kingdomId,
            PoliticalOfficeType officeType,
            string title,
            float salaryDeben = 10f,
            int termDurationDays = 0)
        {
            OfficeId = officeId;
            KingdomId = kingdomId;
            OfficeType = officeType;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            CurrentHolderAgentId = 0;
            AffiliatedFactionId = 0;
            MonthlySalaryDeben = Math.Max(0f, salaryDeben);
            CorruptionLeakageRate = 0.05f;
            TermDurationDays = termDurationDays;
            DaysInOffice = 0;
        }

        public void Appoint(uint agentId, uint factionId, float initialCorruption = 0.05f)
        {
            CurrentHolderAgentId = agentId;
            AffiliatedFactionId = factionId;
            CorruptionLeakageRate = Math.Clamp(initialCorruption, 0.0f, 0.50f);
            DaysInOffice = 0;
        }

        public void Vacate()
        {
            CurrentHolderAgentId = 0;
            AffiliatedFactionId = 0;
            DaysInOffice = 0;
        }

        public void StepMonthly()
        {
            if (IsVacant) return;
            DaysInOffice += 30;
        }
    }
}
