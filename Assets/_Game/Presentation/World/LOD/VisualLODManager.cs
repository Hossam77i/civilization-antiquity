using System;
using Game.Presentation.Camera;

namespace Game.Presentation.World.LOD
{
    /// <summary>
    /// Pure C# presentation system managing visual Level of Detail (LOD0..LOD3)
    /// completely decoupled and independent from simulation SimLOD.
    /// Strictly guarantees that visual LOD shifts never modify simulation domain state.
    /// </summary>
    public sealed class VisualLODManager
    {
        public VisualLODTier CurrentTier { get; private set; } = VisualLODTier.LOD2_RegionalCorridor;

        public event Action<VisualLODTier> OnVisualLODChanged;

        public static VisualLODTier ResolveLODTier(float cameraAltitude)
        {
            if (cameraAltitude > 400f) return VisualLODTier.LOD3_WorldStrategic;
            if (cameraAltitude > 150f) return VisualLODTier.LOD2_RegionalCorridor;
            if (cameraAltitude > 50f) return VisualLODTier.LOD1_SettlementView;
            return VisualLODTier.LOD0_LocalDetail;
        }

        public void UpdateFromCamera(CivilizationCameraController camera)
        {
            if (camera == null) return;

            var newTier = ResolveLODTier(camera.ZoomDistance);
            if (newTier != CurrentTier)
            {
                CurrentTier = newTier;
                OnVisualLODChanged?.Invoke(CurrentTier);
            }
        }
    }
}
