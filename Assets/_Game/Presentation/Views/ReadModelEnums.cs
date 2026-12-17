using System;

namespace Game.Presentation.Views
{
    /// <summary>
    /// Egyptian seasonal calendar cycle projected for presentation.
    /// </summary>
    public enum PresentationSeason : byte
    {
        AkhetInundation = 0,
        PeretEmergenceSowing = 1,
        ShemuHarvestDry = 2
    }

    /// <summary>
    /// Qualitative flood status of the Nile for UI and visual atmosphere.
    /// </summary>
    public enum PresentationInundationPhase : byte
    {
        RisingFlood = 0,
        PeakInundation = 1,
        RecedingWaters = 2,
        DryBasin = 3
    }

    /// <summary>
    /// Visual archetype of a settlement reflecting primary economic specialization.
    /// </summary>
    public enum SpecializationVisualType : byte
    {
        AgriculturalVillage = 0,
        MetropolitanCapital = 1,
        MiningSmeltingCenter = 2,
        MaritimeTradingPort = 3,
        MilitaryFortressGarrison = 4,
        TempleSanctuaryCity = 5,
        AdministrativeCenter = 6
    }

    /// <summary>
    /// Diplomatic stance between the player's kingdom and foreign polities.
    /// </summary>
    public enum DiplomaticStanceType : byte
    {
        SovereignSelf = 0,
        AlliedProtectorate = 1,
        BilateralTradePartner = 2,
        NeutralNonAggression = 3,
        StrainedFriction = 4,
        OpenHostilityWar = 5
    }

    /// <summary>
    /// Information confidence tier based on intelligence network and merchant reach.
    /// </summary>
    public enum InformationConfidenceLevel : byte
    {
        DirectObservation = 100,
        HighConfidence = 75,
        RumorUncertain = 40,
        OutdatedHistoric = 15,
        UnknownFogOfKnowledge = 0
    }
}
