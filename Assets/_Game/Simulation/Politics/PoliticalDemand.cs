using System;

namespace Game.Simulation.Politics
{
    /// <summary>
    /// Concrete political demand presented to the sovereign or governing council by a faction or social group.
    /// Derived causally from grievances and material conditions.
    /// </summary>
    public sealed class PoliticalDemand
    {
        public uint DemandId { get; init; }
        public uint KingdomId { get; init; }
        public uint FactionId { get; init; }
        public SocialGroupType OriginGroup { get; init; }
        public PoliticalInterestType InterestType { get; init; }
        public PoliticalReformType RequestedReform { get; init; }
        public float Urgency { get; set; }           // 0.0 to 1.0
        public int DaysPending { get; set; }
        public bool IsResolved { get; set; }
        public bool WasConceded { get; set; }
        public string NarrativeDescription { get; init; }

        public PoliticalDemand(
            uint demandId,
            uint kingdomId,
            uint factionId,
            SocialGroupType originGroup,
            PoliticalInterestType interestType,
            PoliticalReformType requestedReform,
            float initialUrgency,
            string description)
        {
            DemandId = demandId;
            KingdomId = kingdomId;
            FactionId = factionId;
            OriginGroup = originGroup;
            InterestType = interestType;
            RequestedReform = requestedReform;
            Urgency = Math.Clamp(initialUrgency, 0.0f, 1.0f);
            DaysPending = 0;
            IsResolved = false;
            WasConceded = false;
            NarrativeDescription = description ?? string.Empty;
        }

        public void StepDay()
        {
            if (IsResolved) return;
            DaysPending++;
            // Unaddressed demands grow more urgent over time
            Urgency = Math.Min(1.0f, Urgency + 0.003f);
        }

        public void Resolve(bool conceded)
        {
            IsResolved = true;
            WasConceded = conceded;
        }
    }
}
