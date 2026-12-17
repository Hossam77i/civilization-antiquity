using System;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents a formal bilateral international accord or covenant.
    /// Treaties establish binding obligations, economic concessions, defensive terms,
    /// or secret partition clauses, and track historical violations.
    /// </summary>
    public sealed class Treaty
    {
        public uint TreatyId { get; set; }
        public TreatyType Type { get; set; }
        public uint SignatoryA { get; set; }
        public uint SignatoryB { get; set; }
        public HistoricalDate SignDate { get; set; }
        public int DurationDays { get; set; } // 0 = indefinite/perpetual
        public bool IsActive { get; set; }
        public bool IsBroken { get; set; }

        // Core Treaty Terms
        public bool DemilitarizedZone { get; set; }
        public float AnnualTributeDeben { get; set; } // SignatoryA pays SignatoryB if positive; B pays A if negative
        public float GrainSupplyGuaranteeTons { get; set; } // A supplies B if positive; B supplies A if negative
        public float TradeTariffExemption { get; set; } // 0.0f (no discount) to 1.0f (free trade)
        public bool MutualDefense { get; set; }
        public bool MilitaryAccess { get; set; }

        // Secret Clauses
        public bool HasSecretClause { get; set; }
        public uint SecretTargetActorId { get; set; }
        public string SecretClauseDescription { get; set; }

        // Violation & Enforcement
        public int ViolationCount { get; set; }
        public HistoricalDate? LastViolationDate { get; set; }
        public uint LastViolatorId { get; set; }
        public string LastViolationReason { get; set; }

        public Treaty() { }

        public Treaty(
            uint treatyId,
            TreatyType type,
            uint signatoryA,
            uint signatoryB,
            HistoricalDate signDate,
            int durationDays = 0)
        {
            TreatyId = treatyId;
            Type = type;
            SignatoryA = signatoryA;
            SignatoryB = signatoryB;
            SignDate = signDate;
            DurationDays = durationDays;
            IsActive = true;
            IsBroken = false;
            TradeTariffExemption = 0.0f;
            SecretClauseDescription = string.Empty;
            LastViolationReason = string.Empty;
        }

        public bool IsParty(uint actorId) => SignatoryA == actorId || SignatoryB == actorId;

        public uint GetOtherParty(uint actorId)
        {
            if (SignatoryA == actorId) return SignatoryB;
            if (SignatoryB == actorId) return SignatoryA;
            return 0;
        }

        public bool HasExpired(HistoricalDate currentDate)
        {
            if (DurationDays <= 0) return false;
            // Rough day conversion: 360 days/year, 30 days/month
            int elapsedDays = (currentDate.Year - SignDate.Year) * 360 +
                              (currentDate.Month - SignDate.Month) * 30 +
                              (currentDate.Day - SignDate.Day);
            return elapsedDays >= DurationDays;
        }

        public void RecordViolation(uint violatorId, HistoricalDate date, string reason)
        {
            ViolationCount++;
            LastViolationDate = date;
            LastViolatorId = violatorId;
            LastViolationReason = reason ?? string.Empty;
            IsBroken = true;
            IsActive = false;
        }
    }
}
