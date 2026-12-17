#nullable enable
using System;
using System.Collections.Generic;
using Game.Simulation.World;

namespace Game.Simulation.Infrastructure
{
    public sealed class InfrastructureConstructionSystem
    {
        private readonly SimulationWorld _world;
        private readonly Dictionary<uint, InfrastructureProjectRecord> _projects = new(32);
        private readonly List<InfrastructureProjectRecord> _projectsList = new(32);
        private uint _nextProjectId = 1;

        public IReadOnlyList<InfrastructureProjectRecord> Projects => _projectsList;

        public InfrastructureConstructionSystem(SimulationWorld world)
        {
            _world = world ?? throw new ArgumentNullException(nameof(world));
        }

        public void ClearAll()
        {
            _projects.Clear();
            _projectsList.Clear();
            _nextProjectId = 1;
        }

        public InfrastructureProjectRecord ProposeProject(
            uint polityId,
            string name,
            uint targetRouteId,
            uint targetSettlementId,
            float estimatedCostDeben,
            float requiredLaborManDays,
            float stoneTons,
            float timberTons,
            float ironSteelTons,
            RoadClass targetRoadClass,
            BridgeType targetBridgeType,
            bool targetIsCanal,
            PortScale targetPortScale,
            RailwayGauge targetRailwayGauge,
            float targetLengthKm)
        {
            var project = new InfrastructureProjectRecord
            {
                ProjectId = _nextProjectId++,
                PolityId = polityId,
                Name = string.IsNullOrWhiteSpace(name) ? $"Infrastructure Project {_nextProjectId - 1}" : name,
                TargetRouteId = targetRouteId,
                TargetSettlementId = targetSettlementId,
                Phase = ProjectPhase.Proposal,
                ProgressPercent = 0.0f,
                TotalEstimatedCostDeben = Math.Max(10.0f, estimatedCostDeben),
                ExpenditureSpentDeben = 0.0f,
                RemainingBudgetDeben = estimatedCostDeben,
                RequiredLaborManDays = Math.Max(10.0f, requiredLaborManDays),
                SuppliedLaborManDays = 0.0f,
                StoneRequiredTons = stoneTons,
                StoneInstalledTons = 0.0f,
                TimberRequiredTons = timberTons,
                TimberInstalledTons = 0.0f,
                IronSteelRequiredTons = ironSteelTons,
                IronSteelInstalledTons = 0.0f,
                TargetRoadClass = targetRoadClass,
                TargetBridgeType = targetBridgeType,
                TargetIsCanal = targetIsCanal,
                TargetPortScale = targetPortScale,
                TargetRailwayGauge = targetRailwayGauge,
                TargetLengthKm = targetLengthKm
            };

            _projects[project.ProjectId] = project;
            _projectsList.Add(project);
            return project;
        }

        public void RegisterExistingProject(InfrastructureProjectRecord project)
        {
            if (project == null) return;
            if (project.ProjectId >= _nextProjectId)
                _nextProjectId = project.ProjectId + 1;

            _projects[project.ProjectId] = project;
            _projectsList.Add(project);
        }

        public InfrastructureProjectRecord? GetProject(uint projectId)
        {
            _projects.TryGetValue(projectId, out var p);
            return p;
        }

        public void AdvanceProjectPhase(InfrastructureProjectRecord project, ProjectPhase newPhase)
        {
            if (project == null) return;
            project.Phase = newPhase;
        }

        public void SupplyConstructionInputs(
            InfrastructureProjectRecord project,
            float laborManDays,
            float stoneTons,
            float timberTons,
            float ironSteelTons,
            float expenditureDeben)
        {
            if (project == null || project.Phase != ProjectPhase.ActiveConstruction) return;

            // Strict conservation of materials and fiscal expenditure
            project.SuppliedLaborManDays += laborManDays;
            project.StoneInstalledTons += stoneTons;
            project.TimberInstalledTons += timberTons;
            project.IronSteelInstalledTons += ironSteelTons;
            project.ExpenditureSpentDeben += expenditureDeben;
            project.RemainingBudgetDeben = Math.Max(0f, project.TotalEstimatedCostDeben - project.ExpenditureSpentDeben);

            float laborRatio = project.SuppliedLaborManDays / Math.Max(1.0f, project.RequiredLaborManDays);
            float stoneRatio = project.StoneRequiredTons > 0 ? (project.StoneInstalledTons / project.StoneRequiredTons) : 1.0f;
            float timberRatio = project.TimberRequiredTons > 0 ? (project.TimberInstalledTons / project.TimberRequiredTons) : 1.0f;
            float ironRatio = project.IronSteelRequiredTons > 0 ? (project.IronSteelInstalledTons / project.IronSteelRequiredTons) : 1.0f;

            float minProgress = Math.Min(laborRatio, Math.Min(stoneRatio, Math.Min(timberRatio, ironRatio)));
            project.ProgressPercent = Math.Clamp(minProgress, 0.0f, 1.0f);

            if (project.ProgressPercent >= 1.0f)
            {
                CommissionProject(project);
            }
        }

        public void CommissionProject(InfrastructureProjectRecord project)
        {
            if (project == null) return;

            project.Phase = ProjectPhase.CommissionedOperational;
            project.ProgressPercent = 1.0f;

            // Apply built asset to target route or settlement
            if (project.TargetRouteId > 0)
            {
                var route = _world.Infrastructure?.Routes?.GetRoute(project.TargetRouteId);
                if (route != null)
                {
                    if (project.TargetRoadClass > route.RoadClass)
                    {
                        _world.Infrastructure?.Roads?.UpgradeRoadClass(route, project.TargetRoadClass);
                    }

                    if (project.TargetBridgeType != BridgeType.None && route.BridgeType == BridgeType.None)
                    {
                        _world.Infrastructure?.BridgesAndTunnels?.ConstructBridge(
                            project.TargetRouteId,
                            $"{project.Name} Span",
                            project.TargetBridgeType,
                            50.0f,
                            0.20f);
                    }

                    if (project.TargetIsCanal)
                    {
                        _world.Infrastructure?.Waterways?.CreateWaterway(
                            project.TargetRouteId,
                            project.Name,
                            true,
                            WaterwayNavigability.RiverBarge,
                            CanalLockType.PoundLock,
                            3,
                            2.5f,
                            0.5f);
                    }

                    if (project.TargetRailwayGauge != RailwayGauge.None)
                    {
                        _world.Infrastructure?.Railways?.LayRailwayLine(
                            project.TargetRouteId,
                            project.Name,
                            project.TargetRailwayGauge,
                            1.5f,
                            25.0f);
                    }
                }
            }
            else if (project.TargetSettlementId > 0 && project.TargetPortScale > PortScale.MinorRiverLanding)
            {
                var port = _world.Infrastructure?.Ports?.GetPortBySettlement(project.TargetSettlementId);
                if (port != null)
                {
                    _world.Infrastructure?.Ports?.ExpandPort(port, project.TargetPortScale, 100.0f, 2000.0f);
                }
                else
                {
                    _world.Infrastructure?.Ports?.EstablishPort(
                        project.TargetSettlementId,
                        project.Name,
                        project.TargetPortScale,
                        150.0f,
                        6.0f,
                        5000.0f);
                }
            }
        }
    }
}
