using System;

namespace Game.Simulation.Progression
{
    public enum GamePlayMode : byte
    {
        GuidedChronicle = 0,
        Sandbox = 1
    }

    public enum GameDifficultyMode : byte
    {
        Relaxed = 0,
        Standard = 1,
        Challenging = 2
    }

    public enum ProgressionTaskStatus : byte
    {
        Locked = 0,
        Available = 1,
        Active = 2,
        Completed = 3,
        Claimed = 4
    }

    public enum ProgressionTaskCategory : byte
    {
        Primary = 0,
        Optional = 1,
        Recovery = 2
    }

    public enum FeatureUnlockId : ushort
    {
        None = 0,
        FarmlandPanel = 1,
        ConstructionPanel = 2,
        IrrigationControls = 3,
        WorkforceAndHousing = 4,
        GovernanceAndTaxation = 5,
        TradeAndMarkets = 6,
        EducationAndResearch = 7,
        CultureAndTemples = 8,
        DiplomacyAndEnvoys = 9,
        MilitaryDefense = 10,
        StrategicOverlays = 11,
        EmergencyAssistance = 12,
        MonumentsAndWonders = 13
    }

    public enum EconomicHealthLevel : byte
    {
        Level0_Normal = 0,
        Level1_Warning = 1,
        Level2_GuidedRecovery = 2,
        Level3_EmergencyAssistance = 3
    }

    [Flags]
    public enum DistressDriverFlags : ushort
    {
        None = 0,
        FoodShortage = 1 << 0,
        TreasuryBankrupt = 1 << 1,
        MaterialsDry = 1 << 2,
        WorkforceShortage = 1 << 3,
        StorageFull = 1 << 4,
        BrokenSupplyChain = 1 << 5,
        HousingDeficit = 1 << 6,
        SevereUnmetNeeds = 1 << 7,
        TradeDisruption = 1 << 8
    }

    public enum ProgressionFocusTarget : byte
    {
        None = 0,
        CapitalSettlement = 1,
        FirstFarmParcel = 2,
        IrrigableParcel = 3,
        FoundryWorkshop = 4,
        GranarySite = 5,
        HarborQuay = 6,
        TempleSite = 7,
        GarrisonCamp = 8,
        ByblosPartner = 9
    }

    public enum ProgressionUiDomain : byte
    {
        Chronicle = 0,
        Farmland = 1,
        Construction = 2,
        RealmGov = 3,
        RealmPeople = 4,
        RealmScribes = 5,
        CommerceTrade = 6,
        CommerceDiplo = 7,
        Military = 8
    }
}
