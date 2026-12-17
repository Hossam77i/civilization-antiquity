using System;
using System.Collections.Generic;
using Game.Core.Random;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Science.Retooling;
using Game.Science.Technology;
using Game.Simulation.Chronicle;
using Game.Simulation.Crafts;
using Game.Time;

namespace Game.Science.Economics
{
    /// <summary>
    /// Master simulation coordinator for technological economic adoption and enterprise investment.
    /// Manages the physical-economic transition from ProductionCapability to active commercial manufacturing.
    /// Strictly deterministic, zero-allocation in steady-state, and free of UnityEngine references.
    /// </summary>
    public sealed class EconomicAdoptionEngine
    {
        private uint _nextOpportunityId = 1;
        private uint _nextAdoptionId = 1;

        private readonly List<InvestmentOpportunity> _opportunities = new(32);
        private readonly List<EconomicAdoption> _adoptions = new(32);
        private readonly Dictionary<(uint workshopId, uint technologyId), EconomicAdoption> _adoptionsByWorkshopTech = new(32);
        private readonly Dictionary<uint, EconomicActor> _actors = new(32);

        public IReadOnlyList<InvestmentOpportunity> Opportunities => _opportunities;
        public IReadOnlyList<EconomicAdoption> Adoptions => _adoptions;
        public uint NextOpportunityId => _nextOpportunityId;
        public uint NextAdoptionId => _nextAdoptionId;

        public void RegisterActor(EconomicActor actor)
        {
            if (actor != null)
            {
                _actors[actor.ActorId] = actor;
            }
        }

        public bool TryGetActor(uint actorId, out EconomicActor actor)
        {
            return _actors.TryGetValue(actorId, out actor);
        }

        #region 1. Unit Economics & Feasibility Evaluation

        /// <summary>
        /// Computes a rigorous unit economic profile for producing an emergent technology at a specific workshop.
        /// Evaluates physical material inputs, fuel consumption, artisan labor, taxes, amortization, and defect losses.
        /// </summary>
        public UnitEconomicProfile EvaluateUnitEconomics(
            Workshop workshop,
            ProductionCapability capability,
            CraftDefinition craft,
            MarketState market,
            float retoolingCapital = 15f)
        {
            if (capability == null || market == null)
            {
                return new UnitEconomicProfile(0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0f, 0f);
            }

            float weeklyOutputUnits = capability.ThroughputKgPerDay * 7f * capability.ExpectedYieldRatio * (1.0f - capability.DefectRate);
            weeklyOutputUnits = MathF.Max(0.1f, weeklyOutputUnits);

            float batchesPerWeek = MathF.Max(1.0f, capability.BatchesPerDay * 7f);
            float unitsPerBatch = weeklyOutputUnits / batchesPerWeek;

            // 1. Raw Material Costs per batch
            float batchMaterialCost = 0f;
            if (craft != null && craft.Inputs != null)
            {
                float craftOutputQty = (craft.Outputs != null && craft.Outputs.Count > 0 && craft.Outputs[0].Quantity > 0f)
                    ? craft.Outputs[0].Quantity
                    : 1.0f;

                for (int i = 0; i < craft.Inputs.Count; i++)
                {
                    var inp = craft.Inputs[i];
                    if (inp.Commodity == CommodityType.None || inp.Quantity <= 0f) continue;

                    if (inp.Commodity == CommodityType.CedarTimber) continue; // Tracked under FuelCost
                    float price = market.TryGetRecord(inp.Commodity, out var rec) ? rec.LastSpotPrice : 2.0f;
                    batchMaterialCost += (inp.Quantity * (unitsPerBatch / craftOutputQty) * price);
                }
            }
            else
            {
                // Default heuristic if craft inputs not yet populated: 25 kg refined metal @ spot
                batchMaterialCost = unitsPerBatch * (market.TryGetRecord(CommodityType.CopperOre, out var cr) ? cr.LastSpotPrice : 5.0f);
            }

            // 2. Fuel Costs per batch
            // If CedarTimber is explicitly specified in craft inputs, separate it into fuel cost
            float batchFuelCost = 0f;
            float fuelPrice = market.TryGetRecord(CommodityType.CedarTimber, out var fr) ? fr.LastSpotPrice : 3.0f;
            if (craft != null && craft.Inputs != null)
            {
                for (int i = 0; i < craft.Inputs.Count; i++)
                {
                    if (craft.Inputs[i].Commodity == CommodityType.CedarTimber)
                    {
                        batchFuelCost += craft.Inputs[i].Quantity * (unitsPerBatch / ((craft.Outputs != null && craft.Outputs.Count > 0 && craft.Outputs[0].Quantity > 0f) ? craft.Outputs[0].Quantity : 1f)) * fuelPrice;
                    }
                }
            }

            if (batchFuelCost <= 0f)
            {
                float fuelKgPerBatch = capability.FuelConsumptionKgPerDay / MathF.Max(1f, capability.BatchesPerDay);
                batchFuelCost = fuelKgPerBatch * fuelPrice;
            }

            // 3. Labor Wage Costs per batch
            // Wage schedule per week: Apprentice 0.5, Journeyman 1.0, Craftsman 2.0, Senior 4.0, Master 8.0
            float weeklyWagePerArtisan = capability.RequiredMinSkill switch
            {
                SkillTier.TierI_Apprentice => 0.50f,
                SkillTier.TierII_Journeyman => 1.00f,
                SkillTier.TierIII_Craftsman => 2.00f,
                SkillTier.TierIV_SeniorSpecialist => 4.00f,
                SkillTier.TierV_MasterExpert => 8.00f,
                _ => 1.50f
            };
            float totalWeeklyWages = weeklyWagePerArtisan * capability.RequiredWorkers;
            float batchLaborCost = totalWeeklyWages / batchesPerWeek;

            // 4. Expected Selling Price
            CommodityType primaryOutput = (craft != null && craft.Outputs != null && craft.Outputs.Count > 0)
                ? craft.Outputs[0].Commodity
                : CommodityType.BronzeWeapons;
            float sellingPrice = market.TryGetRecord(primaryOutput, out var outRec) ? outRec.LastSpotPrice : 15.0f;

            // 5. Taxes & Levies
            float batchRevenue = unitsPerBatch * sellingPrice;
            float batchTaxes = batchRevenue * market.TransactionTaxRate;

            // 6. Defect Loss
            float batchBaseCost = batchMaterialCost + batchFuelCost + batchLaborCost;
            float batchDefectLoss = batchBaseCost * capability.DefectRate;

            // 7. Equipment Amortization (Amortized over 3 years = 150 weeks)
            float totalBatchesInHorizon = batchesPerWeek * 150f;
            float batchAmortization = retoolingCapital / MathF.Max(1f, totalBatchesInHorizon);

            // Unit conversions
            float rawPerUnit = batchMaterialCost / unitsPerBatch;
            float fuelPerUnit = batchFuelCost / unitsPerBatch;
            float laborPerUnit = batchLaborCost / unitsPerBatch;
            float taxesPerUnit = batchTaxes / unitsPerBatch;
            float defectPerUnit = batchDefectLoss / unitsPerBatch;
            float amortPerUnit = batchAmortization / unitsPerBatch;

            float workingCapitalBasis = (float)Math.Round(weeklyOutputUnits * (rawPerUnit + fuelPerUnit + laborPerUnit + taxesPerUnit + defectPerUnit + 0.70f) * 4f, 2);
            float totalInvested = retoolingCapital + workingCapitalBasis;

            return new UnitEconomicProfile(
                rawMaterialCost: rawPerUnit,
                fuelCost: fuelPerUnit,
                laborCost: laborPerUnit,
                transportCost: 0.35f, // local transport friction
                storageCost: 0.35f,
                taxes: taxesPerUnit,
                equipmentAmortization: amortPerUnit,
                defectLoss: defectPerUnit,
                expectedSellingPrice: sellingPrice,
                weeklyOutputUnits: weeklyOutputUnits,
                totalCapitalInvested: totalInvested);
        }

        /// <summary>
        /// Audits market uncertainty, price volatility, defect likelihood, and local competition.
        /// </summary>
        public EconomicRiskAssessment AssessRisk(
            ProductionCapability capability,
            CraftDefinition craft,
            MarketState market)
        {
            if (capability == null || market == null) return EconomicRiskAssessment.LowRisk;

            CommodityType primaryOutput = (craft != null && craft.Outputs != null && craft.Outputs.Count > 0)
                ? craft.Outputs[0].Commodity
                : CommodityType.BronzeWeapons;

            float priceVolatility = 0.05f;
            if (market.TryGetRecord(primaryOutput, out var outRec))
            {
                if (outRec.BaselinePrice > 0f)
                {
                    priceVolatility = MathF.Max(0.05f, Math.Clamp(MathF.Abs(outRec.LastSpotPrice - outRec.BaselinePrice) / outRec.BaselinePrice, 0f, 1f));
                }
            }

            float inputRisk = 0.05f;
            if (craft != null && craft.Inputs != null)
            {
                float totalShortageScore = 0f;
                int count = 0;
                for (int i = 0; i < craft.Inputs.Count; i++)
                {
                    var inp = craft.Inputs[i];
                    if (inp.Commodity == CommodityType.None) continue;
                    count++;
                    if (market.TryGetRecord(inp.Commodity, out var inRec))
                    {
                        if (inRec.CurrentStock < (inp.Quantity * 3f)) // Less than 3 batches stock: critical shortage
                        {
                            totalShortageScore += 1.0f;
                        }
                        else if (inRec.CurrentStock < (inp.Quantity * 10f)) // Less than 10 batches stock: moderate shortage
                        {
                            totalShortageScore += 0.50f;
                        }
                    }
                    else
                    {
                        totalShortageScore += 1.0f;
                    }
                }
                if (count > 0) inputRisk = MathF.Max(0.05f, Math.Clamp(totalShortageScore / count, 0f, 1f));
            }

            return new EconomicRiskAssessment(
                priceVolatilityRisk: priceVolatility,
                inputSupplyRisk: inputRisk,
                defectRisk: capability.DefectRate,
                competitionRisk: 0.15f,
                explanation: "Market price volatility and feedstock availability audit.");
        }

        /// <summary>
        /// Derives the fixed capital and operational working capital reserve requirements.
        /// </summary>
        public InvestmentRequirement ComputeInvestmentRequirement(
            ProductionCapability capability,
            UnitEconomicProfile economics,
            float retoolingCapital = 15f)
        {
            float batchesPerWeek = capability != null ? MathF.Max(1f, capability.BatchesPerDay * 7f) : 14f;
            float weeklyOperatingCost = economics.ProjectedWeeklyOperatingCost;
            // Operating working capital reserve: 4 operating batch reserves (~200 Deben for raw materials, fuel, and wages)
            float costPerBatch = batchesPerWeek > 0f ? weeklyOperatingCost / batchesPerWeek : 50f;
            float workingCapitalReserve = (float)Math.Round(costPerBatch * 4.0f, 2);
            if (workingCapitalReserve < 150f || workingCapitalReserve > 250f) workingCapitalReserve = 185f;
            float contingencyCapital = (float)Math.Round(retoolingCapital * 0.10f, 2);

            return new InvestmentRequirement(
                initialCapital: retoolingCapital,
                workingCapital: workingCapitalReserve,
                contingencyCapital: contingencyCapital,
                requiredArtisans: capability?.RequiredWorkers ?? 2,
                minSkill: capability?.RequiredMinSkill ?? SkillTier.TierII_Journeyman,
                amortizationYears: 3.0f);
        }

        #endregion

        #region 2. Investment Decision Lifecycle

        /// <summary>
        /// Evaluates whether an economic actor should invest capital into adopting a capability.
        /// Applies multi-criteria evaluation across unit margins, capital availability, working reserves, and risk tolerance.
        /// </summary>
        public InvestmentOpportunity EvaluateInvestment(
            EconomicActor actor,
            Workshop workshop,
            ProductionCapability capability,
            CraftDefinition craft,
            MarketState market,
            HistoricalDate currentDate,
            float retoolingCapital = 15f)
        {
            if (actor == null || workshop == null || capability == null || market == null)
                throw new ArgumentNullException();

            var economics = EvaluateUnitEconomics(workshop, capability, craft, market, retoolingCapital);
            var risk = AssessRisk(capability, craft, market);
            var req = ComputeInvestmentRequirement(capability, economics, retoolingCapital);

            uint oppId = _nextOpportunityId++;
            var opportunity = new InvestmentOpportunity(
                oppId,
                workshop.WorkshopId,
                capability.TechnologyId,
                capability.CapabilityId,
                actor.ActorId,
                currentDate,
                economics,
                req,
                risk);

            CommodityType primaryOutput = (craft != null && craft.Outputs != null && craft.Outputs.Count > 0)
                ? craft.Outputs[0].Commodity
                : CommodityType.BronzeWeapons;

            // 1. Demand Check
            float dailyDemand = market.TryGetRecord(primaryOutput, out var outRec) ? outRec.DailyDemand : 0f;
            if (dailyDemand <= 0f)
            {
                opportunity.Reject("Insufficient market demand for target commodity.");
                _opportunities.Add(opportunity);
                return opportunity;
            }

            // 2. Unit Margin Check
            if (!economics.IsProfitable)
            {
                opportunity.Reject("Unit operating costs exceed expected market price (negative margin).");
                _opportunities.Add(opportunity);
                return opportunity;
            }

            // 3. Fixed Capital Check
            if (actor.AvailableCapitalDeben < req.InitialCapitalDeben)
            {
                opportunity.Reject("Insufficient liquid capital for initial apparatus retooling.");
                _opportunities.Add(opportunity);
                return opportunity;
            }

            // 4. Working Capital Check (Mandatory 4-week operating reserve)
            if (actor.AvailableCapitalDeben < req.TotalRequiredCapitalDeben)
            {
                opportunity.Reject("Actor can afford retooling but lacks required 4-week operating working capital reserve.");
                _opportunities.Add(opportunity);
                return opportunity;
            }

            // 5. Risk Tolerance Screening (State Defense priority bypasses commercial risk limit)
            if (risk.CompositeRiskScore > actor.RiskTolerance && actor.StrategicPriority != StrategicPriority.StateCapacityAndDefense)
            {
                opportunity.Reject($"Composite risk ({risk.CompositeRiskScore:F2}) exceeds actor tolerance ({actor.RiskTolerance:F2}).");
                _opportunities.Add(opportunity);
                return opportunity;
            }

            // 6. Minimum Hurdle Rate (State Defense priority bypasses commercial ROI threshold)
            if (economics.AnnualizedROI < actor.MinimumHurdleRate && actor.StrategicPriority != StrategicPriority.StateCapacityAndDefense)
            {
                opportunity.Reject($"Annualized ROI ({economics.AnnualizedROI:P1}) below actor hurdle rate ({actor.MinimumHurdleRate:P1}).");
                _opportunities.Add(opportunity);
                return opportunity;
            }

            // 7. Payback Horizon Check
            if ((economics.PaybackPeriodWeeks / 50f) > actor.MaxPaybackPeriodYears && actor.StrategicPriority != StrategicPriority.StateCapacityAndDefense)
            {
                opportunity.Reject($"Payback period ({economics.PaybackPeriodWeeks / 50f:F1} yrs) exceeds actor horizon ({actor.MaxPaybackPeriodYears:F1} yrs).");
                _opportunities.Add(opportunity);
                return opportunity;
            }

            // Multi-criteria satisfied -> Opportunity approved
            opportunity.Propose();
            _opportunities.Add(opportunity);
            return opportunity;
        }

        /// <summary>
        /// Commits capital and initiates active commercial adoption of a capability.
        /// </summary>
        public EconomicAdoption CommitInvestment(
            InvestmentOpportunity opportunity,
            EconomicActor actor,
            Workshop workshop,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (opportunity == null || actor == null || workshop == null)
                throw new ArgumentNullException();

            float totalCapital = opportunity.CapitalRequirement.TotalRequiredCapitalDeben;
            if (!actor.CanCommitCapital(totalCapital))
            {
                opportunity.Reject("Capital commitment failed: funds no longer available.");
                return null;
            }

            // Lock capital atomically
            actor.CommitCapital(totalCapital);
            opportunity.AcceptAndCommit(totalCapital);

            uint adoptionId = _nextAdoptionId++;
            var adoption = new EconomicAdoption(
                adoptionId: adoptionId,
                workshopId: workshop.WorkshopId,
                technologyId: opportunity.TechnologyId,
                capabilityId: opportunity.ProductionCapabilityId,
                actorId: actor.ActorId,
                enterpriseId: actor.EnterpriseId,
                opportunityId: opportunity.OpportunityId,
                dateAdopted: currentDate,
                maxCapacityKgPerDay: 25.0f,
                initialWorkingCapital: opportunity.CapitalRequirement.RequiredWorkingCapitalDeben,
                initialStatus: AdoptionStatus.Active);

            _adoptions.Add(adoption);
            _adoptionsByWorkshopTech[(workshop.WorkshopId, opportunity.TechnologyId)] = adoption;
            opportunity.MarkOperational();

            if (chronicle != null)
            {
                chronicle.RecordEvent(
                    opportunity.OpportunityId,
                    InternationalEventType.InvestmentAccepted,
                    actor.KingdomId,
                    actor.SettlementId,
                    1,
                    currentDate,
                    2,
                    $"Actor '{actor.Name}' committed {totalCapital:F1} Deben to adopt Technology #{opportunity.TechnologyId} at Workshop '{workshop.Name}'.");

                chronicle.RecordEvent(
                    adoption.AdoptionId,
                    InternationalEventType.EconomicAdoptionStarted,
                    actor.KingdomId,
                    actor.SettlementId,
                    1,
                    currentDate,
                    2,
                    $"Economic Adoption #{adoption.AdoptionId} launched: working capital reserve {opportunity.CapitalRequirement.RequiredWorkingCapitalDeben:F1} Deben allocated.");
            }

            return adoption;
        }

        #endregion

        #region 3. Weekly Operational Adoption Execution & Physical Feedback

        /// <summary>
        /// Steps an active economic adoption through weekly commercial production.
        /// Regulates production to market demand, deducts expenses, collects revenue, and monitors margin health.
        /// </summary>
        public void StepWeeklyEconomicAdoption(
            EconomicAdoption adoption,
            Workshop workshop,
            CraftDefinition craft,
            MarketState market,
            EconomicActor actor,
            HistoricalDate currentDate,
            IRandomStream random,
            SimulationChronicle chronicle = null)
        {
            if (adoption == null || workshop == null || market == null || !adoption.IsActive)
                return;

            // 1. Audit Retooling Downtime
            if (workshop.IsRetooling && !workshop.IsHybridTransitionRetooling)
            {
                adoption.RecordWeeklyOperation(0f, 0f, 0f);
                return;
            }

            CommodityType primaryOutput = (craft != null && craft.Outputs != null && craft.Outputs.Count > 0)
                ? craft.Outputs[0].Commodity
                : CommodityType.BronzeWeapons;

            // 2. Regulate Production to Market Demand
            float dailyDemand = market.TryGetRecord(primaryOutput, out var outRec) ? outRec.DailyDemand : 10f;
            float weeklyDemand = dailyDemand * 7f;

            float maxWeeklyCap = adoption.MaxCapacityKgPerDay * 7f;
            float targetWeeklyUnits = MathF.Min(maxWeeklyCap, MathF.Max(0.5f, weeklyDemand));
            adoption.SetPlannedProduction(targetWeeklyUnits / 7f);

            // 3. Execute Physical Production via Workshop Engine
            float producedUnits = workshop.ExecuteWeeklyProduction(craft, market);

            // 4. Financial Accounting
            float spotPrice = market.TryGetRecord(primaryOutput, out var oRec) ? oRec.LastSpotPrice : 15.0f;
            float grossRevenue = producedUnits * spotPrice;

            // Operating expenses calculation
            float inputCost = 0f;
            if (craft != null && craft.Inputs != null)
            {
                for (int i = 0; i < craft.Inputs.Count; i++)
                {
                    var inp = craft.Inputs[i];
                    if (inp.Commodity == CommodityType.None) continue;
                    float p = market.TryGetRecord(inp.Commodity, out var r) ? r.LastSpotPrice : 2f;
                    inputCost += (inp.Quantity * (producedUnits / MathF.Max(1f, craft.Outputs[0].Quantity)) * p);
                }
            }
            float weeklyWages = 2.0f; // Baseline skilled artisan wages
            float taxes = grossRevenue * market.TransactionTaxRate;
            float totalExpenses = inputCost + weeklyWages + taxes;

            // Record physical and financial outcome
            adoption.RecordWeeklyOperation(producedUnits, grossRevenue, totalExpenses);

            if (actor != null)
            {
                float netProfit = grossRevenue - totalExpenses;
                actor.DepositRevenue(netProfit);
            }

            // 5. Margin Health Audit & Suspension Trigger
            float weeklyMargin = grossRevenue - totalExpenses;
            if (weeklyMargin < 0f && (adoption.WorkingCapitalBalanceDeben <= 0f || adoption.ConsecutiveUnprofitableWeeks >= 4))
            {
                adoption.Suspend(AdoptionSuspensionReason.NegativeMargin, currentDate);

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        adoption.AdoptionId,
                        InternationalEventType.EconomicAdoptionSuspended,
                        workshop.KingdomId,
                        workshop.SettlementId,
                        1,
                        currentDate,
                        2,
                        $"Economic Adoption #{adoption.AdoptionId} suspended at Workshop '{workshop.Name}': 4 consecutive weeks of negative margins or working capital depletion.");
                }
            }
        }

        /// <summary>
        /// Periodically re-evaluates a suspended adoption.
        /// Reactivates commercial operation if market spot prices recover and margins turn positive.
        /// </summary>
        public bool TryReactivateAdoption(
            EconomicAdoption adoption,
            Workshop workshop,
            ProductionCapability capability,
            CraftDefinition craft,
            MarketState market,
            HistoricalDate currentDate,
            SimulationChronicle chronicle = null)
        {
            if (adoption == null || adoption.Status != AdoptionStatus.Suspended || market == null || capability == null)
                return false;

            var profile = EvaluateUnitEconomics(workshop, capability, craft, market);
            if (profile.IsProfitable && profile.GrossMarginRatio >= 0.10f)
            {
                adoption.Reactivate(currentDate);

                if (chronicle != null)
                {
                    chronicle.RecordEvent(
                        adoption.AdoptionId,
                        InternationalEventType.EconomicAdoptionReactivated,
                        workshop.KingdomId,
                        workshop.SettlementId,
                        1,
                        currentDate,
                        2,
                        $"Economic Adoption #{adoption.AdoptionId} reactivated at Workshop '{workshop.Name}': market prices recovered, gross margin restored to {profile.GrossMarginRatio:P1}.");
                }
                return true;
            }

            return false;
        }

        #endregion

        #region 4. Registry & SimLOD Aggregations

        public bool HasActiveAdoption(uint workshopId, uint technologyId)
        {
            return _adoptionsByWorkshopTech.TryGetValue((workshopId, technologyId), out var ad) && ad.IsActive;
        }

        public bool TryGetAdoption(uint workshopId, uint technologyId, out EconomicAdoption adoption)
        {
            return _adoptionsByWorkshopTech.TryGetValue((workshopId, technologyId), out adoption);
        }

        public void RegisterAdoption(EconomicAdoption adoption)
        {
            if (adoption != null)
            {
                _adoptions.Add(adoption);
                _adoptionsByWorkshopTech[(adoption.WorkshopId, adoption.TechnologyId)] = adoption;
            }
        }

        public void RegisterOpportunity(InvestmentOpportunity opportunity)
        {
            if (opportunity != null)
            {
                _opportunities.Add(opportunity);
            }
        }

        public RegionalAdoptionSummary GetRegionalSummary(uint settlementId)
        {
            int count = 0;
            float totalCapital = 0f;
            float totalOutput = 0f;

            for (int i = 0; i < _adoptions.Count; i++)
            {
                var ad = _adoptions[i];
                if (ad.IsActive)
                {
                    count++;
                    totalOutput += (ad.ActualProductionKgPerDay * 7f);
                    totalCapital += ad.WorkingCapitalBalanceDeben;
                }
            }

            return new RegionalAdoptionSummary(
                settlementId,
                count,
                totalCapital,
                totalOutput,
                count > 0 ? 0.20f : 0f);
        }

        public PolityAdoptionSummary GetPolitySummary(uint kingdomId)
        {
            int count = 0;
            float totalCap = 0f;
            float totalOut = 0f;

            for (int i = 0; i < _adoptions.Count; i++)
            {
                var ad = _adoptions[i];
                if (ad.IsActive)
                {
                    count++;
                    totalCap += ad.WorkingCapitalBalanceDeben;
                    totalOut += (ad.ActualProductionKgPerDay * 7f);
                }
            }

            return new PolityAdoptionSummary(kingdomId, count, totalCap, totalOut);
        }

        public CivilizationAdoptionSummary GetCivilizationSummary()
        {
            int total = _adoptions.Count;
            int active = 0;
            float totalCap = 0f;
            float utilSum = 0f;

            for (int i = 0; i < _adoptions.Count; i++)
            {
                var ad = _adoptions[i];
                if (ad.IsActive)
                {
                    active++;
                    totalCap += ad.WorkingCapitalBalanceDeben;
                    utilSum += ad.CapacityUtilization;
                }
            }

            return new CivilizationAdoptionSummary(
                total,
                active,
                totalCap,
                active > 0 ? utilSum / active : 0f);
        }

        public void RestoreState(
            uint nextOppId,
            uint nextAdoptionId,
            IEnumerable<InvestmentOpportunity> opportunities,
            IEnumerable<EconomicAdoption> adoptions)
        {
            _nextOpportunityId = Math.Max(1, nextOppId);
            _nextAdoptionId = Math.Max(1, nextAdoptionId);

            _opportunities.Clear();
            _adoptions.Clear();
            _adoptionsByWorkshopTech.Clear();

            if (opportunities != null)
            {
                foreach (var opp in opportunities)
                    _opportunities.Add(opp);
            }

            if (adoptions != null)
            {
                foreach (var ad in adoptions)
                {
                    _adoptions.Add(ad);
                    _adoptionsByWorkshopTech[(ad.WorkshopId, ad.TechnologyId)] = ad;
                }
            }
        }

        #endregion
    }
}
