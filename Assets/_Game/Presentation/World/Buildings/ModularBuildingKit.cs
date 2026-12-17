using System;
using System.Collections.Generic;

namespace Game.Presentation.World.Buildings
{
    public sealed class ModularBuildingPiece
    {
        public string PieceKey { get; init; }
        public BuildingFunctionCategory Category { get; init; }
        public BuildingMaterialTier MaterialTier { get; init; }
        public float WidthMeters { get; init; }
        public float DepthMeters { get; init; }
        public float HeightMeters { get; init; }
        public BuildingConditionState Condition { get; set; }
    }

    public sealed class BuildingAssemblyDescriptor
    {
        public uint AssemblyId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; init; }
        public BuildingFunctionCategory Category { get; init; }
        public BuildingMaterialTier PrimaryMaterial { get; set; }
        public BuildingConditionState Condition { get; set; }
        public string ArchitecturalStyle { get; set; } = "Classical Nile Valley";
        public float FootprintRadius { get; init; }
        public List<ModularBuildingPiece> Pieces { get; } = new(4);
    }
}
