using System;

namespace Game.Civics
{
    /// <summary>
    /// Civic infrastructure asset erected in a municipality.
    /// Provides vital physical carrying capacities and degrades if municipal maintenance is neglected.
    /// Pure C# domain entity; zero UnityEngine dependencies.
    /// </summary>
    public sealed class MunicipalInfrastructure
    {
        public uint InfrastructureId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; set; }
        public InfrastructureType Type { get; set; }
        public byte Tier { get; set; }

        public float OperationalCapacity { get; set; }
        public float Durability { get; set; } = 1.0f; // 0.0 (ruined) to 1.0 (pristine)
        public float MonthlyMaintenanceCost { get; set; }

        public bool IsOperational => Durability >= 0.15f;

        public InfrastructureCondition Condition
        {
            get
            {
                if (Durability >= 0.90f) return InfrastructureCondition.Pristine;
                if (Durability >= 0.70f) return InfrastructureCondition.Good;
                if (Durability >= 0.40f) return InfrastructureCondition.Worn;
                if (Durability >= 0.15f) return InfrastructureCondition.Dilapidated;
                return InfrastructureCondition.Ruined;
            }
        }

        public MunicipalInfrastructure(
            uint infrastructureId,
            uint settlementId,
            string name,
            InfrastructureType type,
            byte tier = 1,
            float operationalCapacity = 0f,
            float monthlyMaintenanceCost = 0f)
        {
            InfrastructureId = infrastructureId;
            SettlementId = settlementId;
            Name = name ?? $"{type} #{infrastructureId}";
            Type = type;
            Tier = Math.Max((byte)1, Math.Min((byte)5, tier));

            OperationalCapacity = operationalCapacity > 0f ? operationalCapacity : CalculateDefaultCapacity(type, Tier);
            MonthlyMaintenanceCost = monthlyMaintenanceCost > 0f ? monthlyMaintenanceCost : CalculateDefaultMaintenance(type, Tier);
        }

        public static float CalculateDefaultCapacity(InfrastructureType type, byte tier)
        {
            return type switch
            {
                InfrastructureType.AqueductCisternSystem => 400f * tier, // tons of potable water per day
                InfrastructureType.DrainageCanalLatrines => 0.20f * tier, // sanitation index bonus (0.0 to 1.0)
                InfrastructureType.GranarySiloComplex => 250f * tier,    // tons of grain buffered
                InfrastructureType.DefensiveWallRamparts => 200f * tier, // defense rating
                InfrastructureType.HarborQuayWharves => 0.25f * tier,    // maritime trade efficiency
                InfrastructureType.PavedThoroughfareRoads => 0.15f * tier,// internal logistics speedup
                InfrastructureType.CivicForumPlaza => 0.10f * tier,      // civic order bonus
                _ => 100f * tier
            };
        }

        public static float CalculateDefaultMaintenance(InfrastructureType type, byte tier)
        {
            return type switch
            {
                InfrastructureType.AqueductCisternSystem => 2.0f * tier,
                InfrastructureType.DrainageCanalLatrines => 1.5f * tier,
                InfrastructureType.GranarySiloComplex => 1.8f * tier,
                InfrastructureType.DefensiveWallRamparts => 2.5f * tier,
                InfrastructureType.HarborQuayWharves => 2.2f * tier,
                InfrastructureType.PavedThoroughfareRoads => 1.2f * tier,
                InfrastructureType.CivicForumPlaza => 1.0f * tier,
                _ => 1.5f * tier
            };
        }

        public void StepMonthlyDecay(bool funded, float fundingRatio)
        {
            if (funded && fundingRatio >= 1.0f)
            {
                // Slow natural wear even when fully maintained
                Durability = MathF.Max(0.05f, Durability - 0.005f);
            }
            else
            {
                // Accelerated physical degradation
                float deficit = 1.0f - MathF.Max(0f, fundingRatio);
                float decayRate = 0.015f + (deficit * 0.055f);
                Durability = MathF.Max(0.05f, Durability - decayRate);
            }
        }

        public void Repair(float amountDeben)
        {
            if (amountDeben <= 0f) return;
            float repairPerDeben = 0.08f / MathF.Max(1f, Tier);
            Durability = MathF.Min(1.0f, Durability + (amountDeben * repairPerDeben));
        }

        public void Upgrade(byte newTier)
        {
            if (newTier <= Tier) return;
            Tier = Math.Min((byte)5, newTier);
            OperationalCapacity = CalculateDefaultCapacity(Type, Tier);
            MonthlyMaintenanceCost = CalculateDefaultMaintenance(Type, Tier);
            Durability = 1.0f; // Reset to pristine upon grand upgrade
        }
    }
}
