using System;
using System.Runtime.InteropServices;

namespace Game.Simulation.Government
{
    /// <summary>
    /// Multidimensional state capacity profile for a sovereign polity.
    /// Captures the true institutional, administrative, and infrastructural capability of the state.
    /// Free of magic numbers: emerges dynamically from real human capital, funding, reach, and stability.
    /// Compact 32-byte struct layout; zero heap allocations.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct StateCapacity
    {
        public float AdministrativeCapacity;  // Record keeping, survey accuracy, reach
        public float FiscalCapacity;          // Tax assessment accuracy, collection enforcement, revenue stability
        public float MilitaryCapacity;        // Armed readiness, weapon equip ratio, officer leadership
        public float EconomicCapacity;        // Market integration, low transaction costs, commercial security
        public float EducationalCapacity;     // Scribal training output, apprentice mentoring throughput
        public float KnowledgeCapacity;       // Research project progression, technological prototyping
        public float InfrastructureCapacity;  // Canal network integrity, road transport efficiency, granary storage
        public float DiplomaticCapacity;      // Treaty reliability, foreign prestige, foreign expert attraction

        public float OverallScore =>
            (AdministrativeCapacity +
             FiscalCapacity +
             MilitaryCapacity +
             EconomicCapacity +
             EducationalCapacity +
             KnowledgeCapacity +
             InfrastructureCapacity +
             DiplomaticCapacity) / 8.0f;

        public static StateCapacity CreateDefault(float baseline = 0.5f) => new()
        {
            AdministrativeCapacity = baseline,
            FiscalCapacity = baseline,
            MilitaryCapacity = baseline,
            EconomicCapacity = baseline,
            EducationalCapacity = baseline,
            KnowledgeCapacity = baseline,
            InfrastructureCapacity = baseline,
            DiplomaticCapacity = baseline
        };

        public void ClampAll(float min = 0.0f, float max = 2.0f)
        {
            AdministrativeCapacity = Math.Clamp(AdministrativeCapacity, min, max);
            FiscalCapacity = Math.Clamp(FiscalCapacity, min, max);
            MilitaryCapacity = Math.Clamp(MilitaryCapacity, min, max);
            EconomicCapacity = Math.Clamp(EconomicCapacity, min, max);
            EducationalCapacity = Math.Clamp(EducationalCapacity, min, max);
            KnowledgeCapacity = Math.Clamp(KnowledgeCapacity, min, max);
            InfrastructureCapacity = Math.Clamp(InfrastructureCapacity, min, max);
            DiplomaticCapacity = Math.Clamp(DiplomaticCapacity, min, max);
        }
    }
}
