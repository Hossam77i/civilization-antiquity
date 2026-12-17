using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Chronicle;
using Game.Time;

namespace Game.Science.Problems
{
    /// <summary>
    /// Autonomous problem generation engine that monitors simulation telemetry across
    /// markets, workshops, agriculture, military formations, and logistics.
    /// Spawns, updates, escalates, and resolves ResearchProblem entities based on data-driven triggers.
    /// Strictly non-teleological; does not require pre-scripted tech trees or abstract points.
    /// </summary>
    public sealed class ProblemGenerationEngine
    {
        public uint NextProblemId { get; set; } = 1;

        public ResourceScarcityTriggerDefinition ScarcityConfig { get; set; } = new();
        public ResourceSurplusTriggerDefinition SurplusConfig { get; set; } = new();
        public ProductionBottleneckTriggerDefinition BottleneckConfig { get; set; } = new();
        public MilitaryShortfallTriggerDefinition MilitaryConfig { get; set; } = new();
        public AgriculturalStressTriggerDefinition AgricultureConfig { get; set; } = new();
        public InfrastructureBottleneckTriggerDefinition InfrastructureConfig { get; set; } = new();

        public int MaxActiveProblemsPerSettlement { get; set; } = 4;
        public int MaxActiveProblemsPerKingdom { get; set; } = 12;

        public ProblemGenerationEngine(uint initialProblemId = 1)
        {
            NextProblemId = initialProblemId;
        }

        private static byte MapChronicleSeverity(ProblemSeverityTier tier)
        {
            return (byte)Math.Clamp((int)tier + 1, 1, 4);
        }

        #region 1. Market Telemetry Evaluation (Resource Scarcity & Surplus)

        /// <summary>
        /// Evaluates local market price and inventory telemetry, detecting resource scarcities or gluts.
        /// Zero allocations when no new problem is generated.
        /// </summary>
        public void EvaluateMarketConditions(
            MarketState market,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            uint parentRecordId = 0)
        {
            if (market == null || queue == null) return;

            var commodities = market.RegisteredCommodities;
            for (int i = 0; i < commodities.Count; i++)
            {
                var commodity = commodities[i];
                if (!market.TryGetRecord(commodity, out var record)) continue;

                // A. Check for Resource Scarcity
                bool isScarcityTriggered = CheckScarcityTrigger(record, out float stockDeficitRatio, out float priceSpikeRatio);
                if (isScarcityTriggered)
                {
                    HandleResourceScarcity(market, record, stockDeficitRatio, priceSpikeRatio, queue, currentDate, chronicle, parentRecordId);
                    continue;
                }

                // B. Check for Resource Surplus / Opportunity
                bool isSurplusTriggered = CheckSurplusTrigger(record, out float surplusRatio, out float priceDropRatio);
                if (isSurplusTriggered)
                {
                    HandleResourceSurplus(market, record, surplusRatio, priceDropRatio, queue, currentDate, chronicle, parentRecordId);
                    continue;
                }

                // C. Natural Recovery Check
                HandleMarketRecovery(market, record, queue, currentDate, chronicle);
            }
        }

        private bool CheckScarcityTrigger(in CommodityMarketRecord record, out float stockDeficitRatio, out float priceSpikeRatio)
        {
            stockDeficitRatio = 0f;
            priceSpikeRatio = 0f;

            if (record.DailyDemand <= 0.001f) return false;

            float stockToDemand = record.CurrentStock / record.DailyDemand;
            float priceMultiplier = record.BaselinePrice > 0.001f ? (record.LastSpotPrice / record.BaselinePrice) : 1.0f;

            if (stockToDemand < ScarcityConfig.ScarcityRatioThreshold && priceMultiplier >= ScarcityConfig.PriceSpikeMultiplierThreshold)
            {
                stockDeficitRatio = 1.0f - Math.Clamp(stockToDemand, 0f, 1f);
                priceSpikeRatio = priceMultiplier;
                return true;
            }

            return false;
        }

        private bool CheckSurplusTrigger(in CommodityMarketRecord record, out float surplusRatio, out float priceDropRatio)
        {
            surplusRatio = 0f;
            priceDropRatio = 0f;

            if (record.DailyDemand <= 0.001f) return false;

            float stockToDemand = record.CurrentStock / record.DailyDemand;
            float priceMultiplier = record.BaselinePrice > 0.001f ? (record.LastSpotPrice / record.BaselinePrice) : 1.0f;

            if (stockToDemand >= SurplusConfig.SurplusRatioThreshold && priceMultiplier <= SurplusConfig.PriceDepressionMultiplierThreshold)
            {
                surplusRatio = stockToDemand;
                priceDropRatio = priceMultiplier;
                return true;
            }

            return false;
        }

        private void HandleResourceScarcity(
            MarketState market,
            in CommodityMarketRecord record,
            float deficitRatio,
            float priceSpikeRatio,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle,
            uint parentRecordId)
        {
            uint commodityId = (uint)record.Commodity;
            var keyStruct = new ProblemDeduplicationKey(
                ProblemCategory.ResourceScarcity,
                ScarcityConfig.DefaultDomains,
                market.SettlementId,
                commodityId,
                0);

            if (queue.TryGetByDeduplicationKey(in keyStruct, out var existing))
            {
                existing.UpdateMarketMetrics(record.CurrentStock, record.DailyDemand, record.LastSpotPrice, priceSpikeRatio, currentDate, parentRecordId);
                queue.Sort();

                if (chronicle != null && existing.Lifecycle == ProblemLifecycleState.Escalating)
                {
                    chronicle.RecordEvent(
                        parentRecordId,
                        InternationalEventType.ResearchProblemEscalated,
                        0,
                        market.SettlementId,
                        market.TerritoryId,
                        currentDate,
                        MapChronicleSeverity(existing.SeverityTier),
                        $"Scarcity of {record.Commodity} at {market.Name} escalated to {existing.SeverityTier}.");
                }
                return;
            }

            if (queue.Count >= MaxActiveProblemsPerKingdom) return;

            float economicImpact = (record.LastSpotPrice - record.BaselinePrice) * record.DailyDemand * 7f;
            var evidence = new ProblemEvidence(
                observedStock: record.CurrentStock,
                observedDemand: record.DailyDemand,
                observedPrice: record.LastSpotPrice,
                baselinePrice: record.BaselinePrice,
                observedYield: 0f,
                expectedYield: 0f,
                observedFailureRate: deficitRatio,
                observedCapacity: 0f,
                observedShortfall: MathF.Max(0f, record.DailyDemand - record.CurrentStock),
                durationDays: 7,
                affectedPopulation: 250,
                economicImpactDeben: MathF.Max(economicImpact, ScarcityConfig.MinimumEconomicImpactDeben),
                strategicRisk: 0.35f,
                customMetric: priceSpikeRatio,
                description: $"Acute shortage of {record.Commodity} at {market.Name}; price at {record.LastSpotPrice:F1} Deben.");

            var context = new ProblemContext(
                originSettlementId: market.SettlementId,
                kingdomId: 0,
                territoryId: market.TerritoryId,
                targetCommodityId: commodityId,
                targetEntityId: 0,
                desiredProperties: default,
                maxTolerableCostDeben: record.BaselinePrice * 1.25f,
                minTolerableQuality: 0.50f);

            var ownership = new ProblemOwnership(
                ProblemOwnershipScope.Settlement,
                market.SettlementId,
                0,
                250);

            var problem = new ResearchProblem(
                problemId: NextProblemId++,
                deduplicationKey: keyStruct.ToString(),
                title: $"Scarcity of {record.Commodity} ({market.Name})",
                category: ProblemCategory.ResourceScarcity,
                domains: ScarcityConfig.DefaultDomains,
                context: context,
                evidence: evidence,
                ownership: ownership,
                detectedDate: currentDate,
                parentRecordId: parentRecordId);

            queue.EnqueueOrUpdate(problem);

            if (chronicle != null)
            {
                var rec = chronicle.RecordEvent(
                    parentRecordId,
                    InternationalEventType.ResearchProblemDetected,
                    0,
                    market.SettlementId,
                    market.TerritoryId,
                    currentDate,
                    MapChronicleSeverity(problem.SeverityTier),
                    $"New research problem detected: Scarcity of {record.Commodity} at {market.Name}.");
                problem.ChronicleRecordId = rec.RecordId;
            }
        }

        private void HandleResourceSurplus(
            MarketState market,
            in CommodityMarketRecord record,
            float surplusRatio,
            float priceDropRatio,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle,
            uint parentRecordId)
        {
            uint commodityId = (uint)record.Commodity;
            var keyStruct = new ProblemDeduplicationKey(
                ProblemCategory.ResourceSurplus,
                SurplusConfig.DefaultDomains,
                market.SettlementId,
                commodityId,
                0);

            if (queue.TryGetByDeduplicationKey(in keyStruct, out var existing))
            {
                existing.UpdateMarketMetrics(record.CurrentStock, record.DailyDemand, record.LastSpotPrice, priceDropRatio, currentDate, parentRecordId);
                queue.Sort();
                return;
            }

            if (queue.Count >= MaxActiveProblemsPerKingdom) return;

            var evidence = new ProblemEvidence(
                observedStock: record.CurrentStock,
                observedDemand: record.DailyDemand,
                observedPrice: record.LastSpotPrice,
                baselinePrice: record.BaselinePrice,
                observedYield: 0f,
                expectedYield: 0f,
                observedFailureRate: 0f,
                observedCapacity: record.CurrentStock,
                observedShortfall: 0f,
                durationDays: 14,
                affectedPopulation: 100,
                economicImpactDeben: record.CurrentStock * 0.1f,
                strategicRisk: 0.10f,
                customMetric: surplusRatio,
                description: $"Strategic surplus of {record.Commodity} at {market.Name}; abundance invites new applications.");

            var context = new ProblemContext(
                originSettlementId: market.SettlementId,
                kingdomId: 0,
                territoryId: market.TerritoryId,
                targetCommodityId: commodityId,
                targetEntityId: 0,
                desiredProperties: default,
                maxTolerableCostDeben: record.BaselinePrice,
                minTolerableQuality: 0.40f);

            var ownership = new ProblemOwnership(
                ProblemOwnershipScope.Settlement,
                market.SettlementId,
                0,
                100);

            var problem = new ResearchProblem(
                problemId: NextProblemId++,
                deduplicationKey: keyStruct.ToString(),
                title: $"Surplus Opportunity: {record.Commodity} ({market.Name})",
                category: ProblemCategory.ResourceSurplus,
                domains: SurplusConfig.DefaultDomains,
                context: context,
                evidence: evidence,
                ownership: ownership,
                detectedDate: currentDate,
                parentRecordId: parentRecordId);

            queue.EnqueueOrUpdate(problem);

            if (chronicle != null)
            {
                var rec = chronicle.RecordEvent(
                    parentRecordId,
                    InternationalEventType.ResearchProblemDetected,
                    0,
                    market.SettlementId,
                    market.TerritoryId,
                    currentDate,
                    MapChronicleSeverity(problem.SeverityTier),
                    $"Strategic surplus of {record.Commodity} at {market.Name} opened new opportunity.");
                problem.ChronicleRecordId = rec.RecordId;
            }
        }

        private void HandleMarketRecovery(
            MarketState market,
            in CommodityMarketRecord record,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle)
        {
            uint commodityId = (uint)record.Commodity;
            var keyStruct = new ProblemDeduplicationKey(
                ProblemCategory.ResourceScarcity,
                ScarcityConfig.DefaultDomains,
                market.SettlementId,
                commodityId,
                0);

            if (queue.TryGetByDeduplicationKey(in keyStruct, out var existing) && existing.IsActive)
            {
                float stockToDemand = record.DailyDemand > 0f ? (record.CurrentStock / record.DailyDemand) : 1f;
                if (stockToDemand >= 0.85f && record.LastSpotPrice <= record.BaselinePrice * 1.15f)
                {
                    existing.Resolve(
                        ProblemResolutionType.TradeImport,
                        0,
                        currentDate,
                        $"Market supply of {record.Commodity} normalized through trade deliveries.");

                    if (chronicle != null)
                    {
                        chronicle.RecordEvent(
                            existing.ParentRecordId,
                            InternationalEventType.ResearchProblemResolved,
                            0,
                            market.SettlementId,
                            market.TerritoryId,
                            currentDate,
                            1,
                            $"Scarcity of {record.Commodity} at {market.Name} resolved via market equilibrium.");
                    }
                }
            }
        }

        #endregion

        #region 2. Workshop Telemetry Evaluation (Production Bottlenecks)

        public void EvaluateCraftConditions(
            IReadOnlyList<CraftTelemetry> telemetries,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            uint parentRecordId = 0)
        {
            if (telemetries == null || queue == null) return;

            for (int i = 0; i < telemetries.Count; i++)
            {
                var tel = telemetries[i];
                if (tel.DemandUnits <= 0.001f) continue;

                float capacityDeficit = (tel.DemandUnits - tel.CapacityUnits) / tel.DemandUnits;
                bool isDeficitHigh = capacityDeficit >= BottleneckConfig.CapacityDeficitRatioThreshold;
                bool isDefectHigh = tel.DefectRate >= BottleneckConfig.MaxDefectRateThreshold;

                if (!isDeficitHigh && !isDefectHigh) continue;

                string key = ResearchProblem.BuildDeduplicationKey(
                    ProblemCategory.ProductionBottleneck,
                    BottleneckConfig.DefaultDomains,
                    tel.SettlementId,
                    tel.PrimaryOutputCommodityId,
                    tel.WorkshopId);

                var evidence = new ProblemEvidence(
                    observedStock: tel.CapacityUnits,
                    observedDemand: tel.DemandUnits,
                    observedPrice: tel.UnitOperatingCostDeben,
                    baselinePrice: tel.UnitOperatingCostDeben * 0.75f,
                    observedYield: tel.CapacityUnits * (1f - tel.DefectRate),
                    expectedYield: tel.DemandUnits,
                    observedFailureRate: tel.DefectRate,
                    observedCapacity: tel.CapacityUnits,
                    observedShortfall: MathF.Max(0f, tel.DemandUnits - tel.CapacityUnits),
                    durationDays: 14,
                    affectedPopulation: 120,
                    economicImpactDeben: MathF.Max(tel.UnitOperatingCostDeben * 10f, BottleneckConfig.MinimumEconomicImpactDeben),
                    strategicRisk: 0.40f,
                    customMetric: tel.ToolWearRate,
                    description: $"Workshop {tel.WorkshopId} production bottleneck (Capacity Deficit: {capacityDeficit:P0}, Defect Rate: {tel.DefectRate:P0}).");

                if (queue.TryGetByDeduplicationKey(key, out var existing))
                {
                    existing.UpdateEvidence(evidence, currentDate, parentRecordId);
                    queue.Sort();
                }
                else
                {
                    if (queue.Count >= MaxActiveProblemsPerKingdom) return;

                    var context = new ProblemContext(
                        originSettlementId: tel.SettlementId,
                        kingdomId: tel.KingdomId,
                        territoryId: 0,
                        targetCommodityId: tel.PrimaryOutputCommodityId,
                        targetEntityId: tel.WorkshopId,
                        desiredProperties: default,
                        maxTolerableCostDeben: tel.UnitOperatingCostDeben * 1.20f,
                        minTolerableQuality: 0.60f);

                    var ownership = new ProblemOwnership(
                        ProblemOwnershipScope.Workshop,
                        tel.WorkshopId,
                        tel.SettlementId,
                        120);

                    var problem = new ResearchProblem(
                        problemId: NextProblemId++,
                        deduplicationKey: key,
                        title: $"Production Bottleneck at Workshop {tel.WorkshopId}",
                        category: ProblemCategory.ProductionBottleneck,
                        domains: BottleneckConfig.DefaultDomains,
                        context: context,
                        evidence: evidence,
                        ownership: ownership,
                        detectedDate: currentDate,
                        parentRecordId: parentRecordId);

                    queue.EnqueueOrUpdate(problem);

                    if (chronicle != null)
                    {
                        var rec = chronicle.RecordEvent(
                            parentRecordId,
                            InternationalEventType.ResearchProblemDetected,
                            tel.KingdomId,
                            tel.SettlementId,
                            0,
                            currentDate,
                            MapChronicleSeverity(problem.SeverityTier),
                            $"Production bottleneck observed in craft {tel.CraftId} at workshop {tel.WorkshopId}.");
                        problem.ChronicleRecordId = rec.RecordId;
                    }
                }
            }
        }

        #endregion

        #region 3. Military Telemetry Evaluation (Equipment Shortfalls & Breakage)

        public void EvaluateMilitaryConditions(
            IReadOnlyList<MilitaryTelemetry> telemetries,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            uint parentRecordId = 0)
        {
            if (telemetries == null || queue == null) return;

            for (int i = 0; i < telemetries.Count; i++)
            {
                var tel = telemetries[i];
                if (tel.RequiredEquipmentUnits <= 0.001f) continue;

                float deficitRatio = (tel.RequiredEquipmentUnits - tel.AvailableEquipmentUnits) / tel.RequiredEquipmentUnits;
                bool isDeficitHigh = deficitRatio >= MilitaryConfig.EquipmentDeficitRatioThreshold;
                bool isBreakageHigh = tel.WeaponBreakageRate >= MilitaryConfig.WeaponBreakageRateThreshold;

                if (!isDeficitHigh && !isBreakageHigh) continue;

                string key = ResearchProblem.BuildDeduplicationKey(
                    ProblemCategory.MilitaryRequirement,
                    MilitaryConfig.DefaultDomains,
                    tel.SettlementId,
                    tel.RequiredWeaponCommodityId,
                    tel.FormationId);

                var evidence = new ProblemEvidence(
                    observedStock: tel.AvailableEquipmentUnits,
                    observedDemand: tel.RequiredEquipmentUnits,
                    observedPrice: 0f,
                    baselinePrice: 0f,
                    observedYield: 0f,
                    expectedYield: 0f,
                    observedFailureRate: tel.WeaponBreakageRate,
                    observedCapacity: tel.AvailableEquipmentUnits,
                    observedShortfall: MathF.Max(0f, tel.RequiredEquipmentUnits - tel.AvailableEquipmentUnits),
                    durationDays: 7,
                    affectedPopulation: 300,
                    economicImpactDeben: MathF.Max(tel.RequiredEquipmentUnits * 2f, MilitaryConfig.MinimumEconomicImpactDeben),
                    strategicRisk: 0.70f,
                    customMetric: tel.ArmorPenetrationDeficit,
                    description: $"Military formation {tel.FormationId} equipment crisis (Shortfall: {deficitRatio:P0}, Breakage: {tel.WeaponBreakageRate:P0}).");

                if (queue.TryGetByDeduplicationKey(key, out var existing))
                {
                    existing.UpdateEvidence(evidence, currentDate, parentRecordId);
                    queue.Sort();
                }
                else
                {
                    if (queue.Count >= MaxActiveProblemsPerKingdom) return;

                    var context = new ProblemContext(
                        originSettlementId: tel.SettlementId,
                        kingdomId: tel.KingdomId,
                        territoryId: 0,
                        targetCommodityId: tel.RequiredWeaponCommodityId,
                        targetEntityId: tel.FormationId,
                        desiredProperties: default,
                        maxTolerableCostDeben: 50f,
                        minTolerableQuality: 0.65f);

                    var ownership = new ProblemOwnership(
                        ProblemOwnershipScope.Kingdom,
                        tel.FormationId,
                        tel.SettlementId,
                        300);

                    var problem = new ResearchProblem(
                        problemId: NextProblemId++,
                        deduplicationKey: key,
                        title: $"Military Equipment Shortfall (Formation {tel.FormationId})",
                        category: ProblemCategory.MilitaryRequirement,
                        domains: MilitaryConfig.DefaultDomains,
                        context: context,
                        evidence: evidence,
                        ownership: ownership,
                        detectedDate: currentDate,
                        parentRecordId: parentRecordId);

                    queue.EnqueueOrUpdate(problem);

                    if (chronicle != null)
                    {
                        var rec = chronicle.RecordEvent(
                            parentRecordId,
                            InternationalEventType.ResearchProblemDetected,
                            tel.KingdomId,
                            tel.SettlementId,
                            0,
                            currentDate,
                            MapChronicleSeverity(problem.SeverityTier),
                            $"Military formation {tel.FormationId} reported severe armaments deficit.");
                        problem.ChronicleRecordId = rec.RecordId;
                    }
                }
            }
        }

        #endregion

        #region 4. Agricultural Telemetry Evaluation (Crop Stress & Salinity)

        public void EvaluateAgriculturalConditions(
            IReadOnlyList<AgriculturalTelemetry> telemetries,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            uint parentRecordId = 0)
        {
            if (telemetries == null || queue == null) return;

            for (int i = 0; i < telemetries.Count; i++)
            {
                var tel = telemetries[i];
                if (tel.ExpectedYieldUnits <= 0.001f) continue;

                float yieldDeficit = (tel.ExpectedYieldUnits - tel.ActualYieldUnits) / tel.ExpectedYieldUnits;
                bool isDeficitHigh = yieldDeficit >= AgricultureConfig.YieldDeficitRatioThreshold;
                bool isEnvironmentalHigh = tel.SoilSalinityRatio >= AgricultureConfig.EnvironmentalLossRatioThreshold ||
                                           tel.DroughtLossRatio >= AgricultureConfig.EnvironmentalLossRatioThreshold;

                if (!isDeficitHigh && !isEnvironmentalHigh) continue;

                string key = ResearchProblem.BuildDeduplicationKey(
                    ProblemCategory.AgriculturalConstraint,
                    AgricultureConfig.DefaultDomains,
                    tel.SettlementId,
                    tel.CropCommodityId,
                    0);

                var evidence = new ProblemEvidence(
                    observedStock: tel.ActualYieldUnits,
                    observedDemand: tel.ExpectedYieldUnits,
                    observedPrice: 0f,
                    baselinePrice: 0f,
                    observedYield: tel.ActualYieldUnits,
                    expectedYield: tel.ExpectedYieldUnits,
                    observedFailureRate: yieldDeficit,
                    observedCapacity: tel.ExpectedYieldUnits,
                    observedShortfall: MathF.Max(0f, tel.ExpectedYieldUnits - tel.ActualYieldUnits),
                    durationDays: 30,
                    affectedPopulation: 600,
                    economicImpactDeben: MathF.Max(yieldDeficit * 100f, AgricultureConfig.MinimumEconomicImpactDeben),
                    strategicRisk: 0.60f,
                    customMetric: tel.SoilSalinityRatio,
                    description: $"Agricultural stress at settlement {tel.SettlementId} (Yield Deficit: {yieldDeficit:P0}, Soil Salinity: {tel.SoilSalinityRatio:P0}).");

                if (queue.TryGetByDeduplicationKey(key, out var existing))
                {
                    existing.UpdateEvidence(evidence, currentDate, parentRecordId);
                    queue.Sort();
                }
                else
                {
                    if (queue.Count >= MaxActiveProblemsPerKingdom) return;

                    var context = new ProblemContext(
                        originSettlementId: tel.SettlementId,
                        kingdomId: tel.KingdomId,
                        territoryId: 0,
                        targetCommodityId: tel.CropCommodityId,
                        targetEntityId: 0,
                        desiredProperties: default,
                        maxTolerableCostDeben: 20f,
                        minTolerableQuality: 0.50f);

                    var ownership = new ProblemOwnership(
                        ProblemOwnershipScope.Territory,
                        tel.SettlementId,
                        0,
                        600);

                    var problem = new ResearchProblem(
                        problemId: NextProblemId++,
                        deduplicationKey: key,
                        title: $"Agricultural Harvest Failure at Settlement {tel.SettlementId}",
                        category: ProblemCategory.AgriculturalConstraint,
                        domains: AgricultureConfig.DefaultDomains,
                        context: context,
                        evidence: evidence,
                        ownership: ownership,
                        detectedDate: currentDate,
                        parentRecordId: parentRecordId);

                    queue.EnqueueOrUpdate(problem);

                    if (chronicle != null)
                    {
                        var rec = chronicle.RecordEvent(
                            parentRecordId,
                            InternationalEventType.ResearchProblemDetected,
                            tel.KingdomId,
                            tel.SettlementId,
                            0,
                            currentDate,
                            MapChronicleSeverity(problem.SeverityTier),
                            $"Agricultural yield deficit and soil stress detected at settlement {tel.SettlementId}.");
                        problem.ChronicleRecordId = rec.RecordId;
                    }
                }
            }
        }

        #endregion

        #region 5. Infrastructure Telemetry Evaluation (Congestion & Transit Losses)

        public void EvaluateInfrastructureConditions(
            IReadOnlyList<InfrastructureTelemetry> telemetries,
            ProblemQueue queue,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null,
            uint parentRecordId = 0)
        {
            if (telemetries == null || queue == null) return;

            for (int i = 0; i < telemetries.Count; i++)
            {
                var tel = telemetries[i];
                if (tel.TransportCapacityUnits <= 0.001f) continue;

                float congestion = tel.ActiveVolumeUnits / tel.TransportCapacityUnits;
                bool isCongestionHigh = congestion >= InfrastructureConfig.CongestionRatioThreshold;
                bool isDelayHigh = tel.AverageDelayDays >= InfrastructureConfig.DelayDaysThreshold;

                if (!isCongestionHigh && !isDelayHigh) continue;

                string key = ResearchProblem.BuildDeduplicationKey(
                    ProblemCategory.InfrastructureConstraint,
                    InfrastructureConfig.DefaultDomains,
                    tel.SettlementId,
                    0,
                    tel.CorridorId);

                var evidence = new ProblemEvidence(
                    observedStock: tel.TransportCapacityUnits,
                    observedDemand: tel.ActiveVolumeUnits,
                    observedPrice: 0f,
                    baselinePrice: 0f,
                    observedYield: 0f,
                    expectedYield: 0f,
                    observedFailureRate: tel.LossRate,
                    observedCapacity: tel.TransportCapacityUnits,
                    observedShortfall: MathF.Max(0f, tel.ActiveVolumeUnits - tel.TransportCapacityUnits),
                    durationDays: tel.AverageDelayDays,
                    affectedPopulation: 150,
                    economicImpactDeben: MathF.Max(tel.ActiveVolumeUnits * 0.5f, InfrastructureConfig.MinimumEconomicImpactDeben),
                    strategicRisk: 0.30f,
                    customMetric: congestion,
                    description: $"Corridor {tel.CorridorId} transport congestion ({congestion:P0} capacity utilization, {tel.AverageDelayDays} days delay).");

                if (queue.TryGetByDeduplicationKey(key, out var existing))
                {
                    existing.UpdateEvidence(evidence, currentDate, parentRecordId);
                    queue.Sort();
                }
                else
                {
                    if (queue.Count >= MaxActiveProblemsPerKingdom) return;

                    var context = new ProblemContext(
                        originSettlementId: tel.SettlementId,
                        kingdomId: tel.KingdomId,
                        territoryId: 0,
                        targetCommodityId: 0,
                        targetEntityId: tel.CorridorId,
                        desiredProperties: default,
                        maxTolerableCostDeben: 50f,
                        minTolerableQuality: 0.40f);

                    var ownership = new ProblemOwnership(
                        ProblemOwnershipScope.Territory,
                        tel.CorridorId,
                        tel.SettlementId,
                        150);

                    var problem = new ResearchProblem(
                        problemId: NextProblemId++,
                        deduplicationKey: key,
                        title: $"Transport Bottleneck on Corridor {tel.CorridorId}",
                        category: ProblemCategory.InfrastructureConstraint,
                        domains: InfrastructureConfig.DefaultDomains,
                        context: context,
                        evidence: evidence,
                        ownership: ownership,
                        detectedDate: currentDate,
                        parentRecordId: parentRecordId);

                    queue.EnqueueOrUpdate(problem);

                    if (chronicle != null)
                    {
                        var rec = chronicle.RecordEvent(
                            parentRecordId,
                            InternationalEventType.ResearchProblemDetected,
                            tel.KingdomId,
                            tel.SettlementId,
                            0,
                            currentDate,
                            MapChronicleSeverity(problem.SeverityTier),
                            $"Transport corridor {tel.CorridorId} exceeded throughput capacity.");
                        problem.ChronicleRecordId = rec.RecordId;
                    }
                }
            }
        }

        #endregion
    }
}
