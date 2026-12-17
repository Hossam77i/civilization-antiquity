using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Presentation.Map;
using Game.Presentation.Views;
using Game.Simulation.World;

namespace Game.Presentation.World.Agriculture
{
    /// <summary>
    /// Pure C# presentation system translating agricultural simulation parcels, crop growth stages,
    /// and Nile inundation flood levels into dynamic agricultural field visuals.
    /// Zero GameObject instantiation.
    /// </summary>
    public sealed class AgricultureVisualSystem
    {
        private readonly Dictionary<uint, FieldParcelVisualData> _parcels = new(128);
        private readonly Dictionary<ushort, AgriculturalBasinVisualData> _basins = new(16);

        public Dictionary<uint, FieldParcelVisualData> Parcels => _parcels;
        public Dictionary<ushort, AgriculturalBasinVisualData> Basins => _basins;

        public void UpdateFromSimulation(SimulationWorld world)
        {
            if (world == null) return;

            var date = world.Clock.CurrentDate;
            var season = ReadModelFactory.GetSeasonForMonth(date.Month);
            var inundationPhase = ReadModelFactory.GetInundationPhase(date.Month);
            bool isPeakFlood = inundationPhase == PresentationInundationPhase.PeakInundation;

            for (int i = 0; i < world.Parcels.Count; i++)
            {
                var p = world.Parcels[i];
                if (!_parcels.TryGetValue(p.ParcelId, out var vParcel))
                {
                    var basePos = MapCoordinateConverter.GetHistoricalSettlementPosition(p.SettlementId);
                    // Scatter parcels along floodplains near settlement
                    float offsetX = ((p.ParcelId % 5) - 2) * 45f;
                    float offsetY = ((p.ParcelId / 5) + 1) * 60f;

                    vParcel = new FieldParcelVisualData
                    {
                        ParcelId = p.ParcelId,
                        SettlementId = p.SettlementId,
                        CenterPosition = new MapPoint2D(basePos.X + offsetX, basePos.Y + offsetY),
                        WidthMeters = 80f,
                        LengthMeters = 120f
                    };
                    _parcels[p.ParcelId] = vParcel;
                }

                vParcel.GrowthStage = p.GrowthStage;
                vParcel.HealthNormalized = p.NormalizedHealth;
                vParcel.CanalTier = p.IrrigationAccess switch
                {
                    IrrigationAccessLevel.CanalDitchNetwork => IrrigationCanalVisualTier.StoneSluiceEmbankment,
                    IrrigationAccessLevel.Shadoof => IrrigationCanalVisualTier.MainInundationCanal,
                    IrrigationAccessLevel.NaturalBasin => IrrigationCanalVisualTier.FeederDitch,
                    _ => IrrigationCanalVisualTier.None
                };

                // Map crop growth stage to visible palette
                if (isPeakFlood && p.SoilType == SoilType.AlluvialSilt)
                {
                    vParcel.IsFloodedBasin = true;
                    vParcel.VisualPalette = CropVisualPalette.InundatedReflectiveBasin;
                }
                else
                {
                    vParcel.IsFloodedBasin = false;
                    vParcel.VisualPalette = p.GrowthStage switch
                    {
                        CropGrowthStage.Fallow => inundationPhase == PresentationInundationPhase.RecedingWaters
                            ? CropVisualPalette.RichBlackAlluvialSilt
                            : CropVisualPalette.FallowDryEarth,
                        CropGrowthStage.SeedSown => CropVisualPalette.PlowedSownFurrows,
                        CropGrowthStage.Germination or CropGrowthStage.Seedling => CropVisualPalette.EmergentSproutingGreen,
                        CropGrowthStage.VegetativeGrowth or CropGrowthStage.Flowering => CropVisualPalette.LushEmeraldCanopy,
                        CropGrowthStage.Ripening or CropGrowthStage.HarvestReady => CropVisualPalette.GoldenMaturityWheat,
                        CropGrowthStage.Harvested => CropVisualPalette.HarvestedPaleStubble,
                        _ => CropVisualPalette.FallowDryEarth
                    };
                }

                // Basin aggregation
                if (!_basins.TryGetValue(p.SettlementId, out var basin))
                {
                    basin = new AgriculturalBasinVisualData { SettlementId = p.SettlementId };
                    _basins[p.SettlementId] = basin;
                }
            }

            // Aggregate basins
            foreach (var b in _basins.Values)
            {
                int count = 0;
                float healthSum = 0f;
                int floodedCount = 0;
                foreach (var vp in _parcels.Values)
                {
                    if (vp.SettlementId == b.SettlementId)
                    {
                        count++;
                        healthSum += vp.HealthNormalized;
                        if (vp.IsFloodedBasin) floodedCount++;
                    }
                }
                b.ActiveParcelsCount = count;
                b.AverageCropHealth = count > 0 ? healthSum / count : 1.0f;
                b.BasinWaterCoverage = count > 0 ? (float)floodedCount / count : 0f;
                b.DominantPalette = floodedCount > count / 2
                    ? CropVisualPalette.InundatedReflectiveBasin
                    : season == PresentationSeason.ShemuHarvestDry
                        ? CropVisualPalette.GoldenMaturityWheat
                        : CropVisualPalette.LushEmeraldCanopy;
            }
        }
    }
}
