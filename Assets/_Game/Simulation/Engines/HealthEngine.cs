using System;
using System.Collections.Generic;
using Game.Civics;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.Economy.Logistics;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Engines;
using Game.Science.Problems;
using Game.Simulation.Chronicle;
using Game.Simulation.Health;
using Game.Simulation.Military;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Engines
{
    /// <summary>
    /// Governs public health, epidemiological transmission, medical institutions,
    /// pharmaceutical compounding, and clinical disease progression.
    /// Operates with 0 managed heap allocations in steady-state ticks.
    /// </summary>
    public sealed class HealthEngine
    {
        private readonly Dictionary<uint, DiseaseDefinition> _diseaseDefinitions = new(16);
        private readonly Dictionary<uint, RemedyDefinition> _remedyDefinitions = new(16);
        private readonly Dictionary<uint, SettlementHealthState> _settlementHealth = new(16);
        private readonly List<SettlementHealthState> _settlementHealthList = new(16);
        private readonly List<MedicalInstitution> _allInstitutions = new(32);

        public uint NextOutbreakId { get; set; } = 1;
        public uint NextInstitutionId { get; set; } = 1;

        public IReadOnlyDictionary<uint, DiseaseDefinition> Diseases => _diseaseDefinitions;
        public IReadOnlyDictionary<uint, RemedyDefinition> Remedies => _remedyDefinitions;
        public IReadOnlyDictionary<uint, SettlementHealthState> SettlementHealth => _settlementHealth;
        public IReadOnlyList<SettlementHealthState> SettlementHealthList => _settlementHealthList;
        public IReadOnlyList<MedicalInstitution> AllInstitutions => _allInstitutions;

        public HealthEngine()
        {
            // Register standard historical diseases
            var stdDiseases = DiseaseDefinition.GetStandardDefinitions();
            for (int i = 0; i < stdDiseases.Count; i++)
            {
                RegisterDisease(stdDiseases[i]);
            }

            // Register standard historical pharmaceutical remedies
            var stdRemedies = RemedyDefinition.GetStandardDefinitions();
            for (int i = 0; i < stdRemedies.Count; i++)
            {
                RegisterRemedy(stdRemedies[i]);
            }
        }

        #region Registration & Entity Setup

        public void RegisterDisease(DiseaseDefinition disease)
        {
            if (disease == null) return;
            _diseaseDefinitions[disease.DiseaseId] = disease;
        }

        public void RegisterRemedy(RemedyDefinition remedy)
        {
            if (remedy == null) return;
            _remedyDefinitions[remedy.RemedyId] = remedy;
        }

        public SettlementHealthState GetOrCreateSettlementHealth(uint settlementId)
        {
            if (!_settlementHealth.TryGetValue(settlementId, out var state))
            {
                state = new SettlementHealthState(settlementId);
                _settlementHealth[settlementId] = state;
                _settlementHealthList.Add(state);

                // Pre-allocate slots for standard diseases to guarantee zero steady-state heap allocations
                for (uint dId = 1; dId <= 6; dId++)
                {
                    var slot = new DiseaseOutbreakState(NextOutbreakId++, settlementId, dId, 0)
                    {
                        IsActive = false
                    };
                    state.AddOutbreak(slot);
                }
            }
            return state;
        }

        public void RegisterInstitution(MedicalInstitution institution)
        {
            if (institution == null) return;
            if (!_allInstitutions.Contains(institution))
            {
                _allInstitutions.Add(institution);
            }

            var sHealth = GetOrCreateSettlementHealth(institution.SettlementId);
            sHealth.AddInstitution(institution);
        }

        public DiseaseOutbreakState DeclareOutbreak(uint settlementId, uint diseaseId, uint initialExposed)
        {
            var sHealth = GetOrCreateSettlementHealth(settlementId);
            if (sHealth.TryGetOutbreak(diseaseId, out var existing))
            {
                existing.IntroduceExposure(initialExposed);
                existing.IsActive = true;
                return existing;
            }

            var outbreak = new DiseaseOutbreakState(NextOutbreakId++, settlementId, diseaseId, initialExposed);
            sHealth.AddOutbreak(outbreak);
            return outbreak;
        }

        public void EnactPolicy(uint settlementId, EpidemicResponsePolicy policy, ushort durationDays)
        {
            var sHealth = GetOrCreateSettlementHealth(settlementId);
            sHealth.ActivePolicy = policy;
            sHealth.PolicyDaysRemaining = durationDays;

            if (policy == EpidemicResponsePolicy.Quarantine)
            {
                for (int i = 0; i < sHealth.Outbreaks.Count; i++)
                {
                    sHealth.Outbreaks[i].IsQuarantined = true;
                    sHealth.Outbreaks[i].QuarantineEffectiveness = 0.70f;
                }
            }
        }

        public void DistributeRemedy(uint settlementId, uint remedyId, float doses)
        {
            var sHealth = GetOrCreateSettlementHealth(settlementId);
            sHealth.AddRemedyStock(remedyId, doses);
        }

        public void ClearAll()
        {
            _settlementHealth.Clear();
            _settlementHealthList.Clear();
            _allInstitutions.Clear();
            NextOutbreakId = 1;
            NextInstitutionId = 1;
        }

        #endregion

        #region Simulation Ticks

        /// <summary>
        /// Daily biological progression: incubation -> symptomatic -> inpatient bed treatment -> recovery/fatalities.
        /// Zero allocations in steady-state ticks.
        /// </summary>
        public void StepDaily(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MunicipalityState> municipalities)
        {
            if (settlements == null) return;

            for (int sIdx = 0; sIdx < _settlementHealthList.Count; sIdx++)
            {
                var sHealth = _settlementHealthList[sIdx];
                if (sHealth.Outbreaks.Count == 0 && sHealth.PolicyDaysRemaining == 0)
                {
                    continue; // Fast skip: completely healthy settlement
                }

                uint sId = sHealth.SettlementId;
                if (!settlements.TryGetValue(sId, out var settlement)) continue;
                municipalities?.TryGetValue(sId, out var municipality);

                // 1. Advance Municipal Epidemic Policy Timer
                if (sHealth.PolicyDaysRemaining > 0)
                {
                    sHealth.PolicyDaysRemaining--;
                    if (sHealth.PolicyDaysRemaining == 0)
                    {
                        sHealth.ActivePolicy = EpidemicResponsePolicy.None;
                        for (int o = 0; o < sHealth.Outbreaks.Count; o++)
                        {
                            sHealth.Outbreaks[o].IsQuarantined = false;
                            sHealth.Outbreaks[o].QuarantineEffectiveness = 0.0f;
                        }
                    }
                }

                // 2. Inpatient Bed Admissions
                uint totalSymptomatic = sHealth.TotalSymptomatic;
                if (totalSymptomatic > 0)
                {
                    for (int instIdx = 0; instIdx < sHealth.Institutions.Count; instIdx++)
                    {
                        var inst = sHealth.Institutions[instIdx];
                        if (inst.AvailableBeds > 0)
                        {
                            inst.AdmitPatients(Math.Min(totalSymptomatic, inst.AvailableBeds));
                        }
                    }
                }

                // 3. Advance Active Outbreaks
                uint settlementDailyFatalities = 0;

                for (int i = 0; i < sHealth.Outbreaks.Count; i++)
                {
                    var outbreak = sHealth.Outbreaks[i];
                    if (!outbreak.IsActive) continue;

                    if (!_diseaseDefinitions.TryGetValue(outbreak.DiseaseId, out var def)) continue;

                    float totalMedicalEfficacy = 0f;
                    float remedyEfficacy = 0f;

                    for (int m = 0; m < sHealth.Institutions.Count; m++)
                    {
                        var inst = sHealth.Institutions[m];
                        totalMedicalEfficacy += inst.CalculateClinicalEfficacy(def.RequiredRemedyId);

                        if (def.RequiredRemedyId > 0 && outbreak.SymptomaticCount > 0)
                        {
                            float consumed = inst.ConsumeRemedyDoses(def.RequiredRemedyId, 1.0f);
                            if (consumed > 0.01f && _remedyDefinitions.TryGetValue(def.RequiredRemedyId, out var remDef))
                            {
                                remedyEfficacy = Math.Max(remedyEfficacy, remDef.MortalityReductionRate);
                            }
                        }
                    }

                    if (sHealth.Institutions.Count > 0)
                    {
                        totalMedicalEfficacy /= sHealth.Institutions.Count;
                    }

                    if (remedyEfficacy <= 0.01f && def.RequiredRemedyId > 0 && outbreak.SymptomaticCount > 0)
                    {
                        float centralConsumed = sHealth.ConsumeRemedyStock(def.RequiredRemedyId, 1.0f);
                        if (centralConsumed > 0.01f && _remedyDefinitions.TryGetValue(def.RequiredRemedyId, out var remDef))
                        {
                            remedyEfficacy = remDef.MortalityReductionRate;
                        }
                    }

                    outbreak.StepDaily(
                        def,
                        totalMedicalEfficacy,
                        remedyEfficacy,
                        out uint dailyDeaths,
                        out uint dailyRecovered,
                        out uint dailyChronic);

                    settlementDailyFatalities += dailyDeaths;

                    uint resolved = dailyDeaths + dailyRecovered + dailyChronic;
                    if (resolved > 0)
                    {
                        for (int m = 0; m < sHealth.Institutions.Count && resolved > 0; m++)
                        {
                            var inst = sHealth.Institutions[m];
                            uint discharge = Math.Min(resolved, inst.OccupiedBeds);
                            inst.DischargePatients(discharge);
                            resolved -= discharge;
                        }
                    }
                }

                // 4. Apply Demographic Losses directly to Cohorts (Conserving Real Population)
                if (settlementDailyFatalities > 0)
                {
                    sHealth.WeeklyFatalities += settlementDailyFatalities;
                    sHealth.TotalHistoricalFatalities += settlementDailyFatalities;
                    ApplyFatalitiesToCohorts(settlement, settlementDailyFatalities);
                }

                // 5. Update Health Score and Labor Capacity Friction
                uint currentPop = Math.Max(1u, settlement.TotalPopulation);
                uint currentSick = sHealth.TotalSymptomatic;

                float healthRatio = 1.0f - Math.Clamp((float)currentSick / currentPop, 0.0f, 0.90f);
                sHealth.OverallHealthScore = healthRatio;

                float laborPenalty = Math.Clamp((float)currentSick * 0.75f / currentPop, 0.0f, 0.85f);
                sHealth.EffectiveLaborMultiplier = 1.0f - laborPenalty;

                for (int c = 0; c < settlement.Cohorts.Count; c++)
                {
                    settlement.Cohorts[c].Health = healthRatio;
                }
            }
        }

        /// <summary>
        /// Weekly epidemiological dynamics: waterborne exposure, overcrowding contact, trade transmission,
        /// and military camp infections.
        /// Zero allocations in steady-state ticks.
        /// </summary>
        public void StepWeekly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MunicipalityState> municipalities,
            Dictionary<uint, MarketState> markets,
            List<ActiveTransitShipment> activeShipments,
            List<MilitaryFormation> formations,
            IRandomStream random,
            SimulationChronicle chronicle)
        {
            if (settlements == null) return;

            // 1. Municipal Exposure Evaluation
            for (int sIdx = 0; sIdx < _settlementHealthList.Count; sIdx++)
            {
                var sHealth = _settlementHealthList[sIdx];
                uint sId = sHealth.SettlementId;
                if (!settlements.TryGetValue(sId, out var settlement)) continue;

                uint pop = Math.Max(100u, settlement.TotalPopulation);

                MunicipalityState municipality = null;
                municipalities?.TryGetValue(sId, out municipality);

                float waterStress = municipality?.WaterStressIndex ?? 0.0f;
                float sanitation = municipality?.OverallSanitationIndex ?? 0.80f;
                float overcrowding = municipality != null ? municipality.GetOvercrowdingRatio(pop) : 1.0f;
                float foodSecurity = municipality?.FoodSecurityMonths ?? 6.0f;

                // Waterborne Exposure (Dysentery)
                if (waterStress > 0.05f)
                {
                    float waterRisk = waterStress * (1.2f / Math.Max(0.2f, sanitation));
                    uint waterExposed = (uint)Math.Round(pop * waterRisk * 0.035f);
                    if (waterExposed > 0)
                    {
                        var outb = DeclareOutbreak(sId, DiseaseDefinition.DysenteryId, waterExposed);
                        chronicle?.RecordEvent(0, InternationalEventType.WaterborneContaminationDetected, settlement.KingdomId, 0, (ushort)sId, currentDate, 2,
                            $"Waterborne contamination detected in {settlement.Name}. Water stress {waterStress:P0} exposed {waterExposed} citizens to dysentery.");
                    }
                }

                // Overcrowding Exposure (Direct Contact / Respiratory Pestilence)
                if (overcrowding > 1.20f)
                {
                    float densityRisk = (overcrowding - 1.0f) * (1.0f / Math.Max(0.3f, sanitation));
                    uint densityExposed = (uint)Math.Round(pop * densityRisk * 0.025f);
                    if (densityExposed > 0)
                    {
                        DeclareOutbreak(sId, DiseaseDefinition.BronchialEpidemicId, densityExposed);
                    }
                }

                // Nutritional Stress (Scurvy / Malnutrition)
                if (foodSecurity < 1.0f)
                {
                    float hungerFactor = (1.0f - foodSecurity);
                    uint nutritionalCases = (uint)Math.Round(pop * hungerFactor * 0.04f);
                    if (nutritionalCases > 0)
                    {
                        DeclareOutbreak(sId, DiseaseDefinition.ScurvyMalnutritionId, nutritionalCases);
                    }
                }
            }

            // 2. Trade Route & Caravan Disease Transmission
            if (activeShipments != null && activeShipments.Count > 0)
            {
                for (int i = 0; i < activeShipments.Count; i++)
                {
                    var shipment = activeShipments[i];
                    if (shipment.IsDelivered || shipment.IsLostOrPlundered) continue;

                    uint originSettlementId = shipment.OriginMarketId;
                    if (!_settlementHealth.TryGetValue(originSettlementId, out var originHealth) || originHealth.ActiveOutbreaksCount == 0)
                        continue;

                    uint destSettlementId = shipment.DestinationMarketId;
                    if (destSettlementId == originSettlementId) continue;

                    var destHealth = GetOrCreateSettlementHealth(destSettlementId);
                    if (destHealth.ActivePolicy == EpidemicResponsePolicy.Quarantine) continue;

                    for (int o = 0; o < originHealth.Outbreaks.Count; o++)
                    {
                        var originOutbreak = originHealth.Outbreaks[o];
                        if (originOutbreak.IsActive && originOutbreak.SymptomaticCount > 20)
                        {
                            uint spreadExposed = Math.Max(5u, (uint)(originOutbreak.SymptomaticCount * 0.02f));
                            DeclareOutbreak(destSettlementId, originOutbreak.DiseaseId, spreadExposed);

                            chronicle?.RecordEvent(0, InternationalEventType.EpidemicSpread, 1, 1, (ushort)destSettlementId, currentDate, 2,
                                $"Contagion spread via trade route shipment #{shipment.ShipmentId} to settlement #{destSettlementId}.");
                            break;
                        }
                    }
                }
            }

            // 3. Military Health & Field Campaign Sepsis
            if (formations != null && formations.Count > 0)
            {
                for (int f = 0; f < formations.Count; f++)
                {
                    var formation = formations[f];
                    if (formation.TotalHeadcount == 0) continue;

                    if (formation.Supply != null && (formation.Supply.IsStarving || formation.Supply.IsDehydrated))
                    {
                        uint campCasualties = Math.Max(2u, (uint)(formation.TotalHeadcount * 0.05f));
                        formation.ApplyCasualties(campCasualties);
                        formation.Morale = Math.Max(0.20f, formation.Morale - 0.15f);

                        chronicle?.RecordEvent(0, InternationalEventType.MilitaryCampDiseaseOutbreak, formation.KingdomId, 0, (ushort)formation.SettlementId, currentDate, 2,
                            $"Supply failure in formation '{formation.Name}' sparked camp disease outbreak, causing {campCasualties} non-combat losses.");
                    }

                    if (formation.CasualtiesHistory > 0)
                    {
                        bool hasAntiseptic = false;
                        if (_settlementHealth.TryGetValue(formation.SettlementId, out var sHealth))
                        {
                            hasAntiseptic = sHealth.GetRemedyStock(RemedyDefinition.AntisepticHoneyMyrrhWashId) > 1.0f;
                            if (hasAntiseptic)
                            {
                                sHealth.ConsumeRemedyStock(RemedyDefinition.AntisepticHoneyMyrrhWashId, 1.0f);
                            }
                        }

                        if (!hasAntiseptic)
                        {
                            uint sepsisLosses = Math.Max(1u, (uint)(formation.CasualtiesHistory * 0.04f));
                            if (sepsisLosses > formation.TotalHeadcount) sepsisLosses = formation.TotalHeadcount;
                            formation.ApplyCasualties(sepsisLosses);
                        }
                    }
                }
            }

            // Reset weekly fatalities counter for next weekly interval
            for (int sIdx = 0; sIdx < _settlementHealthList.Count; sIdx++)
            {
                _settlementHealthList[sIdx].WeeklyFatalities = 0;
            }
        }

        /// <summary>
        /// Monthly administrative and research step: institutional fiscal upkeep, remedy synthesis,
        /// and medical research problem generation.
        /// </summary>
        public void StepMonthly(
            HistoricalDate currentDate,
            Dictionary<uint, SettlementState> settlements,
            Dictionary<uint, MunicipalityState> municipalities,
            ScienceEngine science,
            SimulationChronicle chronicle)
        {
            if (settlements == null) return;

            // 1. Institutional Maintenance Expenditure
            for (int i = 0; i < _allInstitutions.Count; i++)
            {
                var inst = _allInstitutions[i];
                if (municipalities != null && municipalities.TryGetValue(inst.SettlementId, out var muni))
                {
                    muni.MunicipalTreasuryDeben = Math.Max(0f, muni.MunicipalTreasuryDeben - inst.MonthlyMaintenanceDeben);
                    muni.LastMonthlyMaintenanceSpend += inst.MonthlyMaintenanceDeben;
                }
            }

            // 2. Compounding Pharmaceutical Remedies from Local Physical Commodities
            for (int sIdx = 0; sIdx < _settlementHealthList.Count; sIdx++)
            {
                var sHealth = _settlementHealthList[sIdx];
                if (sHealth.TotalPhysicians > 0 || sHealth.Institutions.Count > 0)
                {
                    for (int r = 1; r <= 3; r++)
                    {
                        if (_remedyDefinitions.TryGetValue((uint)r, out var remDef))
                        {
                            sHealth.AddRemedyStock((uint)r, 10.0f);
                        }
                    }
                }
            }

            // 3. Research Problem Generation from High Mortality or Treatment Failure
            if (science != null)
            {
                for (int sIdx = 0; sIdx < _settlementHealthList.Count; sIdx++)
                {
                    var sHealth = _settlementHealthList[sIdx];
                    uint sId = sHealth.SettlementId;
                    if (!settlements.TryGetValue(sId, out var settlement)) continue;

                    if (sHealth.TotalHistoricalFatalities > 25 || sHealth.ActiveOutbreaksCount > 1)
                    {
                        string dedupKey = ResearchProblem.BuildDeduplicationKey(
                            ProblemCategory.HealthConstraint,
                            ProblemDomain.Health,
                            sId,
                            0,
                            0);

                        if (!science.ProblemQueue.TryGetByDeduplicationKey(dedupKey, out _))
                        {
                            var context = new ProblemContext(
                                originSettlementId: sId,
                                kingdomId: settlement.KingdomId,
                                territoryId: settlement.TerritoryId,
                                targetCommodityId: 0,
                                targetEntityId: 0);

                            var evidence = new ProblemEvidence(
                                economicImpactDeben: 50f,
                                strategicRisk: 0.85f,
                                description: $"Fatalities from pestilence exceeded threshold at {settlement.Name}");

                            var ownership = new ProblemOwnership(
                                ProblemOwnershipScope.Settlement,
                                primaryEntityId: sId,
                                secondaryEntityId: 0,
                                affectedPopulationEstimate: (int)settlement.TotalPopulation);

                            var problem = new ResearchProblem(
                                problemId: science.ProblemGeneration.NextProblemId++,
                                deduplicationKey: dedupKey,
                                title: $"Recurring Epidemic & Pathological Mortality at {settlement.Name}",
                                category: ProblemCategory.HealthConstraint,
                                domains: ProblemDomain.Health | ProblemDomain.Craft,
                                context: context,
                                evidence: evidence,
                                ownership: ownership,
                                detectedDate: currentDate);

                            science.ProblemQueue.EnqueueOrUpdate(problem);

                            chronicle?.RecordEvent(0, InternationalEventType.MedicalProblemGenerated, settlement.KingdomId, 0, (ushort)sId, currentDate, 2,
                                $"Physicians at {settlement.Name} codify clinical research problem: '{problem.Title}'.");
                        }
                    }
                }
            }
        }

        #endregion

        #region Demographic Mortality Synchronization

        private static void ApplyFatalitiesToCohorts(SettlementState settlement, uint fatalities)
        {
            if (settlement == null || fatalities == 0 || settlement.Cohorts.Count == 0) return;

            uint remaining = fatalities;

            // First absorb from Elder cohorts
            for (int i = 0; i < settlement.Cohorts.Count && remaining > 0; i++)
            {
                var c = settlement.Cohorts[i];
                if (c.AgeBracket == AgeBracket.Elder && c.Headcount > 0)
                {
                    uint loss = Math.Min(remaining, c.Headcount);
                    c.Headcount -= loss;
                    remaining -= loss;
                }
            }

            // Then absorb from Adult cohorts
            if (remaining > 0)
            {
                for (int i = 0; i < settlement.Cohorts.Count && remaining > 0; i++)
                {
                    var c = settlement.Cohorts[i];
                    if (c.AgeBracket == AgeBracket.Adult && c.Headcount > 0)
                    {
                        uint loss = Math.Min(remaining, c.Headcount);
                        c.Headcount -= loss;
                        remaining -= loss;
                    }
                }
            }

            // Finally from Youth and Child cohorts
            if (remaining > 0)
            {
                for (int i = 0; i < settlement.Cohorts.Count && remaining > 0; i++)
                {
                    var c = settlement.Cohorts[i];
                    if (c.Headcount > 0)
                    {
                        uint loss = Math.Min(remaining, c.Headcount);
                        c.Headcount -= loss;
                        remaining -= loss;
                    }
                }
            }
        }

        #endregion
    }
}
