#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Master cross-domain cascade engine modeling nonlinear systemic propagation across civilization domains.
    /// Connects shocks in Food/Energy/Finance/Institutions/Demographics into physical systemic ripples.
    /// </summary>
    public sealed class CrossDomainCascadeEngine
    {
        private readonly SimulationWorld _world;
        private readonly CampaignState _state;
        private readonly CampaignConfiguration _config;
        private readonly HistoricalChronicleDag _dag;

        private bool _hasActiveCascades;

        public CrossDomainCascadeEngine(SimulationWorld world, CampaignState state, CampaignConfiguration config, HistoricalChronicleDag dag)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _dag = dag ?? throw new ArgumentNullException(nameof(dag));
        }

        public bool HasActiveCascades => _hasActiveCascades;

        /// <summary>
        /// Initiates a causal cascade from one domain into another with specific magnitude.
        /// </summary>
        public CascadeEventRecord TriggerCascade(uint originPolityId, CrisisDomain source, CrisisDomain target, float magnitude)
        {
            uint cascadeId = _state.AllocateCascadeId();
            var cascade = new CascadeEventRecord
            {
                CascadeId = cascadeId,
                OriginPolityId = originPolityId,
                SourceDomain = source,
                TargetDomain = target,
                TransmittedMagnitude = Math.Clamp(magnitude, 0.05f, 1.0f),
                ResidualDamping = _config.CascadeDampingFactor,
                RemainingTicks = 30,
                IsActive = true
            };

            _state.ActiveCascades.Add(cascade);
            _hasActiveCascades = true;

            // Record in chronicle DAG
            var currentDate = _world.Clock.CurrentDate;
            var node = _dag.AddNode(
                currentDate,
                originPolityId,
                "CrossDomainCascade",
                $"{source} Cascaded into {target}",
                $"Systemic shock transmitted from {source} into {target} with initial intensity {magnitude:P0}.",
                significance: magnitude * 0.8f,
                domain: target);

            return cascade;
        }

        public void StepDaily()
        {
            if (!_hasActiveCascades)
                return;

            int activeCount = 0;
            for (int i = _state.ActiveCascades.Count - 1; i >= 0; i--)
            {
                var cascade = _state.ActiveCascades[i];
                if (!cascade.IsActive)
                    continue;

                ApplyCascadeImpact(cascade);

                cascade.RemainingTicks--;
                cascade.TransmittedMagnitude *= cascade.ResidualDamping;

                if (cascade.RemainingTicks <= 0 || cascade.TransmittedMagnitude < 0.01f)
                {
                    cascade.IsActive = false;
                }
                else
                {
                    activeCount++;
                }
            }

            _hasActiveCascades = activeCount > 0;
        }

        private void ApplyCascadeImpact(CascadeEventRecord cascade)
        {
            uint polityId = cascade.OriginPolityId;
            float mag = cascade.TransmittedMagnitude;

            if (_state.Profiles.TryGetValue(polityId, out var profile))
            {
                profile.CrisisVulnerability = Math.Clamp(profile.CrisisVulnerability + mag * 0.02f, 0f, 1f);
                profile.InstitutionalHealth = Math.Clamp(profile.InstitutionalHealth - mag * 0.01f, 0.05f, 1f);
            }

            switch (cascade.TargetDomain)
            {
                case CrisisDomain.Famine:
                    // Dampen agricultural efficiency & population nutrition
                    if (_world.Agriculture != null && profile != null)
                    {
                        profile.StateCapacityScore = Math.Max(0.1f, profile.StateCapacityScore - mag * 0.05f);
                    }
                    break;

                case CrisisDomain.Epidemic:
                    // Increase mortality pressure on demographic cohorts
                    if (_world.Health != null && profile != null)
                    {
                        profile.CulturalCohesion = Math.Max(0.2f, profile.CulturalCohesion - mag * 0.03f);
                    }
                    break;

                case CrisisDomain.Financial:
                    // Impair treasury and commerce throughput
                    if (profile != null)
                    {
                        profile.CumulativeGdpSilver = Math.Max(0.0, profile.CumulativeGdpSilver * (1.0 - mag * 0.05));
                    }
                    break;

                case CrisisDomain.Energy:
                    // Impair manufacturing and transportation
                    if (profile != null)
                    {
                        profile.EnergyConsumptionMegaJoules = Math.Max(0f, profile.EnergyConsumptionMegaJoules * (1.0f - mag * 0.1f));
                        profile.IndustrializationProgress = Math.Max(0f, profile.IndustrializationProgress - mag * 0.02f);
                    }
                    break;

                case CrisisDomain.SocialUnrest:
                case CrisisDomain.InstitutionalDecay:
                    if (profile != null)
                    {
                        profile.InstitutionalHealth = Math.Max(0.05f, profile.InstitutionalHealth - mag * 0.05f);
                        profile.StateCapacityScore = Math.Max(0.1f, profile.StateCapacityScore - mag * 0.04f);
                    }
                    break;
            }
        }

        public void ClearAll()
        {
            _state.ActiveCascades.Clear();
            _hasActiveCascades = false;
        }
    }
}
