using System;
using Game.Simulation.Government;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Comprehensive political state container for a single polity/kingdom.
    /// Aggregates sovereign ruler, political offices, institutions, social groups,
    /// organized factions, succession rules, active elections, and conflict states.
    /// Zero-allocation fixed slot indexing.
    /// </summary>
    public sealed class PolityPoliticalState
    {
        public const int MaxFactions = 8;
        public const int MaxOffices = 8;
        public const int MaxInstitutions = 4;
        public const int TotalSocialGroupTypes = 8;

        public uint KingdomId { get; init; }
        public RulerState Ruler { get; set; }
        public GovernmentStructure Structure { get; set; }
        public SuccessionState Succession { get; }
        public PoliticalConflictState Conflict { get; }
        public ElectionState ActiveElection { get; set; }

        // Social Groups (one slot per SocialGroupType)
        private readonly SocialGroup[] _socialGroups = new SocialGroup[TotalSocialGroupTypes];

        // Factions
        private readonly PoliticalFaction[] _factions = new PoliticalFaction[MaxFactions];
        private int _factionCount;

        // Offices
        private readonly PoliticalOffice[] _offices = new PoliticalOffice[MaxOffices];
        private int _officeCount;

        // Institutions
        private readonly PoliticalInstitution[] _institutions = new PoliticalInstitution[MaxInstitutions];
        private int _institutionCount;

        public int FactionCount => _factionCount;
        public int OfficeCount => _officeCount;
        public int InstitutionCount => _institutionCount;

        public PolityPoliticalState(uint kingdomId, RulerState initialRuler, GovernmentStructure initialStructure)
        {
            KingdomId = kingdomId;
            Ruler = initialRuler ?? throw new ArgumentNullException(nameof(initialRuler));
            Structure = initialStructure ?? GovernmentStructure.CreateBronzeAgePalaceMonarchy();
            Succession = new SuccessionState(kingdomId);
            Conflict = new PoliticalConflictState(kingdomId);
            ActiveElection = null;

            _factionCount = 0;
            _officeCount = 0;
            _institutionCount = 0;

            // Initialize all 8 social groups
            _socialGroups[0] = new SocialGroup(kingdomId, SocialGroupType.AgrarianFarmers, 1000, 200f, PoliticalInterestType.TaxationRelief);
            _socialGroups[1] = new SocialGroup(kingdomId, SocialGroupType.UrbanArtisans, 300, 150f, PoliticalInterestType.CivicInfrastructure);
            _socialGroups[2] = new SocialGroup(kingdomId, SocialGroupType.MercantileTraders, 100, 500f, PoliticalInterestType.TradeProtection);
            _socialGroups[3] = new SocialGroup(kingdomId, SocialGroupType.AristocraticLandowners, 50, 2500f, PoliticalInterestType.LandSecurity);
            _socialGroups[4] = new SocialGroup(kingdomId, SocialGroupType.MilitaryWarriors, 250, 100f, PoliticalInterestType.MilitaryExpenditure);
            _socialGroups[5] = new SocialGroup(kingdomId, SocialGroupType.PriesthoodClergy, 80, 800f, PoliticalInterestType.TempleEndowment);
            _socialGroups[6] = new SocialGroup(kingdomId, SocialGroupType.AdministrativeScribes, 60, 300f, PoliticalInterestType.CivicInfrastructure);
            _socialGroups[7] = new SocialGroup(kingdomId, SocialGroupType.UnfreeBondspersons, 200, 10f, PoliticalInterestType.FamineEmergencyRelief);
        }

        public SocialGroup GetSocialGroup(SocialGroupType type)
        {
            int index = (int)type;
            return (index >= 0 && index < TotalSocialGroupTypes) ? _socialGroups[index] : null;
        }

        public bool AddFaction(PoliticalFaction faction)
        {
            if (faction == null || _factionCount >= MaxFactions) return false;
            for (int i = 0; i < _factionCount; i++)
            {
                if (_factions[i].FactionId == faction.FactionId) return false;
            }
            _factions[_factionCount++] = faction;
            return true;
        }

        public PoliticalFaction GetFaction(int index) => (index >= 0 && index < _factionCount) ? _factions[index] : null;

        public PoliticalFaction FindFaction(uint factionId)
        {
            for (int i = 0; i < _factionCount; i++)
            {
                if (_factions[i].FactionId == factionId) return _factions[i];
            }
            return null;
        }

        public bool AddOffice(PoliticalOffice office)
        {
            if (office == null || _officeCount >= MaxOffices) return false;
            for (int i = 0; i < _officeCount; i++)
            {
                if (_offices[i].OfficeId == office.OfficeId) return false;
            }
            _offices[_officeCount++] = office;
            return true;
        }

        public PoliticalOffice GetOffice(int index) => (index >= 0 && index < _officeCount) ? _offices[index] : null;

        public PoliticalOffice FindOffice(PoliticalOfficeType type)
        {
            for (int i = 0; i < _officeCount; i++)
            {
                if (_offices[i].OfficeType == type) return _offices[i];
            }
            return null;
        }

        public bool AddInstitution(PoliticalInstitution institution)
        {
            if (institution == null || _institutionCount >= MaxInstitutions) return false;
            for (int i = 0; i < _institutionCount; i++)
            {
                if (_institutions[i].InstitutionId == institution.InstitutionId) return false;
            }
            _institutions[_institutionCount++] = institution;
            return true;
        }

        public PoliticalInstitution GetInstitution(int index) => (index >= 0 && index < _institutionCount) ? _institutions[index] : null;

        public float CalculateAverageFactionLoyalty()
        {
            if (_factionCount == 0) return 0.70f;
            float total = 0f;
            for (int i = 0; i < _factionCount; i++)
            {
                total += _factions[i].LoyaltyToRuler;
            }
            return total / _factionCount;
        }
    }
}
