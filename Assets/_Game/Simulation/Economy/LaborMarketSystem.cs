using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Economy
{
    /// <summary>
    /// Represents the local labor market dynamics for a settlement.
    /// Wages emerge causally from labor supply, firm labor demand, living costs, skill scarcity,
    /// and military recruitment competition.
    /// Invariant: Zero hardcoded universal wage growth; wages fluctuate with market clearing.
    /// </summary>
    public sealed class LaborMarketNode
    {
        public uint SettlementId { get; init; }

        public int TotalLaborSupply { get; set; }
        public int TotalLaborDemand { get; set; }
        public int EmployedWorkers { get; set; }
        public int UnemployedWorkers => Math.Max(0, TotalLaborSupply - EmployedWorkers);
        public float UnemploymentRate => TotalLaborSupply > 0 ? (float)UnemployedWorkers / TotalLaborSupply : 0f;

        public float AverageMonthlyWageDeben { get; set; }
        public float MarketClearingWageDeben => AverageMonthlyWageDeben;
        public float BaseLivingCostDeben { get; set; }
        public float SkillScarcityFactor { get; set; } // 1.0 = normal, 2.0 = severe master artisan scarcity
        public float SeasonalLaborMultiplier { get; set; } // e.g. 1.5x during agricultural sowing and harvest
        public float MilitaryRecruitmentDrain { get; set; } // Labor drawn into standing army

        public LaborMarketNode(uint settlementId, int initialSupply, float initialWageDeben = 0.50f)
        {
            SettlementId = settlementId;
            TotalLaborSupply = Math.Max(10, initialSupply);
            TotalLaborDemand = (int)(TotalLaborSupply * 0.90f);
            EmployedWorkers = TotalLaborDemand;
            AverageMonthlyWageDeben = initialWageDeben;
            BaseLivingCostDeben = 0.35f;
            SkillScarcityFactor = 1.0f;
            SeasonalLaborMultiplier = 1.0f;
            MilitaryRecruitmentDrain = 0f;
        }

        public void RecomputeWages(float localProductivityFactor)
        {
            float effectiveSupply = Math.Max(1f, (TotalLaborSupply - MilitaryRecruitmentDrain));
            float laborTightness = (float)TotalLaborDemand / effectiveSupply; // > 1.0 = worker shortage, < 1.0 = labor surplus

            // Wage emerges from living cost baseline + supply/demand tightness + worker productivity + skill scarcity
            float calculatedWage = BaseLivingCostDeben * laborTightness * localProductivityFactor * SkillScarcityFactor * SeasonalLaborMultiplier;

            // Wage inertia: wages adjust with realistic friction (30% per cycle)
            AverageMonthlyWageDeben = Math.Clamp((AverageMonthlyWageDeben * 0.70f) + (calculatedWage * 0.30f), 0.15f, 5.0f);

            // Market clearing employment
            EmployedWorkers = Math.Min(TotalLaborSupply, TotalLaborDemand);
        }
    }

    public sealed class LaborMarketSystem
    {
        private readonly Dictionary<uint, LaborMarketNode> _nodes = new();

        public IReadOnlyDictionary<uint, LaborMarketNode> Nodes => _nodes;

        public void Clear()
        {
            _nodes.Clear();
        }

        public void RestoreNode(LaborMarketNode node)
        {
            _nodes[node.SettlementId] = node;
        }

        public LaborMarketNode GetOrCreateNode(uint settlementId, int population = 500)
        {
            if (_nodes.TryGetValue(settlementId, out var node))
            {
                return node;
            }

            // Approximate 40% of population forms the active adult labor force
            int laborSupply = (int)(population * 0.40f);
            node = new LaborMarketNode(settlementId, laborSupply);
            _nodes[settlementId] = node;
            return node;
        }

        public void StepMonthly(SimulationWorld world, HouseholdEconomySystem households)
        {
            if (world == null) return;

            foreach (var kvp in _nodes)
            {
                var node = kvp.Value;
                var settlement = world.GetSettlement(node.SettlementId);
                if (settlement == null) continue;

                // 1. Labor Supply derived from demographic cohorts
                int supplySum = 0;
                for (int c = 0; c < settlement.Cohorts.Count; c++)
                {
                    supplySum += (int)settlement.Cohorts[c].Headcount;
                }
                node.TotalLaborSupply = Math.Max(50, (int)(supplySum * 0.45f));

                // 2. Military recruitment drain (opportunity cost of war)
                int militaryRecruits = 0;
                for (int f = 0; f < settlement.Formations.Count; f++)
                {
                    militaryRecruits += (int)settlement.Formations[f].TotalHeadcount;
                }
                node.MilitaryRecruitmentDrain = militaryRecruits * 0.25f;

                // 3. Labor Demand from workshops and municipal projects
                int demandSum = 0;
                for (int w = 0; w < settlement.Workshops.Count; w++)
                {
                    demandSum += 20; // baseline artisan demand per workshop
                }
                // Agricultural labor demand
                demandSum += (int)(supplySum * 0.30f);
                node.TotalLaborDemand = demandSum;

                // 4. Seasonality (Agricultural cycles: Peret sowing and Shemu harvest)
                var season = world.Clock.CurrentDate.CurrentNileSeason;
                node.SeasonalLaborMultiplier = (season == NileSeason.Peret || season == NileSeason.Shemu) ? 1.35f : 0.90f;

                // 5. Living cost influence from household strata
                if (households != null)
                {
                    float avgSpend = 0f;
                    int totalH = 0;
                    for (int s = 0; s < households.Strata.Count; s++)
                    {
                        var st = households.Strata[s];
                        if (st.SettlementId == node.SettlementId)
                        {
                            avgSpend += st.MonthlyExpenditureDeben;
                            totalH += st.Headcount;
                        }
                    }
                    if (totalH > 0)
                    {
                        node.BaseLivingCostDeben = Math.Clamp((avgSpend / totalH) * 1.1f, 0.15f, 2.5f);
                    }
                }

                // 6. Productivity factor
                float productivity = 1.0f;
                var municipality = world.Municipalities?.GetMunicipality(node.SettlementId);
                if (municipality != null)
                {
                    productivity += municipality.SpecializationConfidence * 0.3f;
                }

                // Recompute market wages
                node.RecomputeWages(productivity);
            }
        }
    }
}
