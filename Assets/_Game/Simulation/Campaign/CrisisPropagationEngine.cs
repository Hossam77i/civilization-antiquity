#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Campaign
{
    /// <summary>
    /// Crisis propagation and management engine.
    /// Manages incubation, escalation, contagion, containment, and resolution of systemic crises.
    /// </summary>
    public sealed class CrisisPropagationEngine
    {
        private readonly SimulationWorld _world;
        private readonly CampaignState _state;
        private readonly CampaignConfiguration _config;
        private readonly HistoricalChronicleDag _dag;
        private readonly CrossDomainCascadeEngine _cascades;

        private bool _hasActiveCrises;

        public CrisisPropagationEngine(
            SimulationWorld world,
            CampaignState state,
            CampaignConfiguration config,
            HistoricalChronicleDag dag,
            CrossDomainCascadeEngine cascades)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _dag = dag ?? throw new ArgumentNullException(nameof(dag));
            _cascades = cascades ?? throw new ArgumentNullException(nameof(cascades));
        }

        public bool HasActiveCrises => _hasActiveCrises;
        public IReadOnlyDictionary<uint, CampaignCrisisRecord> Crises => _state.Crises;

        public CampaignCrisisRecord CreateCrisis(
            CrisisDomain domain,
            uint originPolityId,
            string name,
            float initialSeverity = 0.3f,
            HistoricalDate? startDate = null)
        {
            var date = startDate ?? _world.Clock.CurrentDate;
            uint crisisId = _state.AllocateCrisisId();
            var crisis = new CampaignCrisisRecord(crisisId, domain, originPolityId, name, date)
            {
                Severity = Math.Clamp(initialSeverity, 0.1f, 1.0f),
                Phase = CrisisPhase.Incubation,
                ContagionRate = _config.CrisisContagionBaseRate
            };

            // Register trigger in Chronicle DAG
            var node = _dag.AddNode(
                date,
                originPolityId,
                "CrisisOrigin",
                $"{name} Outbreak",
                $"Outbreak of {domain} crisis in polity {originPolityId} with initial severity {initialSeverity:P0}.",
                significance: Math.Clamp(initialSeverity * 0.9f, 0.3f, 1.0f),
                domain: domain);

            crisis.TriggerEventNodeId = node.NodeId;
            _state.Crises[crisisId] = crisis;
            _hasActiveCrises = true;

            if (_state.Profiles.TryGetValue(originPolityId, out var profile))
            {
                profile.ActiveCrisisCount++;
                if (profile.Trajectory != CivilizationTrajectory.Collapsing)
                {
                    profile.Trajectory = CivilizationTrajectory.InCrisis;
                }
            }

            return crisis;
        }

        public void EscalateCrisis(uint crisisId, float deltaSeverity)
        {
            if (!_state.Crises.TryGetValue(crisisId, out var crisis))
                return;

            crisis.Severity = Math.Clamp(crisis.Severity + deltaSeverity, 0f, 1.0f);
            if (crisis.Severity >= 0.7f && crisis.Phase < CrisisPhase.Acute)
            {
                crisis.Phase = CrisisPhase.Acute;
                var date = _world.Clock.CurrentDate;
                var node = _dag.AddNode(
                    date,
                    crisis.OriginPolityId,
                    "CrisisEscalation",
                    $"{crisis.Name} Reached Acute Crisis",
                    $"Crisis {crisis.Name} escalated to critical emergency level ({crisis.Severity:P0}).",
                    significance: 0.85f,
                    domain: crisis.Domain);

                _dag.AddEdge(crisis.TriggerEventNodeId, node.NodeId, CausalRelationType.DirectCause, 1.0f, "Severity escalated past critical threshold");
            }
            else if (crisis.Severity >= 0.4f && crisis.Phase < CrisisPhase.Escalation)
            {
                crisis.Phase = CrisisPhase.Escalation;
            }
        }

        public void ContainCrisis(uint crisisId, float containmentInvestmentSilver)
        {
            if (!_state.Crises.TryGetValue(crisisId, out var crisis))
                return;

            crisis.ContainmentEffort += containmentInvestmentSilver * 0.001f;
            float reduction = Math.Min(crisis.Severity * 0.5f, containmentInvestmentSilver * 0.0005f);
            crisis.Severity = Math.Max(0.0f, crisis.Severity - reduction);

            if (crisis.Severity <= 0.15f)
            {
                crisis.Phase = CrisisPhase.Recovery;
            }
        }

        public void ResolveCrisis(uint crisisId)
        {
            if (!_state.Crises.TryGetValue(crisisId, out var crisis))
                return;

            crisis.Phase = CrisisPhase.Recovery;
            crisis.Severity = 0.0f;
            crisis.EndDate = _world.Clock.CurrentDate;

            if (_state.Profiles.TryGetValue(crisis.OriginPolityId, out var profile))
            {
                profile.ActiveCrisisCount = Math.Max(0, profile.ActiveCrisisCount - 1);
                profile.TotalCrisesSurvived++;
                if (profile.ActiveCrisisCount == 0 && profile.Trajectory == CivilizationTrajectory.InCrisis)
                {
                    profile.Trajectory = CivilizationTrajectory.Rebuilding;
                }
            }

            var node = _dag.AddNode(
                _world.Clock.CurrentDate,
                crisis.OriginPolityId,
                "CrisisResolution",
                $"{crisis.Name} Resolved",
                $"Crisis {crisis.Name} was contained and resolved after {crisis.DurationDays} days.",
                significance: 0.6f,
                domain: crisis.Domain);

            _dag.AddEdge(crisis.TriggerEventNodeId, node.NodeId, CausalRelationType.MitigatingFactor, 0.9f, "Containment measures successful");
        }

        public void StepDaily()
        {
            if (!_hasActiveCrises)
                return;

            int activeCount = 0;
            foreach (var kvp in _state.Crises)
            {
                var crisis = kvp.Value;
                if (crisis.Phase == CrisisPhase.Recovery && crisis.Severity <= 0.01f)
                    continue;

                crisis.DurationDays++;
                activeCount++;

                // Severity dynamics
                if (crisis.Phase == CrisisPhase.Incubation && crisis.DurationDays > 14)
                {
                    crisis.Phase = CrisisPhase.Escalation;
                    crisis.Severity = Math.Clamp(crisis.Severity + 0.05f, 0f, 1f);
                }
                else if (crisis.Phase == CrisisPhase.Acute)
                {
                    // Casualties and economic losses accumulate
                    uint dailyCasualties = (uint)(crisis.Severity * 50);
                    crisis.DirectCasualties += dailyCasualties;
                    crisis.EconomicLossSilver += crisis.Severity * 200.0;

                    // Trigger cross-domain cascade if acute for more than 30 days
                    if (crisis.DurationDays % 30 == 0 && _config.EnableCrossDomainCascades)
                    {
                        CrisisDomain cascadeTarget = crisis.Domain switch
                        {
                            CrisisDomain.Famine => CrisisDomain.Epidemic,
                            CrisisDomain.Epidemic => CrisisDomain.SocialUnrest,
                            CrisisDomain.Financial => CrisisDomain.InstitutionalDecay,
                            CrisisDomain.Energy => CrisisDomain.SupplyChain,
                            _ => CrisisDomain.SocialUnrest
                        };
                        _cascades.TriggerCascade(crisis.OriginPolityId, crisis.Domain, cascadeTarget, crisis.Severity * 0.7f);
                    }
                }
            }

            _hasActiveCrises = activeCount > 0;
        }

        public void ClearAll()
        {
            _state.Crises.Clear();
            _hasActiveCrises = false;
        }
    }
}
