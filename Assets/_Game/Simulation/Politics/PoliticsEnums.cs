using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Distinct socio-economic population strata derived from physical demographics,
    /// economic occupations, land ownership, and institutional positions.
    /// </summary>
    public enum SocialGroupType : byte
    {
        AgrarianFarmers = 0,         // Peasant farmers, basin irrigators, agricultural field workers
        UrbanArtisans = 1,           // Blacksmiths, carpenters, potters, textile weavers in workshops
        MercantileTraders = 2,       // Caravan merchants, ship owners, harbor traders, money changers
        AristocraticLandowners = 3,  // Great estate lords, hereditary nobility, clan patriarchs
        MilitaryWarriors = 4,        // Charioteers, spearmen, archers, professional garrison soldiers
        PriesthoodClergy = 5,        // Temple priests, diviners, sacred estate administrators
        AdministrativeScribes = 6,   // Royal chancery scribes, tax assessors, cadastral surveyors
        UnfreeBondspersons = 7       // Indentured debt laborers, foreign captives, quarry slaves
    }

    /// <summary>
    /// Tangible material or institutional interests championed by social groups.
    /// Rooted strictly in simulated physical and economic conditions.
    /// </summary>
    public enum PoliticalInterestType : byte
    {
        TaxationRelief = 0,          // Demand for reduction in agricultural tithes, tariffs, or royalties
        LandSecurity = 1,            // Protection of field parcels and noble estates from confiscation
        TradeProtection = 2,         // Lower trade tariffs, safe caravan routes, port maintenance
        MilitaryExpenditure = 3,     // Higher defense funding, bronze weaponry procurement, soldier stipends
        TempleEndowment = 4,         // Sacred estate grants, incense procurement, divine festival funding
        CivicInfrastructure = 5,     // Canal maintenance, granaries, public aqueducts, paved streets
        PoliticalRepresentation = 6, // Seats on council, right to petition, magistrate elections
        SuccessionLegitimacy = 7,    // Strict dynastic continuity or council ratification of monarchs
        FamineEmergencyRelief = 8    // Distribution of royal granary reserves during harvest failure
    }

    /// <summary>
    /// Organized political interest coalitions competing for state leverage and office control.
    /// </summary>
    public enum FactionType : byte
    {
        CourtAristocracy = 0,        // Traditional noble houses, royal kin, large landholders
        TemplePriesthood = 1,        // High priests of Amun/Ra, sacerdotal hierarchy, oracle guardians
        MilitaryJunta = 2,           // Generalissimo, chariot commanders, garrison officers
        MerchantGuild = 3,           // Maritime and caravan syndicate leaders, wealthy emporium masters
        AgrarianPopulist = 4,        // Rural village headmen, common irrigators, smallholder leagues
        DynasticLoyalists = 5,       // Unconditional supporters of the reigning monarch and direct heir
        ReformistCouncil = 6         // Technocratic scribes, jurists, civic magistrates seeking codification
    }

    /// <summary>
    /// Era-appropriate institutional bodies through which governance and authority are negotiated.
    /// </summary>
    public enum PoliticalInstitutionType : byte
    {
        RoyalCourt = 0,              // Monarch, royal family, intimate viziers, inner cabinet
        CouncilOfElders = 1,         // Gerousia / Boule / Senate of senior clan leaders and nobility
        PriestlyConclave = 2,        // Holy assembly of temple overseers and high priests
        MilitaryHighCouncil = 3,     // Council of marshals, fort commanders, and chariot captains
        PopularAssembly = 4,         // Gathering of free citizens / warrior levy (acclamation body)
        MunicipalMagistracy = 5      // City council of provincial governors and headmen
    }

    /// <summary>
    /// Defined state offices bearing administrative, legal, or military authority.
    /// </summary>
    public enum PoliticalOfficeType : byte
    {
        SovereignRuler = 0,          // Pharaoh, King, Wanax, High Chief
        ChiefVizier = 1,             // Prime executive minister, chancellor of the realm
        HighPriest = 2,              // Supreme pontiff, religious leader, temple estate overseer
        GeneralissimoCommander = 3,  // Marshal of the armies, commander of chariotry and infantry
        RoyalTreasurer = 4,          // Overseer of the double treasury, metal weights, tax ledger
        ProvincialGovernor = 5,      // Nomarch, satrap, regional city governor
        ChiefScribe = 6              // Master of records, chancery archivist
    }

    /// <summary>
    /// Historical institutional rules governing sovereign succession.
    /// </summary>
    public enum SuccessionLaw : byte
    {
        AgnaticPrimogeniture = 0,    // Eldest legitimate male descendant inherits
        DynasticDesignation = 1,     // Reigning ruler designates heir among family members
        ElectiveCouncil = 2,         // Council of Elders or noble curia elects from royal bloodline
        WarriorAcclamation = 3,      // Military army / assembly acclimates victorious general
        TheocraticDivination = 4,    // Priesthood interprets divine oracle / omen
        ForceOfArms = 5              // Survival of the fittest in civil war / coup
    }

    /// <summary>
    /// Operational status of royal or chief succession.
    /// </summary>
    public enum SuccessionCrisisState : byte
    {
        None = 0,                    // Clear undisputed heir confirmed
        ContestedClaimants = 1,      // Multiple rival claimants backed by opposing factions
        InterregnumRegency = 2,      // Minor / child ruler under regency council
        CivilWarActive = 3,          // Open military conflict between dynastic factions
        CoupInProcess = 4            // Palace or military coup attempting forced succession
    }

    /// <summary>
    /// Concrete voting mechanisms for era-appropriate elections.
    /// </summary>
    public enum ElectionSystemType : byte
    {
        None = 0,                    // Hereditary or autocratic appointment
        ElderCouncilVoting = 1,      // Members of the Council of Elders cast formal votes
        NobleCuriaVoting = 2,        // Aristocratic landholders vote weighted by land/wealth
        AssemblyAcclamation = 3,     // Citizen / warrior assembly acclamation by vocal shout
        PriestlyLot = 4              // Sacred divination casting of lots among purified candidates
    }

    /// <summary>
    /// Escalation tiers of political resistance, dispute, and violence.
    /// </summary>
    public enum PoliticalConflictType : byte
    {
        None = 0,
        PetitionAndRemonstrance = 1, // Formal grievance delivered to palace or council
        PassiveNonCooperation = 2,   // Tax withholding, corvee strike, labor slowdown
        PalaceConspiracy = 3,        // Secret plot to depose or assassinate ruler/official
        ArmedCoup = 4,               // Military or guard seizure of the palace and chancery
        ProvincialRebellion = 5,     // Regional uprising seizing cities and defying taxes
        DynasticCivilWar = 6         // Total division of military formations and territory
    }

    /// <summary>
    /// Concrete policy concessions or institutional reforms.
    /// </summary>
    public enum PoliticalReformType : byte
    {
        None = 0,
        TaxExemptionOrCut = 1,       // Temporary or permanent reduction in tithes/tariffs
        ExpandedCouncilSeats = 2,    // Granting new council seats to merchants or military
        TempleEndowmentGrant = 3,    // Donating royal land or silver to priesthood
        MilitaryCommandRestructure = 4, // Promoting meritorious officers or decentralizing command
        GrainPriceCapAndRelief = 5   // Opening royal granaries and subsidizing grain
    }

    /// <summary>
    /// Distinct historical dimensions contributing to sovereign legitimacy.
    /// </summary>
    public enum LegitimacyDimension : byte
    {
        Dynastic = 0,                // Royal bloodline, ancestral pedigree, divine lineage
        Religious = 1,               // Coronation by high priesthood, sacred omens, piety
        Military = 2,                // Battlefield prowess, soldier loyalty, territorial defense
        Traditional = 3,             // Upholding ancient customs, festivals, ancestral laws
        Popular = 4,                 // Public contentment, abundance, absence of starvation
        Administrative = 5,          // Orderly justice, low corruption, effective state bureaus
        Economic = 6                 // Treasury solvency, market prosperity, trade protection
    }
}
