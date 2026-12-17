using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Encapsulates active non-constitutional political struggles, including
    /// palace conspiracies, military coups, provincial rebellions, and dynastic civil wars.
    /// Strictly connects with Military formations, demographics, and municipal order.
    /// </summary>
    public sealed class PoliticalConflictState
    {
        public uint KingdomId { get; init; }
        public PoliticalConflictType ActiveConflict { get; set; }
        public int ConflictDurationDays { get; set; }

        // Palace Coup State
        public uint CoupFactionId { get; set; }
        public float CoupPlanningProgress { get; set; } // 0.0 to 1.0
        public bool CoupAttempted { get; set; }
        public bool CoupSucceeded { get; set; }

        // Provincial Rebellion State
        public uint RebelFactionId { get; set; }
        public uint RebelOriginSettlementId { get; set; }
        public uint RebelHeadcount { get; set; }
        public bool RebellionActive { get; set; }

        // Dynastic Civil War State
        public uint LoyalistFactionId { get; set; }
        public uint InsurgentFactionId { get; set; }
        public uint RebelClaimantAgentId { get; set; }
        public bool CivilWarActive { get; set; }
        public int TotalCasualties { get; set; }

        public PoliticalConflictState(uint kingdomId)
        {
            KingdomId = kingdomId;
            ActiveConflict = PoliticalConflictType.None;
            ConflictDurationDays = 0;
            CoupFactionId = 0;
            CoupPlanningProgress = 0f;
            CoupAttempted = false;
            CoupSucceeded = false;
            RebelFactionId = 0;
            RebelOriginSettlementId = 0;
            RebelHeadcount = 0;
            RebellionActive = false;
            LoyalistFactionId = 0;
            InsurgentFactionId = 0;
            RebelClaimantAgentId = 0;
            CivilWarActive = false;
            TotalCasualties = 0;
        }

        public void TriggerCoup(uint factionId)
        {
            ActiveConflict = PoliticalConflictType.ArmedCoup;
            CoupFactionId = factionId;
            CoupPlanningProgress = 0.50f;
            CoupAttempted = false;
            CoupSucceeded = false;
            ConflictDurationDays = 0;
        }

        public void TriggerRebellion(uint factionId, uint settlementId, uint initialRebels)
        {
            ActiveConflict = PoliticalConflictType.ProvincialRebellion;
            RebelFactionId = factionId;
            RebelOriginSettlementId = settlementId;
            RebelHeadcount = initialRebels;
            RebellionActive = true;
            ConflictDurationDays = 0;
        }

        public void TriggerCivilWar(uint loyalistFactionId, uint insurgentFactionId, uint claimantAgentId)
        {
            ActiveConflict = PoliticalConflictType.DynasticCivilWar;
            LoyalistFactionId = loyalistFactionId;
            InsurgentFactionId = insurgentFactionId;
            RebelClaimantAgentId = claimantAgentId;
            CivilWarActive = true;
            ConflictDurationDays = 0;
            TotalCasualties = 0;
        }

        public void ResolveConflict()
        {
            ActiveConflict = PoliticalConflictType.None;
            ConflictDurationDays = 0;
            RebellionActive = false;
            CivilWarActive = false;
            CoupFactionId = 0;
            CoupPlanningProgress = 0f;
        }

        public void StepDay()
        {
            if (ActiveConflict == PoliticalConflictType.None) return;
            ConflictDurationDays++;
        }
    }
}
