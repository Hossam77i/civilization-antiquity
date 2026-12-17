using Game.Science.Materials;

namespace Game.Science.Problems
{
    /// <summary>
    /// Contextual parameters anchoring a ResearchProblem in geography, polity, commodity, and technical targets.
    /// </summary>
    public sealed class ProblemContext
    {
        public uint OriginSettlementId { get; init; }
        public uint KingdomId { get; init; }
        public ushort TerritoryId { get; init; }
        public uint TargetCommodityId { get; init; }
        public uint TargetEntityId { get; init; } // WorkshopId, FormationId, FieldParcelId, or 0
        public MaterialPropertyVector DesiredProperties { get; init; }
        public float MaxTolerableCostDeben { get; init; }
        public float MinTolerableQuality { get; init; }

        public ProblemContext()
        {
            DesiredProperties = default;
            MaxTolerableCostDeben = 1000f;
            MinTolerableQuality = 0.50f;
        }

        public ProblemContext(
            uint originSettlementId,
            uint kingdomId,
            ushort territoryId,
            uint targetCommodityId,
            uint targetEntityId = 0,
            MaterialPropertyVector desiredProperties = default,
            float maxTolerableCostDeben = 1000f,
            float minTolerableQuality = 0.50f)
        {
            OriginSettlementId = originSettlementId;
            KingdomId = kingdomId;
            TerritoryId = territoryId;
            TargetCommodityId = targetCommodityId;
            TargetEntityId = targetEntityId;
            DesiredProperties = desiredProperties;
            MaxTolerableCostDeben = maxTolerableCostDeben;
            MinTolerableQuality = minTolerableQuality;
        }
    }
}
