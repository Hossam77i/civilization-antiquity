using System;
using System.Collections.Generic;
using Game.Time;

namespace Game.International.Research
{
    /// <summary>
    /// Multi-dimensional assessment of acquired technical information or intelligence.
    /// Distinguishes vague rumors from detailed, reproducible technical blueprints.
    /// </summary>
    public readonly struct TechnicalInformationQuality
    {
        public readonly float Completeness;            // 0.0 to 1.0 (Share of blueprint/process known)
        public readonly float Accuracy;                // 0.0 to 1.0 (Freedom from error or deception)
        public readonly float Specificity;             // 0.0 to 1.0 (Exact ratios vs vague qualitative guidance)
        public readonly float Reliability;             // 0.0 to 1.0 (Credibility of the espionage/informant source)
        public readonly float Reproducibility;         // 0.0 to 1.0 (Feasibility of replication with local materials)
        public readonly float SourceConfidence;        // 0.0 to 1.0 (Agent's subjective certainty)
        public readonly float ContextualUnderstanding;  // 0.0 to 1.0 (Deep engineering comprehension vs rote mimicry)

        public TechnicalInformationQuality(
            float completeness,
            float accuracy,
            float specificity,
            float reliability,
            float reproducibility,
            float confidence,
            float contextualUnderstanding)
        {
            Completeness = Math.Clamp(completeness, 0f, 1f);
            Accuracy = Math.Clamp(accuracy, 0f, 1f);
            Specificity = Math.Clamp(specificity, 0f, 1f);
            Reliability = Math.Clamp(reliability, 0f, 1f);
            Reproducibility = Math.Clamp(reproducibility, 0f, 1f);
            SourceConfidence = Math.Clamp(confidence, 0f, 1f);
            ContextualUnderstanding = Math.Clamp(contextualUnderstanding, 0f, 1f);
        }

        /// <summary>
        /// Computes effective theoretical knowledge yield: Completeness * Accuracy * Specificity * Reliability.
        /// </summary>
        public float CalculateEffectiveKnowledgeGain()
        {
            float gain = Completeness * Accuracy * Specificity * Reliability;
            return (float)Math.Round(gain, 3);
        }

        /// <summary>
        /// Computes experimental acceleration factor for prototype testing and reverse engineering.
        /// </summary>
        public float CalculateExperimentalAccelerationFactor()
        {
            float factor = (Reproducibility * 0.50f) + (ContextualUnderstanding * 0.50f);
            return (float)Math.Round(factor, 3);
        }
    }

    /// <summary>
    /// Represents a kingdom's active status regarding a specific technology or invention.
    /// Strictly enforces the 8-stage pipeline: intelligence alone does NOT unlock manufacturing.
    /// </summary>
    public sealed class TechnologyState
    {
        public ushort TechnologyId { get; init; }
        public uint KingdomId { get; init; }
        public string Identifier { get; init; } // e.g. "tech.bronze_spoked_wheel"
        public ResearchDomain Domain { get; init; }
        public TechnologyAdoptionStage Stage { get; set; }
        public float TheoreticalKnowledgeProgress { get; set; }  // 0.0 to 1.0
        public float PrototypeTestingProgress { get; set; }        // 0.0 to 1.0
        public ushort TrainedArtisansCount { get; set; }
        public ushort RequiredArtisansForProduction { get; init; }
        public bool HasToolingAndMolds { get; set; }
        public bool HasDedicatedWorkshopBureau { get; set; }
        public ushort PrerequisiteTechId { get; set; }
        public ushort PrerequisiteTechId2 { get; set; }

        public bool CanManufacture => Stage >= TechnologyAdoptionStage.InitialProductionCapability;

        public bool ArePrerequisitesMet(IList<TechnologyState> technologies)
        {
            if (PrerequisiteTechId == 0 && PrerequisiteTechId2 == 0) return true;
            if (technologies == null) return false;

            bool met1 = PrerequisiteTechId == 0;
            bool met2 = PrerequisiteTechId2 == 0;
            for (int i = 0; i < technologies.Count; i++)
            {
                var t = technologies[i];
                if (t == null || t.KingdomId != KingdomId) continue;
                if (!met1 && t.TechnologyId == PrerequisiteTechId && t.CanManufacture) met1 = true;
                if (!met2 && t.TechnologyId == PrerequisiteTechId2 && t.CanManufacture) met2 = true;
                if (met1 && met2) return true;
            }
            return met1 && met2;
        }

        public TechnologyState(
            ushort techId,
            uint kingdomId,
            string identifier,
            ResearchDomain domain,
            ushort requiredArtisans,
            ushort prerequisiteTechId = 0,
            ushort prerequisiteTechId2 = 0)
        {
            TechnologyId = techId;
            KingdomId = kingdomId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            Domain = domain;
            Stage = TechnologyAdoptionStage.Discovery;
            TheoreticalKnowledgeProgress = 0f;
            PrototypeTestingProgress = 0f;
            TrainedArtisansCount = 0;
            RequiredArtisansForProduction = requiredArtisans;
            HasToolingAndMolds = false;
            HasDedicatedWorkshopBureau = false;
            PrerequisiteTechId = prerequisiteTechId;
            PrerequisiteTechId2 = prerequisiteTechId2;
        }

        /// <summary>
        /// Ingests acquired technical intelligence, captured prototypes, or expert knowledge transfer.
        /// Advances theoretical knowledge and experimental progress in proportion to information quality.
        /// </summary>
        public void ApplyAcquiredInformation(
            TechnicalInformationQuality infoQuality, 
            TechnologyAcquisitionPath path,
            bool hasPhysicalPrototype = false)
        {
            float knowledgeGain = infoQuality.CalculateEffectiveKnowledgeGain();
            TheoreticalKnowledgeProgress = Math.Clamp(TheoreticalKnowledgeProgress + knowledgeGain, 0f, 1f);

            // A captured physical prototype directly accelerates workshop testing and reverse engineering
            if (hasPhysicalPrototype)
            {
                float prototypeGain = (infoQuality.Reproducibility * 0.40f) + (infoQuality.Accuracy * 0.30f);
                PrototypeTestingProgress = Math.Clamp(PrototypeTestingProgress + prototypeGain, 0f, 1f);
            }

            // High contextual understanding from foreign experts unlocks tooling design
            if (path == TechnologyAcquisitionPath.ForeignExpertKnowledgeTransfer && infoQuality.ContextualUnderstanding >= 0.70f)
            {
                if (TheoreticalKnowledgeProgress >= 0.80f)
                {
                    HasToolingAndMolds = true;
                }
            }

            TryAdvanceStage();
        }

        public bool TryAdvanceStage()
        {
            switch (Stage)
            {
                case TechnologyAdoptionStage.Discovery:
                    if (TheoreticalKnowledgeProgress >= 1.0f)
                    {
                        Stage = TechnologyAdoptionStage.TheoreticalKnowledge;
                        return true;
                    }
                    break;
                case TechnologyAdoptionStage.TheoreticalKnowledge:
                    if (PrototypeTestingProgress >= 0.5f)
                    {
                        Stage = TechnologyAdoptionStage.ExperimentalPrototype;
                        return true;
                    }
                    break;
                case TechnologyAdoptionStage.ExperimentalPrototype:
                    if (PrototypeTestingProgress >= 1.0f && HasToolingAndMolds)
                    {
                        Stage = TechnologyAdoptionStage.ToolingAndDocumentation;
                        return true;
                    }
                    break;
                case TechnologyAdoptionStage.ToolingAndDocumentation:
                    if (TrainedArtisansCount >= (RequiredArtisansForProduction / 2))
                    {
                        Stage = TechnologyAdoptionStage.WorkforceApprenticeship;
                        return true;
                    }
                    break;
                case TechnologyAdoptionStage.WorkforceApprenticeship:
                    if (TrainedArtisansCount >= RequiredArtisansForProduction && HasDedicatedWorkshopBureau)
                    {
                        Stage = TechnologyAdoptionStage.Institutionalization;
                        return true;
                    }
                    break;
                case TechnologyAdoptionStage.Institutionalization:
                    Stage = TechnologyAdoptionStage.InitialProductionCapability;
                    return true;
                case TechnologyAdoptionStage.InitialProductionCapability:
                    Stage = TechnologyAdoptionStage.LargeScaleAdoption;
                    return true;
            }
            return false;
        }
    }

    public sealed class ResearchParticipant
    {
        public uint KingdomId { get; init; }
        public ushort ContributedScholarsCount { get; set; }
        public float ContributedFundingDebenPerMonth { get; set; }
        public float ContributedMaterialValueDeben { get; set; }
        public IntellectualPropertyRight IPRight { get; init; }
        public float OwnershipShareRatio { get; init; }
    }

    /// <summary>
    /// Collaborative or domestic research project.
    /// Accumulates progress from real inputs: scholars, facilities, funding, and materials.
    /// </summary>
    public sealed class ResearchProject
    {
        public uint ProjectId { get; init; }
        public string Identifier { get; init; }
        public ResearchDomain Domain { get; init; }
        public float RequiredTheoreticalProgress { get; init; }
        public float AccumulatedTheoreticalProgress { get; set; }
        public float RequiredExperimentalProgress { get; init; }
        public float AccumulatedExperimentalProgress { get; set; }
        public TechnologyAdoptionStage CurrentStage { get; set; }
        public HistoricalDate StartDate { get; init; }
        public bool IsCompleted { get; set; }

        private readonly List<ResearchParticipant> _participants;
        public IReadOnlyList<ResearchParticipant> Participants => _participants;

        public ResearchProject(
            uint projectId,
            string identifier,
            ResearchDomain domain,
            float reqTheoretical,
            float reqExperimental,
            HistoricalDate startDate)
        {
            ProjectId = projectId;
            Identifier = identifier ?? throw new ArgumentNullException(nameof(identifier));
            Domain = domain;
            RequiredTheoreticalProgress = reqTheoretical;
            AccumulatedTheoreticalProgress = 0f;
            RequiredExperimentalProgress = reqExperimental;
            AccumulatedExperimentalProgress = 0f;
            CurrentStage = TechnologyAdoptionStage.Discovery;
            StartDate = startDate;
            IsCompleted = false;
            _participants = new List<ResearchParticipant>(4);
        }

        public void AddParticipant(ResearchParticipant participant)
        {
            if (participant == null) throw new ArgumentNullException(nameof(participant));
            _participants.Add(participant);
        }

        public void AdvanceProgress(float theoreticalDelta, float experimentalDelta)
        {
            AccumulatedTheoreticalProgress += theoreticalDelta;
            AccumulatedExperimentalProgress += experimentalDelta;

            if (AccumulatedTheoreticalProgress >= RequiredTheoreticalProgress &&
                AccumulatedExperimentalProgress >= RequiredExperimentalProgress)
            {
                IsCompleted = true;
                CurrentStage = TechnologyAdoptionStage.ExperimentalPrototype;
            }
        }
    }

    /// <summary>
    /// Bilateral knowledge transfer treaty or educational exchange pact.
    /// </summary>
    public sealed class KnowledgeTransferAgreement
    {
        public uint AgreementId { get; init; }
        public uint TeachingKingdomId { get; init; }
        public uint LearningKingdomId { get; init; }
        public ResearchDomain Domain { get; init; }
        public ushort DispatchedMasterScholars { get; init; }
        public ushort EnrolledApprenticesCount { get; init; }
        public float MonthlyTuitionFeeDeben { get; init; }
        public ushort DurationMonths { get; init; }
        public ushort ElapsedMonths { get; set; }
        public HistoricalDate StartDate { get; init; }
        public bool IsActive { get; set; }
    }
}
