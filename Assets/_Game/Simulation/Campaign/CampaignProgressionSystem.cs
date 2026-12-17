#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Progression and SimLOD scheduling engine.
    /// Manages emergent era transitions based on causal physical prerequisites rather than calendar dates.
    /// </summary>
    public sealed class CampaignProgressionSystem
    {
        private readonly SimulationWorld _world;
        private readonly CampaignState _state;
        private readonly HistoricalChronicleDag _dag;

        public CampaignProgressionSystem(SimulationWorld world, CampaignState state, HistoricalChronicleDag dag)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _dag = dag ?? throw new ArgumentNullException(nameof(dag));
        }

        public void StepMonthly()
        {
            EvaluatePolityProgression();
        }

        public void StepAnnual()
        {
            RecordCivilizationMetrics();
        }

        /// <summary>
        /// Evaluates each polity's material, technological, and institutional conditions for emergent era transition.
        /// </summary>
        public void EvaluatePolityProgression()
        {
            foreach (var kvp in _state.Profiles)
            {
                var profile = kvp.Value;
                var previousEra = profile.CurrentEra;
                var nextEra = CheckEmergentEra(profile);

                if (nextEra > previousEra)
                {
                    profile.CurrentEra = nextEra;
                    var date = _world.Clock.CurrentDate;
                    var node = _dag.AddNode(
                        date,
                        profile.PolityId,
                        "EraTransition",
                        $"{profile.PolityName} Emerged Into {nextEra} Era",
                        $"{profile.PolityName} successfully fulfilled technological and institutional prerequisites for the {nextEra} Era.",
                        significance: 0.95f);

                    if (profile.Trajectory == CivilizationTrajectory.Stagnating)
                    {
                        profile.Trajectory = CivilizationTrajectory.Flourishing;
                    }
                }

                // Update trajectory based on current health, crises, and state capacity
                UpdateTrajectory(profile);
            }
        }

        private HistoricalEra CheckEmergentEra(PolityCampaignProfileRecord p)
        {
            // Causal evaluation of physical prerequisites
            if (p.CurrentEra == HistoricalEra.Prehistoric)
            {
                if (p.CurrentPopulation >= 1000 || p.ArableLandHectares >= 200f)
                    return HistoricalEra.Archaic;
            }
            if (p.CurrentEra == HistoricalEra.Archaic)
            {
                if (p.MineralOutputAnnualTons >= 50f || p.StateCapacityScore >= 0.25f)
                    return HistoricalEra.BronzeAge;
            }
            if (p.CurrentEra == HistoricalEra.BronzeAge)
            {
                if (p.MineralOutputAnnualTons >= 150f && p.TechnologicalSophistication >= 0.15f)
                    return HistoricalEra.IronAge;
            }
            if (p.CurrentEra == HistoricalEra.IronAge)
            {
                if (p.StateCapacityScore >= 0.50f && p.InstitutionalHealth >= 0.50f && p.CumulativeGdpSilver >= 5000)
                    return HistoricalEra.Classical;
            }
            if (p.CurrentEra == HistoricalEra.Classical)
            {
                if (p.CulturalCohesion >= 0.60f && p.ArableLandHectares >= 1000f)
                    return HistoricalEra.Medieval;
            }
            if (p.CurrentEra == HistoricalEra.Medieval)
            {
                if (p.TechnologicalSophistication >= 0.40f && p.StateCapacityScore >= 0.65f)
                    return HistoricalEra.EarlyModern;
            }
            if (p.CurrentEra == HistoricalEra.EarlyModern)
            {
                // Industrialization prerequisite: high energy consumption, mineral output, machine tools/steam
                if (p.IndustrializationProgress >= 0.30f || (p.EnergyConsumptionMegaJoules >= 5000f && p.MineralOutputAnnualTons >= 500f))
                    return HistoricalEra.Industrial;
            }
            if (p.CurrentEra == HistoricalEra.Industrial)
            {
                if (p.IndustrializationProgress >= 0.75f && p.TechnologicalSophistication >= 0.70f)
                    return HistoricalEra.Modern;
            }

            return p.CurrentEra;
        }

        private void UpdateTrajectory(PolityCampaignProfileRecord p)
        {
            if (p.ActiveCrisisCount >= 2 || p.InstitutionalHealth < 0.20f)
            {
                p.Trajectory = p.InstitutionalHealth < 0.10f ? CivilizationTrajectory.Collapsing : CivilizationTrajectory.InCrisis;
            }
            else if (p.InstitutionalHealth > 0.80f && p.StateCapacityScore > 0.70f && p.ActiveCrisisCount == 0)
            {
                p.Trajectory = CivilizationTrajectory.Ascendant;
            }
            else if (p.InstitutionalHealth >= 0.50f && p.StateCapacityScore >= 0.40f)
            {
                p.Trajectory = CivilizationTrajectory.Stable;
            }
            else
            {
                p.Trajectory = CivilizationTrajectory.Stagnating;
            }
        }

        private void RecordCivilizationMetrics()
        {
            uint totalPop = 0;
            double totalGdp = 0.0;
            float totalInd = 0f;
            int totalCrises = 0;

            foreach (var kvp in _state.Profiles)
            {
                var p = kvp.Value;
                totalPop += p.CurrentPopulation;
                totalGdp += p.CumulativeGdpSilver;
                totalInd += p.IndustrializationProgress;
                totalCrises += p.ActiveCrisisCount;
            }

            var metric = new CivilizationSummaryMetric
            {
                Date = _world.Clock.CurrentDate,
                GlobalPopulation = totalPop,
                GlobalTreasurySilver = totalGdp,
                GlobalIndustrialOutput = totalInd,
                ActiveTradeRouteCount = _world.Trade?.Routes?.Count ?? 0,
                GlobalAverageLivingStandard = _state.Profiles.Count > 0 ? totalInd / _state.Profiles.Count : 0f,
                ActiveCrisisCount = totalCrises
            };

            _state.HistoricalMetrics.Add(metric);
        }
    }
}
