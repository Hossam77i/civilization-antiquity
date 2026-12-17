using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Era-appropriate institutional body through which policy is ratified,
    /// succession is contested or confirmed, and faction coalitions negotiate.
    /// </summary>
    public sealed class PoliticalInstitution
    {
        public const int MaxMembers = 16;

        public uint InstitutionId { get; init; }
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public PoliticalInstitutionType Type { get; init; }
        public int MeetingCadenceDays { get; init; }
        public int DaysUntilNextSession { get; set; }
        public ElectionSystemType VotingProcedure { get; set; }

        public bool HasSuccessionRatificationAuthority { get; set; }
        public bool HasTaxVetoAuthority { get; set; }
        public bool HasWarDeclarationAuthority { get; set; }

        private readonly uint[] _memberAgentIds = new uint[MaxMembers];
        private int _memberCount;

        public int MemberCount => _memberCount;

        public PoliticalInstitution(
            uint institutionId,
            uint kingdomId,
            string name,
            PoliticalInstitutionType type,
            int cadenceDays = 30,
            ElectionSystemType votingProcedure = ElectionSystemType.ElderCouncilVoting)
        {
            InstitutionId = institutionId;
            KingdomId = kingdomId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Type = type;
            MeetingCadenceDays = Math.Max(1, cadenceDays);
            DaysUntilNextSession = MeetingCadenceDays;
            VotingProcedure = votingProcedure;
            _memberCount = 0;

            // Historical baseline authorities
            HasSuccessionRatificationAuthority = (type == PoliticalInstitutionType.CouncilOfElders || type == PoliticalInstitutionType.PriestlyConclave);
            HasTaxVetoAuthority = (type == PoliticalInstitutionType.CouncilOfElders || type == PoliticalInstitutionType.MunicipalMagistracy);
            HasWarDeclarationAuthority = (type == PoliticalInstitutionType.MilitaryHighCouncil || type == PoliticalInstitutionType.RoyalCourt);
        }

        public bool AddMember(uint agentId)
        {
            if (agentId == 0 || _memberCount >= MaxMembers) return false;
            for (int i = 0; i < _memberCount; i++)
            {
                if (_memberAgentIds[i] == agentId) return false;
            }
            _memberAgentIds[_memberCount++] = agentId;
            return true;
        }

        public bool RemoveMember(uint agentId)
        {
            for (int i = 0; i < _memberCount; i++)
            {
                if (_memberAgentIds[i] == agentId)
                {
                    _memberAgentIds[i] = _memberAgentIds[_memberCount - 1];
                    _memberAgentIds[_memberCount - 1] = 0;
                    _memberCount--;
                    return true;
                }
            }
            return false;
        }

        public uint GetMember(int index) => (index >= 0 && index < _memberCount) ? _memberAgentIds[index] : 0;

        public bool StepDay()
        {
            DaysUntilNextSession--;
            if (DaysUntilNextSession <= 0)
            {
                DaysUntilNextSession = MeetingCadenceDays;
                return true; // Convene session today
            }
            return false;
        }
    }
}
