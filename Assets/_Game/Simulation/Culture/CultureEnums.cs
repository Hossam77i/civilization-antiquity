namespace Game.Simulation.Culture
{
    /// <summary>
    /// Major categories of cultural knowledge, traditions, and institutional practices.
    /// </summary>
    public enum CulturalCategory : byte
    {
        ReligionAndRitual = 0,
        LanguageAndScript = 1,
        ArchitectureAndMonument = 2,
        CraftAndMaterialArt = 3,
        SocialAndLegalNorm = 4,
        CulinaryAndDietary = 5,
        MartialTradition = 6,
        MusicAndOralLiterature = 7
    }

    /// <summary>
    /// Historical linguistic families of the Bronze and Iron Age Mediterranean and Near East.
    /// </summary>
    public enum LanguageFamily : byte
    {
        AfroasiaticEgyptian = 0,
        SemiticNorthwest = 1,
        SemiticEastAkkadian = 2,
        IndoEuropeanHittite = 3,
        IndoEuropeanMycenaeanGreek = 4,
        HurroUrartian = 5,
        SumerianIsolate = 6
    }

    /// <summary>
    /// Historical writing and recording technologies.
    /// </summary>
    public enum WritingSystemType : byte
    {
        NoneOralTradition = 0,
        HieroglyphicLogographic = 1,
        HieraticCursiveScript = 2,
        CuneiformSyllabic = 3,
        ProtoSinaiticAlphabetic = 4,
        LinearBSyllabic = 5
    }

    /// <summary>
    /// Physical institutions providing cultural preservation, training, diffusion, and prestige.
    /// </summary>
    public enum CulturalInstitutionType : byte
    {
        SacredTempleComplex = 0,
        ScribalAcademyAndLibrary = 1,
        ArtisanGuildSanctuary = 2,
        MonumentalSanctuary = 3,
        RoyalPalaceArchive = 4,
        MartialDisciplineGymnasium = 5
    }

    /// <summary>
    /// Seasonal, royal, and religious public cultural festivals and expositions.
    /// </summary>
    public enum FestivalType : byte
    {
        NileInundationOpetFestival = 0,
        GrainHarvestSedFestival = 1,
        SpringEquinoxRenewal = 2,
        HeroicMilitaryTriumph = 3,
        PatronDeitySanctuaryFeast = 4,
        InterCityTradeExposition = 5
    }

    /// <summary>
    /// Classification of emergent tourism and pilgrimage attractions.
    /// </summary>
    public enum AttractionType : byte
    {
        MonumentalArchitecture = 0,
        SacredPilgrimageSite = 1,
        NaturalWonderLandscape = 2,
        HistoricBazaarQuarter = 3,
        RenownedCraftSanctuary = 4,
        GreatAnnualFestival = 5
    }

    /// <summary>
    /// Transmission vectors for cultural diffusion.
    /// </summary>
    public enum DiffusionMechanism : byte
    {
        DirectProximityIntercourse = 0,
        TradeCaravanExchange = 1,
        MigratoryAssimilation = 2,
        StateAdministrativePolicy = 3,
        ReligiousPilgrimage = 4
    }
}
