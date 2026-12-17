namespace Game.Economy.Projects
{
    /// <summary>
    /// Explicit 12-stage lifecycle state machine for domestic, national, and international projects.
    /// </summary>
    public enum ProjectLifecycleStage : byte
    {
        Proposal = 0,
        Feasibility = 1,
        Announced = 2,
        Financing = 3,
        Contracting = 4,
        Construction = 5,
        Suspended = 6,
        Commissioning = 7,
        ActiveOperation = 8,
        UnderMaintenance = 9,
        Decommissioned = 10,
        Failed = 11
    }

    /// <summary>
    /// Financial and participation instrument governing co-investment and ownership.
    /// </summary>
    public enum ParticipationModel : byte
    {
        DirectEquity = 0,
        RevenueShare = 1,
        SovereignDebtLoan = 2,
        JointVenture = 3,
        ResourceBarter = 4,
        LandConcession = 5,
        BuildOperateTransfer = 6
    }

    /// <summary>
    /// Categorization of infrastructure assets and public works.
    /// </summary>
    public enum InfrastructureCategory : byte
    {
        IrrigationCanal = 0,
        NavigableWaterway = 1,
        PavedRoadNetwork = 2,
        GranaryDepot = 3,
        HarborDocks = 4,
        FortifiedWaystation = 5,
        QuarryOrMineComplex = 6,
        AgriculturalTrialPlot = 7,
        BreedingPaddockAndStation = 8
    }
}
