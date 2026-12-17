using System;
using Game.Presentation.Camera;
using Game.Presentation.World.Agriculture;
using Game.Presentation.World.Buildings;
using Game.Presentation.World.Construction;
using Game.Presentation.World.Destruction;
using Game.Presentation.World.Environment;
using Game.Presentation.World.Infrastructure;
using Game.Presentation.World.LOD;
using Game.Presentation.World.Maritime;
using Game.Presentation.World.Military;
using Game.Presentation.World.Population;
using Game.Presentation.World.Settlements;
using Game.Presentation.World.Streaming;
using Game.Presentation.World.Terrain;
using Game.Simulation.World;

namespace Game.Presentation.World
{
    /// <summary>
    /// Master coordinator for the living visual world in Stage 3.1.
    /// Orchestrates terrain, settlements, modular buildings, agriculture, infrastructure,
    /// population crowds, military, maritime trade, environmental atmosphere, construction,
    /// natural disasters, visual LOD, and spatial chunk streaming.
    /// Strictly guarantees unidirectional data flow from simulation with 0 steady-state allocations.
    /// </summary>
    public sealed class LivingWorldCoordinator
    {
        public TerrainVisualSystem Terrain { get; } = new();
        public SettlementVisualSystem Settlements { get; } = new();
        public BuildingVisualSystem Buildings { get; } = new();
        public AgricultureVisualSystem Agriculture { get; } = new();
        public InfrastructureVisualSystem Infrastructure { get; } = new();
        public PopulationVisualSystem Population { get; } = new();
        public MilitaryVisualSystem Military { get; } = new();
        public MaritimeVisualSystem Maritime { get; } = new();
        public EnvironmentVisualSystem Environment { get; } = new();
        public ConstructionVisualSystem Construction { get; } = new();
        public DestructionVisualSystem Destruction { get; } = new();
        public VisualLODManager LOD { get; } = new();
        public WorldStreamingManager Streaming { get; } = new();

        public void Initialize(SimulationWorld world, CivilizationCameraController camera)
        {
            if (world == null) return;
            RefreshSimulationVisuals(world);
            UpdateContinuous(camera, 0f);
        }

        public void UpdateContinuous(CivilizationCameraController camera, float deltaTime)
        {
            LOD.UpdateFromCamera(camera);
            Streaming.UpdateFromCamera(camera);
            Environment.UpdateContinuous(deltaTime);
            Maritime.UpdateContinuous(deltaTime);
        }

        public void RefreshSimulationVisuals(SimulationWorld world)
        {
            if (world == null) return;
            Terrain.UpdateFromSimulation(world);
            Settlements.UpdateFromSimulation(world);
            Buildings.UpdateFromSimulation(world, Settlements);
            Agriculture.UpdateFromSimulation(world);
            Infrastructure.UpdateFromSimulation(world);
            Population.UpdateFromSimulation(world);
            Military.UpdateFromSimulation(world);
            Maritime.UpdateFromSimulation(world, 0f);
            Environment.UpdateFromSimulation(world, 0f);
            Construction.UpdateFromSimulation(world);
            Destruction.UpdateFromSimulation(world);
        }

        public void Update(SimulationWorld world, CivilizationCameraController camera, float deltaTime)
        {
            UpdateContinuous(camera, deltaTime);
        }

        public void RefreshAll(SimulationWorld world, CivilizationCameraController camera, float deltaTime)
        {
            RefreshSimulationVisuals(world);
            UpdateContinuous(camera, deltaTime);
        }
    }
}
