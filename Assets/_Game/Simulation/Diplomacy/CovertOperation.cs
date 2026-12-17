using System;
using Game.Time;

namespace Game.Simulation.Diplomacy
{
    /// <summary>
    /// Represents an active covert espionage, subversion, or counterintelligence operation.
    /// Operates under risk of discovery and counter-espionage interception.
    /// </summary>
    public sealed class CovertOperation
    {
        public uint OperationId { get; set; }
        public uint InitiatorId { get; set; }
        public uint TargetId { get; set; }
        public EspionageMissionType OpType { get; set; }
        public uint TargetFactionId { get; set; }
        public uint TargetClaimantId { get; set; }
        public float PlantedDeceptionValue { get; set; }
        public float Progress { get; set; } // 0.0f to 1.0f
        public float InfiltrationLevel { get; set; } // 0.0f to 1.0f
        public float DiscoveryRisk { get; set; } // Base risk per weekly tick (e.g. 0.05f)
        public float MonthlyFundingSilverDeben { get; set; }
        public EspionageStatus Status { get; set; }
        public HistoricalDate StartDate { get; set; }
        public HistoricalDate? ResolutionDate { get; set; }
        public string OutcomeSummary { get; set; }

        public CovertOperation() { }

        public CovertOperation(
            uint opId,
            uint initiatorId,
            uint targetId,
            EspionageMissionType opType,
            HistoricalDate startDate,
            float monthlyFunding = 50f,
            float initialInfiltration = 0.20f,
            float discoveryRisk = 0.04f,
            uint targetFactionId = 0,
            uint targetClaimantId = 0,
            float deceptionValue = 0f)
        {
            OperationId = opId;
            InitiatorId = initiatorId;
            TargetId = targetId;
            OpType = opType;
            StartDate = startDate;
            MonthlyFundingSilverDeben = monthlyFunding;
            InfiltrationLevel = Math.Clamp(initialInfiltration, 0.05f, 0.95f);
            DiscoveryRisk = Math.Clamp(discoveryRisk, 0.01f, 0.50f);
            Progress = 0.0f;
            Status = EspionageStatus.Active;
            TargetFactionId = targetFactionId;
            TargetClaimantId = targetClaimantId;
            PlantedDeceptionValue = deceptionValue;
            OutcomeSummary = string.Empty;
        }

        public void StepWeekly(float progressIncrement)
        {
            if (Status != EspionageStatus.Active) return;
            Progress = Math.Min(1.0f, Progress + progressIncrement);
            if (Progress >= 1.0f)
            {
                Status = EspionageStatus.Completed;
            }
        }

        public void Discover(HistoricalDate date, string summary)
        {
            Status = EspionageStatus.Discovered;
            ResolutionDate = date;
            OutcomeSummary = summary ?? "Discovered by royal watchmen.";
        }

        public void Complete(HistoricalDate date, string summary)
        {
            Status = EspionageStatus.Completed;
            ResolutionDate = date;
            OutcomeSummary = summary ?? "Mission accomplished successfully.";
        }
    }
}
