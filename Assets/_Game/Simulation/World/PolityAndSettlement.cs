using System;
using System.Collections.Generic;
using System.Linq;
using Game.Economy.Agriculture;
using Game.Simulation.Crafts;
using Game.Simulation.Government;
using Game.Simulation.Military;
using Game.Simulation.Population;

namespace Game.Simulation.World
{
    /// <summary>
    /// Sovereign kingdom, principality, or nomadic confederation state.
    /// Tracks royal treasury, national granary stores, administrative institutions,
    /// state capacity, legitimacy, and taxation policies.
    /// </summary>
    public sealed class PolityState
    {
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public float TreasurySilverDeben { get; set; }
        public float GranaryGrainTons { get; set; }
        public uint CapitalSettlementId { get; set; }

        // Government & Institutional Capability
        public GovernmentStructure Structure { get; set; }
        public StateCapacity Capacity { get; set; }
        public GovernmentBudget Budget { get; }

        // Political State & Stability
        public float Legitimacy { get; set; } = 0.85f;         // 0.0 to 1.0 (Divine authority, elite consent, lawfulness)
        public float Stability { get; set; } = 0.85f;          // 0.0 to 1.0 (Public order, revolt risk)
        public float AverageCorruption { get; set; } = 0.05f;  // 0.0 to 1.0 (Graft and revenue leakage)
        public float PublicDiscontent { get; set; } = 0.10f;   // 0.0 to 1.0 (Famine, heavy taxation, war weariness)

        // Civilizational Lifecycle (Phase 4.5)
        public PolityLifecycleStage LifecycleStage { get; set; } = PolityLifecycleStage.Prospering;
        public string LifecycleNarrative { get; set; } = "Civilization is in an era of stable prosperity.";
        public int MonthsInCurrentStage { get; set; } = 0;

        private readonly List<uint> _institutionIds = new(8);
        private readonly List<TaxObligationPolicy> _taxPolicies = new(6);
        private readonly List<ActivePolicy> _activePolicies = new(6);
        private readonly List<TaxAssessmentRecord> _recentTaxAssessments = new(12);

        public IReadOnlyList<uint> InstitutionIds => _institutionIds;
        public IReadOnlyList<TaxObligationPolicy> TaxPolicies => _taxPolicies;
        public IReadOnlyList<ActivePolicy> ActivePolicies => _activePolicies;
        public IReadOnlyList<TaxAssessmentRecord> RecentTaxAssessments => _recentTaxAssessments;

        public PolityState(uint kingdomId, string name, float initialTreasuryDeben, float initialGrainTons, uint capitalId = 1)
        {
            KingdomId = kingdomId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            TreasurySilverDeben = initialTreasuryDeben;
            GranaryGrainTons = initialGrainTons;
            CapitalSettlementId = capitalId;

            Structure = GovernmentStructure.CreateBronzeAgePalaceMonarchy();
            Capacity = StateCapacity.CreateDefault(0.5f);
            Budget = new GovernmentBudget();

            // Default historical obligations
            _taxPolicies.Add(TaxObligationPolicy.DefaultHarvestTithes);
            _taxPolicies.Add(TaxObligationPolicy.DefaultMarketTariffs);
            _taxPolicies.Add(TaxObligationPolicy.DefaultMiningRoyalties);
        }

        public void AddInstitution(uint institutionId)
        {
            if (institutionId > 0 && !_institutionIds.Contains(institutionId))
                _institutionIds.Add(institutionId);
        }

        public void AddTaxPolicy(TaxObligationPolicy policy)
        {
            if (policy != null && !_taxPolicies.Contains(policy))
                _taxPolicies.Add(policy);
        }

        public void ClearTaxPolicies() => _taxPolicies.Clear();

        public void AddActivePolicy(ActivePolicy policy)
        {
            if (policy != null && !_activePolicies.Contains(policy))
                _activePolicies.Add(policy);
        }

        public void AddTaxAssessment(TaxAssessmentRecord record)
        {
            if (record == null) return;
            if (_recentTaxAssessments.Count >= 24)
                _recentTaxAssessments.RemoveAt(0);
            _recentTaxAssessments.Add(record);
        }
    }

    /// <summary>
    /// Local municipal settlement center (e.g. Thebes, Memphis, Byblos).
    /// Holds population cohorts, workshops, barracks, and connects to agricultural parcels.
    /// </summary>
    public sealed class SettlementState
    {
        public uint SettlementId { get; init; }
        public uint KingdomId { get; set; }
        public ushort TerritoryId { get; init; }
        public string Name { get; init; }
        public uint AssociatedMarketId { get; set; }

        private readonly List<DemographicCohort> _cohorts;
        private readonly List<Workshop> _workshops;
        private readonly List<MilitaryFormation> _formations;

        public IReadOnlyList<DemographicCohort> Cohorts => _cohorts;
        public IReadOnlyList<Workshop> Workshops => _workshops;
        public IReadOnlyList<MilitaryFormation> Formations => _formations;
        public SettlementWorkforceState Workforce { get; } = new();

        public uint TotalPopulation
        {
            get
            {
                uint sum = 0;
                for (int i = 0; i < _cohorts.Count; i++)
                {
                    sum += _cohorts[i].Headcount;
                }
                return sum;
            }
        }

        public SettlementState(uint settlementId, uint kingdomId, ushort territoryId, string name, uint marketId)
        {
            SettlementId = settlementId;
            KingdomId = kingdomId;
            TerritoryId = territoryId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            AssociatedMarketId = marketId;
            _cohorts = new List<DemographicCohort>(8);
            _workshops = new List<Workshop>(4);
            _formations = new List<MilitaryFormation>(4);
        }

        public void AddCohort(DemographicCohort cohort) => _cohorts.Add(cohort);
        public void AddWorkshop(Workshop workshop) => _workshops.Add(workshop);
        public void AddFormation(MilitaryFormation formation) => _formations.Add(formation);
    }
}
