using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Candidate eligible for sovereign succession.
    /// Tracks dynastic legitimacy, age, backing faction, and claim strength.
    /// </summary>
    public sealed class SuccessionCandidate
    {
        public uint AgentId { get; init; }
        public string Name { get; init; }
        public uint DynastyId { get; init; }
        public int AgeYears { get; set; }
        public float ClaimStrength { get; set; }        // 0.0 to 1.0
        public uint BackingFactionId { get; set; }
        public float PersonalPrestige { get; set; }     // 0.0 to 1.0
        public bool IsEligible { get; set; }

        public SuccessionCandidate(
            uint agentId,
            string name,
            uint dynastyId,
            int ageYears,
            float claimStrength,
            uint backingFactionId = 0,
            float prestige = 0.50f)
        {
            AgentId = agentId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            DynastyId = dynastyId;
            AgeYears = ageYears;
            ClaimStrength = Math.Clamp(claimStrength, 0.0f, 1.0f);
            BackingFactionId = backingFactionId;
            PersonalPrestige = Math.Clamp(prestige, 0.0f, 1.0f);
            IsEligible = true;
        }
    }

    /// <summary>
    /// Governs royal succession, dynastic continuity, regency councils, and succession crises.
    /// Enforces historical legal and institutional succession procedures.
    /// </summary>
    public sealed class SuccessionState
    {
        public const int MaxCandidates = 8;

        public uint KingdomId { get; init; }
        public SuccessionLaw ActiveLaw { get; set; }
        public SuccessionCrisisState CrisisState { get; set; }
        public uint DesignatedHeirAgentId { get; set; }
        public uint RegentAgentId { get; set; }
        public bool RegencyCouncilActive => RegentAgentId != 0;

        private readonly SuccessionCandidate[] _candidates = new SuccessionCandidate[MaxCandidates];
        private int _candidateCount;

        public int CandidateCount => _candidateCount;

        public SuccessionState(uint kingdomId, SuccessionLaw initialLaw = SuccessionLaw.AgnaticPrimogeniture)
        {
            KingdomId = kingdomId;
            ActiveLaw = initialLaw;
            CrisisState = SuccessionCrisisState.None;
            DesignatedHeirAgentId = 0;
            RegentAgentId = 0;
            _candidateCount = 0;
        }

        public bool AddCandidate(SuccessionCandidate candidate)
        {
            if (candidate == null || _candidateCount >= MaxCandidates) return false;
            for (int i = 0; i < _candidateCount; i++)
            {
                if (_candidates[i].AgentId == candidate.AgentId)
                {
                    _candidates[i] = candidate;
                    return true;
                }
            }
            _candidates[_candidateCount++] = candidate;
            return true;
        }

        public SuccessionCandidate GetCandidate(int index) => (index >= 0 && index < _candidateCount) ? _candidates[index] : null;

        public SuccessionCandidate FindCandidate(uint agentId)
        {
            for (int i = 0; i < _candidateCount; i++)
            {
                if (_candidates[i].AgentId == agentId) return _candidates[i];
            }
            return null;
        }

        public void ClearCandidates()
        {
            _candidateCount = 0;
        }

        /// <summary>
        /// Selects the legitimate successor according to active institutional law.
        /// Zero allocations.
        /// </summary>
        public SuccessionCandidate ResolveSuccessor()
        {
            if (_candidateCount == 0) return null;

            // 1. Designated heir check
            if (ActiveLaw == SuccessionLaw.DynasticDesignation && DesignatedHeirAgentId != 0)
            {
                var designated = FindCandidate(DesignatedHeirAgentId);
                if (designated != null && designated.IsEligible) return designated;
            }

            // 2. Select strongest eligible candidate by claim strength and prestige
            SuccessionCandidate best = null;
            float maxScore = -1f;

            for (int i = 0; i < _candidateCount; i++)
            {
                var cand = _candidates[i];
                if (!cand.IsEligible) continue;

                float score = cand.ClaimStrength * 0.60f + cand.PersonalPrestige * 0.40f;
                if (score > maxScore)
                {
                    maxScore = score;
                    best = cand;
                }
            }

            return best;
        }
    }
}
