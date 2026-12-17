using System.Runtime.InteropServices;

namespace Game.Economy.Agriculture
{
    /// <summary>
    /// Blittable, read-only presentation bridge struct representing the visual state of a crop parcel.
    /// Strictly decoupled from Unity engine types; designed for direct GPU buffer upload or Job-based culling.
    /// Packed into 10 bytes for minimal memory bandwidth.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public readonly struct CropVisualState
    {
        public readonly ushort CropId;
        public readonly byte GrowthStage;           // CropGrowthStage (0..8)
        public readonly byte GrowthProgressByte;    // 0..255 mapped to 0.0f..1.0f
        public readonly byte PlantHeightNormalized; // 0..255 mapped to 0.0f..1.0f
        public readonly byte CanopyDensityByte;     // 0..255 mapped to 0.0f..1.0f
        public readonly byte HealthNormalized;      // 0..255 mapped to 0.0f..1.0f (chlorophyll)
        public readonly byte MoistureStressByte;    // 0..255 mapped to 0.0f..1.0f (yellowing/wilting)
        public readonly byte DiseaseSeverityByte;   // 0..255 mapped to 0.0f..1.0f (rust/leaf blight)
        public readonly byte HarvestReadinessByte;  // 0..255 mapped to 0.0f..1.0f (dry-down)

        public CropVisualState(
            ushort cropId,
            CropGrowthStage stage,
            float growthProgress,
            float plantHeight,
            float canopyDensity,
            float health,
            float moistureStress,
            float diseaseSeverity,
            float harvestReadiness)
        {
            CropId = cropId;
            GrowthStage = (byte)stage;
            GrowthProgressByte = (byte)(growthProgress < 0f ? 0 : growthProgress > 1f ? 255 : (growthProgress * 255f));
            PlantHeightNormalized = (byte)(plantHeight < 0f ? 0 : plantHeight > 1f ? 255 : (plantHeight * 255f));
            CanopyDensityByte = (byte)(canopyDensity < 0f ? 0 : canopyDensity > 1f ? 255 : (canopyDensity * 255f));
            HealthNormalized = (byte)(health < 0f ? 0 : health > 1f ? 255 : (health * 255f));
            MoistureStressByte = (byte)(moistureStress < 0f ? 0 : moistureStress > 1f ? 255 : (moistureStress * 255f));
            DiseaseSeverityByte = (byte)(diseaseSeverity < 0f ? 0 : diseaseSeverity > 1f ? 255 : (diseaseSeverity * 255f));
            HarvestReadinessByte = (byte)(harvestReadiness < 0f ? 0 : harvestReadiness > 1f ? 255 : (harvestReadiness * 255f));
        }

        public float GrowthProgress => GrowthProgressByte / 255f;
        public float PlantHeight => PlantHeightNormalized / 255f;
        public float CanopyDensity => CanopyDensityByte / 255f;
        public float Health => HealthNormalized / 255f;
        public float MoistureStress => MoistureStressByte / 255f;
        public float DiseaseSeverity => DiseaseSeverityByte / 255f;
        public float HarvestReadiness => HarvestReadinessByte / 255f;
    }
}
