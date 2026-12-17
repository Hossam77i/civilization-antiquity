using System;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.World;

namespace Game.Simulation.Progression
{
    public enum PlayerActionSignal : byte
    {
        None = 0,
        SowedEmmerWheat = 1,
        SowedBarley = 2,
        IrrigatedBasin = 3,
        ExpandedGranary = 4,
        BuiltHousing = 5,
        SupportedFoundry = 6,
        CharteredMarket = 7,
        DispatchedTrade = 8,
        IssuedFiscalEdict = 9,
        CharteredSchool = 10,
        AdoptedTechnology = 11,
        FoundedTemple = 12,
        SponsoredFestival = 13,
        SentDiplomaticEnvoyOrGift = 14,
        SignedTreaty = 15,
        RecruitedSoldiers = 16,
        DrilledRegiment = 17,
        FortifiedCamp = 18,
        FundedMonument = 19
    }

    /// <summary>
    /// Deterministic daily evaluation engine for the 12-chapter Guided Chronicle,
    /// automatic early-action recognition, idempotent reward progression,
    /// and automatic Level 3 famine/bankruptcy relief protection.
    /// Zero allocations in steady-state daily execution (0 UnityEngine dependencies).
    /// </summary>
    public static class GuidedProgressionEngine
    {
        public static void RecordPlayerAction(SimulationWorld world, PlayerActionSignal signal)
        {
            if (world?.Progression == null || signal == PlayerActionSignal.None) return;
            var c = world.Progression.Counters;
            switch (signal)
            {
                case PlayerActionSignal.SowedEmmerWheat: c.CropsSownCount++; break;
                case PlayerActionSignal.SowedBarley: c.CropsSownCount++; c.BarleySownCount++; break;
                case PlayerActionSignal.IrrigatedBasin: c.ParcelsIrrigatedCount++; break;
                case PlayerActionSignal.ExpandedGranary: c.GranariesExpandedCount++; break;
                case PlayerActionSignal.BuiltHousing: c.HousingBuiltCount++; break;
                case PlayerActionSignal.SupportedFoundry: c.WorkshopsSupportedCount++; break;
                case PlayerActionSignal.CharteredMarket: c.MarketsCharteredCount++; break;
                case PlayerActionSignal.DispatchedTrade: c.TradeDispatchesCount++; break;
                case PlayerActionSignal.IssuedFiscalEdict: c.FiscalEdictsCount++; break;
                case PlayerActionSignal.CharteredSchool: c.SchoolsCharteredCount++; break;
                case PlayerActionSignal.AdoptedTechnology: c.TechsAdoptedCount++; break;
                case PlayerActionSignal.FoundedTemple: c.TemplesFoundedCount++; break;
                case PlayerActionSignal.SponsoredFestival: c.FestivalsHeldCount++; break;
                case PlayerActionSignal.SentDiplomaticEnvoyOrGift: c.DiplomaticActionsCount++; break;
                case PlayerActionSignal.SignedTreaty: c.TreatiesSignedCount++; c.DiplomaticActionsCount++; break;
                case PlayerActionSignal.RecruitedSoldiers: c.SoldiersRecruitedCount++; break;
                case PlayerActionSignal.DrilledRegiment: c.RegimentsDrilledCount++; break;
                case PlayerActionSignal.FortifiedCamp: c.CampsFortifiedCount++; break;
                case PlayerActionSignal.FundedMonument: c.MonumentsFundedCount++; break;
            }

            // Re-evaluate immediately so UI reflects real progression without waiting for next day tick
            EvaluateStep(world, allowAutoRelief: false);
        }

        /// <summary>
        /// Called once per simulation day from SimulationWorld.StepDay().
        /// Steady-state path must remain allocation-free (< 256 B/day).
        /// </summary>
        public static void StepDaily(SimulationWorld world)
        {
            if (world?.Progression == null) return;
            EvaluateStep(world, allowAutoRelief: true);
        }

        public static void EvaluateStep(SimulationWorld world, bool allowAutoRelief)
        {
            var state = world.Progression;
            if (state == null) return;

            // 1. Evaluate real economic health every day (0 alloc)
            EconomicHealthMonitor.Evaluate(world, state);

            // 2. If sustained Level 3 emergency persists unmitigated & relief charges remain, deliver survival convoy
            if (allowAutoRelief &&
                state.IsGuidedChronicle &&
                state.HealthSnapshot.HealthLevel == EconomicHealthLevel.Level3_EmergencyAssistance &&
                state.HealthSnapshot.ConsecutiveDistressDays >= EconomicHealthMonitor.AutoEmergencyTriggerDays &&
                state.HealthSnapshot.AssistanceAvailableNow)
            {
                EconomicHealthMonitor.TryGrantEmergencyAssistance(world, state, playerRequested: false, out _);
            }

            if (!state.IsGuidedChronicle)
            {
                return;
            }

            // 3 & 4. Iterative pass (bounded, 0 alloc): activate prerequisites, evaluate progress, commit auto-claims,
            // and unlock downstream dependents immediately when an early natural action completes a chain.
            byte highestActiveChapter = 1;
            int claimedPrimaryCount = 0;
            int totalPrimaryCount = 0;

            bool progressedAny = true;
            for (int pass = 0; pass < 4 && progressedAny; pass++)
            {
                progressedAny = false;
                claimedPrimaryCount = 0;
                totalPrimaryCount = 0;

                for (int i = 0; i < state.TaskStates.Count; i++)
                {
                    var runtime = state.TaskStates[i];
                    if (runtime.Status != ProgressionTaskStatus.Locked) continue;

                    var def = ProgressionCatalog.FindTask(runtime.TaskId);
                    if (def == null) continue;

                    if (def.Category == ProgressionTaskCategory.Recovery)
                    {
                        if (runtime.IsRecoveryActive) runtime.Status = ProgressionTaskStatus.Active;
                        continue;
                    }

                    if (string.IsNullOrEmpty(def.PrerequisiteTaskId))
                    {
                        runtime.Status = ProgressionTaskStatus.Active;
                        progressedAny = true;
                    }
                    else
                    {
                        var pre = state.FindTaskRuntime(def.PrerequisiteTaskId);
                        if (pre != null && (pre.Status == ProgressionTaskStatus.Completed || pre.Status == ProgressionTaskStatus.Claimed))
                        {
                            runtime.Status = ProgressionTaskStatus.Active;
                            if (def.RequiredFeatureForAction != FeatureUnlockId.None)
                                state.UnlockFeature(def.RequiredFeatureForAction);
                            progressedAny = true;
                        }
                    }
                }

                for (int i = 0; i < state.TaskStates.Count; i++)
                {
                    var runtime = state.TaskStates[i];
                    var def = ProgressionCatalog.FindTask(runtime.TaskId);
                    if (def == null) continue;

                    if (def.Category == ProgressionTaskCategory.Primary)
                    {
                        totalPrimaryCount++;
                        if (runtime.Status == ProgressionTaskStatus.Claimed) claimedPrimaryCount++;
                    }

                    if (runtime.Status == ProgressionTaskStatus.Active ||
                        (def.Category != ProgressionTaskCategory.Recovery && runtime.Status == ProgressionTaskStatus.Locked && def.ChapterIndex <= state.CurrentChapterIndex + 1))
                    {
                        float metric = EvaluateTaskMetric(world, state, def.TaskId);
                        runtime.CurrentValue = metric;
                        runtime.Progress01 = def.TargetValue > 0.0001f ? Math.Clamp(metric / def.TargetValue, 0f, 1f) : (metric >= 1f ? 1f : 0f);

                        if (runtime.Status == ProgressionTaskStatus.Active && metric >= def.TargetValue)
                        {
                            // Prevent same-tick stacking of recovery bonuses (e.g. rec_treasury_relief / rec_food_emergency)
                            // on top of Royal Emergency Relief granted on the exact same elapsed day.
                            bool blockedSameTickRelief =
                                def.Category == ProgressionTaskCategory.Recovery &&
                                state.LastReliefElapsedDay == (int)world.Clock.TotalDaysElapsed;

                            if (!blockedSameTickRelief)
                            {
                                runtime.Status = ProgressionTaskStatus.Completed;
                                runtime.Progress01 = 1f;
                                runtime.CompletedElapsedDay = (int)world.Clock.TotalDaysElapsed;
                                if (def.Category == ProgressionTaskCategory.Recovery)
                                    runtime.IsRecoveryActive = false;
                                progressedAny = true;
                            }
                        }
                    }

                    // Commit transactional reward if AutoClaimOnComplete is enabled (or unlock next tasks)
                    if (runtime.Status == ProgressionTaskStatus.Completed && state.AutoClaimOnComplete)
                    {
                        if (RewardDeliveryService.TryCommitTaskReward(world, state, def, out _, out _))
                        {
                            runtime.Status = ProgressionTaskStatus.Claimed;
                            if (def.Category == ProgressionTaskCategory.Primary) claimedPrimaryCount++;
                            progressedAny = true;
                        }
                    }

                    if (def.Category == ProgressionTaskCategory.Primary &&
                        (runtime.Status == ProgressionTaskStatus.Active || runtime.Status == ProgressionTaskStatus.Completed))
                    {
                        if (def.ChapterIndex > highestActiveChapter)
                            highestActiveChapter = def.ChapterIndex;
                    }
                }
            }

            // Reset any dormant recovery tasks whose distress driver cleared without meeting the recovery completion target
            for (int i = 0; i < state.TaskStates.Count; i++)
            {
                var rt = state.TaskStates[i];
                if (rt.Category == ProgressionTaskCategory.Recovery &&
                    !rt.IsRecoveryActive &&
                    rt.Status == ProgressionTaskStatus.Active)
                {
                    rt.Status = ProgressionTaskStatus.Locked;
                    rt.CurrentValue = 0f;
                    rt.Progress01 = 0f;
                }
            }

            if (highestActiveChapter > state.CurrentChapterIndex)
            {
                state.CurrentChapterIndex = highestActiveChapter;
                var ch = highestActiveChapter >= 1 && highestActiveChapter <= ProgressionCatalog.Chapters.Count
                    ? ProgressionCatalog.Chapters[highestActiveChapter - 1]
                    : null;
                if (ch != null)
                {
                    state.EnqueueNotification(new ProgressionNotificationRecord
                    {
                        IsChapterTransition = true,
                        ChapterIndex = ch.ChapterIndex,
                        TitleKey = ch.TitleKey,
                        TitleFallback = ch.TitleFallback,
                        BodyFallback = ch.SubtitleFallback,
                        OccurredDate = world.Clock.CurrentDate
                    });
                }
            }

            if (totalPrimaryCount > 0 && claimedPrimaryCount >= totalPrimaryCount && !state.ChronicleCompleted)
            {
                state.ChronicleCompleted = true;
                state.CurrentChapterIndex = 12;
                state.UnlockAllFeaturesAndLexicon();
                world.Chronicle?.RecordEvent(
                    0,
                    InternationalEventType.ProjectMilestoneReached,
                    state.PlayerKingdomId,
                    state.PlayerKingdomId,
                    1,
                    world.Clock.CurrentDate,
                    1,
                    "All 12 Chapters of the Bronze Age Nile Chronicle completed! Sovereign Civilization Era achieved.");
            }
        }

        private static float EvaluateTaskMetric(SimulationWorld world, GuidedProgressionState state, string taskId)
        {
            var polity = world.GetPolity(state.PlayerKingdomId);
            if (polity == null) return 0f;

            uint capId = polity.CapitalSettlementId > 0 ? polity.CapitalSettlementId : 1u;
            var settlement = world.GetSettlement(capId) ?? world.GetSettlement(1);
            var market = world.GetMarket(capId);
            var c = state.Counters;

            switch (taskId)
            {
                case "t1_observe_realm":
                    return world.Clock.TotalDaysElapsed >= 1 ? 1f : 0f;

                case "t1_sow_first_field":
                    if (c.CropsSownCount >= 1) return 1f;
                    return CountPlantedParcels(world, state.PlayerKingdomId) >= 1 ? 1f : 0f;

                case "t2_cultivate_two_fields":
                    return CountPlantedParcels(world, state.PlayerKingdomId);

                case "t2_irrigate_basin":
                    for (int i = 0; i < world.Parcels.Count; i++)
                    {
                        var p = world.Parcels[i];
                        var ps = world.GetSettlement(p.SettlementId);
                        if ((p.SettlementId == capId || (ps != null && ps.KingdomId == state.PlayerKingdomId)) &&
                            p.IrrigationAccess >= IrrigationAccessLevel.CanalDitchNetwork)
                        {
                            return 1f;
                        }
                    }
                    return 0f;

                case "t2_expand_granary":
                    if (c.GranariesExpandedCount >= 1) return 1f;
                    if (world.Trade?.Storages != null)
                    {
                        for (int i = 0; i < world.Trade.Storages.Count; i++)
                            if (world.Trade.Storages[i].SettlementId == capId && world.Trade.Storages[i].CapacityTons >= 800f)
                                return 1f;
                    }
                    return 0f;

                case "opt_barley_resilience":
                    if (c.BarleySownCount >= 1) return 1f;
                    for (int i = 0; i < world.Parcels.Count; i++)
                        if (world.Parcels[i].CurrentCropId == 2) return 1f;
                    return 0f;

                case "t3_build_housing":
                {
                    var muni = world.Municipalities?.GetMunicipality(capId);
                    if (muni != null)
                    {
                        int resCount = 0;
                        uint resCap = 0;
                        bool upgradedRes = false;
                        for (int i = 0; i < muni.Districts.Count; i++)
                        {
                            var d = muni.Districts[i];
                            if (d != null && d.DistrictType == Game.Civics.UrbanDistrictType.Residential)
                            {
                                resCount++;
                                resCap += d.HousingCapacity;
                                if (d.Level >= 2) upgradedRes = true;
                            }
                        }
                        if (resCount >= 2 || upgradedRes || resCap >= 700u) return 1f;
                        if (c.HousingBuiltCount >= 1 && resCount >= 1 && resCap > 580u) return 1f;
                    }
                    return 0f;
                }

                case "t3_grow_population":
                    return settlement?.TotalPopulation ?? 0u;

                case "t4_operate_foundry":
                {
                    if (c.WorkshopsSupportedCount >= 1) return 1f;
                    float tools = market != null && market.TryGetRecord(CommodityType.BronzeTools, out var bt) ? bt.CurrentStock : 0f;
                    float ingots = market != null && market.TryGetRecord(CommodityType.BronzeIngot, out var bi) ? bi.CurrentStock : 0f;
                    return (tools >= 15f || ingots >= 25f) ? 1f : 0f;
                }

                case "t4_material_stockpile":
                {
                    float timber = market != null && market.TryGetRecord(CommodityType.CedarTimber, out var ct) ? Math.Min(ct.CurrentStock, 45f) : 0f;
                    float stone = market != null && market.TryGetRecord(CommodityType.LimestoneFlux, out var ls) ? Math.Min(ls.CurrentStock, 45f) : 0f;
                    return timber + stone;
                }

                case "t5_charter_market":
                    if (c.MarketsCharteredCount >= 1) return 1f;
                    return (market != null && market.StorageCapacityUnits >= 3500f) ? 1f : 0f;

                case "t5_first_trade":
                    return c.TradeDispatchesCount >= 1 ? 1f : 0f;

                case "t6_public_order":
                    return (polity.Stability >= 0.68f && polity.GranaryGrainTons >= 120f && polity.PublicDiscontent <= 0.35f) ? 1f : 0f;

                case "t6_fiscal_edict":
                    return c.FiscalEdictsCount >= 1 ? 1f : 0f;

                case "t7_charter_school":
                    if (c.SchoolsCharteredCount >= 1) return 1f;
                    if (world.Institutions != null)
                    {
                        for (int i = 0; i < world.Institutions.Count; i++)
                            if (world.Institutions[i].KingdomId == state.PlayerKingdomId &&
                                world.Institutions[i].Category == Game.Simulation.Government.InstitutionCategory.ScribalChanceryAndArchives)
                                return 1f;
                    }
                    return 0f;

                case "t7_adopt_first_tech":
                    return CountAdoptedTechs(world, state.PlayerKingdomId);

                case "opt_sothic_calendar":
                    return (settlement?.Workforce?.EducationLiteracyRate01 ?? 0f) * 100f;

                case "t8_found_temple":
                    if (c.TemplesFoundedCount >= 1) return 1f;
                    if (world.Culture?.SettlementCultureList != null)
                    {
                        for (int i = 0; i < world.Culture.SettlementCultureList.Count; i++)
                        {
                            var sc = world.Culture.SettlementCultureList[i];
                            if (sc != null && sc.SettlementId == capId && sc.Institutions.Count >= 1)
                                return 1f;
                        }
                    }
                    return 0f;

                case "t8_hold_festival":
                    return c.FestivalsHeldCount >= 1 ? 1f : 0f;

                case "t9_send_envoy":
                    return c.DiplomaticActionsCount >= 1 ? 1f : 0f;

                case "t9_trade_accord":
                {
                    bool hasAccord = false;
                    if (world.Diplomacy?.Treaties != null)
                    {
                        for (int i = 0; i < world.Diplomacy.Treaties.Count; i++)
                        {
                            var tr = world.Diplomacy.Treaties[i];
                            if (tr != null && tr.IsActive &&
                                tr.Type == Game.Simulation.Diplomacy.TreatyType.BilateralTradeAgreement &&
                                (tr.SignatoryA == state.PlayerKingdomId || tr.SignatoryB == state.PlayerKingdomId))
                            {
                                hasAccord = true;
                                break;
                            }
                        }
                    }
                    return (hasAccord && c.TradeDispatchesCount >= 2) ? 1f : 0f;
                }

                case "t10_recruit_guards":
                    return CountKingdomSoldiers(world, state.PlayerKingdomId);

                case "t10_fortify_and_drill":
                {
                    float bestReadiness = 0f;
                    for (int i = 0; i < world.Formations.Count; i++)
                        if (world.Formations[i].KingdomId == state.PlayerKingdomId && world.Formations[i].TrainingReadiness > bestReadiness)
                            bestReadiness = world.Formations[i].TrainingReadiness;
                    return (bestReadiness >= 0.70f && c.CampsFortifiedCount >= 1 && c.RegimentsDrilledCount >= 1) ? 1f : 0f;
                }

                case "t11_diversify_economy":
                {
                    uint pop = settlement?.TotalPopulation ?? 0u;
                    int opWs = 0;
                    for (int i = 0; i < world.Workshops.Count; i++)
                        if (world.Workshops[i].KingdomId == state.PlayerKingdomId && world.Workshops[i].OperationalStatus == WorkshopOperationalStatus.Operating)
                            opWs++;
                    if (pop >= 700 && opWs >= 2 && polity.GranaryGrainTons >= 180f) return 700f;
                    return Math.Min(pop, 699u);
                }

                case "t11_research_mastery":
                    return CountAdoptedTechs(world, state.PlayerKingdomId);

                case "opt_surplus_vault":
                    return (polity.GranaryGrainTons >= 400f && polity.TreasurySilverDeben >= 400f) ? 1f : 0f;

                case "t12_build_monument":
                    if (c.MonumentsFundedCount >= 1) return 1f;
                    if (world.Monuments?.Projects != null)
                    {
                        for (int i = 0; i < world.Monuments.Projects.Count; i++)
                        {
                            var mp = world.Monuments.Projects[i];
                            if (mp != null && mp.KingdomId == state.PlayerKingdomId &&
                                mp.Category != Game.Simulation.Monuments.MonumentCategory.Urban &&
                                mp.TotalProgress >= 0.45f)
                            {
                                return 1f;
                            }
                        }
                    }
                    return 0f;

                case "t12_crown_sovereignty":
                {
                    uint pop = settlement?.TotalPopulation ?? 0u;
                    uint soldiers = CountKingdomSoldiers(world, state.PlayerKingdomId);
                    bool ok = pop >= 850 && polity.TreasurySilverDeben >= 350f && polity.Stability >= 0.70f && soldiers >= 75;
                    return ok ? 1f : 0f;
                }

                // Recovery Tasks
                case "rec_food_emergency":
                    return polity.GranaryGrainTons;

                case "rec_treasury_relief":
                    return polity.TreasurySilverDeben;

                case "rec_repair_supply":
                {
                    int stalled = 0;
                    for (int i = 0; i < world.Workshops.Count; i++)
                    {
                        var ws = world.Workshops[i];
                        if (ws != null && ws.KingdomId == state.PlayerKingdomId &&
                            !ws.IsPausedByPlayer && !ws.IsUnderConstruction &&
                            ws.OperationalStatus != WorkshopOperationalStatus.Operating)
                        {
                            stalled++;
                        }
                    }
                    return stalled == 0 ? 1f : 0f;
                }

                case "rec_civic_unrest":
                    return (1f - polity.PublicDiscontent) * 100f;

                default:
                    return 0f;
            }
        }

        private static int CountPlantedParcels(SimulationWorld world, uint playerKingdomId)
        {
            int count = 0;
            for (int i = 0; i < world.Parcels.Count; i++)
            {
                var p = world.Parcels[i];
                if (p.CurrentCropId > 0 && p.GrowthStage != CropGrowthStage.Fallow)
                {
                    var s = world.GetSettlement(p.SettlementId);
                    if (s == null || s.KingdomId == playerKingdomId)
                        count++;
                }
            }
            return count;
        }

        private static int CountAdoptedTechs(SimulationWorld world, uint kingdomId)
        {
            int count = 0;
            for (int i = 0; i < world.Technologies.Count; i++)
            {
                var t = world.Technologies[i];
                if (t != null && t.KingdomId == kingdomId && t.CanManufacture)
                    count++;
            }
            return count;
        }

        private static uint CountKingdomSoldiers(SimulationWorld world, uint kingdomId)
        {
            uint total = 0;
            for (int i = 0; i < world.Formations.Count; i++)
            {
                var f = world.Formations[i];
                if (f != null && f.KingdomId == kingdomId)
                    total += f.TotalHeadcount;
            }
            return total;
        }
    }
}
