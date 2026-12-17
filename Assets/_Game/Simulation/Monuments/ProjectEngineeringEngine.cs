using System;
using System.Collections.Generic;
using Game.International.Chronicle;
using Game.Science;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Bridges monumental architectural ambition with the Stage 2.1 Scientific Foundation.
    /// Evaluates engineering capability, identifies knowledge bottlenecks, and registers
    /// emergent Research Problems rather than utilizing arbitrary skill bonuses.
    /// Allocation-free in steady-state execution.
    /// </summary>
    public sealed class ProjectEngineeringEngine
    {
        // Tracks mastered disciplines per polity: KingdomId -> Bitwise EngineeringDiscipline flags
        private readonly Dictionary<uint, EngineeringDiscipline> _masteredDisciplines = new(16);
        private uint _nextProblemCounter = 9000;

        public bool HasMasteredDisciplines(uint kingdomId, EngineeringDiscipline required)
        {
            if (required == EngineeringDiscipline.None) return true;
            if (!_masteredDisciplines.TryGetValue(kingdomId, out var mastered))
            {
                // Default baseline knowledge: basic structural masonry and surveying are known
                mastered = EngineeringDiscipline.StructuralMasonry | EngineeringDiscipline.SurveyingAndGeometry;
                _masteredDisciplines[kingdomId] = mastered;
            }

            return (mastered & required) == required;
        }

        public void UnlockDiscipline(uint kingdomId, EngineeringDiscipline discipline)
        {
            if (!_masteredDisciplines.TryGetValue(kingdomId, out var existing))
            {
                existing = EngineeringDiscipline.StructuralMasonry | EngineeringDiscipline.SurveyingAndGeometry;
            }

            _masteredDisciplines[kingdomId] = existing | discipline;
        }

        public EngineeringDiscipline GetMasteredDisciplines(uint kingdomId)
        {
            return _masteredDisciplines.TryGetValue(kingdomId, out var d)
                ? d
                : (EngineeringDiscipline.StructuralMasonry | EngineeringDiscipline.SurveyingAndGeometry);
        }

        public ResearchProblem TriggerEngineeringResearchProblem(
            MonumentProject project,
            SimulationChronicle chronicle,
            HistoricalDate currentDate)
        {
            uint problemId = _nextProblemCounter++;
            string title = $"{project.SpecificType} Architectural Bottleneck";

            var problem = new ResearchProblem(
                problemId,
                $"monument-eng-{project.ProjectId}-{(uint)project.EngineeringRequirements}",
                title,
                ProblemCategory.InfrastructureConstraint,
                ProblemDomain.Infrastructure | ProblemDomain.Materials,
                new ProblemContext
                {
                    OriginSettlementId = project.SettlementId,
                    KingdomId = project.KingdomId,
                    TerritoryId = project.TerritoryId
                },
                new ProblemEvidence
                {
                    EvidenceDescription = $"Engineering analysis for project {project.Name} revealed an unmastered discipline: {project.EngineeringRequirements}."
                },
                new ProblemOwnership
                {
                    Scope = ProblemOwnershipScope.Settlement,
                    PrimaryEntityId = project.SettlementId
                },
                currentDate)
            {
                SeverityTier = ProblemSeverityTier.Acute,
                SeverityScore = 0.75f,
                Urgency = 0.80f,
                PriorityScore = 0.85f,
                Lifecycle = ProblemLifecycleState.Active
            };

            chronicle?.RecordEvent(
                0,
                InternationalEventType.ProjectMilestoneReached,
                project.KingdomId,
                project.SettlementId,
                project.TerritoryId,
                currentDate,
                2,
                $"Monumental project {project.Name} generated scientific research problem #{problemId}: {title}");

            return problem;
        }

        /// <summary>
        /// Applies foreign engineering expertise received through diplomatic treaties or expert missions.
        /// </summary>
        public void IntegrateForeignArchitect(
            MonumentProject project,
            uint foreignKingdomId,
            EngineeringDiscipline foreignDiscipline,
            float qualityBonus,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            if (project == null) return;

            UnlockDiscipline(project.KingdomId, foreignDiscipline);

            project.AddHistoricalLayer(new HistoricalLayerRecord(
                (uint)(project.HistoricalLayers.Count + 1),
                currentDate,
                foreignKingdomId,
                $"Foreign master architect from Kingdom #{foreignKingdomId} oversaw advanced engineering.",
                qualityContribution: Math.Max(0.05f, qualityBonus),
                significanceContribution: 15f));

            chronicle?.RecordEvent(
                0,
                InternationalEventType.DiplomaticMissionDispatched,
                foreignKingdomId,
                project.KingdomId,
                project.TerritoryId,
                currentDate,
                2,
                $"Foreign master architect from Kingdom #{foreignKingdomId} arrived to direct {project.Name}");
        }
    }
}
