using System;

namespace Game.Simulation.History
{
    /// <summary>
    /// Archetypal macro-historical arcs recognized by the Emergent History engine.
    /// Emerge dynamically from underlying demographic, economic, ecological, and political conditions.
    /// </summary>
    public enum MacroHistoricalArcType : byte
    {
        None = 0,
        Rise = 1,
        Crisis = 2,
        Reform = 3,
        GoldenAge = 4,
        DarkAge = 5,
        ImperialConsolidation = 6,
        ImperialFragmentation = 7,
        CivilizationRecovery = 8,
        TradeExpansion = 9,
        CommercialDecline = 10,
        TechnologicalFlourishing = 11,
        TechnologicalRegression = 12
    }

    /// <summary>
    /// Structural tier at which historical memory is preserved and commemorated.
    /// Different tiers maintain distinct interpretations and decay rates.
    /// </summary>
    public enum HistoricalMemoryTier : byte
    {
        Individual = 1,
        Settlement = 2,
        State = 3,
        Culture = 4,
        Archaeological = 5
    }

    /// <summary>
    /// Multi-dimensional civilization maturity tier derived from institutional,
    /// urban, administrative, and technological capabilities (not a linear progression).
    /// </summary>
    public enum CivilizationMaturityTier : byte
    {
        TribalConfederation = 1,
        EarlyCityState = 2,
        TerritorialKingdom = 3,
        CommercialLeague = 4,
        ImperialHegemony = 5,
        DecentralizedFeudalism = 6,
        FragmentedSuccessor = 7
    }

    /// <summary>
    /// Severity classification for emergent crop failures and food shortages.
    /// </summary>
    public enum FamineSeverity : byte
    {
        None = 0,
        LocalizedStress = 1,
        SevereShortage = 2,
        CatastrophicFamine = 3
    }

    /// <summary>
    /// Real-time diagnostic status of physical and economic conservation audits.
    /// </summary>
    public enum ConservationAuditStatus : byte
    {
        Balanced = 0,
        Deficit = 1,
        Surplus = 2,
        AnomalyDetected = 3
    }
}
