using System;
using System.Collections.Generic;

namespace Game.Simulation.Health
{
    /// <summary>
    /// Data-driven definition of a disease, pathogen, or injury syndrome.
    /// Free of arbitrary scalar constants; behavior emerges from causal environmental,
    /// epidemiological, nutritional, and sanitation parameters.
    /// </summary>
    public sealed class DiseaseDefinition
    {
        public uint DiseaseId { get; init; }
        public string Name { get; init; }
        public DiseaseClass Class { get; init; }
        public DiseaseTransmissionRoute TransmissionRoute { get; init; }

        // Biological Progression Timing
        public ushort IncubationDays { get; init; }
        public ushort InfectiousDays { get; init; }
        public float BaseTransmissionRate { get; init; }     // Base transmission probability per contact/day
        public float CaseFatalityRate { get; init; }            // Baseline mortality without medical intervention
        public float ChronicImpairmentRate { get; init; }       // Probability of permanent disability upon recovery
        public ushort ImmunityDurationDays { get; init; }       // 0 = no durable immunity; >0 = acquired immunity

        // Environmental & Municipal Sensitivities
        public float WaterStressSensitivity { get; init; }     // Multiplier applied under municipal water stress
        public float OvercrowdingSensitivity { get; init; }    // Multiplier applied under high urban housing density
        public float SanitationSensitivity { get; init; }      // Mitigation factor achieved through high sanitation
        public float NutritionSensitivity { get; init; }       // Multiplier applied under caloric or dietary stress
        public float TemperatureSensitivity { get; init; }     // Seasonality: >0 prefers warmth, <0 prefers cold
        public float VectorMarshSensitivity { get; init; }     // Multiplier near marshlands, standing water, or inundation

        // Medical Target
        public uint RequiredRemedyId { get; init; }            // 0 if no specific pharmaceutical remedy known
        public ushort HistoricalEraGate { get; init; }

        public DiseaseDefinition(
            uint diseaseId,
            string name,
            DiseaseClass diseaseClass,
            DiseaseTransmissionRoute transmissionRoute,
            ushort incubationDays,
            ushort infectiousDays,
            float baseTransmissionRate,
            float caseFatalityRate,
            float chronicImpairmentRate = 0.05f,
            ushort immunityDurationDays = 0,
            float waterStressSensitivity = 1.0f,
            float overcrowdingSensitivity = 1.0f,
            float sanitationSensitivity = 1.0f,
            float nutritionSensitivity = 1.0f,
            float temperatureSensitivity = 0.0f,
            float vectorMarshSensitivity = 0.0f,
            uint requiredRemedyId = 0,
            ushort eraGate = 0)
        {
            DiseaseId = diseaseId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Class = diseaseClass;
            TransmissionRoute = transmissionRoute;
            IncubationDays = Math.Max((ushort)1, incubationDays);
            InfectiousDays = Math.Max((ushort)1, infectiousDays);
            BaseTransmissionRate = Math.Clamp(baseTransmissionRate, 0.001f, 1.0f);
            CaseFatalityRate = Math.Clamp(caseFatalityRate, 0.0f, 1.0f);
            ChronicImpairmentRate = Math.Clamp(chronicImpairmentRate, 0.0f, 1.0f);
            ImmunityDurationDays = immunityDurationDays;
            WaterStressSensitivity = Math.Max(0.0f, waterStressSensitivity);
            OvercrowdingSensitivity = Math.Max(0.0f, overcrowdingSensitivity);
            SanitationSensitivity = Math.Max(0.0f, sanitationSensitivity);
            NutritionSensitivity = Math.Max(0.0f, nutritionSensitivity);
            TemperatureSensitivity = Math.Clamp(temperatureSensitivity, -2.0f, 2.0f);
            VectorMarshSensitivity = Math.Max(0.0f, vectorMarshSensitivity);
            RequiredRemedyId = requiredRemedyId;
            HistoricalEraGate = eraGate;
        }

        #region Historical Presets Registry

        public const uint DysenteryId = 1;
        public const uint MalariaCampFeverId = 2;
        public const uint OphthalmiaTrachomaId = 3;
        public const uint BronchialEpidemicId = 4;
        public const uint ScurvyMalnutritionId = 5;
        public const uint BattlefieldWoundSepsisId = 6;

        public static DiseaseDefinition CreateDysentery()
        {
            return new DiseaseDefinition(
                DysenteryId,
                "Amoebic & Bacillary Dysentery",
                DiseaseClass.Waterborne,
                DiseaseTransmissionRoute.Waterborne,
                incubationDays: 4,
                infectiousDays: 14,
                baseTransmissionRate: 0.15f,
                caseFatalityRate: 0.14f,
                chronicImpairmentRate: 0.04f,
                immunityDurationDays: 60,
                waterStressSensitivity: 3.0f,
                overcrowdingSensitivity: 1.5f,
                sanitationSensitivity: 2.5f,
                nutritionSensitivity: 1.8f,
                temperatureSensitivity: 0.5f,
                vectorMarshSensitivity: 0.2f,
                requiredRemedyId: 1 // WillowBarkInfusion
            );
        }

        public static DiseaseDefinition CreateMalariaCampFever()
        {
            return new DiseaseDefinition(
                MalariaCampFeverId,
                "Malaria & Camp Marsh Fever",
                DiseaseClass.VectorBorne,
                DiseaseTransmissionRoute.VectorBorne,
                incubationDays: 10,
                infectiousDays: 28,
                baseTransmissionRate: 0.12f,
                caseFatalityRate: 0.09f,
                chronicImpairmentRate: 0.22f, // Recurring splenomegaly / weakness
                immunityDurationDays: 180,
                waterStressSensitivity: 0.5f,
                overcrowdingSensitivity: 1.2f,
                sanitationSensitivity: 1.2f,
                nutritionSensitivity: 1.5f,
                temperatureSensitivity: 1.2f, // Peaks in hot Akhet/Shemu
                vectorMarshSensitivity: 3.5f, // Severe in delta/marshland
                requiredRemedyId: 2 // HerbalFeverTincture
            );
        }

        public static DiseaseDefinition CreateOphthalmiaTrachoma()
        {
            return new DiseaseDefinition(
                OphthalmiaTrachomaId,
                "Ophthalmia & Trachomatous Infection",
                DiseaseClass.Infectious,
                DiseaseTransmissionRoute.DirectContact,
                incubationDays: 7,
                infectiousDays: 45,
                baseTransmissionRate: 0.10f,
                caseFatalityRate: 0.01f,
                chronicImpairmentRate: 0.25f, // Vision loss / blindness
                immunityDurationDays: 0,
                waterStressSensitivity: 1.5f,
                overcrowdingSensitivity: 2.8f,
                sanitationSensitivity: 2.2f,
                nutritionSensitivity: 1.1f,
                temperatureSensitivity: 0.4f,
                vectorMarshSensitivity: 0.0f,
                requiredRemedyId: 3 // AntisepticHoneyMyrrhWash
            );
        }

        public static DiseaseDefinition CreateBronchialEpidemic()
        {
            return new DiseaseDefinition(
                BronchialEpidemicId,
                "Acute Bronchial Respiratory Pestilence",
                DiseaseClass.Airborne,
                DiseaseTransmissionRoute.AirborneDroplet,
                incubationDays: 3,
                infectiousDays: 10,
                baseTransmissionRate: 0.22f,
                caseFatalityRate: 0.08f,
                chronicImpairmentRate: 0.05f,
                immunityDurationDays: 120,
                waterStressSensitivity: 0.2f,
                overcrowdingSensitivity: 3.2f,
                sanitationSensitivity: 1.0f,
                nutritionSensitivity: 1.6f,
                temperatureSensitivity: -1.0f, // Peaks in cold winter Peret season
                vectorMarshSensitivity: 0.0f,
                requiredRemedyId: 2 // HerbalFeverTincture
            );
        }

        public static DiseaseDefinition CreateScurvyMalnutrition()
        {
            return new DiseaseDefinition(
                ScurvyMalnutritionId,
                "Nutritional Scurvy & Chronic Malnutrition",
                DiseaseClass.NutritionalDeficiency,
                DiseaseTransmissionRoute.Foodborne,
                incubationDays: 20,
                infectiousDays: 30,
                baseTransmissionRate: 0.05f, // Non-infectious; exposure drives incidence
                caseFatalityRate: 0.10f,
                chronicImpairmentRate: 0.15f,
                immunityDurationDays: 0,
                waterStressSensitivity: 0.5f,
                overcrowdingSensitivity: 0.8f,
                sanitationSensitivity: 0.5f,
                nutritionSensitivity: 4.5f, // Directly driven by caloric & dietary deficit
                temperatureSensitivity: 0.0f,
                vectorMarshSensitivity: 0.0f,
                requiredRemedyId: 4 // GarlicOnionNutritionalExtract
            );
        }

        public static DiseaseDefinition CreateBattlefieldWoundSepsis()
        {
            return new DiseaseDefinition(
                BattlefieldWoundSepsisId,
                "Battlefield Wound Infection & Traumatic Sepsis",
                DiseaseClass.TraumaInjury,
                DiseaseTransmissionRoute.TraumaticWound,
                incubationDays: 2,
                infectiousDays: 14,
                baseTransmissionRate: 0.18f,
                caseFatalityRate: 0.30f, // Severe mortality if untreated
                chronicImpairmentRate: 0.35f, // Limb loss / crippling
                immunityDurationDays: 0,
                waterStressSensitivity: 1.2f,
                overcrowdingSensitivity: 1.5f,
                sanitationSensitivity: 3.0f, // Clean dressing & sanitation cuts sepsis drastically
                nutritionSensitivity: 1.5f,
                temperatureSensitivity: 0.6f,
                vectorMarshSensitivity: 0.5f,
                requiredRemedyId: 3 // AntisepticHoneyMyrrhWash
            );
        }

        public static List<DiseaseDefinition> GetStandardDefinitions()
        {
            return new List<DiseaseDefinition>(6)
            {
                CreateDysentery(),
                CreateMalariaCampFever(),
                CreateOphthalmiaTrachoma(),
                CreateBronchialEpidemic(),
                CreateScurvyMalnutrition(),
                CreateBattlefieldWoundSepsis()
            };
        }

        #endregion
    }
}
