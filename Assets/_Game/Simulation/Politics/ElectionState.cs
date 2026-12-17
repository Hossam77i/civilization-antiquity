using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Tracks active electoral proceedings for council selection, magistrate appointments,
    /// or elective kingship. Respects era-appropriate voting mechanisms and resource consumption.
    /// </summary>
    public sealed class ElectionState
    {
        public const int MaxElectionCandidates = 4;

        public uint ElectionId { get; init; }
        public uint KingdomId { get; init; }
        public PoliticalOfficeType TargetOffice { get; init; }
        public ElectionSystemType SystemType { get; init; }
        public bool IsActive { get; set; }
        public int DaysRemaining { get; set; }
        public uint WinnerAgentId { get; set; }

        private readonly uint[] _candidateAgentIds = new uint[MaxElectionCandidates];
        private readonly int[] _voteTallies = new int[MaxElectionCandidates];
        private readonly float[] _campaignSpending = new float[MaxElectionCandidates];
        private int _candidateCount;

        public int CandidateCount => _candidateCount;

        public ElectionState(uint electionId, uint kingdomId, PoliticalOfficeType targetOffice, ElectionSystemType systemType, int durationDays = 14)
        {
            ElectionId = electionId;
            KingdomId = kingdomId;
            TargetOffice = targetOffice;
            SystemType = systemType;
            IsActive = true;
            DaysRemaining = Math.Max(1, durationDays);
            WinnerAgentId = 0;
            _candidateCount = 0;
        }

        public bool AddCandidate(uint agentId)
        {
            if (agentId == 0 || _candidateCount >= MaxElectionCandidates) return false;
            for (int i = 0; i < _candidateCount; i++)
            {
                if (_candidateAgentIds[i] == agentId) return false;
            }
            _candidateAgentIds[_candidateCount] = agentId;
            _voteTallies[_candidateCount] = 0;
            _campaignSpending[_candidateCount] = 0f;
            _candidateCount++;
            return true;
        }

        public uint GetCandidate(int index) => (index >= 0 && index < _candidateCount) ? _candidateAgentIds[index] : 0;
        public int GetVotes(int index) => (index >= 0 && index < _candidateCount) ? _voteTallies[index] : 0;
        public float GetCampaignSpending(int index) => (index >= 0 && index < _candidateCount) ? _campaignSpending[index] : 0f;

        public void CastVote(int candidateIndex, int voteWeight)
        {
            if (candidateIndex >= 0 && candidateIndex < _candidateCount)
            {
                _voteTallies[candidateIndex] += Math.Max(1, voteWeight);
            }
        }

        public void AddCampaignSpending(int candidateIndex, float deben)
        {
            if (candidateIndex >= 0 && candidateIndex < _candidateCount)
            {
                _campaignSpending[candidateIndex] += Math.Max(0f, deben);
            }
        }

        public bool StepDay()
        {
            if (!IsActive) return false;
            DaysRemaining--;
            if (DaysRemaining <= 0)
            {
                Conclude();
                return true; // Completed today
            }
            return false;
        }

        public uint Conclude()
        {
            IsActive = false;
            if (_candidateCount == 0) return 0;

            int maxVotes = -1;
            int winningIndex = 0;

            for (int i = 0; i < _candidateCount; i++)
            {
                // Campaign spending gives marginal vote boost (patronage/gifts)
                int effectiveVotes = _voteTallies[i] + (int)(_campaignSpending[i] * 0.20f);
                if (effectiveVotes > maxVotes)
                {
                    maxVotes = effectiveVotes;
                    winningIndex = i;
                }
            }

            WinnerAgentId = _candidateAgentIds[winningIndex];
            return WinnerAgentId;
        }
    }
}
