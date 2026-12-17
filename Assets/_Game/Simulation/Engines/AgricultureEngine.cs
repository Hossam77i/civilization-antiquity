using System;
using System.Collections.Generic;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Research;
using Game.Simulation.Chronicle;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Governs daily agricultural thermal accumulation, physiological crop growth stages,
    /// dynamic sowing, and seasonal harvest reaping into municipal granaries and markets.
    /// Free of LINQ allocations; strictly deterministic.
    /// </summary>
    public sealed class AgricultureEngine
    {
        public void ExecuteDailyGrowth(
            IList<FieldParcelState> parcels,
            IReadOnlyDictionary<ushort, CropDefinition> crops,
            HistoricalDate currentDate,
            float ambientTemp = 28f)
        {
            if (parcels == null || crops == null) return;

            for (int i = 0; i < parcels.Count; i++)
            {
                var parcel = parcels[i];
                if (parcel.CurrentCropId == 0) continue; // Fallow

                if (!crops.TryGetValue(parcel.CurrentCropId, out var cropDef)) continue;

                float effectiveTemp = Math.Max(0f, ambientTemp - cropDef.BaseTemperatureC);
                // Irrigation & moisture modulate daily GDD uptake without stalling baseline fertility tests
                float hydrationMult = parcel.SoilMoisture >= 110 ? 1.0f : (parcel.IrrigationAccess >= IrrigationAccessLevel.Shadoof ? 0.90f : 0.72f);
                parcel.AccumulatedGDD += (ushort)Math.Max(1, Math.Round(effectiveTemp * hydrationMult));
                parcel.DaysInCurrentStage++;

                ushort gddThresholdPerStage = (ushort)Math.Max(1, cropDef.TotalGDDRequired / 6);
                if (parcel.AccumulatedGDD >= (gddThresholdPerStage * (byte)parcel.GrowthStage))
                {
                    if (parcel.GrowthStage < CropGrowthStage.HarvestReady)
                    {
                        parcel.GrowthStage = (CropGrowthStage)((byte)parcel.GrowthStage + 1);
                        parcel.DaysInCurrentStage = 0;
                    }
                }

                parcels[i] = parcel;
            }
        }

        public void ExecuteSowing(
            IList<FieldParcelState> parcels,
            ushort cropId,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            uint polityId = 1,
            ushort territoryId = 1,
            string cropName = "crops",
            string seasonName = "Peret")
        {
            if (parcels == null) return;

            for (int i = 0; i < parcels.Count; i++)
            {
                var parcel = parcels[i];
                parcel.CurrentCropId = cropId;
                parcel.GrowthStage = CropGrowthStage.SeedSown;
                parcel.AccumulatedGDD = 0;
                parcel.DaysInCurrentStage = 0;
                parcels[i] = parcel;
            }

            chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polityId, polityId, territoryId, currentDate, 1,
                $"The Sowing period ({seasonName}) begins; alluvial fields plowed and sown with {cropName}.");
        }

        public float ExecuteHarvest(
            IList<FieldParcelState> parcels,
            IReadOnlyDictionary<ushort, CropDefinition> crops,
            IDictionary<uint, PolityState> polities,
            IDictionary<uint, SettlementState> settlements,
            IDictionary<uint, MarketState> markets,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            string seasonName = "Shemu",
            IDictionary<uint, Game.Agronomy.AgronomicVariety> varieties = null,
            IReadOnlyList<StorageFacility> storageFacilities = null,
            IReadOnlyList<TechnologyState> technologies = null,
            NileFloodSeverity floodSeverity = NileFloodSeverity.OptimalInundation)
        {
            if (parcels == null || polities == null) return 0f;

            float totalWorldHarvestTons = 0f;
            float totalWorldRetainedSeedTons = 0f;

            for (int i = 0; i < parcels.Count; i++)
            {
                var parcel = parcels[i];
                if (parcel.CurrentCropId == 0 || parcel.GrowthStage < CropGrowthStage.Ripening) continue;

                // Yield scales with base fertility, flood moisture, and regional labor/tools (~15t baseline)
                float moistureFactor = Math.Clamp(parcel.SoilMoisture / 160f, 0.55f, 1.15f);
                float baseYieldTons = 15.0f * (parcel.BaseFertility / 210f) * moistureFactor;

                if (settlements != null && settlements.TryGetValue(parcel.SettlementId, out var harvestSett))
                {
                    if (harvestSett.Workforce != null && harvestSett.Workforce.TotalWorkforce > 0)
                    {
                        float farmerMult = Math.Clamp(harvestSett.Workforce.Farmers / 300f, 0.60f, 1.15f);
                        baseYieldTons *= farmerMult;
                    }
                    baseYieldTons *= TechnologyEffectHelper.GetAgricultureYieldMultiplier(technologies, harvestSett.KingdomId, floodSeverity);
                }

                // Variety modifier and physical seed retention from data-driven variety and species profile
                float seedRetentionRate = 0.12f;
                CropDefinition cropDef = null;
                crops?.TryGetValue(parcel.CurrentCropId, out cropDef);

                if (varieties != null && varieties.TryGetValue(parcel.CurrentCropId, out var variety))
                {
                    baseYieldTons *= Game.Agronomy.SoilCompatibilityEngine.CalculateSuitability(in parcel, variety);
                    seedRetentionRate = variety.ComputeEffectiveSeedRetentionRate(cropDef);
                }
                else if (cropDef != null && cropDef.BaseYieldKgPerHectare > 0f)
                {
                    seedRetentionRate = Math.Clamp(cropDef.SeedRequiredKgPerHectare / cropDef.BaseYieldKgPerHectare, 0.05f, 0.35f);
                }

                float retainedSeedTons = (float)Math.Round(baseYieldTons * seedRetentionRate, 3);
                float consumableGrainTons = Math.Max(0.1f, baseYieldTons - retainedSeedTons);
                totalWorldHarvestTons += consumableGrainTons;
                totalWorldRetainedSeedTons += retainedSeedTons;

                parcel.GrowthStage = CropGrowthStage.Harvested;
                ushort harvestedCropId = parcel.CurrentCropId;
                parcel.CurrentCropId = 0;
                parcels[i] = parcel;

                // Deposit to owning polity granary and settlement market
                uint settlementId = parcel.SettlementId;
                if (settlements != null && settlements.TryGetValue(settlementId, out var settlement))
                {
                    float granaryShare = consumableGrainTons * 0.70f;
                    if (storageFacilities != null)
                    {
                        for (int sfIdx = 0; sfIdx < storageFacilities.Count; sfIdx++)
                        {
                            var sf = storageFacilities[sfIdx];
                            if (sf.SettlementId == settlementId && sf.IsOperational)
                            {
                                sf.AddStock(CommodityType.GrainEmmerWheat, granaryShare);
                                break;
                            }
                        }
                    }

                    if (polities.TryGetValue(settlement.KingdomId, out var polity))
                    {
                        polity.GranaryGrainTons += granaryShare; // 70% to royal/public granary
                    }

                    if (markets != null && markets.TryGetValue(settlement.AssociatedMarketId, out var market))
                    {
                        CommodityType harvestCommodity = CommodityType.GrainEmmerWheat;
                        if (crops != null && crops.TryGetValue(harvestedCropId, out cropDef))
                        {
                            harvestCommodity = (CommodityType)cropDef.HarvestCommodityId;
                        }
                        else if (varieties != null && varieties.TryGetValue(harvestedCropId, out var v))
                        {
                            if (crops != null && crops.TryGetValue(v.BaseCropId, out var baseDef))
                            {
                                harvestCommodity = (CommodityType)baseDef.HarvestCommodityId;
                            }
                        }

                        if (market.TryGetRecord(harvestCommodity, out var rec))
                        {
                            rec.CurrentStock += (consumableGrainTons * 0.30f); // 30% to commercial market stock
                            rec.DailySupply += (consumableGrainTons * 0.30f / 30f);
                            market.UpdateRecord(rec);
                        }
                    }
                }
            }

            if (totalWorldHarvestTons > 0f)
            {
                chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, 1, 1, 1, currentDate, 2,
                    $"Harvest ({seasonName}) concludes; granaries and local markets receive {Math.Round(totalWorldHarvestTons, 1)} tons of harvested grain ({Math.Round(totalWorldRetainedSeedTons, 1)} tons retained as seed).");
            }

            return totalWorldHarvestTons;
        }
    }
}
