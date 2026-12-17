using System;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents an active traveling diplomatic envoy corps dispatched between polities.
    /// Operates materially: takes physical travel days, carries real commodities/treasure,
    /// and can be intercepted, delayed, welcomed, or expelled.
    /// </summary>
    public sealed class DiplomaticMission
    {
        public uint MissionId { get; set; }
        public uint OriginKingdomId { get; set; }
        public uint DestinationKingdomId { get; set; }
        public DiplomaticMissionType MissionType { get; set; }
        public string EnvoyName { get; set; }
        public float EnvoyDiplomaticSkill { get; set; } // 0.0f to 1.0f
        public int DaysInTransit { get; set; }
        public int TotalTravelDaysRequired { get; set; }
        public DiplomaticMissionStatus Status { get; set; }
        public float CarriedSilverDeben { get; set; }
        public float CarriedGrainTons { get; set; }
        public Treaty ProposedTreaty { get; set; }
        public string OutcomeSummary { get; set; }

        public DiplomaticMission() { }

        public DiplomaticMission(
            uint missionId,
            uint originId,
            uint destinationId,
            DiplomaticMissionType missionType,
            string envoyName,
            float skill,
            int travelDaysRequired,
            float silver = 0f,
            float grain = 0f,
            Treaty proposedTreaty = null)
        {
            MissionId = missionId;
            OriginKingdomId = originId;
            DestinationKingdomId = destinationId;
            MissionType = missionType;
            EnvoyName = envoyName ?? "Royal Envoy";
            EnvoyDiplomaticSkill = Math.Clamp(skill, 0.1f, 1.0f);
            DaysInTransit = 0;
            TotalTravelDaysRequired = Math.Max(1, travelDaysRequired);
            Status = DiplomaticMissionStatus.InTransit;
            CarriedSilverDeben = silver;
            CarriedGrainTons = grain;
            ProposedTreaty = proposedTreaty;
            OutcomeSummary = string.Empty;
        }

        /// <summary>
        /// Daily advance of the mission. Returns true if status transitioned to arrived/completed.
        /// Zero allocations.
        /// </summary>
        public bool StepDaily()
        {
            if (Status != DiplomaticMissionStatus.InTransit)
                return false;

            DaysInTransit++;
            if (DaysInTransit >= TotalTravelDaysRequired)
            {
                Status = DiplomaticMissionStatus.Negotiating;
                return true;
            }

            return false;
        }

        public void Conclude(DiplomaticMissionStatus outcome, string summary)
        {
            Status = outcome;
            OutcomeSummary = summary ?? string.Empty;
        }
    }
}
