using System;

namespace Game.Simulation.Health
{
    /// <summary>
    /// Tracks active epidemic transmission and clinical progression of a specific disease
    /// within a local settlement or military formation.
    /// Operates without heap allocations during daily and weekly progression ticks.
    /// </summary>
    public sealed class DiseaseOutbreakState
    {
        public uint OutbreakId { get; set; }
        public uint SettlementId { get; set; }
        public uint DiseaseId { get; set; }

        // Cohort Health Breakdown within Outbreak
        public uint ExposedCount { get; set; }
        public uint IncubatingCount { get; set; }
        public uint SymptomaticCount { get; set; }
        public uint RecoveringCount { get; set; }
        public uint ImmuneCount { get; set; }

        // Cumulative Historical Metrics
        public uint TotalFatalities { get; set; }
        public uint TotalRecoveries { get; set; }
        public uint TotalChronicImpairments { get; set; }
        public uint PeakSymptomatic { get; set; }
        public ushort DaysActive { get; set; }

        // Containment & Quarantine
        public bool IsQuarantined { get; set; }
        public float QuarantineEffectiveness { get; set; } // 0.0 to 1.0 (cuts contact transmission)
        public bool IsActive { get; set; }

        public DiseaseOutbreakState(
            uint outbreakId,
            uint settlementId,
            uint diseaseId,
            uint initialExposed,
            bool isQuarantined = false)
        {
            OutbreakId = outbreakId;
            SettlementId = settlementId;
            DiseaseId = diseaseId;
            ExposedCount = initialExposed;
            IncubatingCount = 0;
            SymptomaticCount = 0;
            RecoveringCount = 0;
            ImmuneCount = 0;
            TotalFatalities = 0;
            TotalRecoveries = 0;
            TotalChronicImpairments = 0;
            PeakSymptomatic = 0;
            DaysActive = 0;
            IsQuarantined = isQuarantined;
            QuarantineEffectiveness = isQuarantined ? 0.70f : 0.0f;
            IsActive = true;
        }

        public void IntroduceExposure(uint count)
        {
            if (count == 0) return;
            ExposedCount += count;
            IsActive = true;
        }

        /// <summary>
        /// Daily biological state transition progression.
        /// Exposed -> Incubating -> Symptomatic -> Recovering / Fatalities -> Immune / Healthy.
        /// </summary>
        public void StepDaily(
            DiseaseDefinition def,
            float medicalEfficacy,
            float remedyEfficacy,
            out uint dailyDeaths,
            out uint dailyRecovered,
            out uint dailyChronic)
        {
            dailyDeaths = 0;
            dailyRecovered = 0;
            dailyChronic = 0;

            if (!IsActive) return;

            DaysActive++;

            // 1. Exposed -> Incubating
            if (ExposedCount > 0)
            {
                uint movingToIncubation = Math.Max(1u, ExposedCount / 2);
                if (movingToIncubation > ExposedCount) movingToIncubation = ExposedCount;
                ExposedCount -= movingToIncubation;
                IncubatingCount += movingToIncubation;
            }

            // 2. Incubating -> Symptomatic
            if (IncubatingCount > 0)
            {
                ushort incDays = Math.Max((ushort)1, def.IncubationDays);
                uint movingToSymptomatic = (uint)Math.Ceiling((double)IncubatingCount / incDays);
                if (movingToSymptomatic > IncubatingCount) movingToSymptomatic = IncubatingCount;
                IncubatingCount -= movingToSymptomatic;
                SymptomaticCount += movingToSymptomatic;

                if (SymptomaticCount > PeakSymptomatic)
                {
                    PeakSymptomatic = SymptomaticCount;
                }
            }

            // 3. Symptomatic -> Resolution (Fatalities vs Recovering)
            if (SymptomaticCount > 0)
            {
                ushort infDays = Math.Max((ushort)1, def.InfectiousDays);
                uint resolvingToday = (uint)Math.Ceiling((double)SymptomaticCount / infDays);
                if (resolvingToday > SymptomaticCount) resolvingToday = SymptomaticCount;

                // Base case fatality mitigated by medical intervention and pharmaceutical remedies
                float effectiveFatality = def.CaseFatalityRate * (1.0f - (medicalEfficacy * 0.40f)) * (1.0f - (remedyEfficacy * 0.50f));
                effectiveFatality = Math.Clamp(effectiveFatality, 0.005f, 0.95f);

                uint fatalities = (uint)Math.Round(resolvingToday * effectiveFatality);
                if (fatalities > resolvingToday) fatalities = resolvingToday;
                uint survivors = resolvingToday - fatalities;

                SymptomaticCount -= resolvingToday;
                RecoveringCount += survivors;

                dailyDeaths = fatalities;
                TotalFatalities += fatalities;
            }

            // 4. Recovering -> Resolved (Immune or Chronically Impaired)
            if (RecoveringCount > 0)
            {
                uint recoveringToday = Math.Max(1u, RecoveringCount / 3);
                if (recoveringToday > RecoveringCount) recoveringToday = RecoveringCount;
                RecoveringCount -= recoveringToday;

                float chronicRate = def.ChronicImpairmentRate * (1.0f - (medicalEfficacy * 0.30f));
                uint chronic = (uint)Math.Round(recoveringToday * chronicRate);
                if (chronic > recoveringToday) chronic = recoveringToday;
                uint healthyImmune = recoveringToday - chronic;

                dailyRecovered = healthyImmune;
                dailyChronic = chronic;

                TotalRecoveries += healthyImmune;
                TotalChronicImpairments += chronic;

                if (def.ImmunityDurationDays > 0)
                {
                    ImmuneCount += healthyImmune;
                }
            }

            // 5. Immunity Decay
            if (ImmuneCount > 0 && def.ImmunityDurationDays > 0)
            {
                uint decayingImmunity = (uint)Math.Ceiling((double)ImmuneCount / def.ImmunityDurationDays);
                if (decayingImmunity > ImmuneCount) decayingImmunity = ImmuneCount;
                ImmuneCount -= decayingImmunity;
            }

            // Check if outbreak has burned out
            if (ExposedCount == 0 && IncubatingCount == 0 && SymptomaticCount == 0 && RecoveringCount == 0)
            {
                IsActive = false;
            }
        }
    }
}
