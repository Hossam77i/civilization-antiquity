using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Core.Random;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Science.Engines;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Culture;
using Game.Simulation.Engines;
using Game.Simulation.Health;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Hazards
{
    /// <summary>
    /// Master simulation engine governing natural hazards, disaster damage propagation,
    /// demographic casualty conservation, emergency relief, reconstruction, and resilience learning.
    /// Operates with 0 managed heap allocations during steady-state ticks.
    /// </summary>
    public sealed class HazardEngine
    {
        private readonly Dictionary<HazardType, NaturalHazardDefinition> _hazardDefinitions = new(8);
        private readonly Dictionary<ushort, TerritoryHazardProfile> _territoryProfiles = new(16);
        private readonly List<ActiveDisasterEvent> _activeDisasters = new(16);
        private readonly List<DisasterReconstructionProject> _reconstructionProjects = new(16);

        public uint NextDisasterId { get; set; } = 1;
        public uint NextProjectId { get; set; } = 1;

        public IReadOnlyDictionary<HazardType, NaturalHazardDefinition> HazardDefinitions => _hazardDefinitions;
        public IReadOnlyDictionary<ushort, TerritoryHazardProfile> TerritoryProfiles => _territoryProfiles;
        public IReadOnlyList<ActiveDisasterEvent> ActiveDisasters => _activeDisasters;
        public IReadOnlyList<DisasterReconstructionProject> ReconstructionProjects => _reconstructionProjects;

        public HazardEngine()
        {
            var stdDefs = NaturalHazardDefinition.GetStandardDefinitions();
            foreach (var kvp in stdDefs)
            {
                _hazardDefinitions[kvp.Key] = kvp.Value;
            }
        }

        #region Profile & Project Registration

        public void RegisterTerritoryProfile(TerritoryHazardProfile profile)
        {
            if (profile == null) return;
            _territoryProfiles[profile.TerritoryId] = profile;
        }

        public TerritoryHazardProfile GetOrCreateTerritoryProfile(ushort territoryId)
        {
            if (_territoryProfiles.TryGetValue(territoryId, out var existing))
            {
                return existing;
            }

            var created = new TerritoryHazardProfile(territoryId);
            _territoryProfiles[territoryId] = created;
            return created;
        }

        public void AddDisaster(ActiveDisasterEvent disaster)
        {
            if (disaster != null && !_activeDisasters.Contains(disaster))
            {
                _activeDisasters.Add(disaster);
            }
        }

        public void AddReconstructionProject(DisasterReconstructionProject project)
        {
            if (project != null && !_reconstructionProjects.Contains(project))
            {
                _reconstructionProjects.Add(project);
            }
        }

        #endregion

        #region Disaster Triggering & Damage Propagation

        /// <summary>
        /// Explicitly triggers a natural disaster in a settlement with full causal damage propagation.
        /// Conserves physical population by decrementing cohorts directly, damages infrastructure,
        /// destroys market stock, injects medical emergencies, and records chronicle causal chains.
        /// </summary>
        public ActiveDisasterEvent TriggerDisaster(
            HazardType type,
            HazardMagnitudeTier magnitude,
            SettlementState settlement,
            MunicipalityState municipality,
            MarketState market,
            IList<FieldParcelState> parcels,
            HealthEngine health,
            CultureEngine culture,
            ScienceEngine science,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            if (settlement == null) return null;
            if (!_hazardDefinitions.TryGetValue(type, out var def)) return null;

            ushort territoryId = settlement.TerritoryId;
            var profile = GetOrCreateTerritoryProfile(territoryId);

            float effectiveVuln = profile.GetVulnerability(type);
            float magMultiplier = (float)(byte)magnitude;

            var disaster = new ActiveDisasterEvent(NextDisasterId++, type, magnitude, settlement.SettlementId, territoryId, currentDate);

            // 1. Demographic Casualty Conservation
            uint pop = settlement.TotalPopulation;
            float casualtyRate = Math.Clamp(def.BaseCasualtyRate * magMultiplier * effectiveVuln, 0.001f, 0.35f);
            uint fatalities = (uint)Math.Round(pop * casualtyRate);
            uint injuries = (uint)Math.Round(fatalities * 1.5f);

            disaster.TotalFatalitiesSustained = fatalities;
            disaster.TotalInjuriesSustained = injuries;
            disaster.DisplacedPopulation = fatalities * 3;

            if (fatalities > 0)
            {
                ApplyCasualtiesToCohorts(settlement, fatalities);
            }

            // 2. Secondary Health Sepsis/Epidemic Injection
            if (health != null && def.SecondaryDiseaseId > 0 && injuries > 0)
            {
                health.DeclareOutbreak(settlement.SettlementId, def.SecondaryDiseaseId, injuries);
            }

            // 3. Infrastructure Damage
            float infraDamage = Math.Clamp(def.InfrastructureDamageRate * (magMultiplier * 0.5f) * effectiveVuln, 0.05f, 0.85f);
            disaster.InfrastructureDamagePercentage = infraDamage;

            if (municipality != null)
            {
                for (int d = 0; d < municipality.Districts.Count; d++)
                {
                    var dist = municipality.Districts[d];
                    uint reduction = (uint)Math.Round(dist.HousingCapacity * infraDamage);
                    dist.HousingCapacity = Math.Max(50u, dist.HousingCapacity - reduction);
                }
                municipality.OverallSanitationIndex = Math.Max(0.10f, municipality.OverallSanitationIndex - (infraDamage * 0.40f));
            }

            // 4. Agricultural Harvest Damage
            float agriDamage = Math.Clamp(def.AgriculturalDamageRate * (magMultiplier * 0.5f) * effectiveVuln, 0.0f, 0.90f);
            disaster.AgriculturalDamagePercentage = agriDamage;

            // 5. Market Stock Destruction
            float stockDamage = Math.Clamp(def.MarketStockDestructionRate * (magMultiplier * 0.5f), 0.05f, 0.70f);
            disaster.MarketStockDamagePercentage = stockDamage;

            if (market != null)
            {
                if (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
                {
                    grainRec.CurrentStock = Math.Max(0f, grainRec.CurrentStock * (1.0f - stockDamage));
                    market.UpdateRecord(grainRec);
                }
            }

            // 6. Tourism & Cultural Impact
            if (culture != null)
            {
                if (culture.SettlementCulture.TryGetValue(settlement.SettlementId, out var sCulture))
                {
                    // Tourism reputation collapses after disaster
                    sCulture.TourismReputation = Math.Max(5.0f, sCulture.TourismReputation - (magMultiplier * 15f));

                    // Damage tourism attractions
                    var attractions = sCulture.Attractions;
                    for (int a = 0; a < attractions.Count; a++)
                    {
                        attractions[a].ApplyDamage(infraDamage);
                    }
                }

                // Record enduring historical disaster memory
                culture.RecordHistoricalMemory(
                    settlement.SettlementId,
                    InternationalEventType.NaturalDisasterDamageSustained,
                    0,
                    currentDate,
                    -0.60f * magMultiplier,
                    $"The Great {def.Name} of {currentDate} struck {settlement.Name}, destroying {infraDamage:P0} of infrastructure and claiming {fatalities} lives.");
            }

            // 7. Closed-Loop Science Research Problem Generation
            if (science != null && (byte)magnitude >= 2)
            {
                string dedupeKey = ResearchProblem.BuildDeduplicationKey(
                    ProblemCategory.InfrastructureConstraint,
                    ProblemDomain.Infrastructure | ProblemDomain.Materials,
                    settlement.SettlementId,
                    0,
                    0);

                if (!science.ProblemQueue.TryGetByDeduplicationKey(dedupeKey, out _))
                {
                    var probContext = new ProblemContext(
                        originSettlementId: settlement.SettlementId,
                        kingdomId: settlement.KingdomId,
                        territoryId: settlement.TerritoryId,
                        targetCommodityId: 0,
                        targetEntityId: settlement.SettlementId);

                    var probEvidence = new ProblemEvidence(
                        economicImpactDeben: infraDamage * 100f,
                        strategicRisk: 0.90f,
                        description: $"Structural vulnerability to {def.Name} exposed in {settlement.Name}.");

                    var probOwnership = new ProblemOwnership(
                        ProblemOwnershipScope.Settlement,
                        primaryEntityId: settlement.SettlementId,
                        secondaryEntityId: 0,
                        affectedPopulationEstimate: (int)settlement.TotalPopulation);

                    var problem = new ResearchProblem(
                        problemId: science.ProblemGeneration.NextProblemId++,
                        deduplicationKey: dedupeKey,
                        title: $"Disaster Resilience & Structural Defense: {def.Name}",
                        category: ProblemCategory.InfrastructureConstraint,
                        domains: ProblemDomain.Infrastructure | ProblemDomain.Materials,
                        context: probContext,
                        evidence: probEvidence,
                        ownership: probOwnership,
                        detectedDate: currentDate);

                    science.ProblemQueue.EnqueueOrUpdate(problem);
                }
            }

            // 8. Mobilize Civic Reconstruction Project
            var reconProject = new DisasterReconstructionProject(
                NextProjectId++,
                disaster.DisasterId,
                settlement.SettlementId,
                $"{settlement.Name} Disaster Reconstruction ({def.Name})",
                requiredLaborHours: 1200f * magMultiplier,
                requiredMaterialValueDeben: 80f * magMultiplier,
                requiredCommodity: CommodityType.LimestoneFlux);

            AddReconstructionProject(reconProject);

            // 9. Chronicle Event Record
            uint chronicleId = 0;
            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    0,
                    InternationalEventType.NaturalHazardErupted,
                    settlement.KingdomId,
                    0,
                    (ushort)settlement.SettlementId,
                    currentDate,
                    (byte)magnitude,
                    $"{def.Name} struck {settlement.Name} (Magnitude Tier {magnitude}). Fatalities: {fatalities}, Infrastructure Destroyed: {infraDamage:P0}.");
            }

            disaster.AssociatedChronicleRecordId = chronicleId;
            _activeDisasters.Add(disaster);

            return disaster;
        }

        #endregion

        #region Simulation Ticks

        /// <summary>
        /// Daily disaster progression and acute emergency relief stepping.
        /// Zero allocations in steady-state ticks.
        /// </summary>
        public void StepDaily(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MarketState> markets,
            SimulationChronicle chronicle)
        {
            for (int i = _activeDisasters.Count - 1; i >= 0; i--)
            {
                var disaster = _activeDisasters[i];
                disaster.StepDaily();

                if (disaster.CurrentPhase == DisasterResponsePhase.EmergencyReliefDistribution && markets != null)
                {
                    if (markets.TryGetValue(disaster.SettlementId, out var market))
                    {
                        if (market.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec) && grainRec.CurrentStock > 10f)
                        {
                            grainRec.CurrentStock -= 10f; // 10 kg emergency rations distributed per day
                            market.UpdateRecord(grainRec);
                        }
                    }
                }

                if (disaster.IsResolved)
                {
                    _activeDisasters.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Weekly geographic hazard evaluation and reconstruction progress.
        /// Zero allocations in steady-state ticks.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MunicipalityState> municipalities,
            Dictionary<uint, MarketState> markets,
            CultureEngine culture,
            IRandomStream random,
            SimulationChronicle chronicle)
        {
            // Advance active reconstruction projects
            for (int p = _reconstructionProjects.Count - 1; p >= 0; p--)
            {
                var project = _reconstructionProjects[p];
                if (project.IsCompleted) continue;

                // Civic labor and material contribution (100 hours per week)
                project.ContributeLaborAndMaterials(120f, 10f, out bool justFinished);

                if (justFinished)
                {
                    if (municipalities != null && municipalities.TryGetValue(project.SettlementId, out var muni))
                    {
                        // Restore municipal housing and sanitation
                        for (int d = 0; d < muni.Districts.Count; d++)
                        {
                            muni.Districts[d].HousingCapacity += 100u;
                        }
                        muni.OverallSanitationIndex = Math.Min(0.95f, muni.OverallSanitationIndex + 0.20f);
                    }

                    if (culture != null && culture.SettlementCulture.TryGetValue(project.SettlementId, out var sCulture))
                    {
                        // Rebuild attractions
                        var attractions = sCulture.Attractions;
                        for (int a = 0; a < attractions.Count; a++)
                        {
                            attractions[a].Repair(0.50f);
                        }
                        sCulture.TourismReputation = Math.Min(75f, sCulture.TourismReputation + 15f);
                    }

                    chronicle?.RecordEvent(0, InternationalEventType.DisasterReconstructionCompleted, 1, 1, (ushort)project.SettlementId, currentDate, 2,
                        $"Civic reconstruction completed in settlement #{project.SettlementId}. Infrastructure and sanitation restored.");

                    _reconstructionProjects.RemoveAt(p);
                }
            }
        }

        #endregion

        #region Internal Helpers

        private static void ApplyCasualtiesToCohorts(SettlementState settlement, uint totalCasualties)
        {
            if (settlement == null || settlement.Cohorts.Count == 0 || totalCasualties == 0) return;

            uint remainingToDeduct = totalCasualties;
            for (int i = 0; i < settlement.Cohorts.Count && remainingToDeduct > 0; i++)
            {
                var cohort = settlement.Cohorts[i];
                if (cohort.Headcount == 0) continue;

                uint deduction = Math.Min(cohort.Headcount, remainingToDeduct);
                cohort.Headcount -= deduction;
                remainingToDeduct -= deduction;
            }
        }

        public void ClearAll()
        {
            _activeDisasters.Clear();
            _reconstructionProjects.Clear();
            _territoryProfiles.Clear();
            NextDisasterId = 1;
            NextProjectId = 1;
        }

        #endregion
    }
}
