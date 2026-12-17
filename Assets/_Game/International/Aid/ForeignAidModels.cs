using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.International.Aid
{
    /// <summary>
    /// Bilateral foreign assistance proposal.
    /// Can be offered unilaterally or requested in response to famine, fiscal bankruptcy, or infrastructure deficits.
    /// </summary>
    public sealed class ForeignAidOffer
    {
        public uint OfferId { get; init; }
        public uint DonorEntityId { get; init; }
        public uint RecipientEntityId { get; init; }
        public AidType Category { get; init; }
        public AidMotivation PrimaryMotivation { get; init; }
        public float CommittedGrainTons { get; init; }
        public float CommittedCapitalDeben { get; init; }
        public ushort DispatchedSpecialistsCount { get; init; }
        public ushort DurationMonths { get; init; }
        public HistoricalDate ProposedDate { get; init; }
        public HistoricalDate ExpirationDate { get; init; }
        public string PoliticalConditionNotes { get; init; }

        public AidMission Accept(uint missionId, HistoricalDate acceptanceDate)
        {
            return new AidMission(
                missionId,
                DonorEntityId,
                RecipientEntityId,
                Category,
                PrimaryMotivation,
                CommittedCapitalDeben,
                CommittedGrainTons,
                DispatchedSpecialistsCount,
                DurationMonths,
                acceptanceDate);
        }
    }

    /// <summary>
    /// Active state of an in-progress or completed foreign aid mission.
    /// </summary>
    public sealed class AidMission
    {
        public uint MissionId { get; init; }
        public uint DonorEntityId { get; init; }
        public uint RecipientEntityId { get; init; }
        public AidType Category { get; init; }
        public AidMotivation Motivation { get; init; }
        public float CommittedCapitalDeben { get; init; }
        public float DeliveredCapitalDeben { get; set; }
        public float CommittedGrainTons { get; init; }
        public float DeliveredGrainTons { get; set; }
        public ushort DispatchedSpecialistsCount { get; init; }
        public ushort DurationMonths { get; init; }
        public ushort ElapsedMonths { get; set; }
        public HistoricalDate StartDate { get; init; }
        public AidMissionState State { get; set; }

        public AidMission(
            uint missionId,
            uint donorId,
            uint recipientId,
            AidType category,
            AidMotivation motivation,
            float capital,
            float grain,
            ushort specialists,
            ushort durationMonths,
            HistoricalDate startDate)
        {
            MissionId = missionId;
            DonorEntityId = donorId;
            RecipientEntityId = recipientId;
            Category = category;
            Motivation = motivation;
            CommittedCapitalDeben = capital;
            DeliveredCapitalDeben = 0f;
            CommittedGrainTons = grain;
            DeliveredGrainTons = 0f;
            DispatchedSpecialistsCount = specialists;
            DurationMonths = durationMonths;
            ElapsedMonths = 0;
            StartDate = startDate;
            State = AidMissionState.Accepted;
        }

        public void DeliverInstallment(float grainDelivered, float capitalDelivered)
        {
            DeliveredGrainTons += grainDelivered;
            DeliveredCapitalDeben += capitalDelivered;
            ElapsedMonths++;

            if (ElapsedMonths >= DurationMonths && 
                DeliveredGrainTons >= CommittedGrainTons && 
                DeliveredCapitalDeben >= CommittedCapitalDeben)
            {
                State = AidMissionState.Completed;
            }
        }
    }

    /// <summary>
    /// Extensible record measuring a discrete strategic dependency dimension between polities.
    /// Eliminates arbitrary relation scores by grounding dependency in actual reliance, criticality,
    /// substitutability, and replacement delay.
    /// </summary>
    public sealed class StrategicDependencyRecord
    {
        public DependencyDimension Dimension { get; init; }
        public uint SourceActorId { get; init; }
        public uint DependentActorId { get; init; }
        public float ActualReliance { get; set; }        // 0.0 to 1.0 (Share of domestic requirement from source)
        public float StrategicCriticality { get; init; } // 0.0 to 1.0 (Importance to survival/state capacity)
        public float Substitutability { get; set; }      // 0.0 to 1.0 (Ease of domestic or 3rd-party replacement)
        public ushort TimeToReplaceMonths { get; set; }  // Time required to develop alternative supply
        public float Exposure { get; set; }              // 0.0 to 1.0 (Lack of buffer reserves)
        public float Confidence { get; set; }            // 0.0 to 1.0 (Reliability of intelligence assessment)

        public StrategicDependencyRecord(
            DependencyDimension dimension,
            uint sourceActorId,
            uint dependentActorId,
            float actualReliance,
            float strategicCriticality,
            float substitutability,
            ushort timeToReplaceMonths,
            float exposure,
            float confidence = 1.0f)
        {
            Dimension = dimension;
            SourceActorId = sourceActorId;
            DependentActorId = dependentActorId;
            ActualReliance = Math.Clamp(actualReliance, 0f, 1f);
            StrategicCriticality = Math.Clamp(strategicCriticality, 0f, 1f);
            Substitutability = Math.Clamp(substitutability, 0f, 1f);
            TimeToReplaceMonths = timeToReplaceMonths;
            Exposure = Math.Clamp(exposure, 0f, 1f);
            Confidence = Math.Clamp(confidence, 0f, 1f);
        }

        /// <summary>
        /// Computes the net dependency score for this dimension:
        /// ReplacementDifficulty = (1 - Substitutability * 0.70) * (1 + min(2, TimeToReplaceMonths / 24))
        /// NetScore = ActualReliance * StrategicCriticality * ReplacementDifficulty * Exposure
        /// </summary>
        public float CalculateDimensionScore()
        {
            float replacementDifficulty = (1f - (Substitutability * 0.70f)) * 
                                          (1f + Math.Min(2.0f, TimeToReplaceMonths / 24f));

            float rawScore = ActualReliance * StrategicCriticality * replacementDifficulty * Exposure;
            return (float)Math.Round(Math.Clamp(rawScore, 0f, 1f), 3);
        }
    }

    /// <summary>
    /// Extensible mathematical evaluator calculating structural dependency of a recipient on a donor polity.
    /// Eliminates arbitrary relation bonuses by deriving geopolitical leverage from actual economic reliance.
    /// </summary>
    public static class StrategicDependencyCalculator
    {
        public const float DefaultFoodWeight = 0.40f;
        public const float DefaultTechnicalWeight = 0.35f;
        public const float DefaultDebtWeight = 0.25f;

        /// <summary>
        /// Evaluates a multi-dimensional composite dependency index across arbitrary extensible dimensions.
        /// </summary>
        public static float CalculateCompositeDependency(IReadOnlyList<StrategicDependencyRecord> dependencies)
        {
            if (dependencies == null || dependencies.Count == 0) return 0f;

            float totalWeight = 0f;
            float weightedSum = 0f;

            for (int i = 0; i < dependencies.Count; i++)
            {
                var dep = dependencies[i];
                float weight = dep.StrategicCriticality;
                if (weight <= 0f) weight = 0.1f;

                weightedSum += dep.CalculateDimensionScore() * weight;
                totalWeight += weight;
            }

            if (totalWeight <= 0f) return 0f;
            return (float)Math.Round(Math.Clamp(weightedSum / totalWeight, 0f, 1f), 3);
        }

        /// <summary>
        /// Legacy 3-pillar calculation method preserved for backwards compatibility with baseline tests.
        /// </summary>
        public static float CalculateDependency(
            float importedDonorGrainTons,
            float totalRecipientCaloricDemandTons,
            ushort foreignEngineersFromDonor,
            ushort totalActiveRecipientEngineers,
            float debtOwedToDonorDeben,
            float recipientAnnualStateRevenueDeben)
        {
            float foodRatio = totalRecipientCaloricDemandTons > 0f 
                ? Math.Clamp(importedDonorGrainTons / totalRecipientCaloricDemandTons, 0f, 1f) 
                : 0f;

            float techRatio = totalActiveRecipientEngineers > 0 
                ? Math.Clamp((float)foreignEngineersFromDonor / totalActiveRecipientEngineers, 0f, 1f) 
                : (foreignEngineersFromDonor > 0 ? 1f : 0f);

            float debtRatio = recipientAnnualStateRevenueDeben > 0f 
                ? Math.Clamp(debtOwedToDonorDeben / recipientAnnualStateRevenueDeben, 0f, 1f) 
                : (debtOwedToDonorDeben > 0f ? 1f : 0f);

            float index = (foodRatio * DefaultFoodWeight) + (techRatio * DefaultTechnicalWeight) + (debtRatio * DefaultDebtWeight);
            return (float)Math.Round(Math.Clamp(index, 0f, 1f), 3);
        }
    }
}
