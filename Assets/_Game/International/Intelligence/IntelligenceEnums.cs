namespace Game.International.Intelligence
{
    public enum IntelligenceCategory : byte
    {
        MilitaryReadiness = 0,
        EconomicGranaryReserves = 1,
        AgriculturalHarvestEstimates = 2,
        TechnologicalBlueprints = 3,
        PoliticalConspiracies = 4,
        InfrastructureVulnerabilities = 5,
        DiplomaticAlliances = 6
    }

    public enum OperationType : byte
    {
        InfiltrateAndObserve = 0,
        StealTechnologyBlueprint = 1,
        RecruitInformant = 2,
        SabotageInfrastructure = 3,
        FundDissidentsAndRebellion = 4,
        CounterSurveillanceHunt = 5
    }

    public enum SourceReliability : byte
    {
        UnconfirmedRumor = 0,
        MerchantScuttlebutt = 1,
        SubornedInformant = 2,
        OfficialPalaceScribe = 3,
        DirectAgentObservation = 4
    }

    public enum SecurityThreatType : byte
    {
        ForeignEspionage = 0,
        PeasantUprising = 1,
        PalaceCoupConspiracy = 2,
        BanditIncursion = 3,
        BorderRaiding = 4
    }

    public enum CounterintelligenceOutcome : byte
    {
        UndetectedCompleteSuccess = 0, // Delta >= +20: Full intel, zero enemy awareness
        PartialSuccessCompromised = 1, // -10 <= Delta < +20: Fragmented intel, enemy alerted to breach
        MissionFailedEscape = 2,       // -30 <= Delta < -10: Failed intel, cover blown, agent flees
        AgentCapturedAndExposed = 3    // Delta < -30: Catastrophic capture, diplomatic crisis
    }

    public enum InformationVolatilityTier : byte
    {
        VeryHigh = 0, // Troop movements, spot prices, treasury reserves (halves ~15-20 days)
        High = 1,     // Seasonal crop reserves, caravan locations (halves ~35 days)
        Medium = 2,   // Military organization, active construction, trade pacts (halves ~70 days)
        Low = 3,      // Fortification layout, administrative laws, mountain passes (halves ~230 days)
        Static = 4    // Topography, river courses, ancient ruins (halves ~1500 days)
    }

    public enum InformationAcquisitionMethod : byte
    {
        DirectAgentEspionage = 0,
        ScoutReconnaissance = 1,
        MerchantObservation = 2,
        DiplomaticIntercourse = 3,
        CapturedWrittenDocuments = 4,
        InformantTreason = 5,
        PurchasedOnInformationMarket = 6,
        ForeignExpertDefection = 7
    }
}
