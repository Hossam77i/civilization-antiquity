namespace Game.Economy.Projects
{
    public enum ShareholderType : byte
    {
        CrownSovereign = 0,
        TempleEstate = 1,
        PrivateMerchantConsortium = 2,
        ForeignSovereign = 3
    }

    /// <summary>
    /// Financial and governance share in an infrastructure project.
    /// Tracks dividends, maintenance liabilities, and voting rights.
    /// </summary>
    public sealed class ProjectOwnershipShare
    {
        public uint ShareholderEntityId { get; init; }
        public ShareholderType HolderType { get; init; }
        public ParticipationModel ParticipationModel { get; init; }
        public float PaidCapitalContribution { get; set; }
        public float OwnershipRatio { get; set; }              // 0.0 to 1.0 (Equity ownership)
        public float RevenueEntitlementRatio { get; set; }      // 0.0 to 1.0 (Dividend cut)
        public float MaintenanceLiabilityRatio { get; set; }    // 0.0 to 1.0 (Share of upkeep bills)
        public ushort ConcessionRemainingYears { get; set; }    // For BOT or Concession models
    }
}
