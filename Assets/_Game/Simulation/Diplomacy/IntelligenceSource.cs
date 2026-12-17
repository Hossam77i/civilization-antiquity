namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents an embedded intelligence asset (scout, informant, merchant, defecting scribe, intercepted courier).
    /// </summary>
    public sealed class IntelligenceSource
    {
        public uint SourceId { get; set; }
        public uint OwnerActorId { get; set; }
        public uint TargetActorId { get; set; }
        public InformationReliabilityTier SourceType { get; set; }
        public string CoverIdentity { get; set; }
        public float ReliabilityScore { get; set; } // 0.0f to 1.0f
        public bool IsCompromised { get; set; }

        public IntelligenceSource() { }

        public IntelligenceSource(
            uint sourceId,
            uint ownerId,
            uint targetId,
            InformationReliabilityTier sourceType,
            string coverIdentity,
            float reliabilityScore = 0.70f)
        {
            SourceId = sourceId;
            OwnerActorId = ownerId;
            TargetActorId = targetId;
            SourceType = sourceType;
            CoverIdentity = coverIdentity ?? "Merchant Informant";
            ReliabilityScore = reliabilityScore;
            IsCompromised = false;
        }
    }
}
