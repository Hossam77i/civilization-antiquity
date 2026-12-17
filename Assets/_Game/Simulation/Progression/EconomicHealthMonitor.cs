using System;
using Game.Economy.Agriculture;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.Simulation.Crafts;
using Game.Simulation.World;

namespace Game.Simulation.Progression
{
    public sealed class EconomicHealthSnapshot
    {
        public EconomicHealthLevel HealthLevel { get; set; } = EconomicHealthLevel.Level0_Normal;
        public DistressDriverFlags Drivers { get; set; } = DistressDriverFlags.None;
        public float FoodRunwayDays { get; set; } = 180f;
        public float GranaryTons { get; set; }
        public float TreasuryDeben { get; set; }
        public float Stability01 { get; set; } = 1f;
        public float HousingAdequacy01 { get; set; } = 1f;
        public int StalledWorkshopsCount { get; set; }
        public int ActivePlantedParcels { get; set; }
        public int ConsecutiveDistressDays { get; set; }
        public int LastEvaluatedElapsedDay { get; set; } = -1;
        public bool AssistanceAvailableNow { get; set; }
        public int AssistanceCooldownRemainingDays { get; set; }
    }

    /// <summary>
    /// Monitors real simulation economic health with 0 B steady-state allocations
    /// and delivers bounded, non-exploitable "Royal Relief" assistance when severe distress hits.
    /// Pure C# (0 UnityEngine dependencies).
    /// </summary>
    public static class EconomicHealthMonitor
    {
        public const float AutoEmergencyTriggerDays = 10;
        public const float FoodReliefTargetTons = 80f;
        public const float TreasuryReliefTargetDeben = 100f;
        public const float MaterialReliefTargetTons = 25f;

        /// <summary>
        /// Zero-allocation evaluation reusing state.HealthSnapshot.
        /// </summary>
        public static void Evaluate(SimulationWorld world, GuidedProgressionState state)
        {
            if (world == null || state == null) return;

            var snap = state.HealthSnapshot;
            var polity = world.GetPolity(state.PlayerKingdomId);
            if (polity == null) return;

            var profile = ProgressionCatalog.GetDifficultyProfile(state.Difficulty);
            uint capitalId = polity.CapitalSettlementId > 0 ? polity.CapitalSettlementId : 1u;
            var settlement = world.GetSettlement(capitalId) ?? world.GetSettlement(1);
            var market = world.GetMarket(capitalId);
            var muni = world.Municipalities?.GetMunicipality(capitalId);

            // Compute actual monthly/daily grain consumption from HumanCapitalEngine (0.80kg/day = 0.024t/citizen/month)
            uint totalPop = 0;
            for (int i = 0; i < world.Settlements.Count; i++)
            {
                var s = world.Settlements[i];
                if (s != null && s.KingdomId == state.PlayerKingdomId)
                    totalPop += s.TotalPopulation;
            }
            float estDailyGrainUse = Math.Max(0.25f, (totalPop * 0.024f) / 30f);
            float runwayDays = polity.GranaryGrainTons / estDailyGrainUse;

            int activePlanted = 0;
            for (int i = 0; i < world.Parcels.Count; i++)
            {
                var p = world.Parcels[i];
                if (p.CurrentCropId > 0 && p.GrowthStage != CropGrowthStage.Fallow)
                {
                    var pSett = world.GetSettlement(p.SettlementId);
                    if (pSett == null || pSett.KingdomId == state.PlayerKingdomId)
                        activePlanted++;
                }
            }

            int stalledWs = 0;
            int playerWs = 0;
            for (int i = 0; i < world.Workshops.Count; i++)
            {
                var ws = world.Workshops[i];
                if (ws != null && ws.KingdomId == state.PlayerKingdomId)
                {
                    if (ws.IsPausedByPlayer || ws.IsUnderConstruction) continue;
                    playerWs++;
                    if (ws.OperationalStatus != WorkshopOperationalStatus.Operating)
                        stalledWs++;
                }
            }

            bool storageFull = false;
            if (market != null)
            {
                float mktGrain = market.TryGetRecord(CommodityType.GrainEmmerWheat, out var wg) ? wg.CurrentStock : 0f;
                if (market.StorageCapacityUnits > 10f && mktGrain >= market.StorageCapacityUnits * 0.96f)
                    storageFull = true;
            }
            if (!storageFull && world.Trade?.Storages != null)
            {
                for (int i = 0; i < world.Trade.Storages.Count; i++)
                {
                    var st = world.Trade.Storages[i];
                    if (st != null && st.SettlementId == capitalId && st.CapacityTons > 10f && st.TotalStoredTons >= st.CapacityTons * 0.96f)
                    {
                        storageFull = true;
                        break;
                    }
                }
            }

            float housing01 = settlement?.Workforce?.HousingNeed01 ?? (muni != null ? muni.OverallSanitationIndex : 1f);
            float copper = market != null && market.TryGetRecord(CommodityType.CopperOre, out var cr) ? cr.CurrentStock : 0f;
            float timber = market != null && market.TryGetRecord(CommodityType.CedarTimber, out var tr) ? tr.CurrentStock : 0f;
            float stone = market != null && market.TryGetRecord(CommodityType.LimestoneFlux, out var lr) ? lr.CurrentStock : 0f;

            DistressDriverFlags flags = DistressDriverFlags.None;
            int severeCount = 0;
            int moderateCount = 0;

            float severeGrainFloor = (float)Math.Round(profile.DistressGrainThresholdTons * 0.45f, 1);
            float criticalGrainFloor = (float)Math.Round(profile.DistressGrainThresholdTons * 0.35f, 1);
            float severeSilverFloor = (float)Math.Round(profile.DistressSilverThresholdDeben * 0.30f, 1);
            float criticalSilverFloor = Math.Max(4f, (float)Math.Round(profile.DistressSilverThresholdDeben * 0.15f, 1));

            if (polity.GranaryGrainTons < profile.DistressGrainThresholdTons || runwayDays < 24f)
            {
                flags |= DistressDriverFlags.FoodShortage;
                if (polity.GranaryGrainTons < severeGrainFloor || runwayDays < 12f) severeCount++;
                else moderateCount++;
            }
            if (polity.TreasurySilverDeben < profile.DistressSilverThresholdDeben)
            {
                flags |= DistressDriverFlags.TreasuryBankrupt;
                if (polity.TreasurySilverDeben < severeSilverFloor) severeCount++;
                else moderateCount++;
            }
            if (playerWs > 0 && stalledWs > 0)
            {
                flags |= DistressDriverFlags.BrokenSupplyChain;
                moderateCount++;
            }
            if (copper < 8f && timber < 12f && stone < 12f)
            {
                flags |= DistressDriverFlags.MaterialsDry;
                moderateCount++;
            }
            if (state.IsGuidedChronicle && totalPop < 240)
            {
                flags |= DistressDriverFlags.WorkforceShortage;
                if (totalPop < 140) severeCount++;
                else moderateCount++;
            }
            if (storageFull)
            {
                flags |= DistressDriverFlags.StorageFull;
                moderateCount++;
            }
            if (housing01 < 0.65f)
            {
                flags |= DistressDriverFlags.HousingDeficit;
                moderateCount++;
            }
            if (polity.PublicDiscontent >= 0.45f || polity.Stability < 0.45f)
            {
                flags |= DistressDriverFlags.SevereUnmetNeeds;
                if (polity.PublicDiscontent >= 0.65f || polity.Stability < 0.30f) severeCount++;
                else moderateCount++;
            }
            if (world.Diplomacy?.Relationships != null)
            {
                bool tradeDisrupted = false;
                var rels = world.Diplomacy.Relationships;
                for (int i = 0; i < rels.Count; i++)
                {
                    var rel = rels[i];
                    if (rel != null && (rel.ActorIdA == state.PlayerKingdomId || rel.ActorIdB == state.PlayerKingdomId) &&
                        rel.Hostility > 0.70f && (rel.EconomicInterdependence >= 0.25f || rel.ActorIdA == 3 || rel.ActorIdB == 3))
                    {
                        tradeDisrupted = true;
                        break;
                    }
                }
                if (tradeDisrupted)
                {
                    flags |= DistressDriverFlags.TradeDisruption;
                    moderateCount++;
                }
            }

            EconomicHealthLevel level;
            if (severeCount >= 2 || (severeCount >= 1 && moderateCount >= 1) ||
                polity.GranaryGrainTons < criticalGrainFloor || polity.TreasurySilverDeben < criticalSilverFloor)
            {
                level = EconomicHealthLevel.Level3_EmergencyAssistance;
            }
            else if (severeCount == 1 || moderateCount >= 2)
            {
                level = EconomicHealthLevel.Level2_GuidedRecovery;
            }
            else if (moderateCount >= 1 || flags != DistressDriverFlags.None)
            {
                level = EconomicHealthLevel.Level1_Warning;
            }
            else
            {
                level = EconomicHealthLevel.Level0_Normal;
            }

            int elapsed = (int)world.Clock.TotalDaysElapsed;
            if (level >= EconomicHealthLevel.Level2_GuidedRecovery)
            {
                if (elapsed != snap.LastEvaluatedElapsedDay)
                    snap.ConsecutiveDistressDays++;
            }
            else
            {
                snap.ConsecutiveDistressDays = 0;
            }
            snap.LastEvaluatedElapsedDay = elapsed;

            int sinceLast = state.LastReliefElapsedDay < 0 ? profile.AssistanceCooldownDays : Math.Max(0, elapsed - state.LastReliefElapsedDay);
            int remainingCd = Math.Max(0, profile.AssistanceCooldownDays - sinceLast);

            snap.HealthLevel = level;
            snap.Drivers = flags;
            snap.FoodRunwayDays = runwayDays;
            snap.GranaryTons = polity.GranaryGrainTons;
            snap.TreasuryDeben = polity.TreasurySilverDeben;
            snap.Stability01 = polity.Stability;
            snap.HousingAdequacy01 = housing01;
            snap.StalledWorkshopsCount = stalledWs;
            snap.ActivePlantedParcels = activePlanted;
            snap.AssistanceCooldownRemainingDays = remainingCd;
            snap.AssistanceAvailableNow = level >= EconomicHealthLevel.Level2_GuidedRecovery &&
                                          remainingCd == 0 &&
                                          state.TotalReliefGrantsUsed < state.MaxReliefGrants;

            // Keep recovery tasks synchronized with real distress drivers
            state.SyncRecoveryTasks(flags, level);
        }

        public static bool CanGrantEmergencyAssistance(SimulationWorld world, GuidedProgressionState state, out string reason)
        {
            reason = string.Empty;
            if (world == null || state == null)
            {
                reason = "Simulation state missing.";
                return false;
            }

            Evaluate(world, state);
            var snap = state.HealthSnapshot;

            if (snap.HealthLevel < EconomicHealthLevel.Level2_GuidedRecovery)
            {
                reason = "Kingdom economy is stable; Royal Emergency Relief is reserved for acute shortages or insolvency.";
                return false;
            }

            if (state.TotalReliefGrantsUsed >= state.MaxReliefGrants)
            {
                reason = "Royal Relief Emergency Treasury Fund has been exhausted for this dynasty.";
                return false;
            }

            if (snap.AssistanceCooldownRemainingDays > 0)
            {
                reason = $"Royal Relief convoy is regrouping ({snap.AssistanceCooldownRemainingDays} days cooldown remaining).";
                return false;
            }

            return true;
        }

        public static bool TryGrantEmergencyAssistance(
            SimulationWorld world,
            GuidedProgressionState state,
            bool playerRequested,
            out string summary)
        {
            summary = string.Empty;
            if (!CanGrantEmergencyAssistance(world, state, out string denyReason))
            {
                summary = denyReason;
                return false;
            }

            var polity = world.GetPolity(state.PlayerKingdomId);
            if (polity == null) return false;
            uint capitalId = polity.CapitalSettlementId > 0 ? polity.CapitalSettlementId : 1u;
            var market = world.GetMarket(capitalId);
            var snap = state.HealthSnapshot;

            var profile = ProgressionCatalog.GetDifficultyProfile(state.Difficulty);
            float scale = profile.RewardMultiplier;
            float foodTarget = (float)Math.Round(FoodReliefTargetTons * scale, 1);
            float maxFoodGrant = (float)Math.Round(55f * scale, 1);
            float silverTarget = (float)Math.Round(TreasuryReliefTargetDeben * scale, 1);
            float maxSilverGrant = (float)Math.Round(75f * scale, 1);
            float matTarget = (float)Math.Round(MaterialReliefTargetTons * scale, 1);

            // Survival-floor relief ONLY (tops up deficits modestly, scaled by DifficultyProfile, so it can never be farmed above survival levels)
            float grainAdded = 0f;
            float silverAdded = 0f;
            float materialsAdded = 0f;
            bool discontentReduced = false;
            bool stabilityRaised = false;
            bool storageExpanded = false;

            if ((snap.Drivers & DistressDriverFlags.FoodShortage) != 0 && polity.GranaryGrainTons < foodTarget)
            {
                grainAdded = (float)Math.Round(Math.Min(maxFoodGrant, foodTarget - polity.GranaryGrainTons), 1);
                polity.GranaryGrainTons += grainAdded;
            }

            if ((snap.Drivers & DistressDriverFlags.TreasuryBankrupt) != 0 && polity.TreasurySilverDeben < silverTarget)
            {
                silverAdded = (float)Math.Round(Math.Min(maxSilverGrant, silverTarget - polity.TreasurySilverDeben), 1);
                polity.TreasurySilverDeben += silverAdded;
            }

            if ((snap.Drivers & (DistressDriverFlags.MaterialsDry | DistressDriverFlags.BrokenSupplyChain)) != 0 && market != null)
            {
                if (market.TryGetRecord(CommodityType.CopperOre, out var cr) && cr.CurrentStock < matTarget)
                {
                    float addCopper = (float)Math.Round(matTarget - cr.CurrentStock, 1);
                    cr.CurrentStock += addCopper;
                    market.UpdateRecord(cr);
                    materialsAdded += addCopper;
                }
                if (market.TryGetRecord(CommodityType.CedarTimber, out var tr) && tr.CurrentStock < matTarget)
                {
                    float addTimber = (float)Math.Round(matTarget - tr.CurrentStock, 1);
                    tr.CurrentStock += addTimber;
                    market.UpdateRecord(tr);
                    materialsAdded += addTimber;
                }
            }

            // If triggered under general distress (workforce/unrest/housing) without specific sub-flag deficits, provide modest stabilization
            if (grainAdded <= 0.1f && silverAdded <= 0.1f && materialsAdded <= 0.1f)
            {
                float fallbackSilverTarget = (float)Math.Round(120f * scale, 1);
                float fallbackFoodTarget = (float)Math.Round(90f * scale, 1);
                if (polity.TreasurySilverDeben < fallbackSilverTarget)
                {
                    silverAdded = (float)Math.Round(Math.Min(55f * scale, fallbackSilverTarget - polity.TreasurySilverDeben), 1);
                    polity.TreasurySilverDeben += silverAdded;
                }
                if (polity.GranaryGrainTons < fallbackFoodTarget)
                {
                    grainAdded = (float)Math.Round(Math.Min(35f * scale, fallbackFoodTarget - polity.GranaryGrainTons), 1);
                    polity.GranaryGrainTons += grainAdded;
                }
            }

            if (polity.PublicDiscontent > 0.25f)
            {
                polity.PublicDiscontent = Math.Max(0.15f, polity.PublicDiscontent - 0.10f);
                discontentReduced = true;
            }
            if (polity.Stability < 0.60f)
            {
                polity.Stability = Math.Min(0.65f, polity.Stability + 0.08f);
                stabilityRaised = true;
            }

            // Also restore market & storage facility pressure if StorageFull triggered distress
            if ((snap.Drivers & DistressDriverFlags.StorageFull) != 0)
            {
                if (market != null)
                {
                    market.StorageCapacityUnits += 400f;
                    storageExpanded = true;
                }
                if (world.Trade?.Storages != null)
                {
                    for (int i = 0; i < world.Trade.Storages.Count; i++)
                    {
                        var st = world.Trade.Storages[i];
                        if (st != null && st.SettlementId == capitalId && st.CapacityTons > 10f && st.TotalStoredTons >= st.CapacityTons * 0.96f)
                        {
                            st.CapacityTons += 300f;
                            st.IsOperational = true;
                            storageExpanded = true;
                        }
                    }
                }
            }

            // Guard against 0-benefit relief charge burn when no acute deficit actually received aid
            if (grainAdded <= 0.1f && silverAdded <= 0.1f && materialsAdded <= 0.1f &&
                !discontentReduced && !stabilityRaised && !storageExpanded)
            {
                summary = "No acute resource, storage, or public-order deficit requires Royal Relief at this time.";
                return false;
            }

            state.TotalReliefGrantsUsed++;
            state.LastReliefElapsedDay = (int)world.Clock.TotalDaysElapsed;
            state.UnlockFeature(FeatureUnlockId.EmergencyAssistance);

            summary = playerRequested
                ? $"Royal Relief Dispatch #{state.TotalReliefGrantsUsed}/{state.MaxReliefGrants}: +{grainAdded:F0}t Grain, +{silverAdded:F0} Deben, +{materialsAdded:F0}t Ore/Timber."
                : $"Emergency Nomarch Caravan Arrived: +{grainAdded:F0}t Grain, +{silverAdded:F0} Deben delivered to prevent collapse.";

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.AidReliefDelivered,
                state.PlayerKingdomId,
                state.PlayerKingdomId,
                (ushort)capitalId,
                world.Clock.CurrentDate,
                2,
                summary);

            state.EnqueueNotification(new ProgressionNotificationRecord
            {
                IsRecoveryNotice = true,
                ChapterIndex = state.CurrentChapterIndex,
                TitleKey = "prog.relief.delivered_title",
                TitleFallback = "Royal Emergency Relief Delivered",
                BodyFallback = summary,
                OccurredDate = world.Clock.CurrentDate
            });

            Evaluate(world, state);
            return true;
        }
    }
}
