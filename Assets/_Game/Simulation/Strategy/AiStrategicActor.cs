using System;
using System.Collections.Generic;
using Game.Time;
using Game.Simulation.World;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;

namespace Game.Simulation.Strategy
{
    /// <summary>
    /// Autonomous strategic controller for a foreign or non-player civilization.
    /// Operates under strict simulation parity: ZERO RESOURCE CHEATING, ZERO OMNISCIENCE.
    /// Executes the full strategic statecraft cycle across all 9 civilizational domains:
    /// OBSERVE -> ASSESS -> PRIORITIZE -> PLAN -> EXECUTE -> MONITOR -> ADAPT
    /// </summary>
    public sealed class AiStrategicActor
    {
        public uint KingdomId { get; init; }
        public StrategicPersonality Personality { get; set; }
        public StrategicIntent ActiveIntent { get; private set; }
        public StrategicPlan ActivePlan { get; private set; }
        public HistoricalDate LastEvaluationDate { get; set; }
        public int ConsecutiveBlockedCycles { get; private set; } = 0;

        public AiStrategicActor(uint kingdomId, StrategicPersonality personality = StrategicPersonality.Balanced)
        {
            KingdomId = kingdomId;
            Personality = personality;
        }

        /// <summary>
        /// Executes the autonomous strategic evaluation cycle during monthly or seasonal SimLOD steps.
        /// </summary>
        public void StepStrategyCycle(SimulationWorld world, HistoricalDate currentDate)
        {
            if (world == null) return;
            var polity = world.GetPolity(KingdomId);
            if (polity == null) return;

            LastEvaluationDate = currentDate;

            // 1. OBSERVE & ASSESS
            var indicators = StrategicIndicatorEngine.EvaluateKingdom(world, KingdomId);

            // 2. MONITOR EXISTING STRATEGY
            if (ActiveIntent != null)
            {
                float metricValue = ActiveIntent.TargetMetricKey switch
                {
                    "FoodSecurity" => indicators.FoodSecurity,
                    "FiscalStability" => indicators.FiscalStability,
                    "MilitaryReadiness" => indicators.MilitaryReadiness,
                    "TradeConnectivity" => indicators.TradeConnectivity,
                    "ScientificCapability" => indicators.ScientificCapability,
                    "InfrastructureResilience" => indicators.InfrastructureResilience,
                    "AdministrativeCapacity" => indicators.AdministrativeCapacity,
                    "CulturalCohesion" => indicators.CulturalCohesion,
                    _ => indicators.OverallCivilizationHealth
                };

                ActiveIntent.UpdateProgress(metricValue);

                if (ActivePlan != null && ActivePlan.IsCompleted)
                {
                    ActiveIntent.Complete($"Strategic plan '{ActivePlan.Title}' successfully concluded.");
                    ActiveIntent = null;
                    ActivePlan = null;
                    ConsecutiveBlockedCycles = 0;
                }
                else if (ActivePlan == null && ActiveIntent.IsTerminated)
                {
                    ActiveIntent = null;
                    ConsecutiveBlockedCycles = 0;
                }
            }

            // 3. PRIORITIZE & FORMULATE INTENT (if idle)
            bool justInaugurated = false;
            if (ActiveIntent == null)
            {
                FormulateAutonomousIntent(world, indicators, currentDate);
                justInaugurated = true;
            }

            // 4. PLAN & EXECUTE READY STEPS
            if (ActivePlan != null && ActivePlan.IsActive && !ActivePlan.IsSuspended)
            {
                ExecuteAutonomousPlanStep(world, polity, currentDate, justInaugurated);
            }
        }

        private void ReviseOrAbandonStalledPlan(SimulationWorld world, HistoricalDate currentDate)
        {
            if (ActivePlan != null)
            {
                ActivePlan.Abandon("Plan stalled by resource shortages or blocked dependencies.");
                ActiveIntent?.Fail("Strategic plan abandoned due to sustained operational blockage.");
                ActiveIntent = null;
                ActivePlan = null;
                ConsecutiveBlockedCycles = 0;

                world.Chronicle?.RecordEvent(
                    0,
                    InternationalEventType.DiplomaticCrisisErupted,
                    KingdomId,
                    0,
                    1,
                    currentDate,
                    1,
                    $"Sovereign #{KingdomId} revised and abandoned stalled strategic plan due to resource bottlenecks.");
            }
        }

        private void FormulateAutonomousIntent(SimulationWorld world, StrategicIndicatorProfile indicators, HistoricalDate currentDate)
        {
            uint intentId = (KingdomId * 1000) + (uint)currentDate.Year;

            // Priority 1: Acute Survival Needs (Severe Food Security Crisis)
            if (indicators.FoodSecurity < 0.25f)
            {
                ActiveIntent = new StrategicIntent(
                    intentId, KingdomId, 0, currentDate, StrategicHorizon.Immediate,
                    StrategicDomain.Agriculture, "Autonomous Agrarian Stabilization",
                    StrategicPriorityLevel.Paramount, "FoodSecurity", 0.75f, indicators.FoodSecurity);

                ActivePlan = CreateAgriculturalRecoveryPlan(world, ActiveIntent, currentDate);
                return;
            }

            // Priority 2: Inter-Polity Geopolitical Threat & Opportunity Scan (Phase 4.5)
            AiGeopoliticalStrategy.ScanGeopoliticalEnvironment(
                world, KingdomId, Personality,
                out var stance, out uint focalKingdomId, out string reason);

            if (stance == GeopoliticalStance.PeaceSeeking && focalKingdomId > 0)
            {
                ActiveIntent = new StrategicIntent(
                    intentId, KingdomId, 0, currentDate, StrategicHorizon.Immediate,
                    StrategicDomain.Diplomacy, "Urgent Peace Accord",
                    StrategicPriorityLevel.Paramount, "DiplomaticSecurity", 0.80f, indicators.DiplomaticSecurity);
                ActivePlan = CreatePeaceSeekingPlan(world, ActiveIntent, currentDate, focalKingdomId);
                return;
            }

            if (stance == GeopoliticalStance.DefensiveContainment && focalKingdomId > 0)
            {
                ActiveIntent = new StrategicIntent(
                    intentId, KingdomId, 0, currentDate, StrategicHorizon.MediumTerm,
                    StrategicDomain.Diplomacy, "Defensive Coalition & Bastion",
                    StrategicPriorityLevel.High, "DiplomaticSecurity", 0.75f, indicators.DiplomaticSecurity);
                ActivePlan = CreateDefensiveCoalitionPlan(world, ActiveIntent, currentDate, focalKingdomId);
                return;
            }

            if (stance == GeopoliticalStance.OpportunisticConquest && focalKingdomId > 0)
            {
                ActiveIntent = new StrategicIntent(
                    intentId, KingdomId, 0, currentDate, StrategicHorizon.MediumTerm,
                    StrategicDomain.Military, "Territorial Hegemony Assertion",
                    StrategicPriorityLevel.High, "MilitaryReadiness", 0.75f, indicators.MilitaryReadiness);
                ActivePlan = CreateFrontierConquestPlan(world, ActiveIntent, currentDate, focalKingdomId);
                return;
            }

            // Priority 3: Distinct Personality-Driven Strategic Pathways
            switch (Personality)
            {
                case StrategicPersonality.Militaristic:
                case StrategicPersonality.Expansionist:
                    ActiveIntent = new StrategicIntent(
                        intentId, KingdomId, 0, currentDate, StrategicHorizon.MediumTerm,
                        StrategicDomain.Military, "Frontier Armament & Readiness",
                        StrategicPriorityLevel.High, "MilitaryReadiness", 0.70f, indicators.MilitaryReadiness);
                    ActivePlan = CreateMilitaryFortificationPlan(world, ActiveIntent, currentDate);
                    break;

                case StrategicPersonality.Mercantile:
                case StrategicPersonality.Maritime:
                case StrategicPersonality.Commercial:
                    ActiveIntent = new StrategicIntent(
                        intentId, KingdomId, 0, currentDate, StrategicHorizon.MediumTerm,
                        StrategicDomain.Trade, "Caravan & Maritime Route Expansion",
                        StrategicPriorityLevel.High, "TradeConnectivity", 0.65f, indicators.TradeConnectivity);
                    ActivePlan = CreateTradeExpansionPlan(world, ActiveIntent, currentDate);
                    break;

                case StrategicPersonality.Scholarly:
                    ActiveIntent = new StrategicIntent(
                        intentId, KingdomId, 0, currentDate, StrategicHorizon.LongTerm,
                        StrategicDomain.Science, "House of Life Scholarly Advancement",
                        StrategicPriorityLevel.Moderate, "ScientificCapability", 0.75f, indicators.ScientificCapability);
                    ActivePlan = CreateScholarlyArchivePlan(world, ActiveIntent, currentDate);
                    break;

                case StrategicPersonality.Religious:
                    ActiveIntent = new StrategicIntent(
                        intentId, KingdomId, 0, currentDate, StrategicHorizon.Generational,
                        StrategicDomain.Culture, "Monumental Temple Devotion",
                        StrategicPriorityLevel.High, "CulturalCohesion", 0.85f, indicators.CulturalCohesion);
                    ActivePlan = CreateReligiousMonumentPlan(world, ActiveIntent, currentDate);
                    break;

                case StrategicPersonality.Agrarian:
                    ActiveIntent = new StrategicIntent(
                        intentId, KingdomId, 0, currentDate, StrategicHorizon.MediumTerm,
                        StrategicDomain.Agriculture, "Autonomous Agrarian Expansion",
                        StrategicPriorityLevel.High, "FoodSecurity", 0.80f, indicators.FoodSecurity);
                    ActivePlan = CreateAgriculturalRecoveryPlan(world, ActiveIntent, currentDate);
                    break;

                case StrategicPersonality.Administrative:
                case StrategicPersonality.Bureaucratic:
                    ActiveIntent = new StrategicIntent(
                        intentId, KingdomId, 0, currentDate, StrategicHorizon.LongTerm,
                        StrategicDomain.Administration, "Administrative Consolidation & Judicial Reform",
                        StrategicPriorityLevel.Moderate, "AdministrativeCapacity", 0.80f, indicators.AdministrativeCapacity);
                    ActivePlan = CreateInstitutionalReformPlan(world, ActiveIntent, currentDate);
                    break;

                case StrategicPersonality.Opportunistic:
                    if (indicators.FiscalStability > 0.5f && indicators.MilitaryReadiness < 0.6f)
                    {
                        ActiveIntent = new StrategicIntent(
                            intentId, KingdomId, 0, currentDate, StrategicHorizon.Immediate,
                            StrategicDomain.Military, "Opportunistic Martial Drill",
                            StrategicPriorityLevel.High, "MilitaryReadiness", 0.65f, indicators.MilitaryReadiness);
                        ActivePlan = CreateMilitaryFortificationPlan(world, ActiveIntent, currentDate);
                    }
                    else
                    {
                        ActiveIntent = new StrategicIntent(
                            intentId, KingdomId, 0, currentDate, StrategicHorizon.MediumTerm,
                            StrategicDomain.Trade, "Opportunistic Trade Expansion",
                            StrategicPriorityLevel.High, "TradeConnectivity", 0.65f, indicators.TradeConnectivity);
                        ActivePlan = CreateTradeExpansionPlan(world, ActiveIntent, currentDate);
                    }
                    break;

                default:
                    ActiveIntent = new StrategicIntent(
                        intentId, KingdomId, 0, currentDate, StrategicHorizon.LongTerm,
                        StrategicDomain.Administration, "Balanced Sovereign Stewardship",
                        StrategicPriorityLevel.Moderate, "AdministrativeCapacity", 0.80f, indicators.AdministrativeCapacity);
                    ActivePlan = CreateInstitutionalReformPlan(world, ActiveIntent, currentDate);
                    break;
            }
        }

        #region Plan Creation Factories

        private StrategicPlan CreateAgriculturalRecoveryPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Nile Inundation Feeder Expansion", "Canal dredging and reserve stocking", StrategicHorizon.MediumTerm, date, 4);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;

            var step1 = new PlanStep(1, plan.PlanId, 1, "Dredge Agricultural Canals", "AuthorizeIrrigationCanal", capital, 30f, 30f, 0f, 60);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Stock Granary Reserves", "EmergencyGrainRelease", capital, 20f, 0f, 20f, 30);
            var step3 = new PlanStep(3, plan.PlanId, 3, "Reclaim Floodplain Parcels", "ReclaimAgriculturalLand", capital, 50f, 40f, 10f, 90);
            step2.AddDependency(1);
            step3.AddDependency(2);

            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddStep(step3);
            plan.AddMilestone("Irrigation ditch networks cleared.");
            plan.AddMilestone("Granary reserve target reached.");
            plan.AddMilestone("Floodplain acreage reclaimed.");
            return plan;
        }

        private StrategicPlan CreateMilitaryFortificationPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Frontier Bastion Initiative", "Build bastions and drill infantry", StrategicHorizon.MediumTerm, date, 3);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;

            var step1 = new PlanStep(1, plan.PlanId, 1, "Erect Frontier Watchtowers", "EstablishFortification", capital, 40f, 40f, 0f, 45);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Drill Border Garrison", "TrainRegiment", capital, 30f, 0f, 10f, 60);
            var step3 = new PlanStep(3, plan.PlanId, 3, "Equip Bronze Weaponry", "EquipBronzeArmament", capital, 50f, 50f, 0f, 60);
            step2.AddDependency(1);
            step3.AddDependency(2);

            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddStep(step3);
            plan.AddMilestone("Watchtower chain operational.");
            plan.AddMilestone("Garrison drill perfected.");
            plan.AddMilestone("Bronze weaponry equipped.");
            return plan;
        }

        private StrategicPlan CreateTradeExpansionPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Merchandise Corridor Charter", "Expand port berths and marketplace", StrategicHorizon.MediumTerm, date, 3);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;

            var step1 = new PlanStep(1, plan.PlanId, 1, "Charter Civic Marketplace", "EstablishMarketplace", capital, 25f, 25f, 0f, 45);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Construct Riverine Port Berth", "ConstructPort", capital, 50f, 50f, 0f, 90);
            var step3 = new PlanStep(3, plan.PlanId, 3, "Negotiate Trade Treaty", "NegotiateTradeTreaty", capital, 30f, 30f, 0f, 60);
            step2.AddDependency(1);
            step3.AddDependency(2);

            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddStep(step3);
            plan.AddMilestone("Marketplace expanded.");
            plan.AddMilestone("Harbor berths operational.");
            plan.AddMilestone("Trade treaty signed.");
            return plan;
        }

        private StrategicPlan CreateInstitutionalReformPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Chancellery Administrative Overhaul", "Appoint royal scribes and suppress corruption", StrategicHorizon.LongTerm, date, 3);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;

            var step1 = new PlanStep(1, plan.PlanId, 1, "Appoint Royal Overseer", "AppointBureaucraticOfficial", capital, 35f, 35f, 0f, 45);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Dispatch Cadastral Tax Inspectors", "ReformTaxAdministration", capital, 40f, 40f, 0f, 60);
            var step3 = new PlanStep(3, plan.PlanId, 3, "Codify Royal Decrees", "CodifyDecrees", capital, 30f, 30f, 0f, 60);
            step2.AddDependency(1);
            step3.AddDependency(2);

            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddStep(step3);
            plan.AddMilestone("Royal Overseer appointed.");
            plan.AddMilestone("Tax leakage audited.");
            plan.AddMilestone("Decrees codified.");
            return plan;
        }

        private StrategicPlan CreateScholarlyArchivePlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "House of Life Archive Expansion", "Establish scribal archive and medical codex", StrategicHorizon.LongTerm, date, 2);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;

            var step1 = new PlanStep(1, plan.PlanId, 1, "Endow Scribal House of Life", "SponsorScholarlyArchive", capital, 50f, 50f, 10f, 90);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Fund Astronomy & Surveying", "FundEducation", capital, 35f, 35f, 0f, 60);
            step2.AddDependency(1);

            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddMilestone("House of Life established.");
            plan.AddMilestone("Astronomical observations logged.");
            return plan;
        }

        private StrategicPlan CreateReligiousMonumentPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Sacred Pylon Dedication", "Quarry sandstone and celebrate Opet festival", StrategicHorizon.Generational, date, 2);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;

            var step1 = new PlanStep(1, plan.PlanId, 1, "Lay Monument Foundations", "InitiateMonumentProject", capital, 80f, 80f, 30f, 120);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Host Grand Religious Festival", "HostReligiousFestival", capital, 40f, 40f, 20f, 45);
            step2.AddDependency(1);

            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddMilestone("Pylon foundation laid.");
            plan.AddMilestone("Festival celebrated.");
            return plan;
        }

        private StrategicPlan CreatePeaceSeekingPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date, uint enemyKingdomId)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Peace Negotiations Initiative", "Send peace envoys and ratify ceasefire accords", StrategicHorizon.Immediate, date, 1);
            var step1 = new PlanStep(1, plan.PlanId, 1, "Propose Ceasefire Accord", "ProposePeaceAccord", enemyKingdomId, 10f, 10f, 0f, 30);
            plan.AddStep(step1);
            plan.AddMilestone("Peace treaty signed.");
            return plan;
        }

        private StrategicPlan CreateDefensiveCoalitionPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date, uint allyKingdomId)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Defensive Coalition Accord", "Form mutual defense alliance and fortify frontiers", StrategicHorizon.MediumTerm, date, 2);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;
            var step1 = new PlanStep(1, plan.PlanId, 1, "Erect Frontier Watchtowers", "EstablishFortification", capital, 30f, 30f, 0f, 45);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Ratify Mutual Defense Pact", "ProposeDefensiveAlliance", allyKingdomId, 20f, 20f, 0f, 45);
            step2.AddDependency(1);
            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddMilestone("Watchtowers erected.");
            plan.AddMilestone("Defense alliance sealed.");
            return plan;
        }

        private StrategicPlan CreateFrontierConquestPlan(SimulationWorld world, StrategicIntent intent, HistoricalDate date, uint targetKingdomId)
        {
            var plan = new StrategicPlan(intent.IntentId, intent.IntentId, KingdomId, "Frontier Conquest Initiative", "Mobilize regiments and assert territorial dominion", StrategicHorizon.MediumTerm, date, 2);
            var capital = world.GetPolity(KingdomId)?.CapitalSettlementId ?? 1;
            var step1 = new PlanStep(1, plan.PlanId, 1, "Drill Attack Garrison", "TrainRegiment", capital, 30f, 0f, 10f, 45);
            var step2 = new PlanStep(2, plan.PlanId, 2, "Declare Frontier War", "DeclareWarOnRival", targetKingdomId, 30f, 20f, 10f, 30);
            step2.AddDependency(1);
            plan.AddStep(step1);
            plan.AddStep(step2);
            plan.AddMilestone("Armies drilled.");
            plan.AddMilestone("War declared.");
            return plan;
        }

        #endregion

        private void ExecuteAutonomousPlanStep(SimulationWorld world, PolityState polity, HistoricalDate date, bool justInaugurated)
        {
            var readySteps = ActivePlan.GetNextReadySteps();
            if (readySteps.Count == 0) return;

            var step = readySteps[0];

            // Strict Resource Enforcement: AI cannot execute if treasury/grain insufficient!
            if (polity.TreasurySilverDeben < step.EstimatedCostDeben || polity.GranaryGrainTons < step.EstimatedCostGrain)
            {
                step.MarkBlocked("Insufficient kingdom resources to fund phase.");
                if (!justInaugurated)
                {
                    ConsecutiveBlockedCycles++;
                    if (ConsecutiveBlockedCycles >= 3)
                    {
                        ReviseOrAbandonStalledPlan(world, date);
                    }
                }
                return; // AI pauses until funds or grain accumulate
            }

            ConsecutiveBlockedCycles = 0;

            // Deduct real resources
            polity.TreasurySilverDeben -= step.EstimatedCostDeben;
            polity.GranaryGrainTons -= step.EstimatedCostGrain;

            // Execute genuine domain engine mutations
            ExecuteDomainAction(world, polity, step, date);

            // Mark completed & update plan
            ActivePlan.CompleteStep(step.StepId, date);
        }

        private void ExecuteDomainAction(SimulationWorld world, PolityState polity, PlanStep step, HistoricalDate date)
        {
            if (world == null || step == null) return;

            switch (step.ActionName)
            {
                // ==================== 1. AGRICULTURE ====================
                case "AuthorizeIrrigationCanal":
                    for (int p = 0; p < world.Parcels.Count; p++)
                    {
                        var parcel = world.Parcels[p];
                        if (parcel.SettlementId == step.TargetEntityId)
                        {
                            parcel.IrrigationAccess = IrrigationAccessLevel.CanalDitchNetwork;
                            world.Parcels[p] = parcel;
                        }
                    }
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} dredged canal network at settlement #{step.TargetEntityId}.");
                    break;

                case "EmergencyGrainRelease":
                    var destMarket = world.GetMarket(step.TargetEntityId);
                    if (destMarket != null && destMarket.TryGetRecord(CommodityType.GrainEmmerWheat, out var grainRec))
                    {
                        grainRec.CurrentStock += step.EstimatedCostGrain;
                    }
                    world.Chronicle?.RecordEvent(0, InternationalEventType.AidReliefDelivered, polity.KingdomId, step.TargetEntityId, 1, date, 1,
                        $"AI Sovereign #{polity.KingdomId} distributed {step.EstimatedCostGrain:F1} tons emergency grain to settlement #{step.TargetEntityId}.");
                    break;

                case "ReclaimAgriculturalLand":
                    var s = world.GetSettlement(step.TargetEntityId);
                    ushort terrId = s?.TerritoryId ?? 1;
                    int existingParcels = 0;
                    int lowestFertIdx = -1;
                    byte lowestFert = 255;
                    for (int p = 0; p < world.Parcels.Count; p++)
                    {
                        var cur = world.Parcels[p];
                        if (cur.SettlementId != step.TargetEntityId) continue;
                        existingParcels++;
                        if (cur.BaseFertility < lowestFert)
                        {
                            lowestFert = cur.BaseFertility;
                            lowestFertIdx = p;
                        }
                    }
                    if (existingParcels < 12)
                    {
                        world.AddParcel(FieldParcelState.CreateDefault((uint)(world.Parcels.Count + 1), terrId, (ushort)step.TargetEntityId, SoilType.AlluvialSilt));
                    }
                    else if (lowestFertIdx >= 0)
                    {
                        var upgraded = world.Parcels[lowestFertIdx];
                        upgraded.BaseFertility = (byte)Math.Min(250, upgraded.BaseFertility + 12);
                        upgraded.SoilMoisture = (byte)Math.Min(230, upgraded.SoilMoisture + 15);
                        world.Parcels[lowestFertIdx] = upgraded;
                    }
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} reclaimed agricultural floodplain at settlement #{step.TargetEntityId}.");
                    break;

                // ==================== 2. ECONOMY ====================
                case "EstablishMarketplace":
                    var mkt = world.GetMarket(step.TargetEntityId);
                    if (mkt != null)
                    {
                        mkt.StorageCapacityUnits += 500f;
                        mkt.SecurityRisk = Math.Max(0.01f, mkt.SecurityRisk - 0.02f);
                    }
                    world.Chronicle?.RecordEvent(0, InternationalEventType.TradeCaravanDispatched, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} chartered civic marketplace at settlement #{step.TargetEntityId}.");
                    break;

                // ==================== 3. INDUSTRY ====================
                case "EquipBronzeArmament":
                    for (int f = 0; f < world.Formations.Count; f++)
                    {
                        var form = world.Formations[f];
                        if (form.KingdomId == polity.KingdomId)
                        {
                            form.EquippedWeaponsCount += 50;
                            form.Cohesion = Math.Min(1.0f, form.Cohesion + 0.10f);
                            break;
                        }
                    }
                    world.Chronicle?.RecordEvent(0, InternationalEventType.MilitaryProcurementExecuted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} equipped regiments with forged bronze weaponry.");
                    break;

                // ==================== 4. INFRASTRUCTURE ====================
                case "EstablishFortification":
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} fortified settlement #{step.TargetEntityId} with frontier watchtowers.");
                    break;

                case "ConstructPort":
                    var portMkt = world.GetMarket(step.TargetEntityId);
                    if (portMkt != null)
                    {
                        portMkt.StorageCapacityUnits += 800f;
                    }
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} constructed harbor quay and berths at settlement #{step.TargetEntityId}.");
                    break;

                // ==================== 5. MILITARY ====================
                case "TrainRegiment":
                    for (int f = 0; f < world.Formations.Count; f++)
                    {
                        var form = world.Formations[f];
                        if (form.KingdomId == polity.KingdomId)
                        {
                            form.TrainingReadiness = Math.Min(1.0f, form.TrainingReadiness + 0.15f);
                            form.Morale = Math.Min(1.0f, form.Morale + 0.10f);
                            form.Cohesion = Math.Min(1.0f, form.Cohesion + 0.10f);
                            world.Formations[f] = form;
                            break;
                        }
                    }
                    world.Chronicle?.RecordEvent(0, InternationalEventType.MilitaryProcurementExecuted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} drilled garrison regiments at settlement #{step.TargetEntityId}.");
                    break;

                // ==================== 6. DIPLOMACY ====================
                case "NegotiateTradeTreaty":
                    world.Chronicle?.RecordEvent(0, InternationalEventType.TreatySigned, polity.KingdomId, step.TargetEntityId, 1, date, 3,
                        $"AI Sovereign #{polity.KingdomId} ratified bilateral commercial treaty reducing transit tariffs.");
                    break;

                case "ProposePeaceAccord":
                    world.Diplomacy?.SignPeace(polity.KingdomId, step.TargetEntityId, date, world.Chronicle);
                    world.Wars?.ConcludeWar(world, null, date, "Ceasefire accord ratified.");
                    break;

                case "ProposeDefensiveAlliance":
                    if (world.Diplomacy != null)
                    {
                        bool alreadyAllied = false;
                        var treaties = world.Diplomacy.Treaties;
                        for (int t = 0; t < treaties.Count; t++)
                        {
                            var tr = treaties[t];
                            if (tr.IsActive && tr.MutualDefense && tr.IsParty(polity.KingdomId) && tr.IsParty(step.TargetEntityId))
                            {
                                tr.SignDate = date; // Renew active pact instead of spawning duplicates
                                alreadyAllied = true;
                                break;
                            }
                        }
                        if (!alreadyAllied)
                        {
                            world.Diplomacy.ProposeTreaty(Game.Simulation.Diplomacy.TreatyType.DefensiveAlliance, polity.KingdomId, step.TargetEntityId, date, 360, true);
                        }
                    }
                    break;

                case "DeclareWarOnRival":
                    world.Diplomacy?.DeclareWar(polity.KingdomId, step.TargetEntityId, date, "Frontier Hegemony & Border Security", world.Chronicle);
                    world.Wars?.BeginWar(world, polity.KingdomId, step.TargetEntityId, date, "Frontier Hegemony & Border Security");
                    break;

                // ==================== 7. SOCIETY & EDUCATION ====================
                case "FundEducation":
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.05f);
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 1,
                        $"AI Sovereign #{polity.KingdomId} endowed scribal education and geometric surveying academy.");
                    break;

                // ==================== 8. LAW & INSTITUTIONS ====================
                case "AppointBureaucraticOfficial":
                case "ReformTaxAdministration":
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.05f);
                    polity.AverageCorruption = Math.Max(0.01f, polity.AverageCorruption - 0.02f);
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} audited tax administration and appointed trusted royal overseer.");
                    break;

                case "CodifyDecrees":
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.06f);
                    polity.Stability = Math.Min(1.0f, polity.Stability + 0.04f);
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} promulgated sacred royal edicts codifying judicial order.");
                    break;

                // ==================== 9. CULTURE & MONUMENTS ====================
                case "SponsorScholarlyArchive":
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.04f);
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 1,
                        $"AI Sovereign #{polity.KingdomId} dedicated new scrolls to the House of Life library archives.");
                    break;

                case "HostReligiousFestival":
                    polity.PublicDiscontent = Math.Max(0.0f, polity.PublicDiscontent - 0.10f);
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.05f);
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 2,
                        $"AI Sovereign #{polity.KingdomId} hosted divine religious festival honoring the eternal gods.");
                    break;

                case "InitiateMonumentProject":
                    polity.Legitimacy = Math.Min(1.0f, polity.Legitimacy + 0.06f);
                    polity.Stability = Math.Min(1.0f, polity.Stability + 0.03f);
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 3,
                        $"AI Sovereign #{polity.KingdomId} laid foundations for monumental temple pylon.");
                    break;

                default:
                    world.Chronicle?.RecordEvent(0, InternationalEventType.ProductionCycleCompleted, polity.KingdomId, step.TargetEntityId, 1, date, 1,
                        $"AI Sovereign #{polity.KingdomId} executed governance edict: {step.ActionName}.");
                    break;
            }
        }

        public void RestoreState(StrategicIntent intent, StrategicPlan plan, HistoricalDate lastEval, int consecutiveBlockedCycles = 0)
        {
            ActiveIntent = intent;
            ActivePlan = plan;
            LastEvaluationDate = lastEval;
            ConsecutiveBlockedCycles = consecutiveBlockedCycles;
        }
    }
}
