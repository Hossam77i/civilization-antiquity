using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.Time;

namespace Game.Simulation.Monuments
{
    /// <summary>
    /// Core entity representing a Great Project, public work, temple, fortress, or emergent wonder.
    /// Manages persistent historical identity, phased engineering progress, physical material inventory,
    /// labor cohorts, structural quality, and generational historical layers.
    /// Strictly decoupled from Unity presentation dependencies.
    /// </summary>
    public sealed class MonumentProject
    {
        public uint ProjectId { get; set; }
        public string Name { get; set; }
        public MonumentCategory Category { get; set; }
        public string SpecificType { get; set; }
        public uint KingdomId { get; set; }
        public uint SettlementId { get; set; }
        public ushort TerritoryId { get; set; }
        public ProjectSponsorType SponsorType { get; set; }

        public HistoricalDate FoundingDate { get; set; }
        public HistoricalDate PlannedCompletionDate { get; set; }
        public HistoricalDate ActualCompletionDate { get; set; }

        public MonumentProjectPhase CurrentPhase { get; set; }
        public float PhaseProgress { get; set; } // 0.0f to 1.0f within current phase
        public float TotalProgress { get; set; } // 0.0f to 1.0f across entire project
        public float DesignComplexity { get; set; } // 1.0f to 10.0f scale factor
        public EngineeringDiscipline EngineeringRequirements { get; set; }

        public float AllocatedBudgetDeben { get; set; }
        public float SpentBudgetDeben { get; set; }
        public float MonthlyMaintenanceDeben { get; set; }

        public float StructuralCondition { get; set; } // 0.0f (ruined) to 1.0f (pristine)
        public float StructuralQuality { get; set; }   // 0.0f (shoddy) to 1.0f (masterwork)
        public float CorruptionRate { get; set; }       // 0.0f (clean) to 1.0f (pervasive skimming)
        public float CorruptionSkimmedDeben { get; set; }

        public float SignificanceScore { get; set; }
        public MonumentSignificanceTier SignificanceTier { get; set; }
        public bool IsWonder { get; set; }
        public string BlockedDelayReason { get; set; } = string.Empty;
        public bool CompletionEffectApplied { get; set; }

        // Associated infrastructure link (e.g. port ID, storage ID, fortress formation ID)
        public uint AssociatedFacilityId { get; set; }

        // Material Collections
        private readonly Dictionary<CommodityType, float> _requiredMaterials = new(8);
        private readonly Dictionary<CommodityType, float> _deliveredMaterials = new(8);
        private readonly Dictionary<CommodityType, float> _consumedMaterials = new(8);

        // Labor Cohort Collection
        private readonly Dictionary<LaborCohortType, int> _assignedWorkers = new(8);

        // Generational Archaeology Layers
        private readonly List<HistoricalLayerRecord> _historicalLayers = new(4);

        public Dictionary<CommodityType, float> RequiredMaterials => _requiredMaterials;
        public Dictionary<CommodityType, float> DeliveredMaterials => _deliveredMaterials;
        public Dictionary<CommodityType, float> ConsumedMaterials => _consumedMaterials;
        public Dictionary<LaborCohortType, int> AssignedWorkers => _assignedWorkers;
        public List<HistoricalLayerRecord> HistoricalLayers => _historicalLayers;

        public bool IsActiveConstruction =>
            CurrentPhase >= MonumentProjectPhase.SitePreparation &&
            CurrentPhase <= MonumentProjectPhase.FinalInspection;

        public bool IsOperational =>
            CurrentPhase == MonumentProjectPhase.CompletedActive ||
            CurrentPhase == MonumentProjectPhase.UnderMaintenance ||
            CurrentPhase == MonumentProjectPhase.Damaged;

        public int TotalAssignedWorkers
        {
            get
            {
                int sum = 0;
                foreach (var kvp in _assignedWorkers)
                {
                    sum += kvp.Value;
                }
                return sum;
            }
        }

        public MonumentProject() { }

        public MonumentProject(
            uint projectId,
            string name,
            MonumentCategory category,
            string specificType,
            uint kingdomId,
            uint settlementId,
            ushort territoryId,
            ProjectSponsorType sponsorType,
            HistoricalDate foundingDate,
            float designComplexity = 3.0f,
            EngineeringDiscipline engineeringRequirements = EngineeringDiscipline.StructuralMasonry,
            float allocatedBudgetDeben = 1000f,
            float monthlyMaintenanceDeben = 15f)
        {
            ProjectId = projectId;
            Name = name ?? "Monumental Project";
            Category = category;
            SpecificType = specificType ?? "Monument";
            KingdomId = kingdomId;
            SettlementId = settlementId;
            TerritoryId = territoryId;
            SponsorType = sponsorType;

            FoundingDate = foundingDate;
            PlannedCompletionDate = new HistoricalDate(foundingDate.Year + 5, foundingDate.Month, foundingDate.Day);
            ActualCompletionDate = default;

            CurrentPhase = MonumentProjectPhase.Proposed;
            PhaseProgress = 0f;
            TotalProgress = 0f;
            DesignComplexity = Math.Max(1.0f, designComplexity);
            EngineeringRequirements = engineeringRequirements;

            AllocatedBudgetDeben = Math.Max(100f, allocatedBudgetDeben);
            SpentBudgetDeben = 0f;
            MonthlyMaintenanceDeben = Math.Max(1f, monthlyMaintenanceDeben);

            StructuralCondition = 1.0f;
            StructuralQuality = 0.50f;
            CorruptionRate = 0.05f;
            CorruptionSkimmedDeben = 0f;

            SignificanceScore = 10f;
            SignificanceTier = MonumentSignificanceTier.Local;
            IsWonder = false;
            AssociatedFacilityId = 0;
        }

        public void AddMaterialRequirement(CommodityType commodity, float quantityTons)
        {
            if (quantityTons <= 0f) return;
            if (_requiredMaterials.ContainsKey(commodity))
                _requiredMaterials[commodity] += quantityTons;
            else
                _requiredMaterials[commodity] = quantityTons;
        }

        public void DeliverMaterial(CommodityType commodity, float quantityTons)
        {
            if (quantityTons <= 0f) return;
            if (_deliveredMaterials.ContainsKey(commodity))
                _deliveredMaterials[commodity] += quantityTons;
            else
                _deliveredMaterials[commodity] = quantityTons;
        }

        public float GetDeliveredMaterial(CommodityType commodity)
        {
            return _deliveredMaterials.TryGetValue(commodity, out var amt) ? amt : 0f;
        }

        public float GetRequiredMaterial(CommodityType commodity)
        {
            return _requiredMaterials.TryGetValue(commodity, out var amt) ? amt : 0f;
        }

        public float GetConsumedMaterial(CommodityType commodity)
        {
            return _consumedMaterials.TryGetValue(commodity, out var amt) ? amt : 0f;
        }

        public void ConsumeMaterial(CommodityType commodity, float quantityTons)
        {
            if (quantityTons <= 0f) return;
            float available = GetDeliveredMaterial(commodity);
            float toConsume = Math.Min(available, quantityTons);

            _deliveredMaterials[commodity] = available - toConsume;

            if (_consumedMaterials.ContainsKey(commodity))
                _consumedMaterials[commodity] += toConsume;
            else
                _consumedMaterials[commodity] = toConsume;
        }

        public void AssignLabor(LaborCohortType cohort, int count)
        {
            _assignedWorkers[cohort] = Math.Max(0, count);
        }

        public int GetAssignedLabor(LaborCohortType cohort)
        {
            return _assignedWorkers.TryGetValue(cohort, out var c) ? c : 0;
        }

        public void RestoreConsumedMaterial(CommodityType commodity, float quantityTons)
        {
            if (quantityTons < 0f) return;
            _consumedMaterials[commodity] = quantityTons;
        }

        public void RestoreHistoricalLayer(HistoricalLayerRecord layer)
        {
            if (layer != null)
            {
                _historicalLayers.Add(layer);
            }
        }

        public void AddHistoricalLayer(HistoricalLayerRecord layer)
        {
            if (layer != null)
            {
                _historicalLayers.Add(layer);
                StructuralQuality = Math.Clamp(StructuralQuality + layer.QualityContribution, 0.10f, 1.0f);
                SignificanceScore += layer.SignificanceContribution;
            }
        }

        public void AdvancePhase(HistoricalDate currentDate)
        {
            PhaseProgress = 0f;
            switch (CurrentPhase)
            {
                case MonumentProjectPhase.Proposed:
                    CurrentPhase = MonumentProjectPhase.FeasibilityEvaluation;
                    break;
                case MonumentProjectPhase.FeasibilityEvaluation:
                    CurrentPhase = MonumentProjectPhase.Financing;
                    break;
                case MonumentProjectPhase.Financing:
                    CurrentPhase = MonumentProjectPhase.SitePreparation;
                    break;
                case MonumentProjectPhase.SitePreparation:
                    CurrentPhase = MonumentProjectPhase.Foundations;
                    break;
                case MonumentProjectPhase.Foundations:
                    CurrentPhase = MonumentProjectPhase.PrimaryStructure;
                    break;
                case MonumentProjectPhase.PrimaryStructure:
                    CurrentPhase = MonumentProjectPhase.SecondaryStructure;
                    break;
                case MonumentProjectPhase.SecondaryStructure:
                    CurrentPhase = MonumentProjectPhase.RoofingAndFinishing;
                    break;
                case MonumentProjectPhase.RoofingAndFinishing:
                    CurrentPhase = MonumentProjectPhase.DecorationAndAdornment;
                    break;
                case MonumentProjectPhase.DecorationAndAdornment:
                    CurrentPhase = MonumentProjectPhase.FinalInspection;
                    break;
                case MonumentProjectPhase.FinalInspection:
                    CurrentPhase = MonumentProjectPhase.CompletedActive;
                    ActualCompletionDate = currentDate;
                    TotalProgress = 1.0f;
                    break;
            }
        }

        public void ApplyDamage(float damageAmount)
        {
            if (damageAmount <= 0f) return;
            StructuralCondition = Math.Max(0f, StructuralCondition - damageAmount);
            if (StructuralCondition <= 0.10f)
            {
                CurrentPhase = MonumentProjectPhase.Ruined;
            }
            else if (StructuralCondition <= 0.40f)
            {
                CurrentPhase = MonumentProjectPhase.Damaged;
            }
        }

        public void Repair(float repairAmount, HistoricalDate date, string summary)
        {
            if (repairAmount <= 0f) return;
            StructuralCondition = Math.Min(1.0f, StructuralCondition + repairAmount);
            if (StructuralCondition >= 0.70f && (CurrentPhase == MonumentProjectPhase.Damaged || CurrentPhase == MonumentProjectPhase.Ruined))
            {
                CurrentPhase = MonumentProjectPhase.CompletedActive;
            }

            AddHistoricalLayer(new HistoricalLayerRecord(
                (uint)(_historicalLayers.Count + 1),
                date,
                KingdomId,
                summary ?? "Structural Restoration and Renovation",
                qualityContribution: 0.05f,
                significanceContribution: 5f));
        }
    }
}
