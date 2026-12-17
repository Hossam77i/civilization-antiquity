namespace Game.Agronomy
{
    /// <summary>
    /// Six distinct historical pathways through which crops and agricultural practices are acquired or developed.
    /// Replaces rigid linear progression with an extensible, multi-path adaptation system.
    /// </summary>
    public enum AdaptationPathway : byte
    {
        ForeignIntroduction = 0,       // Foreign seed -> Quarantine/observation -> Micro-plots -> Local propagation
        NativeDomestication = 1,       // Wild population -> Repeated selection -> Cultivation -> Phenotypic stabilization
        ExistingCropImprovement = 2,   // Traditional landrace -> Systematic selection -> High-performing cultivar
        ForeignKnowledgeTransfer = 3,  // Foreign master agronomist -> Domestic apprentices -> Improved field practice
        EnvironmentalAdaptation = 4,   // Climate/soil mismatch -> Irrigation/fertilizer calibration -> Viable cultivation
        ScientificExperiment = 5       // Observation -> Hypothesis -> Controlled empirical trials -> Validated standard
    }

    /// <summary>
    /// Classification of crop varieties, landraces, and cultivars.
    /// Distinguishes wild progenitors from bred domestic strains with distinct physiological tradeoffs.
    /// </summary>
    public enum AgronomicVarietyType : byte
    {
        WildProgenitor = 0,      // Wild relative with low yield, shattering seed heads, but high genetic hardiness
        UnimprovedLandrace = 1,  // Traditional, heterogeneous, locally adapted farmer population
        StabilizedCultivar = 2,  // Homogeneous, selected domestic cultivar with dependable harvest
        SelectiveHighYield = 3,  // High-yield intensive variety requiring elevated water and nutrient inputs
        DroughtResistant = 4,    // Drought/heat hardy variety with reduced optimal yield ceiling
        SalinityTolerant = 5,    // Halophytic strain adapted to brackish water and salt-affected alluvial soils
        FastMaturing = 6         // Short growing season (lower GDD), escaping late flood or early frost
    }

    /// <summary>
    /// Domesticated and working livestock species supporting agriculture, nutrition, transport, and military logistics.
    /// </summary>
    public enum LivestockSpecies : byte
    {
        Cattle = 0,        // Oxen draft power for plowing, milk, beef, heavy leather
        Sheep = 1,         // Wool fiber for textiles, mutton, dairy
        Goats = 2,         // Browsing resilience in arid scrub, dairy, meat, light hides
        Donkeys = 3,       // Pack transport, caravan logistics, light draft
        Horses = 4,        // Chariot teams, cavalry, elite prestige, swift messengers
        Pigs = 5,          // Intensive omnivorous meat conversion in settled wetland villages
        PoultryGeese = 6    // Eggs, meat, down feathers, temple sacrificial offerings
    }

    /// <summary>
    /// Specialized domestic livestock breeds reflecting selection pressures and functional tradeoffs.
    /// </summary>
    public enum LivestockBreedType : byte
    {
        WildAncestral = 0,          // Wild aurochs/mouflon; aggressive, low yield, high disease resistance
        TraditionalLandrace = 1,    // Hardy local village breed; moderate yield, low feed demand
        DraftWorkSpecialized = 2,   // Heavy musculature, high plow draft, high fodder consumption
        DairySpecialized = 3,       // Elevated lactation yield, sensitive to water shortage
        WoolFiberSpecialized = 4,   // Dense fine fleece, requires seasonal shearing and protection
        MeatFastGrowing = 5,        // Rapid body mass accumulation, requires rich grain/pasture feed
        WarAndEndurance = 6         // High stamina, courage under battle noise, heat tolerant
    }

    /// <summary>
    /// Experimental agricultural and biological trial configurations.
    /// Every trial consumes real physical resources (seeds, labor, water) and generates uncertainty reduction.
    /// </summary>
    public enum AgriculturalTrialType : byte
    {
        CropAcclimatization = 0,         // Testing foreign crop against local climate and soil
        DroughtStressTrial = 1,          // Reduced irrigation to isolate water-efficient phenotypes
        IrrigationEfficiencyTrial = 2,   // Testing canal ditch vs basin flooding water regimes
        SoilNutrientFertilizerTrial = 3, // Testing Nile alluvial silt vs animal manure vs marling
        PlantingScheduleTrial = 4,       // Varying sowing dates across calendar windows
        PestDiseaseResistanceTrial = 5,  // Exposing crops to rust/smut pathogens to isolate resistant seed
        SelectivePlantBreedingTrial = 6, // Progeny testing to stabilize specific morphological traits
        LivestockCrossbreedingTrial = 7, // Controlled mating between local and foreign breeding stock
        StoragePreservationTrial = 8     // Testing granary sealed pits vs ceramic jars vs lime dusting
    }

    /// <summary>
    /// Seven-tier agricultural knowledge ontology.
    /// Replaces generic "Agriculture Technology" unlocks with a disciplined capability progression.
    /// </summary>
    public enum AgriculturalKnowledgeTier : byte
    {
        Observation = 0,               // Empirical pattern observed by farmers in field
        AgriculturalHypothesis = 1,    // Theoretical deduction linking cause to effect
        AgriculturalKnowledge = 2,     // Documented understanding retained in scribal/priestly records
        AgriculturalTechnique = 3,     // Concrete procedure executed under expert supervision
        ValidatedPractice = 4,         // Replicated field protocol proven across multiple seasons
        CultivationCapability = 5,     // General farming population and overseers can execute reliably
        ProductionCapability = 6       // Standardized state/municipal agronomic standard with commercial scale
    }

    /// <summary>
    /// Historical breeding methodology reflecting era-appropriate technological and institutional capabilities.
    /// </summary>
    public enum HistoricalBreedingMethod : byte
    {
        MassPhenotypicSelection = 0,   // Selecting largest ears or strongest animals by visual inspection
        ProgenyRowTesting = 1,         // Planting seeds from individual parent plants in separate rows
        ControlledSireMating = 2,      // Restricting breeding access to superior male sires
        PedigreeStudBooks = 3,         // Written ancestral lineages tracking traits across generations
        MendelianSystematicHybrid = 4  // Controlled cross-pollination isolating recessive and dominant alleles
    }

    /// <summary>
    /// Outcome status of an agronomic trial.
    /// Supports partial success and failures that yield general scientific knowledge.
    /// </summary>
    public enum TrialOutcome : byte
    {
        InProgress = 0,
        SuccessfulAdaptation = 1,
        PartialAdaptationWithTradeoff = 2,
        CropFailureFamineRisk = 3,
        InconclusiveKnowledgeGained = 4
    }
}
