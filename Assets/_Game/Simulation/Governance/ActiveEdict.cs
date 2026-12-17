using System;
using Game.Time;

namespace Game.Simulation.Governance
{
    /// <summary>
    /// Represents an active royal edict or policy execution progressing over time through institutions.
    /// Captures delayed execution, bureaucratic friction, and institutional resistance.
    /// </summary>
    public sealed class ActiveEdict
    {
        public uint EdictId { get; init; }
        public uint CommandId { get; init; }
        public string ActionName { get; init; }
        public uint TargetEntityId { get; init; }
        public float ParameterValue { get; init; }
        public HistoricalDate IssuedDate { get; init; }
        public int RequiredDays { get; init; }
        public int ElapsedDays { get; private set; }
        public ImplementationStatus Status { get; set; }
        public float ImplementationQuality { get; set; } // 0.0 to 1.0 based on official competence and friction
        public string StatusNarrative { get; set; }

        public float Progress01 => RequiredDays > 0 ? Math.Clamp((float)ElapsedDays / RequiredDays, 0f, 1f) : 1f;
        public bool IsFinished => Status == ImplementationStatus.FullImplementation ||
                                  Status == ImplementationStatus.PartialImplementation ||
                                  Status == ImplementationStatus.FailedImplementation ||
                                  Status == ImplementationStatus.Revoked;

        public Action<ActiveEdict> OnCompletionCallback { get; set; }

        public ActiveEdict(
            uint edictId,
            uint commandId,
            string actionName,
            uint targetEntityId,
            float parameterValue,
            HistoricalDate issuedDate,
            int requiredDays,
            float implementationQuality = 1.0f)
        {
            EdictId = edictId;
            CommandId = commandId;
            ActionName = actionName ?? "RoyalDecree";
            TargetEntityId = targetEntityId;
            ParameterValue = parameterValue;
            IssuedDate = issuedDate;
            RequiredDays = Math.Max(1, requiredDays);
            ElapsedDays = 0;
            Status = ImplementationStatus.InProgress;
            ImplementationQuality = Math.Clamp(implementationQuality, 0.1f, 1.0f);
            StatusNarrative = $"Edict {ActionName} initiated on {issuedDate.ToEraString()}.";
        }

        public void StepDaily()
        {
            if (IsFinished) return;

            ElapsedDays++;
            if (ElapsedDays >= RequiredDays)
            {
                if (ImplementationQuality >= 0.75f)
                    Status = ImplementationStatus.FullImplementation;
                else if (ImplementationQuality >= 0.35f)
                    Status = ImplementationStatus.PartialImplementation;
                else
                    Status = ImplementationStatus.FailedImplementation;

                StatusNarrative = $"Edict {ActionName} concluded with {Status} (Quality: {ImplementationQuality * 100f:F0}%).";
                OnCompletionCallback?.Invoke(this);
            }
        }

        public void RestoreProgress(int elapsedDays, ImplementationStatus status)
        {
            ElapsedDays = Math.Max(0, elapsedDays);
            Status = status;
        }
    }
}
