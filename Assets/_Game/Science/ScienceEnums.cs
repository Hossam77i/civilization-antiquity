namespace Game.Science
{
    public enum ScientificDomain : byte
    {
        Metallurgy = 0,
        CeramicsAndRefractories = 1,
        HydraulicsAndPneumatics = 2,
        MechanicsAndKinetics = 3,
        AgronomyAndBotany = 4,
        MedicineAndPharmacology = 5,
        ArchitectureAndStatics = 6,
        ChemicalSynthesis = 7,
        NavigationAndAstronomy = 8,
        OpticsAndMeasurement = 9
    }

    public enum EpistemologicalTier : byte
    {
        Observation = 0,
        Hypothesis = 1,
        ScientificKnowledge = 2,
        Technique = 3,
        Prototype = 4,
        ValidatedProcess = 5,
        Technology = 6,
        ProductionCapability = 7,
        IndustrialScale = 8
    }

    public enum HypothesisStatus : byte
    {
        Proposed = 0,
        UnderTesting = 1,
        Supported = 2,
        Refuted = 3,
        Superseded = 4
    }

    public enum VerificationState : byte
    {
        Unverified = 0,
        PartiallyVerified = 1,
        PeerVerified = 2,
        Replicated = 3
    }

    public enum KnowledgeAccessibility : byte
    {
        Accessible = 0,
        Restricted = 1,
        Obscured = 2,
        LostLocally = 3,
        Rediscoverable = 4
    }

    public enum ExperimentLifecycle : byte
    {
        Proposed = 0,
        Prepared = 1,
        Running = 2,
        Observation = 3,
        Analysis = 4,
        Completed = 5
    }

    public enum ExperimentOutcome : byte
    {
        None = 0,
        Success = 1,
        PartialSuccess = 2,
        Failure = 3,
        UnexpectedResult = 4,
        Inconclusive = 5
    }

    public enum TechniqueStatus : byte
    {
        Experimental = 0,
        Documented = 1,
        Standardized = 2,
        Obsolete = 3
    }

    public enum PrototypeValidationState : byte
    {
        Unvalidated = 0,
        InTesting = 1,
        Validated = 2,
        Defective = 3
    }

    public enum ResearchInstitutionCategory : byte
    {
        Workshop = 0,
        TempleScriptorium = 1,
        ScribalSchool = 2,
        Academy = 3,
        Laboratory = 4,
        Observatory = 5,
        University = 6,
        ResearchCenter = 7
    }
}
