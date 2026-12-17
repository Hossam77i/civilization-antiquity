using System;
using Game.Time;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Long-distance academic or technological study mission traversing network routes.
    /// Stage 2.1-C-G-G: Scholar Missions & Non-Instant Transfer.
    /// Pure domain model; zero UnityEngine dependencies.
    /// </summary>
    public sealed class ScholarMission
    {
        public uint MissionId { get; init; }
        public uint OriginNodeId { get; init; }
        public uint DestinationNodeId { get; init; }
        public uint ScholarAgentId { get; init; }
        public uint TargetKnowledgeId { get; init; }
        public uint TargetArtifactId { get; init; }
        public ScholarMissionStatus Status { get; private set; }
        public float DistanceKm { get; init; }
        public int TotalTravelDays { get; init; }
        public int TotalStudyDays { get; init; }
        public int TravelDaysRemaining { get; private set; }
        public int StudyDaysRemaining { get; private set; }
        public float LanguageCompatibility { get; init; }
        public float FidelityAchieved { get; private set; }
        public HistoricalDate StartDate { get; init; }
        public HistoricalDate CompletedDate { get; private set; }

        public ScholarMission(
            uint missionId,
            uint originNodeId,
            uint destinationNodeId,
            uint scholarAgentId,
            uint targetKnowledgeId,
            uint targetArtifactId,
            float distanceKm,
            int travelDays = 30,
            int studyDays = 90,
            float languageCompatibility = 0.85f,
            HistoricalDate startDate = default)
        {
            MissionId = missionId;
            OriginNodeId = originNodeId;
            DestinationNodeId = destinationNodeId;
            ScholarAgentId = scholarAgentId;
            TargetKnowledgeId = targetKnowledgeId;
            TargetArtifactId = targetArtifactId;
            DistanceKm = Math.Max(1.0f, distanceKm);
            TotalTravelDays = Math.Max(1, travelDays);
            TotalStudyDays = Math.Max(1, studyDays);
            TravelDaysRemaining = TotalTravelDays;
            StudyDaysRemaining = TotalStudyDays;
            LanguageCompatibility = Math.Clamp(languageCompatibility, 0.1f, 1.0f);
            Status = ScholarMissionStatus.TravelingTo;
            FidelityAchieved = 0.0f;
            StartDate = startDate;
        }

        /// <summary>
        /// Steps the scholar mission by a given number of days.
        /// Manages transitions: TravelingTo -> Studying -> Returning -> Completed.
        /// </summary>
        public bool StepDays(
            int days,
            HistoricalDate currentDate,
            float scholarSkillFactor = 1.0f,
            float foreignInstitutionAccessQuality = 1.0f)
        {
            if (Status == ScholarMissionStatus.Completed || Status == ScholarMissionStatus.Failed)
                return false;

            if (Status == ScholarMissionStatus.TravelingTo)
            {
                TravelDaysRemaining -= days;
                if (TravelDaysRemaining <= 0)
                {
                    Status = ScholarMissionStatus.Studying;
                    TravelDaysRemaining = TotalTravelDays; // Reset for return trip
                }
            }
            else if (Status == ScholarMissionStatus.Studying)
            {
                StudyDaysRemaining -= days;

                float studyFidelityIncrement = 0.005f * days * LanguageCompatibility * scholarSkillFactor * foreignInstitutionAccessQuality;
                FidelityAchieved = Math.Clamp(FidelityAchieved + studyFidelityIncrement, 0.0f, 0.90f);

                if (StudyDaysRemaining <= 0)
                {
                    Status = ScholarMissionStatus.Returning;
                }
            }
            else if (Status == ScholarMissionStatus.Returning)
            {
                TravelDaysRemaining -= days;
                if (TravelDaysRemaining <= 0)
                {
                    Status = ScholarMissionStatus.Completed;
                    CompletedDate = currentDate;
                    return true; // Completed this step
                }
            }

            return false;
        }

        public void Abort()
        {
            Status = ScholarMissionStatus.Failed;
        }
    }
}
