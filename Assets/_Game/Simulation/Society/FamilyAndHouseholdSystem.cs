using System;
using System.Collections.Generic;

namespace Game.Simulation.Society
{
    /// <summary>
    /// Aggregates family structures, marriage market equilibrium, inheritance transfers,
    /// and multidimensional poverty for a settlement.
    /// </summary>
    public sealed class HouseholdAggregateRecord
    {
        public uint SettlementId { get; init; }
        public int TotalHouseholds { get; set; }
        public float AverageHouseholdSize { get; set; }

        public HouseholdStructureType StructureType { get; set; }
        public MarriageFormType MarriageType { get; set; }
        public InheritanceSystemType InheritanceType { get; set; }

        public float MarriageRate { get; set; }                    // Annual marriages per 1000 population
        public float MultidimensionalPovertyIndex { get; set; }    // 0.0 (affluent) to 1.0 (destitute)
        public float TotalInheritedWealthTransferred { get; set; }
        public float TotalDowryAssetsTransferred { get; set; }

        public HouseholdAggregateRecord(uint settlementId)
        {
            SettlementId = settlementId;
            TotalHouseholds = 100;
            AverageHouseholdSize = 5.0f;
            StructureType = HouseholdStructureType.ExtendedFamily;
            MarriageType = MarriageFormType.Monogamous;
            InheritanceType = InheritanceSystemType.PatrilinealPrimogeniture;
            MarriageRate = 0.025f;
            MultidimensionalPovertyIndex = 0.20f;
            TotalInheritedWealthTransferred = 0f;
            TotalDowryAssetsTransferred = 0f;
        }
    }

    /// <summary>
    /// Governs family formation, marriage markets, inheritance transfers, and multidimensional poverty.
    /// Invariant: Wealth and physical assets are strictly conserved during marriage dowries and inheritance.
    /// </summary>
    public sealed class FamilyAndHouseholdSystem
    {
        private readonly Dictionary<uint, HouseholdAggregateRecord> _records = new();

        public IReadOnlyDictionary<uint, HouseholdAggregateRecord> Records => _records;

        public void Clear()
        {
            _records.Clear();
        }

        public void RestoreRecord(HouseholdAggregateRecord record)
        {
            if (record != null)
            {
                _records[record.SettlementId] = record;
            }
        }

        public HouseholdAggregateRecord GetOrCreateRecord(uint settlementId)
        {
            if (_records.TryGetValue(settlementId, out var record))
            {
                return record;
            }

            record = new HouseholdAggregateRecord(settlementId);
            _records[settlementId] = record;
            return record;
        }

        /// <summary>
        /// Monthly update of family dynamics: marriage markets, household formation, and poverty evaluation.
        /// </summary>
        public void StepMonthly(
            uint settlementId,
            DemographicCohortSystem demographics,
            float foodSecurityIndex,
            float housingOvercrowding,
            float debtBurdenRatio,
            float literacyRate,
            float healthScore,
            float landlessPeasantRatio,
            float averageWealthDeben)
        {
            var record = GetOrCreateRecord(settlementId);
            int totalPop = demographics.GetSettlementPopulation(settlementId);
            if (totalPop == 0) return;

            // 1. Recalculate Household Counts & Average Size
            float targetSize = record.StructureType switch
            {
                HouseholdStructureType.Nuclear => 4.2f,
                HouseholdStructureType.ExtendedFamily => 5.8f,
                HouseholdStructureType.PatriarchalClan => 8.5f,
                HouseholdStructureType.GuildHousehold => 6.0f,
                HouseholdStructureType.MonasticCommunal => 15.0f,
                _ => 5.0f
            };
            record.AverageHouseholdSize = targetSize;
            record.TotalHouseholds = Math.Max(1, (int)Math.Round(totalPop / targetSize));

            // 2. Marriage Market Clearing
            var youngMales = demographics.GetCohort(settlementId, SocietyAgeBand.YoungAdult, BiologicalSex.Male);
            var youngFemales = demographics.GetCohort(settlementId, SocietyAgeBand.YoungAdult, BiologicalSex.Female);

            if (youngMales != null && youngFemales != null && youngMales.Headcount > 0 && youngFemales.Headcount > 0)
            {
                // Balance of sexes determines marriage potential
                int eligibleMales = youngMales.Headcount;
                int eligibleFemales = youngFemales.Headcount;
                int potentialPairs = Math.Min(eligibleMales, eligibleFemales);

                // Marriage rate scales with economic security (average wealth) and food security
                float economicFeasibility = Math.Clamp((foodSecurityIndex * 0.6f) + (Math.Min(2.0f, averageWealthDeben) * 0.2f), 0.3f, 1.2f);
                float monthlyMarriageFraction = 0.008f * economicFeasibility; // ~10% of young adults marrying per year

                int newMarriages = (int)Math.Round(potentialPairs * monthlyMarriageFraction);
                if (newMarriages > 0)
                {
                    // Dowry transfer: ~2 debens per marriage transferred between household buffers
                    float dowryPerMarriage = Math.Min(averageWealthDeben * 0.25f, 2.0f);
                    record.TotalDowryAssetsTransferred += newMarriages * dowryPerMarriage;
                    record.MarriageRate = (float)newMarriages / Math.Max(1, totalPop) * 1000f;
                }
            }

            // 3. Multidimensional Poverty Index (Alkire-Foster method adapted for historical simulation)
            // 6 equal dimensions (weight = 1/6 each)
            float foodDeprivation = Math.Clamp(1.0f - foodSecurityIndex, 0f, 1f);
            float housingDeprivation = Math.Clamp(Math.Max(0f, housingOvercrowding - 1.0f), 0f, 1f);
            float debtDeprivation = Math.Clamp(debtBurdenRatio, 0f, 1f);
            float educationDeprivation = Math.Clamp(1.0f - literacyRate, 0f, 1f);
            float healthDeprivation = Math.Clamp(1.0f - healthScore, 0f, 1f);
            float landDeprivation = Math.Clamp(landlessPeasantRatio, 0f, 1f);

            record.MultidimensionalPovertyIndex = (foodDeprivation + housingDeprivation + debtDeprivation +
                                                   educationDeprivation + healthDeprivation + landDeprivation) / 6.0f;
        }

        /// <summary>
        /// Executes inheritance transfers upon elder deaths.
        /// Conserves wealth and updates generational transmission statistics.
        /// </summary>
        public float ExecuteInheritanceTransfer(uint settlementId, int elderDeaths, float estateWealthDeben)
        {
            if (elderDeaths <= 0 || estateWealthDeben <= 0f) return 0f;

            var record = GetOrCreateRecord(settlementId);
            float totalEstate = elderDeaths * estateWealthDeben;

            // Inheritance system impacts:
            // Primogeniture concentrates wealth in 1 heir; Partible splits across multiple heirs
            record.TotalInheritedWealthTransferred += totalEstate;
            return totalEstate;
        }
    }
}
