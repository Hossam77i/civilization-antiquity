namespace Game.Science.Materials
{
    /// <summary>
    /// Physical state of matter during extraction, storage, and thermal transformation.
    /// </summary>
    public enum MaterialState : byte
    {
        Solid = 0,
        Liquid = 1,
        Gas = 2,
        Powder = 3,
        Slurry = 4,
        Vitreous = 5
    }

    /// <summary>
    /// High-level taxonomy of materials within the physical simulation.
    /// </summary>
    public enum MaterialClassification : byte
    {
        RawMineral = 0,
        ProcessedIntermediate = 1,
        RefinedElement = 2,
        Alloy = 3,
        CeramicRefractory = 4,
        BinderMortar = 5,
        OrganicFiber = 6,
        Composite = 7,
        SlagWaste = 8,
        FuelBiomass = 9
    }

    /// <summary>
    /// Chemical or physical impurities that alter mechanical behavior and processing outcomes.
    /// </summary>
    public enum ImpurityType : byte
    {
        None = 0,
        Sulfur = 1,
        Phosphorus = 2,
        Silica = 3,
        Arsenic = 4,
        Lead = 5,
        Ash = 6,
        Moisture = 7,
        SlagInclusion = 8,
        OrganicResidue = 9
    }

    /// <summary>
    /// Combustible fuels and mechanical energy inputs for thermodynamic processing.
    /// </summary>
    public enum FuelType : byte
    {
        None = 0,
        GreenWood = 1,
        DryHardwood = 2,
        Charcoal = 3,
        MineralCoal = 4,
        Coke = 5,
        AnimalDraft = 6,
        HumanLabor = 7,
        WaterKinetic = 8,
        WindKinetic = 9
    }

    /// <summary>
    /// Gaseous environment inside the reaction chamber or kiln.
    /// </summary>
    public enum AtmosphereType : byte
    {
        UncontrolledOxidizing = 0,
        VariableDraft = 1,
        ReducingCarbonMonoxide = 2,
        InertSealed = 3
    }

    /// <summary>
    /// Discrete outcome classification of a material transformation attempt.
    /// </summary>
    public enum MaterialTransformationOutcome : byte
    {
        Success = 0,
        PartialConversion = 1,
        ThermalDeficitFailure = 2,
        EquipmentFailure = 3,
        ContaminatedYield = 4
    }
}
