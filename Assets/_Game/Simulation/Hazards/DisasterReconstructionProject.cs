using System;
using Game.Economy.Commerce;

namespace Game.Simulation.Hazards
{
    /// <summary>
    /// Civic reconstruction project mobilized to repair infrastructure, canals, or housing destroyed by a disaster.
    /// Consumes physical materials and labor hours to restore municipal capacity and resilience.
    /// </summary>
    public sealed class DisasterReconstructionProject
    {
        public uint ProjectId { get; init; }
        public uint DisasterId { get; init; }
        public uint SettlementId { get; init; }
        public string Name { get; set; }

        public float RequiredLaborHours { get; init; }
        public float AccumulatedLaborHours { get; set; }

        public float RequiredMaterialValueDeben { get; init; }
        public float CommittedMaterialValueDeben { get; set; }
        public CommodityType RequiredCommodity { get; init; }

        public float Progress => RequiredLaborHours > 0.01f ? Math.Clamp(AccumulatedLaborHours / RequiredLaborHours, 0f, 1f) : 1f;
        public bool IsCompleted { get; set; }

        public DisasterReconstructionProject(
            uint projectId,
            uint disasterId,
            uint settlementId,
            string name,
            float requiredLaborHours,
            float requiredMaterialValueDeben,
            CommodityType requiredCommodity = CommodityType.LimestoneFlux)
        {
            ProjectId = projectId;
            DisasterId = disasterId;
            SettlementId = settlementId;
            Name = name;
            RequiredLaborHours = Math.Max(100f, requiredLaborHours);
            AccumulatedLaborHours = 0f;
            RequiredMaterialValueDeben = requiredMaterialValueDeben;
            CommittedMaterialValueDeben = 0f;
            RequiredCommodity = requiredCommodity;
            IsCompleted = false;
        }

        public void ContributeLaborAndMaterials(float laborHours, float materialValue, out bool justFinished)
        {
            justFinished = false;
            if (IsCompleted) return;

            AccumulatedLaborHours += laborHours;
            CommittedMaterialValueDeben += materialValue;

            if (AccumulatedLaborHours >= RequiredLaborHours && CommittedMaterialValueDeben >= RequiredMaterialValueDeben)
            {
                IsCompleted = true;
                justFinished = true;
            }
        }
    }
}
