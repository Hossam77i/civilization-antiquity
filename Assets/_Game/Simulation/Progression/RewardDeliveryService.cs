using System;
using System.Collections.Generic;
using Game.Economy.Commerce;
using Game.International.Chronicle;
using Game.International.Labor;
using Game.Simulation.Population;
using Game.Simulation.World;
using Game.Time;

namespace Game.Simulation.Progression
{
    public sealed class RewardReceipt
    {
        public string TransactionId { get; set; } = string.Empty;
        public string TaskId { get; set; } = string.Empty;
        public float SilverGranted { get; set; }
        public float GrainGrantedTons { get; set; }
        public float OverflowConvertedToSilver { get; set; }
        public float SecondaryCommodityGranted { get; set; }
        public CommodityType SecondaryCommodity { get; set; }
        public ushort CitizensAdded { get; set; }
        public FeatureUnlockId FeatureUnlocked { get; set; }
        public string LexiconTermUnlocked { get; set; } = string.Empty;
        public string MilestoneKey { get; set; } = string.Empty;
        public HistoricalDate GrantedDate { get; set; }
    }

    public sealed class ProgressionNotificationRecord
    {
        public bool IsChapterTransition { get; set; }
        public bool IsRecoveryNotice { get; set; }
        public byte ChapterIndex { get; set; }
        public string TitleKey { get; set; } = string.Empty;
        public string TitleFallback { get; set; } = string.Empty;
        public string BodyFallback { get; set; } = string.Empty;
        public string UnlockSummary { get; set; } = string.Empty;
        public FeatureUnlockId UnlockedFeature { get; set; }
        public HistoricalDate OccurredDate { get; set; }
    }

    /// <summary>
    /// Authoritative, idempotent transactional reward processor.
    /// Enforces exact-once delivery via stable transaction IDs, respects physical storage capacity
    /// with deterministic overflow conversion, and preserves 9-role workforce conservation.
    /// Pure C# (0 UnityEngine dependencies).
    /// </summary>
    public static class RewardDeliveryService
    {
        public const float DefaultCrownGranaryCapTons = 6000f;
        public const float GrainOverflowDebenPerTon = 0.75f;

        public static string BuildTaskTransactionId(string taskId) => $"txn_task_{taskId}";

        public static bool TryCommitTaskReward(
            SimulationWorld world,
            GuidedProgressionState state,
            ProgressionTaskDefinition def,
            out RewardReceipt receipt,
            out string rejectionReason)
        {
            receipt = null;
            rejectionReason = string.Empty;

            if (world == null || state == null || def == null)
            {
                rejectionReason = "Missing world, progression state, or task definition.";
                return false;
            }

            string txnId = BuildTaskTransactionId(def.TaskId);
            if (state.HasCommittedTransaction(txnId))
            {
                rejectionReason = $"Reward transaction '{txnId}' already committed.";
                return false;
            }

            var polity = world.GetPolity(state.PlayerKingdomId);
            if (polity == null)
            {
                rejectionReason = $"Player kingdom #{state.PlayerKingdomId} does not exist.";
                return false;
            }

            var settlement = world.GetSettlement(polity.CapitalSettlementId) ?? world.GetSettlement(1);
            var reward = def.Reward ?? new ProgressionRewardSpec();
            var profile = ProgressionCatalog.GetDifficultyProfile(state.Difficulty);

            // Bounded state-aware scaling: gentle emergency lift during severe food stress,
            // modulated by DifficultyProfile without creating runaway inflation.
            float foodNeedScale = (polity.GranaryGrainTons < 50f && reward.GrainTons > 0f) ? 1.20f : 1.00f;
            float rewardScale = profile.RewardMultiplier;

            float silverToGrant = (float)Math.Round(reward.SilverDeben * rewardScale, 1);
            float rawGrain = (float)Math.Round(reward.GrainTons * rewardScale * foodNeedScale, 1);
            float grainStored = 0f;
            float overflowSilver = 0f;

            // Storage capacity awareness for Granary
            float granaryMaxCap = DefaultCrownGranaryCapTons;
            if (world.Trade?.Storages != null)
            {
                float explicitCap = 0f;
                for (int i = 0; i < world.Trade.Storages.Count; i++)
                {
                    var st = world.Trade.Storages[i];
                    if (st != null && st.SettlementId == (settlement?.SettlementId ?? 1))
                        explicitCap += st.CapacityTons;
                }
                if (explicitCap > 0f) granaryMaxCap = Math.Max(1500f, explicitCap * 2.0f);
            }

            if (rawGrain > 0f)
            {
                float headroom = Math.Max(0f, granaryMaxCap - polity.GranaryGrainTons);
                grainStored = Math.Min(rawGrain, headroom);
                float overflowTons = rawGrain - grainStored;
                if (overflowTons > 0.05f && world.Trade?.Storages != null)
                {
                    for (int i = 0; i < world.Trade.Storages.Count && overflowTons > 0.05f; i++)
                    {
                        var st = world.Trade.Storages[i];
                        if (st != null && st.IsOperational && st.SettlementId == (settlement?.SettlementId ?? 1))
                        {
                            float free = st.AvailableCapacityTons;
                            float put = Math.Min(overflowTons, free);
                            if (put > 0f)
                            {
                                float actuallyStored = st.AddStock(CommodityType.GrainEmmerWheat, put);
                                grainStored += actuallyStored;
                                overflowTons -= actuallyStored;
                            }
                        }
                    }
                }

                if (overflowTons > 0.05f)
                {
                    overflowSilver = (float)Math.Round(overflowTons * GrainOverflowDebenPerTon, 1);
                }

                polity.GranaryGrainTons += Math.Min(rawGrain, headroom);
            }

            // Secondary commodity grant into capital market with operational storage & silver overflow fallback
            float grantedSecondary = 0f;
            if (reward.SecondaryCommodityTons > 0f && settlement != null)
            {
                float rawSecondary = (float)Math.Round(reward.SecondaryCommodityTons * rewardScale, 1);
                float secOverflow = 0f;
                float secBasePrice = 4f;
                var mkt = world.GetMarket(settlement.SettlementId);
                if (mkt != null)
                {
                    if (mkt.TryGetRecord(reward.SecondaryCommodity, out var rec))
                    {
                        secBasePrice = Math.Max(1f, rec.BaselinePrice);
                        float room = Math.Max(0f, mkt.StorageCapacityUnits - rec.CurrentStock);
                        float addAmt = Math.Min(rawSecondary, room);
                        rec.CurrentStock += addAmt;
                        mkt.UpdateRecord(rec);
                        grantedSecondary = addAmt;
                        secOverflow = rawSecondary - addAmt;
                    }
                    else
                    {
                        float cap = Math.Max(0f, mkt.StorageCapacityUnits);
                        float initialStock = Math.Min(rawSecondary, cap);
                        mkt.RegisterCommodity(new CommodityMarketRecord
                        {
                            Commodity = reward.SecondaryCommodity,
                            CurrentStock = initialStock,
                            DailySupply = 4f,
                            DailyDemand = 3f,
                            BaselinePrice = secBasePrice,
                            ElasticityExponent = 1.2f,
                            LastSpotPrice = secBasePrice
                        });
                        grantedSecondary = initialStock;
                        secOverflow = rawSecondary - initialStock;
                    }
                }
                else
                {
                    secOverflow = rawSecondary;
                }

                if (secOverflow > 0.05f && world.Trade?.Storages != null)
                {
                    for (int i = 0; i < world.Trade.Storages.Count && secOverflow > 0.05f; i++)
                    {
                        var st = world.Trade.Storages[i];
                        if (st != null && st.IsOperational && st.SettlementId == settlement.SettlementId)
                        {
                            float free = st.AvailableCapacityTons;
                            float put = Math.Min(secOverflow, free);
                            if (put > 0f)
                            {
                                float actuallyStored = st.AddStock(reward.SecondaryCommodity, put);
                                grantedSecondary += actuallyStored;
                                secOverflow -= actuallyStored;
                            }
                        }
                    }
                }

                if (secOverflow > 0.05f)
                {
                    overflowSilver += (float)Math.Round(secOverflow * secBasePrice * 0.50f, 1);
                }
            }

            polity.TreasurySilverDeben += silverToGrant + overflowSilver;

            // Granary storage expansion reward
            if (reward.GranaryStorageCapacityDelta > 0f && world.Trade?.Storages != null)
            {
                Game.Simulation.Trade.StorageFacility targetStorage = null;
                for (int i = 0; i < world.Trade.Storages.Count; i++)
                {
                    var st = world.Trade.Storages[i];
                    if (st != null && st.SettlementId == (settlement?.SettlementId ?? 1))
                    {
                        if (st.IsOperational && st.Type == Game.Simulation.Trade.StorageFacilityType.RoyalGranary)
                        {
                            targetStorage = st;
                            break;
                        }
                        if (targetStorage == null) targetStorage = st;
                    }
                }
                if (targetStorage != null)
                {
                    targetStorage.CapacityTons += reward.GranaryStorageCapacityDelta;
                }
            }

            // Persist earned literacy bonus before workforce reconciliation so ReconcileWorkforceAllocations retains it
            if (reward.LiteracyBoost > 0f)
            {
                state.EarnedLiteracyBonus01 = Math.Clamp(state.EarnedLiteracyBonus01 + reward.LiteracyBoost, 0f, 0.50f);
            }

            // Workforce / Citizen cohort reward preserving 9-role conservation
            ushort addedPop = 0;
            if (reward.AddCitizens > 0 && settlement != null)
            {
                addedPop = reward.AddCitizens;
                uint nextCohortId = 1;
                for (int i = 0; i < world.Cohorts.Count; i++)
                {
                    if (world.Cohorts[i].CohortId >= nextCohortId)
                        nextCohortId = world.Cohorts[i].CohortId + 1;
                }
                var skill = reward.CitizenProfession == ProfessionCategory.SpecialistScribeAdministrator ||
                            reward.CitizenProfession == ProfessionCategory.CraftMetallurgist
                    ? SkillTier.TierII_Journeyman
                    : SkillTier.TierI_Apprentice;
                var newCohort = new DemographicCohort(
                    nextCohortId,
                    state.PlayerKingdomId,
                    settlement.SettlementId,
                    settlement.TerritoryId,
                    AgeBracket.Adult,
                    reward.CitizenProfession,
                    skill,
                    headcount: addedPop);
                settlement.AddCohort(newCohort);
                world.AddCohort(newCohort);
            }

            if ((reward.AddCitizens > 0 || reward.LiteracyBoost > 0f) && settlement != null)
            {
                world.Population.ReconcileWorkforceAllocations(world);
            }

            if (reward.ResearchProgressBoost > 0f && reward.BoostTechId > 0 && world.Technologies != null)
            {
                for (int i = 0; i < world.Technologies.Count; i++)
                {
                    var tech = world.Technologies[i];
                    if (tech.TechnologyId == reward.BoostTechId && tech.KingdomId == state.PlayerKingdomId)
                    {
                        tech.TheoreticalKnowledgeProgress = Math.Clamp(tech.TheoreticalKnowledgeProgress + reward.ResearchProgressBoost, 0f, 1f);
                        tech.PrototypeTestingProgress = Math.Clamp(tech.PrototypeTestingProgress + (reward.ResearchProgressBoost * 0.6f), 0f, 1f);
                        break;
                    }
                }
            }

            if (reward.LegitimacyDelta > 0f)
                polity.Legitimacy = Math.Clamp(polity.Legitimacy + reward.LegitimacyDelta, 0f, 1f);
            if (reward.StabilityDelta > 0f)
                polity.Stability = Math.Clamp(polity.Stability + reward.StabilityDelta, 0f, 1f);
            if (reward.DiscontentReduction > 0f)
                polity.PublicDiscontent = Math.Clamp(polity.PublicDiscontent - reward.DiscontentReduction, 0f, 1f);

            // Unlock UI feature & lexicon term
            if (reward.UnlockFeature != FeatureUnlockId.None)
                state.UnlockFeature(reward.UnlockFeature);
            if (!string.IsNullOrEmpty(reward.UnlockLexiconTerm))
                state.UnlockLexiconTerm(reward.UnlockLexiconTerm);
            if (!string.IsNullOrEmpty(reward.MilestoneKey))
                state.RecordMilestone(reward.MilestoneKey);

            // Record transaction atomically
            state.CommitTransaction(txnId);

            receipt = new RewardReceipt
            {
                TransactionId = txnId,
                TaskId = def.TaskId,
                SilverGranted = silverToGrant,
                GrainGrantedTons = grainStored,
                OverflowConvertedToSilver = overflowSilver,
                SecondaryCommodityGranted = grantedSecondary,
                SecondaryCommodity = reward.SecondaryCommodity,
                CitizensAdded = addedPop,
                FeatureUnlocked = reward.UnlockFeature,
                LexiconTermUnlocked = reward.UnlockLexiconTerm,
                MilestoneKey = reward.MilestoneKey,
                GrantedDate = world.Clock.CurrentDate
            };
            state.Receipts.Add(receipt);

            world.Chronicle?.RecordEvent(
                0,
                InternationalEventType.ProjectMilestoneReached,
                state.PlayerKingdomId,
                state.PlayerKingdomId,
                (ushort)(settlement?.SettlementId ?? 1),
                world.Clock.CurrentDate,
                1,
                $"Chronicle Task Completed: {def.TitleFallback} ({reward.SummaryFallback}).");

            state.EnqueueNotification(new ProgressionNotificationRecord
            {
                IsChapterTransition = false,
                ChapterIndex = def.ChapterIndex,
                TitleKey = def.TitleKey,
                TitleFallback = def.TitleFallback,
                BodyFallback = reward.SummaryFallback,
                UnlockSummary = reward.UnlockFeature != FeatureUnlockId.None ? reward.UnlockFeature.ToString() : string.Empty,
                UnlockedFeature = reward.UnlockFeature,
                OccurredDate = world.Clock.CurrentDate
            });

            return true;
        }
    }
}
