using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Historical scientific and technological domains established in Stage 2.1.
    /// Content-driven; not all domains exist in every era.
    /// </summary>
    public enum KnowledgeDomain : byte
    {
        Agronomy = 0,
        Metallurgy = 1,
        Ceramics = 2,
        Construction = 3,
        Hydrology = 4,
        Medicine = 5,
        Astronomy = 6,
        Mathematics = 7,
        Mechanics = 8,
        Textiles = 9,
        Navigation = 10,
        Architecture = 11,
        Mining = 12,
        AgriculturalEngineering = 13,
        AnimalHusbandry = 14,
        MaterialsScience = 15
    }

    /// <summary>
    /// Explicit representation of the epistemic form or nature of knowledge.
    /// Distinguishes procedural craft recipes from abstract theory or administrative methods.
    /// </summary>
    public enum KnowledgeForm : byte
    {
        Empirical = 0,
        Procedural = 1,
        Theoretical = 2,
        Mathematical = 3,
        Material = 4,
        Craft = 5,
        Agricultural = 6,
        Institutional = 7,
        Administrative = 8,
        Military = 9,
        Medical = 10
    }

    /// <summary>
    /// Epistemic maturity tier derived strictly from evidence, replication, and standardisation.
    /// Distinct from gameplay technology level.
    /// </summary>
    public enum KnowledgeMaturity : byte
    {
        Observed = 0,
        Hypothesized = 1,
        Supported = 2,
        Replicated = 3,
        Validated = 4,
        Standardized = 5,
        Operationalized = 6
    }

    /// <summary>
    /// Structured state of access to knowledge by a specific holder.
    /// Clearly separated from Technology availability and physical ProductionCapability.
    /// </summary>
    public enum KnowledgeAccessLevel : byte
    {
        Unknown = 0,
        Rumored = 1,
        Observed = 2,
        PartiallyUnderstood = 3,
        Understood = 4,
        PracticallyUsable = 5,
        Mastered = 6
    }

    /// <summary>
    /// Entity archetypes capable of holding knowledge.
    /// </summary>
    public enum KnowledgeHolderType : byte
    {
        IndividualAgent = 0,
        ResearchInstitution = 1,
        Workshop = 2,
        CraftGuild = 3,
        Temple = 4,
        GovernmentBureau = 5,
        MilitaryInstitution = 6,
        University = 7,
        LibraryArchive = 8
    }

    /// <summary>
    /// Physical and archival condition of stored knowledge records.
    /// Prepared for future decay and preservation systems (C-G-H / C-H).
    /// </summary>
    public enum KnowledgeCondition : byte
    {
        Pristine = 0,
        Good = 1,
        Neglected = 2,
        Degraded = 3,
        Fragmentary = 4,
        Corrupted = 5
    }

    /// <summary>
    /// Institutional secrecy and access policy metadata.
    /// Prepared for future access control systems (C-G-F).
    /// </summary>
    public enum KnowledgeAccessPolicy : byte
    {
        Open = 0,
        Restricted = 1,
        InstitutionOnly = 2,
        WorkshopOnly = 3,
        GuildTradeSecret = 4,
        StateMonopoly = 5,
        IndividualOnly = 6
    }

    /// <summary>
    /// Pragmatic operational application domains supported by a knowledge record.
    /// </summary>
    [Flags]
    public enum KnowledgeApplicationCategory : ushort
    {
        None = 0,
        Research = 1 << 0,
        Craft = 1 << 1,
        Agriculture = 1 << 2,
        Construction = 1 << 3,
        Medicine = 1 << 4,
        Military = 1 << 5,
        Administration = 1 << 6,
        Navigation = 1 << 7,
        Mining = 1 << 8,
        Metallurgy = 1 << 9
    }

    /// <summary>
    /// Relationship type connecting prerequisite knowledge in a directed dependency graph.
    /// </summary>
    public enum KnowledgeDependencyType : byte
    {
        DirectRequired = 0,
        AlternativePath = 1,
        ContextualModifier = 2
    }

    /// <summary>
    /// Epistemic hierarchy tier preserving Stage 2.1 scientific progression.
    /// Observation -> Hypothesis -> ScientificKnowledge -> Technique -> ValidatedProcess -> StandardProcess -> Technology.
    /// </summary>
    public enum EpistemicOntologyTier : byte
    {
        Observation = 0,
        Hypothesis = 1,
        ScientificKnowledge = 2,
        Technique = 3,
        ValidatedProcess = 4,
        StandardProcess = 5,
        Technology = 6
    }

    /// <summary>
    /// Physical medium supporting explicit codified knowledge artifacts (Stage 2.1-C-G-C).
    /// </summary>
    public enum CodificationMedium : byte
    {
        ClayTablet = 0,
        PapyrusScroll = 1,
        ParchmentCodex = 2,
        StoneInscription = 3,
        WaxTablet = 4,
        MetalPlate = 5,
        Ostracon = 6
    }

    /// <summary>
    /// Historical writing systems and scripts constraining expressive and diagrammatic fidelity (Stage 2.1-C-G-C).
    /// </summary>
    public enum WritingSystemType : byte
    {
        EgyptianHieroglyphic = 0,
        EgyptianHieratic = 1,
        EgyptianDemotic = 2,
        MesopotamianCuneiform = 3,
        LinearA = 4,
        LinearB = 5,
        UgariticCuneiform = 6,
        PhoenicianAbjad = 7,
        ProtoSinaitic = 8,
        ArchaicGreekAlphabet = 9
    }

    /// <summary>
    /// Major linguistic families for cross-lingual compatibility and translation friction (Stage 2.1-C-G-E).
    /// </summary>
    public enum LanguageFamilyType : byte
    {
        Afroasiatic = 0,
        IndoEuropean = 1,
        HurroUrartian = 2,
        LanguageIsolate = 3
    }

    /// <summary>
    /// Entity node classification in the potential knowledge transmission network (Stage 2.1-C-G-D).
    /// </summary>
    public enum NetworkNodeType : byte
    {
        Individual = 0,
        Workshop = 1,
        ResearchInstitution = 2,
        Academy = 3,
        Temple = 4,
        GovernmentBureau = 5,
        Settlement = 6,
        Kingdom = 7,
        TradeCenter = 8
    }

    /// <summary>
    /// Channel connection type between nodes in the potential knowledge transmission network (Stage 2.1-C-G-D).
    /// </summary>
    public enum NetworkEdgeType : byte
    {
        Scholarly = 0,
        Commercial = 1,
        Institutional = 2,
        Geographic = 3,
        Linguistic = 4,
        Professional = 5,
        DiplomaticReady = 6,
        EducationalReady = 7
    }

    /// <summary>
    /// Cultural, linguistic, and conceptual friction mechanisms impairing translation fidelity (Stage 2.1-C-G-E).
    /// </summary>
    public enum TranslationFrictionType : byte
    {
        None = 0,
        TerminologyGap = 1,
        MeasurementSystemMismatch = 2,
        ConceptualModelMismatch = 3,
        WritingSystemConstraint = 4,
        CulturalContextLoss = 5
    }

    /// <summary>
    /// Operational lifecycle phases of an academic or diplomatic scholar mission (Stage 2.1-C-G-G).
    /// </summary>
    public enum ScholarMissionStatus : byte
    {
        Planned = 0,
        TravelingTo = 1,
        Studying = 2,
        Returning = 3,
        Completed = 4,
        Failed = 5,
        Interpreted = 6
    }

    /// <summary>
    /// Local adaptation phases for assimilating foreign knowledge into domestic workshops (Stage 2.1-C-G-H).
    /// </summary>
    public enum AssimilationStatus : byte
    {
        InitialExposure = 0,
        MaterialAdaptation = 1,
        EmpiricalCalibration = 2,
        FullyAssimilated = 3,
        Failed = 4
    }

    /// <summary>
    /// Hierarchical security clearance levels for restricted or secret knowledge (Stage 2.1-C-G-F).
    /// </summary>
    public enum SecurityClearanceLevel : byte
    {
        Unclassified = 0,
        Confidential = 1,
        Restricted = 2,
        Secret = 3,
        TopSecret = 4,
        RoyalArcanum = 5
    }
}
