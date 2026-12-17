namespace Game.Simulation.Diplomacy
{
    public enum DiplomaticActorType : byte
    {
        Kingdom = 1,
        CityState = 2,
        NomadicConfederation = 3,
        Tribe = 4,
        Clan = 5,
        MerchantSyndicate = 6,
        ReligiousOrder = 7,
        PirateFlotilla = 8,
        MercenaryCompany = 9,
        BanditHost = 10,
        RebelFront = 11,
        Warlord = 12
    }

    public enum TreatyType : byte
    {
        NonAggressionPact = 1,
        DefensiveAlliance = 2,
        MutualAssistancePact = 3,
        BilateralTradeAgreement = 4,
        VassalageTributePact = 5,
        CeasefireAccord = 6,
        ComprehensivePeaceTreaty = 7
    }

    public enum DiplomaticMissionType : byte
    {
        EnvoysOfPeace = 1,
        TradeNegotiation = 2,
        MilitaryAllianceOffer = 3,
        ForeignAidDelivery = 4,
        TributeDemand = 5,
        DynasticMarriageProposal = 6,
        ExtraditionRequest = 7
    }

    public enum DiplomaticMissionStatus : byte
    {
        InTransit = 1,
        Negotiating = 2,
        Completed = 3,
        Expelled = 4,
        Intercepted = 5,
        Failed = 6
    }

    public enum EspionageMissionType : byte
    {
        MilitaryReconnaissance = 1,
        EconomicObservation = 2,
        PoliticalEspionage = 3,
        StealTechFormula = 4,
        InfiltrateFaction = 5,
        PlantDeception = 6,
        BribeCommander = 7
    }

    public enum EspionageStatus : byte
    {
        Active = 1,
        Discovered = 2,
        Executed = 3,
        Compromised = 4,
        Completed = 5
    }

    public enum IntelligenceTopic : byte
    {
        MilitaryStrength = 1,
        EconomicTreasury = 2,
        GrainSurplus = 3,
        PoliticalStability = 4,
        CovertIntent = 5
    }

    public enum InformationReliabilityTier : byte
    {
        Rumor = 1,
        SecondHandReport = 2,
        DiplomaticDispatch = 3,
        VerifiedEspionage = 4,
        DirectVisualObservation = 5
    }

    public enum NonStateActorType : byte
    {
        NomadicTribe = 1,
        NomadicConfederation = 2,
        BanditHost = 3,
        PirateFlotilla = 4,
        MercenaryCompany = 5,
        RebelFront = 6,
        MerchantSyndicate = 7,
        ReligiousOrder = 8
    }

    public enum DiplomaticMemoryType : byte
    {
        TreatySigned = 1,
        TreatyViolated = 2,
        UnprovokedInvasion = 3,
        GenerousAidSent = 4,
        DynasticMarriage = 5,
        BorderRaid = 6,
        ProxySubversion = 7,
        MercenaryDefault = 8,
        PirateHarassment = 9,
        AllianceHonored = 10
    }
}
