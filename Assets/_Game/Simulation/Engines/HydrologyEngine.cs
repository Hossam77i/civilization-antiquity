using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.International.Chronicle;
using Game.International.Research;
using Game.Simulation.Chronicle;
using Game.Time;
using NileSeason = Game.Time.NileSeason;

namespace Game.Simulation.Engines
{
    public enum NileFloodSeverity : byte
    {
        LowDrought = 0,
        OptimalInundation = 1,
        HighFloodSurge = 2
    }

    public enum HydrologyRegime : byte
    {
        NileAlluvialInundation = 0,     // Summer river flood (Akhet) depositing silt
        MediterraneanWinterRain = 1,    // Winter precipitation recharge
        AridOasisGroundwater = 2,       // Constant spring/aquifer irrigation
        TigrisEuphratesSpringFlood = 3  // Spring snowmelt inundation with levee maintenance
    }

    /// <summary>
    /// Climate and hydrological policy governing environmental seasonal transitions.
    /// Decouples environmental cycles from specific kingdom or scenario code.
    /// </summary>
    public sealed class HydrologyPolicy
    {
        public HydrologyRegime Regime { get; init; }
        public byte SiltFertilityBonus { get; init; }
        public byte SaturatedSoilMoisture { get; init; }

        public HydrologyPolicy(HydrologyRegime regime, byte siltBonus = 25, byte saturationMoisture = 250)
        {
            Regime = regime;
            SiltFertilityBonus = siltBonus;
            SaturatedSoilMoisture = saturationMoisture;
        }

        public static HydrologyPolicy DefaultNile => new(HydrologyRegime.NileAlluvialInundation, 25, 250);
        public static HydrologyPolicy DefaultMediterranean => new(HydrologyRegime.MediterraneanWinterRain, 10, 200);
        public static HydrologyPolicy DefaultMesopotamian => new(HydrologyRegime.TigrisEuphratesSpringFlood, 20, 240);
        public static HydrologyPolicy DefaultAridOasis => new(HydrologyRegime.AridOasisGroundwater, 8, 180);
    }

    /// <summary>
    /// Executes environmental and hydrological cycles across simulated field basins.
    /// Operates without allocations and logs explicit seasonal transition chronicle events.
    /// </summary>
    public sealed class HydrologyEngine
    {
        public HydrologyPolicy Policy { get; set; }
        public NileFloodSeverity CurrentFloodSeverity { get; set; } = NileFloodSeverity.OptimalInundation;
        public float CurrentFloodLevelMeters { get; set; } = 7.8f;

        public HydrologyEngine(HydrologyPolicy policy = null)
        {
            Policy = policy ?? HydrologyPolicy.DefaultNile;
        }

        public void ExecuteSeasonalHydrology(
            IList<FieldParcelState> parcels,
            HistoricalDate currentDate,
            SimulationChronicle chronicle,
            uint polityId = 1,
            ushort territoryId = 1,
            IRandomStream rng = null,
            IReadOnlyList<TechnologyState> technologies = null)
        {
            if (parcels == null || parcels.Count == 0) return;

            NileSeason season = currentDate.CurrentNileSeason;

            if (season == NileSeason.Akhet && Policy.Regime == HydrologyRegime.NileAlluvialInundation)
            {
                // Deterministic Nilometer flood roll when RNG supplied (or optimal on initial Year 0/seed boot)
                if (rng != null && currentDate.Year > -1250)
                {
                    float roll = rng.NextFloat();
                    if (roll < 0.22f)
                    {
                        CurrentFloodSeverity = NileFloodSeverity.LowDrought;
                        CurrentFloodLevelMeters = 5.6f + roll * 2.5f;
                    }
                    else if (roll > 0.82f)
                    {
                        CurrentFloodSeverity = NileFloodSeverity.HighFloodSurge;
                        CurrentFloodLevelMeters = 8.9f + (roll - 0.82f) * 6.0f;
                    }
                    else
                    {
                        CurrentFloodSeverity = NileFloodSeverity.OptimalInundation;
                        CurrentFloodLevelMeters = 7.2f + (roll - 0.22f) * 2.0f;
                    }
                }
                else
                {
                    CurrentFloodSeverity = NileFloodSeverity.OptimalInundation;
                    CurrentFloodLevelMeters = 7.8f;
                }

                float floodMult = CurrentFloodSeverity switch
                {
                    NileFloodSeverity.LowDrought => 0.48f,
                    NileFloodSeverity.HighFloodSurge => 1.25f,
                    _ => 1.0f
                };

                for (int i = 0; i < parcels.Count; i++)
                {
                    var parcel = parcels[i];
                    parcel.GrowthStage = CropGrowthStage.Fallow;
                    parcel.CurrentCropId = 0;

                    float hydroTechMult = TechnologyEffectHelper.GetHydrologyMoistureBonus(technologies, polityId);
                    float regionMoistureMult = parcel.SettlementId == 2 ? 1.12f : 1.0f;
                    byte siltGain = (byte)Math.Round(Policy.SiltFertilityBonus * floodMult);
                    byte targetMoisture = (byte)Math.Clamp(Math.Round(Policy.SaturatedSoilMoisture * Math.Min(1.08f, floodMult * 0.98f * regionMoistureMult * hydroTechMult)), 90, 255);

                    // High flood surges slightly elevate Delta drainage salinity unless canalized
                    if (CurrentFloodSeverity == NileFloodSeverity.HighFloodSurge && parcel.SettlementId == 2 &&
                        parcel.IrrigationAccess < IrrigationAccessLevel.CanalDitchNetwork)
                    {
                        parcel.Salinity = (byte)Math.Min(120, parcel.Salinity + 8);
                    }

                    parcel.BaseFertility = (byte)Math.Min(255, parcel.BaseFertility + siltGain);
                    parcel.SoilMoisture = targetMoisture;
                    parcels[i] = parcel;
                }

                string floodDesc = CurrentFloodSeverity switch
                {
                    NileFloodSeverity.LowDrought => $"Weak Nile Inundation (Akhet) crests at {CurrentFloodLevelMeters:F1}m; basins retain scant silt and low soil moisture.",
                    NileFloodSeverity.HighFloodSurge => $"Torrential Nile Flood Surge (Akhet) reaches {CurrentFloodLevelMeters:F1}m; deep silt covers basins while low-lying dikes face strain.",
                    _ => $"The Inundation of the Nile (Akhet) arrives cleanly at {CurrentFloodLevelMeters:F1}m; floodwaters deposit fertile black silt across all basins."
                };

                chronicle?.RecordEvent(0, InternationalEventType.SeasonalHydrologyTransition, polityId, polityId, territoryId, currentDate, 2, floodDesc);
            }
            else if (Policy.Regime == HydrologyRegime.MediterraneanWinterRain && season == NileSeason.Peret)
            {
                for (int i = 0; i < parcels.Count; i++)
                {
                    var parcel = parcels[i];
                    parcel.BaseFertility = (byte)Math.Min(255, parcel.BaseFertility + Policy.SiltFertilityBonus);
                    parcel.SoilMoisture = Policy.SaturatedSoilMoisture;
                    parcels[i] = parcel;
                }

                chronicle?.RecordEvent(0, InternationalEventType.SeasonalHydrologyTransition, polityId, polityId, territoryId, currentDate, 2,
                    "Mediterranean winter rains arrive, recharging soil aquifers and nourishing hillside terraces.");
            }
            else if (Policy.Regime == HydrologyRegime.TigrisEuphratesSpringFlood && season == NileSeason.Shemu)
            {
                for (int i = 0; i < parcels.Count; i++)
                {
                    var parcel = parcels[i];
                    parcel.BaseFertility = (byte)Math.Min(255, parcel.BaseFertility + Policy.SiltFertilityBonus);
                    parcel.SoilMoisture = Policy.SaturatedSoilMoisture;
                    parcels[i] = parcel;
                }

                chronicle?.RecordEvent(0, InternationalEventType.SeasonalHydrologyTransition, polityId, polityId, territoryId, currentDate, 2,
                    "Tigris and Euphrates spring floods swell from northern snowmelt; irrigation levees divert high water across alluvial basins.");
            }
            else if (Policy.Regime == HydrologyRegime.AridOasisGroundwater)
            {
                for (int i = 0; i < parcels.Count; i++)
                {
                    var parcel = parcels[i];
                    parcel.SoilMoisture = (byte)Math.Max(parcel.SoilMoisture, Policy.SaturatedSoilMoisture);
                    parcels[i] = parcel;
                }
            }
        }
    }
}
