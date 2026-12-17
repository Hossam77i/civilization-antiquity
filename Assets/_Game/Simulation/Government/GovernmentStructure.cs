using System;

namespace Game.Simulation.Government
{
    /// <summary>
    /// Configuration defining how sovereign authority, administration, and command are organized.
    /// Dictates baseline legitimacy, administrative reach, corruption resistance, and overload thresholds.
    /// Data-driven definition; never hardcoded to a modern ministry paradigm.
    /// </summary>
    public sealed class GovernmentStructure
    {
        public GovernmentStructureType StructureType { get; init; }
        public string Name { get; init; }
        public float BaselineLegitimacy { get; init; }              // 0.0 to 1.0
        public float BaselineCorruptionResistance { get; init; }    // 0.0 to 1.0
        public float MaxAdministrativeReachKm { get; init; }        // Distance decay threshold for provinces
        public float AdministrativeOverloadThreshold { get; init; } // Max citizens per official before overload penalty
        public float CentralizationIndex { get; init; }             // 1.0 = absolute autocracy, 0.4 = oligarchic council

        public GovernmentStructure(
            GovernmentStructureType structureType,
            string name,
            float baselineLegitimacy,
            float corruptionResistance,
            float maxReachKm,
            float overloadThreshold,
            float centralizationIndex)
        {
            StructureType = structureType;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            BaselineLegitimacy = Math.Clamp(baselineLegitimacy, 0.0f, 1.0f);
            BaselineCorruptionResistance = Math.Clamp(corruptionResistance, 0.0f, 1.0f);
            MaxAdministrativeReachKm = Math.Max(50f, maxReachKm);
            AdministrativeOverloadThreshold = Math.Max(100f, overloadThreshold);
            CentralizationIndex = Math.Clamp(centralizationIndex, 0.0f, 1.0f);
        }

        public static GovernmentStructure CreateBronzeAgePalaceMonarchy() => new(
            GovernmentStructureType.CentralizedPalaceMonarchy,
            "Pharaonic Divine Palace Administration",
            baselineLegitimacy: 0.85f,
            corruptionResistance: 0.70f,
            maxReachKm: 450f,
            overloadThreshold: 1500f,
            centralizationIndex: 0.95f);

        public static GovernmentStructure CreateAegeanWanaxKingdom() => new(
            GovernmentStructureType.CityStateCouncil,
            "Mycenaean Wanax & Lawagetas Citadel",
            baselineLegitimacy: 0.80f,
            corruptionResistance: 0.65f,
            maxReachKm: 250f,
            overloadThreshold: 1000f,
            centralizationIndex: 0.80f);

        public static GovernmentStructure CreateTempleState() => new(
            GovernmentStructureType.TempleState,
            "Sacred Temple Estate Ensi",
            baselineLegitimacy: 0.90f,
            corruptionResistance: 0.80f,
            maxReachKm: 200f,
            overloadThreshold: 1200f,
            centralizationIndex: 0.75f);
    }
}
