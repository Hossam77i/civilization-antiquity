namespace Game.International.Research
{
    public enum ResearchDomain : byte
    {
        AgricultureAndIrrigation = 0,
        MetallurgyAndAlloying = 1,
        NavalArchitectureAndSail = 2,
        MilitaryDoctrineAndWeapons = 3,
        MasonryAndHydraulicEngineering = 4,
        MathematicsAndAstronomy = 5,
        AdministrationAndCodifiedLaw = 6,
        MedicineAndHerbalRemedies = 7
    }

    /// <summary>
    /// Explicit 8-stage technological pipeline from conceptual discovery to widespread societal adoption.
    /// </summary>
    public enum TechnologyAdoptionStage : byte
    {
        Discovery = 0,                     // Empirical breakthrough / foreign observation
        TheoreticalKnowledge = 1,          // Codified in records / scrolls
        ExperimentalPrototype = 2,         // Physical trial in royal workshops
        ToolingAndDocumentation = 3,       // Casting molds, workshop jigs, measurement manuals
        WorkforceApprenticeship = 4,       // Training 50+ artisans to Skill Tier III
        Institutionalization = 5,          // Dedicated administration or royal guild established
        InitialProductionCapability = 6,   // Low-volume high-defect manufacturing
        LargeScaleAdoption = 7             // Societal / kingdom-wide standard
    }

    public enum ResearchOutcome : byte
    {
        Progressing = 0,
        BreakthroughSuccess = 1,
        PartialProgress = 2,
        ExperimentalFailure = 3,
        ResourceDeadEnd = 4
    }

    public enum IntellectualPropertyRight : byte
    {
        SoleProprietary = 0,
        SharedCoSponsorRights = 1,
        PublicOpenDomain = 2,
        ExclusiveCommercialConcession = 3
    }

    public enum TechnologyAcquisitionPath : byte
    {
        IndigenousResearch = 0,
        EspionageTechnicalInformation = 1,
        ForeignExpertKnowledgeTransfer = 2,
        CapturedPhysicalPrototype = 3,
        DiplomaticTechnologyTreaty = 4
    }
}
