namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents ongoing political interference by a foreign kingdom into another state's internal politics.
    /// Operates through funding domestic factions, backing rival succession claimants, or funding proxy rebels.
    /// </summary>
    public sealed class ForeignInterference
    {
        public uint InterferenceId { get; set; }
        public uint SponsorKingdomId { get; set; }
        public uint TargetKingdomId { get; set; }
        public uint TargetFactionId { get; set; }
        public uint TargetClaimantId { get; set; }
        public float MonthlyFundingSilverDeben { get; set; }
        public bool IsActive { get; set; }
        public bool IsDiscovered { get; set; }

        public ForeignInterference() { }

        public ForeignInterference(
            uint interferenceId,
            uint sponsorKingdomId,
            uint targetKingdomId,
            uint targetFactionId = 0,
            uint targetClaimantId = 0,
            float monthlyFunding = 50f)
        {
            InterferenceId = interferenceId;
            SponsorKingdomId = sponsorKingdomId;
            TargetKingdomId = targetKingdomId;
            TargetFactionId = targetFactionId;
            TargetClaimantId = targetClaimantId;
            MonthlyFundingSilverDeben = monthlyFunding;
            IsActive = true;
            IsDiscovered = false;
        }

        public void Terminate()
        {
            IsActive = false;
        }
    }
}
