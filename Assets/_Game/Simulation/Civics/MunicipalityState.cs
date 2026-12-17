using System;
using System.Collections.Generic;

namespace Game.Civics
{
    /// <summary>
    /// Municipal civic state for an urban center / settlement.
    /// Manages urban districts, civic public works, carrying capacity, potable water,
    /// sanitation, local municipal treasury, and emergent specialization metrics.
    /// Pure C# domain entity; zero UnityEngine dependencies.
    /// </summary>
    public sealed class MunicipalityState
    {
        public uint SettlementId { get; init; }
        public uint KingdomId { get; init; }
        public string SettlementName { get; init; }

        // Emergent Urban Specialization & Settlement Evolution Tier (v1.3.0)
        public UrbanSpecializationType CurrentSpecialization { get; set; } = UrbanSpecializationType.UnspecializedTown;
        public UrbanSpecializationType DominantEmergingSpecialization { get; set; } = UrbanSpecializationType.UnspecializedTown;
        public float SpecializationConfidence { get; set; } = 0.5f;
        public byte ConsecutiveDominanceCycles { get; set; } = 0;
        public SettlementDevelopmentTier DevelopmentTier { get; set; } = SettlementDevelopmentTier.EstablishedTown;
        public float DevelopmentScore01 { get; set; } = 0.45f;
        public string NextTierBlocker { get; set; } = "Infrastructure";

        // Fixed-size array for the 12 specialization scores (Indices 0..11)
        public float[] SpecializationScores { get; } = new float[12];

        // Civic Treasury & Local Fiscal Policy
        public float MunicipalTreasuryDeben { get; set; } = 50.0f;
        public float MunicipalTaxRate { get; set; } = 0.05f; // 5% local transaction/property tariff
        public float LastMonthlyTaxRevenue { get; set; } = 0.0f;
        public float LastMonthlyMaintenanceSpend { get; set; } = 0.0f;

        // Vital Carrying Capacities & Indices
        public float WaterSupplyCapacity { get; set; } = 500.0f; // tons of potable water / day
        public float CurrentDailyWaterDemand { get; set; } = 50.0f;
        public float WaterStressIndex { get; set; } = 0.0f; // 0.0 (no stress) to 1.0 (deadly deficit)
        public float OverallSanitationIndex { get; set; } = 0.85f; // 0.0 to 1.0
        public float PublicOrderIndex { get; set; } = 0.85f; // 0.0 (riots/rebellion) to 1.0 (tranquility)
        public float FoodSecurityMonths { get; set; } = 6.0f; // buffered granary food supply in months
        public int NetMigrationBalanceWeekly { get; set; } = 0;

        // Districts and Infrastructure
        private readonly List<UrbanDistrict> _districts = new(8);
        private readonly List<MunicipalInfrastructure> _infrastructures = new(8);

        public IReadOnlyList<UrbanDistrict> Districts => _districts;
        public IReadOnlyList<MunicipalInfrastructure> Infrastructures => _infrastructures;

        public MunicipalityState(uint settlementId, uint kingdomId, string name)
        {
            SettlementId = settlementId;
            KingdomId = kingdomId;
            SettlementName = name ?? $"Municipality #{settlementId}";
        }

        public void AddDistrict(UrbanDistrict district)
        {
            if (district != null && !_districts.Contains(district))
            {
                _districts.Add(district);
            }
        }

        public void AddInfrastructure(MunicipalInfrastructure infrastructure)
        {
            if (infrastructure != null && !_infrastructures.Contains(infrastructure))
            {
                _infrastructures.Add(infrastructure);
            }
        }

        public uint TotalHousingCapacity
        {
            get
            {
                uint total = 0;
                for (int i = 0; i < _districts.Count; i++)
                {
                    total += _districts[i].HousingCapacity;
                }
                return Math.Max(100u, total);
            }
        }

        public float GetOvercrowdingRatio(uint totalPopulation)
        {
            uint capacity = TotalHousingCapacity;
            return (float)totalPopulation / capacity;
        }

        public float GetSpecializationScore(UrbanSpecializationType type)
        {
            int idx = (int)type;
            if (idx >= 0 && idx < SpecializationScores.Length)
            {
                return SpecializationScores[idx];
            }
            return 0f;
        }

        public void SetSpecializationScore(UrbanSpecializationType type, float score)
        {
            int idx = (int)type;
            if (idx >= 0 && idx < SpecializationScores.Length)
            {
                SpecializationScores[idx] = MathF.Max(0f, score);
            }
        }

        public void DepositTaxRevenue(float amountDeben)
        {
            if (amountDeben > 0f)
            {
                MunicipalTreasuryDeben += amountDeben;
                LastMonthlyTaxRevenue = amountDeben;
            }
        }

        /// <summary>
        /// Recalculates potable water capacity, drainage efficiency, and water stress.
        /// Zero managed allocations.
        /// </summary>
        public void RecalculateCapacities(uint population, int activeWorkshops)
        {
            // 1. Calculate Water Supply Capacity from Aqueducts / Cisterns / Wells
            float waterCapacity = 100f; // Natural baseline well/spring water
            float drainageEfficiency = 0.05f; // Baseline natural runoff

            for (int i = 0; i < _infrastructures.Count; i++)
            {
                var infra = _infrastructures[i];
                if (!infra.IsOperational) continue;

                if (infra.Type == InfrastructureType.AqueductCisternSystem)
                {
                    waterCapacity += infra.OperationalCapacity * infra.Durability;
                }
                else if (infra.Type == InfrastructureType.DrainageCanalLatrines)
                {
                    drainageEfficiency += infra.OperationalCapacity * infra.Durability;
                }
            }

            WaterSupplyCapacity = waterCapacity;

            // 2. Daily water demand: 0.02 tons/capita + 1.5 tons/workshop
            float demand = (population * 0.02f) + (activeWorkshops * 1.5f);
            CurrentDailyWaterDemand = MathF.Max(1f, demand);

            // Water Stress
            if (CurrentDailyWaterDemand > WaterSupplyCapacity)
            {
                WaterStressIndex = Math.Clamp((CurrentDailyWaterDemand - WaterSupplyCapacity) / CurrentDailyWaterDemand, 0f, 1.0f);
            }
            else
            {
                WaterStressIndex = 0.0f;
            }

            // 3. Update District Sanitation and Aggregate Sanitation
            float overcrowdingRatio = GetOvercrowdingRatio(population);
            float aggregateSanitation = 0f;

            if (_districts.Count > 0)
            {
                for (int i = 0; i < _districts.Count; i++)
                {
                    var dist = _districts[i];
                    dist.UpdateSanitation(drainageEfficiency, overcrowdingRatio);
                    aggregateSanitation += dist.SanitationCondition;
                }
                OverallSanitationIndex = aggregateSanitation / _districts.Count;
            }
            else
            {
                OverallSanitationIndex = Math.Clamp(1.0f - (overcrowdingRatio * 0.2f) + drainageEfficiency, 0.1f, 1.0f);
            }

            // 4. Public Order Index
            // Order is undermined by water stress, disease/low sanitation, and severe overcrowding
            float baseOrder = 0.90f;
            baseOrder -= (WaterStressIndex * 0.40f);
            baseOrder -= (MathF.Max(0f, 0.6f - OverallSanitationIndex) * 0.30f);
            if (overcrowdingRatio > 1.25f)
            {
                baseOrder -= ((overcrowdingRatio - 1.25f) * 0.25f);
            }

            // Public forum infrastructure boosts public order
            for (int i = 0; i < _infrastructures.Count; i++)
            {
                var infra = _infrastructures[i];
                if (infra.IsOperational && infra.Type == InfrastructureType.CivicForumPlaza)
                {
                    baseOrder += infra.OperationalCapacity * infra.Durability;
                }
            }

            PublicOrderIndex = Math.Clamp(baseOrder, 0.05f, 1.0f);
        }

        /// <summary>
        /// Steps monthly maintenance for all districts and infrastructure assets.
        /// Fully or partially covers maintenance from the municipal treasury.
        /// Zero managed allocations.
        /// </summary>
        public void StepMonthlyMaintenance(out float totalRequiredCost, out float fundedRatio)
        {
            float required = 0f;

            for (int i = 0; i < _districts.Count; i++)
            {
                required += _districts[i].MonthlyMaintenanceCostDeben;
            }

            for (int i = 0; i < _infrastructures.Count; i++)
            {
                required += _infrastructures[i].MonthlyMaintenanceCost;
            }

            totalRequiredCost = required;

            if (required <= 0f)
            {
                fundedRatio = 1.0f;
                LastMonthlyMaintenanceSpend = 0f;
                return;
            }

            float available = MunicipalTreasuryDeben;
            float toSpend = MathF.Min(available, required);
            MunicipalTreasuryDeben -= toSpend;
            LastMonthlyMaintenanceSpend = toSpend;

            fundedRatio = toSpend / required;
            bool fullyFunded = fundedRatio >= 0.95f;

            // Apply decay / maintenance to districts
            for (int i = 0; i < _districts.Count; i++)
            {
                _districts[i].StepMonthlyMaintenance(fullyFunded);
            }

            // Apply decay to infrastructure
            for (int i = 0; i < _infrastructures.Count; i++)
            {
                _infrastructures[i].StepMonthlyDecay(fullyFunded, fundedRatio);
            }
        }

        /// <summary>
        /// Evaluates multi-factor Bronze Age settlement evolution (Population, Housing, Food, Water/Sanitation,
        /// Production & Trade, Civic Infrastructure, Admin Capacity, Cultural Prestige) without allocating heap memory.
        /// Returns true if the settlement evolved up a tier.
        /// </summary>
        public bool EvaluateDevelopmentProgression(
            uint population,
            int workshopCount,
            int marketCommodityCount,
            int activeTradeRouteCount,
            float adminCapacity01,
            float culturalPrestige,
            int culturalInstitutionCount,
            bool isCapital)
        {
            float popScore = Math.Clamp(population / 6500f, 0f, 1f);
            float housingFit = population > 0 ? Math.Clamp((float)TotalHousingCapacity / population, 0f, 1.15f) / 1.15f : 0.8f;
            float foodScore = Math.Clamp(FoodSecurityMonths / 6f, 0f, 1f);
            float waterScore = Math.Clamp((1f - WaterStressIndex) * 0.55f + OverallSanitationIndex * 0.45f, 0f, 1f);
            float econScore = Math.Clamp((workshopCount * 0.12f) + (marketCommodityCount * 0.03f) + (activeTradeRouteCount * 0.14f), 0f, 1f);
            float infraScore = Math.Clamp((_districts.Count * 0.12f) + (_infrastructures.Count * 0.14f), 0f, 1f);
            float cultureScore = Math.Clamp((culturalPrestige / 100f) * 0.65f + (culturalInstitutionCount * 0.25f) + (adminCapacity01 * 0.35f), 0f, 1f);

            DevelopmentScore01 = Math.Clamp(
                popScore * 0.22f +
                housingFit * 0.12f +
                foodScore * 0.16f +
                waterScore * 0.14f +
                econScore * 0.16f +
                infraScore * 0.10f +
                cultureScore * 0.10f,
                0f, 1f);

            // Identify transparent binding constraint for player visibility (allocation-free static tokens)
            if (foodScore < 0.55f) NextTierBlocker = "FoodSecurity";
            else if (waterScore < 0.58f) NextTierBlocker = "WaterAccess";
            else if (housingFit < 0.72f) NextTierBlocker = "HousingCapacity";
            else if (econScore < 0.48f) NextTierBlocker = "TradeOutput";
            else if (infraScore < 0.45f) NextTierBlocker = "Infrastructure";
            else if (cultureScore < 0.45f) NextTierBlocker = "CulturalPrestige";
            else NextTierBlocker = DevelopmentTier >= SettlementDevelopmentTier.CeremonialCapital ? "MaxTierReached" : "ReadyToEvolve";

            SettlementDevelopmentTier targetTier;
            if (population >= 4500 && DevelopmentScore01 >= 0.74f && culturalInstitutionCount >= 1 && (isCapital || _districts.Count >= 5))
                targetTier = SettlementDevelopmentTier.CeremonialCapital;
            else if (population >= 3000 && DevelopmentScore01 >= 0.64f && _districts.Count >= 4 && adminCapacity01 >= 0.40f)
                targetTier = SettlementDevelopmentTier.AdministrativeCity;
            else if (population >= 1500 && DevelopmentScore01 >= 0.52f && _districts.Count >= 3)
                targetTier = SettlementDevelopmentTier.UrbanCenter;
            else if (population >= 600 && DevelopmentScore01 >= 0.38f)
                targetTier = SettlementDevelopmentTier.EstablishedTown;
            else if (population >= 180 && DevelopmentScore01 >= 0.22f)
                targetTier = SettlementDevelopmentTier.GrowingVillage;
            else
                targetTier = SettlementDevelopmentTier.AgriculturalHamlet;

            if (targetTier > DevelopmentTier && FoodSecurityMonths >= 1.5f && WaterStressIndex < 0.50f)
            {
                DevelopmentTier = targetTier;
                return true;
            }
            return false;
        }
    }
}
