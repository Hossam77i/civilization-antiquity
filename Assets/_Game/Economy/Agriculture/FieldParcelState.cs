using System.Runtime.InteropServices;

namespace Game.Economy.Agriculture
{
    /// <summary>
    /// Persistent simulation state for a single agricultural parcel (LOD 0) or aggregate cell (LOD 1).
    /// Kept compact (32 bytes) for memory cache locality across thousands of simulated parcels.
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    public struct FieldParcelState
    {
        public uint ParcelId;
        public ushort TerritoryId;
        public ushort SettlementId;
        public SoilType SoilType;
        public IrrigationAccessLevel IrrigationAccess;
        public byte BaseFertility;           // 0..255 mapped to 0.0f..1.0f
        public byte SoilMoisture;            // 0..255 mapped to 0.0f..1.0f
        public byte Salinity;                // 0..255 mapped to 0.0f..1.0f
        public byte OrganicMatter;           // 0..255 mapped to 0.0f..1.0f
        public byte FloodExposure;           // 0..255 (proximity to active inundation basin)
        public byte HealthNormalized;        // 0..255 mapped to 0.0f..1.0f
        public ushort PreviousCropId;
        public ushort CurrentCropId;         // 0 = Fallow
        public CropGrowthStage GrowthStage;
        public byte DaysInCurrentStage;
        public ushort AccumulatedGDD;        // Growing Degree Days thermal sum
        public ushort AccumulatedMoistureMm; // Water received during growth

        public float NormalizedFertility => BaseFertility / 255f;
        public float NormalizedMoisture => SoilMoisture / 255f;
        public float NormalizedSalinity => Salinity / 255f;
        public float NormalizedOrganicMatter => OrganicMatter / 255f;
        public float NormalizedHealth => HealthNormalized / 255f;

        public static FieldParcelState CreateDefault(uint parcelId, ushort territoryId, ushort settlementId, SoilType soil)
        {
            return new FieldParcelState
            {
                ParcelId = parcelId,
                TerritoryId = territoryId,
                SettlementId = settlementId,
                SoilType = soil,
                IrrigationAccess = IrrigationAccessLevel.NaturalBasin,
                BaseFertility = 200, // ~0.78 default alluvial fertility
                SoilMoisture = 150,  // ~0.59 default moisture
                Salinity = 10,       // ~0.04 low salinity
                OrganicMatter = 180, // ~0.70 high organic silt
                FloodExposure = 220, // High flood basin proximity
                HealthNormalized = 255,
                PreviousCropId = 0,
                CurrentCropId = 0,
                GrowthStage = CropGrowthStage.Fallow,
                DaysInCurrentStage = 0,
                AccumulatedGDD = 0,
                AccumulatedMoistureMm = 0
            };
        }
    }
}
