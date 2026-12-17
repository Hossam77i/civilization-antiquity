using System;

namespace Game.Civics
{
    /// <summary>
    /// Represents a discrete physical and functional quarter of a municipality.
    /// Provides localized housing capacity, economic productivity bonuses, and tracks sanitation.
    /// Pure C# domain model; zero UnityEngine dependencies.
    /// </summary>
    public sealed class UrbanDistrict
    {
        public uint DistrictId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; set; }
        public UrbanDistrictType DistrictType { get; set; }
        public byte Level { get; set; }

        public uint HousingCapacity { get; set; }
        public uint OccupancyHeadcount { get; set; }
        public float SanitationCondition { get; set; } = 1.0f; // 0.0 (cesspool / plague hazard) to 1.0 (clean)
        public float EconomicProductivityModifier { get; set; } = 1.0f;
        public float MonthlyMaintenanceCostDeben { get; set; }

        public UrbanDistrict(
            uint districtId,
            uint settlementId,
            string name,
            UrbanDistrictType districtType,
            byte level = 1,
            uint housingCapacity = 0,
            float maintenanceCostDeben = 1.0f)
        {
            DistrictId = districtId;
            SettlementId = settlementId;
            Name = name ?? $"{districtType} #{districtId}";
            DistrictType = districtType;
            Level = Math.Max((byte)1, Math.Min((byte)5, level));
            MonthlyMaintenanceCostDeben = Math.Max(0.1f, maintenanceCostDeben);

            if (housingCapacity > 0)
            {
                HousingCapacity = housingCapacity;
            }
            else
            {
                HousingCapacity = CalculateDefaultHousingCapacity(districtType, Level);
            }

            EconomicProductivityModifier = CalculateDefaultProductivityModifier(districtType, Level);
        }

        public static uint CalculateDefaultHousingCapacity(UrbanDistrictType type, byte level)
        {
            return type switch
            {
                UrbanDistrictType.Residential => (uint)(400 * level),
                UrbanDistrictType.AgriculturalFringe => (uint)(200 * level),
                UrbanDistrictType.MilitaryBarracks => (uint)(250 * level),
                UrbanDistrictType.ArtisanCraftQuarter => (uint)(100 * level),
                UrbanDistrictType.AdministrativeCitadel => (uint)(80 * level),
                UrbanDistrictType.TemplePrecinct => (uint)(60 * level),
                UrbanDistrictType.HarborWharf => (uint)(80 * level),
                UrbanDistrictType.MarketSquare => (uint)(50 * level),
                UrbanDistrictType.GranaryWarehouse => (uint)(30 * level),
                _ => (uint)(50 * level)
            };
        }

        public static float CalculateDefaultProductivityModifier(UrbanDistrictType type, byte level)
        {
            float bonusPerLevel = type switch
            {
                UrbanDistrictType.ArtisanCraftQuarter => 0.15f,
                UrbanDistrictType.MarketSquare => 0.20f,
                UrbanDistrictType.HarborWharf => 0.18f,
                UrbanDistrictType.GranaryWarehouse => 0.10f,
                UrbanDistrictType.AdministrativeCitadel => 0.12f,
                UrbanDistrictType.AgriculturalFringe => 0.10f,
                _ => 0.05f
            };
            return 1.0f + (bonusPerLevel * (level - 1));
        }

        public void ExpandDistrict(byte newLevel)
        {
            if (newLevel <= Level) return;
            Level = Math.Min((byte)5, newLevel);
            HousingCapacity = CalculateDefaultHousingCapacity(DistrictType, Level);
            EconomicProductivityModifier = CalculateDefaultProductivityModifier(DistrictType, Level);
            MonthlyMaintenanceCostDeben = MathF.Round(MonthlyMaintenanceCostDeben * 1.5f, 2);
        }

        public void UpdateSanitation(float municipalDrainageEfficiency, float overcrowdingRatio)
        {
            // Base sanitation pressure increases with overcrowding and district level
            float overcrowdingPressure = MathF.Max(0f, overcrowdingRatio - 1.0f) * 0.15f;
            float targetSanitation = 1.0f - overcrowdingPressure + (municipalDrainageEfficiency * 0.35f);
            targetSanitation = Math.Clamp(targetSanitation, 0.05f, 1.0f);

            // Smooth weekly adjustment
            SanitationCondition = MathF.Max(0.05f, MathF.Min(1.0f, (SanitationCondition * 0.8f) + (targetSanitation * 0.2f)));
        }

        public void StepMonthlyMaintenance(bool maintenanceFunded)
        {
            if (!maintenanceFunded)
            {
                // Degrade sanitation and economic productivity if unfunded
                SanitationCondition = MathF.Max(0.1f, SanitationCondition - 0.08f);
                EconomicProductivityModifier = MathF.Max(0.6f, EconomicProductivityModifier - 0.05f);
            }
            else
            {
                // Gradual recovery
                float baseMod = CalculateDefaultProductivityModifier(DistrictType, Level);
                if (EconomicProductivityModifier < baseMod)
                {
                    EconomicProductivityModifier = MathF.Min(baseMod, EconomicProductivityModifier + 0.03f);
                }
            }
        }
    }
}
