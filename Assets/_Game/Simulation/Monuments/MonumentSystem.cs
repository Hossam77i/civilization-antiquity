using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Diplomacy;
using Game.Simulation.Engines;
using Game.Simulation.Government;
using Game.Simulation.Health;
using Game.Simulation.Military;
using Game.Simulation.Politics;
using Game.Simulation.Population;
using Game.Simulation.Trade;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Master coordinator for Great Projects, public works, religious temples, fortresses,
    /// and emergent historical wonders. Integrates 8 focused architectural sub-engines without
    /// collapsing into a monolithic God Object.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class MonumentSystem
    {
        // Core Project Entity List
        private readonly List<MonumentProject> _projects = new(32);

        // Sub-Engines
        public ProjectProposalEngine Proposals { get; } = new();
        public ProjectFeasibilityEngine Feasibility { get; } = new();
        public ProjectEngineeringEngine Engineering { get; } = new();
        public ProjectFinanceEngine Finance { get; } = new();
        public ProjectLaborEngine Labor { get; } = new();
        public ProjectConstructionEngine Construction { get; } = new();
        public ProjectMaintenanceEngine Maintenance { get; } = new();
        public ProjectSignificanceEngine Significance { get; } = new();

        // ID Generators
        private uint _nextProjectId = 1;
        private uint _nextLayerId = 1;

        #region Public Accessors

        public IReadOnlyList<MonumentProject> Projects => _projects;

        public uint NextProjectId { get => _nextProjectId; set => _nextProjectId = value; }
        public uint NextLayerId { get => _nextLayerId; set => _nextLayerId = value; }

        #endregion

        #region Project Registration & Management

        public MonumentProject RegisterProject(
            string name,
            MonumentCategory category,
            string specificType,
            uint kingdomId,
            uint settlementId,
            ushort territoryId,
            ProjectSponsorType sponsorType,
            HistoricalDate currentDate,
            float complexity = 3.0f,
            EngineeringDiscipline engineering = EngineeringDiscipline.StructuralMasonry,
            float budgetDeben = 1000f,
            float maintenanceDeben = 15f,
            SimulationChronicle chronicle = null)
        {
            var project = Proposals.ProposeProject(
                _nextProjectId++,
                name,
                category,
                specificType,
                kingdomId,
                settlementId,
                territoryId,
                sponsorType,
                currentDate,
                complexity,
                engineering,
                budgetDeben,
                maintenanceDeben,
                chronicle);

            _projects.Add(project);
            return project;
        }

        public MonumentProject FindProject(uint projectId)
        {
            for (int i = 0; i < _projects.Count; i++)
            {
                if (_projects[i].ProjectId == projectId) return _projects[i];
            }
            return null;
        }

        public void RestoreProject(MonumentProject project)
        {
            if (project != null)
            {
                _projects.Add(project);
            }
        }

        public void ClearAll()
        {
            _projects.Clear();
            _nextProjectId = 1;
            _nextLayerId = 1;
        }

        #endregion

        #region Simulation Steps

        /// <summary>
        /// Daily step: continuous physical construction progress.
        /// Zero allocations.
        /// </summary>
        public void StepDaily(HistoricalDate currentDate, SimulationChronicle chronicle)
        {
            for (int i = 0; i < _projects.Count; i++)
            {
                var p = _projects[i];
                if (p.IsActiveConstruction)
                {
                    Construction.StepConstruction(p, Significance, chronicle, currentDate);
                }
            }
        }

        /// <summary>
        /// Weekly step: labor provisioning, food ration consumption, camp health, and financing.
        /// Zero allocations.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MarketState> markets,
            Dictionary<uint, PolityState> polities,
            HealthEngine health,
            PoliticsEngine politics,
            CultureEngine culture,
            SimulationChronicle chronicle,
            TradeNetworkEngine trade = null)
        {
            for (int i = 0; i < _projects.Count; i++)
            {
                var p = _projects[i];

                if (p.IsActiveConstruction)
                {
                    SettlementState settlement = null;
                    settlements?.TryGetValue(p.SettlementId, out settlement);

                    MarketState market = null;
                    markets?.TryGetValue(p.SettlementId, out market);

                    PolityState polity = null;
                    polities?.TryGetValue(p.KingdomId, out polity);

                    // 0a. Assign available settlement laborers if site has no allocated crew yet
                    if (p.TotalAssignedWorkers <= 0 && settlement?.Workforce != null && settlement.Workforce.Laborers > 0)
                    {
                        int assignCount = (int)Math.Min(120u, Math.Max(20u, settlement.Workforce.Laborers / 3u));
                        p.AssignLabor(LaborCohortType.CorveeFarmer, assignCount);
                    }

                    // 0b. Pull real physical material deliveries from local settlement market if needed
                    // Civic urban buildings consume materials upfront via CommandProcessor/allocation rather than weekly monument stone hauls.
                    if (market != null && p.Category != MonumentCategory.Urban)
                    {
                        foreach (var kvp in p.RequiredMaterials)
                        {
                            float neededRemaining = kvp.Value - p.GetConsumedMaterial(kvp.Key);
                            if (neededRemaining <= 0.01f) continue;
                            float currentlyDelivered = p.GetDeliveredMaterial(kvp.Key);
                            if (currentlyDelivered >= 30f) continue;

                            if (market.TryGetRecord(kvp.Key, out var rec) && rec.CurrentStock > 0.5f)
                            {
                                float batch = Math.Min(Math.Min(35f, neededRemaining), rec.CurrentStock);
                                rec.CurrentStock -= batch;
                                market.UpdateRecord(rec);
                                p.DeliverMaterial(kvp.Key, batch);
                            }
                        }
                    }

                    // 1. Labor & Camp Support
                    Labor.StepLabor(p, settlement, market, health, chronicle, currentDate);

                    // 2. Financing & Corruption Skimming
                    Finance.StepFinancing(p, polity, politics, chronicle, currentDate);
                }
                else if (p.IsOperational)
                {
                    if (!p.CompletionEffectApplied)
                    {
                        p.CompletionEffectApplied = true;
                        PolityState completedPolity = null;
                        polities?.TryGetValue(p.KingdomId, out completedPolity);
                        if (completedPolity != null)
                        {
                            completedPolity.Stability = Math.Min(1.0f, completedPolity.Stability + 0.03f);
                            completedPolity.Legitimacy = Math.Min(1.0f, completedPolity.Legitimacy + 0.04f);
                        }
                        if (trade?.Storages != null && p.Name.IndexOf("Granary", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            for (int st = 0; st < trade.Storages.Count; st++)
                            {
                                if (trade.Storages[st].SettlementId == p.SettlementId)
                                {
                                    trade.Storages[st].CapacityTons += 400f;
                                    break;
                                }
                            }
                        }
                    }

                    // Cultural & Tourism benefits
                    Significance.ApplyCulturalAndTourismEffects(p, culture, currentDate);
                }
            }
        }

        /// <summary>
        /// Monthly step: structural maintenance, degradation of neglected monuments,
        /// and emergent significance reassessment.
        /// Zero allocations.
        /// </summary>
        public void StepMonthly(
            HistoricalDate currentDate,
            Dictionary<uint, PolityState> polities,
            SimulationChronicle chronicle)
        {
            for (int i = 0; i < _projects.Count; i++)
            {
                var p = _projects[i];

                if (p.IsOperational)
                {
                    // Monthly maintenance and structural condition preservation
                    Maintenance.StepMonthlyMaintenance(p, polities, chronicle, currentDate);

                    // Emergent wonder evaluation
                    Significance.EvaluateSignificance(p, chronicle, currentDate);
                }
            }
        }

        #endregion
    }
}
