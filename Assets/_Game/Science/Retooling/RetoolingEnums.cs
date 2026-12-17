using System;

namespace Game.Science.Retooling
{
    /// <summary>
    /// Outcome of assessing a workshop's readiness to adopt a validated Technology.
    /// </summary>
    public enum WorkshopCapabilityAssessmentResult : byte
    {
        AlreadyCapable = 0,
        PartiallyCapable = 1,
        RetoolingRequired = 2,
        Blocked = 3
    }

    /// <summary>
    /// High-level operational status of a WorkshopRetoolingProject.
    /// </summary>
    public enum RetoolingProjectStatus : byte
    {
        Proposed = 0,
        Active = 1,
        Blocked = 2,
        Failed = 3,
        Completed = 4,
        Cancelled = 5
    }

    /// <summary>
    /// Discrete physical stages in the lifecycle of a workshop retooling project.
    /// Strict order of progression: no skipping stages.
    /// </summary>
    public enum RetoolingStage : byte
    {
        Proposed = 0,
        Assessment = 1,
        Approved = 2,
        MaterialProcurement = 3,
        EquipmentConstruction = 4,
        EquipmentInstallation = 5,
        WorkerTraining = 6,
        Calibration = 7,
        TrialProduction = 8,
        QualityVerification = 9,
        Completed = 10
    }

    /// <summary>
    /// Bitflags describing physical or socio-technical blockers preventing retooling.
    /// </summary>
    [Flags]
    public enum RetoolingBlockerReason : ushort
    {
        None                      = 0,
        BlockedByCapital          = 1 << 0,
        BlockedByMaterials        = 1 << 1,
        BlockedByEquipment        = 1 << 2,
        BlockedBySkills           = 1 << 3,
        BlockedByInfrastructure   = 1 << 4,
        BlockedByKnowledge        = 1 << 5,
        BlockedByLabor            = 1 << 6,
        BlockedByHistoricalEra    = 1 << 7
    }

    /// <summary>
    /// Practical physical scaling tiers for local workshop production capacity.
    /// </summary>
    public enum ProductionScaleTier : byte
    {
        Prototype = 0,
        SmallWorkshop = 1,
        Workshop = 2,
        LargeWorkshop = 3,
        Industrial = 4
    }

    /// <summary>
    /// Method of equipment acquisition for workshop overhaul.
    /// </summary>
    public enum EquipmentAcquisitionType : byte
    {
        LocalConstruction = 0,
        Purchase = 1,
        ModificationOfExisting = 2
    }

    /// <summary>
    /// Physical classification of workshop apparatus subsystems.
    /// </summary>
    public enum ApparatusSubsystemType : byte
    {
        FurnaceHearth = 0,
        DraftBellows = 1,
        MoldsCasting = 2,
        ToolingBenches = 3,
        CeramicKiln = 4,
        GrindingCrushing = 5
    }
}
