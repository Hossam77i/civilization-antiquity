using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Industry
{
    public sealed class IndustrialEcologyAndWasteSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, IndustrialPollutionRecord> _settlementPollution = new(32);
        private float _scrapMetalStockTons = 0f;

        public float ScrapMetalStockTons => _scrapMetalStockTons;

        public IndustrialEcologyAndWasteSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _settlementPollution.Clear();
            _scrapMetalStockTons = 0f;
        }

        public IndustrialPollutionRecord GetOrCreateRecord(uint provinceId, uint settlementId)
        {
            if (!_settlementPollution.TryGetValue(settlementId, out var rec))
            {
                rec = new IndustrialPollutionRecord
                {
                    ProvinceId = provinceId,
                    SettlementId = settlementId,
                    AirSmogLevel = 0f,
                    WaterEffluentLevel = 0f,
                    SoilHeavyMetalToxicity = 0f,
                    SlagHeapTons = 0f,
                    HealthDragFactor = 0f,
                    AgriculturalYieldPenalty = 0f,
                    Severity = IndustrialPollutionSeverity.Negligible
                };
                _settlementPollution[settlementId] = rec;
            }
            return rec;
        }

        public void RecordExtractionTailings(uint provinceId, uint settlementId, float tailingsTons)
        {
            var rec = GetOrCreateRecord(provinceId, settlementId);
            rec.SlagHeapTons += tailingsTons;
            rec.WaterEffluentLevel = Math.Clamp(rec.WaterEffluentLevel + tailingsTons * 0.005f, 0f, 1.0f);
            _world.Industry?.MarkActiveMonthly();
        }

        public void RecordIndustrialEmissions(uint provinceId, uint settlementId, float gasLossTons, float slagTons)
        {
            var rec = GetOrCreateRecord(provinceId, settlementId);
            rec.AirSmogLevel = Math.Clamp(rec.AirSmogLevel + gasLossTons * 0.01f, 0f, 1.0f);
            rec.SlagHeapTons += slagTons;
            rec.SoilHeavyMetalToxicity = Math.Clamp(rec.SoilHeavyMetalToxicity + slagTons * 0.002f, 0f, 1.0f);

            // Accumulate scrap metal byproduct from manufacturing
            _scrapMetalStockTons += slagTons * 0.05f;
            _world.Industry?.MarkActiveMonthly();
        }

        public float RecycleScrapMetal(MaterialTransformationSystem materials, uint settlementId, MaterialType outputType, float requestTons)
        {
            float available = Math.Min(_scrapMetalStockTons, requestTons);
            if (available <= 0.001f) return 0f;

            _scrapMetalStockTons -= available;
            float recycledOutput = available * 0.88f; // 88% metal recovery
            materials.AddStock(settlementId, outputType, recycledOutput);
            return recycledOutput;
        }

        public void StepMonthly()
        {
            foreach (var kvp in _settlementPollution)
            {
                var rec = kvp.Value;

                // Natural environmental dissipation
                rec.AirSmogLevel = Math.Max(0f, rec.AirSmogLevel * 0.90f);
                rec.WaterEffluentLevel = Math.Max(0f, rec.WaterEffluentLevel * 0.95f);

                // Compute health drag and crop yield penalty
                rec.HealthDragFactor = Math.Clamp(rec.AirSmogLevel * 0.15f + rec.WaterEffluentLevel * 0.10f, 0f, 0.40f);
                rec.AgriculturalYieldPenalty = Math.Clamp(rec.SoilHeavyMetalToxicity * 0.20f + rec.AirSmogLevel * 0.05f, 0f, 0.35f);

                // Update severity tier
                float totalToxicity = rec.AirSmogLevel + rec.WaterEffluentLevel + rec.SoilHeavyMetalToxicity;
                if (totalToxicity > 1.8f)
                    rec.Severity = IndustrialPollutionSeverity.CatastrophicBioaccumulation;
                else if (totalToxicity > 1.0f)
                    rec.Severity = IndustrialPollutionSeverity.SevereSmogAndAcidification;
                else if (totalToxicity > 0.4f)
                    rec.Severity = IndustrialPollutionSeverity.ModerateEffluent;
                else if (totalToxicity > 0.1f)
                    rec.Severity = IndustrialPollutionSeverity.MildLocalHaze;
                else
                    rec.Severity = IndustrialPollutionSeverity.Negligible;
            }
        }

        public Dictionary<uint, IndustrialPollutionRecord> GetAllPollutionRecordsDirect() => _settlementPollution;
    }
}
