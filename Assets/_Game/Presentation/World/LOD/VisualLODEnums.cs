using System;

namespace Game.Presentation.World.LOD
{
    public enum VisualLODTier : byte
    {
        LOD0_LocalDetail = 0,      // Zoom altitude < 50m: individual building blocks, street bustle, field furrows
        LOD1_SettlementView = 1,   // Zoom altitude 50m - 150m: district footprints, harbor quays, farm clusters
        LOD2_RegionalCorridor = 2, // Zoom altitude 150m - 400m: settlement silhouettes, major roads, trade ships
        LOD3_WorldStrategic = 3    // Zoom altitude > 400m: abstract density heatmaps, political borders, major hubs
    }
}
