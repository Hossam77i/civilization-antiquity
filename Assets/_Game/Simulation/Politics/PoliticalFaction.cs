using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Organized political interest group competing for state power, resources, and policy direction.
    /// Influence emerges strictly from material wealth, demographic mass, military backing,
    /// religious authority, and control of institutional offices.
    /// </summary>
    public sealed class PoliticalFaction
    {
        public const int MaxMemberGroups = 4;
        public const int MaxActiveDemands = 4;

        public uint FactionId { get; init; }
        public uint KingdomId { get; init; }
        public string Name { get; init; }
        public FactionType Type { get; init; }
        public uint LeaderAgentId { get; set; }

        // Multi-dimensional Influence Vector (0.0 to 1.0)
        public float WealthScore { get; set; }
        public float ManpowerScore { get; set; }
        public float MilitaryCoercionScore { get; set; }
        public float ReligiousAuthorityScore { get; set; }
        public float InstitutionalAccessScore { get; set; }

        // Organizational Attributes
        public float OrganizationLevel { get; set; }  // 0.0 (chaotic mob) to 1.0 (disciplined hierarchy)
        public float CohesionScore { get; set; }      // 0.0 to 1.0 (internal agreement)
        public float LoyaltyToRuler { get; set; }      // 0.0 (actively plotting coup) to 1.0 (fanatically loyal)
        public float Radicalization { get; set; }      // 0.0 (constitutional) to 1.0 (violent insurrection)

        // Member Social Groups (Fixed size pre-allocated arrays)
        private readonly SocialGroupType[] _memberGroups = new SocialGroupType[MaxMemberGroups];
        private readonly float[] _memberWeights = new float[MaxMemberGroups];
        private int _memberGroupCount;

        // Active Demands
        private readonly PoliticalDemand[] _activeDemands = new PoliticalDemand[MaxActiveDemands];
        private int _activeDemandCount;

        public int MemberGroupCount => _memberGroupCount;
        public int ActiveDemandCount => _activeDemandCount;

        public PoliticalFaction(
            uint factionId,
            uint kingdomId,
            string name,
            FactionType type,
            uint leaderAgentId,
            float initialOrganization = 0.50f,
            float initialLoyalty = 0.70f)
        {
            FactionId = factionId;
            KingdomId = kingdomId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Type = type;
            LeaderAgentId = leaderAgentId;
            OrganizationLevel = Math.Clamp(initialOrganization, 0.10f, 1.0f);
            CohesionScore = 0.75f;
            LoyaltyToRuler = Math.Clamp(initialLoyalty, 0.0f, 1.0f);
            Radicalization = 0.05f;
            _memberGroupCount = 0;
            _activeDemandCount = 0;
        }

        public void AddMemberGroup(SocialGroupType groupType, float weight)
        {
            if (_memberGroupCount >= MaxMemberGroups) return;
            _memberGroups[_memberGroupCount] = groupType;
            _memberWeights[_memberGroupCount] = Math.Clamp(weight, 0.0f, 1.0f);
            _memberGroupCount++;
        }

        public bool TryGetMemberGroup(int index, out SocialGroupType groupType, out float weight)
        {
            if (index >= 0 && index < _memberGroupCount)
            {
                groupType = _memberGroups[index];
                weight = _memberWeights[index];
                return true;
            }
            groupType = SocialGroupType.AgrarianFarmers;
            weight = 0f;
            return false;
        }

        public void AddDemand(PoliticalDemand demand)
        {
            if (demand == null) return;
            if (_activeDemandCount >= MaxActiveDemands)
            {
                // Discard oldest demand
                for (int i = 0; i < MaxActiveDemands - 1; i++)
                {
                    _activeDemands[i] = _activeDemands[i + 1];
                }
                _activeDemands[MaxActiveDemands - 1] = demand;
            }
            else
            {
                _activeDemands[_activeDemandCount++] = demand;
            }
        }

        public PoliticalDemand GetDemand(int index) => (index >= 0 && index < _activeDemandCount) ? _activeDemands[index] : null;

        /// <summary>
        /// Computes causal effective political leverage.
        /// A wealthy but disorganized faction possesses less real power than a disciplined military junta.
        /// Zero allocations.
        /// </summary>
        public float CalculateEffectiveLeverage()
        {
            float rawBase =
                (WealthScore * 0.20f) +
                (ManpowerScore * 0.20f) +
                (MilitaryCoercionScore * 0.25f) +
                (ReligiousAuthorityScore * 0.15f) +
                (InstitutionalAccessScore * 0.20f);

            return Math.Clamp(rawBase * OrganizationLevel, 0.01f, 1.0f);
        }

        /// <summary>
        /// Adjusts loyalty and radicalization based on royal decrees, concessions, or repression.
        /// </summary>
        public void ApplyPolicyReaction(float loyaltyDelta, float radicalizationDelta)
        {
            LoyaltyToRuler = Math.Clamp(LoyaltyToRuler + loyaltyDelta, 0.0f, 1.0f);
            Radicalization = Math.Clamp(Radicalization + radicalizationDelta, 0.0f, 1.0f);
        }
    }
}
