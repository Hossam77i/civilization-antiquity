namespace Game.Core.Random
{
    /// <summary>
    /// Identifiers for isolated, deterministic pseudo-random number generation streams.
    /// Each simulation domain possesses exclusive access to its designated stream,
    /// guaranteeing that activity in one domain (e.g. warfare) never alters the
    /// deterministic sequence of another domain (e.g. climate or diplomacy).
    /// </summary>
    public enum RandomStreamId : byte
    {
        WorldGeneration = 0,
        Climate         = 1,
        Population      = 2,
        Economy         = 3,
        Warfare         = 4,
        Diplomacy       = 5,
        Characters      = 6,
        Events          = 7,
        Agronomy        = 8,
        Breeding        = 9,
        Science         = 10,
        ScienceDiscovery = 11,
        ScienceExperiment = 12,
        ScienceValidation = 13,
        ScienceRetooling = 14,
        ScienceEconomicAdoption = 15,
        Civics = 16,
        Municipalities = 17,
        Health = 18,
        Epidemiology = 19,
        Culture = 20,
        Tourism = 21,
        NaturalHazards = 22,
        CulturalEvents = 23,
        Politics = 24,
        Elections = 25,
        Succession = 26,
        PoliticalEvents = 27,
        PoliticalConflict = 28,
        Intelligence = 29,
        Espionage = 30,
        NonStateActors = 31,
        ForeignInterference = 32,
        Trade = 33,
        Maritime = 34,
        Smuggling = 35,
        Monuments = 36,
        Engineering = 37,
        Construction = 38,
        EmergentHistory = 39,
        MacroEvents = 40,
        HistoricalMemory = 41
    }
}
